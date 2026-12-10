using System.Text.Json.Serialization;

namespace Mesh247.Application.Dtos.Ml;

public sealed record MlPredictionResponseDto
{
    [JsonPropertyName("prediction")]
    public double Prediction { get; init; }

    [JsonPropertyName("model_name")]
    public string ModelName { get; init; } = string.Empty;

    [JsonPropertyName("model_version")]
    public string ModelVersion { get; init; } = string.Empty;

    [JsonPropertyName("explanation_status")]
    public string ExplanationStatus { get; init; } = string.Empty;

    [JsonPropertyName("explanations")]
    public IReadOnlyList<MlExplanationItemDto>? Explanations { get; init; }

    [JsonPropertyName("imputed_features")]
    public IReadOnlyList<string>? ImputedFeatures { get; init; }

    [JsonPropertyName("note")]
    public string? Note { get; init; }
}

public sealed record MlExplanationItemDto
{
    [JsonPropertyName("feature")]
    public string Feature { get; init; } = string.Empty;

    [JsonPropertyName("shap_value")]
    public double ShapValue { get; init; }

    [JsonPropertyName("direction")]
    public string Direction { get; init; } = string.Empty;
}
