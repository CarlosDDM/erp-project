using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Erp.Domain.Entities;

namespace Erp.Infra.Data.EntitiesConfigurations;

public sealed class CashSessionConfiguration : IEntityTypeConfiguration<CashSession>
{
    public void Configure(EntityTypeBuilder<CashSession> builder)
    {
        builder.ToTable("CashSessions");

        // Token de concorrência otimista: mapeia para a coluna de sistema xmin do PostgreSQL.
        builder.Property<uint>("Version")
            .IsRowVersion();

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.CompanyId)
            .IsRequired();

        builder.Property(s => s.UserId)
            .IsRequired();

        builder.Property(s => s.OpeningAmount)
            .IsRequired()
            .HasPrecision(18, 2);

        builder.Property(s => s.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(s => s.OpenedAt)
            .IsRequired();

        builder.Property(s => s.UpdatedAt);

        builder.Property(s => s.ClosedAt);

        builder.Property(s => s.ClosedByUserId);

        builder.Property(s => s.ClosingNote)
            .HasMaxLength(CashSession.ClosingNoteMaxLength);

        // Um caixa aberto por usuário.
        builder.HasIndex(s => s.UserId, "IX_CashSessions_UserId_Open")
            .IsUnique()
            .HasFilter("\"Status\" = 'Open'");

        builder.HasIndex(s => s.UserId, "IX_CashSessions_UserId");

        builder.HasIndex(s => s.ClosedByUserId)
            .HasDatabaseName("IX_CashSessions_ClosedByUserId");

        builder.HasIndex(s => new { s.CompanyId, s.OpenedAt })
            .HasDatabaseName("IX_CashSessions_CompanyId_OpenedAt");

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(s => s.CompanyId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.ClosedByUserId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(s => s.Movements)
            .WithOne()
            .HasForeignKey(m => m.CashSessionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasMany(s => s.Closings)
            .WithOne()
            .HasForeignKey(c => c.CashSessionId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
