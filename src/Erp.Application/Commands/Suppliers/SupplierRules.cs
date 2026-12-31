using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Application.Commands.Suppliers;

internal static class SupplierRules
{
    public static async Task<Result> ValidateActiveSupplierAsync(this ISupplierRepository repository, int supplierId, CancellationToken ct)
    {
        var supplier = await repository.FirstOrDefaultAsync(supplierId, ct);

        if (supplier is null)
            return Result.Fail($"Fornecedor {supplierId} não encontrado.", ErrorType.NotFound);

        if (supplier.IsDisabled)
            return Result.Fail($"O fornecedor {supplierId} está desabilitado.");

        return Result.Ok();
    }

    public static async Task<Result> ValidateCnpjAvailableAsync(
        this ISupplierRepository repository, string cnpj, int? ignoreSupplierId, CancellationToken ct)
    {
        if (await repository.CnpjExistsAsync(cnpj, ignoreSupplierId, ct))
            return Result.Fail("Já existe um fornecedor com este CNPJ.", ErrorType.Conflict);

        return Result.Ok();
    }
}
