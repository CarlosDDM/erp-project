using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Stocks.AdjustStock;

public sealed record AdjustStockCommand(
    int CompanyId,
    int ProductId,
    int UserId,
    decimal Quantity,
    string Reason) : IRequest<Result<StockBalanceResponse>>;
