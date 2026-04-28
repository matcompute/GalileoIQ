using GalileoIQ.Application.Contracts.Dashboard;
using GalileoIQ.Application.Interfaces;
using GalileoIQ.Domain.Entities;
using GalileoIQ.Domain.Enums;
using GalileoIQ.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GalileoIQ.Infrastructure.Services;

public class DashboardService(GalileoIQDbContext dbContext) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var documents = await dbContext.Documents
            .AsNoTracking()
            .Include(document => document.Versions)
                .ThenInclude(version => version.RiskFlags)
            .OrderByDescending(document => document.UploadedAtUtc)
            .ToListAsync(cancellationToken);

        var today = DateTime.UtcNow.Date;

        return new DashboardSummaryDto
        {
            TotalDocuments = documents.Count,
            HighRiskDocuments = documents.Count(document => LatestVersion(document).RiskFlags.Any(flag => flag.Severity == RiskSeverity.High)),
            ExpiringWithin30Days = documents.Count(document =>
                document.ExpirationDateUtc.HasValue &&
                document.ExpirationDateUtc.Value.Date >= today &&
                document.ExpirationDateUtc.Value.Date <= today.AddDays(30)),
            CompareReadyDocuments = documents.Count(document => document.Versions.Count > 1),
            NeedsReviewDocuments = documents.Count(document => document.Status == DocumentStatus.NeedsReview),
            RiskDistribution = documents
                .SelectMany(document => LatestVersion(document).RiskFlags)
                .GroupBy(flag => flag.Severity)
                .Select(group => new RiskDistributionDto
                {
                    Severity = group.Key.ToString(),
                    Count = group.Count()
                })
                .OrderByDescending(item => item.Count)
                .ToList(),
            CategoryBreakdown = documents
                .GroupBy(document => document.Category)
                .Select(group => new CategoryBreakdownDto
                {
                    Category = group.Key.ToString(),
                    Count = group.Count()
                })
                .OrderByDescending(item => item.Count)
                .ToList(),
            RecentDocuments = documents
                .Take(5)
                .Select(document => new RecentDocumentDto
                {
                    Id = document.Id,
                    Title = document.Title,
                    Category = document.Category.ToString(),
                    Status = document.Status.ToString(),
                    Summary = document.Summary,
                    UploadedAtUtc = document.UploadedAtUtc,
                    ExpirationDateUtc = document.ExpirationDateUtc
                })
                .ToList()
        };
    }

    private static DocumentVersion LatestVersion(DocumentRecord document)
    {
        return document.Versions.OrderByDescending(version => version.VersionNumber).First();
    }
}
