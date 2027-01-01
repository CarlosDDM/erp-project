using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class StockTransferItemConfiguration : IEntityTypeConfiguration<StockTransferItem>
{
    public void Configure(EntityTypeBuilder<StockTransferItem> builder)
    {
        builder.ToTable("StockTransferItems");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id)
            .ValueGeneratedOnAdd();

        builder.Property(i => i.TransferId)
            .IsRequired();

        builder.Property(i => i.ProductId)
            .IsRequired();

        builder.Property(i => i.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(i => i.UnitRealCost)
            .HasPrecision(18, 4);

        builder.Property(i => i.UnitNetCost)
            .HasPrecision(18, 4);

        builder.Property(i => i.AcquiredAt);

        builder.Ignore(i => i.Cost);

        builder.HasIndex(i => new { i.TransferId, i.ProductId })
            .IsUnique()
            .HasDatabaseName("IX_StockTransferItems_TransferId_ProductId");

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
