using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Api.Auth;
using MultiTenantCommerce.Application.Accounts;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    ISender sender,
    JwtAccessTokenIssuer tokens,
    IRefreshSessionService refreshSessions,
    IUserRoleReader roles) : ControllerBase
{
    private const string RefreshCookieName = "commerce_refresh";

    [HttpPost("register")]
    public async Task<ActionResult<RegisteredAccount>> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(
            new RegisterAccountCommand(request.DisplayName, request.Email, request.Password), cancellationToken);

        return result.Account is { } account
            ? StatusCode(StatusCodes.Status201Created, account)
            : Problem(statusCode: StatusCodes.Status400BadRequest, detail: string.Join(" ", result.Errors));
    }

    [HttpPost("login")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<AccessTokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LoginCommand(request.Email, request.Password), cancellationToken);

        if (result is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Invalid email or password.");
        }

        SetRefreshCookie(result.RefreshToken);
        return Ok(tokens.Issue(result.UserId, result.Roles));
    }

    [HttpPost("refresh")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<AccessTokenResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken))
        {
            return Unauthorized();
        }

        var session = await refreshSessions.RotateAsync(rawToken, cancellationToken);
        if (session is null)
        {
            return Unauthorized();
        }

        SetRefreshCookie(session.RefreshToken);
        var userRoles = await roles.GetRolesAsync(session.UserId, cancellationToken);
        return Ok(tokens.Issue(session.UserId, userRoles));
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult<CurrentUserResponse> Me()
    {
        var userId = int.Parse(User.FindFirst("sub")!.Value);
        var userRoles = User.FindAll("role").Select(claim => claim.Value).ToArray();
        return Ok(new CurrentUserResponse(userId, userRoles));
    }

    [HttpPost("logout")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken))
        {
            await refreshSessions.RevokeAsync(rawToken, cancellationToken);
        }

        Response.Cookies.Delete(RefreshCookieName, CreateRefreshCookieOptions());
        return NoContent();
    }

    private void SetRefreshCookie(IssuedRefreshToken token)
    {
        var options = CreateRefreshCookieOptions();
        options.Expires = token.ExpiresAt;
        Response.Cookies.Append(RefreshCookieName, token.Value, options);
    }

    private static CookieOptions CreateRefreshCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/api/auth"
    };

    public sealed record CurrentUserResponse(int Id, IReadOnlyList<string> Roles);

    public sealed record RegisterRequest(string DisplayName, string Email, string Password);

    public sealed record LoginRequest(string Email, string Password);
}
