using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class CashClosingConfiguration : IEntityTypeConfiguration<CashClosing>
{
    public void Configure(EntityTypeBuilder<CashClosing> builder)
    {
        builder.ToTable("CashClosings");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.CashSessionId)
            .IsRequired();

        builder.Property(c => c.PaymentMethod)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(c => c.Expected)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(c => c.Counted)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Ignore(c => c.Difference);

        builder.HasIndex(c => new { c.CashSessionId, c.PaymentMethod })
            .IsUnique()
            .HasDatabaseName("IX_CashClosings_CashSessionId_PaymentMethod");
    }
}
