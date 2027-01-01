using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class StockConfiguration : IEntityTypeConfiguration<Stock>
{
    public void Configure(EntityTypeBuilder<Stock> builder)
    {
        builder.ToTable("Stocks");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.CompanyId)
            .IsRequired();

        builder.Property(s => s.ProductId)
            .IsRequired();

        builder.Property(s => s.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(s => s.RealCost)
            .HasPrecision(18, 4);

        builder.Property(s => s.NetCost)
            .HasPrecision(18, 4);

        builder.Property(s => s.AverageEntryAt);

        builder.Ignore(s => s.Cost);

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        builder.Property(s => s.UpdatedAt);

        builder.HasIndex(s => s.CreatedAt)
            .HasDatabaseName("IX_Stocks_CreatedAt");

        builder.HasIndex(s => new { s.ProductId, s.CompanyId })
            .IsUnique()
            .HasDatabaseName("IX_Stocks_ProductId_CompanyId");

        builder.HasIndex(s => s.UpdatedAt)
            .HasDatabaseName("IX_Stocks_UpdatedAt");

    }
}
