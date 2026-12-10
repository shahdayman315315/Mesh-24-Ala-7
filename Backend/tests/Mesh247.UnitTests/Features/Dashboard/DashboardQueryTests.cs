using Mesh247.Application.Features.Dashboard.Queries.GetDashboard;
using Mesh247.Application.Interfaces;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mesh247.UnitTests.Features.Dashboard;

public sealed class DashboardQueryTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildServiceProvider()
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForDashboardVerification1234567890",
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

    private static async Task<string> CreateTestUserAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userId = $"dash-test-{Guid.NewGuid():N}";

        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            FullName = "Dashboard Test User",
            UserName = $"{userId}@test.local",
            NormalizedUserName = $"{userId}@TEST.LOCAL",
            Email = $"{userId}@test.local",
            NormalizedEmail = $"{userId}@TEST.LOCAL",
            SecurityStamp = Guid.NewGuid().ToString("N")
        });

        await db.SaveChangesAsync();
        return userId;
    }

    private static async Task<Guid> SeedCheckInAsync(
        IServiceProvider sp,
        string userId,
        DateTime submittedAtUtc,
        ProcessingStatus status,
        int attemptCount,
        string? lastErrorCode = null,
        double? burnRateScore = null,
        RiskLevel riskLevel = RiskLevel.Moderate,
        DateTime? predictionCreatedAtUtc = null,
        Guid? explicitId = null)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var checkIn = new CheckIn
        {
            Id = explicitId ?? Guid.NewGuid(),
            UserId = userId,
            SubmittedAtUtc = submittedAtUtc,
            MentalFatigueScore = 6.0,
            ResourceAllocation = 6,
            ProcessingStatus = status,
            AttemptCount = attemptCount,
            LastErrorCode = lastErrorCode,
            ProcessingCompletedAtUtc = status == ProcessingStatus.Completed ? (predictionCreatedAtUtc ?? submittedAtUtc) : null,
            CreatedAtUtc = submittedAtUtc
        };

        var snapshot = new CheckInProfileSnapshot
        {
            CheckInId = checkIn.Id,
            Gender = Gender.Female,
            CompanyType = CompanyType.Product,
            Designation = 2,
            WorkHoursPerDay = 8.0m,
            WfhSetupAvailable = true,
            CapturedAtUtc = submittedAtUtc
        };

        db.CheckIns.Add(checkIn);
        db.CheckInProfileSnapshots.Add(snapshot);

        if (burnRateScore.HasValue)
        {
            var prediction = new Prediction
            {
                CheckInId = checkIn.Id,
                BurnRateScore = burnRateScore.Value,
                RiskLevel = riskLevel,
                ModelName = "ExtraTreesRegressor",
                ModelVersion = "1.0",
                ExplanationStatus = "available",
                ImputedFeatures = "[]",
                CreatedAtUtc = predictionCreatedAtUtc ?? submittedAtUtc
            };

            prediction.Explanations.Add(new PredictionExplanation
            {
                PredictionId = prediction.Id,
                FeatureName = "Mental Fatigue Score",
                ShapValue = 0.12,
                Direction = ExplanationDirection.IncreasesPrediction,
                DisplayOrder = 1
            });

            db.Predictions.Add(prediction);
        }

        await db.SaveChangesAsync();
        return checkIn.Id;
    }

    private static async Task CleanupUsersAsync(IServiceProvider sp, params string[] userIds)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var checkInIds = await db.CheckIns
            .Where(c => userIds.Contains(c.UserId))
            .Select(c => c.Id)
            .ToListAsync();

        if (checkInIds.Count > 0)
        {
            var predictionIds = await db.Predictions
                .Where(p => checkInIds.Contains(p.CheckInId))
                .Select(p => p.Id)
                .ToListAsync();

            if (predictionIds.Count > 0)
            {
                await db.PredictionExplanations
                    .Where(e => predictionIds.Contains(e.PredictionId))
                    .ExecuteDeleteAsync();
                await db.Predictions
                    .Where(p => checkInIds.Contains(p.CheckInId))
                    .ExecuteDeleteAsync();
            }

            await db.PredictionAttempts.Where(a => checkInIds.Contains(a.CheckInId)).ExecuteDeleteAsync();
            await db.CheckInProfileSnapshots.Where(s => checkInIds.Contains(s.CheckInId)).ExecuteDeleteAsync();
            await db.CheckIns.Where(c => checkInIds.Contains(c.Id)).ExecuteDeleteAsync();
        }

        await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
    }

    private static async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.Dashboard.DashboardResponseDto>> ExecuteDashboardAsync(
        IServiceProvider sp,
        string userId)
    {
        using var scope = sp.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var handler = new GetDashboardQueryHandler(uow);
        return await handler.Handle(new GetDashboardQuery(userId), CancellationToken.None);
    }

    [Fact]
    public async Task Dashboard_WhenUserHasNoCheckIns_Returns200WithAllNulls()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.Null(result.Data!.LatestCheckIn);
            Assert.Null(result.Data.LatestPrediction);
            Assert.Null(result.Data.PreviousPrediction);
            Assert.Null(result.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_WhenUserHasOnlyFailedCheckIn_ReturnsLatestCheckInAndNullPredictions()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var submitted = DateTime.UtcNow.AddMinutes(-5);
            var failedId = await SeedCheckInAsync(
                sp, userId, submitted, ProcessingStatus.Failed, attemptCount: 2, lastErrorCode: "ML_TIMEOUT");

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.NotNull(result.Data!.LatestCheckIn);
            Assert.Equal(failedId, result.Data.LatestCheckIn!.CheckInId);
            Assert.Equal("Failed", result.Data.LatestCheckIn.ProcessingStatus);
            Assert.Equal(2, result.Data.LatestCheckIn.AttemptCount);
            Assert.Equal("ML_TIMEOUT", result.Data.LatestCheckIn.LastErrorCode);
            Assert.Equal(DateTimeKind.Utc, result.Data.LatestCheckIn.SubmittedAtUtc.Kind);

            Assert.Null(result.Data.LatestPrediction);
            Assert.Null(result.Data.PreviousPrediction);
            Assert.Null(result.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_WhenUserHasOnlyPendingCheckIn_ReturnsLatestCheckInAndNullPredictions()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var pendingId = await SeedCheckInAsync(
                sp, userId, DateTime.UtcNow.AddMinutes(-3), ProcessingStatus.Pending, attemptCount: 0);

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.NotNull(result.Data!.LatestCheckIn);
            Assert.Equal(pendingId, result.Data.LatestCheckIn!.CheckInId);
            Assert.Equal("Pending", result.Data.LatestCheckIn.ProcessingStatus);
            Assert.Equal(0, result.Data.LatestCheckIn.AttemptCount);
            Assert.Null(result.Data.LatestCheckIn.LastErrorCode);

            Assert.Null(result.Data.LatestPrediction);
            Assert.Null(result.Data.PreviousPrediction);
            Assert.Null(result.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_WhenUserHasOneCompletedCheckIn_ReturnsLatestPredictionAndNullPreviousAndDifference()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var checkInId = await SeedCheckInAsync(
                sp, userId, DateTime.UtcNow.AddMinutes(-10), ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.52, riskLevel: RiskLevel.Moderate);

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal(checkInId, result.Data!.LatestCheckIn!.CheckInId);
            Assert.Equal("Completed", result.Data.LatestCheckIn.ProcessingStatus);

            Assert.NotNull(result.Data.LatestPrediction);
            Assert.Equal(checkInId, result.Data.LatestPrediction!.CheckInId);
            Assert.Equal(0.52, result.Data.LatestPrediction.BurnRateScore, precision: 6);
            Assert.Equal("Moderate", result.Data.LatestPrediction.RiskLevel);
            Assert.Equal("ExtraTreesRegressor", result.Data.LatestPrediction.ModelName);
            Assert.Equal("1.0", result.Data.LatestPrediction.ModelVersion);
            Assert.Equal(DateTimeKind.Utc, result.Data.LatestPrediction.SubmittedAtUtc.Kind);

            Assert.Null(result.Data.PreviousPrediction);
            Assert.Null(result.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_WhenMultipleCompletedCheckIns_ReturnsPositiveAndNegativeDifferencesCorrectly()
    {
        await using var sp = BuildServiceProvider();
        var userPositive = await CreateTestUserAsync(sp);
        var userNegative = await CreateTestUserAsync(sp);

        try
        {
            var t0 = DateTime.UtcNow.AddDays(-3);
            var t1 = DateTime.UtcNow.AddDays(-2);
            var t2 = DateTime.UtcNow.AddDays(-1);

            // Positive difference (+0.13): 0.30 -> 0.55 -> 0.68
            await SeedCheckInAsync(sp, userPositive, t0, ProcessingStatus.Completed, 1, burnRateScore: 0.30, riskLevel: RiskLevel.Low);
            var prevPosId = await SeedCheckInAsync(sp, userPositive, t1, ProcessingStatus.Completed, 1, burnRateScore: 0.55, riskLevel: RiskLevel.Moderate);
            var latestPosId = await SeedCheckInAsync(sp, userPositive, t2, ProcessingStatus.Completed, 1, burnRateScore: 0.68, riskLevel: RiskLevel.High);

            var posResult = await ExecuteDashboardAsync(sp, userPositive);
            Assert.True(posResult.IsSuccess);
            Assert.Equal(latestPosId, posResult.Data!.LatestPrediction!.CheckInId);
            Assert.Equal(prevPosId, posResult.Data.PreviousPrediction!.CheckInId);
            Assert.Equal(0.13, posResult.Data.BurnRateScoreDifference!.Value, precision: 6);

            // Negative difference (-0.25): 0.65 -> 0.40
            var prevNegId = await SeedCheckInAsync(sp, userNegative, t1, ProcessingStatus.Completed, 1, burnRateScore: 0.65, riskLevel: RiskLevel.Moderate);
            var latestNegId = await SeedCheckInAsync(sp, userNegative, t2, ProcessingStatus.Completed, 1, burnRateScore: 0.40, riskLevel: RiskLevel.Moderate);

            var negResult = await ExecuteDashboardAsync(sp, userNegative);
            Assert.True(negResult.IsSuccess);
            Assert.Equal(latestNegId, negResult.Data!.LatestPrediction!.CheckInId);
            Assert.Equal(prevNegId, negResult.Data.PreviousPrediction!.CheckInId);
            Assert.Equal(-0.25, negResult.Data.BurnRateScoreDifference!.Value, precision: 6);
        }
        finally
        {
            await CleanupUsersAsync(sp, userPositive, userNegative);
        }
    }

    [Theory]
    [InlineData(ProcessingStatus.Failed, 1, "ML_UNAVAILABLE")]
    [InlineData(ProcessingStatus.Pending, 0, null)]
    public async Task Dashboard_WhenNewerFailedOrPendingCheckInExists_PreservesOlderCompletedPrediction(
        ProcessingStatus newerStatus,
        int newerAttempts,
        string? newerError)
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var olderCompletedId = await SeedCheckInAsync(
                sp, userId, DateTime.UtcNow.AddHours(-2), ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.45, riskLevel: RiskLevel.Moderate);

            var newerCheckInId = await SeedCheckInAsync(
                sp, userId, DateTime.UtcNow.AddMinutes(-5), newerStatus,
                attemptCount: newerAttempts, lastErrorCode: newerError);

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(newerCheckInId, result.Data!.LatestCheckIn!.CheckInId);
            Assert.Equal(newerStatus.ToString(), result.Data.LatestCheckIn.ProcessingStatus);

            Assert.NotNull(result.Data.LatestPrediction);
            Assert.Equal(olderCompletedId, result.Data.LatestPrediction!.CheckInId);
            Assert.Equal(0.45, result.Data.LatestPrediction.BurnRateScore, precision: 6);
            Assert.Null(result.Data.PreviousPrediction);
            Assert.Null(result.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_WhenOlderCheckInRetriedLater_DoesNotReplaceNewerCheckInPrediction()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var olderSubmitted = DateTime.UtcNow.AddDays(-2);
            var newerSubmitted = DateTime.UtcNow.AddDays(-1);
            var retriedPredictionCreatedAt = DateTime.UtcNow; // Created AFTER the newer check-in's prediction!

            var olderRetriedId = await SeedCheckInAsync(
                sp, userId, olderSubmitted, ProcessingStatus.Completed,
                attemptCount: 2, burnRateScore: 0.20, riskLevel: RiskLevel.Low,
                predictionCreatedAtUtc: retriedPredictionCreatedAt);

            var newerCheckInId = await SeedCheckInAsync(
                sp, userId, newerSubmitted, ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.70, riskLevel: RiskLevel.High,
                predictionCreatedAtUtc: newerSubmitted.AddSeconds(2));

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(newerCheckInId, result.Data!.LatestCheckIn!.CheckInId);
            Assert.Equal(newerCheckInId, result.Data.LatestPrediction!.CheckInId);
            Assert.Equal(0.70, result.Data.LatestPrediction.BurnRateScore, precision: 6);

            Assert.Equal(olderRetriedId, result.Data.PreviousPrediction!.CheckInId);
            Assert.Equal(0.20, result.Data.PreviousPrediction.BurnRateScore, precision: 6);
            Assert.Equal(0.50, result.Data.BurnRateScoreDifference!.Value, precision: 6);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task Dashboard_EnforcesStrictUserIsolation()
    {
        await using var sp = BuildServiceProvider();
        var userA = await CreateTestUserAsync(sp);
        var userB = await CreateTestUserAsync(sp);

        try
        {
            var userACheckInId = await SeedCheckInAsync(
                sp, userA, DateTime.UtcNow.AddMinutes(-10), ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.30, riskLevel: RiskLevel.Low);

            await SeedCheckInAsync(
                sp, userB, DateTime.UtcNow.AddMinutes(-1), ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.90, riskLevel: RiskLevel.High);

            var resultA = await ExecuteDashboardAsync(sp, userA);

            Assert.True(resultA.IsSuccess);
            Assert.Equal(userACheckInId, resultA.Data!.LatestCheckIn!.CheckInId);
            Assert.Equal(userACheckInId, resultA.Data.LatestPrediction!.CheckInId);
            Assert.Equal(0.30, resultA.Data.LatestPrediction.BurnRateScore, precision: 6);
            Assert.Null(resultA.Data.PreviousPrediction);
            Assert.Null(resultA.Data.BurnRateScoreDifference);
        }
        finally
        {
            await CleanupUsersAsync(sp, userA, userB);
        }
    }

    [Fact]
    public async Task Dashboard_WhenTimestampsAreEqual_OrdersDeterministicallyByIdDescending()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var sameTimestamp = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

            // SQL Server uniqueidentifier sorts by the last 6 bytes first; pick two explicit GUIDs
            // where higherId > lowerId in BOTH SQL Server uniqueidentifier and .NET Guid ordering.
            var lowerId = new Guid("00000000-0000-0000-0000-000000000001");
            var higherId = new Guid("00000000-0000-0000-0000-000000000002");

            await SeedCheckInAsync(
                sp, userId, sameTimestamp, ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.40, riskLevel: RiskLevel.Moderate, explicitId: lowerId);

            await SeedCheckInAsync(
                sp, userId, sameTimestamp, ProcessingStatus.Completed,
                attemptCount: 1, burnRateScore: 0.60, riskLevel: RiskLevel.Moderate, explicitId: higherId);

            var result = await ExecuteDashboardAsync(sp, userId);

            Assert.True(result.IsSuccess);
            Assert.Equal(higherId, result.Data!.LatestCheckIn!.CheckInId);
            Assert.Equal(higherId, result.Data.LatestPrediction!.CheckInId);
            Assert.Equal(lowerId, result.Data.PreviousPrediction!.CheckInId);
            Assert.Equal(0.20, result.Data.BurnRateScoreDifference!.Value, precision: 6);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }
}
