using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class GoodsReceiptReadConfiguration : IEntityTypeConfiguration<GoodsReceiptRead>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptRead> builder)
    {
        builder.ToTable("GoodsReceiptReads");
        builder.HasKey(r => r.Id);
        // Vem do aparelho: é o que impede a mesma leitura de somar duas vezes.
        builder.Property(r => r.Id).ValueGeneratedNever();
        builder.Property(r => r.Code).HasMaxLength(GoodsReceiptRead.CodeMaxLength);
        builder.Property(r => r.PackagingName).HasMaxLength(ProductPackaging.NameMaxLength);
        builder.Property(r => r.Units).HasPrecision(18, 3);
        builder.Property(r => r.Damaged).HasPrecision(18, 3);
        builder.Property(r => r.Note).HasMaxLength(GoodsReceiptItem.NoteMaxLength);

        builder.HasIndex(r => new { r.ReceiptId, r.Round }).HasDatabaseName("IX_GoodsReceiptReads_ReceiptId_Round");

        builder.HasOne<GoodsReceipt>().WithMany().HasForeignKey(r => r.ReceiptId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Product>().WithMany().HasForeignKey(r => r.ProductId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}
