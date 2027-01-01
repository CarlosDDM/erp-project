using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

/// <summary>Situação de um pedido recebido.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum InboundOrderStatus
{
    /// <summary>Na fila para ser processado.</summary>
    Received = 1,
    AwaitingPayment = 2,
    /// <summary>Força de vendas com preço diferente do atual.</summary>
    AwaitingApproval = 3,
    /// <summary>Com erro: alguém precisa corrigir e mandar processar de novo.</summary>
    Failed = 4,
    /// <summary>Virou venda.</summary>
    Completed = 5,
    Canceled = 6,
    /// <summary>Recusado ou descartado por alguém da loja.</summary>
    Rejected = 7
}
