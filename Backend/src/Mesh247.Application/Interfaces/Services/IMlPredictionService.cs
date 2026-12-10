using Mesh247.Application.Dtos.Ml;

namespace Mesh247.Application.Interfaces.Services;

public sealed record MlPredictionCallResult
{
    private MlPredictionCallResult(
        bool isSuccess,
        MlPredictionResponseDto? response,
        int? httpStatusCode,
        string? errorCode,
        bool isRetryable)
    {
        IsSuccess = isSuccess;
        Response = response;
        HttpStatusCode = httpStatusCode;
        ErrorCode = errorCode;
        IsRetryable = isRetryable;
    }

    public bool IsSuccess { get; }

    public MlPredictionResponseDto? Response { get; }

    public int? HttpStatusCode { get; }

    public string? ErrorCode { get; }

    public bool IsRetryable { get; }

    public static MlPredictionCallResult Success(
        MlPredictionResponseDto response,
        int httpStatusCode = 200) =>
        new(true, response, httpStatusCode, null, false);

    public static MlPredictionCallResult Failure(
        string errorCode,
        bool isRetryable,
        int? httpStatusCode = null) =>
        new(false, null, httpStatusCode, errorCode, isRetryable);
}

public interface IMlPredictionService
{
    Task<MlPredictionCallResult> PredictAsync(
        MlPredictionRequestDto request,
        CancellationToken cancellationToken = default);
}
