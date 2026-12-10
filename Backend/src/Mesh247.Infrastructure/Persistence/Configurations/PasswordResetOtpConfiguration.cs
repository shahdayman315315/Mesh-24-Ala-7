using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class PasswordResetOtpConfiguration : IEntityTypeConfiguration<PasswordResetOtp>
{
    public void Configure(EntityTypeBuilder<PasswordResetOtp> builder)
    {
        builder.ToTable("PasswordResetOtps", table =>
        {
            table.HasCheckConstraint(
                "CK_PasswordResetOtps_AttemptCount",
                "[AttemptCount] >= 0");

            table.HasCheckConstraint(
                "CK_PasswordResetOtps_MaxAttempts",
                "[MaxAttempts] >= 1");
        });

        builder.HasKey(o => o.Id);

        builder.Property(o => o.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(o => o.OtpHash)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(o => o.OtpSalt)
            .IsRequired()
            .HasMaxLength(64);

        builder.Property(o => o.ExpiresAtUtc)
            .IsRequired();

        builder.Property(o => o.AttemptCount)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(o => o.MaxAttempts)
            .IsRequired()
            .HasDefaultValue(5);

        builder.Property(o => o.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(o => new { o.UserId, o.CreatedAtUtc })
            .IsDescending(false, true);

        builder.HasOne(o => o.User)
            .WithMany(u => u.PasswordResetOtps)
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
