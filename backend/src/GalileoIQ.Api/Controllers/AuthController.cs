using GalileoIQ.Api.Extensions;
using GalileoIQ.Application.Contracts.Auth;
using GalileoIQ.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GalileoIQ.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService authService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthSessionDto>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var session = await authService.AuthenticateAsync(request, cancellationToken);
        return session is null ? Unauthorized() : Ok(session);
    }

    [Authorize]
    [HttpGet("session")]
    public async Task<ActionResult<AuthSessionDto>> Session(CancellationToken cancellationToken)
    {
        var session = await authService.GetSessionAsync(User.GetUserId(), cancellationToken);
        return session is null ? Unauthorized() : Ok(session);
    }
}
