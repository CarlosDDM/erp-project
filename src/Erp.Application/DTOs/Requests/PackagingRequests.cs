namespace Erp.Application.DTOs.Requests;

public sealed record SetSaleMultipleRequest(int? Multiple);

public sealed record CreatePackagingRequest(string Name, int Units, string? Barcode = null, decimal? Price = null,
    int? CompanyId = null);

public sealed record UpdatePackagingRequest(string Name, int Units, string? Barcode = null, bool IsActive = true);

public sealed record SetPackagingPriceRequest(decimal? Price = null, int? CompanyId = null);
