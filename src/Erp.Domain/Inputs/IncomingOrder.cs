using Erp.Domain.Enums;

namespace Erp.Domain.Inputs;

/// <summary>Um item como o canal mandou. Os textos já chegam cortados no tamanho das colunas.</summary>
public sealed record IncomingItem(
    string? ExternalCode,
    int? ProductId,
    string? Sku,
    string? Barcode,
    string? Name,
    decimal Quantity,
    decimal UnitPrice,
    decimal Discount);

/// <summary>
/// O que uma entrega trouxe, já traduzido do formato do canal. `Number` é único dentro do canal; `UpdatedAt`
/// é quando mudou lá, para descartar entrega atrasada; `Payload` é o corpo original; `Problem` é o que não deu
/// para ler dele (o pedido é guardado com o erro).
/// </summary>
public sealed record IncomingOrder(
    string Number,
    ChannelOrderState State,
    DateTime? UpdatedAt,
    string Payload,
    string? Reference = null,
    string? BuyerName = null,
    string? BuyerContact = null,
    string? BuyerAddress = null,
    string Currency = "BRL",
    string? PaymentCode = null,
    decimal Total = 0,
    decimal Shipping = 0,
    decimal Fees = 0,
    IReadOnlyList<IncomingItem>? Items = null,
    string? Problem = null,
    string? Warning = null)
{
    /// <summary>Só o número, como no aviso de exclusão: o conteúdo guardado fica.</summary>
    public bool OnlyState { get; init; }

    /// <summary>Restaurado no canal: vale mesmo com data mais antiga que a guardada.</summary>
    public bool Restored { get; init; }
}
