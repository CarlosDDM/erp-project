using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Responses;

public sealed record ProductResponse(
    int Id,
    string? Barcode,
    string Name,
    string? Brand,
    ProductType Type,
    string? ImageUrl,
    SellingPriceResponse? CurrentPrice,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int? CategoryId = null
);