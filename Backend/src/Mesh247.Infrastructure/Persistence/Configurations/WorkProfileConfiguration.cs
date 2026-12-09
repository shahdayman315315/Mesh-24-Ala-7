using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class WorkProfileConfiguration : IEntityTypeConfiguration<WorkProfile>
{
    public void Configure(EntityTypeBuilder<WorkProfile> builder)
    {
        builder.ToTable("WorkProfiles", table =>
        {
            table.HasCheckConstraint(
                "CK_WorkProfiles_Designation",
                "[Designation] >= 0 AND [Designation] <= 5");
        });

        builder.HasKey(w => w.Id);

        builder.Property(w => w.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.Property(w => w.Gender)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(w => w.CompanyType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(w => w.Designation)
            .IsRequired();

        builder.Property(w => w.WorkHoursPerDay)
            .IsRequired()
            .HasPrecision(5, 2);

        builder.Property(w => w.WfhSetupAvailable)
            .IsRequired();

        builder.Property(w => w.CreatedAtUtc)
            .IsRequired();

        builder.Property(w => w.UpdatedAtUtc)
            .IsRequired();

        builder.HasIndex(w => w.UserId)
            .IsUnique();

        builder.HasOne(w => w.User)
            .WithOne(u => u.WorkProfile)
            .HasForeignKey<WorkProfile>(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
