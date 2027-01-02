using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Erp.Api.Common.Responses;
using Erp.Api.Integrations;
using Erp.Application.DTOs.Responses;
using Erp.Application.Integrations;
using Erp.Domain.Enums;
using Erp.Domain.Inputs;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Api.Controllers;

/// <summary>
/// Entrada dos outros serviços (loja virtual, força de vendas). Exige a chave do canal e só enxerga o que é dele.
/// </summary>
[ApiController]
[Route("api/integracao/v1")]
[Produces("application/json")]
[ServiceFilter(typeof(ChannelKeyFilter))]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status401Unauthorized)]
[ProducesResponseType<ErrorResponse>(StatusCodes.Status429TooManyRequests)]
public sealed class IntegrationController : ControllerBase
{
    private const int BodyLimit = 256 * 1024;
    private const int MaxPageSize = 200;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly InboundReceiver _receiver;
    private readonly IInboundOrderRepository _orders;
    private readonly ISalesChannelRepository _channels;
    private readonly ICompanyRepository _companies;

    public IntegrationController(InboundReceiver receiver, IInboundOrderRepository orders, ISalesChannelRepository channels,
        ICompanyRepository companies)
    {
        _receiver = receiver;
        _orders = orders;
        _channels = channels;
        _companies = companies;
    }

    private int ChannelId => ChannelKeyFilter.Channel(HttpContext).Id;

    /// <summary>Recebe um pedido novo ou uma mudança nele. O corpo é um <c>ExternalOrderRequest</c>.</summary>
    [HttpPost("pedidos")]
    [ProducesResponseType<ExternalOrderResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> Send(CancellationToken ct)
    {
        var body = await RequestBody.ReadAsync(Request, BodyLimit, ct);

        if (body is null)
            return Error(StatusCodes.Status413PayloadTooLarge, "O pedido passa do tamanho permitido.");

        string payload;
        ExternalOrderRequest? request;

        try
        {
            payload = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(body);
            request = JsonSerializer.Deserialize<ExternalOrderRequest>(payload, Json);
        }
        catch (Exception ex) when (ex is JsonException or DecoderFallbackException)
        {
            request = null;
            payload = string.Empty;
        }

        if (request is null)
            return Error(StatusCodes.Status400BadRequest, "O corpo não é um pedido em JSON válido. Confira o formato.");

        var incoming = request.ToIncoming(payload);

        return incoming.IsFailure
            ? Error(StatusCodes.Status400BadRequest, incoming.Error)
            : await ReceiveAsync(incoming.Value!, ct);
    }

    /// <summary>Cancela: se já virou venda, ela é cancelada e os itens voltam ao estoque.</summary>
    [HttpPost("pedidos/{numero}/cancelar")]
    [RequestSizeLimit(BodyLimit)]
    [ProducesResponseType<ExternalOrderResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Cancel(string numero, [FromBody] CancelExternalOrderRequest? request = null,
        CancellationToken ct = default)
    {
        if (await _orders.FindIdByNumberAsync(ChannelId, numero, ct) is null)
            return Error(StatusCodes.Status404NotFound, "Pedido não encontrado neste canal.");

        var payload = JsonSerializer.Serialize(new { canceled = numero, request?.Reason }, Json);

        return await ReceiveAsync(new IncomingOrder(numero, ChannelOrderState.Canceled, null, payload) { OnlyState = true }, ct);
    }

    /// <summary>A situação de um pedido, com os erros e o que fazer em cada um.</summary>
    [HttpGet("pedidos/{numero}")]
    [ProducesResponseType<ExternalOrderResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Find(string numero, CancellationToken ct)
    {
        var id = await _orders.FindIdByNumberAsync(ChannelId, numero, ct);
        var detail = id is int found ? await _orders.FindDetailAsync(found, ct) : null;

        return detail is null
            ? Error(StatusCodes.Status404NotFound, "Pedido não encontrado neste canal.")
            : Ok(ExternalOrderResponse.From(detail));
    }

    /// <summary>
    /// Produtos com o preço e o saldo da loja do canal. Com <c>updatedSince</c>, só os que mudaram desde então,
    /// incluindo os excluídos.
    /// </summary>
    [HttpGet("produtos")]
    [ProducesResponseType<PaginationResponse<ChannelProduct>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ErrorResponse>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Products([FromQuery] int page = 1, [FromQuery] int pageSize = 100,
        [FromQuery] DateTimeOffset? updatedSince = null, CancellationToken ct = default)
    {
        if (page is < 1 or > 1_000_000 || pageSize is < 1 or > MaxPageSize)
            return Error(StatusCodes.Status400BadRequest, $"Página a partir de 1, com até {MaxPageSize} itens.");

        var company = await _companies.FirstOrDefaultAsync(ChannelKeyFilter.Channel(HttpContext).CompanyId, ct);

        if (company is null || company.IsDisabled)
            return Error(StatusCodes.Status409Conflict, "A loja deste canal está inativa.");

        var products = await _channels.ListProductsAsync(company, page, pageSize, updatedSince?.UtcDateTime, ct);

        return Ok(new PaginationResponse<ChannelProduct>(products.Items.ToList(), products.Page, products.PageSize,
            products.TotalCount));
    }

    private async Task<IActionResult> ReceiveAsync(IncomingOrder incoming, CancellationToken ct)
    {
        var received = await _receiver.ReceiveAsync(ChannelId, incoming, ct);

        if (received.IsFailure)
            return Error(StatusCodes.Status503ServiceUnavailable, "Não foi possível guardar o pedido agora. Envie de novo.");

        var detail = await _orders.FindDetailAsync(received.Value!.Id, ct);

        return Accepted(ExternalOrderResponse.From(detail!));
    }

    private ObjectResult Error(int status, string message) => StatusCode(status, new ErrorResponse(status, message));
}
