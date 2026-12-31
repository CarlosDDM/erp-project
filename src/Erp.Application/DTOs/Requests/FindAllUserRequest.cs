namespace Erp.Application.DTOs.Requests;

public sealed record FindAllUserRequest : PagedRequest
{
    public int? CompanyId { get; init; }
    public bool IncludeDisabled { get; init; }
}
