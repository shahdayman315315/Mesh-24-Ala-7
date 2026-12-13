using System.Linq.Expressions;
using System.Text.Json;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Dashboard;
using Mesh247.Application.Dtos.Ml;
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

public sealed class CheckInMlIntegrationTests
{
    private static IRiskClassifier CreateDefaultRiskClassifier() =>
        new RiskClassifier(Options.Create(new RiskClassificationOptions
        {
            LowMaximum = 0.33,
            ModerateMaximum = 0.66
        }));

    private static IAppClock CreateDefaultClock() =>
        new AppClock(Options.Create(new ApplicationTimeOptions { TimeZoneId = "Africa/Cairo" }));

    private static WorkProfile CreateProfile(string userId) => new()
    {
        UserId = userId,
        Gender = Gender.Female,
        CompanyType = CompanyType.Product,
        Designation = 2,
        WorkHoursPerDay = 9.25m,
        WfhSetupAvailable = true
    };

    private static MlPredictionResponseDto CreateSuccessMlResponse(double predictionScore = 0.614285) => new()
    {
        Prediction = predictionScore,
        ModelName = "ExtraTreesRegressor",
        ModelVersion = "1.0",
        ExplanationStatus = "available",
        Explanations =
        [
            new MlExplanationItemDto
            {
                Feature = "Mental Fatigue Score",
                ShapValue = 0.1452,
                Direction = "increases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Resource Allocation",
                ShapValue = 0.0821,
                Direction = "increases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "WFH Setup Available",
                ShapValue = -0.0240,
                Direction = "decreases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Designation",
                ShapValue = -0.0315,
                Direction = "decreases_prediction"
            },
            new MlExplanationItemDto
            {
                Feature = "Company Type",
                ShapValue = 0.0054,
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

    [Fact]
    public async Task SubmitCheckIn_WhenMlSucceeds_PersistsCheckInSnapshotAttemptPredictionAndExplanationsOutsideOpenTx()
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        MlPredictionRequestDto? capturedRequest = null;
        bool wasInsideTransactionDuringMlCall = false;

        var mlService = new FakeMlPredictionService(req =>
        {
            capturedRequest = req;
            wasInsideTransactionDuringMlCall = uow.IsInTransaction;
            return MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200);
        });

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 6.5, 7), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);
        Assert.False(wasInsideTransactionDuringMlCall);
        Assert.Equal(3, uow.TransactionCount);

