using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Options.FindOptions;

namespace Erp.Pdv.Api.Controllers;

/// <summary>Só o que vale nesta loja; mudar as opções é no Gerencial.</summary>
public sealed class CashRulesController : ApiControllerBase
{
    public CashRulesController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<CashRulesResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Get([FromQuery] int companyId, CancellationToken ct = default)
        => SendAsync(new FindOptionsQuery(companyId), ct, options => Ok(options.Effective));
}
