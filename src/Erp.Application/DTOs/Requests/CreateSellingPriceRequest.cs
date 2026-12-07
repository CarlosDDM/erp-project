namespace Erp.Application.DTOs.Requests;

public sealed record CreateSellingPriceRequest(
    int ProductId,
    decimal Price,
    int? CompanyId = null
);
