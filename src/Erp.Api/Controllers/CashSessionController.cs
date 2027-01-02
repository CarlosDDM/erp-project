using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Application.DTOs.Responses;
using Erp.Application.DTOs.Requests;
using Erp.Application.Queries.CashSessions.FindAllCashSession;
using Erp.Application.Queries.CashSessions.FindCashSession;

namespace Erp.Api.Controllers;

public sealed class CashSessionController : CashSessionControllerBase
{
    public CashSessionController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType<CashSessionResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindCashSessionQuery(id), ct);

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
