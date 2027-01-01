using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Controllers;
using Erp.Application.Queries.Companies.FindAllCompany;
using Erp.Application.Queries.Users.FindAllUser;
using Erp.Pdv.Api.Responses;

namespace Erp.Pdv.Api.Controllers;

/// <summary>A entrada do PDV. O cadastro de lojas e operadores é no Gerencial.</summary>
public sealed class EntryController : ApiControllerBase
{
    private const int Limit = 100;

    private readonly IMediator _mediator;

    public EntryController(IMediator mediator) : base(mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    [ProducesResponseType<PdvEntryResponse>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken ct = default)
    {
        var companies = await _mediator.Send(new FindAllCompanyQuery { Page = 1, PageSize = Limit }, ct);
        var users = await _mediator.Send(new FindAllUserQuery { Page = 1, PageSize = Limit }, ct);

        return Ok(new PdvEntryResponse(
            companies.Value!.Items.Select(c => new PdvStoreResponse(c.Id, c.Name)).ToList(),
            users.Value!.Items
                .Select(u => new PdvOperatorResponse(u.Id, u.Name, u.Companies.Select(c => c.CompanyId).ToList()))
                .ToList()));
    }
}
