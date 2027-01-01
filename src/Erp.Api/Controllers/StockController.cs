using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.Commands.Stocks.AdjustStock;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.Stocks.FindAllStock;
using Erp.Application.Queries.Stocks.FindAllStockMovement;

namespace Erp.Api.Controllers;

public sealed class StockController : ApiControllerBase
{
    public StockController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    public Task<IActionResult> GetAll([FromQuery] FindAllStockRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllStockQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                ProductId = request.ProductId,
                Search = request.Search,
                OnlyAvailable = request.OnlyAvailable
            },
            ct);

    [HttpGet("movements")]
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
    public Task<IActionResult> Adjust([FromBody] AdjustStockRequest request, CancellationToken ct = default)
        => SendAsync(
            new AdjustStockCommand(request.CompanyId, request.ProductId, request.UserId, request.Quantity, request.Reason,
                request.UnitCost),
            ct);
}
