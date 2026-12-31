using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Suppliers.DisableSupplier;

public sealed class DisableSupplierHandler : IRequestHandler<DisableSupplierCommand, Result>
{
    private readonly ISupplierRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<DisableSupplierHandler> _logger;

    public DisableSupplierHandler(
        ISupplierRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<DisableSupplierHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(DisableSupplierCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Desabilitando fornecedor: {SupplierId}", command.Id);

        var supplier = await _repository.FindForUpdateAsync(command.Id, ct);

        if (supplier is null)
            return Fail(Result.Fail("Fornecedor não encontrado.", ErrorType.NotFound));

        var result = supplier.Disable();

        if (result.IsFailure)
            return Fail(result);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        return saved.IsFailure ? Fail(saved) : saved;
    }

    private Result Fail(Result result)
    {
        _logger.LogWarning("Falha: {Error}", result.Error);
        return result;
    }
}
