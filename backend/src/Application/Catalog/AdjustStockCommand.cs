using MediatR;
using MultiTenantCommerce.Domain.Catalog;

namespace MultiTenantCommerce.Application.Catalog;

public sealed record AdjustStockCommand(int ProductId, int VariantId, int QuantityChange, StockChangeReason Reason) : IRequest<AdjustStockResult>;
