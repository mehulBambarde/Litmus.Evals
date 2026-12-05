# Litmus.Evals

Deterministic-first evals for LLM output: cheap code-based checks run first, with an LLM judge as an optional later step.

```csharp
var context = new EvaluationContext(
    Output: "Revenue grew 12.4% to £4.5m in Q3.",
    Source: "Revenue grew 12.43% to £4.5 million in the third quarter.");

var noEmptyOutput = Check.From("NoEmptyOutput", ctx =>
    string.IsNullOrWhiteSpace(ctx.Output)
        ? [new Finding("NoEmptyOutput", Severity.Error, "output was empty", ctx.Output)]
        : []);

var evaluator = new Evaluator([new NumericGroundingCheck(), noEmptyOutput]);
var result = await evaluator.RunAsync(context);

Console.WriteLine(result.Passed); // true
```

> **Status: early preview.** The API is incomplete and may change without notice. Not yet published to NuGet.
