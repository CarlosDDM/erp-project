using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum GoodsReceiptStatus
{
    /// <summary>Lançada, ainda editável.</summary>
    Draft = 1,
    AwaitingCount = 2,
    /// <summary>Contada sem diferença: só falta concluir.</summary>
    Counted = 3,
    Divergent = 4,
    /// <summary>No estoque.</summary>
    Completed = 5,
    Canceled = 6,
    /// <summary>Concluída e depois desfeita.</summary>
    Reversed = 7
}
