namespace Erp.Application.DTOs.Responses;

public sealed record EntryStoreResponse(int Id, string Name);

public sealed record EntryOperatorResponse(int Id, string Name, List<int> CompanyIds);

/// <summary>Lojas e operadores ativos, para escolher quem está operando.</summary>
public sealed record EntryResponse(List<EntryStoreResponse> Stores, List<EntryOperatorResponse> Operators);
