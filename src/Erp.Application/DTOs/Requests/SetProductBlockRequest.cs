namespace Erp.Application.DTOs.Requests;

/// <summary>
/// Estado completo de um tipo de bloqueio: AllCompanies, ou as lojas em CompanyIds, ou nenhum dos dois para liberar.
/// </summary>
public sealed record SetProductBlockRequest(bool AllCompanies, List<int>? CompanyIds, string? Reason, int UserId);
