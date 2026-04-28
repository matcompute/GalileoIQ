using GalileoIQ.Application.Contracts.Auth;

namespace GalileoIQ.Application.Interfaces;

public interface IAuthService
{
    Task<AuthSessionDto?> AuthenticateAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthSessionDto?> GetSessionAsync(Guid userId, CancellationToken cancellationToken);
}
