using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");

        builder.HasQueryFilter(p => !p.IsDeleted);

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id)
            .ValueGeneratedOnAdd();

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);
        
        builder.Property(p => p.Barcode)
            .HasMaxLength(20);

        builder.Property(p => p.Brand)
            .HasMaxLength(50);

        builder.Property(p => p.Type)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(p => p.ImageUrl)
            .HasMaxLength(200);

        builder.Property(p => p.MarkupPercent)
            .HasPrecision(6, 2);

        builder.Property(p => p.CreatedAt)
            .IsRequired();
        
        builder.Property(p => p.UpdatedAt);

        builder.Property(p => p.IsDeleted)
            .HasDefaultValue(false);

        builder.Property(p => p.DeletedAt);

        builder.HasIndex(p => p.Barcode)
            .IsUnique()
            .HasFilter("\"IsDeleted\" = false")
            .HasDatabaseName("IX_Products_Barcode");

        builder.HasIndex(p => p.Name)
            .HasDatabaseName("IX_Products_Name");

        builder.HasIndex(p => p.CategoryId)
            .HasDatabaseName("IX_Products_CategoryId");

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.Blocks)
            .WithOne()
            .HasForeignKey(b => b.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.Packagings)
            .WithOne()
            .HasForeignKey(k => k.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.OrderItems)
            .WithOne()
            .HasForeignKey(oi => oi.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.SellingPrices)
            .WithOne()
            .HasForeignKey(sp => sp.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.SuppliersPurchasing)
            .WithOne()
            .HasForeignKey(sp => sp.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(p => p.Stocks)
            .WithOne()
            .HasForeignKey(s => s.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
