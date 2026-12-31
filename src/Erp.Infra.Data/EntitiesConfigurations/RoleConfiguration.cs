using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.ToTable("Roles");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.Type)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasIndex(r => r.Type)
            .IsUnique()
            .HasDatabaseName("IX_Roles_Type");

        builder.HasMany(r => r.UserCompanies)
            .WithOne()
            .HasForeignKey(uc => uc.RoleId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
