using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Companies.FindCompany;

public sealed record FindCompanyQuery(int Id) : IRequest<Result<CompanyResponse>>;
