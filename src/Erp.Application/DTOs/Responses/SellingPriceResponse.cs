namespace Erp.Application.DTOs.Responses;

public sealed record SellingPriceResponse(
    int Id,
    decimal Price,
    DateTime CreatedAt,
    int? CompanyId = null
);
