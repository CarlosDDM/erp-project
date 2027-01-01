using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Responses;
using Erp.Application.Commands.CashSessions.CloseCashSession;
using Erp.Application.Commands.CashSessions.OpenCashSession;
using Erp.Application.Commands.CashSessions.SupplyCashSession;
using Erp.Application.Commands.CashSessions.WithdrawCashSession;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.CashSessions.FindAllCashSession;
using Erp.Application.Queries.CashSessions.FindCashSession;
using Erp.Application.Queries.CashSessions.FindCurrentCashSession;

namespace Erp.Api.Controllers;

public sealed class CashSessionController : ApiControllerBase
{
    public CashSessionController(IMediator mediator) : base(mediator)
    {
    }

    [HttpPost("open")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Open([FromBody] OpenCashSessionRequest request, CancellationToken ct = default)
        => SendAsync(
            new OpenCashSessionCommand(request.CompanyId, request.UserId, request.OpeningAmount),
            ct,
            session => CreatedAtAction(nameof(GetById), new { id = session.Id }, session));

    [HttpPost("{id:int}/supply")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Supply([FromRoute] int id, [FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new SupplyCashSessionCommand(id, request.UserId, request.Amount, request.Reason), ct);

    [HttpPost("{id:int}/withdrawal")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Withdrawal([FromRoute] int id, [FromBody] CashMovementRequest request,
        CancellationToken ct = default)
        => SendAsync(new WithdrawCashSessionCommand(id, request.UserId, request.Amount, request.Reason), ct);

    [HttpPost("{id:int}/close")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Close([FromRoute] int id, [FromBody] CloseCashSessionRequest request,
        CancellationToken ct = default)
        => SendAsync(new CloseCashSessionCommand(id, request.UserId, request.Counted, request.Note), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindCashSessionQuery(id), ct);

    [HttpGet("current")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetCurrent([FromQuery] int userId, CancellationToken ct = default)
        => SendAsync(new FindCurrentCashSessionQuery(userId), ct);

    [HttpGet]
    [ProducesResponseType<PaginationResponse<CashSessionSummaryResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] FindAllCashSessionRequest request, CancellationToken ct = default)
        => SendAsync(
            new FindAllCashSessionQuery
            {
                Page = request.Page,
                PageSize = request.PageSize,
                CompanyId = request.CompanyId,
                UserId = request.UserId,
                Status = request.Status,
                From = request.From,
                To = request.To
            },
            ct);
}
