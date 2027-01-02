using MediatR;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Controllers;
using Erp.Api.Common.Responses;
using Erp.Application.Integrations;

namespace Erp.Api.Controllers;

/// <summary>Cadastro dos canais de venda de fora do PDV.</summary>
public sealed class SalesChannelController : ApiControllerBase
{
    public SalesChannelController(IMediator mediator) : base(mediator)
    {
    }

    [HttpGet]
    [ProducesResponseType<List<ChannelResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> GetAll(CancellationToken ct = default)
        => SendAsync(new ListChannelsQuery(), ct);

    [HttpPost]
    [ProducesResponseType<SavedChannelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Create([FromBody] SaveChannelRequest request, CancellationToken ct = default)
        => SendAsync(new SaveChannelCommand(null, request), ct);

    [HttpPut("{id:int}")]
    [ProducesResponseType<SavedChannelResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public Task<IActionResult> Update([FromRoute] int id, [FromBody] SaveChannelRequest request, CancellationToken ct = default)
        => SendAsync(new SaveChannelCommand(id, request), ct);

    /// <summary>Gera outra chave; a anterior para de valer na hora.</summary>
    [HttpPost("{id:int}/key")]
    [ProducesResponseType<SavedChannelResponse>(StatusCodes.Status200OK)]
    public Task<IActionResult> RotateKey([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new RotateChannelKeyCommand(id), ct);

    /// <summary>Guarda, cifrado, o segredo do webhook. Ele não é devolvido por nenhuma rota.</summary>
    [HttpPut("{id:int}/secret")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> SetSecret([FromRoute] int id, [FromBody] SetChannelSecretRequest request,
        CancellationToken ct = default)
        => SendAsync(new SetChannelSecretCommand(id, request.Secret), ct);

    [HttpPatch("{id:int}/enable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Enable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new SetChannelEnabledCommand(id, true), ct);

    [HttpPatch("{id:int}/disable")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public Task<IActionResult> Disable([FromRoute] int id, CancellationToken ct = default)
        => SendAsync(new SetChannelEnabledCommand(id, false), ct);
}
