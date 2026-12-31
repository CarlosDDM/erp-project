namespace Erp.Application.DTOs.Requests;

public sealed record FindAllSupplierRequest : PagedRequest
{
    public string? Search { get; init; }
    public bool IncludeDisabled { get; init; }
}
