using MediatR;
using Microsoft.Extensions.Logging;
using Erp.Application.DTOs.Responses;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Queries.Suppliers.FindSupplier;

public sealed class FindSupplierHandler : IRequestHandler<FindSupplierQuery, Result<SupplierResponse>>
{
    private readonly ISupplierRepository _repository;
    private readonly ILogger<FindSupplierHandler> _logger;

    public FindSupplierHandler(
        ISupplierRepository repository,
        ILogger<FindSupplierHandler> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task<Result<SupplierResponse>> Handle(FindSupplierQuery query, CancellationToken ct)
    {
        _logger.LogInformation("Buscando fornecedor: {SupplierId}", query.Id);

        var supplier = await _repository.FirstOrDefaultAsync(query.Id, ct);

        if (supplier is null)
        {
            _logger.LogWarning("Fornecedor {SupplierId} não encontrado.", query.Id);
            return Result<SupplierResponse>.Fail("Fornecedor não encontrado.", ErrorType.NotFound);
        }

        return Result<SupplierResponse>.Ok(SupplierResponse.From(supplier));
    }
}
