namespace Erp.Application.DTOs.Requests;

public sealed record FindAllProductRequest : PagedRequest
{
    public int? CompanyId { get; init; }
}
