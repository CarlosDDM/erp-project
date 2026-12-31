using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Devolutions.FindDevolution;

public sealed class FindDevolutionHandler : IRequestHandler<FindDevolutionQuery, Result<DevolutionResponse>>
{
    private readonly IDevolutionRepository _repository;
    private readonly ILogger<FindDevolutionHandler> _logger;

    public FindDevolutionHandler(IDevolutionRepository repository, ILogger<FindDevolutionHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<DevolutionResponse>> Handle(FindDevolutionQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando devolução {DevolutionId}", query.Id);

        var devolution = await _repository.FindDetailAsync(query.Id, ct);

        if (devolution is null)
        {
            _logger.LogWarning("Devolução {DevolutionId} não encontrada", query.Id);
            return Result<DevolutionResponse>.Fail("Devolução não encontrada.", ErrorType.NotFound);
        }

        return Result<DevolutionResponse>.Ok(DevolutionResponse.From(devolution));
    }
}
