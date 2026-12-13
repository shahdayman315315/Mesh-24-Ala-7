using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;
using Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure;
using Mesh247.Infrastructure.Persistence.Data;
using Mesh247.Infrastructure.Services.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Features.CheckIns;

public sealed class CheckInDailyLimitTests
{
    private const string LocalDbConnectionString =
        "Server=(localdb)\\MSSQLLocalDB;Database=Mesh247Db;Trusted_Connection=True;MultipleActiveResultSets=True;TrustServerCertificate=True;";

    private static ServiceProvider BuildServiceProvider(
        IMlPredictionService mlService,
        IAppClock clock)
    {
        var configValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = LocalDbConnectionString,
            ["JwtSettings:SecretKey"] = "TestOnlySecretKeyForDailyLimitVerification1234567890",
            ["JwtSettings:Issuer"] = "Mesh247.Test",
            ["JwtSettings:Audience"] = "Mesh247.Test",
            ["JwtSettings:DurationInMinutes"] = "60",
            ["JwtSettings:RefreshTokenDurationInDays"] = "7",
            ["MlService:BaseUrl"] = "http://localhost:8000",
            ["MlService:ApiKey"] = "",
            ["MlService:TimeoutSeconds"] = "30",
            ["RiskClassification:LowMaximum"] = "0.33",
            ["RiskClassification:ModerateMaximum"] = "0.66",
            ["CheckInRetry:MaxAttempts"] = "3",
            ["PasswordResetOtp:ExpiryMinutes"] = "5",
            ["PasswordResetOtp:MaxVerificationAttempts"] = "5",
            ["PasswordResetOtp:ResendCooldownSeconds"] = "60",
            ["ApplicationTime:TimeZoneId"] = "Africa/Cairo"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructureServices(configuration);

        var existingMl = services.FirstOrDefault(d => d.ServiceType == typeof(IMlPredictionService));
        if (existingMl is not null) services.Remove(existingMl);
        services.AddSingleton(mlService);

        var existingClock = services.FirstOrDefault(d => d.ServiceType == typeof(IAppClock));
        if (existingClock is not null) services.Remove(existingClock);
        services.AddSingleton(clock);

        return services.BuildServiceProvider();
    }

    private static MlPredictionResponseDto CreateSuccessMlResponse(double score = 0.50) => new()
    {
        Prediction = score,
        ModelName = "ExtraTreesRegressor",
        ModelVersion = "1.0",
        ExplanationStatus = "available",
        Explanations =
        [
            new MlExplanationItemDto { Feature = "Mental Fatigue Score", ShapValue = 0.15, Direction = "increases_prediction" }
        ],
        ImputedFeatures = [],
        Note = "SHAP values explain model predictions and do not establish causality."
    };

    private static async Task<string> CreateUserWithProfileAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userId = $"daily-test-{Guid.NewGuid():N}";

        db.Users.Add(new ApplicationUser
        {
            Id = userId,
            FullName = "Daily Limit Test User",
            UserName = $"{userId}@test.local",
            NormalizedUserName = $"{userId}@TEST.LOCAL",
            Email = $"{userId}@test.local",
            NormalizedEmail = $"{userId}@TEST.LOCAL",
            SecurityStamp = Guid.NewGuid().ToString("N")
        });

        db.WorkProfiles.Add(new WorkProfile
        {
            UserId = userId,
            Gender = Gender.Female,
            CompanyType = CompanyType.Product,
            Designation = 2,
            WorkHoursPerDay = 8.0m,
            WfhSetupAvailable = true
        });

