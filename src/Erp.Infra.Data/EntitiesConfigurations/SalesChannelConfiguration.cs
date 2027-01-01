using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class SalesChannelConfiguration : IEntityTypeConfiguration<SalesChannel>
{
    public void Configure(EntityTypeBuilder<SalesChannel> builder)
    {
        builder.ToTable("SalesChannels");
        builder.Property<uint>("Version").IsRowVersion();
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedOnAdd();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(SalesChannel.NameMaxLength);
        builder.Property(c => c.Type).IsRequired().HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.PublicId).IsRequired().HasMaxLength(32);
        builder.Property(c => c.ApiKeyHash).IsRequired().HasMaxLength(64);
        builder.Property(c => c.ApiKeyHint).IsRequired().HasMaxLength(8);
        builder.Property(c => c.ProtectedWebhookSecret).HasMaxLength(2000);

        builder.HasIndex(c => c.PublicId).IsUnique().HasDatabaseName("IX_SalesChannels_PublicId");
        builder.HasIndex(c => c.Name).IsUnique().HasDatabaseName("IX_SalesChannels_Name");
        builder.HasIndex(c => c.CompanyId).HasDatabaseName("IX_SalesChannels_CompanyId");
        builder.HasIndex(c => c.UserId).HasDatabaseName("IX_SalesChannels_UserId");

        builder.HasOne<Company>().WithMany().HasForeignKey(c => c.CompanyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(c => c.Payments).WithOne().HasForeignKey(p => p.ChannelId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class ChannelPaymentConfiguration : IEntityTypeConfiguration<ChannelPayment>
{
    public void Configure(EntityTypeBuilder<ChannelPayment> builder)
    {
        builder.ToTable("SalesChannelPayments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();
        builder.Property(p => p.ExternalCode).IsRequired().HasMaxLength(SalesChannel.ExternalCodeMaxLength);
        builder.Property(p => p.Method).IsRequired().HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(p => new { p.ChannelId, p.ExternalCode })
            .IsUnique()
            .HasDatabaseName("IX_SalesChannelPayments_ChannelId_ExternalCode");
    }
}
