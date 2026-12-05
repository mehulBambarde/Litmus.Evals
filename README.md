# LitmusTest.Evals

Deterministic-first evals for LLM output: cheap code-based checks run first, with an LLM judge as an optional later step.

The idea: most things worth checking about an LLM's output (does a number it quotes actually appear in the source, is the output empty, does it contain banned phrases, ...) can be verified with plain code, far more cheaply and reliably than by asking another LLM. LitmusTest.Evals runs those checks first and treats an LLM judge as a fallback for the subset of questions code genuinely can't answer.

## Install

```sh
dotnet add package LitmusTest.Evals --version 0.1.1-alpha
```

Published at [nuget.org/packages/LitmusTest.Evals](https://www.nuget.org/packages/LitmusTest.Evals).

## Quickstart

```csharp
using LitmusTest.Evals;
using LitmusTest.Evals.Checks;

var context = new EvaluationContext(
    Output: "Revenue grew 12.4% to £4.5m in Q3, beating expectations.",
    Source: "Revenue grew 12.43% to £4.5 million in the third quarter, beating analyst expectations.");

var evaluator = new Evaluator([new NumericGroundingCheck()]);
var result = await evaluator.RunAsync(context);

Console.WriteLine(result.Passed); // true — 12.4% and £4.5m are both grounded in the source within tolerance
```

A runnable version of this lives in [`samples/LitmusTest.Evals.Sample`](samples/LitmusTest.Evals.Sample).

## Writing your own checks

Every project cares about different things, so a check is just an `ICheck`. For anything beyond a one-liner, implement the interface directly; for a quick lambda, use `Check.From`:

```csharp
var noEmptyOutput = Check.From("NoEmptyOutput", ctx =>
    string.IsNullOrWhiteSpace(ctx.Output)
        ? [new Finding("NoEmptyOutput", Severity.Error, "output was empty", ctx.Output)]
        : []);

var evaluator = new Evaluator([new NumericGroundingCheck(), noEmptyOutput]);
```

An async overload is also available for checks that need to call out (a database, an API, etc.).

## How it works

- An `Evaluator` runs a list of `ICheck`s in order against an `EvaluationContext` (the LLM `Output` and the `Source` it should be grounded in).
- Each check returns zero or more `Finding`s with a `Severity` of `Info`, `Warning`, or `Error`.
- The resulting `EvaluationResult.Passed` is `true` only when none of the findings are `Error`.

## Built-in checks

- **`NumericGroundingCheck`** — extracts every number from the output (handling currency, percentages, and magnitude words like "1.2 million") and reports an `Error` for any that doesn't appear in the source within a configurable relative tolerance (default 0.5%).

## LLM judge

`LlmJudgeCheck` is an `ICheck` that asks an LLM to find the subset of issues plain code can't (tone, nuance, instruction-following). It's provider-agnostic: you implement a tiny `IJudgeClient` wrapping whatever client you already have (a raw API call or an Agent), and hand `LlmJudgeCheck` your eval prompt:

```csharp
public sealed class MyClient : IJudgeClient
{
    public async ValueTask<string> AskAsync(string prompt, CancellationToken ct = default) =>
        await myAnthropicOrAgentClient.CompleteAsync(prompt, ct);
}

var judge = new LlmJudgeCheck("Tone", new MyClient(), "Flag any dismissive or overconfident tone.");
```

Use `EvaluationPipeline.RunAsync` to run the judge only when it's worth the API call — by default, only when the deterministic checks already passed:

```csharp
var result = await EvaluationPipeline.RunAsync(
    context,
    deterministicChecks: [new NumericGroundingCheck()],
    judge: judge);
```

## CLI

`LitmusTest.Evals.Cli` runs the built-in checks from the command line, for CI pipelines that don't want to write C#. Install it as a .NET global tool:

```sh
dotnet tool install -g LitmusTest.Evals.Cli --version 0.1.1-alpha
```

```sh
litmus-evals check --output "Revenue grew 50%." --source "Revenue grew 12.43% last year."
# Passed: False
#   [Error] NumericGrounding: '50%' was not found in the source. Closest source value: '12.43%'.
# exit code 1

litmus-evals check --output-file out.txt --source-file src.txt --tolerance 0.01 --format json
```

Exit code is `0` on pass, `1` on a failed eval, `2` on a usage error.

## Roadmap

This is an early preview. Not yet implemented:

- **Plugin loading in the CLI** — running your own custom `ICheck`s from the command line, not just the built-in ones.
- **Judge-check plugging into the CLI** — wiring an `IJudgeClient` from CLI config/flags.

## Status

Early preview. The public API is incomplete and may change without notice between `0.1.1-alpha` and `1.0`.

## License

MIT
