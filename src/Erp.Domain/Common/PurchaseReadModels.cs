namespace Erp.Domain.Common;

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
    DateTime CreatedAt);
