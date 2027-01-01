using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("Categories");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(Category.NameMaxLength);

        builder.Property(c => c.Level)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(c => c.MarkupPercent)
            .HasPrecision(6, 2);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt);

        // Dois índices porque o PostgreSQL trata cada ParentId nulo como diferente dos demais.
        builder.HasIndex(c => new { c.ParentId, c.Name })
            .IsUnique()
            .HasDatabaseName("IX_Categories_ParentId_Name");

        builder.HasIndex(c => c.Name)
            .IsUnique()
            .HasFilter("\"ParentId\" IS NULL")
            .HasDatabaseName("IX_Categories_Name_Department");

        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(c => c.ParentId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
