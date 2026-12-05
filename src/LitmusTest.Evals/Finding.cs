namespace LitmusTest.Evals;

public sealed record Finding(string CheckName, Severity Severity, string Message, string Text);
