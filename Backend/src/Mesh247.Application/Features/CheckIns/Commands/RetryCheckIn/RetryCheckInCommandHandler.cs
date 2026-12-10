using System.Text.Json;
using MediatR;
using Mesh247.Application.Common.Exceptions;
using Mesh247.Application.Common.Models;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Interfaces;
using Mesh247.Application.Interfaces.Services;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Microsoft.Extensions.Options;

namespace Mesh247.Application.Features.CheckIns.Commands.RetryCheckIn;

public sealed class RetryCheckInCommandHandler
    : IRequestHandler<RetryCheckInCommand, Result<CheckInResponseDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMlPredictionService _mlPredictionService;
    private readonly IRiskClassifier _riskClassifier;
    private readonly CheckInRetryOptions _retryOptions;

    public RetryCheckInCommandHandler(
        IUnitOfWork unitOfWork,
        IMlPredictionService mlPredictionService,
        IRiskClassifier riskClassifier,
        IOptions<CheckInRetryOptions> retryOptions)
    {
        _unitOfWork = unitOfWork;
        _mlPredictionService = mlPredictionService;
        _riskClassifier = riskClassifier;

        ArgumentNullException.ThrowIfNull(retryOptions);
        _retryOptions = retryOptions.Value ?? throw new ArgumentNullException(nameof(retryOptions));
        if (!_retryOptions.IsValid())
        {
            throw new InvalidOperationException("CheckInRetry:MaxAttempts must be at least 1.");
        }
    }

    public async Task<Result<CheckInResponseDto>> Handle(
        RetryCheckInCommand request,
        CancellationToken cancellationToken)
    {
        // Load strictly user-scoped CheckIn with its immutable original snapshot (no-tracking).
        var existingCheckIn = await _unitOfWork.CheckIns.GetByIdAndUserIdWithSnapshotAsync(
            request.CheckInId,
            request.UserId,
            cancellationToken);

        if (existingCheckIn is null)
        {
            return Result<CheckInResponseDto>.Failure(
                "Check-in not found",
                "The requested Check-in does not exist.",
                404);
        }

        if (existingCheckIn.ProcessingStatus != ProcessingStatus.Failed || existingCheckIn.Prediction is not null)
        {
            return Result<CheckInResponseDto>.Failure(
                "Retry not allowed",
                $"Only failed Check-ins without an existing prediction can be retried. Current status: {existingCheckIn.ProcessingStatus}.",
                409);
        }

        if (existingCheckIn.AttemptCount >= _retryOptions.MaxAttempts)
        {
            return Result<CheckInResponseDto>.Failure(
                "Retry limit reached",
                $"This Check-in has reached the maximum allowed number of processing attempts ({_retryOptions.MaxAttempts}).",
                409);
        }

        // Preserve the original immutable snapshot captured at submission time; never reload WorkProfile.
        var originalSnapshot = existingCheckIn.ProfileSnapshot;
        var attemptStartedUtc = DateTime.UtcNow;

        CheckIn? claimedCheckIn = null;
        PredictionAttempt? attempt = null;

        try
        {
            // Transaction 1: Atomically claim the retry (Failed -> Processing, AttemptCount + 1)
            // and create the new PredictionAttempt record.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                claimedCheckIn = await _unitOfWork.CheckIns.TryClaimRetryAsync(
                    request.CheckInId,
                    request.UserId,
                    _retryOptions.MaxAttempts,
                    attemptStartedUtc,
                    ct);

                if (claimedCheckIn is null)
                {
                    return;
                }

                attempt = new PredictionAttempt
                {
                    CheckInId = claimedCheckIn.Id,
                    AttemptNumber = claimedCheckIn.AttemptCount,
                    StartedAtUtc = attemptStartedUtc
                };

                await _unitOfWork.Repository<PredictionAttempt>().AddAsync(attempt, ct);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            return Result<CheckInResponseDto>.Failure(
                "Retry conflict",
                "Another retry attempt is already in progress or has already been recorded for this Check-in.",
                409);
        }

        if (claimedCheckIn is null || attempt is null)
        {
            return Result<CheckInResponseDto>.Failure(
                "Retry conflict",
                "This Check-in is no longer eligible for retry because its status changed or the retry limit was reached.",
                409);
        }

        // External ML call strictly outside any open database transaction,
        // using the original CheckIn answers and original immutable ProfileSnapshot.
        var mlRequest = MlPredictionRequestDto.FromCheckInAndSnapshot(claimedCheckIn, originalSnapshot);
        var mlResult = await _mlPredictionService.PredictAsync(mlRequest, cancellationToken);

        if (!mlResult.IsSuccess || mlResult.Response is null)
        {
            await RecordFailedAttemptAsync(
                claimedCheckIn,
                attempt,
                mlResult.ErrorCode ?? "ML_UNEXPECTED_ERROR",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Success(
                CheckInMapping.ToResponseDto(claimedCheckIn, originalSnapshot),
                200);
        }

        var mlResponse = mlResult.Response;

        if (!_riskClassifier.TryClassify(mlResponse.Prediction, out var riskLevel) ||
            !CheckInMapping.TryBuildExplanations(mlResponse.Explanations, out var explanations))
        {
            await RecordFailedAttemptAsync(
                claimedCheckIn,
                attempt,
                "ML_INVALID_RESPONSE",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Success(
                CheckInMapping.ToResponseDto(claimedCheckIn, originalSnapshot),
                200);
        }

        var completedUtc = DateTime.UtcNow;
        var prediction = new Prediction
        {
            CheckInId = claimedCheckIn.Id,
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

        claimedCheckIn.ProcessingStatus = ProcessingStatus.Completed;
        claimedCheckIn.ProcessingCompletedAtUtc = completedUtc;
        claimedCheckIn.LastErrorCode = null;

        attempt.CompletedAtUtc = completedUtc;
        attempt.Outcome = PredictionAttemptOutcome.Succeeded;
        attempt.HttpStatusCode = mlResult.HttpStatusCode;
        attempt.ErrorCode = null;
        attempt.ModelName = mlResponse.ModelName;
        attempt.ModelVersion = mlResponse.ModelVersion;

        try
        {
            // Transaction 2: Persist Prediction (with child Explanations), final Attempt outcome, and Completed status.
            await _unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                await _unitOfWork.Repository<Prediction>().AddAsync(prediction, ct);
                _unitOfWork.Repository<PredictionAttempt>().Update(attempt);
                _unitOfWork.CheckIns.Update(claimedCheckIn);
                await _unitOfWork.SaveChangesAsync(ct);
            }, cancellationToken);
        }
        catch (DuplicateRecordException)
        {
            await RecordFailedAttemptAsync(
                claimedCheckIn,
                attempt,
                "PREDICTION_ALREADY_EXISTS",
                mlResult.HttpStatusCode,
                cancellationToken);

            return Result<CheckInResponseDto>.Failure(
                "Prediction already exists",
                "A prediction has already been persisted for this Check-in.",
                409);
        }

        return Result<CheckInResponseDto>.Success(
            CheckInMapping.ToResponseDto(claimedCheckIn, originalSnapshot, prediction),
            200);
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
