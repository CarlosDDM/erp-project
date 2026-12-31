using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class DevolutionConfiguration : IEntityTypeConfiguration<Devolution>
{
    public void Configure(EntityTypeBuilder<Devolution> builder)
    {
        builder.ToTable("Devolutions");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasKey(d => d.Id);

        builder.Property(d => d.Id)
            .ValueGeneratedOnAdd();

        builder.Property(d => d.OrderId)
            .IsRequired();

        builder.Property(d => d.CompanyId)
            .IsRequired();

        builder.Property(d => d.UserId)
            .IsRequired();

        builder.Property(d => d.Reason)
            .HasMaxLength(Devolution.ReasonMaxLength);

        builder.Ignore(d => d.RefundTotal);

        builder.Property(d => d.CreatedAt)
            .IsRequired();

        builder.Property(d => d.UpdatedAt);

        builder.HasIndex(d => d.UserId)
            .HasDatabaseName("IX_Devolutions_UserId");

        builder.HasIndex(d => d.OrderId)
            .HasDatabaseName("IX_Devolutions_OrderId");

        builder.HasIndex(d => new { d.OrderId, d.CreatedAt })
            .HasDatabaseName("IX_Devolutions_OrderId_CreatedAt");

        builder.HasIndex(d => new { d.CompanyId, d.CreatedAt })
            .HasDatabaseName("IX_Devolutions_CompanyId_CreatedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(d => d.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(d => d.DevolutionItems)
            .WithOne()
            .HasForeignKey(di => di.DevolutionId)
            .OnDelete(DeleteBehavior.NoAction);

    }
}
