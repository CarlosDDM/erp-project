using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Product.CreateProduct;

public sealed record CreateProductCommand(
    string Name,
    ProductType Type,
    string? Brand,
    string? Barcode
) : IRequest<Result<ProductResponse>>;