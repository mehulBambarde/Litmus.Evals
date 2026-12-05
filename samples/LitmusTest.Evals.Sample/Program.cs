using LitmusTest.Evals;
using LitmusTest.Evals.Checks;

var context = new EvaluationContext(
    Output: "Revenue grew 12.4% to £4.5m in Q3, beating expectations.",
    Source: "Revenue grew 12.43% to £4.5 million in the third quarter, beating analyst expectations.");

var noEmptyOutput = Check.From("NoEmptyOutput", ctx =>
    string.IsNullOrWhiteSpace(ctx.Output)
        ? [new Finding("NoEmptyOutput", Severity.Error, "output was empty", ctx.Output)]
        : []);

var evaluator = new Evaluator([new NumericGroundingCheck(), noEmptyOutput]);
var result = await evaluator.RunAsync(context);

Console.WriteLine($"Passed: {result.Passed}");

foreach (var finding in result.Findings)
    Console.WriteLine($"  [{finding.Severity}] {finding.CheckName}: {finding.Message}");
