using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Products.UpdateProductImage;

public sealed record UpdateProductImageCommand
    (
        int Id,
        Stream File,
        string FileName,
        string ContentType
    ) : IRequest<Result<ProductUpdateImageResponse>>;