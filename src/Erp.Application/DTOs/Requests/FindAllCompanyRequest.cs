using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record FindAllCompanyRequest : PagedRequest
{
    public CompanyType? Type { get; init; }
    public int? ParentCompanyId { get; init; }
    public bool IncludeDisabled { get; init; }
}
