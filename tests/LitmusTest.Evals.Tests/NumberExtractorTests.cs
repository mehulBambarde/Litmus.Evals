using LitmusTest.Evals.Checks;

namespace LitmusTest.Evals.Tests;

public class NumberExtractorTests
{
    [Theory]
    [InlineData("Revenue was 1,234 units.", 1234)]
    [InlineData("The ratio was 1234.56 exactly.", 1234.56)]
    [InlineData("Growth of 12.5% year on year.", 12.5)]
    [InlineData("A change of -3 points.", -3)]
    [InlineData("Profit was £1.2m this year.", 1_200_000)]
    [InlineData("Costs were $4.5k last month.", 4_500)]
    [InlineData("Revenue grew to 1.2 million users.", 1_200_000)]
    [InlineData("The fund raised 3 billion dollars.", 3_000_000_000)]
    public void Extract_FindsExpectedValue(string text, double expectedValue)
    {
        var numbers = NumberExtractor.Extract(text);

        Assert.Contains(numbers, n => Math.Abs(n.Value - expectedValue) < 0.0001);
    }

    [Fact]
    public void Extract_TreatsPercentAndPlainNumberAsSameValue()
    {
        var withPercent = NumberExtractor.Extract("Margin was 12.5%.");
        var plain = NumberExtractor.Extract("Margin was 12.5.");

        Assert.Equal(plain.Single().Value, withPercent.Single().Value);
    }

    [Theory]
    [InlineData("The report covers fiscal year 2025.")]
    [InlineData("Results for Q3 were strong.")]
    [InlineData("The deadline is 12/03/2026.")]
    [InlineData("This is the 1st time we've seen this.")]
    public void Extract_IgnoresNonMeasurementNumbers(string text)
    {
        var numbers = NumberExtractor.Extract(text);

        Assert.Empty(numbers);
    }

    [Fact]
    public void Extract_IgnoresOrdinalsButKeepsAdjacentMeasurements()
    {
        var numbers = NumberExtractor.Extract("On the 3rd attempt, revenue reached 1,234.");

        Assert.Single(numbers);
        Assert.Equal(1234, numbers[0].Value);
    }

    [Fact]
    public void Extract_ReturnsEmptyForTextWithNoNumbers()
    {
        var numbers = NumberExtractor.Extract("No figures mentioned here at all.");

        Assert.Empty(numbers);
    }

    [Fact]
    public void Extract_HandlesMultipleNumbersInOneText()
    {
        var numbers = NumberExtractor.Extract("Revenue grew 12.5% to £4.5m, up from $3.2m, in Q3 2025.");

        Assert.Equal(3, numbers.Count);
        Assert.Contains(numbers, n => Math.Abs(n.Value - 12.5) < 0.0001);
        Assert.Contains(numbers, n => Math.Abs(n.Value - 4_500_000) < 0.0001);
        Assert.Contains(numbers, n => Math.Abs(n.Value - 3_200_000) < 0.0001);
    }
}
