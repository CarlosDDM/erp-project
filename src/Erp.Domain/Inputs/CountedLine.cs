namespace Erp.Domain.Inputs;

/// <summary>O que foi contado de um produto, ou de um código não identificado, em uma contagem.</summary>
public sealed record CountedLine(int? ProductId, string? Code, decimal Counted, decimal Damaged, string? Note);
