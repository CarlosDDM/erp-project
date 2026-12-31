using Erp.Domain.Common;

namespace Erp.Application.DTOs.Responses;

public sealed record PurchaseResponse(
    int Id,
    int CompanyId,
    string CompanyName,
    int SupplierId,
    string SupplierName,
    int ProductId,
    string ProductName,
    int UserId,
    string UserName,
    decimal Quantity,
    decimal UnitPrice,
    decimal Total,
    DateTime CreatedAt
)
{
    public static PurchaseResponse From(PurchaseDetail purchase) => new(
        purchase.Id,
        purchase.CompanyId,
        purchase.CompanyName,
        purchase.SupplierId,
        purchase.SupplierName,
        purchase.ProductId,
        purchase.ProductName,
        purchase.UserId,
        purchase.UserName,
        purchase.Quantity,
        purchase.UnitPrice,
        decimal.Round(purchase.Quantity * purchase.UnitPrice, 2, MidpointRounding.AwayFromZero),
        purchase.CreatedAt);
}

/// <summary>Linhas criadas em uma compra e o total geral.</summary>
public sealed record CreatedPurchaseResponse(List<PurchaseResponse> Items, decimal Total);
