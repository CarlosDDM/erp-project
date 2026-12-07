using Microsoft.EntityFrameworkCore;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.Context;

public sealed class ErpDbContext: DbContext
{
    public ErpDbContext(DbContextOptions<ErpDbContext> options) : base(options)
    {}

    public DbSet<Product> Products => Set<Product>();
    public DbSet<SellingPrice> SellingPrices => Set<SellingPrice>(); 
    public DbSet<Company> Companies => Set<Company>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpDbContext).Assembly);
    }
}
