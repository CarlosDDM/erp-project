using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Devolutions.CancelDevolution;

public sealed class CancelDevolutionHandler : IRequestHandler<CancelDevolutionCommand, Result<DevolutionResponse>>
{
    private readonly IDevolutionRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<CancelDevolutionHandler> _logger;

    public CancelDevolutionHandler(
        IDevolutionRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<CancelDevolutionHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result<DevolutionResponse>> Handle(CancelDevolutionCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Cancelando a devolução {DevolutionId}", command.Id);

        var devolution = await _repository.FindForUpdateAsync(command.Id, ct);

        if (devolution is null)
            return Fail(DevolutionRules.DevolutionNotFound(command.Id));

        var canceled = devolution.Cancel(command.ItemIds);

        if (canceled.IsFailure)
            return Fail(canceled);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Devolução cancelada com sucesso. Id: {DevolutionId}", devolution.Id);

        return await _repository.ReadResponseAsync(devolution.Id, ct);
    }

    private Result<DevolutionResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao cancelar devolução: {Error}", result.Error);
        return Result<DevolutionResponse>.Fail(result.Error, result.ErrorType);
    }
}
