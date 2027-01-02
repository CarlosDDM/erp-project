using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Erp.Application.Commands.Counting.FinishCounting;
using Erp.Application.Commands.Counting.RegisterRead;
using Erp.Application.Commands.Receipts;
using Erp.Application.Commands.Receipts.CancelReceipt;
using Erp.Application.Commands.Receipts.CompleteReceipt;
using Erp.Application.Commands.Receipts.RecountReceipt;
using Erp.Application.Commands.Receipts.ResolveDifference;
using Erp.Application.Commands.Receipts.ReverseReceipt;
using Erp.Application.Commands.Receipts.SaveReceipt;
using Erp.Application.Commands.Receipts.SendReceipt;
using Erp.Application.DTOs.Requests;
using Erp.Application.DTOs.Responses;
using Erp.Application.Queries.Receipts;
using Erp.Application.Tests.Stocks;
using Erp.Application.Tests.Users;
using Erp.Domain.Common;
using Erp.Domain.Entities;
using Erp.Domain.Enums;
using Erp.Domain.Interfaces;
using Erp.Domain.ReadModels;

namespace Erp.Application.Tests.Receipts;

/// <summary>Imita o banco das notas: o que foi lançado e contado é reencontrado nas buscas seguintes.</summary>
internal sealed class FakeReceiptRepository : IGoodsReceiptRepository
{
    public List<GoodsReceipt> Receipts { get; } = [];
    public List<GoodsReceiptRead> Reads { get; } = [];
    public List<int> LaterEntries { get; } = [];
    public uint Version { get; set; } = 1;

    public void Add(GoodsReceipt receipt)
    {
        typeof(GoodsReceipt).GetProperty(nameof(GoodsReceipt.Id))!.SetValue(receipt, Receipts.Count + 1);
        Receipts.Add(receipt);
    }

    public void Add(GoodsReceiptRead read) => Reads.Add(read);

    public Task<GoodsReceipt?> FindForUpdateAsync(int id, CancellationToken ct = default)
        => Task.FromResult(Receipts.FirstOrDefault(r => r.Id == id));

    public Task<int?> FindIdByClientIdAsync(Guid clientId, CancellationToken ct = default)
        => Task.FromResult(Receipts.FirstOrDefault(r => r.ClientId == clientId)?.Id);

    public uint VersionOf(GoodsReceipt receipt) => Version;

    public Task<bool> NumberExistsAsync(int supplierId, string number, string series, int? ignoreId,
        CancellationToken ct = default)
        => Task.FromResult(Receipts.Any(r => r.SupplierId == supplierId && r.Number == number && r.Series == series
            && r.Id != ignoreId && r.Status is not (GoodsReceiptStatus.Canceled or GoodsReceiptStatus.Reversed)));

    public Task<PagedResult<ReceiptSummary>> ListAsync(int pageNumber, int pageSize, int? companyId, int? supplierId,
        GoodsReceiptStatus? status, CancellationToken ct = default) => throw new NotSupportedException();

    public Task<List<CountingSummary>> ListAwaitingCountAsync(int companyId, CancellationToken ct = default)
        => throw new NotSupportedException();

    public Task<List<GoodsReceiptRead>> ListReadsAsync(int receiptId, CancellationToken ct = default)
        => Task.FromResult(Reads.Where(r => r.ReceiptId == receiptId).ToList());

    public Task<GoodsReceiptRead?> FindReadAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(Reads.FirstOrDefault(r => r.Id == id));

    public Task<List<int>> ProductsWithEntryAfterAsync(int companyId, IReadOnlyCollection<int> productIds,
        DateTime after, CancellationToken ct = default) => Task.FromResult(LaterEntries.ToList());

    public Task<T> WithLockAsync<T>(int receiptId, Func<Task<T>> action, CancellationToken ct = default)
        where T : Result => action();
}

/// <summary>Lojas 1 e 2, operador 1, fornecedor 1, produtos 1 e 2, com o ledger de verdade.</summary>
internal sealed class ReceiptScenario
{
    public StockScenario Base { get; }
    public FakeReceiptRepository Receipts { get; } = new();
    public List<SupplierPurchasing> Purchases { get; } = [];
    public ISupplierRepository Suppliers { get; } = Substitute.For<ISupplierRepository>();
    public ISupplierPurchasingRepository PurchaseRepository { get; } = Substitute.For<ISupplierPurchasingRepository>();
    public ISystemOptionsRepository Options { get; } = Substitute.For<ISystemOptionsRepository>();
    public Supplier Supplier { get; } = Supplier.Create("Fornecedor", "11222333000181", "11999998888", "a@b.com").Value!;
    public List<Product> Catalog { get; }

