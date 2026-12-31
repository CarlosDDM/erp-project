using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Suppliers.EnableSupplier;

public sealed class EnableSupplierHandler : IRequestHandler<EnableSupplierCommand, Result>
{
    private readonly ISupplierRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<EnableSupplierHandler> _logger;

    public EnableSupplierHandler(
        ISupplierRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<EnableSupplierHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<Result> Handle(EnableSupplierCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Habilitando fornecedor: {SupplierId}", command.Id);

        var supplier = await _repository.FindForUpdateAsync(command.Id, ct);

        if (supplier is null)
            return Fail(Result.Fail("Fornecedor não encontrado.", ErrorType.NotFound));

        var result = supplier.Enable();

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
