namespace Erp.Application.DTOs.Requests;

/// <summary>Nulo volta a herdar o markup da categoria, da seção ou do departamento.</summary>
public sealed record SetProductMarkupRequest(decimal? MarkupPercent);

public sealed record FindAllPricingRequest : PagedRequest
{
    public int CompanyId { get; init; }
    public int? CategoryId { get; init; }
    public string? Search { get; init; }
    public bool OnlyBelowRecommended { get; init; }
}
