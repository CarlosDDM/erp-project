using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class SystemOptionsConfiguration : IEntityTypeConfiguration<SystemOptions>
{
    public void Configure(EntityTypeBuilder<SystemOptions> builder)
    {
        builder.ToTable("SystemOptions");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.Id)
            .ValueGeneratedOnAdd();

        builder.Property(o => o.IsGeneral)
            .IsRequired();

        builder.Property(o => o.UpdatedAt)
            .IsRequired();

        builder.HasIndex(o => o.CompanyId)
            .IsUnique()
            .HasDatabaseName("IX_SystemOptions_CompanyId");

        // O banco aceita vários nulos em CompanyId; esta é a trava da linha geral única.
        builder.HasIndex(o => o.IsGeneral)
            .IsUnique()
            .HasFilter("\"IsGeneral\"")
            .HasDatabaseName("IX_SystemOptions_General");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(o => o.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
