using Dapper;
using MultiTenantCommerce.Application.Catalog;
using MultiTenantCommerce.Application.Tenancy;
using MultiTenantCommerce.Domain.Catalog;
using Npgsql;

namespace MultiTenantCommerce.Infrastructure.Persistence;

// Dapper doesn't use the EF Core store filter, so every query here must check tenant_id itself.
public sealed class DapperProductCatalogReader(NpgsqlDataSource dataSource, ICurrentTenant currentTenant) : IProductCatalogReader
{
  public async Task<PagedResult<ProductListItem>> ListPublishedAsync(int page, int pageSize, string? search, ProductSort sort, CancellationToken cancellationToken)
  {
    // ORDER BY can't be a parameter, so the user only picks one of these fixed texts.
    var orderBy = sort switch
    {
      ProductSort.PriceLow => "MIN(v.unit_price), p.name, p.product_id",
      ProductSort.PriceHigh => "MIN(v.unit_price) DESC, p.name, p.product_id",
      _ => "p.name, p.product_id"
    };

    // Two results, read below in the same order: the total count, then one page.
    var sql = $"""
            SELECT COUNT(DISTINCT p.product_id)
            FROM products AS p
            JOIN product_variants AS v
              ON v.tenant_id = p.tenant_id AND v.product_id = p.product_id
            WHERE p.tenant_id = @TenantId
              AND p.status = 'Published'
              AND v.is_active
              AND (@Search::text IS NULL OR p.name ILIKE @Search);

            SELECT p.product_id AS Id, p.name AS Name, MIN(v.unit_price) AS LowestPrice
            FROM products AS p
            JOIN product_variants AS v
              ON v.tenant_id = p.tenant_id AND v.product_id = p.product_id
            WHERE p.tenant_id = @TenantId
              AND p.status = 'Published'
              AND v.is_active
              AND (@Search::text IS NULL OR p.name ILIKE @Search)
            GROUP BY p.product_id, p.name
            ORDER BY {orderBy}
            LIMIT @PageSize OFFSET @Offset;
            """;

    var parameters = new
    {
      currentTenant.TenantId,
      Search = string.IsNullOrWhiteSpace(search) ? null : $"%{EscapeLike(search.Trim())}%",
      PageSize = pageSize,
      Offset = (long)(page - 1) * pageSize
    };

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var results = await connection.QueryMultipleAsync(
        new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

    var totalCount = await results.ReadSingleAsync<int>();
    var items = (await results.ReadAsync<ProductListItem>()).AsList();

    return new PagedResult<ProductListItem>(items, page, pageSize, totalCount);
  }

  public async Task<ProductDetails?> FindPublishedAsync(int productId, CancellationToken cancellationToken)
  {
    // Two results, read below in the same order: the product name, then its variants.
    const string sql = """
            SELECT p.name
            FROM products AS p
            WHERE p.tenant_id = @TenantId
              AND p.product_id = @ProductId
              AND p.status = 'Published';

            SELECT v.product_variant_id AS Id, v.name AS Name, v.unit_price AS Price,
                   i.quantity_on_hand > i.quantity_reserved AS InStock
            FROM product_variants AS v
            JOIN inventory AS i
              ON i.tenant_id = v.tenant_id AND i.product_variant_id = v.product_variant_id
            WHERE v.tenant_id = @TenantId
              AND v.product_id = @ProductId
              AND v.is_active
            ORDER BY v.unit_price, v.product_variant_id;
            """;

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var results = await connection.QueryMultipleAsync(
        new CommandDefinition(sql, new { currentTenant.TenantId, ProductId = productId }, cancellationToken: cancellationToken));

    var name = await results.ReadSingleOrDefaultAsync<string>();
    if (name is null)
    {
      return null;
    }

    var variants = (await results.ReadAsync<ProductVariantItem>()).AsList();

    return new ProductDetails(productId, name, variants);
  }

  public async Task<PagedResult<VendorProductListItem>> ListAllAsync(int page, int pageSize, string? search, ProductStatus? status, CancellationToken cancellationToken)
  {
    // Two results, read below in the same order: the total count, then one page.
    // LEFT JOIN keeps products that have no active variants yet.
    const string sql = """
            SELECT COUNT(*)
            FROM products AS p
            WHERE p.tenant_id = @TenantId
              AND (@Status::text IS NULL OR p.status = @Status)
              AND (@Search::text IS NULL OR p.name ILIKE @Search);

            SELECT p.product_id AS Id, p.name AS Name, p.status AS Status,
                   COUNT(v.product_variant_id)::int AS ActiveVariants,
                   MIN(v.unit_price) AS LowestPrice
            FROM products AS p
            LEFT JOIN product_variants AS v
              ON v.tenant_id = p.tenant_id AND v.product_id = p.product_id AND v.is_active
            WHERE p.tenant_id = @TenantId
              AND (@Status::text IS NULL OR p.status = @Status)
              AND (@Search::text IS NULL OR p.name ILIKE @Search)
            GROUP BY p.product_id, p.name, p.status
            ORDER BY p.name, p.product_id
            LIMIT @PageSize OFFSET @Offset;
            """;

    var parameters = new
    {
      currentTenant.TenantId,
      Status = status?.ToString(),
      Search = string.IsNullOrWhiteSpace(search) ? null : $"%{EscapeLike(search.Trim())}%",
      PageSize = pageSize,
      Offset = (long)(page - 1) * pageSize
    };

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var results = await connection.QueryMultipleAsync(
        new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

    var totalCount = await results.ReadSingleAsync<int>();
    var items = (await results.ReadAsync<VendorProductListItem>()).AsList();

    return new PagedResult<VendorProductListItem>(items, page, pageSize, totalCount);
  }

  public async Task<PagedResult<StockListItem>> ListStockAsync(int page, int pageSize, string? search, CancellationToken cancellationToken)
  {
    // Two results, read below in the same order: the total count, then one page.
    // The lowest stock comes first, so the vendor sees what is running out.
    const string sql = """
            SELECT COUNT(*)
            FROM inventory AS i
            JOIN product_variants AS v
              ON v.tenant_id = i.tenant_id AND v.product_variant_id = i.product_variant_id
            JOIN products AS p
              ON p.tenant_id = v.tenant_id AND p.product_id = v.product_id
            WHERE i.tenant_id = @TenantId
              AND v.is_active
              AND p.status <> 'Archived'
              AND (@Search::text IS NULL OR p.name ILIKE @Search OR v.sku ILIKE @Search);

            SELECT p.product_id AS ProductId, p.name AS ProductName,
                   v.product_variant_id AS VariantId, v.name AS VariantName, v.sku AS Sku,
                   i.quantity_on_hand AS OnHand, i.quantity_reserved AS Reserved,
                   i.quantity_on_hand - i.quantity_reserved AS Available
            FROM inventory AS i
            JOIN product_variants AS v
              ON v.tenant_id = i.tenant_id AND v.product_variant_id = i.product_variant_id
            JOIN products AS p
              ON p.tenant_id = v.tenant_id AND p.product_id = v.product_id
            WHERE i.tenant_id = @TenantId
              AND v.is_active
              AND p.status <> 'Archived'
              AND (@Search::text IS NULL OR p.name ILIKE @Search OR v.sku ILIKE @Search)
            ORDER BY Available, v.product_variant_id
            LIMIT @PageSize OFFSET @Offset;
            """;

    var parameters = new
    {
      currentTenant.TenantId,
      Search = string.IsNullOrWhiteSpace(search) ? null : $"%{EscapeLike(search.Trim())}%",
      PageSize = pageSize,
      Offset = (long)(page - 1) * pageSize
    };

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var results = await connection.QueryMultipleAsync(
        new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

    var totalCount = await results.ReadSingleAsync<int>();
    var items = (await results.ReadAsync<StockListItem>()).AsList();

    return new PagedResult<StockListItem>(items, page, pageSize, totalCount);
  }

  // % and _ are wildcards in LIKE. This makes them match as normal characters.
  private static string EscapeLike(string text) =>
      text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}