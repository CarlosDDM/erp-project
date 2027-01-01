using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class CashMovementConfiguration : IEntityTypeConfiguration<CashMovement>
{
    public void Configure(EntityTypeBuilder<CashMovement> builder)
    {
        builder.ToTable("CashMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.Id)
            .ValueGeneratedOnAdd();

        builder.Property(m => m.CashSessionId)
            .IsRequired();

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.Type)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.PaymentMethod)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.Amount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(m => m.OrderId);

        builder.Property(m => m.DevolutionId);

        builder.Property(m => m.Reason)
            .HasMaxLength(CashMovement.ReasonMaxLength);

        builder.Property(m => m.CreatedAt)
            .IsRequired();

        builder.HasIndex(m => m.CashSessionId)
            .HasDatabaseName("IX_CashMovements_CashSessionId");

        builder.HasIndex(m => m.UserId)
            .HasDatabaseName("IX_CashMovements_UserId");

        builder.HasIndex(m => m.OrderId)
            .HasDatabaseName("IX_CashMovements_OrderId");

        builder.HasIndex(m => m.DevolutionId)
            .HasDatabaseName("IX_CashMovements_DevolutionId");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Order>()
            .WithMany()
            .HasForeignKey(m => m.OrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<Devolution>()
            .WithMany()
            .HasForeignKey(m => m.DevolutionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
