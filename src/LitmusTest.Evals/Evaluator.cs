namespace LitmusTest.Evals;

public sealed class Evaluator(IReadOnlyList<ICheck> checks)
{
    public async ValueTask<EvaluationResult> RunAsync(EvaluationContext context, CancellationToken ct = default)
    {
        var findings = new List<Finding>();

        foreach (var check in checks)
        {
            var checkFindings = await check.RunAsync(context, ct);
            findings.AddRange(checkFindings);
        }

        return new EvaluationResult(findings);
    }
}
