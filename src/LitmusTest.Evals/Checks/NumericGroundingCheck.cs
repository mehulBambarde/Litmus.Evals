namespace LitmusTest.Evals.Checks;

public sealed class NumericGroundingCheck(double relativeTolerance = 0.005) : ICheck
{
    public string Name => "NumericGrounding";

    public ValueTask<IReadOnlyList<Finding>> RunAsync(EvaluationContext context, CancellationToken ct = default)
    {
        var outputNumbers = NumberExtractor.Extract(context.Output);
        var sourceNumbers = NumberExtractor.Extract(context.Source);

        var findings = new List<Finding>();

        foreach (var outputNumber in outputNumbers)
        {
            var isGrounded = sourceNumbers.Any(sourceNumber => IsWithinTolerance(outputNumber.Value, sourceNumber.Value));

            if (isGrounded)
                continue;

            var message = sourceNumbers.Count == 0
                ? $"'{outputNumber.Text}' was not found in the source, which contains no numbers."
                : $"'{outputNumber.Text}' was not found in the source. Closest source value: '{FindClosest(outputNumber.Value, sourceNumbers).Text}'.";

            findings.Add(new Finding(Name, Severity.Error, message, outputNumber.Text));
        }

        return ValueTask.FromResult<IReadOnlyList<Finding>>(findings);
    }

    private bool IsWithinTolerance(double a, double b)
    {
        var scale = Math.Max(Math.Max(Math.Abs(a), Math.Abs(b)), double.Epsilon);
        return Math.Abs(a - b) / scale <= relativeTolerance;
    }

    private static ExtractedNumber FindClosest(double value, IReadOnlyList<ExtractedNumber> candidates) =>
        candidates.OrderBy(c => Math.Abs(c.Value - value)).First();
}
