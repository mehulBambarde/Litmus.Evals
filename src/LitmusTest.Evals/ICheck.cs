namespace LitmusTest.Evals;

public interface ICheck
{
    string Name { get; }

    ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default);
}
