using Mesh247.Application.Common.Options;
using Mesh247.Domain.Entities;
using Mesh247.Domain.Enums;
using Mesh247.Infrastructure.Services.RiskClassification;
using Microsoft.Extensions.Options;

namespace Mesh247.UnitTests.Services.RiskClassification;

public sealed class RiskClassifierTests
{
    private static RiskClassifier CreateDefaultClassifier() =>
        new(Options.Create(new RiskClassificationOptions
        {
            LowMaximum = 0.33,
            ModerateMaximum = 0.66
        }));

    [Theory]
    [InlineData(0.00, RiskLevel.Low)]
    [InlineData(0.15, RiskLevel.Low)]
    [InlineData(0.33, RiskLevel.Low)]
    [InlineData(0.3301, RiskLevel.Moderate)]
    [InlineData(0.50, RiskLevel.Moderate)]
    [InlineData(0.66, RiskLevel.Moderate)]
    [InlineData(0.6601, RiskLevel.High)]
    [InlineData(0.85, RiskLevel.High)]
    [InlineData(1.00, RiskLevel.High)]
    public void Classify_WithValidScoreAndDefaultThresholds_ReturnsExpectedRiskLevel(
        double score,
        RiskLevel expected)
    {
        var classifier = CreateDefaultClassifier();

        var classified = classifier.Classify(score);
        var tried = classifier.TryClassify(score, out var tryResult);

        Assert.Equal(expected, classified);
        Assert.True(tried);
        Assert.Equal(expected, tryResult);
    }

    [Theory]
    [InlineData(-0.0001)]
    [InlineData(-1.0)]
    [InlineData(1.0001)]
    [InlineData(2.5)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Classify_WithInvalidNonFiniteOrOutOfRangeScore_RejectsSafely(double invalidScore)
    {
        var classifier = CreateDefaultClassifier();

        var tried = classifier.TryClassify(invalidScore, out var tryResult);

        Assert.False(tried);
        Assert.Equal(RiskLevel.Unclassified, tryResult);
        Assert.Throws<ArgumentOutOfRangeException>(() => classifier.Classify(invalidScore));
    }

    [Theory]
    [InlineData(-0.1, 0.66)]
    [InlineData(0.33, 1.01)]
    [InlineData(0.50, 0.50)]
    [InlineData(0.70, 0.40)]
    [InlineData(double.NaN, 0.66)]
    [InlineData(0.33, double.PositiveInfinity)]
    public void Constructor_WithInvalidThresholds_ThrowsInvalidOperationException(
        double lowMaximum,
        double moderateMaximum)
    {
        var options = new RiskClassificationOptions
        {
            LowMaximum = lowMaximum,
            ModerateMaximum = moderateMaximum
        };

        Assert.False(options.IsValid());
        Assert.Throws<InvalidOperationException>(() => new RiskClassifier(Options.Create(options)));
    }

    [Fact]
    public void Classify_WithCustomConfiguredThresholds_UsesConfiguredBoundaries()
    {
        var classifier = new RiskClassifier(Options.Create(new RiskClassificationOptions
        {
            LowMaximum = 0.25,
            ModerateMaximum = 0.75
        }));

        Assert.Equal(RiskLevel.Low, classifier.Classify(0.25));
        Assert.Equal(RiskLevel.Moderate, classifier.Classify(0.26));
        Assert.Equal(RiskLevel.Moderate, classifier.Classify(0.75));
        Assert.Equal(RiskLevel.High, classifier.Classify(0.76));
    }

    [Fact]
    public void NewPrediction_DefaultsToUnclassified_AndPreservesExistingEnumNames()
    {
        var prediction = new Prediction();

        Assert.Equal(RiskLevel.Unclassified, prediction.RiskLevel);
        Assert.Equal(RiskLevel.Low, Enum.Parse<RiskLevel>("Low"));
        Assert.Equal(RiskLevel.Moderate, Enum.Parse<RiskLevel>("Moderate"));
        Assert.Equal(RiskLevel.High, Enum.Parse<RiskLevel>("High"));
        Assert.Equal(RiskLevel.Unclassified, Enum.Parse<RiskLevel>("Unclassified"));
    }
}
