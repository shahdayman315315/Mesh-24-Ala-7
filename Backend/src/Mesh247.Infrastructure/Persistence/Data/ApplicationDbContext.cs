using Mesh247.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Mesh247.Infrastructure.Persistence.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<WorkProfile> WorkProfiles => Set<WorkProfile>();

    public DbSet<CheckIn> CheckIns => Set<CheckIn>();

    public DbSet<CheckInProfileSnapshot> CheckInProfileSnapshots => Set<CheckInProfileSnapshot>();

    public DbSet<Prediction> Predictions => Set<Prediction>();

    public DbSet<PredictionExplanation> PredictionExplanations => Set<PredictionExplanation>();

    public DbSet<PredictionAttempt> PredictionAttempts => Set<PredictionAttempt>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<PasswordResetOtp> PasswordResetOtps => Set<PasswordResetOtp>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}
