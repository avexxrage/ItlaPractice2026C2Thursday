using Microsoft.EntityFrameworkCore;
using VehicleRental.Domain.Core;
using VehicleRental.Domain.Entities;

namespace VehicleRental.Infrastructure.Context;

/// <summary>
/// Contexto de Entity Framework Core de la plataforma de alquiler de vehículos.
/// Las configuraciones Fluent API de cada entidad están en Context/Configurations.
/// </summary>
public class VehicleRentalContext : DbContext
{
    public VehicleRentalContext(DbContextOptions<VehicleRentalContext> options)
        : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Provider> Providers => Set<Provider>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<VehicleDocument> VehicleDocuments => Set<VehicleDocument>();

    public DbSet<VehicleAvailability> VehicleAvailabilities => Set<VehicleAvailability>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<SecurityDeposit> SecurityDeposits => Set<SecurityDeposit>();

    public DbSet<VehicleInspection> VehicleInspections => Set<VehicleInspection>();

    public DbSet<InspectionEvidence> InspectionEvidences => Set<InspectionEvidence>();

    public DbSet<DamageClaim> DamageClaims => Set<DamageClaim>();

    public DbSet<VehiclePhoto> VehiclePhotos => Set<VehiclePhoto>();

    public DbSet<Review> Reviews => Set<Review>();

    public DbSet<TermsAcceptance> TermsAcceptances => Set<TermsAcceptance>();

    public DbSet<UserToken> UserTokens => Set<UserToken>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<ReservationMessage> ReservationMessages => Set<ReservationMessage>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<Favorite> Favorites => Set<Favorite>();

    public DbSet<ProviderMember> ProviderMembers => Set<ProviderMember>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.MarkAsUpdated();
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Todas las fechas se guardan en UTC y se leen marcadas como UTC, para que la API las envíe
    /// con la "Z" y la app las convierta a la hora local del usuario.
    /// </summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
        configurationBuilder.Properties<DateTime?>().HaveConversion<NullableUtcDateTimeConverter>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VehicleRentalContext).Assembly);
    }
}
