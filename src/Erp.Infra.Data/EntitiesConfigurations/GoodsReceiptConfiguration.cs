using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> builder)
    {
        builder.ToTable("GoodsReceipts");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Number).HasMaxLength(GoodsReceipt.NumberMaxLength).IsRequired();
        builder.Property(r => r.Series).HasMaxLength(GoodsReceipt.SeriesMaxLength).IsRequired();
        builder.Property(r => r.Note).HasMaxLength(GoodsReceipt.NoteMaxLength);
        builder.Property(r => r.Freight).HasPrecision(18, 2);
        builder.Property(r => r.Discount).HasPrecision(18, 2);
        builder.Property(r => r.AddedTaxes).HasPrecision(18, 2);
        builder.Property(r => r.RecoverableTaxes).HasPrecision(18, 2);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.Ignore(r => r.ProductsTotal);
        builder.Ignore(r => r.Total);
        builder.Ignore(r => r.CurrentDecisions);

        builder.HasIndex(r => r.ClientId).IsUnique().HasDatabaseName("IX_GoodsReceipts_ClientId");
        builder.HasIndex(r => new { r.CompanyId, r.Status, r.CreatedAt })
            .HasDatabaseName("IX_GoodsReceipts_CompanyId_Status_CreatedAt");

        // A mesma nota do mesmo fornecedor não entra duas vezes; cancelada ou estornada libera o número.
        builder.HasIndex(r => new { r.SupplierId, r.Number, r.Series })
            .IsUnique()
            .HasFilter("\"Number\" <> '' AND \"Status\" NOT IN ('Canceled', 'Reversed')")
            .HasDatabaseName("IX_GoodsReceipts_SupplierId_Number_Series");

        builder.HasOne<Company>().WithMany().HasForeignKey(r => r.CompanyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Supplier>().WithMany().HasForeignKey(r => r.SupplierId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(r => r.CreatedByUserId).OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(r => r.Items).WithOne().HasForeignKey(i => i.ReceiptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(r => r.Decisions).WithOne().HasForeignKey(d => d.ReceiptId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(r => r.Events).WithOne().HasForeignKey(e => e.ReceiptId).OnDelete(DeleteBehavior.NoAction);
        builder.HasMany(r => r.Entries).WithOne().HasForeignKey(e => e.ReceiptId).OnDelete(DeleteBehavior.NoAction);
    }
}
