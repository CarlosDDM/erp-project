using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class SupplierPurchasingConfiguration : IEntityTypeConfiguration<SupplierPurchasing>
{
    public void Configure(EntityTypeBuilder<SupplierPurchasing> builder)
    {
        builder.ToTable("SuppliersPurchasing");

        builder.HasKey(sp => sp.Id);
        builder.Property(sp => sp.Id)
            .ValueGeneratedOnAdd();

        builder.Property(sp => sp.CompanyId)
            .IsRequired();

        builder.Property(sp => sp.SupplierId)
            .IsRequired();

        builder.Property(sp => sp.ProductId)
            .IsRequired();

        builder.Property(sp => sp.UserId)
            .IsRequired();

        builder.Property(sp => sp.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(sp => sp.UnitPrice)
            .IsRequired()
            .HasPrecision(18, 6);

        builder.Property(sp => sp.Amount)
            .HasPrecision(18, 2);

        builder.HasOne<GoodsReceipt>()
            .WithMany()
            .HasForeignKey(sp => sp.ReceiptId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.Property(sp => sp.CreatedAt)
            .IsRequired();

        builder.Property(sp => sp.Discount)
            .HasPrecision(18, 2);

        builder.Property(sp => sp.Freight)
            .HasPrecision(18, 2);

        builder.Property(sp => sp.AddedTaxes)
            .HasPrecision(18, 2);

        builder.Property(sp => sp.RecoverableTaxes)
            .HasPrecision(18, 2);

        builder.Ignore(sp => sp.Total);
        builder.Ignore(sp => sp.RealTotal);
        builder.Ignore(sp => sp.NetTotal);
        builder.Ignore(sp => sp.UnitCost);

        builder.HasIndex(sp => sp.UserId)
            .HasDatabaseName("IX_SuppliersPurchasing_UserId");

        builder.HasIndex(sp => sp.SupplierId)
            .HasDatabaseName("IX_SuppliersPurchasing_SupplierId");

        builder.HasIndex(sp => new { sp.ProductId, sp.CreatedAt })
            .HasDatabaseName("IX_SuppliersPurchasing_ProductId_CreatedAt");

        builder.HasIndex(sp => new { sp.CompanyId, sp.CreatedAt })
            .HasDatabaseName("IX_SuppliersPurchasing_CompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(sp => sp.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(sp => sp.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
