using Erp.Domain.Common;

namespace Erp.Domain.Entities;

public sealed class Devolution
{
    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int CompanyId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<DevolutionItem> _devolutionItems = [];
    public IReadOnlyCollection<DevolutionItem> DevolutionItems => _devolutionItems.AsReadOnly();

    private Devolution() { }

    private Devolution(int orderId, int companyId, string? reason)
    {
        this.OrderId = orderId;
        this.CompanyId = companyId;
        this.Reason = reason;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Devolution> Create(int orderId, int companyId, string? reason = null)
    {
        if (orderId <= 0)
            return Result<Devolution>.Fail("O Id do pedido é obrigatório e não pode ser negativo.");

        if (companyId <= 0)
            return Result<Devolution>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (reason is not null && reason.Length > 500)
            return Result<Devolution>.Fail("O motivo deve ter no máximo 500 caracteres.");

        return Result<Devolution>.Ok(new Devolution(orderId, companyId, reason));
    }
}
