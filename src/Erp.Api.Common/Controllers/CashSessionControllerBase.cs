using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.CashSessions.FindCurrentCashSession;

namespace Erp.Api.Common.Controllers;

/// <summary>O caixa aberto do operador, que o PDV usa e a tela de módulos do Gerencial mostra.</summary>
public abstract class CashSessionControllerBase : ApiControllerBase
{
    protected CashSessionControllerBase(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet("current")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetCurrent([FromQuery] int userId, CancellationToken ct = default)
        => SendAsync(new FindCurrentCashSessionQuery(userId), ct);
}
