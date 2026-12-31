using MediatR;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Queries.Companies.FindAllCompany;

public sealed record FindAllCompanyQuery() : PagedRequest, IRequest<Result<PaginationResponse<CompanyResponse>>>
{
    public CompanyType? Type { get; init; }
    public int? ParentCompanyId { get; init; }
    public bool IncludeDisabled { get; init; }
}