    public ReceiptScenario(params Product[] products)
    {
        Base = new StockScenario();
        Catalog = products.Length > 0 ? [.. products] : [StockScenario.Produto(1), StockScenario.Produto(2)];
        Base.ComProdutos([.. Catalog]);
        Base.Products.ListByIdsIncludingDeletedAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(Catalog);
        foreach (var product in Catalog)
            Base.Products.FirstOrDefaultAsync(product.Id, Arg.Any<CancellationToken>()).Returns(product);
        Suppliers.FirstOrDefaultAsync(1, Arg.Any<CancellationToken>()).Returns(Supplier);
        PurchaseRepository.When(r => r.Add(Arg.Any<SupplierPurchasing>()))
            .Do(c => Purchases.Add(c.Arg<SupplierPurchasing>()));
    }

    private ReceiptReader Reader => new(Receipts, Base.Companies, Suppliers, Base.Products, Base.Users, Options);

    private ReceiptActions Actions => new(Receipts, Base.Users, Base.UnitOfWork, Reader,
        NullLogger<ReceiptActions>.Instance);

    public static SaveReceiptRequest Nota(params ReceiptItemRequest[] items)
        => new(Guid.NewGuid(), 1, 1, 1, "4512", "1", null, null, null, 0, 0, 0, 0,
            items.Length == 0 ? [new(1, 3m, 2.50m)] : [.. items]);

    public Task<Result<ReceiptResponse>> Save(SaveReceiptRequest data, int? id = null)
        => new SaveReceiptHandler(Receipts, Base.Companies, Suppliers, Base.Products, Base.Users, Base.UnitOfWork,
                Actions, Reader, NullLogger<SaveReceiptHandler>.Instance)
            .Handle(new SaveReceiptCommand(id, data), CancellationToken.None);

    public Task<Result<ReceiptResponse>> Send(int id = 1)
        => new SendReceiptHandler(Actions).Handle(new SendReceiptCommand(id, 1, 1), CancellationToken.None);

    public Task<Result<ReceiptResponse>> Recount(int id = 1)
        => new RecountReceiptHandler(Actions).Handle(new RecountReceiptCommand(id, 1, 1), CancellationToken.None);

    public Task<Result<ReceiptResponse>> Resolve(ReceiptDecisionAction action, int? productId = null,
        string? reason = null, decimal? cost = null, string? code = null, int? linked = null)
        => new ResolveDifferenceHandler(Actions, Receipts, Base.Products)
            .Handle(new ResolveDifferenceCommand(1, new(1, 1, action, productId, code, reason, cost, linked)),
                CancellationToken.None);

    public Task<Result<ReceiptResponse>> Complete(uint version = 1)
        => new CompleteReceiptHandler(Actions, Receipts, Base.Companies, Base.Products, PurchaseRepository, Base.Blocks,
                Options, Base.Ledger)
            .Handle(new CompleteReceiptCommand(1, 1, version), CancellationToken.None);

    public Task<Result<ReceiptResponse>> Cancel()
        => new CancelReceiptHandler(Actions).Handle(new CancelReceiptCommand(1, 1, "Engano"), CancellationToken.None);

    public Task<Result<ReceiptResponse>> Reverse()
        => new ReverseReceiptHandler(Actions, Receipts, Base.Products, Base.Ledger)
            .Handle(new ReverseReceiptCommand(1, 1, "Nota lançada errada"), CancellationToken.None);

    public Task<Result<CountingReadResponse>> Read(int? productId = null, decimal? quantity = null, string? code = null,
        decimal damaged = 0, int round = 1, Guid? id = null, string? note = null, decimal? expected = null)
        => new RegisterReadHandler(Receipts, Base.Products, Base.Users, Base.UnitOfWork).Handle(
            new RegisterReadCommand(1, new(id ?? Guid.NewGuid(), round, 1, code, productId, quantity, damaged, note,
                expected)), CancellationToken.None);

    public Task<Result> Finish(int round = 1)
        => new FinishCountingHandler(Receipts, Base.Users, Base.UnitOfWork)
            .Handle(new FinishCountingCommand(1, round, 1), CancellationToken.None);

    public void SemConferencia()
    {
        var options = new SystemOptions(null);
        options.Set(null, null, false);
        Options.FindAsync(Arg.Any<int?>(), Arg.Any<CancellationToken>()).Returns((options, (SystemOptions?)null));
    }

    public void Bloquear(int productId, string reason)
        => Base.Blocks.Bloquear(ProductBlockType.StockEntry, productId: productId, reason: reason);

    public Stock? Saldo(int productId = 1)
        => Base.Stock.Stocks.SingleOrDefault(s => s.CompanyId == 1 && s.ProductId == productId);
}
