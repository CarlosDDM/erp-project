using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Suppliers.CreateSupplier;
using Erp.Application.Commands.Suppliers.DisableSupplier;
using Erp.Application.Commands.Suppliers.EnableSupplier;
using Erp.Application.Commands.Suppliers.UpdateSupplier;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Suppliers.FindAllSupplier;
using Erp.Application.Queries.Suppliers.FindSupplier;

namespace Erp.Api.Controllers;

public sealed class SupplierController : ApiControllerBase
{
    public SupplierController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] SaveSupplierRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateSupplierCommand(request.Name, request.Cnpj, request.Phone, request.Email),
            ct,
            supplier => CreatedAtAction(nameof(GetById), new { id = supplier.Id }, supplier));

    [HttpPut("{id:int}")]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveSupplierRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateSupplierCommand(id, request.Name, request.Cnpj, request.Phone, request.Email), ct);

    [HttpPatch("{id:int}/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Disable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DisableSupplierCommand(id), ct);

    [HttpPatch("{id:int}/enable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Enable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new EnableSupplierCommand(id), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<SupplierResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindSupplierQuery(id), ct);

    [HttpGet]
    [ProducesResponseType<PaginationResponse<SupplierResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllSupplierRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllSupplierQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                Search = request.Search,
                IncludeDisabled = request.IncludeDisabled
            },
            ct);
}
