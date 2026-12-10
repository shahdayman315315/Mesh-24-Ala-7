using System.Text.Json;
using Mesh247.Application.Features.Profile.Queries.GetMyProfile;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mesh247.UnitTests.Features.Profile;

public sealed class GetMyProfileQueryTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildServiceProvider()
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForProfileVerification1234567890123",
            ["JwtSettings:Issuer"] = "Mesh247.Test",
            ["JwtSettings:Audience"] = "Mesh247.Test",
            ["JwtSettings:DurationInMinutes"] = "60",
            ["JwtSettings:RefreshTokenDurationInDays"] = "7",
            ["MlService:BaseUrl"] = "http://localhost:8000",
            ["MlService:ApiKey"] = "",
            ["MlService:TimeoutSeconds"] = "30",
            ["RiskClassification:LowMaximum"] = "0.33",
            ["RiskClassification:ModerateMaximum"] = "0.66",
            ["CheckInRetry:MaxAttempts"] = "3"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(configuration);
        return services.BuildServiceProvider();
    }

    private static async Task<(string UserId, string Email, DateTime CreatedAtUtc)> SeedUserAsync(
        IServiceProvider sp,
        string fullName,
        bool withWorkProfile,
        Gender gender = Gender.Female,
        CompanyType companyType = CompanyType.Product,
        int designation = 2,
        decimal workHoursPerDay = 8.0m,
        bool wfhSetupAvailable = true)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var userId = $"prof-test-{Guid.NewGuid():N}";
        var email = $"{userId}@example.com";
        var createdAtUtc = new DateTime(2026, 12, 9, 12, 0, 0, DateTimeKind.Utc);

        var user = new ApplicationUser
        {
            Id = userId,
            FullName = fullName,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            PasswordHash = "SENSITIVE_HASH_DO_NOT_EXPOSE",
            SecurityStamp = "SENSITIVE_SECURITY_STAMP",
            ConcurrencyStamp = "SENSITIVE_CONCURRENCY_STAMP",
            CreatedAtUtc = createdAtUtc
        };

        db.Users.Add(user);

        if (withWorkProfile)
        {
            db.WorkProfiles.Add(new WorkProfile
            {
                UserId = userId,
                Gender = gender,
                CompanyType = companyType,
                Designation = designation,
                WorkHoursPerDay = workHoursPerDay,
                WfhSetupAvailable = wfhSetupAvailable,
                CreatedAtUtc = createdAtUtc,
                UpdatedAtUtc = createdAtUtc.AddHours(1)
            });
        }

        await db.SaveChangesAsync();
        return (userId, email, createdAtUtc);
    }

    private static async Task CleanupUsersAsync(IServiceProvider sp, params string[] userIds)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        await db.WorkProfiles.Where(w => userIds.Contains(w.UserId)).ExecuteDeleteAsync();
        await db.RefreshTokens.Where(r => userIds.Contains(r.UserId)).ExecuteDeleteAsync();
        await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
    }

    private static async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.Profile.UserProfileResponseDto>> ExecuteGetMyProfileAsync(
        IServiceProvider sp,
        string userId)
    {
        using var scope = sp.CreateScope();
        var identityService = scope.ServiceProvider.GetRequiredService<IIdentityAuthService>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var handler = new GetMyProfileQueryHandler(identityService, uow);
        return await handler.Handle(new GetMyProfileQuery(userId), CancellationToken.None);
    }

    [Fact]
    public async Task GetMyProfile_WhenUserHasWorkProfile_Returns200WithAccountAndWorkProfile_AndExcludesSecrets()
    {
        await using var sp = BuildServiceProvider();
        var (userId, email, createdAtUtc) = await SeedUserAsync(
            sp,
            fullName: "Alex Morgan",
            withWorkProfile: true,
            gender: Gender.Female,
            companyType: CompanyType.Product,
            designation: 2,
            workHoursPerDay: 8.5m,
            wfhSetupAvailable: true);

        try
        {
            var result = await ExecuteGetMyProfileAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);

            var dto = result.Data!;
            Assert.Equal("Alex Morgan", dto.FullName);
            Assert.Equal(email, dto.Email);
            Assert.Equal(createdAtUtc, dto.CreatedAtUtc);
            Assert.Equal(DateTimeKind.Utc, dto.CreatedAtUtc.Kind);

            Assert.NotNull(dto.WorkProfile);
            Assert.Equal("Female", dto.WorkProfile!.Gender);
            Assert.Equal("Product", dto.WorkProfile.CompanyType);
            Assert.Equal(2, dto.WorkProfile.Designation);
            Assert.Equal(8.5m, dto.WorkProfile.WorkHoursPerDay);
            Assert.Equal("Yes", dto.WorkProfile.WfhSetupAvailable);
            Assert.Equal(DateTimeKind.Utc, dto.WorkProfile.CreatedAtUtc.Kind);
            Assert.Equal(DateTimeKind.Utc, dto.WorkProfile.UpdatedAtUtc.Kind);

            // Verify no sensitive Identity fields are exposed in serialized JSON
            var json = JsonSerializer.Serialize(dto);
            Assert.DoesNotContain("PasswordHash", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SecurityStamp", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("ConcurrencyStamp", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("RefreshToken", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SENSITIVE_HASH", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("SENSITIVE_SECURITY_STAMP", json, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task GetMyProfile_WhenUserHasNoWorkProfile_Returns200WithNullWorkProfile()
    {
        await using var sp = BuildServiceProvider();
        var (userId, email, createdAtUtc) = await SeedUserAsync(
            sp,
            fullName: "Jordan Taylor",
            withWorkProfile: false);

        try
        {
            var result = await ExecuteGetMyProfileAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal("Jordan Taylor", result.Data!.FullName);
            Assert.Equal(email, result.Data.Email);
            Assert.Equal(createdAtUtc, result.Data.CreatedAtUtc);
            Assert.Null(result.Data.WorkProfile);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task GetMyProfile_WhenUserDoesNotExist_Returns404Safely()
    {
        await using var sp = BuildServiceProvider();

        var result = await ExecuteGetMyProfileAsync(sp, $"nonexistent-{Guid.NewGuid():N}");

        Assert.False(result.IsSuccess);
        Assert.Equal(404, result.StatusCode);
        Assert.Null(result.Data);
    }

    [Fact]
    public async Task GetMyProfile_EnforcesStrictUserIsolation()
    {
        await using var sp = BuildServiceProvider();
        var (userA, emailA, _) = await SeedUserAsync(
            sp,
            fullName: "User Alpha",
            withWorkProfile: true,
            gender: Gender.Female,
            companyType: CompanyType.Product,
            designation: 1,
            workHoursPerDay: 7.5m,
            wfhSetupAvailable: true);

        var (userB, emailB, _) = await SeedUserAsync(
            sp,
            fullName: "User Beta",
            withWorkProfile: true,
            gender: Gender.Male,
            companyType: CompanyType.Service,
            designation: 5,
            workHoursPerDay: 11.0m,
            wfhSetupAvailable: false);

        try
        {
            var resultA = await ExecuteGetMyProfileAsync(sp, userA);

            Assert.True(resultA.IsSuccess);
            Assert.Equal("User Alpha", resultA.Data!.FullName);
            Assert.Equal(emailA, resultA.Data.Email);
            Assert.NotEqual(emailB, resultA.Data.Email);
            Assert.Equal("Female", resultA.Data.WorkProfile!.Gender);
            Assert.Equal("Product", resultA.Data.WorkProfile.CompanyType);
            Assert.Equal(1, resultA.Data.WorkProfile.Designation);
            Assert.Equal("Yes", resultA.Data.WorkProfile.WfhSetupAvailable);
        }
        finally
        {
            await CleanupUsersAsync(sp, userA, userB);
        }
    }
}
