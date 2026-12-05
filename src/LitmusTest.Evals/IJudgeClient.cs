namespace LitmusTest.Evals;

public interface IJudgeClient
{
    ValueTask<string> AskAsync(string prompt, CancellationToken ct = default);
}
