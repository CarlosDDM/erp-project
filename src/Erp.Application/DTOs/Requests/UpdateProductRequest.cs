using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record UpdateProductRequest(
    string Name,
    ProductType Type,
    string? Brand = null,
    string? Barcode = null
);
