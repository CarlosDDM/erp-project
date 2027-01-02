using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.DTOs.Responses;
using Erp.Application.Integrations;
using Erp.Domain.ReadModels;

namespace Erp.Api.Controllers;

/// <summary>Pedidos recebidos dos canais, para a loja acompanhar e resolver.</summary>
public sealed class InboundOrderController : ApiControllerBase
{
    public InboundOrderController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<PaginationResponse<InboundSummary>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] ListInboundQuery query, CancellationToken ct = default)
        => SendAsync(query, ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<InboundDetailResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindInboundQuery(id), ct);

    /// <summary>O corpo original recebido; tem dados do comprador.</summary>
    [HttpGet("{id:int}/payload")]
    [ProducesResponseType<InboundPayloadResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetPayload([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindInboundPayloadQuery(id), ct);

    [HttpPost("{id:int}/reprocess")]
    [ProducesResponseType<InboundDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Reprocess([FromRoute] int id, [FromBody] InboundActionRequest request,
        CancellationToken ct = default)
        => Act(id, InboundAction.Reprocess, request, ct);

    [HttpPost("{id:int}/approve")]
    [ProducesResponseType<InboundDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve([FromRoute] int id, [FromBody] InboundActionRequest request,
        CancellationToken ct = default)
        => Act(id, InboundAction.Approve, request, ct);

    [HttpPost("{id:int}/reject")]
    [ProducesResponseType<InboundDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Reject([FromRoute] int id, [FromBody] InboundActionRequest request,
        CancellationToken ct = default)
        => Act(id, InboundAction.Reject, request, ct);

    [HttpPost("{id:int}/review")]
    [ProducesResponseType<InboundDetailResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> MarkReviewed([FromRoute] int id, [FromBody] InboundActionRequest request,
        CancellationToken ct = default)
        => Act(id, InboundAction.Review, request, ct);

    private Task<IActionResult> Act(int id, InboundAction action, InboundActionRequest request, CancellationToken ct)
        => SendAsync(new InboundActionCommand(id, action, request.UserId, request.Reason), ct);
}
