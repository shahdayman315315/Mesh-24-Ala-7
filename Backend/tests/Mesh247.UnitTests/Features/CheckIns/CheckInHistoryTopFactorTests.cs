using Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;
using Mesh247.Application.Interfaces;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Mesh247.UnitTests.Features.CheckIns;

public sealed class CheckInHistoryTopFactorTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildServiceProvider()
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForHistoryTopFactorVerification123456",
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
        var userId = $"hist-test-{Guid.NewGuid():N}";

        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            FullName = "History TopFactor Test User",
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
        double? burnRateScore = null,
        RiskLevel riskLevel = RiskLevel.Moderate,
        string explanationStatus = "available",
        IReadOnlyList<(string FeatureName, double ShapValue, ExplanationDirection Direction, int DisplayOrder)>? explanations = null)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var checkIn = new CheckIn
        {
            UserId = userId,
            SubmittedAtUtc = submittedAtUtc,
            MentalFatigueScore = 6.0,
            ResourceAllocation = 6,
            ProcessingStatus = status,
            AttemptCount = status == ProcessingStatus.Pending ? 0 : 1,
            LastErrorCode = status == ProcessingStatus.Failed ? "ML_UNAVAILABLE" : null,
            ProcessingCompletedAtUtc = status == ProcessingStatus.Completed ? submittedAtUtc : null,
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
                ExplanationStatus = explanationStatus,
                ImputedFeatures = "[]",
                CreatedAtUtc = submittedAtUtc
            };

            if (explanations is not null)
            {
                foreach (var (featureName, shapValue, direction, displayOrder) in explanations)
                {
                    prediction.Explanations.Add(new PredictionExplanation
                    {
                        PredictionId = prediction.Id,
                        FeatureName = featureName,
                        ShapValue = shapValue,
                        Direction = direction,
                        DisplayOrder = displayOrder
                    });
                }
            }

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

    private static async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Common.Models.PagedResult<Mesh247.Application.Dtos.CheckIns.CheckInHistoryItemDto>>> ExecuteHistoryAsync(
        IServiceProvider sp,
        string userId,
        int page = 1,
        int pageSize = 20,
        string? status = null)
    {
        using var scope = sp.CreateScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var handler = new GetCheckInHistoryQueryHandler(uow);
        return await handler.Handle(new GetCheckInHistoryQuery(userId, page, pageSize, status), CancellationToken.None);
    }

    [Fact]
    public async Task History_SqlServerProjection_SelectsTopFactorByGreatestAbsoluteShapAndMapsDisplayNames()
    {
        await using var sp = BuildServiceProvider();
        var userId = await CreateTestUserAsync(sp);

        try
        {
            var baseTime = DateTime.UtcNow.AddHours(-1);

            // 1. Positive SHAP top factor -> Mental Fatigue Score / Mental Fatigue
            var positiveId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(1), ProcessingStatus.Completed,
                burnRateScore: 0.62, riskLevel: RiskLevel.Moderate,
                explanations:
                [
                    ("Resource Allocation", 0.08, ExplanationDirection.IncreasesPrediction, 1),
                    ("Mental Fatigue Score", 0.21, ExplanationDirection.IncreasesPrediction, 2),
                    ("Gender", 0.01, ExplanationDirection.IncreasesPrediction, 3)
                ]);

            // 2. Negative SHAP with greatest absolute magnitude -> WFH Setup Available / Work-from-home Setup
            var negativeWinsId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(2), ProcessingStatus.Completed,
                burnRateScore: 0.35, riskLevel: RiskLevel.Moderate,
                explanations:
                [
                    ("Mental Fatigue Score", 0.10, ExplanationDirection.IncreasesPrediction, 1),
                    ("WFH Setup Available", -0.25, ExplanationDirection.DecreasesPrediction, 2),
                    ("Designation", -0.05, ExplanationDirection.DecreasesPrediction, 3)
                ]);

            // 3. Equal absolute SHAP values (+0.20 vs -0.20) -> lower DisplayOrder wins deterministically
            var tieBreakId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(3), ProcessingStatus.Completed,
                burnRateScore: 0.50, riskLevel: RiskLevel.Moderate,
                explanations:
                [
                    ("Company Type", 0.20, ExplanationDirection.IncreasesPrediction, 2),
                    ("Resource Allocation", -0.20, ExplanationDirection.DecreasesPrediction, 1)
                ]);

            // 4. All SHAP values are zero -> null
            var allZeroId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(4), ProcessingStatus.Completed,
                burnRateScore: 0.30, riskLevel: RiskLevel.Low,
                explanations:
                [
                    ("Mental Fatigue Score", 0.0, ExplanationDirection.NoEffect, 1),
                    ("Gender", 0.0, ExplanationDirection.NoEffect, 2)
                ]);

            // 5. Prediction with unavailable/empty explanations -> null
            var unavailableId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(5), ProcessingStatus.Completed,
                burnRateScore: 0.48, riskLevel: RiskLevel.Moderate,
                explanationStatus: "unavailable",
                explanations: []);

            // 6. Failed Check-in -> null
            var failedId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(6), ProcessingStatus.Failed);

            // 7. Pending Check-in -> null
            var pendingId = await SeedCheckInAsync(
                sp, userId, baseTime.AddMinutes(7), ProcessingStatus.Pending);

            var result = await ExecuteHistoryAsync(sp, userId, page: 1, pageSize: 20);

            Assert.True(result.IsSuccess);
            Assert.Equal(200, result.StatusCode);
            Assert.Equal(7, result.Data!.TotalCount);
            Assert.Equal(7, result.Data.Items.Count);

            // Verify newest-first ordering
            var expectedOrder = new[] { pendingId, failedId, unavailableId, allZeroId, tieBreakId, negativeWinsId, positiveId };
            Assert.Equal(expectedOrder, result.Data.Items.Select(i => i.CheckInId).ToArray());

            var byId = result.Data.Items.ToDictionary(i => i.CheckInId);

            // Positive SHAP
            Assert.Equal("Mental Fatigue Score", byId[positiveId].TopFactor);
            Assert.Equal("Mental Fatigue", byId[positiveId].TopFactorDisplayName);

            // Negative SHAP greatest magnitude
            Assert.Equal("WFH Setup Available", byId[negativeWinsId].TopFactor);
            Assert.Equal("Work-from-home Setup", byId[negativeWinsId].TopFactorDisplayName);

            // Tie-break by lower DisplayOrder
            Assert.Equal("Resource Allocation", byId[tieBreakId].TopFactor);
            Assert.Equal("Resource Allocation", byId[tieBreakId].TopFactorDisplayName);

            // All-zero SHAP -> null
            Assert.Null(byId[allZeroId].TopFactor);
            Assert.Null(byId[allZeroId].TopFactorDisplayName);
            Assert.Equal(0.30, byId[allZeroId].BurnRateScore!.Value, precision: 6);
            Assert.Equal("Low", byId[allZeroId].RiskLevel);

            // Unavailable SHAP -> null
            Assert.Null(byId[unavailableId].TopFactor);
            Assert.Null(byId[unavailableId].TopFactorDisplayName);
            Assert.Equal(0.48, byId[unavailableId].BurnRateScore!.Value, precision: 6);

            // Failed & Pending -> null
            Assert.Null(byId[failedId].TopFactor);
            Assert.Null(byId[failedId].TopFactorDisplayName);
            Assert.Null(byId[failedId].BurnRateScore);
            Assert.Null(byId[failedId].RiskLevel);

            Assert.Null(byId[pendingId].TopFactor);
            Assert.Null(byId[pendingId].TopFactorDisplayName);
            Assert.Null(byId[pendingId].BurnRateScore);
            Assert.Null(byId[pendingId].RiskLevel);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task History_PaginationStatusFilteringAndUserIsolation_RemainCorrectOnSqlServer()
    {
        await using var sp = BuildServiceProvider();
        var userA = await CreateTestUserAsync(sp);
        var userB = await CreateTestUserAsync(sp);

        try
        {
            var t = DateTime.UtcNow.AddHours(-2);

            var a1 = await SeedCheckInAsync(
                sp, userA, t.AddMinutes(1), ProcessingStatus.Completed, 0.25, RiskLevel.Low,
                explanations: [("Designation", -0.15, ExplanationDirection.DecreasesPrediction, 1)]);
            var a2 = await SeedCheckInAsync(
                sp, userA, t.AddMinutes(2), ProcessingStatus.Failed);
            var a3 = await SeedCheckInAsync(
                sp, userA, t.AddMinutes(3), ProcessingStatus.Completed, 0.78, RiskLevel.High,
                explanations: [("Mental Fatigue Score", 0.30, ExplanationDirection.IncreasesPrediction, 1)]);

            // User B check-in must never appear in User A's history
            await SeedCheckInAsync(
                sp, userB, t.AddMinutes(10), ProcessingStatus.Completed, 0.90, RiskLevel.High,
                explanations: [("Company Type", 0.40, ExplanationDirection.IncreasesPrediction, 1)]);

            // Page 1 of 2 (pageSize = 2) -> [a3, a2]
            var page1 = await ExecuteHistoryAsync(sp, userA, page: 1, pageSize: 2);
            Assert.True(page1.IsSuccess);
            Assert.Equal(1, page1.Data!.Page);
            Assert.Equal(2, page1.Data.PageSize);
            Assert.Equal(3, page1.Data.TotalCount);
            Assert.Equal(new[] { a3, a2 }, page1.Data.Items.Select(i => i.CheckInId).ToArray());
            Assert.Equal("Mental Fatigue Score", page1.Data.Items[0].TopFactor);
            Assert.Equal("Mental Fatigue", page1.Data.Items[0].TopFactorDisplayName);
            Assert.Null(page1.Data.Items[1].TopFactor);

            // Page 2 of 2 (pageSize = 2) -> [a1]
            var page2 = await ExecuteHistoryAsync(sp, userA, page: 2, pageSize: 2);
            Assert.True(page2.IsSuccess);
            Assert.Equal(3, page2.Data!.TotalCount);
            Assert.Single(page2.Data.Items);
            Assert.Equal(a1, page2.Data.Items[0].CheckInId);
            Assert.Equal("Designation", page2.Data.Items[0].TopFactor);
            Assert.Equal("Designation", page2.Data.Items[0].TopFactorDisplayName);

            // Status filter = Completed -> [a3, a1]
            var completedOnly = await ExecuteHistoryAsync(sp, userA, page: 1, pageSize: 10, status: "Completed");
            Assert.True(completedOnly.IsSuccess);
            Assert.Equal(2, completedOnly.Data!.TotalCount);
            Assert.Equal(new[] { a3, a1 }, completedOnly.Data.Items.Select(i => i.CheckInId).ToArray());

            // Status filter = Failed -> [a2]
            var failedOnly = await ExecuteHistoryAsync(sp, userA, page: 1, pageSize: 10, status: "Failed");
            Assert.True(failedOnly.IsSuccess);
            Assert.Equal(1, failedOnly.Data!.TotalCount);
            Assert.Equal(a2, failedOnly.Data.Items[0].CheckInId);
        }
        finally
        {
            await CleanupUsersAsync(sp, userA, userB);
        }
    }
}
