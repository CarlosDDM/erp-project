using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

/// <summary>
/// O código de barras é único entre produtos e embalagens. Quem garante é o banco, na tabela "Barcodes", mantida
/// por gatilhos criados na migration AddProductPackagings.
/// </summary>
public sealed class ProductPackagingConfiguration : IEntityTypeConfiguration<ProductPackaging>
{
    public void Configure(EntityTypeBuilder<ProductPackaging> builder)
    {
        builder.ToTable("ProductPackagings");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).IsRequired().HasMaxLength(ProductPackaging.NameMaxLength);
        builder.Property(p => p.Barcode).HasMaxLength(20);
        builder.HasIndex(p => p.ProductId).HasDatabaseName("IX_ProductPackagings_ProductId");
        builder.HasIndex(p => p.Barcode).HasDatabaseName("IX_ProductPackagings_Barcode");

        builder.HasMany(p => p.Prices)
            .WithOne()
            .HasForeignKey(p => p.PackagingId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
