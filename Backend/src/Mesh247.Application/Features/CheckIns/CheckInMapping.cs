using System.Text.Json;
using Mesh247.Application.Dtos.CheckIns;
using Mesh247.Application.Dtos.Ml;
using Mesh247.Application.Interfaces.Repositories;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;

namespace Mesh247.Application.Features.CheckIns;

internal static class CheckInMapping
{
    public static bool TryParseProcessingStatus(string? value, out ProcessingStatus status)
    {
        status = default;
        if (string.IsNullOrWhiteSpace(value) || int.TryParse(value.Trim(), out _))
        {
            return false;
        }

        return Enum.TryParse(value.Trim(), ignoreCase: true, out status) && Enum.IsDefined(status);
    }

    public static bool TryParseExplanationDirection(string? value, out ExplanationDirection direction)
    {
        direction = default;
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        switch (value.Trim())
        {
            case "increases_prediction":
                direction = ExplanationDirection.IncreasesPrediction;
                return true;
            case "decreases_prediction":
                direction = ExplanationDirection.DecreasesPrediction;
                return true;
            case "no_effect":
                direction = ExplanationDirection.NoEffect;
                return true;
            default:
                return false;
        }
    }

    public static string ToContractDirection(ExplanationDirection direction) => direction switch
    {
        ExplanationDirection.IncreasesPrediction => "increases_prediction",
        ExplanationDirection.DecreasesPrediction => "decreases_prediction",
        ExplanationDirection.NoEffect => "no_effect",
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unsupported explanation direction.")
    };

    public static bool TryBuildExplanations(
        IReadOnlyList<MlExplanationItemDto>? source,
        out List<PredictionExplanation> explanations)
    {
        explanations = [];
        if (source is null || source.Count == 0)
        {
            return true;
        }

        for (var i = 0; i < source.Count; i++)
        {
            var item = source[i];
            if (!TryParseExplanationDirection(item.Direction, out var direction))
            {
                explanations.Clear();
                return false;
            }

            explanations.Add(new PredictionExplanation
            {
                FeatureName = item.Feature,
                ShapValue = item.ShapValue,
                Direction = direction,
                DisplayOrder = i + 1
            });
        }

        return true;
    }

    public static CheckInResponseDto ToResponseDto(
        CheckIn checkIn,
        CheckInProfileSnapshot snapshot,
        Prediction? prediction = null)
    {
        var effectivePrediction = prediction ?? checkIn.Prediction;

        return new CheckInResponseDto(
            checkIn.Id,
            DateTime.SpecifyKind(checkIn.SubmittedAtUtc, DateTimeKind.Utc),
            checkIn.MentalFatigueScore,
            checkIn.ResourceAllocation,
            checkIn.ProcessingStatus.ToString(),
            checkIn.AttemptCount,
            checkIn.LastErrorCode,
            new CheckInProfileSnapshotDto(
                snapshot.Gender.ToString(),
                snapshot.CompanyType.ToString(),
                snapshot.Designation,
                snapshot.WorkHoursPerDay,
                snapshot.WfhSetupAvailable ? "Yes" : "No",
                DateTime.SpecifyKind(snapshot.CapturedAtUtc, DateTimeKind.Utc)),
            effectivePrediction is null ? null : ToPredictionDto(effectivePrediction));
    }

    public static string MapFeatureDisplayName(string featureName) => featureName switch
    {
        "Mental Fatigue Score" => "Mental Fatigue",
        "Resource Allocation" => "Resource Allocation",
        "WFH Setup Available" => "Work-from-home Setup",
        "Gender" => "Gender",
        "Company Type" => "Company Type",
        "Designation" => "Designation",
        _ => featureName
    };

    public static CheckInHistoryItemDto ToHistoryItemDto(CheckInHistoryReadModel item) =>
        new(
            item.CheckInId,
            DateTime.SpecifyKind(item.SubmittedAtUtc, DateTimeKind.Utc),
            item.MentalFatigueScore,
            item.ResourceAllocation,
            item.ProcessingStatus.ToString(),
            item.BurnRateScore,
            item.RiskLevel?.ToString(),
            item.TopFactorFeatureName,
            item.TopFactorFeatureName is null ? null : MapFeatureDisplayName(item.TopFactorFeatureName));

    private static PredictionResponseDto ToPredictionDto(Prediction prediction)
    {
        var explanations = prediction.Explanations
            .OrderBy(e => e.DisplayOrder)
            .Select(e => new PredictionExplanationDto(
                e.FeatureName,
                MapFeatureDisplayName(e.FeatureName),
                e.ShapValue,
                ToContractDirection(e.Direction),
                e.DisplayOrder))
            .ToList();

        var imputedFeatures = ParseImputedFeatures(prediction.ImputedFeatures);

        return new PredictionResponseDto(
            prediction.BurnRateScore,
            prediction.RiskLevel.ToString(),
            prediction.ModelName,
            prediction.ModelVersion,
            prediction.ExplanationStatus,
            explanations,
            imputedFeatures,
            prediction.ModelNote,
            DateTime.SpecifyKind(prediction.CreatedAtUtc, DateTimeKind.Utc));
    }

    private static IReadOnlyList<string> ParseImputedFeatures(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<string>();
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return Array.Empty<string>();
        }
    }
}
