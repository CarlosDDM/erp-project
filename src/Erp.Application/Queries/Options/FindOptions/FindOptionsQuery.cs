using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;

namespace Erp.Application.Queries.Options.FindOptions;

/// <param name="CompanyId">Nulo traz só a opção geral.</param>
public sealed record FindOptionsQuery(int? CompanyId) : IRequest<Result<OptionsResponse>>;
