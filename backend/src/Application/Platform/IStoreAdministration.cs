namespace MultiTenantCommerce.Application.Platform;

public sealed record CreatedStore(int Id, string Name, string Slug, string CurrencyCode, bool IsActive);

public sealed record CreateStoreResult(CreatedStore? Store, IReadOnlyList<string> Errors);

public enum AssignVendorOutcome { Assigned, AlreadyAssigned, StoreNotFound, UserNotFound }

public sealed record AssignVendorResult(AssignVendorOutcome Outcome, int? UserId);

public interface IStoreAdministration
{
    Task<CreateStoreResult> CreateAsync(string name, string slug, string currencyCode, CancellationToken cancellationToken);

    // Returns false if the store doesn't exist.
    Task<bool> SetActiveAsync(int tenantId, bool isActive, CancellationToken cancellationToken);

    Task<AssignVendorResult> AssignVendorAsync(int tenantId, string email, CancellationToken cancellationToken);

    // Returns false if there was no such membership.
    Task<bool> RemoveVendorAsync(int tenantId, int userId, CancellationToken cancellationToken);
}
