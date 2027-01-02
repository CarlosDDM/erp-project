using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Roles.CreateRole;
using Erp.Application.Commands.Roles.UpdateRole;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Roles.FindAllRole;

namespace Erp.Api.Controllers;

public sealed class RoleController : ApiControllerBase
{
    public RoleController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] SaveRoleRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateRoleCommand(request.Type),
            ct,
            role => StatusCode(StatusCodes.Status201Created, role));

    [HttpPut("{id:int}")]
    [ProducesResponseType<RoleResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveRoleRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateRoleCommand(id, request.Type), ct);

    [HttpGet]
    [ProducesResponseType<List<RoleResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll(CancellationToken ct = default)
        => SendAsync(new FindAllRoleQuery(), ct);
}
