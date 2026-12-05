namespace LitmusTest.Evals.Tests;

public class LlmJudgeCheckTests
{
    private sealed class FakeJudgeClient(string response) : IJudgeClient
    {
        public string? LastPrompt { get; private set; }

        public ValueTask<string> AskAsync(string prompt, CancellationToken ct = default)
        {
            LastPrompt = prompt;
            return ValueTask.FromResult(response);
        }
    }

    [Fact]
    public async Task RunAsync_ParsesFindingsFromJsonResponse()
    {
        var client = new FakeJudgeClient("""[{"severity":"Error","message":"tone is off","text":"ugh"}]""");
        var check = new LlmJudgeCheck("Tone", client, "Check the tone.");

        var findings = await check.RunAsync(new EvaluationContext("output", "source"));

        var finding = Assert.Single(findings);
        Assert.Equal("Tone", finding.CheckName);
        Assert.Equal(Severity.Error, finding.Severity);
        Assert.Equal("tone is off", finding.Message);
        Assert.Equal("ugh", finding.Text);
    }

    [Fact]
    public async Task RunAsync_ReturnsEmptyFindingsForEmptyJsonArray()
    {
        var client = new FakeJudgeClient("[]");
        var check = new LlmJudgeCheck("Tone", client, "Check the tone.");

        var findings = await check.RunAsync(new EvaluationContext("output", "source"));

        Assert.Empty(findings);
    }

    [Fact]
    public async Task RunAsync_ToleratesSurroundingProseAroundJsonArray()
    {
        var client = new FakeJudgeClient(
            """Sure thing! Here you go: [{"severity":"Warning","message":"minor issue","text":"x"}] Hope that helps!""");
        var check = new LlmJudgeCheck("Tone", client, "Check the tone.");

        var findings = await check.RunAsync(new EvaluationContext("output", "source"));

        var finding = Assert.Single(findings);
        Assert.Equal(Severity.Warning, finding.Severity);
    }

    [Fact]
    public async Task RunAsync_IncludesInstructionsAndContextInPrompt()
    {
        var client = new FakeJudgeClient("[]");
        var check = new LlmJudgeCheck("Tone", client, "Check for a dismissive tone.");

        await check.RunAsync(new EvaluationContext("the output text", "the source text"));

        Assert.Contains("Check for a dismissive tone.", client.LastPrompt);
        Assert.Contains("the output text", client.LastPrompt);
        Assert.Contains("the source text", client.LastPrompt);
    }

    [Fact]
    public async Task RunAsync_UsesCustomPromptBuilderAndResponseParserWhenProvided()
    {
        var client = new FakeJudgeClient("CUSTOM_RESPONSE");
        var check = new LlmJudgeCheck(
            "Custom",
            client,
            "ignored",
            promptBuilder: (ctx, _) => $"custom prompt for {ctx.Output}",
            responseParser: response => [new Finding("Custom", Severity.Info, response, "")]);

        var findings = await check.RunAsync(new EvaluationContext("out", "src"));

        Assert.Contains("custom prompt for out", client.LastPrompt);
        Assert.Equal("CUSTOM_RESPONSE", findings.Single().Message);
    }
}
