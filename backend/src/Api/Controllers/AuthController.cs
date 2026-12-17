using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTenantCommerce.Api.Auth;
using MultiTenantCommerce.Application.Accounts;

namespace MultiTenantCommerce.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAccountRegistration accounts,
    IAccountSignIn signIn,
    JwtAccessTokenIssuer tokens,
    IRefreshSessionService refreshSessions,
    IUserRoleReader roles) : ControllerBase
{
    private const string RefreshCookieName = "commerce_refresh";

    [HttpPost("register")]
    public async Task<ActionResult<RegisteredAccount>> Register(RegisterRequest request)
    {
        var result = await accounts.RegisterAsync(request.DisplayName, request.Email, request.Password);

        return result.Account is { } account ? StatusCode(StatusCodes.Status201Created, account) : BadRequest(new { errors = result.Errors });
    }

    [HttpPost("login")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<ActionResult<AccessTokenResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var userId = await signIn.VerifyCredentialsAsync(request.Email, request.Password);

        if (userId is not int authenticatedUserId)
        {
            return Unauthorized(new { message = "Invalid email or password." });
        }

        var refreshToken = await refreshSessions.CreateAsync(authenticatedUserId, cancellationToken);
        SetRefreshCookie(refreshToken);
        var userRoles = await roles.GetRolesAsync(authenticatedUserId, cancellationToken);
        return Ok(tokens.Issue(authenticatedUserId, userRoles));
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

    public sealed record RegisterRequest(
        [Required, StringLength(100)] string DisplayName,
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(128)] string Password);

    public sealed record LoginRequest(
        [Required, EmailAddress, StringLength(256)] string Email,
        [Required, StringLength(128)] string Password);
}
