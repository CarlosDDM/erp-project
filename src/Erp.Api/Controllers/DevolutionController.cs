using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.Commands.Devolutions.ApproveDevolution;
using Erp.Application.Commands.Devolutions.CancelDevolution;
using Erp.Application.Commands.Devolutions.CreateDevolution;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.Devolutions.FindAllDevolution;
using Erp.Application.Queries.Devolutions.FindDevolution;

namespace Erp.Api.Controllers;

public sealed class DevolutionController : ApiControllerBase
{
    public DevolutionController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    public Task<IActionResult> Create([FromBody] CreateDevolutionRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateDevolutionCommand(request.OrderId, request.CompanyId, request.UserId, request.Reason, request.Items),
            ct,
            devolution => CreatedAtAction(nameof(GetById), new { id = devolution.Id }, devolution));

    [HttpPatch("{id:int}/approve")]
    public Task<IActionResult> Approve([FromRoute] int id, [FromBody] ApproveDevolutionRequest request,
        CancellationToken ct = default)
        => SendAsync(new ApproveDevolutionCommand(id, request.UserId, request.ItemIds, request.RefundMethod), ct);

    [HttpPatch("{id:int}/cancel")]
    public Task<IActionResult> Cancel([FromRoute] int id, [FromBody] CancelDevolutionRequest? request = null,
        CancellationToken ct = default)
        => SendAsync(new CancelDevolutionCommand(id, request?.ItemIds), ct);

    [HttpGet("{id:int}")]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindDevolutionQuery(id), ct);

    [HttpGet]
    public Task<IActionResult> GetAll([FromQuery] FindAllDevolutionRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllDevolutionQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                OrderId = request.OrderId,
                CompanyId = request.CompanyId,
                From = request.From,
                To = request.To
            },
            ct);
}
