namespace Erp.Application.DTOs.Requests;

/// <summary>
/// Uma leitura ou um acerto. <c>Id</c> é gerado no aparelho: reenviar a mesma leitura não soma de novo. Sem
/// <c>Quantity</c>, um código lido soma uma unidade ou uma embalagem. <c>ExpectedTotal</c> e
/// <c>ExpectedDamaged</c> são o que a tela mostrava quando a pessoa digitou um total.
/// </summary>
public sealed record CountingReadRequest(
    Guid Id,
    int Round,
    int UserId,
    string? Code = null,
    int? ProductId = null,
    decimal? Quantity = null,
    decimal Damaged = 0,
    string? Note = null,
    decimal? ExpectedTotal = null,
    decimal? ExpectedDamaged = null);

public sealed record FinishCountingRequest(int Round, int UserId);
