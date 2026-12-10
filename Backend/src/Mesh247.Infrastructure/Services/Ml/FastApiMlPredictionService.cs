using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Interfaces.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Mesh247.Infrastructure.Services.Ml;

public sealed class FastApiMlPredictionService : IMlPredictionService
{
    private const string ApiKeyHeaderName = "X-API-Key";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        PropertyNameCaseInsensitive = false
    };

    private readonly HttpClient _httpClient;
    private readonly MlServiceOptions _options;
    private readonly ILogger<FastApiMlPredictionService> _logger;

    public FastApiMlPredictionService(
        HttpClient httpClient,
        IOptions<MlServiceOptions> options,
        ILogger<FastApiMlPredictionService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<MlPredictionCallResult> PredictAsync(
        MlPredictionRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(_options.BaseUrl) ||
            string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogWarning("ML prediction call aborted: MlService configuration is incomplete.");
            return MlPredictionCallResult.Failure("ML_NOT_CONFIGURED", isRetryable: false);
        }

        if (!Uri.TryCreate(_options.BaseUrl.TrimEnd('/') + "/predict", UriKind.Absolute, out var predictUri))
        {
            _logger.LogWarning("ML prediction call aborted: MlService BaseUrl is invalid.");
            return MlPredictionCallResult.Failure("ML_NOT_CONFIGURED", isRetryable: false);
        }

        var payloadJson = JsonSerializer.Serialize(request, SerializerOptions);

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, predictUri)
        {
            Content = new StringContent(payloadJson, Encoding.UTF8, "application/json")
        };
        httpRequest.Headers.TryAddWithoutValidation(ApiKeyHeaderName, _options.ApiKey);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            using var httpResponse = await _httpClient.SendAsync(httpRequest, cancellationToken);
            stopwatch.Stop();

            var statusCode = (int)httpResponse.StatusCode;

            if (httpResponse.StatusCode == HttpStatusCode.OK)
            {
                return await HandleSuccessResponseAsync(httpResponse, stopwatch.ElapsedMilliseconds, cancellationToken);
            }

            var (errorCode, isRetryable) = MapHttpError(httpResponse.StatusCode);

            _logger.LogWarning(
                "ML prediction request failed with HTTP {StatusCode} ({ErrorCode}) in {ElapsedMs}ms.",
                statusCode,
                errorCode,
                stopwatch.ElapsedMilliseconds);

            return MlPredictionCallResult.Failure(errorCode, isRetryable, statusCode);
        }
        catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TaskCanceledException)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                "ML prediction request timed out after {ElapsedMs}ms.",
                stopwatch.ElapsedMilliseconds);

            return MlPredictionCallResult.Failure("ML_TIMEOUT", isRetryable: true);
        }
        catch (HttpRequestException ex)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                ex,
                "ML prediction request encountered a network error after {ElapsedMs}ms.",
                stopwatch.ElapsedMilliseconds);

            return MlPredictionCallResult.Failure("ML_NETWORK_ERROR", isRetryable: true);
        }
        catch (JsonException)
        {
            stopwatch.Stop();
            _logger.LogWarning(
                "ML prediction response contained malformed JSON after {ElapsedMs}ms.",
                stopwatch.ElapsedMilliseconds);

            return MlPredictionCallResult.Failure("ML_INVALID_RESPONSE", isRetryable: false, 200);
        }
    }

    private async Task<MlPredictionCallResult> HandleSuccessResponseAsync(
        HttpResponseMessage httpResponse,
        long elapsedMs,
        CancellationToken cancellationToken)
    {
        var body = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        if (string.IsNullOrWhiteSpace(body))
        {
            _logger.LogWarning("ML prediction returned an empty 200 response body in {ElapsedMs}ms.", elapsedMs);
            return MlPredictionCallResult.Failure("ML_INVALID_RESPONSE", isRetryable: false, 200);
        }

        MlPredictionResponseDto? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<MlPredictionResponseDto>(body, SerializerOptions);
        }
        catch (JsonException)
        {
            _logger.LogWarning("ML prediction returned malformed JSON in {ElapsedMs}ms.", elapsedMs);
            return MlPredictionCallResult.Failure("ML_INVALID_RESPONSE", isRetryable: false, 200);
        }

        if (!IsValidResponse(parsed))
        {
            _logger.LogWarning("ML prediction returned an invalid or non-finite payload in {ElapsedMs}ms.", elapsedMs);
            return MlPredictionCallResult.Failure("ML_INVALID_RESPONSE", isRetryable: false, 200);
        }

        _logger.LogInformation(
            "ML prediction succeeded (Model={ModelName}, Version={ModelVersion}, ExplanationStatus={ExplanationStatus}) in {ElapsedMs}ms.",
            parsed!.ModelName,
            parsed.ModelVersion,
            parsed.ExplanationStatus,
            elapsedMs);

        return MlPredictionCallResult.Success(parsed, 200);
    }

    private static bool IsValidResponse(MlPredictionResponseDto? response)
    {
        if (response is null ||
            !double.IsFinite(response.Prediction) ||
            string.IsNullOrWhiteSpace(response.ModelName) ||
            string.IsNullOrWhiteSpace(response.ModelVersion) ||
            string.IsNullOrWhiteSpace(response.ExplanationStatus))
        {
            return false;
        }

        if (response.Explanations is not null)
        {
            foreach (var item in response.Explanations)
            {
                if (item is null ||
                    string.IsNullOrWhiteSpace(item.Feature) ||
                    !double.IsFinite(item.ShapValue) ||
                    string.IsNullOrWhiteSpace(item.Direction))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static (string ErrorCode, bool IsRetryable) MapHttpError(HttpStatusCode statusCode) =>
        statusCode switch
        {
            HttpStatusCode.Unauthorized => ("ML_AUTH_FAILED", false),
            HttpStatusCode.UnprocessableEntity => ("ML_CONTRACT_ERROR", false),
            HttpStatusCode.InternalServerError => ("ML_SERVER_ERROR", true),
            HttpStatusCode.ServiceUnavailable => ("ML_UNAVAILABLE", true),
            _ => ("ML_UNEXPECTED_ERROR", (int)statusCode >= 500)
        };
}
