using System.Globalization;
using System.Text.RegularExpressions;

namespace LitmusTest.Evals.Checks;

public sealed record ExtractedNumber(double Value, string Text);

public static partial class NumberExtractor
{
    public static IReadOnlyList<ExtractedNumber> Extract(string text)
    {
        var excludedRanges = DatePattern().Matches(text)
            .Concat(OrdinalPattern().Matches(text))
            .Concat(QuarterPattern().Matches(text))
            .Select(m => (m.Index, End: m.Index + m.Length))
            .ToList();

        var results = new List<ExtractedNumber>();

        foreach (Match match in NumberPattern().Matches(text))
        {
            var start = match.Index;
            var end = match.Index + match.Length;

            if (excludedRanges.Any(r => start < r.End && end > r.Index))
                continue;

            var currency = match.Groups["currency"].Value;
            var sign = match.Groups["sign"].Value;
            var numberBody = match.Groups["num"].Value;
            var percent = match.Groups["pct"].Value;
            var suffix = match.Groups["suffix"].Value;
            var word = match.Groups["word"].Value;

            var isBareInteger = currency.Length == 0
                && sign.Length == 0
                && percent.Length == 0
                && suffix.Length == 0
                && word.Length == 0
                && !numberBody.Contains('.')
                && !numberBody.Contains(',');

            if (isBareInteger && numberBody.Length == 4)
            {
                var yearValue = double.Parse(numberBody, CultureInfo.InvariantCulture);
                if (yearValue is >= 1900 and <= 2100)
                    continue;
            }

            var value = double.Parse(numberBody.Replace(",", ""), CultureInfo.InvariantCulture);

            if (sign == "-")
                value = -value;

            value *= suffix.ToLowerInvariant() switch
            {
                "k" => 1_000,
                "m" => 1_000_000,
                _ => 1,
            };

            value *= word.ToLowerInvariant() switch
            {
                "thousand" => 1_000,
                "million" => 1_000_000,
                "billion" => 1_000_000_000,
                _ => 1,
            };

            results.Add(new ExtractedNumber(value, match.Value.Trim()));
        }

        return results;
    }

    [GeneratedRegex(@"\b\d{1,2}[/\-]\d{1,2}[/\-]\d{2,4}\b")]
    private static partial Regex DatePattern();

    [GeneratedRegex(@"\b\d+(?:st|nd|rd|th)\b", RegexOptions.IgnoreCase)]
    private static partial Regex OrdinalPattern();

    [GeneratedRegex(@"\bQ\d\b", RegexOptions.IgnoreCase)]
    private static partial Regex QuarterPattern();

    [GeneratedRegex(
        @"(?<currency>[$£€])?(?<sign>-)?(?<num>\d{1,3}(?:,\d{3})+(?:\.\d+)?|\d+(?:\.\d+)?)(?<pct>%)?(?<suffix>[kKmM])?(?:\s?(?<word>thousand|million|billion))?",
        RegexOptions.IgnoreCase)]
    private static partial Regex NumberPattern();
}
