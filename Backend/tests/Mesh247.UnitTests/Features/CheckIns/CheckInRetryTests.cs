using System.Linq.Expressions;
using System.Text.Json;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;
using Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;
using Mesh247.Application.Features.CheckIns.Queries.GetCheckInById;
using Mesh247.Application.Features.CheckIns.Queries.GetCheckInHistory;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure.Services.RiskClassification;
using Mesh247.Infrastructure.Services.Time;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Features.CheckIns;

public sealed class CheckInRetryTests
{
    private static IRiskClassifier CreateDefaultRiskClassifier() =>
        new RiskClassifier(Options.Create(new RiskClassificationOptions
        {
            LowMaximum = 0.33,
            ModerateMaximum = 0.66
        }));

    private static IAppClock CreateDefaultClock() =>
        new AppClock(Options.Create(new ApplicationTimeOptions { TimeZoneId = "Africa/Cairo" }));

    private static IOptions<CheckInRetryOptions> CreateRetryOptions(int maxAttempts = 3) =>
        Options.Create(new CheckInRetryOptions { MaxAttempts = maxAttempts });

    private static WorkProfile CreateOriginalProfile(string userId) => new()
    {
        UserId = userId,
        Gender = Gender.Female,
        CompanyType = CompanyType.Product,
        Designation = 2,
        WorkHoursPerDay = 9.25m,
        WfhSetupAvailable = true
    };

    private static MlPredictionResponseDto CreateSuccessMlResponse(double score = 0.72) => new()
    {
        Prediction = score,
        ModelName = "ExtraTreesRegressor",
        ModelVersion = "1.0",
        ExplanationStatus = "available",
        Explanations =
        [
            new MlExplanationItemDto
            {
                Feature = "Mental Fatigue Score",
                ShapValue = 0.1812,
                Direction = "increases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Resource Allocation",
                ShapValue = 0.0940,
                Direction = "increases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "WFH Setup Available",
                ShapValue = -0.0210,
                Direction = "decreases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Designation",
                ShapValue = -0.0150,
                Direction = "decreases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Company Type",
                ShapValue = 0.0040,
                Direction = "increases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Gender",
                ShapValue = 0.0,
                Direction = "no_effect"
            }
        ],
        ImputedFeatures = ["gender"],
        Note = "SHAP values explain model predictions and do not establish causality."
    };

