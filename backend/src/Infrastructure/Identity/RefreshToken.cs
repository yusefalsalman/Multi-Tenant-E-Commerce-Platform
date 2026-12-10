namespace MultiTenantCommerce.Infrastructure.Identity;

internal sealed class RefreshToken
{
    public long Id { get; init; }
    public int UserId { get; init; }
    public Guid SessionId { get; init; }
    public string TokenHash { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime ExpiresAt { get; init; }
    public DateTime? UsedAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
