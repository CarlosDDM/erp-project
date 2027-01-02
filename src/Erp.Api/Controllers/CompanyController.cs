using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Companies.CreateCompany;
using Erp.Application.Commands.Companies.DisableCompany;
using Erp.Application.Commands.Companies.EnableCompany;
using Erp.Application.Commands.Companies.SetCompanyFiscalData;
using Erp.Application.Commands.Companies.UpdateCompany;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Companies.FindAllCompany;
using Erp.Application.Queries.Companies.FindCompany;

namespace Erp.Api.Controllers;

public sealed class CompanyController : ApiControllerBase
{
    public CompanyController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] SaveCompanyRequest request, CancellationToken ct = default)
        => SendAsync(
            new CreateCompanyCommand(request.Name, request.Type, request.Cnpj, request.ParentCompanyId),
            ct,
            company => CreatedAtAction(nameof(GetById), new { id = company.Id }, company));

    [HttpPut("{id:int}")]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveCompanyRequest request, CancellationToken ct = default)
        => SendAsync(new UpdateCompanyCommand(id, request.Name, request.Type, request.Cnpj, request.ParentCompanyId), ct);

    [HttpPut("{id:int}/fiscal-data")]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SetFiscalData([FromRoute] int id, [FromBody] SetCompanyFiscalDataRequest request, CancellationToken ct = default)
        => SendAsync(
            new SetCompanyFiscalDataCommand(id, request.LegalName, request.StateRegistration, request.TaxRegime, request.Address),
            ct);

    [HttpPatch("{id:int}/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Disable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new DisableCompanyCommand(id), ct);

    [HttpPatch("{id:int}/enable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Enable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new EnableCompanyCommand(id), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<CompanyResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindCompanyQuery(id), ct);

    [HttpGet]
    [ProducesResponseType<PaginationResponse<CompanyResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllCompanyRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllCompanyQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                Type = request.Type,
                ParentCompanyId = request.ParentCompanyId,
                IncludeDisabled = request.IncludeDisabled
            },
            ct);
}
