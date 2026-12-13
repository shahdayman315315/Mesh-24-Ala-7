using System.Text.Json;
using MediatR;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;

namespace Mesh247.Application.Features.CheckIns.Commands.SubmitCheckIn;

public sealed class SubmitCheckInCommandHandler
    : IRequestHandler<SubmitCheckInCommand, Result<CheckInResponseDto>>
{
    private const string DailyLimitTitle = "Daily check-in limit reached";
    private const string DailyLimitDetail = "You have already submitted a Check-in today. You can submit a new Check-in tomorrow.";

    private readonly IUnitOfWork _unitOfWork;
    private readonly IMlPredictionService _mlPredictionService;
    private readonly IRiskClassifier _riskClassifier;
    private readonly IAppClock _appClock;

    public SubmitCheckInCommandHandler(
        IUnitOfWork unitOfWork,
        IMlPredictionService mlPredictionService,
        IRiskClassifier riskClassifier,
        IAppClock appClock)
    {
        _unitOfWork = unitOfWork;
        _mlPredictionService = mlPredictionService;
        _riskClassifier = riskClassifier;
        _appClock = appClock;
    }

    public async Task<Result<CheckInResponseDto>> Handle(
        SubmitCheckInCommand request,
        CancellationToken cancellationToken)
    {
        var workProfile = await _unitOfWork.WorkProfiles.GetByUserIdAsync(
            request.UserId,
            trackChanges: false,
            cancellationToken);

        if (workProfile is null)
        {
            return Result<CheckInResponseDto>.Failure(
                "Work profile required",
                "You must create your Work Profile before submitting a Check-in.",
                400);
        }

        var submittedUtc = _appClock.UtcNow;
        var submissionDateLocal = _appClock.GetLocalDate(submittedUtc);
        var (dayStartUtc, dayEndUtc) = _appClock.GetUtcBoundsForLocalDate(submissionDateLocal);

        if (await _unitOfWork.CheckIns.ExistsForUserOnDateAsync(
                request.UserId,
                submissionDateLocal,
                dayStartUtc,
                dayEndUtc,
                cancellationToken))
        {
            return Result<CheckInResponseDto>.Failure(DailyLimitTitle, DailyLimitDetail, 409);
        }

        var checkIn = new CheckIn
        {
            UserId = request.UserId,
            SubmittedAtUtc = submittedUtc,
            SubmissionDateLocal = submissionDateLocal,
            MentalFatigueScore = request.MentalFatigueScore,
            ResourceAllocation = request.ResourceAllocation,
            ProcessingStatus = ProcessingStatus.Pending,
            AttemptCount = 0,
            CreatedAtUtc = submittedUtc
        };

        var snapshot = new CheckInProfileSnapshot
        {
            CheckInId = checkIn.Id,
            Gender = workProfile.Gender,
            CompanyType = workProfile.CompanyType,
            Designation = workProfile.Designation,
            WorkHoursPerDay = workProfile.WorkHoursPerDay,
            WfhSetupAvailable = workProfile.WfhSetupAvailable,
            CapturedAtUtc = submittedUtc
        };

        try
        {
            // Transaction 1: Persist CheckIn and immutable ProfileSnapshot atomically before any ML call.
            // The filtered unique index on (UserId, SubmissionDateLocal) enforces one Check-in per calendar day
            // even under concurrent submission requests.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await _unitOfWork.CheckIns.AddAsync(checkIn, ct);
                await _unitOfWork.Repository<CheckInProfileSnapshot>().AddAsync(snapshot, ct);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result<CheckInResponseDto>.Failure(DailyLimitTitle, DailyLimitDetail, 409);
        }

        // Transaction 2: Transition CheckIn to Processing and record PredictionAttempt before calling FastAPI.
        var attemptStartedUtc = DateTime.UtcNow;
        var attempt = new PredictionAttempt
        {
            CheckInId = checkIn.Id,
            AttemptNumber = 1,
            StartedAtUtc = attemptStartedUtc
        };

        checkIn.ProcessingStatus = ProcessingStatus.Processing;
        checkIn.AttemptCount = 1;
        checkIn.LastProcessingAttemptAtUtc = attemptStartedUtc;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            await _unitOfWork.Repository<PredictionAttempt>().AddAsync(attempt, ct);
            _unitOfWork.CheckIns.Update(checkIn);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);

        // External ML call strictly outside any open database transaction.
        var mlRequest = MlPredictionRequestDto.FromCheckInAndSnapshot(checkIn, snapshot);
        var mlResult = await _mlPredictionService.PredictAsync(mlRequest, cancellationToken);

        if (!mlResult.IsSuccess || mlResult.Response is null)
        {
            await RecordFailedAttemptAsync(
                checkIn,
                attempt,
                mlResult.ErrorCode ?? "ML_UNEXPECTED_ERROR",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Success(
                CheckInMapping.ToResponseDto(checkIn, snapshot),
                201);
        }

        var mlResponse = mlResult.Response;

        if (!_riskClassifier.TryClassify(mlResponse.Prediction, out var riskLevel) ||
            !CheckInMapping.TryBuildExplanations(mlResponse.Explanations, out var explanations))
        {
            await RecordFailedAttemptAsync(
                checkIn,
                attempt,
                "ML_INVALID_RESPONSE",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Success(
                CheckInMapping.ToResponseDto(checkIn, snapshot),
                201);
        }

        var completedUtc = DateTime.UtcNow;
        var prediction = new Prediction
        {
            CheckInId = checkIn.Id,
            BurnRateScore = mlResponse.Prediction,
            RiskLevel = riskLevel,
            ModelName = mlResponse.ModelName,
            ModelVersion = mlResponse.ModelVersion,
            ExplanationStatus = mlResponse.ExplanationStatus,
            ModelNote = mlResponse.Note,
            ImputedFeatures = JsonSerializer.Serialize(mlResponse.ImputedFeatures ?? Array.Empty<string>()),
            CreatedAtUtc = completedUtc
        };

        foreach (var explanation in explanations)
        {
            explanation.PredictionId = prediction.Id;
            prediction.Explanations.Add(explanation);
        }

        checkIn.ProcessingStatus = ProcessingStatus.Completed;
        checkIn.ProcessingCompletedAtUtc = completedUtc;
        checkIn.LastErrorCode = null;

        attempt.CompletedAtUtc = completedUtc;
        attempt.Outcome = PredictionAttemptOutcome.Succeeded;
        attempt.HttpStatusCode = mlResult.HttpStatusCode;
        attempt.ErrorCode = null;
        attempt.ModelName = mlResponse.ModelName;
        attempt.ModelVersion = mlResponse.ModelVersion;

        try
        {
            // Transaction 3: Persist Prediction (with child Explanations), final Attempt outcome, and Completed status.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await _unitOfWork.Repository<Prediction>().AddAsync(prediction, ct);
                _unitOfWork.Repository<PredictionAttempt>().Update(attempt);
                _unitOfWork.CheckIns.Update(checkIn);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            // Prevent duplicate prediction persistence if a concurrent write already saved one.
            await RecordFailedAttemptAsync(
                checkIn,
                attempt,
                "PREDICTION_ALREADY_EXISTS",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Success(
                CheckInMapping.ToResponseDto(checkIn, snapshot),
                201);
        }

        return Result<CheckInResponseDto>.Success(
            CheckInMapping.ToResponseDto(checkIn, snapshot, prediction),
            201);
    }

    private async Task RecordFailedAttemptAsync(
        CheckIn checkIn,
        PredictionAttempt attempt,
        string sanitizedErrorCode,
        int? httpStatusCode,
        CancellationToken cancellationToken)
    {
        var failedUtc = DateTime.UtcNow;

        checkIn.ProcessingStatus = ProcessingStatus.Failed;
        checkIn.LastErrorCode = sanitizedErrorCode;

        attempt.CompletedAtUtc = failedUtc;
        attempt.Outcome = PredictionAttemptOutcome.Failed;
        attempt.HttpStatusCode = httpStatusCode;
        attempt.ErrorCode = sanitizedErrorCode;

        await _unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            _unitOfWork.Repository<PredictionAttempt>().Update(attempt);
            _unitOfWork.CheckIns.Update(checkIn);
            await _unitOfWork.SaveChangesAsync(ct);
        }, cancellationToken);
    }
}
