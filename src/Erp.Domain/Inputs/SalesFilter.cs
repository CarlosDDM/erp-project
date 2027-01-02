namespace Erp.Domain.Inputs;

/// <summary>Datas em UTC: From inclusiva e To exclusiva.</summary>
public sealed record SalesFilter(
    DateTime? From = null,
    DateTime? To = null,
    int? CompanyId = null,
    int? UserId = null,
    int? ProductId = null,
    string? Brand = null,
    IReadOnlyCollection<int>? CategoryIds = null);