        // Verify exact ML request mapping (WorkHoursPerDay and UserId excluded)
        Assert.NotNull(capturedRequest);
        var serializedRequest = JsonSerializer.Serialize(capturedRequest);
        Assert.DoesNotContain("work_hours", serializedRequest, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("user-a", serializedRequest, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Female", capturedRequest!.Gender);
        Assert.Equal("Product", capturedRequest.CompanyType);
        Assert.Equal("Yes", capturedRequest.WfhSetupAvailable);
        Assert.Equal(2, capturedRequest.Designation);
        Assert.Equal(7, capturedRequest.ResourceAllocation);
        Assert.Equal(6.5, capturedRequest.MentalFatigueScore);

        // Verify persisted entities
        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        var savedSnapshot = Assert.Single(uow.SnapshotsStore);
        var savedAttempt = Assert.Single(uow.AttemptsStore);
        var savedPrediction = Assert.Single(uow.PredictionsStore);

        Assert.Equal(ProcessingStatus.Completed, savedCheckIn.ProcessingStatus);
        Assert.Equal(1, savedCheckIn.AttemptCount);
        Assert.NotNull(savedCheckIn.ProcessingCompletedAtUtc);
        Assert.Null(savedCheckIn.LastErrorCode);

        Assert.Equal(savedCheckIn.Id, savedSnapshot.CheckInId);
        Assert.Equal(9.25m, savedSnapshot.WorkHoursPerDay);

        Assert.Equal(savedCheckIn.Id, savedAttempt.CheckInId);
        Assert.Equal(1, savedAttempt.AttemptNumber);
        Assert.Equal(PredictionAttemptOutcome.Succeeded, savedAttempt.Outcome);
        Assert.Equal(200, savedAttempt.HttpStatusCode);
        Assert.Equal("ExtraTreesRegressor", savedAttempt.ModelName);
        Assert.Equal("1.0", savedAttempt.ModelVersion);

        Assert.Equal(savedCheckIn.Id, savedPrediction.CheckInId);
        Assert.Equal(0.614285, savedPrediction.BurnRateScore, precision: 6);
        Assert.Equal(RiskLevel.Moderate, savedPrediction.RiskLevel);
        Assert.Equal("ExtraTreesRegressor", savedPrediction.ModelName);
        Assert.Equal("1.0", savedPrediction.ModelVersion);
        Assert.Equal("available", savedPrediction.ExplanationStatus);
        Assert.Equal("[\"gender\"]", savedPrediction.ImputedFeatures);
        Assert.Equal(6, savedPrediction.Explanations.Count);

        // Verify signed SHAP values, original feature names, display names, and directions in response DTO
        var dto = result.Data!;
        Assert.Equal("Completed", dto.ProcessingStatus);
        Assert.NotNull(dto.Prediction);
        Assert.Equal("Moderate", dto.Prediction!.RiskLevel);
        Assert.Equal("SHAP values explain model predictions and do not establish causality.", dto.Prediction.ModelNote);
        Assert.Equal(6, dto.Prediction.Explanations.Count);

        Assert.Equal("Mental Fatigue Score", dto.Prediction.Explanations[0].Feature);
        Assert.Equal("Mental Fatigue", dto.Prediction.Explanations[0].DisplayName);
        Assert.Equal("increases_prediction", dto.Prediction.Explanations[0].Direction);
        Assert.Equal(0.1452, dto.Prediction.Explanations[0].ShapValue, precision: 6);
        Assert.Equal(1, dto.Prediction.Explanations[0].DisplayOrder);

        Assert.Equal("Resource Allocation", dto.Prediction.Explanations[1].Feature);
        Assert.Equal("Resource Allocation", dto.Prediction.Explanations[1].DisplayName);

        Assert.Equal("WFH Setup Available", dto.Prediction.Explanations[2].Feature);
        Assert.Equal("Work-from-home Setup", dto.Prediction.Explanations[2].DisplayName);
        Assert.Equal("decreases_prediction", dto.Prediction.Explanations[2].Direction);
        Assert.Equal(-0.0240, dto.Prediction.Explanations[2].ShapValue, precision: 6);

        Assert.Equal("Designation", dto.Prediction.Explanations[3].Feature);
        Assert.Equal("Designation", dto.Prediction.Explanations[3].DisplayName);
        Assert.Equal(-0.0315, dto.Prediction.Explanations[3].ShapValue, precision: 6);

        Assert.Equal("Company Type", dto.Prediction.Explanations[4].Feature);
        Assert.Equal("Company Type", dto.Prediction.Explanations[4].DisplayName);

        Assert.Equal("Gender", dto.Prediction.Explanations[5].Feature);
        Assert.Equal("Gender", dto.Prediction.Explanations[5].DisplayName);
        Assert.Equal("no_effect", dto.Prediction.Explanations[5].Direction);
        Assert.Equal(0.0, dto.Prediction.Explanations[5].ShapValue, precision: 6);

        // WorkHoursPerDay must never be exposed as an ML explanation feature
        Assert.DoesNotContain(
            dto.Prediction.Explanations,
            e => e.Feature.Contains("WorkHours", StringComparison.OrdinalIgnoreCase) ||
                 e.DisplayName.Contains("Work Hours", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task SubmitCheckIn_WhenShapUnavailable_StillSucceedsAndPersistsPredictionWithZeroExplanations()
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ => MlPredictionCallResult.Success(
            new MlPredictionResponseDto
            {
                Prediction = 0.42,
                ModelName = "ExtraTreesRegressor",
                ModelVersion = "1.0",
                ExplanationStatus = "unavailable",
                Explanations = [],
                ImputedFeatures = [],
                Note = "Explanations unavailable."
            },
            200));

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 4.0, 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);

        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        var savedPrediction = Assert.Single(uow.PredictionsStore);
        var savedAttempt = Assert.Single(uow.AttemptsStore);

        Assert.Equal(ProcessingStatus.Completed, savedCheckIn.ProcessingStatus);
        Assert.Equal(PredictionAttemptOutcome.Succeeded, savedAttempt.Outcome);
        Assert.Equal(RiskLevel.Moderate, savedPrediction.RiskLevel);
        Assert.Equal("unavailable", savedPrediction.ExplanationStatus);
        Assert.Empty(savedPrediction.Explanations);
        Assert.NotNull(result.Data!.Prediction);
        Assert.Equal("Moderate", result.Data.Prediction!.RiskLevel);
        Assert.Empty(result.Data.Prediction.Explanations);
    }

    [Theory]
    [InlineData("ML_NOT_CONFIGURED", false, null)]
    [InlineData("ML_AUTH_FAILED", false, 401)]
    [InlineData("ML_CONTRACT_ERROR", false, 422)]
    [InlineData("ML_SERVER_ERROR", true, 500)]
    [InlineData("ML_UNAVAILABLE", true, 503)]
    [InlineData("ML_TIMEOUT", true, null)]
    [InlineData("ML_NETWORK_ERROR", true, null)]
    [InlineData("ML_INVALID_RESPONSE", false, 200)]
    public async Task SubmitCheckIn_WhenMlFails_PreservesCheckInAndSnapshot_RecordsFailedAttempt_CreatesNoPrediction(
        string errorCode,
        bool isRetryable,
        int? httpStatusCode)
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ =>
            MlPredictionCallResult.Failure(errorCode, isRetryable, httpStatusCode));

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 7.5, 8), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);

        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        var savedSnapshot = Assert.Single(uow.SnapshotsStore);
        var savedAttempt = Assert.Single(uow.AttemptsStore);
        Assert.Empty(uow.PredictionsStore);

        Assert.Equal(ProcessingStatus.Failed, savedCheckIn.ProcessingStatus);
        Assert.Equal(errorCode, savedCheckIn.LastErrorCode);
        Assert.Equal(1, savedCheckIn.AttemptCount);
        Assert.Equal(savedCheckIn.Id, savedSnapshot.CheckInId);

        Assert.Equal(PredictionAttemptOutcome.Failed, savedAttempt.Outcome);
        Assert.Equal(errorCode, savedAttempt.ErrorCode);
        Assert.Equal(httpStatusCode, savedAttempt.HttpStatusCode);
        Assert.NotNull(savedAttempt.CompletedAtUtc);

        Assert.Equal("Failed", result.Data!.ProcessingStatus);
        Assert.Equal(errorCode, result.Data.LastErrorCode);
        Assert.Null(result.Data.Prediction);
    }

    [Fact]
    public async Task SubmitCheckIn_WhenDuplicatePredictionOccurs_HandlesGracefullyWithoutDuplicateRecord()
    {
        var uow = new FakeUnitOfWork { ThrowDuplicateOnPredictionInsert = true };
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ =>
            MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200));

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 5.5, 6), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);
        Assert.Empty(uow.PredictionsStore);
        Assert.Equal("Failed", result.Data!.ProcessingStatus);
        Assert.Equal("PREDICTION_ALREADY_EXISTS", result.Data.LastErrorCode);
        Assert.Null(result.Data.Prediction);
    }

    [Fact]
    public async Task GetCheckInByIdAndHistory_EnforceOwnershipAndExposePredictionProperly()
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ =>
            MlPredictionCallResult.Success(CreateSuccessMlResponse(), 200));

        var submitHandler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var submitResult = await submitHandler.Handle(new SubmitCheckInCommand("user-a", 6.5, 7), CancellationToken.None);
        var checkInId = submitResult.Data!.CheckInId;

        // Owner can retrieve full details including prediction, RiskLevel & ordered explanations
        var getByIdHandler = new GetCheckInByIdQueryHandler(uow);
        var ownerDetail = await getByIdHandler.Handle(new GetCheckInByIdQuery("user-a", checkInId), CancellationToken.None);
        Assert.True(ownerDetail.IsSuccess);
        Assert.Equal(200, ownerDetail.StatusCode);
        Assert.NotNull(ownerDetail.Data!.Prediction);
        Assert.Equal(0.614285, ownerDetail.Data.Prediction!.BurnRateScore, precision: 6);
        Assert.Equal("Moderate", ownerDetail.Data.Prediction.RiskLevel);
        Assert.Equal(6, ownerDetail.Data.Prediction.Explanations.Count);

        // Owner history exposes status, burnRateScore & riskLevel without loading SHAP rows
        var historyHandler = new GetCheckInHistoryQueryHandler(uow);
        var ownerHistory = await historyHandler.Handle(new GetCheckInHistoryQuery("user-a"), CancellationToken.None);
        Assert.True(ownerHistory.IsSuccess);
        var item = Assert.Single(ownerHistory.Data!.Items);
        Assert.Equal("Completed", item.ProcessingStatus);
        Assert.Equal(0.614285, item.BurnRateScore!.Value, precision: 6);
        Assert.Equal("Moderate", item.RiskLevel);

        // Other user cannot access User A's CheckIn or Prediction
        var otherDetail = await getByIdHandler.Handle(new GetCheckInByIdQuery("user-b", checkInId), CancellationToken.None);
        Assert.False(otherDetail.IsSuccess);
        Assert.Equal(404, otherDetail.StatusCode);

        var otherHistory = await historyHandler.Handle(new GetCheckInHistoryQuery("user-b"), CancellationToken.None);
        Assert.True(otherHistory.IsSuccess);
        Assert.Empty(otherHistory.Data!.Items);
    }

    [Theory]
    [InlineData(0.20, RiskLevel.Low, "Low")]
    [InlineData(0.55, RiskLevel.Moderate, "Moderate")]
    [InlineData(0.88, RiskLevel.High, "High")]
    public async Task SubmitCheckIn_PersistsAndReturnsClassifiedRiskLevel(
        double score,
        RiskLevel expectedEnum,
        string expectedString)
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ =>
            MlPredictionCallResult.Success(CreateSuccessMlResponse(score), 200));

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 5.0, 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);

        var savedPrediction = Assert.Single(uow.PredictionsStore);
        Assert.Equal(expectedEnum, savedPrediction.RiskLevel);
        Assert.Equal(expectedString, result.Data!.Prediction!.RiskLevel);
    }

    [Theory]
    [InlineData(-0.05)]
    [InlineData(1.25)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public async Task SubmitCheckIn_WhenMlScoreIsOutOfRangeOrNonFinite_RejectsClassificationAndRecordsFailedAttempt(
        double invalidScore)
    {
        var uow = new FakeUnitOfWork();
        uow.WorkProfilesStore.Add(CreateProfile("user-a"));

        var mlService = new FakeMlPredictionService(_ =>
            MlPredictionCallResult.Success(CreateSuccessMlResponse(invalidScore), 200));

        var handler = new SubmitCheckInCommandHandler(uow, mlService, CreateDefaultRiskClassifier(), CreateDefaultClock());
        var result = await handler.Handle(new SubmitCheckInCommand("user-a", 5.0, 5), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(201, result.StatusCode);
        Assert.Single(uow.CheckInsStore);
        Assert.Empty(uow.PredictionsStore);

        var savedCheckIn = Assert.Single(uow.CheckInsStore);
        var savedAttempt = Assert.Single(uow.AttemptsStore);
        Assert.Equal(ProcessingStatus.Failed, savedCheckIn.ProcessingStatus);
        Assert.Equal("ML_INVALID_RESPONSE", savedCheckIn.LastErrorCode);
        Assert.Equal(PredictionAttemptOutcome.Failed, savedAttempt.Outcome);
        Assert.Null(result.Data!.Prediction);
    }

    private sealed class FakeMlPredictionService : IMlPredictionService
    {
        private readonly Func<MlPredictionRequestDto, MlPredictionCallResult> _callback;

        public FakeMlPredictionService(Func<MlPredictionRequestDto, MlPredictionCallResult> callback)
        {
            _callback = callback;
        }

        public Task<MlPredictionCallResult> PredictAsync(
            MlPredictionRequestDto request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(_callback(request));
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public List<WorkProfile> WorkProfilesStore { get; } = [];
        public List<CheckIn> CheckInsStore { get; } = [];
        public List<CheckInProfileSnapshot> SnapshotsStore { get; } = [];
        public List<PredictionAttempt> AttemptsStore { get; } = [];
        public List<Prediction> PredictionsStore { get; } = [];

        public bool IsInTransaction { get; private set; }
        public int TransactionCount { get; private set; }
        public bool ThrowDuplicateOnPredictionInsert { get; set; }

        public IRefreshTokenRepository RefreshTokens => throw new NotImplementedException();
        public IPasswordResetOtpRepository PasswordResetOtps => throw new NotImplementedException();
        public IWorkProfileRepository WorkProfiles { get; }
        public ICheckInRepository CheckIns { get; }

        private readonly InMemoryRepo<CheckInProfileSnapshot> _snapshotRepo;
        private readonly InMemoryRepo<PredictionAttempt> _attemptRepo;
        private readonly InMemoryRepo<Prediction> _predictionRepo;

        public FakeUnitOfWork()
        {
            WorkProfiles = new FakeWorkProfileRepository(WorkProfilesStore);
            CheckIns = new FakeCheckInRepository(CheckInsStore, SnapshotsStore, PredictionsStore);
            _snapshotRepo = new InMemoryRepo<CheckInProfileSnapshot>(SnapshotsStore);
            _attemptRepo = new InMemoryRepo<PredictionAttempt>(AttemptsStore);
            _predictionRepo = new InMemoryRepo<Prediction>(PredictionsStore, () => ThrowDuplicateOnPredictionInsert);
        }

        public IRepository<TEntity> Repository<TEntity>() where TEntity : class
        {
            if (typeof(TEntity) == typeof(CheckInProfileSnapshot)) return (IRepository<TEntity>)_snapshotRepo;
            if (typeof(TEntity) == typeof(PredictionAttempt)) return (IRepository<TEntity>)_attemptRepo;
            if (typeof(TEntity) == typeof(Prediction)) return (IRepository<TEntity>)_predictionRepo;
            throw new NotSupportedException($"Repository for {typeof(TEntity).Name} is not configured in FakeUnitOfWork.");
        }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(1);

        public async Task ExecuteInTransactionAsync(
            Func<CancellationToken, Task> action,
            CancellationToken cancellationToken = default)
        {
            TransactionCount++;
            IsInTransaction = true;
            try
            {
                await action(cancellationToken);
            }
            finally
            {
                IsInTransaction = false;
            }
        }
    }

    private class InMemoryRepo<T> : IRepository<T> where T : class
    {
        protected readonly List<T> Store;
        private readonly Func<bool>? _throwDuplicate;

        public InMemoryRepo(List<T> store, Func<bool>? throwDuplicate = null)
        {
            Store = store;
            _throwDuplicate = throwDuplicate;
        }

        public Task<T?> GetByIdAsync<TId>(TId id, CancellationToken cancellationToken = default) where TId : notnull =>
            throw new NotImplementedException();

        public Task<IReadOnlyList<T>> GetAllAsync(bool disableTracking = true, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<T>>(Store.ToList());

        public Task<IReadOnlyList<T>> FindAsync(Expression<Func<T, bool>> predicate, bool disableTracking = true, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<T>>(Store.Where(predicate.Compile()).ToList());

        public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult(Store.Any(predicate.Compile()));

        public Task<int> CountAsync(Expression<Func<T, bool>> predicate, CancellationToken cancellationToken = default) =>
            Task.FromResult(Store.Count(predicate.Compile()));

        public Task<T> AddAsync(T entity, CancellationToken cancellationToken = default)
        {
            if (_throwDuplicate?.Invoke() == true)
            {
                throw new DuplicateRecordException("Duplicate key simulated.");
            }

            Store.Add(entity);
            return Task.FromResult(entity);
        }

        public void Update(T entity) { }

        public void Delete(T entity) => Store.Remove(entity);
    }

    private sealed class FakeWorkProfileRepository : InMemoryRepo<WorkProfile>, IWorkProfileRepository
    {
        public FakeWorkProfileRepository(List<WorkProfile> store) : base(store) { }

        public Task<WorkProfile?> GetByUserIdAsync(string userId, bool trackChanges = false, CancellationToken cancellationToken = default) =>
            Task.FromResult(Store.FirstOrDefault(w => w.UserId == userId));

        public Task<bool> ExistsByUserIdAsync(string userId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Store.Any(w => w.UserId == userId));
    }

    private sealed class FakeCheckInRepository : InMemoryRepo<CheckIn>, ICheckInRepository
    {
        private readonly List<CheckInProfileSnapshot> _snapshots;
        private readonly List<Prediction> _predictions;

        public FakeCheckInRepository(
            List<CheckIn> store,
            List<CheckInProfileSnapshot> snapshots,
            List<Prediction> predictions) : base(store)
        {
            _snapshots = snapshots;
            _predictions = predictions;
        }

        public Task<(IReadOnlyList<CheckInHistoryReadModel> Items, int TotalCount)> GetPagedByUserIdAsync(
            string userId,
            ProcessingStatus? status,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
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

        public Task<CheckIn?> GetByIdAndUserIdWithSnapshotAsync(
            Guid checkInId,
            string userId,
            CancellationToken cancellationToken = default)
        {
            var checkIn = Store.FirstOrDefault(c => c.Id == checkInId && c.UserId == userId);
            if (checkIn is null)
            {
                return Task.FromResult<CheckIn?>(null);
            }

            var snapshot = _snapshots.FirstOrDefault(s => s.CheckInId == checkIn.Id);
            var prediction = _predictions.FirstOrDefault(p => p.CheckInId == checkIn.Id);

            // Rehydrate navigation references for query handler projection
            var hydrated = new CheckIn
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
            };

            return Task.FromResult<CheckIn?>(hydrated);
        }

        public Task<CheckIn?> TryClaimRetryAsync(
            Guid checkInId,
            string userId,
            int maxAttempts,
            DateTime attemptStartedUtc,
            CancellationToken cancellationToken = default)
        {
            var checkIn = Store.FirstOrDefault(c =>
                c.Id == checkInId &&
                c.UserId == userId &&
                c.ProcessingStatus == ProcessingStatus.Failed &&
                c.AttemptCount < maxAttempts &&
                !_predictions.Any(p => p.CheckInId == c.Id));

            if (checkIn is null)
            {
                return Task.FromResult<CheckIn?>(null);
            }

            checkIn.ProcessingStatus = ProcessingStatus.Processing;
            checkIn.AttemptCount += 1;
            checkIn.LastProcessingAttemptAtUtc = attemptStartedUtc;
            return Task.FromResult<CheckIn?>(checkIn);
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
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Store.Any(c =>
                c.UserId == userId &&
                (c.SubmissionDateLocal == submissionDateLocal ||
                 (c.SubmissionDateLocal == null &&
                  c.SubmittedAtUtc >= dayStartUtc &&
                  c.SubmittedAtUtc < dayEndUtc))));
    }
}
