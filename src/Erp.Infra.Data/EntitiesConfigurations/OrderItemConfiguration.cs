using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");

        builder.HasKey(oi => oi.Id);
        builder.Property(oi => oi.Id)
            .ValueGeneratedOnAdd();

        builder.Property(oi => oi.OrderId)
            .IsRequired();
        
        builder.Property(oi => oi.ProductId)
            .IsRequired();

        builder.Property(oi => oi.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(oi => oi.UnitPrice)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(oi => oi.Discount)
            .HasPrecision(18, 2);

        builder.Property(oi => oi.UnitRealCost)
            .HasPrecision(18, 4);

        builder.Property(oi => oi.UnitNetCost)
            .HasPrecision(18, 4);

        builder.Property(oi => oi.CreatedAt)
            .IsRequired();

        builder.HasIndex(oi => oi.ProductId)             
            .HasDatabaseName("IX_OrderItems_ProductId");

        builder.Property(oi => oi.PackagingName)
            .HasMaxLength(ProductPackaging.NameMaxLength);

        builder.Property(oi => oi.PackageUnits)
            .HasDefaultValue(1);

        builder.HasIndex(oi => oi.OrderId)
            .HasDatabaseName("IX_OrderItems_OrderId");

        // Uma linha avulsa por produto e uma por embalagem dele.
        builder.HasIndex(oi => new { oi.OrderId, oi.ProductId })
            .IsUnique()
            .HasFilter("\"PackagingId\" IS NULL")
            .HasDatabaseName("IX_OrderItems_OrderId_ProductId");

        builder.HasIndex(oi => new { oi.OrderId, oi.ProductId, oi.PackagingId })
            .IsUnique()
            .HasFilter("\"PackagingId\" IS NOT NULL")
            .HasDatabaseName("IX_OrderItems_OrderId_ProductId_PackagingId");

        builder.HasOne<ProductPackaging>()
            .WithMany()
            .HasForeignKey(oi => oi.PackagingId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Ignore(oi => oi.Total);
        builder.Ignore(oi => oi.Packages);

        builder.HasMany(oi => oi.DevolutionItems)
            .WithOne()
            .HasForeignKey(di => di.OrderItemId)
            .OnDelete(DeleteBehavior.NoAction);
    }

}
