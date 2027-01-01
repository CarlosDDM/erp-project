using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class PackagingPriceConfiguration : IEntityTypeConfiguration<PackagingPrice>
{
    public void Configure(EntityTypeBuilder<PackagingPrice> builder)
    {
        builder.ToTable("PackagingPrices");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Price).HasPrecision(18, 2);
        builder.HasIndex(p => new { p.PackagingId, p.CompanyId, p.CreatedAt })
            .HasDatabaseName("IX_PackagingPrices_PackagingId_CompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
