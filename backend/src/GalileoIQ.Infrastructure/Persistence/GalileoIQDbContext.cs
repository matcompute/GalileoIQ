using GalileoIQ.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GalileoIQ.Infrastructure.Persistence;

public class GalileoIQDbContext(DbContextOptions<GalileoIQDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<DocumentRecord> Documents => Set<DocumentRecord>();
    public DbSet<DocumentVersion> DocumentVersions => Set<DocumentVersion>();
    public DbSet<ExtractedField> ExtractedFields => Set<ExtractedField>();
    public DbSet<RiskFlag> RiskFlags => Set<RiskFlag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(user => user.Email).IsUnique();
            entity.Property(user => user.Role).HasConversion<string>();
        });

        modelBuilder.Entity<DocumentRecord>(entity =>
        {
            entity.HasIndex(document => document.Title);
            entity.Property(document => document.Category).HasConversion<string>();
            entity.Property(document => document.Status).HasConversion<string>();

            entity.HasOne(document => document.Owner)
                .WithMany(user => user.OwnedDocuments)
                .HasForeignKey(document => document.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DocumentVersion>(entity =>
        {
            entity.HasIndex(version => new { version.DocumentRecordId, version.VersionNumber }).IsUnique();

            entity.HasOne(version => version.DocumentRecord)
                .WithMany(document => document.Versions)
                .HasForeignKey(version => version.DocumentRecordId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(version => version.UploadedByUser)
                .WithMany(user => user.UploadedVersions)
                .HasForeignKey(version => version.UploadedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExtractedField>(entity =>
        {
            entity.HasOne(field => field.DocumentVersion)
                .WithMany(version => version.ExtractedFields)
                .HasForeignKey(field => field.DocumentVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<RiskFlag>(entity =>
        {
            entity.Property(flag => flag.Severity).HasConversion<string>();

            entity.HasOne(flag => flag.DocumentVersion)
                .WithMany(version => version.RiskFlags)
                .HasForeignKey(flag => flag.DocumentVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        base.OnModelCreating(modelBuilder);
    }
}
