using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class GoodsReceiptEntryConfiguration : IEntityTypeConfiguration<GoodsReceiptEntry>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptEntry> builder)
    {
        builder.ToTable("GoodsReceiptEntries");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Quantity).HasPrecision(18, 3);
        builder.Property(e => e.CostedQuantity).HasPrecision(18, 3);
        builder.Property(e => e.UnitRealCost).HasPrecision(18, 4);
        builder.Property(e => e.UnitNetCost).HasPrecision(18, 4);
        builder.Property(e => e.PreviousRealCost).HasPrecision(18, 4);
        builder.Property(e => e.PreviousNetCost).HasPrecision(18, 4);

        builder.HasOne<Product>().WithMany().HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}
