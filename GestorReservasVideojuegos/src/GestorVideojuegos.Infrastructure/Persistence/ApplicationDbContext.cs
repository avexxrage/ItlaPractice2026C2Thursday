using GestorVideojuegos.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Infrastructure.Persistence;

/// <summary>
/// Contexto de Entity Framework Core (enfoque Code First sobre SQLite).
/// Centraliza los DbSet y la configuración Fluent API de las 13 tablas.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<TipoEstacion> TiposEstacion => Set<TipoEstacion>();
    public DbSet<Zona> Zonas => Set<Zona>();
    public DbSet<Estacion> Estaciones => Set<Estacion>();
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();
    public DbSet<Horario> Horarios => Set<Horario>();
    public DbSet<GeneroJuego> GenerosJuego => Set<GeneroJuego>();
    public DbSet<Juego> Juegos => Set<Juego>();
    public DbSet<EstacionJuego> EstacionJuegos => Set<EstacionJuego>();
    public DbSet<Membresia> Membresias => Set<Membresia>();
    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<Pago> Pagos => Set<Pago>();
    public DbSet<Mantenimiento> Mantenimientos => Set<Mantenimiento>();

    /// <summary>Todos los montos con 2 decimales.</summary>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<decimal>().HavePrecision(10, 2);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // TipoEstacion 1..* Estacion  /  Zona 1..* Estacion
        modelBuilder.Entity<Estacion>()
            .HasOne(e => e.TipoEstacion).WithMany(t => t.Estaciones)
            .HasForeignKey(e => e.TipoEstacionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Estacion>()
            .HasOne(e => e.Zona).WithMany(z => z.Estaciones)
            .HasForeignKey(e => e.ZonaId).OnDelete(DeleteBehavior.Restrict);

        // TipoEstacion 1..* Tarifa (si se borra el tipo, sus tarifas no tienen sentido)
        modelBuilder.Entity<Tarifa>()
            .HasOne(t => t.TipoEstacion).WithMany(te => te.Tarifas)
            .HasForeignKey(t => t.TipoEstacionId).OnDelete(DeleteBehavior.Cascade);

        // GeneroJuego 1..* Juego
        modelBuilder.Entity<Juego>()
            .HasOne(j => j.GeneroJuego).WithMany(g => g.Juegos)
            .HasForeignKey(j => j.GeneroJuegoId).OnDelete(DeleteBehavior.Restrict);

        // Estacion *..* Juego (a través de EstacionJuego)
        modelBuilder.Entity<EstacionJuego>()
            .HasOne(x => x.Estacion).WithMany(e => e.Juegos)
            .HasForeignKey(x => x.EstacionId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<EstacionJuego>()
            .HasOne(x => x.Juego).WithMany(j => j.Estaciones)
            .HasForeignKey(x => x.JuegoId).OnDelete(DeleteBehavior.Cascade);

        // Membresia 1..* Cliente (opcional: al borrar la membresía, el cliente queda sin ella)
        modelBuilder.Entity<Cliente>()
            .HasOne(c => c.Membresia).WithMany(m => m.Clientes)
            .HasForeignKey(c => c.MembresiaId).OnDelete(DeleteBehavior.SetNull);

        // Reserva -> Cliente / Estacion / Juego (Restrict: el historial no se pierde)
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Cliente).WithMany(c => c.Reservas)
            .HasForeignKey(r => r.ClienteId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Estacion).WithMany(e => e.Reservas)
            .HasForeignKey(r => r.EstacionId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Reserva>()
            .HasOne(r => r.Juego).WithMany()
            .HasForeignKey(r => r.JuegoId).OnDelete(DeleteBehavior.SetNull);

        // Reserva 1..* Pago (Restrict: no se borra una reserva que ya tiene pagos)
        modelBuilder.Entity<Pago>()
            .HasOne(p => p.Reserva).WithMany(r => r.Pagos)
            .HasForeignKey(p => p.ReservaId).OnDelete(DeleteBehavior.Restrict);

        // Estacion 1..* Mantenimiento
        modelBuilder.Entity<Mantenimiento>()
            .HasOne(m => m.Estacion).WithMany(e => e.Mantenimientos)
            .HasForeignKey(m => m.EstacionId).OnDelete(DeleteBehavior.Cascade);

        // Longitudes de texto
        modelBuilder.Entity<Estacion>().Property(e => e.Codigo).HasMaxLength(20).IsRequired();
        modelBuilder.Entity<Cliente>().Property(c => c.Cedula).HasMaxLength(13).IsRequired();
        modelBuilder.Entity<Juego>().Property(j => j.Titulo).HasMaxLength(120).IsRequired();

        // Índices únicos de negocio
        modelBuilder.Entity<Estacion>().HasIndex(e => e.Codigo).IsUnique();
        modelBuilder.Entity<Cliente>().HasIndex(c => c.Cedula).IsUnique();
        modelBuilder.Entity<Horario>().HasIndex(h => h.DiaSemana).IsUnique();
        modelBuilder.Entity<EstacionJuego>().HasIndex(x => new { x.EstacionId, x.JuegoId }).IsUnique();

        // Índices para las búsquedas de disponibilidad
        modelBuilder.Entity<Reserva>().HasIndex(r => new { r.EstacionId, r.FechaInicio, r.FechaFin });
        modelBuilder.Entity<Mantenimiento>().HasIndex(m => new { m.EstacionId, m.FechaInicio });
    }
}
