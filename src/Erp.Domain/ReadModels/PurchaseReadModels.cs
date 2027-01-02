namespace Erp.Domain.ReadModels;

public sealed record PurchaseDetail(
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
    DateTime CreatedAt,
    decimal Discount = 0,
    decimal Freight = 0,
    decimal AddedTaxes = 0,
    decimal RecoverableTaxes = 0,
    decimal? Amount = null);
