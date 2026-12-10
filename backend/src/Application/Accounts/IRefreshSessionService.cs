namespace MultiTenantCommerce.Application.Accounts;

public sealed record IssuedRefreshToken(string Value, DateTime ExpiresAt);
public sealed record RotatedRefreshSession(int UserId, IssuedRefreshToken RefreshToken);

public interface IRefreshSessionService
{
    Task<IssuedRefreshToken> CreateAsync(int userId, CancellationToken cancellationToken);
    Task<RotatedRefreshSession?> RotateAsync(string rawToken, CancellationToken cancellationToken);
    Task RevokeAsync(string rawToken, CancellationToken cancellationToken);
}
