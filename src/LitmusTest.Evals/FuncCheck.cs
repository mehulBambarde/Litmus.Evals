namespace LitmusTest.Evals;

internal sealed class FuncCheck(
    string name,
    Func<EvaluationContext, CancellationToken, ValueTask<IReadOnlyList<Finding>>> run) : ICheck
{
    public string Name { get; } = name;

    public ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default) =>
        run(context, ct);
}
