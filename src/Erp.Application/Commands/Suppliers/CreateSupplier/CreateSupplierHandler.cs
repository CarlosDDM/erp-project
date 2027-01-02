using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Application.Interfaces;
using Erp.Application.Rules;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Suppliers.CreateSupplier;

public sealed class CreateSupplierHandler : IRequestHandler<CreateSupplierCommand, Result<SupplierResponse>>
{
    private readonly ISupplierRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBrazilianUtils _brazilianUtils;
    private readonly ILogger<CreateSupplierHandler> _logger;

    public CreateSupplierHandler(
        ISupplierRepository repository,
        IUnitOfWork unitOfWork,
        IBrazilianUtils brazilianUtils,
        ILogger<CreateSupplierHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _brazilianUtils = brazilianUtils;
        _logger = logger;
    }

    public async Task<Result<SupplierResponse>> Handle(CreateSupplierCommand command, CancellationToken ct)
    {
        _logger.LogInformation("Criando fornecedor: {SupplierName}", command.Name);

        var cnpj = _brazilianUtils.ParseRequiredCnpj(command.Cnpj);

        if (cnpj.IsFailure)
            return Fail(cnpj);

        var created = Supplier.Create(command.Name, cnpj.Value!, command.Phone, command.Email);

        if (created.IsFailure)
            return Fail(created);

        var available = await _repository.ValidateCnpjAvailableAsync(cnpj.Value!, null, ct);

        if (available.IsFailure)
            return Fail(available);

        var supplier = created.Value!;
        _repository.Add(supplier);

        var saved = await _unitOfWork.SaveChangesAsync(ct);

        if (saved.IsFailure)
            return Fail(saved);

        _logger.LogInformation("Fornecedor criado com sucesso. Id: {SupplierId}", supplier.Id);

        return Result<SupplierResponse>.Ok(SupplierResponse.From(supplier));
    }

    private Result<SupplierResponse> Fail(Result result)
    {
        _logger.LogWarning("Falha ao criar fornecedor: {Error}", result.Error);
        return Result<SupplierResponse>.Fail(result.Error, result.ErrorType);
    }
}
