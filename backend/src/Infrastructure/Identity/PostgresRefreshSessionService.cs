using System.Data;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using MultiTenantCommerce.Application.Accounts;
using MultiTenantCommerce.Infrastructure.Persistence;

namespace MultiTenantCommerce.Infrastructure.Identity;

public sealed class PostgresRefreshSessionService(CommerceDbContext db) : IRefreshSessionService
{
    public async Task<IssuedRefreshToken> CreateAsync(int userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var token = AddToken(userId, Guid.NewGuid(), now, now.AddDays(7));

        await db.SaveChangesAsync(cancellationToken);
        return token;
    }

    public async Task<RotatedRefreshSession?> RotateAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (rawToken.Length != 64)
        {
            return null;
        }

        var hash = HashToken(rawToken);
        var currentToken = await db.RefreshTokens
            .AsNoTracking()
            .SingleOrDefaultAsync(token => token.TokenHash == hash, cancellationToken);

        if (currentToken is null)
        {
            return null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        await LockSessionAsync(currentToken.SessionId, cancellationToken);
        var now = DateTime.UtcNow;

        var updatedRows = await db.RefreshTokens
            .Where(token => token.Id == currentToken.Id
                && token.UsedAt == null
                && token.RevokedAt == null
                && token.ExpiresAt > now)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.UsedAt, (DateTime?)now),
                cancellationToken);

        if (updatedRows != 1)
        {
            // A used token came back, so it may be stolen. End the whole session.
            await RevokeSessionAsync(currentToken.SessionId, now, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        var replacement = AddToken(currentToken.UserId, currentToken.SessionId, now, currentToken.ExpiresAt);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new RotatedRefreshSession(currentToken.UserId, replacement);
    }

    public async Task RevokeAsync(string rawToken, CancellationToken cancellationToken)
    {
        if (rawToken.Length != 64)
        {
            return;
        }

        var hash = HashToken(rawToken);
        var sessionId = await db.RefreshTokens
            .Where(token => token.TokenHash == hash)
            .Select(token => (Guid?)token.SessionId)
            .SingleOrDefaultAsync(cancellationToken);

        if (sessionId is not Guid activeSessionId)
        {
            return;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted, cancellationToken);

        await LockSessionAsync(activeSessionId, cancellationToken);

        await RevokeSessionAsync(activeSessionId, DateTime.UtcNow, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private Task RevokeSessionAsync(Guid sessionId, DateTime now, CancellationToken cancellationToken) =>
        db.RefreshTokens
            .Where(token => token.SessionId == sessionId && token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, (DateTime?)now),
                cancellationToken);

    private Task LockSessionAsync(Guid sessionId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended(CAST({sessionId} AS text), 0))",
            cancellationToken);

    private IssuedRefreshToken AddToken(int userId, Guid sessionId, DateTime createdAt, DateTime expiresAt)
    {
        var rawToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            SessionId = sessionId,
            TokenHash = HashToken(rawToken),
            CreatedAt = createdAt,
            ExpiresAt = expiresAt
        });

        return new IssuedRefreshToken(rawToken, expiresAt);
    }

    private static string HashToken(string rawToken) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
