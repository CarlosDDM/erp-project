using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Type)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion<string>();

        builder.Property(c => c.Cnpj)
            .HasMaxLength(14);

        builder.Property(c => c.IsDisabled)
            .HasDefaultValue(false);

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt);

        builder.Property(c => c.LegalName)
            .HasMaxLength(150);

        builder.Property(c => c.StateRegistration)
            .HasMaxLength(14);

        builder.Property(c => c.TaxRegime)
            .HasMaxLength(40)
            .HasConversion<string>();

        builder.OwnsOne(c => c.Address, address =>
        {
            address.Property(a => a.Street)
                .HasColumnName("Address_Street")
                .IsRequired()
                .HasMaxLength(150);

            address.Property(a => a.Number)
                .HasColumnName("Address_Number")
                .IsRequired()
                .HasMaxLength(20);

            address.Property(a => a.Complement)
                .HasColumnName("Address_Complement")
                .HasMaxLength(100);

            address.Property(a => a.District)
                .HasColumnName("Address_District")
                .IsRequired()
                .HasMaxLength(100);

            address.Property(a => a.City)
                .HasColumnName("Address_City")
                .IsRequired()
                .HasMaxLength(100);

            address.Property(a => a.CityIbgeCode)
                .HasColumnName("Address_CityIbgeCode")
                .IsRequired()
                .HasMaxLength(7);

            address.Property(a => a.State)
                .HasColumnName("Address_State")
                .IsRequired()
                .HasMaxLength(2);

            address.Property(a => a.ZipCode)
                .HasColumnName("Address_ZipCode")
                .IsRequired()
                .HasMaxLength(8);
        });

        builder.Navigation(c => c.Address)
            .IsRequired(false);

        builder.HasIndex(c => c.Cnpj)
            .IsUnique()
            .HasDatabaseName("IX_Companies_Cnpj");

        builder.HasIndex(c => new { c.Name, c.ParentCompanyId })
            .HasDatabaseName("IX_Companies_Name_ParentCompanyId");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(c => c.ParentCompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(c => c.UserCompanies)
            .WithOne()
            .HasForeignKey(uc => uc.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(c => c.Stocks)
            .WithOne()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}