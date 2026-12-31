using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Companies.UpdateCompany;

public sealed record UpdateCompanyCommand(
    int Id,
    string Name,
    CompanyType Type,
    string? Cnpj = null,
    int? ParentCompanyId = null) : IRequest<Result<CompanyResponse>>;
