using System.Text.Json;

namespace LitmusTest.Evals;

public sealed class LlmJudgeCheck(
    string name,
    IJudgeClient client,
    string instructions,
    Func<EvaluationContext, string, string>? promptBuilder = null,
    Func<string, IReadOnlyList<Finding>>? responseParser = null) : ICheck
{
    public string Name => name;

    public async ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default)
    {
        var prompt = (promptBuilder ?? DefaultPromptBuilder)(context, instructions);
        var response = await client.AskAsync(prompt, ct);
        return (responseParser ?? DefaultResponseParser)(response);
    }

    private static string DefaultPromptBuilder(EvaluationContext context, string instructions) =>
        $"""
        {instructions}

        Output:
        {context.Output}

        Source:
        {context.Source}

        Respond with ONLY a JSON array of findings, with no surrounding text, in this shape:
        """ + """

        [{"severity": "Info" | "Warning" | "Error", "message": "...", "text": "..."}]
        If there are no issues, respond with an empty array: []
        """;

    private IReadOnlyList<Finding> DefaultResponseParser(string response)
    {
        var json = ExtractJsonArray(response);
        var entries = JsonSerializer.Deserialize<List<JudgeFindingDto>>(json, JsonOptions) ?? [];

        return entries
            .Select(entry => new Finding(
                name,
                Enum.TryParse<Severity>(entry.Severity, ignoreCase: true, out var severity) ? severity : Severity.Error,
                entry.Message ?? string.Empty,
                entry.Text ?? string.Empty))
            .ToList();
    }

    private static string ExtractJsonArray(string response)
    {
        var start = response.IndexOf('[');
        var end = response.LastIndexOf(']');
        return start >= 0 && end > start ? response[start..(end + 1)] : "[]";
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private sealed record JudgeFindingDto(string? Severity, string? Message, string? Text);
}
