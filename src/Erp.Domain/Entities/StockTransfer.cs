using Erp.Domain.Common;
using Erp.Domain.Enums;

namespace Erp.Domain.Entities;

public sealed class StockTransfer
{
    public int Id { get; private set; }
    public int FromCompanyId { get; private set; }
    public int ToCompanyId { get; private set; }
    public int UserId { get; private set; }
    public StockTransferStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }

    private readonly List<StockTransferItem> _items = [];
    public IReadOnlyCollection<StockTransferItem> Items => _items.AsReadOnly();

    private StockTransfer() { }

    private StockTransfer(int fromCompanyId, int toCompanyId, int userId)
    {
        this.FromCompanyId = fromCompanyId;
        this.ToCompanyId = toCompanyId;
        this.UserId = userId;
        this.Status = StockTransferStatus.Pending;
        this.CreatedAt = DateTime.UtcNow;
    }

    public static Result<StockTransfer> Create(int fromCompanyId, int toCompanyId, int userId)
    {
        if (fromCompanyId <= 0)
            return Result<StockTransfer>.Fail("O Id da empresa de origem é obrigatório e não pode ser negativo.");

        if (toCompanyId <= 0)
            return Result<StockTransfer>.Fail("O Id da empresa de destino é obrigatório e não pode ser negativo.");

        if (fromCompanyId == toCompanyId)
            return Result<StockTransfer>.Fail("A empresa de origem e a de destino devem ser diferentes.");

        if (userId <= 0)
            return Result<StockTransfer>.Fail("O Id do usuário é obrigatório e não pode ser negativo.");

        return Result<StockTransfer>.Ok(new StockTransfer(fromCompanyId, toCompanyId, userId));
    }

    public Result AddItem(int productId, decimal quantity)
    {
        if (this.Status != StockTransferStatus.Pending)
            return Result.Fail("Só é possível adicionar itens em transferências pendentes.", ErrorType.Conflict);

        if (_items.Any(i => i.ProductId == productId))
            return Result.Fail("Produto já adicionado na transferência.");

        var item = StockTransferItem.Create(productId, quantity);

        if (item.IsFailure)
            return Result.Fail(item.Error);

        _items.Add(item.Value!);
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }

    public Result Send()
    {
        if (this.Status != StockTransferStatus.Pending)
            return Result.Fail("Só é possível enviar transferências pendentes.", ErrorType.Conflict);

        if (_items.Count == 0)
            return Result.Fail("A transferência deve ter pelo menos um item.");

        return ChangeStatus(StockTransferStatus.Sent);
    }

    public Result Receive()
    {
        if (this.Status != StockTransferStatus.Sent)
            return Result.Fail("Só é possível receber transferências enviadas.", ErrorType.Conflict);

        return ChangeStatus(StockTransferStatus.Received);
    }

    public Result Cancel()
    {
        if (this.Status != StockTransferStatus.Pending)
            return Result.Fail("Só é possível cancelar transferências pendentes.", ErrorType.Conflict);

        return ChangeStatus(StockTransferStatus.Canceled);
    }

    /// <summary>Guarda o custo da origem, para o destino receber a mercadoria pelo mesmo custo.</summary>
    public void RegisterCosts(IEnumerable<Stock> stocks)
    {
        foreach (var stock in stocks.Where(s => s.CompanyId == this.FromCompanyId))
            _items.FirstOrDefault(i => i.ProductId == stock.ProductId)?.RegisterOrigin(stock);
    }

    private Result ChangeStatus(StockTransferStatus status)
    {
        this.Status = status;
        this.UpdatedAt = DateTime.UtcNow;
        return Result.Ok();
    }
}
