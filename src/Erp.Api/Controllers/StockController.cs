using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Stocks.AdjustStock;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Stocks.FindAllStock;
using Erp.Application.Queries.Stocks.FindAllStockMovement;

namespace Erp.Api.Controllers;

public sealed class StockController : ApiControllerBase
{
    public StockController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<PaginationResponse<StockResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllStockRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllStockQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                ProductId = request.ProductId,
                Search = request.Search,
                OnlyAvailable = request.OnlyAvailable,
                OnlyOutOfStock = request.OnlyOutOfStock
            },
            ct);

    [HttpGet("movements")]
    [ProducesResponseType<PaginationResponse<StockMovementResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetMovements([FromQuery] FindAllStockMovementRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllStockMovementQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                ProductId = request.ProductId,
                Type = request.Type,
                From = request.From,
                To = request.To
            },
            ct);

    [HttpPost("adjustments")]
    [ProducesResponseType<StockBalanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Adjust([FromBody] AdjustStockRequest request, CancellationToken ct = default)
        => SendAsync(
            new AdjustStockCommand(request.CompanyId, request.ProductId, request.UserId, request.Quantity, request.Reason,
                request.UnitCost),
            ct);
}
