using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Application.Commands.Companies.CreateCompany;

public sealed record CreateCompanyCommand(
    string Name,
    CompanyType Type,
    string? Cnpj = null,
    int? ParentCompanyId = null) : IRequest<Result<CompanyResponse>>;
