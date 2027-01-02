using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Commands.Counting.FinishCounting;
using Erp.Application.Commands.Counting.RegisterRead;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Counting.FindAllCounting;
using Erp.Application.Queries.Counting.FindCounting;
using Erp.Application.Queries.Counting.SearchCountingProducts;

namespace Erp.Conferencia.Api.Controllers;

/// <summary>
/// A contagem. As respostas nunca dizem o que a nota espera: são só os tipos de CountingResponses.
/// </summary>
[ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
public sealed class CountingController(IMediator mediator) : ApiControllerBase(mediator)
{
    [HttpGet]
    [ProducesResponseType<List<CountingNoteResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll([FromQuery] int companyId, CancellationToken ct = default)
        => SendAsync(new FindAllCountingQuery(companyId), ct);

    [HttpGet("{id:int}")]
    [ProducesResponseType<CountingResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetById([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new FindCountingQuery(id), ct);

    [HttpGet("products")]
    [ProducesResponseType<List<CountingProductResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> Products([FromQuery] string? search, CancellationToken ct = default)
        => SendAsync(new SearchCountingProductsQuery(search ?? string.Empty), ct);

    [HttpPost("{id:int}/reads")]
    [ProducesResponseType<CountingReadResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> Read([FromRoute] int id, [FromBody] CountingReadRequest request,
        CancellationToken ct = default)
        => SendAsync(new RegisterReadCommand(id, request), ct);

    [HttpPost("{id:int}/finish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Finish([FromRoute] int id, [FromBody] FinishCountingRequest request,
        CancellationToken ct = default)
        => SendAsync(new FinishCountingCommand(id, request.Round, request.UserId), ct);
}
