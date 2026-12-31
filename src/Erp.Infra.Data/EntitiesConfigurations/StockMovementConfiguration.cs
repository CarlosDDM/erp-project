using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> builder)
    {
        builder.ToTable("StockMovements");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id)
            .ValueGeneratedOnAdd();

        builder.Property(m => m.CompanyId)
            .IsRequired();

        builder.Property(m => m.ProductId)
            .IsRequired();

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.Quantity)
            .IsRequired()
            .HasPrecision(18, 3);

        builder.Property(m => m.OrderId);

        builder.Property(m => m.DevolutionId);

        builder.Property(m => m.TransferId);

        builder.Property(m => m.PurchasingId);

        builder.Property(m => m.Reason)
            .HasMaxLength(500);

        builder.Property(m => m.CreatedAt)
            .IsRequired();

        builder.HasIndex(m => new { m.CompanyId, m.ProductId, m.CreatedAt })
            .HasDatabaseName("IX_StockMovements_CompanyId_ProductId_CreatedAt");

        builder.HasIndex(m => m.PurchasingId)
            .HasDatabaseName("IX_StockMovements_PurchasingId");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(m => m.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(m => m.ProductId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(m => m.Order)
            .WithMany()
            .HasForeignKey(m => m.OrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(m => m.Devolution)
            .WithMany()
            .HasForeignKey(m => m.DevolutionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(m => m.Purchasing)
            .WithMany()
            .HasForeignKey(m => m.PurchasingId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<StockTransfer>()
            .WithMany()
            .HasForeignKey(m => m.TransferId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
