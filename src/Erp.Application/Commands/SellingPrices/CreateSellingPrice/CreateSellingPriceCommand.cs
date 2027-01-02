using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.SellingPrices.CreateSellingPrice;

public sealed record CreateSellingPriceCommand(
    int ProductId,
    decimal Price,
    int? CompanyId = null) : IRequest<Result<SellingPriceResponse>>;
