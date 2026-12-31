using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class Devolution
{
    public const int ReasonMaxLength = 500;

    public int Id { get; private set; }
    public int OrderId { get; private set; }
    public int CompanyId { get; private set; }

    /// <summary>Quem registrou a devolução.</summary>
    public int UserId { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<DevolutionItem> _devolutionItems = [];
    public IReadOnlyCollection<DevolutionItem> DevolutionItems => _devolutionItems.AsReadOnly();

    /// <summary>Valor a reembolsar pelos itens aprovados; calculado, não é gravado.</summary>
    public decimal RefundTotal => _devolutionItems
        .Where(i => i.Status == DevolutionItemStatus.Approved)
        .Sum(i => i.RefundAmount);

    private Devolution() { }

    private Devolution(int orderId, int companyId, int userId, string? reason)
    {
        this.OrderId = orderId;
        this.CompanyId = companyId;
        this.UserId = userId;
        this.Reason = reason;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<Devolution> Create(int orderId, int companyId, int userId, string? reason = null)
    {
        if (orderId <= 0)
            return Result<Devolution>.Fail("O Id do pedido é obrigatório e não pode ser negativo.");

        return CreateForOrder(orderId, companyId, userId, reason);
    }

    /// <summary>Usado pelo pedido, que pode ainda não ter Id (o EF preenche a chave ao gravar).</summary>
    internal static Result<Devolution> CreateForOrder(int orderId, int companyId, int userId, string? reason)
    {
        if (companyId <= 0)
            return Result<Devolution>.Fail("O Id da empresa não pode ser zerado ou negativo.");

        if (userId <= 0)
            return Result<Devolution>.Fail("O Id do usuário não pode ser zerado ou negativo.");

        if (reason is not null && reason.Length > ReasonMaxLength)
            return Result<Devolution>.Fail($"O motivo deve ter no máximo {ReasonMaxLength} caracteres.");

        return Result<Devolution>.Ok(new Devolution(orderId, companyId, userId, reason));
    }

    internal void AddItem(DevolutionItem item) => _devolutionItems.Add(item);

    /// <summary>
    /// Aprova todos os itens pendentes, ou apenas os informados, e devolve os que foram aprovados.
    /// Em caso de falha nada é alterado.
    /// </summary>
    public Result<IReadOnlyList<DevolutionItem>> Approve(IReadOnlyCollection<int>? itemIds = null)
        => ChangePending(itemIds, i => i.Approve());

    /// <summary>Cancela todos os itens pendentes, ou apenas os informados. Em caso de falha nada é alterado.</summary>
    public Result<IReadOnlyList<DevolutionItem>> Cancel(IReadOnlyCollection<int>? itemIds = null)
        => ChangePending(itemIds, i => i.Cancel());

    private Result<IReadOnlyList<DevolutionItem>> ChangePending(IReadOnlyCollection<int>? itemIds,
        Action<DevolutionItem> change)
    {
        List<DevolutionItem> items;

        if (itemIds is null)
        {
            items = _devolutionItems.Where(i => i.Status == DevolutionItemStatus.Pending).ToList();

            if (items.Count == 0)
                return Fail("A devolução não possui itens pendentes.", ErrorType.Conflict);
        }
        else
        {
            if (itemIds.Count == 0)
                return Fail("Informe pelo menos um item ou omita a lista para incluir todos os pendentes.");

            items = [];

            foreach (var id in itemIds.Distinct())
            {
                var item = _devolutionItems.FirstOrDefault(i => i.Id == id);

                if (item is null)
                    return Fail($"O item {id} não pertence à devolução.", ErrorType.NotFound);

                items.Add(item);
            }

            var closed = items.FirstOrDefault(i => i.Status != DevolutionItemStatus.Pending);

            if (closed is not null)
                return Fail($"O item {closed.Id} não está pendente.", ErrorType.Conflict);
        }

        foreach (var item in items)
            change(item);

        this.UpdatedAt = DateTime.UtcNow;
        return Result<IReadOnlyList<DevolutionItem>>.Ok(items);
    }

    private static Result<IReadOnlyList<DevolutionItem>> Fail(string error, ErrorType type = ErrorType.Validation)
        => Result<IReadOnlyList<DevolutionItem>>.Fail(error, type);
}
