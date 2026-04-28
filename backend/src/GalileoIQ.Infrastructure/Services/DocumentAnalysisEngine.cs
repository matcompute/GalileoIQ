using GalileoIQ.Domain.Enums;
using System.Text.RegularExpressions;

namespace GalileoIQ.Infrastructure.Services;

internal static class DocumentAnalysisEngine
{
    internal sealed record ExtractedFieldSeed(string FieldName, string FieldValue, double ConfidenceScore, string SourceSnippet);
    internal sealed record RiskFlagSeed(RiskSeverity Severity, string Type, string Message, string SourceSnippet);
    internal sealed record ComparisonEntry(string ChangeType, string Content);
    internal sealed record ComparisonOutcome(string Overview, IReadOnlyList<ComparisonEntry> Changes);

    private static readonly Regex MultiWhitespace = new(@"\s+", RegexOptions.Compiled);

    public static (string Summary, List<ExtractedFieldSeed> Fields, List<RiskFlagSeed> Risks) Analyze(
        string sourceText,
        DateTime? effectiveDateUtc,
        DateTime? expirationDateUtc,
        string counterparty,
        DocumentCategory category,
        DateTime nowUtc)
    {
        var fields = new List<ExtractedFieldSeed>();
        var risks = new List<RiskFlagSeed>();
        var lines = SplitLines(sourceText);

        if (!string.IsNullOrWhiteSpace(counterparty))
        {
            fields.Add(new ExtractedFieldSeed("Counterparty", counterparty, 1.0, "Captured during document ingest."));
        }

        if (effectiveDateUtc.HasValue)
        {
            fields.Add(new ExtractedFieldSeed("Effective Date", effectiveDateUtc.Value.ToString("yyyy-MM-dd"), 0.99, "Captured during document ingest."));
        }

        if (expirationDateUtc.HasValue)
        {
            fields.Add(new ExtractedFieldSeed("Expiration Date", expirationDateUtc.Value.ToString("yyyy-MM-dd"), 0.99, "Captured during document ingest."));
        }

        var fieldPatterns = new Dictionary<string, string>
        {
            ["Renewal Notice"] = @"renewal(?: notice| notice period| notice window)?\s*[:\-]\s*(.+)",
            ["Payment Terms"] = @"payment terms?\s*[:\-]\s*(.+)",
            ["Governing Law"] = @"governing law\s*[:\-]\s*(.+)",
            ["Jurisdiction"] = @"jurisdiction\s*[:\-]\s*(.+)",
            ["Liability"] = @"liability(?: cap)?\s*[:\-]\s*(.+)"
        };

        foreach (var line in lines)
        {
            foreach (var pattern in fieldPatterns)
            {
                var match = Regex.Match(line, pattern.Value, RegexOptions.IgnoreCase);
                if (!match.Success)
                {
                    continue;
                }

                fields.Add(new ExtractedFieldSeed(pattern.Key, Cleanup(match.Groups[1].Value), 0.91, line));
            }
        }

        var normalizedText = sourceText.ToLowerInvariant();

        if (normalizedText.Contains("automatic renewal") || normalizedText.Contains("automatically renew"))
        {
            risks.Add(new RiskFlagSeed(
                RiskSeverity.Medium,
                "Renewal",
                "The document contains automatic renewal language that may require a notice workflow.",
                FindSnippet(sourceText, "automatic renewal")));
        }

        if (normalizedText.Contains("unlimited liability"))
        {
            risks.Add(new RiskFlagSeed(
                RiskSeverity.High,
                "Liability",
                "Unlimited liability language appears in the latest version and should be reviewed by legal or finance.",
                FindSnippet(sourceText, "unlimited liability")));
        }

        if (normalizedText.Contains("exclusive jurisdiction"))
        {
            risks.Add(new RiskFlagSeed(
                RiskSeverity.Medium,
                "Jurisdiction",
                "The document sets an exclusive jurisdiction clause that may conflict with the standard playbook.",
                FindSnippet(sourceText, "exclusive jurisdiction")));
        }

        if ((category == DocumentCategory.Contract || category == DocumentCategory.Procurement) && !expirationDateUtc.HasValue)
        {
            risks.Add(new RiskFlagSeed(
                RiskSeverity.Medium,
                "MissingDate",
                "This document does not have an expiration date, which makes renewal monitoring harder.",
                "Metadata is missing an expiration date."));
        }

        if (expirationDateUtc.HasValue)
        {
            var daysToExpiry = (expirationDateUtc.Value.Date - nowUtc.Date).TotalDays;
            if (daysToExpiry <= 30)
            {
                risks.Add(new RiskFlagSeed(
                    daysToExpiry <= 14 ? RiskSeverity.High : RiskSeverity.Medium,
                    "Expiry",
                    $"The document expires in {Math.Max(0, (int)Math.Ceiling(daysToExpiry))} days.",
                    "Metadata shows the expiration date is approaching."));
            }
        }

        if (category == DocumentCategory.Invoice && normalizedText.Contains("net 15"))
        {
            risks.Add(new RiskFlagSeed(
                RiskSeverity.Low,
                "PaymentWindow",
                "The invoice uses an accelerated payment window of net 15 days.",
                FindSnippet(sourceText, "net 15")));
        }

        var summary = BuildSummary(sourceText);

        return (
            summary,
            fields.GroupBy(item => (item.FieldName, item.FieldValue)).Select(item => item.First()).ToList(),
            risks);
    }

    public static string BuildSummary(string sourceText)
    {
        var lines = SplitLines(sourceText)
            .Where(line => line.Length > 18)
            .Take(2)
            .ToList();

        if (lines.Count == 0)
        {
            return "Document imported into GalileoIQ and ready for analysis.";
        }

        return string.Join(" ", lines).Trim();
    }

