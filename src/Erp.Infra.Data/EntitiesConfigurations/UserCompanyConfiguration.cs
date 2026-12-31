using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class UserCompanyConfiguration : IEntityTypeConfiguration<UserCompany>
{
    public void Configure(EntityTypeBuilder<UserCompany> builder)
    {
        builder.ToTable("UserCompanies");

        builder.HasKey(uc => new { uc.UserId, uc.CompanyId });

        builder.Property(uc => uc.RoleId)
            .IsRequired();

        builder.Property(uc => uc.CreatedAt)
            .IsRequired();

        builder.HasIndex(uc => uc.CompanyId)
            .HasDatabaseName("IX_UserCompanies_CompanyId");

        builder.HasIndex(uc => uc.RoleId)
            .HasDatabaseName("IX_UserCompanies_RoleId");
    }
}
