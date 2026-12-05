namespace Litmus.Evals;

public sealed record EvaluationResult(IReadOnlyList<Finding> Findings)
{
    public bool Passed => Findings.All(f => f.Severity != Severity.Error);
}
