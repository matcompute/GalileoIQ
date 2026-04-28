using GalileoIQ.Domain.Entities;
using GalileoIQ.Domain.Enums;
using GalileoIQ.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GalileoIQ.Infrastructure.Persistence;

public static class SeedData
{
    public static async Task EnsureSeededAsync(
        GalileoIQDbContext dbContext,
        PasswordHasher<AppUser> passwordHasher,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Users.AnyAsync(cancellationToken))
        {
            return;
        }

        var admin = CreateUser("Sofia Conti", "admin@galileoiq.io", "Platform", UserRole.Admin, "#55c8ff");
        var manager = CreateUser("Luca Ferretti", "ops.manager@galileoiq.io", "Operations", UserRole.OperationsManager, "#7df0d2");
        var analyst = CreateUser("Elena Moretti", "analyst@galileoiq.io", "Intelligence", UserRole.Analyst, "#9fb6ff");
        var executive = CreateUser("Marco Gori", "executive@galileoiq.io", "Leadership", UserRole.ExecutiveViewer, "#f4c56a");

        var users = new[] { admin, manager, analyst, executive };
        foreach (var user in users)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, "GalileoIQ123!");
        }

        dbContext.Users.AddRange(users);

        var now = DateTime.UtcNow;
        var documents = new List<DocumentRecord>
        {
            CreateSeedDocument(
                admin,
                "Northwind Logistics Master Service Agreement",
                DocumentCategory.Contract,
                "Northwind Logistics",
                now.AddMonths(-3),
                now.AddDays(22),
                ["renewal", "transport", "legal"],
                [
                    """
                    Effective Date: 2026-01-01
                    Expiration Date: 2026-05-20
                    Renewal Notice: 60 days before expiration
                    Governing Law: Italy
                    Liability Cap: fees paid during the prior 12 months
                    The provider manages warehousing and transport coordination across the Livorno and Pisa sites.
                    """,
                    """
                    Effective Date: 2026-01-01
                    Expiration Date: 2026-05-20
                    Renewal Notice: 90 days before expiration
                    Governing Law: Italy
                    Liability: unlimited liability for direct service interruption losses
                    The provider manages warehousing and transport coordination across the Livorno, Pisa, and Lucca sites.
                    This agreement contains automatic renewal unless written notice is delivered before the notice window closes.
                    """
                ],
                now),
            CreateSeedDocument(
                manager,
                "Contoso Data Processing Addendum",
                DocumentCategory.Compliance,
                "Contoso Cloud Services",
                now.AddMonths(-1),
                null,
                ["privacy", "dpa", "security"],
                [
                    """
                    Effective Date: 2026-03-10
                    Governing Law: EU GDPR baseline with Italy annex
                    Jurisdiction: exclusive jurisdiction of Milan courts
                    The processor shall notify the controller before adding a new subprocessors list.
                    Audit support is available once per year with a 20 business day notice period.
                    """
                ],
                now),
            CreateSeedDocument(
                analyst,
                "Procurement Policy 2026",
                DocumentCategory.Policy,
                "Internal Policy",
                now.AddMonths(-2),
                null,
                ["policy", "procurement", "approvals"],
                [
                    """
                    Effective Date: 2026-02-01
                    Approval Threshold: purchases above EUR 15,000 require finance review.
                    Vendor Risk Scoring: vendors handling personal data require compliance sign-off.
                    Payment Terms: standard net 30 unless otherwise approved by procurement leadership.
                    """
                ],
                now),
            CreateSeedDocument(
                analyst,
                "Vertex Industrial Invoice Pack",
                DocumentCategory.Invoice,
                "Vertex Industrial",
                now.AddDays(-12),
                now.AddDays(10),
                ["invoice", "capex", "payment"],
                [
                    """
                    Effective Date: 2026-04-16
                    Expiration Date: 2026-05-08
                    Payment Terms: net 15
                    Amount Due: EUR 48,250
                    The invoice bundle covers conveyor retrofits, mobile scanner replacements, and on-site commissioning.
                    """
                ],
                now),
            CreateSeedDocument(
                manager,
                "Colle Verde Facility Services Agreement",
                DocumentCategory.Procurement,
                "Colle Verde Services",
                now.AddMonths(-8),
                now.AddDays(9),
                ["facilities", "sla", "services"],
                [
                    """
                    Effective Date: 2025-09-01
                    Expiration Date: 2026-05-07
                    Renewal Notice: 30 days before expiration
                    Governing Law: Italy
                    The supplier provides reception, cleaning, and on-call facility response across two administrative sites.
                    """
                ],
                now)
        };

        dbContext.Documents.AddRange(documents);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static AppUser CreateUser(
        string fullName,
        string email,
        string department,
        UserRole role,
        string accentColor)
    {
        return new AppUser
        {
            FullName = fullName,
            Email = email,
            Department = department,
            AccentColor = accentColor,
            Role = role
        };
    }

    private static DocumentRecord CreateSeedDocument(
        AppUser owner,
        string title,
        DocumentCategory category,
        string counterparty,
        DateTime? effectiveDateUtc,
        DateTime? expirationDateUtc,
        IEnumerable<string> tags,
        IEnumerable<string> versionTexts,
        DateTime nowUtc)
    {
        var textList = versionTexts.ToList();

        var document = new DocumentRecord
        {
            Title = title,
            Category = category,
            Counterparty = counterparty,
            Owner = owner,
            OwnerUserId = owner.Id,
            UploadedAtUtc = nowUtc.AddDays(-2),
            EffectiveDateUtc = effectiveDateUtc,
            ExpirationDateUtc = expirationDateUtc,
            Tags = string.Join(", ", tags)
        };

        for (var index = 0; index < textList.Count; index++)
        {
            var text = textList[index];
            var analysis = DocumentAnalysisEngine.Analyze(
                text,
                effectiveDateUtc,
                expirationDateUtc,
                counterparty,
                category,
                nowUtc);

            var version = new DocumentVersion
            {
                VersionNumber = index + 1,
                UploadedAtUtc = nowUtc.AddDays(-textList.Count + index + 1),
                UploadedByUser = owner,
                UploadedByUserId = owner.Id,
                SourceText = text.Trim(),
                Summary = analysis.Summary
            };

            foreach (var field in analysis.Fields)
            {
                version.ExtractedFields.Add(new ExtractedField
                {
                    FieldName = field.FieldName,
                    FieldValue = field.FieldValue,
                    ConfidenceScore = field.ConfidenceScore,
                    SourceSnippet = field.SourceSnippet
                });
            }

            foreach (var risk in analysis.Risks)
            {
                version.RiskFlags.Add(new RiskFlag
                {
                    Severity = risk.Severity,
                    Type = risk.Type,
                    Message = risk.Message,
                    SourceSnippet = risk.SourceSnippet,
                    CreatedAtUtc = nowUtc
                });
            }

            document.Summary = analysis.Summary;
            document.Versions.Add(version);
        }

        var latestVersion = document.Versions.OrderByDescending(version => version.VersionNumber).First();
        document.Status = latestVersion.RiskFlags.Any(flag => flag.Severity == RiskSeverity.High)
            ? DocumentStatus.NeedsReview
            : DocumentStatus.Ready;

        return document;
    }
}
