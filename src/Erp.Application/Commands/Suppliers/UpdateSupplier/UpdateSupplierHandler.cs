using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Suppliers.UpdateSupplier;

public sealed class UpdateSupplierHandler : IRequestHandler<UpdateSupplierCommand, Result<SupplierResponse>>
{
    private readonly ISupplierRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBrazilianUtils _brazilianUtils;
    private readonly ILogger<UpdateSupplierHandler> _logger;

    public UpdateSupplierHandler(
        ISupplierRepository repository,
        IUnitOfWork unitOfWork,
        IBrazilianUtils brazilianUtils,
        ILogger<UpdateSupplierHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _brazilianUtils = brazilianUtils;
        _logger = logger;
    }

    public async Task<Result<SupplierResponse>> Handle(UpdateSupplierCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Atualizando fornecedor: {SupplierId}", command.Id);

        var supplier = await _repository.FindForUpdateAsync(command.Id, ct);

        if (supplier is null)
            return Fail(Result.Fail("Fornecedor não encontrado.", ErrorType.NotFound));

        var cnpj = _brazilianUtils.ParseRequiredCnpj(command.Cnpj);

        if (cnpj.IsFailure)
            return Fail(cnpj);

        // As regras do domínio rodam antes das consultas; nada é gravado se uma verificação posterior falhar.
        var updated = supplier.Update(command.Name, cnpj.Value!, command.Phone, command.Email);

        if (updated.IsFailure)
            return Fail(updated);

        var available = await _repository.ValidateCnpjAvailableAsync(cnpj.Value!, command.Id, ct);

        if (available.IsFailure)
            return Fail(available);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Fornecedor atualizado com sucesso. Id: {SupplierId}", supplier.Id);

        return Result<SupplierResponse>.Ok(SupplierResponse.From(supplier));
    }

    private Result<SupplierResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao atualizar fornecedor: {Error}", result.Error);
        return Result<SupplierResponse>.Fail(result.Error, result.ErrorType);
    }
}
