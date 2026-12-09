using Mesh247.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Mesh247.Infrastructure.Persistence.Configurations;

public sealed class CheckInProfileSnapshotConfiguration : IEntityTypeConfiguration<CheckInProfileSnapshot>
{
    public void Configure(EntityTypeBuilder<CheckInProfileSnapshot> builder)
    {
        builder.ToTable("CheckInProfileSnapshots", table =>
        {
            table.HasCheckConstraint(
                "CK_CheckInProfileSnapshots_Designation",
                "[Designation] >= 0 AND [Designation] <= 5");
        });

        builder.HasKey(s => s.Id);

        builder.Property(s => s.CheckInId)
            .IsRequired();

        builder.Property(s => s.Gender)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(s => s.CompanyType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(50);

        builder.Property(s => s.Designation)
            .IsRequired();

        builder.Property(s => s.WorkHoursPerDay)
            .IsRequired()
            .HasPrecision(5, 2);

        builder.Property(s => s.WfhSetupAvailable)
            .IsRequired();

        builder.Property(s => s.CapturedAtUtc)
            .IsRequired();

        builder.HasIndex(s => s.CheckInId)
            .IsUnique();

        builder.HasOne(s => s.CheckIn)
            .WithOne(c => c.ProfileSnapshot)
            .HasForeignKey<CheckInProfileSnapshot>(s => s.CheckInId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
