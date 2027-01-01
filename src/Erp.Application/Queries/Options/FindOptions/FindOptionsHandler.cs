using MediatR;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Options.FindOptions;

public sealed class FindOptionsHandler : IRequestHandler<FindOptionsQuery, Result<OptionsResponse>>
{
    private readonly ISystemOptionsRepository _repository;

    public FindOptionsHandler(ISystemOptionsRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<OptionsResponse>> Handle(FindOptionsQuery query, CancellationToken ct)
    {
        var (general, store) = await _repository.FindAsync(query.CompanyId, ct);
        return Result<OptionsResponse>.Ok(OptionsResponse.From(general, store, query.CompanyId));
    }
}
