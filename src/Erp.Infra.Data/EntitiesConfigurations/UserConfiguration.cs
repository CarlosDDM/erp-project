using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id)
            .ValueGeneratedOnAdd();

        builder.Property(u => u.Name)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(u => u.Login)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(u => u.HashedPassword)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.IsDisabled)
            .HasDefaultValue(false);

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        builder.Property(u => u.UpdatedAt);

        builder.HasIndex(u => u.Login)
            .IsUnique()
            .HasDatabaseName("IX_Users_Login");

        builder.HasIndex(u => u.Name)
            .HasDatabaseName("IX_Users_Name");

        // NoAction basta: UserId compõe a chave, então o EF apaga o vínculo removido da coleção.
        builder.HasMany(u => u.UserCompanies)
            .WithOne()
            .HasForeignKey(uc => uc.UserId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
