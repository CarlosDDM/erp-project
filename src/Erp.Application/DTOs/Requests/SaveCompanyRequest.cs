using Erp.Domain.Enums;

namespace Erp.Application.DTOs.Requests;

public sealed record SaveCompanyRequest(
    string Name,
    CompanyType Type,
    string? Cnpj = null,
    int? ParentCompanyId = null
);
