using GalileoIQ.Domain.Enums;

namespace GalileoIQ.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public string AccentColor { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<DocumentRecord> OwnedDocuments { get; set; } = new List<DocumentRecord>();
    public ICollection<DocumentVersion> UploadedVersions { get; set; } = new List<DocumentVersion>();
}
