namespace LitmusTest.Evals.Tests;

public class CheckTests
{
    [Fact]
    public void From_Sync_SetsName()
    {
        var check = Check.From("MyCheck", _ => []);

        Assert.Equal("MyCheck", check.Name);
    }

    [Fact]
    public async Task From_Sync_RunsSuppliedFunction()
    {
        var check = Check.From("AlwaysFails", context =>
            [new Finding("AlwaysFails", Severity.Error, "forced failure", context.Output)]);

        var findings = await check.RunAsync(new EvaluationContext("output", "source"));

        var finding = Assert.Single(findings);
        Assert.Equal("forced failure", finding.Message);
        Assert.Equal("output", finding.Text);
    }

    [Fact]
    public async Task From_Async_RunsSuppliedFunction()
    {
        var check = Check.From("AsyncCheck", async (context, ct) =>
        {
            await Task.Yield();
            return (IReadOnlyList<Finding>)[new Finding("AsyncCheck", Severity.Warning, "async result", context.Source)];
        });

        var findings = await check.RunAsync(new EvaluationContext("output", "source"));

        var finding = Assert.Single(findings);
        Assert.Equal("async result", finding.Message);
    }

    [Fact]
    public async Task From_Async_PropagatesCancellationToken()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var check = Check.From("CancellableCheck", (_, ct) =>
        {
            ct.ThrowIfCancellationRequested();
            return ValueTask.FromResult<IReadOnlyList<Finding>>([]);
        });

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            check.RunAsync(new EvaluationContext("output", "source"), cts.Token).AsTask());
    }

    [Fact]
    public async Task From_WorksInsideEvaluator()
    {
        var customCheck = Check.From("NoEmptyOutput", context =>
            string.IsNullOrWhiteSpace(context.Output)
                ? [new Finding("NoEmptyOutput", Severity.Error, "output was empty", context.Output)]
                : []);

        var evaluator = new Evaluator([customCheck]);
        var result = await evaluator.RunAsync(new EvaluationContext("", "source"));

        Assert.False(result.Passed);
        Assert.Single(result.Findings);
    }
}
