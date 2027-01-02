using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Options.SaveOptions;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Options.FindOptions;

namespace Erp.Api.Controllers;

/// <summary>Opções do sistema: a geral e a exceção de cada loja.</summary>
public sealed class OptionsController : ApiControllerBase
{
    public OptionsController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<OptionsResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Get([FromQuery] int? companyId, CancellationToken ct = default)
        => SendAsync(new FindOptionsQuery(companyId), ct);

    [HttpPut]
    [ProducesResponseType<OptionsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SaveGeneral([FromBody] SaveOptionsRequest request, CancellationToken ct = default)
        => SendAsync(new SaveOptionsCommand(null, request.AskOpeningCash, request.CountCashOnClose, request.CheckGoods), ct);

    [HttpPut("{companyId:int}")]
    [ProducesResponseType<OptionsResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SaveStore([FromRoute] int companyId, [FromBody] SaveOptionsRequest request,
        CancellationToken ct = default)
        => SendAsync(new SaveOptionsCommand(companyId, request.AskOpeningCash, request.CountCashOnClose, request.CheckGoods), ct);
}