    public static double ScoreDocument(string title, string counterparty, string tags, string sourceText, string query)
    {
        var tokens = Tokenize(query);
        if (tokens.Count == 0)
        {
            return 0;
        }

        var titleTokens = Tokenize(title);
        var counterpartyTokens = Tokenize(counterparty);
        var tagTokens = Tokenize(tags);
        var sourceTokens = Tokenize(sourceText);

        double score = 0;

        foreach (var token in tokens)
        {
            score += titleTokens.Count(item => item == token) * 5;
            score += counterpartyTokens.Count(item => item == token) * 3;
            score += tagTokens.Count(item => item == token) * 2;
            score += sourceTokens.Count(item => item == token);
        }

        return score;
    }

    public static List<string> FindTopSnippets(string sourceText, string query, int take = 3)
    {
        var tokens = Tokenize(query);
        var snippets = Regex.Split(sourceText, @"(?<=[\.\!\?])\s+|\r?\n+")
            .Select(Cleanup)
            .Where(snippet => snippet.Length > 20)
            .Select(snippet => new
            {
                Snippet = snippet,
                Score = tokens.Sum(token => Regex.Matches(snippet, $@"\b{Regex.Escape(token)}\b", RegexOptions.IgnoreCase).Count)
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Snippet.Length)
            .Take(take)
            .Where(item => item.Score > 0)
            .Select(item => item.Snippet)
            .ToList();

        return snippets.Count > 0 ? snippets : SplitLines(sourceText).Take(take).ToList();
    }

    public static string BuildGroundedAnswer(
        string question,
        IEnumerable<ExtractedFieldSeed> fields,
        IReadOnlyList<string> citations)
    {
        var normalizedQuestion = question.ToLowerInvariant();
        var field = fields.FirstOrDefault(item =>
            (normalizedQuestion.Contains("expire") && item.FieldName == "Expiration Date") ||
            (normalizedQuestion.Contains("effective") && item.FieldName == "Effective Date") ||
            (normalizedQuestion.Contains("renew") && item.FieldName == "Renewal Notice") ||
            (normalizedQuestion.Contains("payment") && item.FieldName == "Payment Terms") ||
            (normalizedQuestion.Contains("law") && item.FieldName == "Governing Law") ||
            (normalizedQuestion.Contains("jurisdiction") && item.FieldName == "Jurisdiction") ||
            (normalizedQuestion.Contains("liability") && item.FieldName == "Liability"));

        if (field is not null)
        {
            return $"{field.FieldName}: {field.FieldValue}. {citations.FirstOrDefault() ?? "The latest document text supports this answer."}";
        }

        if (citations.Count == 0)
        {
            return "GalileoIQ could not find a grounded answer in the selected document.";
        }

        return $"Based on the strongest matching clauses, {citations[0]}";
    }

    public static ComparisonOutcome CompareVersions(string leftText, string rightText)
    {
        var leftLines = SplitLines(leftText);
        var rightLines = SplitLines(rightText);
        var changes = new List<ComparisonEntry>();

        var leftByKey = ToClauseDictionary(leftLines);
        var rightByKey = ToClauseDictionary(rightLines);

        foreach (var key in leftByKey.Keys.Intersect(rightByKey.Keys, StringComparer.OrdinalIgnoreCase))
        {
            if (string.Equals(leftByKey[key], rightByKey[key], StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            changes.Add(new ComparisonEntry("Modified", $"{key}: '{leftByKey[key]}' -> '{rightByKey[key]}'"));
        }

        foreach (var added in rightLines.Except(leftLines, StringComparer.OrdinalIgnoreCase))
        {
            changes.Add(new ComparisonEntry("Added", added));
        }

        foreach (var removed in leftLines.Except(rightLines, StringComparer.OrdinalIgnoreCase))
        {
            changes.Add(new ComparisonEntry("Removed", removed));
        }

        var highImpact = changes.Count(item =>
            item.Content.Contains("liability", StringComparison.OrdinalIgnoreCase) ||
            item.Content.Contains("renew", StringComparison.OrdinalIgnoreCase) ||
            item.Content.Contains("jurisdiction", StringComparison.OrdinalIgnoreCase));

        var overview = highImpact > 0
            ? $"Detected {changes.Count} changes, including {highImpact} high-impact updates affecting renewal, liability, or jurisdiction language."
            : $"Detected {changes.Count} changes between the selected versions.";

        return new ComparisonOutcome(overview, changes.Take(12).ToList());
    }

    public static string FindSnippet(string sourceText, string token)
    {
        return FindTopSnippets(sourceText, token, 1).FirstOrDefault() ?? BuildSummary(sourceText);
    }

    public static List<string> Tokenize(string text)
    {
        return Regex.Matches(text.ToLowerInvariant(), @"[a-z0-9]+")
            .Select(match => match.Value)
            .Where(item => item.Length > 1)
            .ToList();
    }

    private static List<string> SplitLines(string sourceText)
    {
        return sourceText
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Cleanup)
            .Where(line => !string.IsNullOrWhiteSpace(line))
            .ToList();
    }

    private static Dictionary<string, string> ToClauseDictionary(IEnumerable<string> lines)
    {
        var dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (var line in lines)
        {
            var parts = line.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2)
            {
                dictionary[parts[0]] = parts[1];
            }
        }

        return dictionary;
    }

    private static string Cleanup(string value)
    {
        return MultiWhitespace.Replace(value, " ").Trim();
    }
}
