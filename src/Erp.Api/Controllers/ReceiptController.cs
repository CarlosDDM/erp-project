using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Receipts.CancelReceipt;
using Erp.Application.Commands.Receipts.CompleteReceipt;
using Erp.Application.Commands.Receipts.RecountReceipt;
using Erp.Application.Commands.Receipts.ResolveDifference;
using Erp.Application.Commands.Receipts.ReverseReceipt;
using Erp.Application.Commands.Receipts.SaveReceipt;
using Erp.Application.Commands.Receipts.SendReceipt;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Receipts.FindAllReceipt;
using Erp.Application.Queries.Receipts.FindReceipt;

namespace Erp.Api.Controllers;

/// <summary>Entradas de mercadoria. A contagem é feita no serviço de Conferência; o estoque só muda aqui.</summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
public sealed class ReceiptController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    [ProducesResponseType<PaginationResponse<ReceiptListResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllReceiptRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllReceiptQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                SupplierId = request.SupplierId,
                Status = request.Status
            },
            ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindReceiptQuery(id), ct);

    [HttpPost]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Create([FromBody] SaveReceiptRequest request, CancellationToken ct = default)
        => SendAsync(new SaveReceiptCommand(null, request), ct);

    [HttpPut("{id:int}")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveReceiptRequest request,
        CancellationToken ct = default)
        => SendAsync(new SaveReceiptCommand(id, request), ct);

    [HttpPost("{id:int}/send")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Send([FromRoute] int id, [FromBody] ReceiptActionRequest request,
        CancellationToken ct = default)
        => SendAsync(new SendReceiptCommand(id, request.UserId, request.Version), ct);

    [HttpPost("{id:int}/recount")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Recount([FromRoute] int id, [FromBody] ReceiptActionRequest request,
        CancellationToken ct = default)
        => SendAsync(new RecountReceiptCommand(id, request.UserId, request.Version), ct);

    [HttpPost("{id:int}/decisions")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Resolve([FromRoute] int id, [FromBody] ResolveDifferenceRequest request,
        CancellationToken ct = default)
        => SendAsync(new ResolveDifferenceCommand(id, request), ct);

    [HttpPost("{id:int}/complete")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Complete([FromRoute] int id, [FromBody] ReceiptActionRequest request,
        CancellationToken ct = default)
        => SendAsync(new CompleteReceiptCommand(id, request.UserId, request.Version), ct);

    [HttpPost("{id:int}/cancel")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromBody] ReceiptReasonRequest request,
        CancellationToken ct = default)
        => SendAsync(new CancelReceiptCommand(id, request.UserId, request.Reason), ct);

    [HttpPost("{id:int}/reverse")]
    [ProducesResponseType<ReceiptResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Reverse([FromRoute] int id, [FromBody] ReceiptReasonRequest request,
        CancellationToken ct = default)
        => SendAsync(new ReverseReceiptCommand(id, request.UserId, request.Reason), ct);
}
