using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class GoodsReceiptEventConfiguration : IEntityTypeConfiguration<GoodsReceiptEvent>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptEvent> builder)
    {
        builder.ToTable("GoodsReceiptEvents");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.Detail).HasMaxLength(GoodsReceiptEvent.DetailMaxLength);

        builder.HasOne<User>().WithMany().HasForeignKey(e => e.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
