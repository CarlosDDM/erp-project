using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.CashSessions.CloseCashSession;
using Erp.Application.Commands.CashSessions.OpenCashSession;
using Erp.Application.Commands.CashSessions.SupplyCashSession;
using Erp.Application.Commands.CashSessions.WithdrawCashSession;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.CashSessions.FindCashSession;
using Erp.Domain.Enums;

namespace Erp.Pdv.Api.Controllers;

/// <summary>Abrir, movimentar e fechar o caixa: só no PDV.</summary>
public sealed class CashSessionController : CashSessionControllerBase
{
    public CashSessionController(IMediator mediator) : base(mediator)
    {
    }

    /// <summary>
    /// A conferência de um caixa que o operador acabou de fechar, para quando a resposta do fechamento se perde.
    /// Caixa aberto ou fechado por outra pessoa não é encontrado: o PDV não consulta os demais caixas.
    /// </summary>
    [HttpGet("{id:int}/closing")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetClosing([FromRoute] int id, [FromQuery] int userId, CancellationToken ct = default)
        => SendAsync(new FindCashSessionQuery(id), ct,
            session => session.Status == CashSessionStatus.Closed && session.ClosedByUserId == userId
                ? Ok(session)
                : NotFound(new ErrorResponse(StatusCodes.Status404NotFound, "Fechamento não encontrado.")));

    [HttpPost("open")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Open([FromBody] OpenCashSessionRequest request, CancellationToken ct = default)
        => SendAsync(
            new OpenCashSessionCommand(request.CompanyId, request.UserId, request.OpeningAmount),
            ct,
            session => StatusCode(StatusCodes.Status201Created, session));

    /// <summary>
    /// Suprimento de quem ainda não tem caixa aberto, onde a loja não pede o dinheiro da gaveta: ele abre na
    /// mesma gravação. Exige a empresa.
    /// </summary>
    [HttpPost("supply")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> SupplyWithoutRegister([FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new SupplyCashSessionCommand(0, request.UserId, request.Amount, request.Reason,
            request.ExpectedMovements, request.CompanyId ?? 0), ct);

    /// <summary>Como o suprimento sem caixa aberto.</summary>
    [HttpPost("withdrawal")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> WithdrawalWithoutRegister([FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new WithdrawCashSessionCommand(0, request.UserId, request.Amount, request.Reason,
            request.ExpectedMovements, request.CompanyId ?? 0), ct);

    [HttpPost("{id:int}/supply")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Supply([FromRoute] int id, [FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new SupplyCashSessionCommand(id, request.UserId, request.Amount, request.Reason, request.ExpectedMovements),
            ct);

    [HttpPost("{id:int}/withdrawal")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Withdrawal([FromRoute] int id, [FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new WithdrawCashSessionCommand(id, request.UserId, request.Amount, request.Reason, request.ExpectedMovements),
            ct);

    [HttpPost("{id:int}/close")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Close([FromRoute] int id, [FromBody] CloseCashSessionRequest request,
        CancellationToken ct = default)
        => SendAsync(new CloseCashSessionCommand(id, request.UserId, request.Counted, request.Note), ct);
}
