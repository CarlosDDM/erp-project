using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Products.UpdateProduct;

public sealed record UpdateProductCommand(
    int Id,
    string Name,
    ProductType Type,
    string? Brand,
    string? Barcode
) : IRequest<Result<ProductResponse>>;

