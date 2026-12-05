namespace LitmusTest.Evals;

public static class EvaluationPipeline
{
    public static async ValueTask<EvaluationResult> RunAsync(
        EvaluationContext context,
        IReadOnlyList<ICheck> deterministicChecks,
        ICheck? judge = null,
        Func<EvaluationResult, bool>? shouldRunJudge = null,
        CancellationToken ct = default)
    {
        var deterministicResult = await new Evaluator(deterministicChecks).RunAsync(context, ct);

        if (judge is null)
            return deterministicResult;

        var shouldRun = shouldRunJudge ?? (result => result.Passed);
        if (!shouldRun(deterministicResult))
            return deterministicResult;

        var judgeFindings = await judge.RunAsync(context, ct);
        return new EvaluationResult([..deterministicResult.Findings, ..judgeFindings]);
    }
}
