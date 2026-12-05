namespace LitmusTest.Evals;

public static class Check
{
    public static ICheck From(string name, Func<EvaluationContext, IReadOnlyList<Finding>> check) =>
        new FuncCheck(name, (context, _) => ValueTask.FromResult(check(context)));

    public static ICheck From(
        string name,
        Func<EvaluationContext, CancellationToken, ValueTask<IReadOnlyList<Finding>>> check) =>
        new FuncCheck(name, check);
}
