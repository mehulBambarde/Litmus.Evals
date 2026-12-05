namespace LitmusTest.Evals.Tests;

public class EvaluatorTests
{
    private sealed class FixedFindingCheck(string name, params Finding[] findings) : ICheck
    {
        public string Name => name;

        public ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default) =>
            ValueTask.FromResult<IReadOnlyList<Finding>>(findings);
    }

    [Fact]
    public async Task RunAsync_WithNoChecks_PassesWithNoFindings()
    {
        var evaluator = new Evaluator([]);
        var context = new EvaluationContext("output", "source");

        var result = await evaluator.RunAsync(context);

        Assert.Empty(result.Findings);
        Assert.True(result.Passed);
    }

    [Fact]
    public async Task RunAsync_CombinesFindingsFromAllChecksInOrder()
    {
        var checkA = new FixedFindingCheck("A", new Finding("A", Severity.Info, "a1", "x"));
        var checkB = new FixedFindingCheck("B", new Finding("B", Severity.Warning, "b1", "y"));
        var evaluator = new Evaluator([checkA, checkB]);
        var context = new EvaluationContext("output", "source");

        var result = await evaluator.RunAsync(context);

        Assert.Equal(2, result.Findings.Count);
        Assert.Equal("A", result.Findings[0].CheckName);
        Assert.Equal("B", result.Findings[1].CheckName);
    }

    [Theory]
    [InlineData(Severity.Info, true)]
    [InlineData(Severity.Warning, true)]
    [InlineData(Severity.Error, false)]
    public async Task RunAsync_PassedReflectsOnlyErrorSeverity(Severity severity, bool expectedPassed)
    {
        var check = new FixedFindingCheck("A", new Finding("A", severity, "msg", "text"));
        var evaluator = new Evaluator([check]);
        var context = new EvaluationContext("output", "source");

        var result = await evaluator.RunAsync(context);

        Assert.Equal(expectedPassed, result.Passed);
    }

    [Fact]
    public async Task RunAsync_FailsWhenAnyCheckProducesAnError()
    {
        var okCheck = new FixedFindingCheck("A", new Finding("A", Severity.Info, "ok", "x"));
        var failingCheck = new FixedFindingCheck("B", new Finding("B", Severity.Error, "bad", "y"));
        var evaluator = new Evaluator([okCheck, failingCheck]);
        var context = new EvaluationContext("output", "source");

        var result = await evaluator.RunAsync(context);

        Assert.False(result.Passed);
        Assert.Equal(2, result.Findings.Count);
    }
}
