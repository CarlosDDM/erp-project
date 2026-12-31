using MediatR;
using Erp.Domain.Common;

namespace Erp.Application.Commands.Companies.EnableCompany;

public sealed record EnableCompanyCommand(int Id) : IRequest<Result>;
