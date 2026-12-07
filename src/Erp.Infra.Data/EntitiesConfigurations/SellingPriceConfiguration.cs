using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class SellingPriceConfiguration : IEntityTypeConfiguration<SellingPrice>
{
    public void Configure(EntityTypeBuilder<SellingPrice> builder)
    {
        builder.ToTable("SellingPrices");

        builder.HasKey(sp => sp.Id);

        builder.Property(sp => sp.Id)
            .ValueGeneratedOnAdd();

        builder.Property(sp => sp.ProductId)
            .IsRequired();

        builder.Property(sp => sp.CompanyId);

        builder.Property(sp => sp.Price)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(sp => sp.CreatedAt)
            .IsRequired();

        builder.HasIndex(sp => new { sp.ProductId, sp.CompanyId, sp.CreatedAt })
            .HasDatabaseName("IX_SellingPrices_ProductId_CompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(sp => sp.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
