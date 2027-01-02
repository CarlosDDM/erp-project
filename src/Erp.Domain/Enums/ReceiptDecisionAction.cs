using System.Text.Json.Serialization;

namespace Erp.Domain.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ReceiptDecisionAction
{
    /// <summary>Aceita o que foi contado, em boas condições, no lugar do que a nota diz.</summary>
    Accept = 1,
    /// <summary>Dá entrada em um produto que não está na nota.</summary>
    Enter = 2,
    /// <summary>Não entra: volta para o fornecedor.</summary>
    Return = 3,
    /// <summary>Diz qual produto é um código não identificado.</summary>
    Link = 4
}
