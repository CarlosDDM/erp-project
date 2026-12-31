using Erp.Domain.Common;

namespace Erp.Domain.Interfaces;

/// <summary>
/// Grava em uma única transação tudo o que os repositórios alteraram.
/// Conflitos de concorrência e de unicidade voltam como falha do tipo Conflict.
/// </summary>
public interface IUnitOfWork
{
    Task<Result> SaveChangesAsync(CancellationToken ct = default);
}
