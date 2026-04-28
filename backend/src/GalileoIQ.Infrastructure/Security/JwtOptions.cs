namespace GalileoIQ.Infrastructure.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "GalileoIQ";
    public string Audience { get; set; } = "GalileoIQ.Client";
    public string SecretKey { get; set; } = string.Empty;
    public int ExpiryHours { get; set; } = 8;
}
