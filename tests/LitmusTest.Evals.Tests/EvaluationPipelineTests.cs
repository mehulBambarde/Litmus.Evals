namespace LitmusTest.Evals.Tests;

public class EvaluationPipelineTests
{
    private sealed class FixedFindingCheck(string name, params Finding[] findings) : ICheck
    {
        public string Name => name;
        public int CallCount { get; private set; }

        public ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default)
        {
            CallCount++;
            return ValueTask.FromResult<IReadOnlyList<Finding>>(findings);
        }
    }

    [Fact]
    public async Task RunAsync_WithoutJudge_ReturnsDeterministicResultOnly()
    {
        var check = new FixedFindingCheck("A", new Finding("A", Severity.Warning, "w", "x"));

        var result = await EvaluationPipeline.RunAsync(new EvaluationContext("o", "s"), [check]);

        Assert.Single(result.Findings);
    }

    [Fact]
    public async Task RunAsync_RunsJudge_WhenDeterministicChecksPass()
    {
        var deterministic = new FixedFindingCheck("A");
        var judge = new FixedFindingCheck("Judge", new Finding("Judge", Severity.Warning, "subtle issue", "x"));

        var result = await EvaluationPipeline.RunAsync(new EvaluationContext("o", "s"), [deterministic], judge);

        Assert.Equal(1, judge.CallCount);
        var finding = Assert.Single(result.Findings);
        Assert.Equal("Judge", finding.CheckName);
    }

    [Fact]
    public async Task RunAsync_SkipsJudge_WhenDeterministicChecksFail()
    {
        var deterministic = new FixedFindingCheck("A", new Finding("A", Severity.Error, "bad", "x"));
        var judge = new FixedFindingCheck("Judge", new Finding("Judge", Severity.Warning, "subtle issue", "y"));

        var result = await EvaluationPipeline.RunAsync(new EvaluationContext("o", "s"), [deterministic], judge);

        Assert.Equal(0, judge.CallCount);
        var finding = Assert.Single(result.Findings);
        Assert.Equal("A", finding.CheckName);
    }

    [Fact]
    public async Task RunAsync_RespectsCustomShouldRunJudgePredicate()
    {
        var deterministic = new FixedFindingCheck("A", new Finding("A", Severity.Error, "bad", "x"));
        var judge = new FixedFindingCheck("Judge", new Finding("Judge", Severity.Info, "note", "y"));

        var result = await EvaluationPipeline.RunAsync(
            new EvaluationContext("o", "s"),
            [deterministic],
            judge,
            shouldRunJudge: _ => true);

        Assert.Equal(1, judge.CallCount);
        Assert.Equal(2, result.Findings.Count);
    }
}
