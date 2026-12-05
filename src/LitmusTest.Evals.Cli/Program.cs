using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using LitmusTest.Evals;
using LitmusTest.Evals.Checks;

if (args.Length == 0 || args[0] != "check")
{
    PrintUsage();
    return 2;
}

var options = ParseArgs(args.Skip(1).ToArray());

if (options is null)
{
    PrintUsage();
    return 2;
}

string output;
string source;

try
{
    output = ReadTextOption(options, "output", "output-file");
    source = ReadTextOption(options, "source", "source-file");
}
catch (InvalidOperationException ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    return 2;
}

var tolerance = options.TryGetValue("tolerance", out var toleranceText)
    && double.TryParse(toleranceText, out var parsedTolerance)
        ? parsedTolerance
        : 0.005;

var format = options.GetValueOrDefault("format", "text");

var context = new EvaluationContext(output, source);
var evaluator = new Evaluator([new NumericGroundingCheck(tolerance)]);
var result = await evaluator.RunAsync(context);

if (format == "json")
{
    var jsonOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };
    Console.WriteLine(JsonSerializer.Serialize(result, jsonOptions));
}
else
{
    Console.WriteLine($"Passed: {result.Passed}");
    foreach (var finding in result.Findings)
        Console.WriteLine($"  [{finding.Severity}] {finding.CheckName}: {finding.Message}");
}

return result.Passed ? 0 : 1;

static Dictionary<string, string>? ParseArgs(string[] args)
{
    var options = new Dictionary<string, string>();

    for (var i = 0; i < args.Length; i++)
    {
        if (!args[i].StartsWith("--", StringComparison.Ordinal))
            return null;

        var key = args[i][2..];

        if (i + 1 >= args.Length)
            return null;

        options[key] = args[++i];
    }

    return options;
}

static string ReadTextOption(Dictionary<string, string> options, string textKey, string fileKey)
{
    if (options.TryGetValue(fileKey, out var path))
        return File.ReadAllText(path);

    if (options.TryGetValue(textKey, out var text))
        return text;

    throw new InvalidOperationException($"Missing --{textKey} or --{fileKey}.");
}

static void PrintUsage()
{
    Console.WriteLine("""
        Usage: litmus-evals check --output <text> | --output-file <path>
                                   --source <text> | --source-file <path>
                                   [--tolerance <relative-tolerance>]
                                   [--format text|json]
        """);
}
