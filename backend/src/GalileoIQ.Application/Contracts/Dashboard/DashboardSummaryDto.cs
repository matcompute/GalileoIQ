namespace GalileoIQ.Application.Contracts.Dashboard;

public class DashboardSummaryDto
{
    public int TotalDocuments { get; set; }
    public int HighRiskDocuments { get; set; }
    public int ExpiringWithin30Days { get; set; }
    public int CompareReadyDocuments { get; set; }
    public int NeedsReviewDocuments { get; set; }
    public List<RiskDistributionDto> RiskDistribution { get; set; } = new();
    public List<CategoryBreakdownDto> CategoryBreakdown { get; set; } = new();
    public List<RecentDocumentDto> RecentDocuments { get; set; } = new();
}

public class RiskDistributionDto
{
    public string Severity { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class CategoryBreakdownDto
{
    public string Category { get; set; } = string.Empty;
    public int Count { get; set; }
}

public class RecentDocumentDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public DateTime UploadedAtUtc { get; set; }
    public DateTime? ExpirationDateUtc { get; set; }
}
