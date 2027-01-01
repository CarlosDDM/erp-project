using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedOnAdd();

        builder.Property(o => o.CompanyId)
            .IsRequired();

        builder.Property(o => o.UserId)
            .IsRequired();

        builder.Property(o => o.Amount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(o => o.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(o => o.CreatedAt)
            .IsRequired();

        builder.Property(o => o.UpdatedAt);

        builder.Property(o => o.PaidAt);

        builder.Property(o => o.CanceledAt);

        builder.Property(o => o.CancelReason)
            .HasMaxLength(Order.CancelReasonMaxLength);

        builder.Property(o => o.CashSessionId);

        builder.HasIndex(o => o.CashSessionId)
            .HasDatabaseName("IX_Orders_CashSessionId");

        builder.Property(o => o.ChannelId);

        builder.Property(o => o.InboundOrderId);

        builder.HasIndex(o => o.ChannelId)
            .HasDatabaseName("IX_Orders_ChannelId");

        // A garantia no banco de que um pedido recebido nunca vira duas vendas.
        builder.HasIndex(o => o.InboundOrderId)
            .IsUnique()
            .HasDatabaseName("IX_Orders_InboundOrderId");

        builder.HasIndex(o => o.UserId)
            .HasDatabaseName("IX_Orders_UserId");

        builder.HasIndex(o => new { o.Status, o.CreatedAt })
            .HasDatabaseName("IX_Orders_Status_CreatedAt");

        builder.HasIndex(o => new { o.Status, o.PaidAt })
            .HasDatabaseName("IX_Orders_Status_PaidAt");

        builder.HasIndex(o => new { o.CompanyId, o.CreatedAt })
            .HasDatabaseName("IX_Orders_CompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(o => o.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<SalesChannel>()
            .WithMany()
            .HasForeignKey(o => o.ChannelId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<InboundOrder>()
            .WithOne()
            .HasForeignKey<Order>(o => o.InboundOrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne(o => o.CashSession)
            .WithMany()
            .HasForeignKey(o => o.CashSessionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(o => o.OrderItems)
            .WithOne()
            .HasForeignKey(oi => oi.OrderId)
            // Item retirado do pedido é apagado pelo EF; no banco a FK continua sem cascata.
            .OnDelete(DeleteBehavior.ClientCascade);

        builder.HasMany(o => o.OrderPayments)
            .WithOne()
            .HasForeignKey(op => op.OrderId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(o => o.Devolutions)
            .WithOne()
            .HasForeignKey(d => d.OrderId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
