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
    DateTime CreatedAt,
    decimal Discount,
    decimal Freight,
    decimal AddedTaxes,
    decimal RecoverableTaxes,
    decimal RealTotal,
    decimal NetTotal
)
{
    public static PurchaseResponse From(PurchaseDetail purchase)
    {
        var total = decimal.Round(purchase.Quantity * purchase.UnitPrice, 2, MidpointRounding.AwayFromZero);
        var real = total - purchase.Discount + purchase.Freight + purchase.AddedTaxes;

        return new PurchaseResponse(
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
            total,
            purchase.CreatedAt,
            purchase.Discount,
            purchase.Freight,
            purchase.AddedTaxes,
            purchase.RecoverableTaxes,
            real,
            real - purchase.RecoverableTaxes);
    }
}

/// <summary>Linhas criadas em uma compra e o total geral.</summary>
public sealed record CreatedPurchaseResponse(List<PurchaseResponse> Items, decimal Total);
