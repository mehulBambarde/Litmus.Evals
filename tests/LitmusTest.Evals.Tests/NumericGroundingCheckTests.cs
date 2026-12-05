using LitmusTest.Evals.Checks;

namespace LitmusTest.Evals.Tests;

public class NumericGroundingCheckTests
{
    [Fact]
    public async Task RunAsync_PassesWhenNumberMatchesExactly()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Revenue was £4.5m.",
            Source: "Revenue was £4.5 million this year.");

        var findings = await check.RunAsync(context);

        Assert.Empty(findings);
    }

    [Fact]
    public async Task RunAsync_PassesWhenNumberMatchesWithinDefaultTolerance()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Growth was 12.4%.",
            Source: "Growth was 12.43% year on year.");

        var findings = await check.RunAsync(context);

        Assert.Empty(findings);
    }

    [Fact]
    public async Task RunAsync_FailsWhenNumberIsOutsideTolerance()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Revenue was £5m.",
            Source: "Revenue was £4.5m this year.");

        var findings = await check.RunAsync(context);

        var finding = Assert.Single(findings);
        Assert.Equal(Severity.Error, finding.Severity);
        Assert.Equal("NumericGrounding", finding.CheckName);
        Assert.Contains("£4.5m", finding.Message);
    }

    [Fact]
    public async Task RunAsync_FailsWithMessageWhenSourceHasNoNumbers()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Revenue was £5m.",
            Source: "Revenue grew steadily this year.");

        var findings = await check.RunAsync(context);

        var finding = Assert.Single(findings);
        Assert.Contains("no numbers", finding.Message);
    }

    [Fact]
    public async Task RunAsync_ReportsOneFindingPerUngroundedNumber()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Revenue was £5m and headcount grew 40%.",
            Source: "Revenue was £4.5m this year.");

        var findings = await check.RunAsync(context);

        Assert.Equal(2, findings.Count);
        Assert.All(findings, f => Assert.Equal(Severity.Error, f.Severity));
    }

    [Fact]
    public async Task RunAsync_IgnoresMixOfGroundedAndUngroundedNumbers()
    {
        var check = new NumericGroundingCheck();
        var context = new EvaluationContext(
            Output: "Revenue was £4.5m, up 40%.",
            Source: "Revenue was £4.5 million this year.");

        var findings = await check.RunAsync(context);

        var finding = Assert.Single(findings);
        Assert.Equal("40%", finding.Text);
    }

    [Fact]
    public async Task RunAsync_RespectsConfiguredTolerance()
    {
        var strict = new NumericGroundingCheck(relativeTolerance: 0.001);
        var context = new EvaluationContext(
            Output: "Growth was 12.4%.",
            Source: "Growth was 12.43% year on year.");

        var findings = await strict.RunAsync(context);

        Assert.Single(findings);
    }
}
