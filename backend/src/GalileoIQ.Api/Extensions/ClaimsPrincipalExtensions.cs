using System.Security.Claims;

namespace GalileoIQ.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var rawValue = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue(ClaimTypes.Name);
        return Guid.TryParse(rawValue, out var userId) ? userId : Guid.Empty;
    }
}
