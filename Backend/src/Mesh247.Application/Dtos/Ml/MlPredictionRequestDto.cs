using System.Text.Json.Serialization;
using Mesh247.Domain.Entities;

namespace Mesh247.Application.Dtos.Ml;

public sealed record MlPredictionRequestDto
{
    [JsonPropertyName("gender")]
    public string? Gender { get; init; }

    [JsonPropertyName("company_type")]
    public string CompanyType { get; init; } = string.Empty;

    [JsonPropertyName("wfh_setup_available")]
    public string WfhSetupAvailable { get; init; } = string.Empty;

    [JsonPropertyName("designation")]
    public int Designation { get; init; }

    [JsonPropertyName("resource_allocation")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int? ResourceAllocation { get; init; }

    [JsonPropertyName("mental_fatigue_score")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public double? MentalFatigueScore { get; init; }

    public static MlPredictionRequestDto FromCheckInAndSnapshot(
        CheckIn checkIn,
        CheckInProfileSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(checkIn);
        ArgumentNullException.ThrowIfNull(snapshot);

        return new MlPredictionRequestDto
        {
            Gender = snapshot.Gender.ToString(),
            CompanyType = snapshot.CompanyType.ToString(),
            WfhSetupAvailable = snapshot.WfhSetupAvailable ? "Yes" : "No",
            Designation = snapshot.Designation,
            ResourceAllocation = checkIn.ResourceAllocation,
            MentalFatigueScore = checkIn.MentalFatigueScore
        };
    }
}
