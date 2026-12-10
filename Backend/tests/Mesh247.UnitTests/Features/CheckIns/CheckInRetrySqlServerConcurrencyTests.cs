using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Features.CheckIns;

public sealed class CheckInRetrySqlServerConcurrencyTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildRealServiceProvider(IMlPredictionService mlService, int maxAttempts = 3)
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForIntegrationVerification1234567890",
            ["JwtSettings:Issuer"] = "Mesh247.Test",
            ["JwtSettings:Audience"] = "Mesh247.Test",
            ["JwtSettings:DurationInMinutes"] = "60",
            ["JwtSettings:RefreshTokenDurationInDays"] = "7",
            ["MlService:BaseUrl"] = "http://localhost:8000",
            ["MlService:ApiKey"] = "",
            ["MlService:TimeoutSeconds"] = "30",
            ["RiskClassification:LowMaximum"] = "0.33",
            ["RiskClassification:ModerateMaximum"] = "0.66",
            ["CheckInRetry:MaxAttempts"] = maxAttempts.ToString()
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(configuration);

        // Replace only IMlPredictionService with our deterministic test double;
        // DbContext, CheckInRepository, UnitOfWork, IRiskClassifier, and Options are all real.
        var existingMlDescriptor = services.FirstOrDefault(d => d.ServiceType == typeof(IMlPredictionService));
        if (existingMlDescriptor is not null)
        {
            services.Remove(existingMlDescriptor);
        }

        services.AddSingleton(mlService);
        return services.BuildServiceProvider();
    }

    private static MlPredictionResponseDto CreateSuccessMlResponse(double score = 0.72) => new()
    {
        Prediction = score,
        ModelName = "ExtraTreesRegressor",
        ModelVersion = "1.0",
        ExplanationStatus = "available",
        Explanations =
        [
            new MlExplanationItemDto { Feature = "Mental Fatigue Score", ShapValue = 0.18, Direction = "increases_prediction" },
            new MlExplanationItemDto { Feature = "Resource Allocation", ShapValue = 0.09, Direction = "increases_prediction" },
            new MlExplanationItemDto { Feature = "WFH Setup Available", ShapValue = -0.02, Direction = "decreases_prediction" },
            new MlExplanationItemDto { Feature = "Designation", ShapValue = -0.01, Direction = "decreases_prediction" },
            new MlExplanationItemDto { Feature = "Company Type", ShapValue = 0.01, Direction = "increases_prediction" },
            new MlExplanationItemDto { Feature = "Gender", ShapValue = 0.0, Direction = "no_effect" }
        ],
        ImputedFeatures = [],
        Note = "SHAP values explain model predictions and do not establish causality."
    };

    private static async Task<(string UserId, Guid CheckInId, DateTime Attempt1StartedUtc, DateTime Attempt1CompletedUtc)> SeedFailedCheckInAsync(
        IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var userId = $"retry-audit-{Guid.NewGuid():N}";
        var now = DateTime.UtcNow;
        var attempt1Started = now.AddMinutes(-2);
        var attempt1Completed = now.AddMinutes(-1);

        var user = new ApplicationUser
        {
            Id = userId,
            FullName = "Retry Concurrency Audit User",
            UserName = $"{userId}@test.local",
            NormalizedUserName = $"{userId}@TEST.LOCAL",
            Email = $"{userId}@test.local",
            NormalizedEmail = $"{userId}@TEST.LOCAL",
            SecurityStamp = Guid.NewGuid().ToString("N")
        };

        var checkIn = new CheckIn
        {
            UserId = userId,
            SubmittedAtUtc = attempt1Started,
            MentalFatigueScore = 7.5,
            ResourceAllocation = 8,
            ProcessingStatus = ProcessingStatus.Failed,
            AttemptCount = 1,
            LastProcessingAttemptAtUtc = attempt1Started,
            LastErrorCode = "ML_UNAVAILABLE",
            CreatedAtUtc = attempt1Started
        };

        var snapshot = new CheckInProfileSnapshot
        {
            CheckInId = checkIn.Id,
            Gender = Gender.Female,
            CompanyType = CompanyType.Product,
            Designation = 2,
            WorkHoursPerDay = 9.0m,
            WfhSetupAvailable = true,
            CapturedAtUtc = attempt1Started
        };

        var initialAttempt = new PredictionAttempt
        {
            CheckInId = checkIn.Id,
            AttemptNumber = 1,
            StartedAtUtc = attempt1Started,
            CompletedAtUtc = attempt1Completed,
            Outcome = PredictionAttemptOutcome.Failed,
            HttpStatusCode = 503,
            ErrorCode = "ML_UNAVAILABLE"
        };

        db.Users.Add(user);
        db.CheckIns.Add(checkIn);
        db.CheckInProfileSnapshots.Add(snapshot);
        db.PredictionAttempts.Add(initialAttempt);
        await db.SaveChangesAsync();

        return (userId, checkIn.Id, attempt1Started, attempt1Completed);
    }

    private static async Task CleanupTestDataAsync(IServiceProvider serviceProvider, string userId, Guid checkInId)
    {
        using var scope = serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var predictionIds = await db.Predictions
            .Where(p => p.CheckInId == checkInId)
            .Select(p => p.Id)
            .ToListAsync();

        if (predictionIds.Count > 0)
        {
            await db.PredictionExplanations
                .Where(e => predictionIds.Contains(e.PredictionId))
                .ExecuteDeleteAsync();
            await db.Predictions
                .Where(p => p.CheckInId == checkInId)
                .ExecuteDeleteAsync();
        }

        await db.PredictionAttempts.Where(a => a.CheckInId == checkInId).ExecuteDeleteAsync();
        await db.CheckInProfileSnapshots.Where(s => s.CheckInId == checkInId).ExecuteDeleteAsync();
        await db.CheckIns.Where(c => c.Id == checkInId).ExecuteDeleteAsync();
        await db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task SqlServer_ConcurrentRetryRequests_OnlyOneClaimsAndPersistsPrediction_SecondReceives409()
    {
        var mlCallCount = 0;
        var mlService = new CountingMlPredictionService(async _ =>
        {
            Interlocked.Increment(ref mlCallCount);
            await Task.Delay(50);
            return MlPredictionCallResult.Success(CreateSuccessMlResponse(0.72), 200);
        });

        await using var serviceProvider = BuildRealServiceProvider(mlService, maxAttempts: 3);
        var (userId, checkInId, attempt1Started, attempt1Completed) = await SeedFailedCheckInAsync(serviceProvider);

        try
        {
            // Two completely separate DI scopes and separate ApplicationDbContext instances
            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.CheckIns.CheckInResponseDto>> ExecuteRetryInOwnScopeAsync()
            {
                using var scope = serviceProvider.CreateScope();
                var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var ml = scope.ServiceProvider.GetRequiredService<IMlPredictionService>();
                var classifier = scope.ServiceProvider.GetRequiredService<IRiskClassifier>();
                var retryOpts = scope.ServiceProvider.GetRequiredService<IOptions<CheckInRetryOptions>>();
                var handler = new RetryCheckInCommandHandler(uow, ml, classifier, retryOpts);

                await startGate.Task;
                return await handler.Handle(new RetryCheckInCommand(userId, checkInId), CancellationToken.None);
            }

            var task1 = Task.Run(ExecuteRetryInOwnScopeAsync);
            var task2 = Task.Run(ExecuteRetryInOwnScopeAsync);
            startGate.SetResult();

            var results = await Task.WhenAll(task1, task2);

            var succeeded = results.Where(r => r.IsSuccess && r.StatusCode == 200).ToList();
            var conflicted = results.Where(r => !r.IsSuccess && r.StatusCode == 409).ToList();

            // Exactly one succeeds (200 OK), the other gets 409 Conflict
            Assert.Single(succeeded);
            Assert.Single(conflicted);
            Assert.Equal(1, mlCallCount);
            Assert.Equal("Completed", succeeded[0].Data!.ProcessingStatus);
            Assert.Equal(2, succeeded[0].Data!.AttemptCount);
            Assert.Equal("High", succeeded[0].Data!.Prediction!.RiskLevel);

            // Verify actual SQL Server persisted state from a fresh DbContext
            using var verifyScope = serviceProvider.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            var dbCheckIn = await verifyDb.CheckIns
                .AsNoTracking()
                .SingleAsync(c => c.Id == checkInId);
            var dbSnapshots = await verifyDb.CheckInProfileSnapshots
                .AsNoTracking()
                .Where(s => s.CheckInId == checkInId)
                .ToListAsync();
            var dbAttempts = await verifyDb.PredictionAttempts
                .AsNoTracking()
                .Where(a => a.CheckInId == checkInId)
                .OrderBy(a => a.AttemptNumber)
                .ToListAsync();
            var dbPredictions = await verifyDb.Predictions
                .AsNoTracking()
                .Include(p => p.Explanations)
                .Where(p => p.CheckInId == checkInId)
                .ToListAsync();

            Assert.Equal(ProcessingStatus.Completed, dbCheckIn.ProcessingStatus);
            Assert.Equal(2, dbCheckIn.AttemptCount);
            Assert.Null(dbCheckIn.LastErrorCode);
            Assert.NotNull(dbCheckIn.ProcessingCompletedAtUtc);

            Assert.Single(dbSnapshots);

            // Exactly 2 attempts: Attempt 1 preserved untouched, Attempt 2 Succeeded
            Assert.Equal(2, dbAttempts.Count);
            Assert.Equal(1, dbAttempts[0].AttemptNumber);
            Assert.Equal(PredictionAttemptOutcome.Failed, dbAttempts[0].Outcome);
            Assert.Equal("ML_UNAVAILABLE", dbAttempts[0].ErrorCode);
            Assert.Equal(503, dbAttempts[0].HttpStatusCode);
            Assert.Equal(attempt1Started, dbAttempts[0].StartedAtUtc);
            Assert.Equal(attempt1Completed, dbAttempts[0].CompletedAtUtc);

            Assert.Equal(2, dbAttempts[1].AttemptNumber);
            Assert.Equal(PredictionAttemptOutcome.Succeeded, dbAttempts[1].Outcome);
            Assert.Equal(200, dbAttempts[1].HttpStatusCode);
            Assert.Null(dbAttempts[1].ErrorCode);
            Assert.Equal("ExtraTreesRegressor", dbAttempts[1].ModelName);
            Assert.Equal("1.0", dbAttempts[1].ModelVersion);
            Assert.NotNull(dbAttempts[1].CompletedAtUtc);

            // Exactly 1 Prediction with RiskLevel and 6 SHAP explanations
            var dbPrediction = Assert.Single(dbPredictions);
            Assert.Equal(0.72, dbPrediction.BurnRateScore, precision: 6);
            Assert.Equal(RiskLevel.High, dbPrediction.RiskLevel);
            Assert.Equal(6, dbPrediction.Explanations.Count);
        }
        finally
        {
            await CleanupTestDataAsync(serviceProvider, userId, checkInId);
        }
    }

    [Fact]
    public async Task SqlServer_RetryFlow_CommitsClaimBeforeMlCall_AndHandlesFailedRetryAndLimitsEndToEnd()
    {
        ApplicationDbContext? activeDbContext = null;
        bool? transactionWasOpenDuringMlCall = null;
        ProcessingStatus? dbStatusVisibleDuringMlCall = null;
        int? dbAttemptCountVisibleDuringMlCall = null;

        IServiceProvider? providerRef = null;
        Guid trackedCheckInId = Guid.Empty;

        var mlService = new CountingMlPredictionService(async _ =>
        {
            // Verify the handler's DbContext has NO open transaction during the HTTP call
            transactionWasOpenDuringMlCall = activeDbContext?.Database.CurrentTransaction is not null;

            // Verify from a completely separate DbContext that Transaction 1 already committed
            // (Processing + AttemptCount = 2 visible in SQL Server BEFORE ML finishes)
            using var observerScope = providerRef!.CreateScope();
            var observerDb = observerScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var row = await observerDb.CheckIns.AsNoTracking().SingleAsync(c => c.Id == trackedCheckInId);
            dbStatusVisibleDuringMlCall = row.ProcessingStatus;
            dbAttemptCountVisibleDuringMlCall = row.AttemptCount;

            return MlPredictionCallResult.Failure("ML_TIMEOUT", isRetryable: true, httpStatusCode: null);
        });

        await using var serviceProvider = BuildRealServiceProvider(mlService, maxAttempts: 2);
        providerRef = serviceProvider;

        var (userId, checkInId, _, _) = await SeedFailedCheckInAsync(serviceProvider);
        trackedCheckInId = checkInId;

        try
        {
            // Retry 1 (Attempt 2 of 2) -> ML fails with ML_TIMEOUT -> returns 200 OK with Failed state
            using (var scope = serviceProvider.CreateScope())
            {
                activeDbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var handler = new RetryCheckInCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IMlPredictionService>(),
                    scope.ServiceProvider.GetRequiredService<IRiskClassifier>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<CheckInRetryOptions>>());

                var failedRetryResult = await handler.Handle(new RetryCheckInCommand(userId, checkInId), CancellationToken.None);

                Assert.True(failedRetryResult.IsSuccess);
                Assert.Equal(200, failedRetryResult.StatusCode);
                Assert.Equal("Failed", failedRetryResult.Data!.ProcessingStatus);
                Assert.Equal(2, failedRetryResult.Data.AttemptCount);
                Assert.Equal("ML_TIMEOUT", failedRetryResult.Data.LastErrorCode);
                Assert.Null(failedRetryResult.Data.Prediction);
            }

            // Prove Transaction 1 committed BEFORE the ML call and NO transaction was open during the ML call
            Assert.False(transactionWasOpenDuringMlCall);
            Assert.Equal(ProcessingStatus.Processing, dbStatusVisibleDuringMlCall);
            Assert.Equal(2, dbAttemptCountVisibleDuringMlCall);

            // Retry 2 (AttemptCount == MaxAttempts == 2) -> 409 Conflict (retry limit reached)
            using (var scope = serviceProvider.CreateScope())
            {
                var handler = new RetryCheckInCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IMlPredictionService>(),
                    scope.ServiceProvider.GetRequiredService<IRiskClassifier>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<CheckInRetryOptions>>());

                var limitResult = await handler.Handle(new RetryCheckInCommand(userId, checkInId), CancellationToken.None);
                Assert.False(limitResult.IsSuccess);
                Assert.Equal(409, limitResult.StatusCode);

                // Cross-user access -> 404 Not Found
                var crossUserResult = await handler.Handle(new RetryCheckInCommand("other-user-id", checkInId), CancellationToken.None);
                Assert.False(crossUserResult.IsSuccess);
                Assert.Equal(404, crossUserResult.StatusCode);
            }

            // Verify persisted DB state: still Failed, AttemptCount = 2, 2 PredictionAttempts, 0 Predictions
            using var verifyScope = serviceProvider.CreateScope();
            var verifyDb = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var dbCheckIn = await verifyDb.CheckIns.AsNoTracking().SingleAsync(c => c.Id == checkInId);
            var dbAttempts = await verifyDb.PredictionAttempts
                .AsNoTracking()
                .Where(a => a.CheckInId == checkInId)
                .OrderBy(a => a.AttemptNumber)
                .ToListAsync();

            Assert.Equal(ProcessingStatus.Failed, dbCheckIn.ProcessingStatus);
            Assert.Equal(2, dbCheckIn.AttemptCount);
            Assert.Equal("ML_TIMEOUT", dbCheckIn.LastErrorCode);
            Assert.Equal(2, dbAttempts.Count);
            Assert.Equal(PredictionAttemptOutcome.Failed, dbAttempts[1].Outcome);
            Assert.Equal("ML_TIMEOUT", dbAttempts[1].ErrorCode);
            Assert.Empty(await verifyDb.Predictions.AsNoTracking().Where(p => p.CheckInId == checkInId).ToListAsync());
        }
        finally
        {
            await CleanupTestDataAsync(serviceProvider, userId, checkInId);
        }
    }

    private sealed class CountingMlPredictionService : IMlPredictionService
    {
        private readonly Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> _callback;

        public CountingMlPredictionService(Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> callback)
        {
            _callback = callback;
        }

        public Task<MlPredictionCallResult> PredictAsync(
            MlPredictionRequestDto request,
            CancellationToken cancellationToken = default) =>
            _callback(request);
    }
}