    private static async Task<Guid> SubmitFailedCheckInAsync(ThreadSafeFakeUnitOfWork uow, string userId = "user-a")
    {
        var failingMl = new FakeMlPredictionService(_ =>
            Task.FromResult(MlPredictionCallResult.Failure("ML_UNAVAILABLE", isRetryable: true, httpStatusCode: 503)));

        var submitHandler = new SubmitCheckInCommandHandler(uow, failingMl, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var submitResult = await submitHandler.Handle(new SubmitCheckInCommand(userId, 7.5, 8), CancellationToken.None);

        Assert.True(submitResult.IsSuccess);
        Assert.Equal(201, submitResult.StatusCode);
        Assert.Equal("Failed", submitResult.Data!.ProcessingStatus);
        Assert.Equal(1, submitResult.Data.AttemptCount);
        Assert.Null(submitResult.Data.Prediction);

        return submitResult.Data.CheckInId;
    }

    [Fact]
    public async Task Retry_WhenFailed_Succeeds_UsesOriginalAnswersAndSnapshot_EvenAfterWorkProfileChanges()
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        var profile = CreateOriginalProfile("user-a");
        uow.WorkProfilesStore.Add(profile);

        var checkInId = await SubmitFailedCheckInAsync(uow);
        var originalCheckIn = Assert.Single(uow.CheckInsStore);
        var originalSnapshot = Assert.Single(uow.SnapshotsStore);
        var firstAttempt = Assert.Single(uow.AttemptsStore);
        var originalSubmittedAtUtc = originalCheckIn.SubmittedAtUtc;
        var originalCapturedAtUtc = originalSnapshot.CapturedAtUtc;
        var firstAttemptCompletedAtUtc = firstAttempt.CompletedAtUtc;

        // Mutate user's current WorkProfile AFTER submission — retry MUST NOT use these new values!
        profile.Gender = Gender.Male;
        profile.CompanyType = CompanyType.Service;
        profile.Designation = 5;
        profile.WorkHoursPerDay = 12.0m;
        profile.WfhSetupAvailable = false;

        MlPredictionRequestDto? capturedRetryRequest = null;
        bool wasInTransactionDuringMlCall = false;

        var successMl = new FakeMlPredictionService(req =>
        {
            capturedRetryRequest = req;
            wasInTransactionDuringMlCall = uow.IsInTransaction;
            return Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(0.72), 200));
        });

        var retryHandler = new RetryCheckInCommandHandler(
            uow,
            successMl,
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(3));

        var retryResult = await retryHandler.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None);

        // HTTP 200 OK with updated result
        Assert.True(retryResult.IsSuccess);
        Assert.Equal(200, retryResult.StatusCode);
        Assert.False(wasInTransactionDuringMlCall);

        // Verify ML request used exact ORIGINAL CheckIn answers and ORIGINAL immutable snapshot
        Assert.NotNull(capturedRetryRequest);
        var serializedRequest = JsonSerializer.Serialize(capturedRetryRequest);
        Assert.DoesNotContain("work_hours", serializedRequest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("user-a", serializedRequest, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Female", capturedRetryRequest!.Gender);
        Assert.Equal("Product", capturedRetryRequest.CompanyType);
        Assert.Equal("Yes", capturedRetryRequest.WfhSetupAvailable);
        Assert.Equal(2, capturedRetryRequest.Designation);
        Assert.Equal(8, capturedRetryRequest.ResourceAllocation);
        Assert.Equal(7.5, capturedRetryRequest.MentalFatigueScore);

        // Verify NO duplicate CheckIn or Snapshot created, and original timestamps/values unchanged
        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        var savedSnapshot = Assert.Single(uow.SnapshotsStore);
        Assert.Equal(checkInId, savedCheckIn.Id);
        Assert.Equal(originalSubmittedAtUtc, savedCheckIn.SubmittedAtUtc);
        Assert.Equal(7.5, savedCheckIn.MentalFatigueScore);
        Assert.Equal(8, savedCheckIn.ResourceAllocation);
        Assert.Equal(ProcessingStatus.Completed, savedCheckIn.ProcessingStatus);
        Assert.Equal(2, savedCheckIn.AttemptCount);
        Assert.Null(savedCheckIn.LastErrorCode);
        Assert.NotNull(savedCheckIn.ProcessingCompletedAtUtc);

        Assert.Equal(originalCapturedAtUtc, savedSnapshot.CapturedAtUtc);
        Assert.Equal(Gender.Female, savedSnapshot.Gender);
        Assert.Equal(CompanyType.Product, savedSnapshot.CompanyType);
        Assert.Equal(2, savedSnapshot.Designation);
        Assert.True(savedSnapshot.WfhSetupAvailable);
        Assert.Equal(9.25m, savedSnapshot.WorkHoursPerDay);

        // Verify Attempt 1 preserved unchanged & Attempt 2 created with Succeeded
        Assert.Equal(2, uow.AttemptsStore.Count);
        var attempt1 = uow.AttemptsStore.Single(a => a.AttemptNumber == 1);
        var attempt2 = uow.AttemptsStore.Single(a => a.AttemptNumber == 2);

        Assert.Equal(PredictionAttemptOutcome.Failed, attempt1.Outcome);
        Assert.Equal("ML_UNAVAILABLE", attempt1.ErrorCode);
        Assert.Equal(503, attempt1.HttpStatusCode);
        Assert.Equal(firstAttemptCompletedAtUtc, attempt1.CompletedAtUtc);

        Assert.Equal(PredictionAttemptOutcome.Succeeded, attempt2.Outcome);
        Assert.Null(attempt2.ErrorCode);
        Assert.Equal(200, attempt2.HttpStatusCode);
        Assert.Equal("ExtraTreesRegressor", attempt2.ModelName);
        Assert.Equal("1.0", attempt2.ModelVersion);
        Assert.NotNull(attempt2.CompletedAtUtc);

        // Verify Prediction & SHAP explanations persisted and returned
        var savedPrediction = Assert.Single(uow.PredictionsStore);
        Assert.Equal(checkInId, savedPrediction.CheckInId);
        Assert.Equal(0.72, savedPrediction.BurnRateScore, precision: 6);
        Assert.Equal(RiskLevel.High, savedPrediction.RiskLevel);
        Assert.Equal(6, savedPrediction.Explanations.Count);

        var dto = retryResult.Data!;
        Assert.Equal(checkInId, dto.CheckInId);
        Assert.Equal("Completed", dto.ProcessingStatus);
        Assert.Equal(2, dto.AttemptCount);
        Assert.Null(dto.LastErrorCode);
        Assert.NotNull(dto.Prediction);
        Assert.Equal("High", dto.Prediction!.RiskLevel);
        Assert.Equal(6, dto.Prediction.Explanations.Count);
        Assert.Equal("Mental Fatigue Score", dto.Prediction.Explanations[0].Feature);
        Assert.Equal("Mental Fatigue", dto.Prediction.Explanations[0].DisplayName);

        // Verify existing GET by ID and GET history reflect the completed prediction
        var getById = await new GetCheckInByIdQueryHandler(uow).Handle(
            new GetCheckInByIdQuery("user-a", checkInId),
            CancellationToken.None);
        Assert.True(getById.IsSuccess);
        Assert.Equal("Completed", getById.Data!.ProcessingStatus);
        Assert.Equal(2, getById.Data.AttemptCount);
        Assert.Equal("High", getById.Data.Prediction!.RiskLevel);

        var history = await new GetCheckInHistoryQueryHandler(uow).Handle(
            new GetCheckInHistoryQuery("user-a"),
            CancellationToken.None);
        Assert.True(history.IsSuccess);
        var historyItem = Assert.Single(history.Data!.Items);
        Assert.Equal("Completed", historyItem.ProcessingStatus);
        Assert.Equal(0.72, historyItem.BurnRateScore!.Value, precision: 6);
        Assert.Equal("High", historyItem.RiskLevel);
    }

    [Fact]
    public async Task Retry_WhenMlFailsAgain_PreservesCheckInAndSnapshot_CreatesAttempt2WithSanitizedError()
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateOriginalProfile("user-a"));
        var checkInId = await SubmitFailedCheckInAsync(uow);

        var timeoutMl = new FakeMlPredictionService(_ =>
            Task.FromResult(MlPredictionCallResult.Failure("ML_TIMEOUT", isRetryable: true, httpStatusCode: null)));

        var retryHandler = new RetryCheckInCommandHandler(
            uow,
            timeoutMl,
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(3));

        var result = await retryHandler.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(200, result.StatusCode);
        Assert.Single(uow.CheckInsStore);
        Assert.Single(uow.SnapshotsStore);
        Assert.Empty(uow.PredictionsStore);

        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        Assert.Equal(ProcessingStatus.Failed, savedCheckIn.ProcessingStatus);
        Assert.Equal(2, savedCheckIn.AttemptCount);
        Assert.Equal("ML_TIMEOUT", savedCheckIn.LastErrorCode);

        Assert.Equal(2, uow.AttemptsStore.Count);
        var attempt1 = uow.AttemptsStore.Single(a => a.AttemptNumber == 1);
        var attempt2 = uow.AttemptsStore.Single(a => a.AttemptNumber == 2);
        Assert.Equal("ML_UNAVAILABLE", attempt1.ErrorCode);
        Assert.Equal(PredictionAttemptOutcome.Failed, attempt2.Outcome);
        Assert.Equal("ML_TIMEOUT", attempt2.ErrorCode);
        Assert.Null(attempt2.HttpStatusCode);

        Assert.Equal("Failed", result.Data!.ProcessingStatus);
        Assert.Equal(2, result.Data.AttemptCount);
        Assert.Equal("ML_TIMEOUT", result.Data.LastErrorCode);
        Assert.Null(result.Data.Prediction);
    }

    [Theory]
    [InlineData(ProcessingStatus.Completed)]
    [InlineData(ProcessingStatus.Processing)]
    [InlineData(ProcessingStatus.Pending)]
    public async Task Retry_WhenStatusIsNotFailed_Returns409Conflict_AndDoesNotCallMl(ProcessingStatus status)
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        var checkIn = new CheckIn
        {
            UserId = "user-a",
            MentalFatigueScore = 5.0,
            ResourceAllocation = 5,
            ProcessingStatus = status,
            AttemptCount = status == ProcessingStatus.Pending ? 0 : 1
        };
        var snapshot = new CheckInProfileSnapshot
        {
            CheckInId = checkIn.Id,
            Gender = Gender.Female,
            CompanyType = CompanyType.Product,
            Designation = 2,
            WorkHoursPerDay = 8.0m,
            WfhSetupAvailable = true
        };
        uow.CheckInsStore.Add(checkIn);
        uow.SnapshotsStore.Add(snapshot);

        var mlCalled = false;
        var mlService = new FakeMlPredictionService(_ =>
        {
            mlCalled = true;
            return Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200));
        });

        var retryHandler = new RetryCheckInCommandHandler(
            uow,
            mlService,
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(3));

        var result = await retryHandler.Handle(new RetryCheckInCommand("user-a", checkIn.Id), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(409, result.StatusCode);
        Assert.False(mlCalled);
        Assert.Empty(uow.AttemptsStore);
    }

    [Fact]
    public async Task Retry_WhenCrossUserOrNonExistent_Returns404NotFound()
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateOriginalProfile("user-a"));
        var checkInId = await SubmitFailedCheckInAsync(uow, "user-a");

        var mlCalled = false;
        var mlService = new FakeMlPredictionService(_ =>
        {
            mlCalled = true;
            return Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200));
        });

        var retryHandler = new RetryCheckInCommandHandler(
            uow,
            mlService,
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(3));

        var crossUserResult = await retryHandler.Handle(new RetryCheckInCommand("user-b", checkInId), CancellationToken.None);
        var missingResult = await retryHandler.Handle(new RetryCheckInCommand("user-a", Guid.NewGuid()), CancellationToken.None);

        Assert.False(crossUserResult.IsSuccess);
        Assert.Equal(404, crossUserResult.StatusCode);
        Assert.False(missingResult.IsSuccess);
        Assert.Equal(404, missingResult.StatusCode);
        Assert.False(mlCalled);
        Assert.Single(uow.AttemptsStore);
    }

    [Fact]
    public async Task Retry_WhenMaxAttemptsReached_Returns409Conflict_KeepsFailed_CreatesNoNewAttempt()
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateOriginalProfile("user-a"));
        var checkInId = await SubmitFailedCheckInAsync(uow); // Attempt 1 (Failed)

        var failingMl = new FakeMlPredictionService(_ =>
            Task.FromResult(MlPredictionCallResult.Failure("ML_SERVER_ERROR", isRetryable: true, httpStatusCode: 500)));

        var retryHandler = new RetryCheckInCommandHandler(
            uow,
            failingMl,
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(maxAttempts: 3));

        // Retry 1 -> Attempt 2 (Failed)
        var retry1 = await retryHandler.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None);
        Assert.True(retry1.IsSuccess);
        Assert.Equal(200, retry1.StatusCode);
        Assert.Equal(2, retry1.Data!.AttemptCount);

        // Retry 2 -> Attempt 3 (Failed)
        var retry2 = await retryHandler.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None);
        Assert.True(retry2.IsSuccess);
        Assert.Equal(200, retry2.StatusCode);
        Assert.Equal(3, retry2.Data!.AttemptCount);

        // Retry 3 -> Limit reached -> 409 Conflict
        var mlCalledOnBlockedRetry = false;
        var blockedHandler = new RetryCheckInCommandHandler(
            uow,
            new FakeMlPredictionService(_ =>
            {
                mlCalledOnBlockedRetry = true;
                return Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200));
            }),
            CreateDefaultRiskClassifier(),
            CreateRetryOptions(maxAttempts: 3));

        var retry3 = await blockedHandler.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None);

        Assert.False(retry3.IsSuccess);
        Assert.Equal(409, retry3.StatusCode);
        Assert.False(mlCalledOnBlockedRetry);

        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        Assert.Equal(ProcessingStatus.Failed, savedCheckIn.ProcessingStatus);
        Assert.Equal(3, savedCheckIn.AttemptCount);
        Assert.Equal(3, uow.AttemptsStore.Count);
        Assert.Empty(uow.PredictionsStore);
    }

    [Fact]
    public void RetryOptions_WithInvalidMaxAttempts_ThrowsInvalidOperationException()
    {
        var invalidOptions = new CheckInRetryOptions { MaxAttempts = 0 };
        Assert.False(invalidOptions.IsValid());

        Assert.Throws<InvalidOperationException>(() =>
            new RetryCheckInCommandHandler(
                new ThreadSafeFakeUnitOfWork(),
                new FakeMlPredictionService(_ => Task.FromResult(MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200))),
                CreateDefaultRiskClassifier(),
                Options.Create(invalidOptions)));
    }

    [Fact]
    public async Task Retry_TwoConcurrentRequests_OnlyOneClaimsAndCreatesAttemptAndPrediction_SecondGets409()
    {
        var uow = new ThreadSafeFakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateOriginalProfile("user-a"));
        var checkInId = await SubmitFailedCheckInAsync(uow); // Attempt 1 (Failed)

        // Barrier ensures both concurrent handlers pass the initial pre-check simultaneously
        // and race directly at Transaction 1's atomic TryClaimRetryAsync!
        var bothEnteredClaim = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var claimArrivals = 0;
        uow.OnBeforeClaimAsync = async () =>
        {
            if (Interlocked.Increment(ref claimArrivals) == 2)
            {
                bothEnteredClaim.TrySetResult();
            }

            await bothEnteredClaim.Task.WaitAsync(TimeSpan.FromSeconds(5));
        };

        var mlCallCount = 0;
        var mlService = new FakeMlPredictionService(async _ =>
        {
            Interlocked.Increment(ref mlCallCount);
            await Task.Delay(25);
            return MlPredictionCallResult.Success(CreateSuccessMlResponse(0.45), 200);
        });

        var handler1 = new RetryCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateRetryOptions(3));
        var handler2 = new RetryCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateRetryOptions(3));

        var results = await Task.WhenAll(
            handler1.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None),
            handler2.Handle(new RetryCheckInCommand("user-a", checkInId), CancellationToken.None));

        var succeeded = results.Where(r => r.IsSuccess && r.StatusCode == 200).ToList();
        var conflicted = results.Where(r => !r.IsSuccess && r.StatusCode == 409).ToList();

        Assert.Single(succeeded);
        Assert.Single(conflicted);
        Assert.Equal(1, mlCallCount);

        // Exactly 1 CheckIn, 1 Snapshot, 1 Prediction, and 2 total Attempts (initial #1 + single winning retry #2)
        Assert.Single(uow.CheckInsStore);
        Assert.Single(uow.SnapshotsStore);
        var prediction = Assert.Single(uow.PredictionsStore);
        Assert.Equal(RiskLevel.Moderate, prediction.RiskLevel);
        Assert.Equal(2, uow.AttemptsStore.Count);
        Assert.Equal([1, 2], uow.AttemptsStore.Select(a => a.AttemptNumber).OrderBy(n => n).ToArray());
    }

    private sealed class FakeMlPredictionService : IMlPredictionService
    {
        private readonly Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> _callback;

        public FakeMlPredictionService(Func<MlPredictionRequestDto, Task<MlPredictionCallResult>> callback)
        {
            _callback = callback;
        }

        public Task<MlPredictionCallResult> PredictAsync(
            MlPredictionRequestDto request,
            CancellationToken cancellationToken = default) =>
            _callback(request);
    }

    private sealed class ThreadSafeFakeUnitOfWork : IUnitOfWork
    {
        private readonly object _sync = new();
        private int _activeTransactions;

        public List<WorkProfile> WorkProfilesStore { get; } = [];
        public List<CheckIn> CheckInsStore { get; } = [];
        public List<CheckInProfileSnapshot> SnapshotsStore { get; } = [];
        public List<PredictionAttempt> AttemptsStore { get; } = [];
        public List<Prediction> PredictionsStore { get; } = [];

        public Func<Task>? OnBeforeClaimAsync { get; set; }
        public bool IsInTransaction => Volatile.Read(ref _activeTransactions) > 0;

        public IRefreshTokenRepository RefreshTokens => throw new NotImplementedException();
        public IPasswordResetOtpRepository PasswordResetOtps => throw new NotImplementedException();
        public IWorkProfileRepository WorkProfiles { get; }
        public ICheckInRepository CheckIns { get; }

        private readonly ThreadSafeInMemoryRepo<CheckInProfileSnapshot> _snapshotRepo;
        private readonly ThreadSafeInMemoryRepo<PredictionAttempt> _attemptRepo;
        private readonly ThreadSafeInMemoryRepo<Prediction> _predictionRepo;

        public ThreadSafeFakeUnitOfWork()
        {
            WorkProfiles = new FakeWorkProfileRepository(WorkProfilesStore, _sync);
            CheckIns = new ThreadSafeFakeCheckInRepository(CheckInsStore, SnapshotsStore, PredictionsStore, _sync, () => OnBeforeClaimAsync);
            _snapshotRepo = new ThreadSafeInMemoryRepo<CheckInProfileSnapshot>(SnapshotsStore, _sync);
            _attemptRepo = new ThreadSafeInMemoryRepo<PredictionAttempt>(
                AttemptsStore,
                _sync,
                (store, candidate) => store.Any(a => a.CheckInId == candidate.CheckInId && a.AttemptNumber == candidate.AttemptNumber));
            _predictionRepo = new ThreadSafeInMemoryRepo<Prediction>(
                PredictionsStore,
                _sync,
                (store, candidate) => store.Any(p => p.CheckInId == candidate.CheckInId));
        }

        public IRepository<TEntity> Repository<TEntity>() where TEntity : class
        {
            if (typeof(TEntity) == typeof(CheckInProfileSnapshot)) return (IRepository<TEntity>)_snapshotRepo;
            if (typeof(TEntity) == typeof(PredictionAttempt)) return (IRepository<TEntity>)_attemptRepo;
            if (typeof(TEntity) == typeof(Prediction)) return (IRepository<TEntity>)_predictionRepo;
            throw new NotSupportedException($"Repository for {typeof(TEntity).Name} is not configured.");
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public async Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _activeTransactions);
            try
            {
                await action(cancellationToken);
            }
            finally
            {
                Interlocked.Decrement(ref _activeTransactions);
            }
        }
    }

    private class ThreadSafeInMemoryRepo<T> : IRepository<T> where T : class
    {
        protected readonly List<T> Store;
        protected readonly object Sync;
        private readonly Func<List<T>, T, bool>? _isDuplicate;

        public ThreadSafeInMemoryRepo(List<T> store, object sync, Func<List<T>, T, bool>? isDuplicate = null)
        {
            Store = store;
            Sync = sync;
            _isDuplicate = isDuplicate;
        }

        public Task<T?> GetByIdAsync<TId>(TId id, CancellationToken cancellationToken = default) where TId : notnull =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<T>> GetAllAsync(bool disableTracking = true, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult<IReadOnlyList<T>>(Store.ToList());
            }
        }

        public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, bool disableTracking = true, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult<IReadOnlyList<T>>(Store.Where(predicate.Compile()).ToList());
            }
        }

        public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult(Store.Any(predicate.Compile()));
            }
        }

        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult(Store.Count(predicate.Compile()));
            }
        }

        public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                if (_isDuplicate?.Invoke(Store, entity) == true)
                {
                    throw new DuplicateRecordException("Unique constraint violation simulated.");
                }

                Store.Add(entity);
                return Task.FromResult(entity);
            }
        }

        public virtual void Update(T entity) { }

        public void Delete(T entity)
        {
            lock (Sync)
            {
                Store.Remove(entity);
            }
        }
    }

    private sealed class FakeWorkProfileRepository : ThreadSafeInMemoryRepo<WorkProfile>, IWorkProfileRepository
    {
        public FakeWorkProfileRepository(List<WorkProfile> store, object sync) : base(store, sync) { }

        public Task<WorkProfile?> GetByUserIdAsync(string userId, bool trackChanges = false, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult(Store.FirstOrDefault(w => w.UserId == userId));
            }
        }

        public Task<bool> ExistsByUserIdAsync(string userId, CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult(Store.Any(w => w.UserId == userId));
            }
        }
    }

    private sealed class ThreadSafeFakeCheckInRepository : ThreadSafeInMemoryRepo<CheckIn>, ICheckInRepository
    {
        private readonly List<CheckInProfileSnapshot> _snapshots;
        private readonly List<Prediction> _predictions;
        private readonly Func<Func<Task>?> _onBeforeClaimProvider;

        public ThreadSafeFakeCheckInRepository(
            List<CheckIn> store,
            List<CheckInProfileSnapshot> snapshots,
            List<Prediction> predictions,
            object sync,
            Func<Func<Task>?> onBeforeClaimProvider) : base(store, sync)
        {
            _snapshots = snapshots;
            _predictions = predictions;
            _onBeforeClaimProvider = onBeforeClaimProvider;
        }

        public override void Update(CheckIn entity)
        {
            lock (Sync)
            {
                var existing = Store.FirstOrDefault(c => c.Id == entity.Id);
                if (existing is not null && !ReferenceEquals(existing, entity))
                {
                    existing.ProcessingStatus = entity.ProcessingStatus;
                    existing.AttemptCount = entity.AttemptCount;
                    existing.LastProcessingAttemptAtUtc = entity.LastProcessingAttemptAtUtc;
                    existing.ProcessingCompletedAtUtc = entity.ProcessingCompletedAtUtc;
                    existing.LastErrorCode = entity.LastErrorCode;
                }
            }
        }

        public Task<(IReadOnlyList<CheckInHistoryReadModel> Items, int TotalCount)> GetPagedByUserIdAsync(
            string userId,
            ProcessingStatus? status,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                var filtered = Store.Where(c => c.UserId == userId);
                if (status.HasValue)
                {
                    filtered = filtered.Where(c => c.ProcessingStatus == status.Value);
                }

                var list = filtered
                    .OrderByDescending(c => c.SubmittedAtUtc)
                    .ThenByDescending(c => c.Id)
                    .ToList();

                var paged = list
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(c =>
                    {
                        var prediction = _predictions.FirstOrDefault(p => p.CheckInId == c.Id);
                        var topFactor = prediction?.Explanations
                            .Where(e => e.ShapValue != 0.0)
                            .OrderByDescending(e => Math.Abs(e.ShapValue))
                            .ThenBy(e => e.DisplayOrder)
                            .Select(e => e.FeatureName)
                            .FirstOrDefault();

                        return new CheckInHistoryReadModel(
                            c.Id,
                            c.SubmittedAtUtc,
                            c.MentalFatigueScore,
                            c.ResourceAllocation,
                            c.ProcessingStatus,
                            prediction?.BurnRateScore,
                            prediction?.RiskLevel,
                            topFactor);
                    })
                    .ToList();

                return Task.FromResult<(IReadOnlyList<CheckInHistoryReadModel>, int)>((paged, list.Count));
            }
        }

        public Task<CheckIn?> GetByIdAndUserIdWithSnapshotAsync(
            Guid checkInId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                var checkIn = Store.FirstOrDefault(c => c.Id == checkInId && c.UserId == userId);
                if (checkIn is null)
                {
                    return Task.FromResult<CheckIn?>(null);
                }

                var snapshot = _snapshots.FirstOrDefault(s => s.CheckInId == checkIn.Id);
                var prediction = _predictions.FirstOrDefault(p => p.CheckInId == checkIn.Id);

                return Task.FromResult<CheckIn?>(new CheckIn
                {
                    Id = checkIn.Id,
                    UserId = checkIn.UserId,
                    SubmittedAtUtc = checkIn.SubmittedAtUtc,
                    MentalFatigueScore = checkIn.MentalFatigueScore,
                    ResourceAllocation = checkIn.ResourceAllocation,
                    ProcessingStatus = checkIn.ProcessingStatus,
                    AttemptCount = checkIn.AttemptCount,
                    LastProcessingAttemptAtUtc = checkIn.LastProcessingAttemptAtUtc,
                    ProcessingCompletedAtUtc = checkIn.ProcessingCompletedAtUtc,
                    LastErrorCode = checkIn.LastErrorCode,
                    CreatedAtUtc = checkIn.CreatedAtUtc,
                    ProfileSnapshot = snapshot!,
                    Prediction = prediction
                });
            }
        }

        public async Task<CheckIn?> TryClaimRetryAsync(
            Guid checkInId,
            string userId,
            int maxAttempts,
            DateTime attemptStartedUtc,
            CancellationToken cancellationToken = default)
        {
            var hook = _onBeforeClaimProvider();
            if (hook is not null)
            {
                await hook();
            }

            lock (Sync)
            {
                var checkIn = Store.FirstOrDefault(c =>
                    c.Id == checkInId &&
                    c.UserId == userId &&
                    c.ProcessingStatus == ProcessingStatus.Failed &&
                    c.AttemptCount < maxAttempts &&
                    !_predictions.Any(p => p.CheckInId == c.Id));

                if (checkIn is null)
                {
                    return null;
                }

                checkIn.ProcessingStatus = ProcessingStatus.Processing;
                checkIn.AttemptCount += 1;
                checkIn.LastProcessingAttemptAtUtc = attemptStartedUtc;

                // Return a detached copy (matching EF Core AsNoTracking() behavior)
                return new CheckIn
                {
                    Id = checkIn.Id,
                    UserId = checkIn.UserId,
                    SubmittedAtUtc = checkIn.SubmittedAtUtc,
                    MentalFatigueScore = checkIn.MentalFatigueScore,
                    ResourceAllocation = checkIn.ResourceAllocation,
                    ProcessingStatus = checkIn.ProcessingStatus,
                    AttemptCount = checkIn.AttemptCount,
                    LastProcessingAttemptAtUtc = checkIn.LastProcessingAttemptAtUtc,
                    ProcessingCompletedAtUtc = checkIn.ProcessingCompletedAtUtc,
                    LastErrorCode = checkIn.LastErrorCode,
                    CreatedAtUtc = checkIn.CreatedAtUtc
                };
            }
        }

        public Task<DashboardLatestCheckInDto?> GetLatestCheckInForDashboardAsync(
            string userId,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<DashboardPredictionSummaryDto>> GetLatestCompletedPredictionsForDashboardAsync(
            string userId,
            int count,
            CancellationToken cancellationToken = default) =>
            throw new NotImplementedException();

        public Task<bool> ExistsForUserOnDateAsync(
            string userId,
            DateOnly submissionDateLocal,
            DateTime dayStartUtc,
            DateTime dayEndUtc,
            CancellationToken cancellationToken = default)
        {
            lock (Sync)
            {
                return Task.FromResult(Store.Any(c =>
                    c.UserId == userId &&
                    (c.SubmissionDateLocal == submissionDateLocal ||
                     (c.SubmissionDateLocal == null &&
                      c.SubmittedAtUtc >= dayStartUtc &&
                      c.SubmittedAtUtc < dayEndUtc))));
            }
        }
    }
}
