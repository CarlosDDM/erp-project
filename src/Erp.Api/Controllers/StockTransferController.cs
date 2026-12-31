using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.Commands.StockTransfers.CancelStockTransfer;
using Erp.Application.Commands.StockTransfers.CreateStockTransfer;
using Erp.Application.Commands.StockTransfers.ReceiveStockTransfer;
using Erp.Application.Commands.StockTransfers.SendStockTransfer;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.StockTransfers.FindAllStockTransfer;
using Erp.Application.Queries.StockTransfers.FindStockTransfer;

namespace Erp.Api.Controllers;

public sealed class StockTransferController : ApiControllerBase
{
    public StockTransferController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateStockTransferRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateStockTransferCommand(request.FromCompanyId, request.ToCompanyId, request.UserId, request.Items),
            ct,
            transfer => CreatedAtAction(nameof(GetById), new { id = transfer.Id }, transfer));

    [HttpPatch("{id:int}/send")]
    public Task<IActionResult> Send([FromRoute] int id, [FromBody] StockTransferActionRequest request, CancellationToken ct = default)
        => SendAsync(new SendStockTransferCommand(id, request.UserId), ct);

    [HttpPatch("{id:int}/receive")]
    public Task<IActionResult> Receive([FromRoute] int id, [FromBody] StockTransferActionRequest request, CancellationToken ct = default)
        => SendAsync(new ReceiveStockTransferCommand(id, request.UserId), ct);

    [HttpPatch("{id:int}/cancel")]
    public Task<IActionResult> Cancel([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new CancelStockTransferCommand(id), ct);

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindStockTransferQuery(id), ct);

    [HttpGet]
    public Task<IActionResult> GetAll([FromQuery] FindAllStockTransferRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllStockTransferQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                Status = request.Status
            },
            ct);
}
