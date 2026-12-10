using System.Net;
using System.Text;
using System.Text.Json;
using Mesh247.Application.Common.Options;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure.Services.Ml;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Services.Ml;

public sealed class FastApiMlPredictionServiceTests
{
    private const string TestBaseUrl = "http://localhost:8000";
    private const string TestApiKey = "unit-test-only-api-key";

    private static FastApiMlPredictionService CreateService(
        MockHttpMessageHandler handler,
        MlServiceOptions? options = null)
    {
        var effectiveOptions = options ?? new MlServiceOptions
        {
            BaseUrl = TestBaseUrl,
            ApiKey = TestApiKey,
            TimeoutSeconds = 15
        };

        var httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(effectiveOptions.TimeoutSeconds)
        };

        return new FastApiMlPredictionService(
            httpClient,
            Options.Create(effectiveOptions),
            NullLogger<FastApiMlPredictionService>.Instance);
    }

    private static string CreateValidResponseJson() => """
        {
          "prediction": 0.5574760455548019,
          "model_name": "ExtraTreesRegressor",
          "model_version": "1.0",
          "explanation_status": "available",
          "explanations": [
            {
              "feature": "Mental Fatigue Score",
              "shap_value": 0.1288163429087399,
              "direction": "increases_prediction"
            },
            {
              "feature": "Designation",
              "shap_value": -0.023517577769353582,
              "direction": "decreases_prediction"
            }
          ],
          "imputed_features": [],
          "note": "SHAP values explain model predictions and do not establish causality."
        }
        """;

    [Fact]
    public async Task PredictAsync_SendsCorrectUrlHeaderAndExactSnakeCaseJson_ExcludesWorkHoursAndUserId()
    {
        HttpRequestMessage? capturedRequest = null;
        string? capturedBody = null;

        var handler = new MockHttpMessageHandler(async (req, ct) =>
        {
            capturedRequest = req;
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(CreateValidResponseJson(), Encoding.UTF8, "application/json")
            };
        });

        var checkIn = new CheckIn
        {
            UserId = "user-secret-123",
            MentalFatigueScore = 6.5,
            ResourceAllocation = 7
        };

        var snapshot = new CheckInProfileSnapshot
        {
            CheckInId = checkIn.Id,
            Gender = Gender.Female,
            CompanyType = CompanyType.Product,
            Designation = 2,
            WorkHoursPerDay = 9.5m,
            WfhSetupAvailable = true
        };

        var dto = MlPredictionRequestDto.FromCheckInAndSnapshot(checkIn, snapshot);
        var service = CreateService(handler);

        var result = await service.PredictAsync(dto);

        Assert.True(result.IsSuccess);
        Assert.NotNull(capturedRequest);
        Assert.Equal(HttpMethod.Post, capturedRequest!.Method);
        Assert.Equal("http://localhost:8000/predict", capturedRequest.RequestUri!.ToString());
        Assert.True(capturedRequest.Headers.TryGetValues("X-API-Key", out var apiKeyValues));
        Assert.Equal(TestApiKey, apiKeyValues!.Single());

        Assert.NotNull(capturedBody);
        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;

        var properties = root.EnumerateObject().Select(p => p.Name).OrderBy(n => n).ToArray();
        Assert.Equal(
            ["company_type", "designation", "gender", "mental_fatigue_score", "resource_allocation", "wfh_setup_available"],
            properties);

        Assert.Equal("Female", root.GetProperty("gender").GetString());
        Assert.Equal("Product", root.GetProperty("company_type").GetString());
        Assert.Equal("Yes", root.GetProperty("wfh_setup_available").GetString());
        Assert.Equal(2, root.GetProperty("designation").GetInt32());
        Assert.Equal(7, root.GetProperty("resource_allocation").GetInt32());
        Assert.Equal(6.5, root.GetProperty("mental_fatigue_score").GetDouble());

        Assert.DoesNotContain("work_hours", capturedBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("WorkHoursPerDay", capturedBody, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("user-secret-123", capturedBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task PredictAsync_MapsWfhFalseToNo_AndPreservesNullNumericKeysInJson()
    {
        string? capturedBody = null;

        var handler = new MockHttpMessageHandler(async (req, ct) =>
        {
            capturedBody = await req.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(CreateValidResponseJson(), Encoding.UTF8, "application/json")
            };
        });

        var dto = new MlPredictionRequestDto
        {
            Gender = "Male",
            CompanyType = "Service",
            WfhSetupAvailable = "No",
            Designation = 4,
            ResourceAllocation = null,
            MentalFatigueScore = null
        };

        var service = CreateService(handler);
        var result = await service.PredictAsync(dto);

        Assert.True(result.IsSuccess);
        Assert.NotNull(capturedBody);

        using var doc = JsonDocument.Parse(capturedBody!);
        var root = doc.RootElement;

        Assert.True(root.TryGetProperty("resource_allocation", out var resProp));
        Assert.Equal(JsonValueKind.Null, resProp.ValueKind);

        Assert.True(root.TryGetProperty("mental_fatigue_score", out var fatProp));
        Assert.Equal(JsonValueKind.Null, fatProp.ValueKind);

        Assert.Equal("No", root.GetProperty("wfh_setup_available").GetString());
    }

    [Fact]
    public async Task PredictAsync_DeserializesSuccessfulResponse_WithSignedShapValuesAndDirections()
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(CreateValidResponseJson(), Encoding.UTF8, "application/json")
            }));

        var service = CreateService(handler);
        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            Gender = "Female",
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 2,
            ResourceAllocation = 7,
            MentalFatigueScore = 6.5
        });

        Assert.True(result.IsSuccess);
        Assert.Equal(200, result.HttpStatusCode);
        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.Response);

        var response = result.Response!;
        Assert.Equal(0.5574760455548019, response.Prediction, precision: 12);
        Assert.Equal("ExtraTreesRegressor", response.ModelName);
        Assert.Equal("1.0", response.ModelVersion);
        Assert.Equal("available", response.ExplanationStatus);
        Assert.NotNull(response.Explanations);
        Assert.Equal(2, response.Explanations!.Count);

        Assert.Equal("Mental Fatigue Score", response.Explanations[0].Feature);
        Assert.Equal(0.1288163429087399, response.Explanations[0].ShapValue, precision: 12);
        Assert.Equal("increases_prediction", response.Explanations[0].Direction);

        Assert.Equal("Designation", response.Explanations[1].Feature);
        Assert.Equal(-0.023517577769353582, response.Explanations[1].ShapValue, precision: 12);
        Assert.Equal("decreases_prediction", response.Explanations[1].Direction);

        Assert.NotNull(response.ImputedFeatures);
        Assert.Empty(response.ImputedFeatures!);
        Assert.Equal("SHAP values explain model predictions and do not establish causality.", response.Note);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "ML_AUTH_FAILED", false, 401)]
    [InlineData(HttpStatusCode.UnprocessableEntity, "ML_CONTRACT_ERROR", false, 422)]
    [InlineData(HttpStatusCode.InternalServerError, "ML_SERVER_ERROR", true, 500)]
    [InlineData(HttpStatusCode.ServiceUnavailable, "ML_UNAVAILABLE", true, 503)]
    public async Task PredictAsync_MapsHttpErrorStatusesToSanitizedErrorCodes(
        HttpStatusCode statusCode,
        string expectedErrorCode,
        bool expectedRetryable,
        int expectedHttpStatus)
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(statusCode)
            {
                Content = new StringContent("{\"detail\":\"sensitive upstream internal trace\"}", Encoding.UTF8, "application/json")
            }));

        var service = CreateService(handler);
        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            Gender = "Female",
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 1,
            ResourceAllocation = 5,
            MentalFatigueScore = 5.0
        });

        Assert.False(result.IsSuccess);
        Assert.Null(result.Response);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Equal(expectedRetryable, result.IsRetryable);
        Assert.Equal(expectedHttpStatus, result.HttpStatusCode);
    }

    [Fact]
    public async Task PredictAsync_ReturnsTimeoutError_WhenHttpClientTimesOut()
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            throw new TaskCanceledException("The request timed out."));

        var service = CreateService(handler);
        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 1,
            ResourceAllocation = 5,
            MentalFatigueScore = 5.0
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("ML_TIMEOUT", result.ErrorCode);
        Assert.True(result.IsRetryable);
        Assert.Null(result.HttpStatusCode);
    }

    [Fact]
    public async Task PredictAsync_PropagatesCancellation_WhenCallerCancelsToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var handler = new MockHttpMessageHandler((_, ct) =>
            Task.FromCanceled<HttpResponseMessage>(ct));

        var service = CreateService(handler);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.PredictAsync(new MlPredictionRequestDto
            {
                CompanyType = "Product",
                WfhSetupAvailable = "Yes",
                Designation = 1,
                ResourceAllocation = 5,
                MentalFatigueScore = 5.0
            }, cts.Token));
    }

    [Fact]
    public async Task PredictAsync_ReturnsNetworkError_WhenHttpRequestExceptionOccurs()
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            throw new HttpRequestException("Connection refused"));

        var service = CreateService(handler);
        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 1,
            ResourceAllocation = 5,
            MentalFatigueScore = 5.0
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("ML_NETWORK_ERROR", result.ErrorCode);
        Assert.True(result.IsRetryable);
    }

    [Fact]
    public async Task PredictAsync_ReturnsInvalidResponse_WhenJsonIsMalformed()
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{ not-valid-json", Encoding.UTF8, "application/json")
            }));

        var service = CreateService(handler);
        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 1,
            ResourceAllocation = 5,
            MentalFatigueScore = 5.0
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("ML_INVALID_RESPONSE", result.ErrorCode);
        Assert.False(result.IsRetryable);
        Assert.Equal(200, result.HttpStatusCode);
    }

    [Fact]
    public async Task PredictAsync_ReturnsNotConfigured_WhenApiKeyOrBaseUrlMissing()
    {
        var handler = new MockHttpMessageHandler((_, _) =>
            throw new InvalidOperationException("HTTP call should not be executed when unconfigured."));

        var service = CreateService(handler, new MlServiceOptions
        {
            BaseUrl = TestBaseUrl,
            ApiKey = string.Empty,
            TimeoutSeconds = 15
        });

        var result = await service.PredictAsync(new MlPredictionRequestDto
        {
            CompanyType = "Product",
            WfhSetupAvailable = "Yes",
            Designation = 1,
            ResourceAllocation = 5,
            MentalFatigueScore = 5.0
        });

        Assert.False(result.IsSuccess);
        Assert.Equal("ML_NOT_CONFIGURED", result.ErrorCode);
        Assert.False(result.IsRetryable);
    }

    private sealed class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            _handler(request, cancellationToken);
    }
}
