using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class InboundOrderConfiguration : IEntityTypeConfiguration<InboundOrder>
{
    public void Configure(EntityTypeBuilder<InboundOrder> builder)
    {
        builder.ToTable("InboundOrders");

        // Token de concorrência: dois processos no mesmo pedido não gravam os dois.
        builder.Property<uint>("Version").IsRowVersion();

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedOnAdd();
        builder.Property(o => o.ExternalNumber).IsRequired().HasMaxLength(InboundOrder.NumberMaxLength);
        builder.Property(o => o.Reference).HasMaxLength(InboundOrder.NumberMaxLength);
        builder.Property(o => o.Status).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.State).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(o => o.Payload).IsRequired();
        builder.Property(o => o.PayloadHash).IsRequired().HasMaxLength(64);
        builder.Property(o => o.ContentHash).IsRequired().HasMaxLength(64);
        builder.Property(o => o.SoldContentHash).HasMaxLength(64);
        builder.Property(o => o.BuyerName).HasMaxLength(InboundOrder.NameMaxLength);
        builder.Property(o => o.BuyerContact).HasMaxLength(InboundOrder.NameMaxLength);
        builder.Property(o => o.BuyerAddress).HasMaxLength(InboundOrder.AddressMaxLength);
        builder.Property(o => o.Currency).IsRequired().HasMaxLength(3);
        builder.Property(o => o.PaymentCode).HasMaxLength(InboundOrder.CodeMaxLength);
        builder.Property(o => o.Total).HasPrecision(18, 2);
        builder.Property(o => o.Shipping).HasPrecision(18, 2);
        builder.Property(o => o.Fees).HasPrecision(18, 2);
        builder.Property(o => o.Problem).HasMaxLength(InboundOrder.MessageMaxLength);
        builder.Property(o => o.ChannelWarning).HasMaxLength(InboundOrder.MessageMaxLength);

        builder.HasIndex(o => new { o.ChannelId, o.ExternalNumber })
            .IsUnique()
            .HasDatabaseName("IX_InboundOrders_ChannelId_ExternalNumber");
        builder.HasIndex(o => new { o.Status, o.NextAttemptAt }).HasDatabaseName("IX_InboundOrders_Status_NextAttemptAt");
        builder.HasIndex(o => o.ReceivedAt).HasDatabaseName("IX_InboundOrders_ReceivedAt");
        builder.HasIndex(o => o.NeedsReview)
            .HasFilter("\"NeedsReview\"")
            .HasDatabaseName("IX_InboundOrders_NeedsReview");

        builder.HasOne<SalesChannel>().WithMany().HasForeignKey(o => o.ChannelId).OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.InboundOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(o => o.Issues).WithOne().HasForeignKey(i => i.InboundOrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(o => o.Attempts).WithOne().HasForeignKey(i => i.InboundOrderId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class InboundOrderItemConfiguration : IEntityTypeConfiguration<InboundOrderItem>
{
    public void Configure(EntityTypeBuilder<InboundOrderItem> builder)
    {
        builder.ToTable("InboundOrderItems");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedOnAdd();
        builder.Property(i => i.ExternalCode).HasMaxLength(InboundOrder.CodeMaxLength);
        builder.Property(i => i.Sku).HasMaxLength(InboundOrder.CodeMaxLength);
        builder.Property(i => i.Barcode).HasMaxLength(InboundOrder.CodeMaxLength);
        builder.Property(i => i.Name).HasMaxLength(InboundOrder.NameMaxLength);
        builder.Property(i => i.Quantity).HasPrecision(18, 3);
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
        builder.Property(i => i.Discount).HasPrecision(18, 2);
        builder.HasIndex(i => i.InboundOrderId).HasDatabaseName("IX_InboundOrderItems_InboundOrderId");
    }
}

public sealed class InboundOrderIssueConfiguration : IEntityTypeConfiguration<InboundOrderIssue>
{
    public void Configure(EntityTypeBuilder<InboundOrderIssue> builder)
    {
        builder.ToTable("InboundOrderIssues");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedOnAdd();
        builder.Property(i => i.Code).IsRequired().HasConversion<string>().HasMaxLength(40);
        builder.Property(i => i.Message).IsRequired().HasMaxLength(InboundOrder.MessageMaxLength);
        builder.HasIndex(i => i.InboundOrderId).HasDatabaseName("IX_InboundOrderIssues_InboundOrderId");
    }
}

public sealed class InboundOrderAttemptConfiguration : IEntityTypeConfiguration<InboundOrderAttempt>
{
    public void Configure(EntityTypeBuilder<InboundOrderAttempt> builder)
    {
        builder.ToTable("InboundOrderAttempts");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedOnAdd();
        builder.Property(i => i.Result).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Code).HasConversion<string>().HasMaxLength(40);
        builder.Property(i => i.Detail).HasMaxLength(InboundOrder.MessageMaxLength);
        builder.HasIndex(i => i.InboundOrderId).HasDatabaseName("IX_InboundOrderAttempts_InboundOrderId");
    }
}
