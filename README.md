# Litmus.Evals

Deterministic-first evals for LLM output: cheap code-based checks run first, with an LLM judge as an optional later step.

The idea: most things worth checking about an LLM's output (does a number it quotes actually appear in the source, is the output empty, does it contain banned phrases, ...) can be verified with plain code, far more cheaply and reliably than by asking another LLM. Litmus.Evals runs those checks first and treats an LLM judge as a fallback for the subset of questions code genuinely can't answer — not yet implemented, see [Roadmap](#roadmap).

## Install

```sh
dotnet add package Litmus.Evals --version 0.1.0-alpha
```

> Not yet published to NuGet — see [Status](#status).

## Quickstart

```csharp
using Litmus.Evals;
using Litmus.Evals.Checks;

var context = new EvaluationContext(
    Output: "Revenue grew 12.4% to £4.5m in Q3, beating expectations.",
    Source: "Revenue grew 12.43% to £4.5 million in the third quarter, beating analyst expectations.");

var evaluator = new Evaluator([new NumericGroundingCheck()]);
var result = await evaluator.RunAsync(context);

Console.WriteLine(result.Passed); // true — 12.4% and £4.5m are both grounded in the source within tolerance
```

A runnable version of this lives in [`samples/Litmus.Evals.Sample`](samples/Litmus.Evals.Sample).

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

## Roadmap

This is an early preview. Not yet implemented:

- **LLM judge** — an optional `ICheck` that defers to an LLM for the subset of questions code can't answer, running only after the deterministic checks.
- **CLI** — a command-line runner for CI pipelines that don't want to write C#.
- **CI** — automated build/test on this repo itself.

## Status

Early preview. The public API is incomplete and may change without notice between `0.1.0-alpha` and `1.0`.

## License

MIT
