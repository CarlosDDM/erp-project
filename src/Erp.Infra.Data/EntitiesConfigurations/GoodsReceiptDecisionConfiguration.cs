using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class GoodsReceiptDecisionConfiguration : IEntityTypeConfiguration<GoodsReceiptDecision>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptDecision> builder)
    {
        builder.ToTable("GoodsReceiptDecisions");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Code).HasMaxLength(GoodsReceiptRead.CodeMaxLength);
        builder.Property(d => d.Action).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.Reason).HasMaxLength(GoodsReceipt.ReasonMaxLength);
        builder.Property(d => d.UnitCost).HasPrecision(18, 4);

        builder.HasOne<Product>().WithMany().HasForeignKey(d => d.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Product>().WithMany().HasForeignKey(d => d.LinkedProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(d => d.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
