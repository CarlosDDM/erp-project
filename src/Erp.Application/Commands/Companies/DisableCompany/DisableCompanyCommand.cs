using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Companies.DisableCompany;

public sealed record DisableCompanyCommand(int Id) : IRequest<Result>;
