using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Devolutions.ApproveDevolution;
using Erp.Application.Commands.Devolutions.CancelDevolution;
using Erp.Application.Commands.Devolutions.CreateDevolution;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Devolutions.FindAllDevolution;
using Erp.Application.Queries.Devolutions.FindDevolution;

namespace Erp.Api.Common.Controllers;

public sealed class DevolutionController : ApiControllerBase
{
    public DevolutionController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<DevolutionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] CreateDevolutionRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateDevolutionCommand(request.OrderId, request.CompanyId, request.UserId, request.Reason, request.Items),
            ct,
            devolution => CreatedAtAction(nameof(GetById), new { id = devolution.Id }, devolution));

    [HttpPatch("{id:int}/approve")]
    [ProducesResponseType<DevolutionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Approve([FromRoute] int id, [FromBody] ApproveDevolutionRequest request,
        CancellationToken ct = default)
        => SendAsync(new ApproveDevolutionCommand(id, request.UserId, request.ItemIds, request.RefundMethod), ct);

    [HttpPatch("{id:int}/cancel")]
    [ProducesResponseType<DevolutionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromBody] CancelDevolutionRequest? request = null,
        CancellationToken ct = default)
        => SendAsync(new CancelDevolutionCommand(id, request?.ItemIds), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<DevolutionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindDevolutionQuery(id), ct);

    [HttpGet]
    [ProducesResponseType<PaginationResponse<DevolutionSummaryResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllDevolutionRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllDevolutionQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                OrderId = request.OrderId,
                CompanyId = request.CompanyId,
                From = request.From,
                To = request.To,
                OnlyPending = request.OnlyPending
            },
            ct);
}
