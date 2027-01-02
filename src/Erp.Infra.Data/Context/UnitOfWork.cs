using Microsoft.EntityFrameworkCore;
using Npgsql;
using Erp.Domain.Common;
using Erp.Domain.Interfaces;

namespace Erp.Infra.Data.Context;

public sealed class UnitOfWork : IUnitOfWork
{
    private readonly ErpDbContext _context;

    public UnitOfWork(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Result> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await _context.SaveChangesAsync(ct);
            return Result.Ok();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("O registro foi alterado por outra operação. Tente novamente.", ErrorType.Conflict);
        }
        // Duas operações do mesmo operador tentaram abrir o caixa sozinho ao mesmo tempo: uma grava, a outra
        // tenta de novo e já encontra o caixa.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_CashSessions_UserId_Open"
        })
        {
            return Result.Fail("O caixa acabou de ser aberto por outra operação. Tente de novo.", ErrorType.Conflict);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_GoodsReceipts_SupplierId_Number_Series"
        })
        {
            return Result.Fail("Já existe uma nota deste fornecedor com esse número e série.", ErrorType.Conflict);
        }
        // A tabela que junta os códigos de produtos e embalagens.
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "PK_Barcodes"
        })
        {
            return Result.Fail("O código de barras já existe.", ErrorType.Conflict);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return Result.Fail("Já existe um registro com os mesmos dados.", ErrorType.Conflict);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            return Result.Fail("Um registro ligado a esta operação foi excluído ou passou a ser usado. Tente novamente.", ErrorType.Conflict);
        }
    }
}
