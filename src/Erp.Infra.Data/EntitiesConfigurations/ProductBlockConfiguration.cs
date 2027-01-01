using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class ProductBlockConfiguration : IEntityTypeConfiguration<ProductBlock>
{
    public void Configure(EntityTypeBuilder<ProductBlock> builder)
    {
        builder.ToTable("ProductBlocks");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id)
            .ValueGeneratedOnAdd();

        builder.Property(b => b.Type)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(b => b.Reason)
            .HasMaxLength(ProductBlock.ReasonMaxLength);

        builder.Property(b => b.CreatedAt)
            .IsRequired();

        // Dois índices porque o PostgreSQL trata cada CompanyId nulo como diferente dos demais.
        builder.HasIndex(b => new { b.ProductId, b.Type, b.CompanyId })
            .IsUnique()
            .HasDatabaseName("IX_ProductBlocks_ProductId_Type_CompanyId");

        builder.HasIndex(b => new { b.ProductId, b.Type })
            .IsUnique()
            .HasFilter("\"CompanyId\" IS NULL")
            .HasDatabaseName("IX_ProductBlocks_ProductId_Type");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(b => b.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