        await db.SaveChangesAsync();
        return userId;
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
                await db.PredictionExplanations.Where(e => predictionIds.Contains(e.PredictionId)).ExecuteDeleteAsync();
                await db.Predictions.Where(p => checkInIds.Contains(p.CheckInId)).ExecuteDeleteAsync();
            }

            await db.PredictionAttempts.Where(a => checkInIds.Contains(a.CheckInId)).ExecuteDeleteAsync();
            await db.CheckInProfileSnapshots.Where(s => checkInIds.Contains(s.CheckInId)).ExecuteDeleteAsync();
            await db.CheckIns.Where(c => checkInIds.Contains(c.Id)).ExecuteDeleteAsync();
        }

        await db.WorkProfiles.Where(w => userIds.Contains(w.UserId)).ExecuteDeleteAsync();
        await db.Users.Where(u => userIds.Contains(u.Id)).ExecuteDeleteAsync();
    }

    private static async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.CheckIns.CheckInResponseDto>> SubmitAsync(
        IServiceProvider sp,
        string userId,
        double fatigue = 6.0,
        int allocation = 6)
    {
        using var scope = sp.CreateScope();
        var handler = new SubmitCheckInCommandHandler(
            scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            scope.ServiceProvider.GetRequiredService<IMlPredictionService>(),
            scope.ServiceProvider.GetRequiredService<IRiskClassifier>(),
            scope.ServiceProvider.GetRequiredService<IAppClock>());

        return await handler.Handle(new SubmitCheckInCommand(userId, fatigue, allocation), CancellationToken.None);
    }

    [Fact]
    public async Task DailyLimit_FirstSucceeds_SecondSameDayReturns409_NextDayAndEgyptMidnightBoundarySucceed()
    {
        // Winter in Egypt is UTC+2:
        // 2026-12-13 10:00:00 UTC = 2026-12-13 12:00:00 Cairo (Dec 13)
        // 2026-12-13 21:59:59 UTC = 2026-12-13 23:59:59 Cairo (still Dec 13!)
        // 2026-12-13 22:00:00 UTC = 2026-12-14 00:00:00 Cairo (next calendar day Dec 14!)
        var clock = new AdjustableCairoClock(new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc));
        var mlService = new DelegateMlService(_ => Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200)));

        await using var sp = BuildServiceProvider(mlService, clock);
        var userA = await CreateUserWithProfileAsync(sp);
        var userB = await CreateUserWithProfileAsync(sp);

        try
        {
            // 1. First Check-in of the day succeeds (201)
            var first = await SubmitAsync(sp, userA);
            Assert.True(first.IsSuccess);
            Assert.Equal(201, first.StatusCode);

            // 2. Second Check-in at 23:59:59 Cairo (21:59:59 UTC) is still the SAME Egypt day -> 409 Conflict
            clock.UtcNow = new DateTime(2026, 12, 13, 21, 59, 59, DateTimeKind.Utc);
            var secondSameDay = await SubmitAsync(sp, userA);
            Assert.False(secondSameDay.IsSuccess);
            Assert.Equal(409, secondSameDay.StatusCode);
            Assert.Contains("already submitted", secondSameDay.ErrorDetail!, StringComparison.OrdinalIgnoreCase);

            // 3. Different user (User B) CAN submit on the same Egypt day -> 201
            var userBFirst = await SubmitAsync(sp, userB);
            Assert.True(userBFirst.IsSuccess);
            Assert.Equal(201, userBFirst.StatusCode);

            // 4. At 00:00:00 Cairo next day (2026-12-13 22:00:00 UTC) -> User A CAN submit again -> 201
            clock.UtcNow = new DateTime(2026, 12, 13, 22, 0, 0, DateTimeKind.Utc);
            var nextDay = await SubmitAsync(sp, userA);
            Assert.True(nextDay.IsSuccess);
            Assert.Equal(201, nextDay.StatusCode);

            // Verify stored SubmissionDateLocal values in SQL Server
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userADates = await db.CheckIns
                .AsNoTracking()
                .Where(c => c.UserId == userA)
                .OrderBy(c => c.SubmittedAtUtc)
                .Select(c => c.SubmissionDateLocal)
                .ToListAsync();

            Assert.Equal(new DateOnly?[] { new DateOnly(2026, 12, 13), new DateOnly(2026, 12, 14) }, userADates);
        }
        finally
        {
            await CleanupUsersAsync(sp, userA, userB);
        }
    }

    [Fact]
    public async Task DailyLimit_FailedCheckInBlocksNewSubmissionSameDay_ButRetryRemainsAllowed()
    {
        var clock = new AdjustableCairoClock(new DateTime(2026, 12, 13, 12, 0, 0, DateTimeKind.Utc));
        var shouldSucceed = false;
        var mlService = new DelegateMlService(_ =>
            Task.FromResult(shouldSucceed
                ? MlPredictionCallResult.Success(CreateSuccessMlResponse(0.60), 200)
                : MlPredictionCallResult.Failure("ML_UNAVAILABLE", isRetryable: true, httpStatusCode: 503)));

        await using var sp = BuildServiceProvider(mlService, clock);
        var userId = await CreateUserWithProfileAsync(sp);

        try
        {
            // Initial submission persists Check-in with Failed status (201)
            var first = await SubmitAsync(sp, userId);
            Assert.True(first.IsSuccess);
            Assert.Equal(201, first.StatusCode);
            Assert.Equal("Failed", first.Data!.ProcessingStatus);

            // Another NEW submission on the same day is blocked (409) even though previous Check-in is Failed
            var secondNew = await SubmitAsync(sp, userId);
            Assert.False(secondNew.IsSuccess);
            Assert.Equal(409, secondNew.StatusCode);

            // Retrying the existing Failed Check-in DOES succeed (200 OK) without creating a new Check-in
            shouldSucceed = true;
            using (var scope = sp.CreateScope())
            {
                var retryHandler = new RetryCheckInCommandHandler(
                    scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                    scope.ServiceProvider.GetRequiredService<IMlPredictionService>(),
                    scope.ServiceProvider.GetRequiredService<IRiskClassifier>(),
                    scope.ServiceProvider.GetRequiredService<IOptions<CheckInRetryOptions>>());

                var retryResult = await retryHandler.Handle(
                    new RetryCheckInCommand(userId, first.Data.CheckInId),
                    CancellationToken.None);

                Assert.True(retryResult.IsSuccess);
                Assert.Equal(200, retryResult.StatusCode);
                Assert.Equal("Completed", retryResult.Data!.ProcessingStatus);
                Assert.Equal(first.Data.CheckInId, retryResult.Data.CheckInId);
            }

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            Assert.Equal(1, await db.CheckIns.CountAsync(c => c.UserId == userId));
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Theory]
    [InlineData(ProcessingStatus.Pending)]
    [InlineData(ProcessingStatus.Processing)]
    public async Task DailyLimit_PendingOrProcessingCheckIn_BlocksSecondSubmissionSameDay(ProcessingStatus existingStatus)
    {
        var clock = new AdjustableCairoClock(new DateTime(2026, 12, 13, 14, 0, 0, DateTimeKind.Utc));
        var mlService = new DelegateMlService(_ => Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200)));

        await using var sp = BuildServiceProvider(mlService, clock);
        var userId = await CreateUserWithProfileAsync(sp);

        try
        {
            // Seed a Pending or Processing Check-in for today (Egypt date)
            using (var scope = sp.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var existing = new CheckIn
                {
                    UserId = userId,
                    SubmittedAtUtc = clock.UtcNow.AddMinutes(-5),
                    SubmissionDateLocal = clock.GetLocalDate(clock.UtcNow),
                    MentalFatigueScore = 5.0,
                    ResourceAllocation = 5,
                    ProcessingStatus = existingStatus,
                    AttemptCount = existingStatus == ProcessingStatus.Pending ? 0 : 1,
                    CreatedAtUtc = clock.UtcNow.AddMinutes(-5)
                };
                db.CheckIns.Add(existing);
                db.CheckInProfileSnapshots.Add(new CheckInProfileSnapshot
                {
                    CheckInId = existing.Id,
                    Gender = Gender.Female,
                    CompanyType = CompanyType.Product,
                    Designation = 2,
                    WorkHoursPerDay = 8.0m,
                    WfhSetupAvailable = true,
                    CapturedAtUtc = existing.SubmittedAtUtc
                });
                await db.SaveChangesAsync();
            }

            var blocked = await SubmitAsync(sp, userId);
            Assert.False(blocked.IsSuccess);
            Assert.Equal(409, blocked.StatusCode);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task SqlServer_ConcurrentSubmissionsSameDay_OnlyOneSucceeds_SecondReceives409()
    {
        var clock = new AdjustableCairoClock(new DateTime(2026, 12, 13, 15, 0, 0, DateTimeKind.Utc));
        var mlCalls = 0;
        var mlService = new DelegateMlService(async _ =>
        {
            Interlocked.Increment(ref mlCalls);
            await Task.Delay(30);
            return MlPredictionCallResult.Success(CreateSuccessMlResponse(0.45), 200);
        });

        await using var sp = BuildServiceProvider(mlService, clock);
        var userId = await CreateUserWithProfileAsync(sp);

        try
        {
            var startGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            async Task<Mesh247.Application.Common.Models.Result<Mesh247.Application.Dtos.CheckIns.CheckInResponseDto>> RunConcurrentSubmitAsync()
            {
                await startGate.Task;
                return await SubmitAsync(sp, userId, fatigue: 6.5, allocation: 7);
            }

            var t1 = Task.Run(RunConcurrentSubmitAsync);
            var t2 = Task.Run(RunConcurrentSubmitAsync);
            startGate.SetResult();

            var results = await Task.WhenAll(t1, t2);

            Assert.Single(results, r => r.IsSuccess && r.StatusCode == 201);
            Assert.Single(results, r => !r.IsSuccess && r.StatusCode == 409);
            Assert.Equal(1, mlCalls);

            using var verifyScope = sp.CreateScope();
            var db = verifyScope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var checkIns = await db.CheckIns.AsNoTracking().Where(c => c.UserId == userId).ToListAsync();
            var checkIn = Assert.Single(checkIns);
            Assert.Equal(1, await db.CheckInProfileSnapshots.CountAsync(s => s.CheckInId == checkIn.Id));
            Assert.Equal(1, await db.Predictions.CountAsync(p => p.CheckInId == checkIn.Id));
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public async Task DailyLimit_LegacyNullSubmissionDateLocal_BlocksInsideSameEgyptDay_AndAllowsOutsideEgyptDay()
    {
        // Egypt winter UTC+2:
        // Dec 13 Egypt day = [2026-12-12 22:00:00Z, 2026-12-13 22:00:00Z)
        // Dec 14 Egypt day = [2026-12-13 22:00:00Z, 2026-12-14 22:00:00Z)
        var clock = new AdjustableCairoClock(new DateTime(2026, 12, 13, 18, 0, 0, DateTimeKind.Utc));
        var mlService = new DelegateMlService(_ => Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200)));

        await using var sp = BuildServiceProvider(mlService, clock);
        var userId = await CreateUserWithProfileAsync(sp);

        try
        {
            // Seed a legacy Check-in with SubmissionDateLocal = NULL inside Dec 13 Egypt day (2026-12-12 22:05:00Z = Dec 13 00:05 Cairo)
            using (var scope = sp.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var legacyCheckIn = new CheckIn
                {
                    UserId = userId,
                    SubmittedAtUtc = new DateTime(2026, 12, 12, 22, 5, 0, DateTimeKind.Utc),
                    SubmissionDateLocal = null,
                    MentalFatigueScore = 5.0,
                    ResourceAllocation = 5,
                    ProcessingStatus = ProcessingStatus.Completed,
                    AttemptCount = 1,
                    CreatedAtUtc = new DateTime(2026, 12, 12, 22, 5, 0, DateTimeKind.Utc)
                };
                db.CheckIns.Add(legacyCheckIn);
                db.CheckInProfileSnapshots.Add(new CheckInProfileSnapshot
                {
                    CheckInId = legacyCheckIn.Id,
                    Gender = Gender.Female,
                    CompanyType = CompanyType.Product,
                    Designation = 2,
                    WorkHoursPerDay = 8.0m,
                    WfhSetupAvailable = true,
                    CapturedAtUtc = legacyCheckIn.SubmittedAtUtc
                });
                await db.SaveChangesAsync();
            }

            // 1. Same Egypt day (Dec 13 23:59:59 Cairo = 21:59:59 UTC) -> MUST be blocked (409) despite NULL SubmissionDateLocal!
            clock.UtcNow = new DateTime(2026, 12, 13, 21, 59, 59, DateTimeKind.Utc);
            var blockedSameDay = await SubmitAsync(sp, userId);
            Assert.False(blockedSameDay.IsSuccess);
            Assert.Equal(409, blockedSameDay.StatusCode);

            // 2. Next Egypt day (Dec 14 00:00:00 Cairo = 2026-12-13 22:00:00 UTC) -> legacy Dec 13 NULL row is outside Dec 14 -> allowed (201)!
            clock.UtcNow = new DateTime(2026, 12, 13, 22, 0, 0, DateTimeKind.Utc);
            var allowedNextDay = await SubmitAsync(sp, userId);
            Assert.True(allowedNextDay.IsSuccess);
            Assert.Equal(201, allowedNextDay.StatusCode);
        }
        finally
        {
            await CleanupUsersAsync(sp, userId);
        }
    }

    [Fact]
    public void AppClock_GetUtcBoundsForLocalDate_HandlesEgyptWinterSummerAndDstTransitionDays()
    {
        var clock = new AppClock(Options.Create(new ApplicationTimeOptions { TimeZoneId = "Africa/Cairo" }));

        // Winter day (UTC+2, 24 hours)
        var (winterStart, winterEnd) = clock.GetUtcBoundsForLocalDate(new DateOnly(2026, 12, 13));
        Assert.Equal(new DateTime(2026, 12, 12, 22, 0, 0, DateTimeKind.Utc), winterStart);
        Assert.Equal(new DateTime(2026, 12, 13, 22, 0, 0, DateTimeKind.Utc), winterEnd);
        Assert.Equal(TimeSpan.FromHours(24), winterEnd - winterStart);

        // Summer DST day (UTC+3, 24 hours)
        var (summerStart, summerEnd) = clock.GetUtcBoundsForLocalDate(new DateOnly(2026, 7, 15));
        Assert.Equal(new DateTime(2026, 7, 14, 21, 0, 0, DateTimeKind.Utc), summerStart);
        Assert.Equal(new DateTime(2026, 7, 15, 21, 0, 0, DateTimeKind.Utc), summerEnd);
        Assert.Equal(TimeSpan.FromHours(24), summerEnd - summerStart);

        // Verify continuous zero-gap partition across an entire year including Egypt DST spring-forward (23h) & fall-back (25h)
        var prevEnd = clock.GetUtcBoundsForLocalDate(new DateOnly(2026, 1, 1)).StartUtc;
        var seen23HourDay = false;
        var seen25HourDay = false;

        for (var day = new DateOnly(2026, 1, 1); day <= new DateOnly(2026, 12, 31); day = day.AddDays(1))
        {
            var (start, end) = clock.GetUtcBoundsForLocalDate(day);
            Assert.Equal(DateTimeKind.Utc, start.Kind);
            Assert.Equal(DateTimeKind.Utc, end.Kind);
            Assert.Equal(prevEnd, start);
            Assert.True(end > start);

            var duration = end - start;
            if (duration == TimeSpan.FromHours(23)) seen23HourDay = true;
            if (duration == TimeSpan.FromHours(25)) seen25HourDay = true;
            prevEnd = end;
        }

        Assert.True(seen23HourDay, "Expected a 23-hour Egypt DST spring-forward day in 2026.");
        Assert.True(seen25HourDay, "Expected a 25-hour Egypt DST fall-back day in 2026.");
    }

    private sealed class AdjustableCairoClock : IAppClock
    {
        private readonly AppClock _inner = new(Options.Create(new ApplicationTimeOptions { TimeZoneId = "Africa/Cairo" }));

        public AdjustableCairoClock(DateTime initialUtc)
        {
            UtcNow = initialUtc;
        }

        public DateTime UtcNow { get; set; }

        public DateOnly GetLocalDate(DateTime utcDateTime) => _inner.GetLocalDate(utcDateTime);

        public (DateTime StartUtc, DateTime EndUtc) GetUtcBoundsForLocalDate(DateOnly localDate) =>
            _inner.GetUtcBoundsForLocalDate(localDate);
    }

    private sealed class DelegateMlService : IMlPredictionService
    {
        private readonly Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> _callback;

        public DelegateMlService(Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> callback)
        {
            _callback = callback;
        }

        public Task<MlPredictionCallResult> PredictAsync(
            MlPredictionRequestDto request,
            CancellationToken cancellationToken = default) =>
            _callback(request);
    }
}
