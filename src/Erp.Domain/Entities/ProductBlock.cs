using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

/// <summary>
/// Bloqueio de venda ou de entrada no estoque. Sem loja vale para todas, inclusive as criadas depois;
/// com loja vale só para ela, sem passar da matriz para as filiais. Desbloquear é apagar o registro.
/// </summary>
public sealed class ProductBlock
{
    public const int ReasonMaxLength = 200;

    public int Id { get; private set; }
    public int ProductId { get; private set; }

    /// <summary>Nulo bloqueia todas as lojas.</summary>
    public int? CompanyId { get; private set; }

    public ProductBlockType Type { get; private set; }
    public string? Reason { get; private set; }

    /// <summary>Quem bloqueou.</summary>
    public int UserId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private ProductBlock() { }

    public static Result<ProductBlock> Create(int productId, ProductBlockType type, int? companyId, string? reason, int userId)
    {
        if (productId <= 0)
            return Result<ProductBlock>.Fail("Informe o produto.");

        if (!Enum.IsDefined(type))
            return Result<ProductBlock>.Fail("Tipo de bloqueio inválido.");

        if (companyId <= 0)
            return Result<ProductBlock>.Fail("Loja inválida.");

        if (userId <= 0)
            return Result<ProductBlock>.Fail("Informe quem está bloqueando.");

        var normalized = Normalize(reason);

        if (normalized?.Length > ReasonMaxLength)
            return Result<ProductBlock>.Fail($"O motivo deve ter no máximo {ReasonMaxLength} caracteres.");

        return Result<ProductBlock>.Ok(new ProductBlock
        {
            ProductId = productId,
            Type = type,
            CompanyId = companyId,
            Reason = normalized,
            UserId = userId,
            CreatedAt = DateTime.UtcNow
        });
    }

    public bool AppliesTo(int companyId) => CompanyId is null || CompanyId == companyId;

    /// <summary>Com o mesmo motivo nada muda; com outro, passam a valer quem mudou e quando.</summary>
    public Result ChangeReason(string? reason, int userId)
    {
        var normalized = Normalize(reason);

        if (normalized == Reason)
            return Result.Ok();

        if (userId <= 0)
            return Result.Fail("Informe quem está bloqueando.");

        if (normalized?.Length > ReasonMaxLength)
            return Result.Fail($"O motivo deve ter no máximo {ReasonMaxLength} caracteres.");

        Reason = normalized;
        UserId = userId;
        CreatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    private static string? Normalize(string? reason) => string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
}
