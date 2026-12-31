using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("StockTransfers");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id)
            .ValueGeneratedOnAdd();

        builder.Property(t => t.FromCompanyId)
            .IsRequired();

        builder.Property(t => t.ToCompanyId)
            .IsRequired();

        builder.Property(t => t.UserId)
            .IsRequired();

        builder.Property(t => t.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.UpdatedAt);

        builder.HasIndex(t => new { t.FromCompanyId, t.CreatedAt })
            .HasDatabaseName("IX_StockTransfers_FromCompanyId_CreatedAt");

        builder.HasIndex(t => new { t.ToCompanyId, t.CreatedAt })
            .HasDatabaseName("IX_StockTransfers_ToCompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(t => t.FromCompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(t => t.ToCompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(t => t.Items)
            .WithOne()
            .HasForeignKey(i => i.TransferId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
