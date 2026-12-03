using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace VehicleRental.Infrastructure.Context;

/// <summary>Permite generar migraciones sin levantar la API.</summary>
public sealed class DesignTimeContextFactory : IDesignTimeDbContextFactory<VehicleRentalContext>
{
    public VehicleRentalContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<VehicleRentalContext>().UseSqlite("Data Source=vehiclerental.db").Options);
}
