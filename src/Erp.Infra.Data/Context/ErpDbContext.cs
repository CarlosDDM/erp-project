using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.Context;

public sealed class ErpDbContext: DbContext
{
    public ErpDbContext(DbContextOptions<ErpDbContext> options) : base(options)
    {}

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ProductBlock> ProductBlocks => Set<ProductBlock>();
    public DbSet<ProductPackaging> ProductPackagings => Set<ProductPackaging>();
    public DbSet<SellingPrice> SellingPrices => Set<SellingPrice>(); 
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<User> Users => Set<User>();
    public DbSet<UserCompany> UserCompanies => Set<UserCompany>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<SupplierPurchasing> SuppliersPurchasing => Set<SupplierPurchasing>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<StockTransfer> StockTransfers => Set<StockTransfer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Devolution> Devolutions => Set<Devolution>();
    public DbSet<CashSession> CashSessions => Set<CashSession>();
    public DbSet<SystemOptions> SystemOptions => Set<SystemOptions>();
    public DbSet<SalesChannel> SalesChannels => Set<SalesChannel>();
    public DbSet<InboundOrder> InboundOrders => Set<InboundOrder>();
    public DbSet<GoodsReceipt> GoodsReceipts => Set<GoodsReceipt>();
    public DbSet<GoodsReceiptRead> GoodsReceiptReads => Set<GoodsReceiptRead>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpDbContext).Assembly);
    }
}
