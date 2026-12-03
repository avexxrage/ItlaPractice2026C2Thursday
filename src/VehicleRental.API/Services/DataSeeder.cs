using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VehicleRental.Domain.Core.Enums;
using VehicleRental.Domain.Entities;
using VehicleRental.Infrastructure.Context;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.API.Services;

/// <summary>
/// Aplica las migraciones, crea el administrador inicial y, si se pide, carga datos de demostración
/// (anfitriones, un Rent a Car, un arrendatario verificado y vehículos con fotos ilustrativas).
/// </summary>
public sealed class DataSeeder
{
    private readonly VehicleRentalContext _context;
    private readonly IPasswordHasher _hasher;
    private readonly IFileStorage _storage;
    private readonly LegalDocumentService _legal;
    private readonly SeedSettings _seed;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<DataSeeder> _logger;

    public DataSeeder(
        VehicleRentalContext context,
        IPasswordHasher hasher,
        IFileStorage storage,
        LegalDocumentService legal,
        IOptions<SeedSettings> seed,
        IWebHostEnvironment environment,
        ILogger<DataSeeder> logger)
    {
        _context = context;
        _hasher = hasher;
        _storage = storage;
        _legal = legal;
        _seed = seed.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        await _context.Database.MigrateAsync(ct);
        await EnsureAdministratorAsync(ct);

        if (_seed.DemoData && !await _context.Vehicles.AnyAsync(ct))
        {
            if (string.IsNullOrWhiteSpace(_seed.DemoPassword))
            {
                _logger.LogWarning("Seed:DemoData está activo pero falta Seed:DemoPassword; no se cargan datos de demostración.");
                return;
            }

            await SeedDemoAsync(ct);
        }
    }

    private async Task EnsureAdministratorAsync(CancellationToken ct)
    {
        if (await _context.Users.AnyAsync(u => u.Role == UserRole.Admin && !u.IsDeleted, ct))
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_seed.AdminEmail) || string.IsNullOrWhiteSpace(_seed.AdminPassword))
        {
            _logger.LogWarning("No hay administrador. Define Seed__AdminEmail y Seed__AdminPassword para crearlo al iniciar.");
            return;
        }

        var admin = User.CreateAdministrator("Administrador", "General", _seed.AdminEmail, "8090000000", "ADMIN0000001", _hasher.Hash(_seed.AdminPassword));
        _context.Users.Add(admin);
        await _context.SaveChangesAsync(ct);
        _logger.LogInformation("Administrador inicial creado ({Email}).", admin.Email);
    }

    private async Task SeedDemoAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var hash = _hasher.Hash(_seed.DemoPassword);

        User NewUser(string first, string last, string email, string phone, string id, int birthYear)
        {
            var user = User.Register(first, last, email, phone, id, new DateOnly(birthYear, 5, 14), hash, today);
            user.ConfirmEmail();
            return user;
        }

        var host = NewUser("Carlos", "Méndez", "anfitrion@demo.do", "809-555-0101", "00112345671", 1985);
        var manager = NewUser("Laura", "Peña", "rentacar@demo.do", "809-555-0102", "00112345672", 1990);
        var renter = NewUser("Ana", "Rodríguez", "cliente@demo.do", "829-555-0103", "00112345673", 1996);
        _context.Users.AddRange(host, manager, renter);
        await _context.SaveChangesAsync(ct);

        renter.SubmitRenterDocuments("LIC-4589123", today.AddYears(3), "users/00000000000000000000000000000001.jpg", "users/00000000000000000000000000000002.jpg", today);
        renter.VerifyAsRenter();

        foreach (var user in new[] { host, manager, renter })
        {
            _context.TermsAcceptances.Add(new TermsAcceptance(user.Id, _legal.Terms.Version, _legal.Privacy.Version, "127.0.0.1", "seed"));
        }

        var company = new Company("Caribe Rent a Car", "131000001", "SD-2024-118", "reservas@caribe-demo.do", "809-555-0200", "Av. Las Américas km 12, Santo Domingo Este");
        company.Verify();
        _context.Companies.Add(company);
        await _context.SaveChangesAsync(ct);

        var individual = Provider.CreateIndividual(host.Id);
        individual.Verify(companyVerified: false);
        var rentACar = Provider.CreateRentACar(company.Id, manager.Id);
        rentACar.Verify(companyVerified: true);
        _context.Providers.AddRange(individual, rentACar);
        await _context.SaveChangesAsync(ct);

        var demo = new (Provider Owner, string Brand, string Model, int Year, string Plate, string Color, TransmissionType Transmission, FuelType Fuel, VehicleCategory Category, int Seats, decimal Rate, decimal Value, string Province, string City, string Photo, string Description, Action<Vehicle> Settings)[]
        {
            (individual, "Toyota", "Corolla", 2021, "A123456", "Rojo", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Sedan, 5, 3200, 1_450_000, "Distrito Nacional", "Naco", "toyota-corolla",
                "Corolla cuidado, ideal para moverte por la ciudad. Aire acondicionado, Bluetooth y cámara de reversa.",
                v => v.SetBookingSettings(true, 10, 20, 250, 15, 1, 30, 4, true, 800, "Entrego en el Distrito Nacional.", false, false, rideshareAllowed: false, airportDelivery: true)),
            (individual, "Kia", "Picanto", 2022, "A654321", "Azul", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Economy, 4, 2200, 850_000, "Distrito Nacional", "Gazcue", "kia-picanto",
                "Económico en combustible y fácil de parquear. Perfecto para choferes de plataformas.",
                v => v.SetBookingSettings(false, 15, 30, null, null, 7, 90, 12, false, null, null, false, false, rideshareAllowed: true)),
            (individual, "Honda", "Civic", 2020, "A777888", "Gris", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Sedan, 5, 3500, 1_300_000, "Santiago", "Los Jardines", "honda-civic",
                "Civic en excelentes condiciones, ideal para viajes al Cibao.",
                v => v.SetBookingSettings(true, 10, 15, 300, 12, 2, 30, 6, true, 1000, "Entrego en Santiago y en el aeropuerto del Cibao.", false, false, airportDelivery: true)),
            (rentACar, "Hyundai", "Tucson", 2023, "G100200", "Negro", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Suv, 5, 4800, 2_300_000, "La Altagracia", "Punta Cana", "hyundai-tucson",
                "Jeepeta cómoda para vacaciones en familia. Entrega en el aeropuerto de Punta Cana y en hoteles de Bávaro.",
                v => v.SetBookingSettings(true, 12, 25, null, null, 2, 45, 3, true, 1500, "Aeropuerto de Punta Cana y hoteles de Bávaro.", false, true, airportDelivery: true)),
            (rentACar, "Toyota", "Hilux", 2022, "L300400", "Blanco", TransmissionType.Manual, FuelType.Diesel, VehicleCategory.Pickup, 5, 5500, 2_800_000, "Santo Domingo", "Santo Domingo Este", "toyota-hilux",
                "Camioneta 4x4 diésel para trabajo o campo.",
                v => v.SetBookingSettings(false, 10, 20, 300, 20, 1, 60, 24, false, null, null, false, false)),
            (rentACar, "Honda", "CR-V", 2021, "G500600", "Plateado", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Suv, 5, 4500, 2_000_000, "Santo Domingo", "Santo Domingo Este", "honda-crv",
                "Jeepeta espaciosa, ideal para viajes al interior.",
                v => v.SetBookingSettings(true, 10, 20, null, null, 1, 30, 4, true, 1200, "Aeropuerto de Las Américas y Santo Domingo Este.", false, false, airportDelivery: true)),
            (rentACar, "Hyundai", "H1", 2020, "I700800", "Blanco", TransmissionType.Automatic, FuelType.Diesel, VehicleCategory.Van, 12, 6500, 2_100_000, "Santo Domingo", "Santo Domingo Este", "hyundai-h1",
                "Van de 12 pasajeros para grupos, bodas y excursiones.",
                v => v.SetBookingSettings(false, 5, 15, 350, 20, 1, 30, 24, true, 2000, "Entrega a domicilio en Santo Domingo.", false, false)),
            (rentACar, "Mercedes-Benz", "C 300", 2022, "A900100", "Negro", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Luxury, 5, 9500, 3_900_000, "Distrito Nacional", "Piantini", "mercedes-c300",
                "Sedán de lujo para eventos y viajes de negocios.",
                v => v.SetBookingSettings(false, 0, 10, 200, 35, 1, 15, 24, true, 1500, "Entrega en Piantini, Naco y Serrallés.", false, false)),
            (individual, "Suzuki", "Swift", 2021, "A246810", "Naranja", TransmissionType.Manual, FuelType.Gasoline, VehicleCategory.Compact, 5, 2400, 800_000, "Puerto Plata", "Sosúa", "suzuki-swift",
                "Compacto económico para recorrer la costa norte.",
                v => v.SetBookingSettings(true, 10, 20, null, null, 1, 30, 4, true, 600, "Entrego en Sosúa, Cabarete y el aeropuerto de Puerto Plata.", false, true, airportDelivery: true)),
            (rentACar, "Jeep", "Wrangler", 2021, "G135790", "Verde", TransmissionType.Automatic, FuelType.Gasoline, VehicleCategory.Suv, 4, 7800, 3_200_000, "Samaná", "Las Terrenas", "jeep-wrangler",
                "Para playas y caminos de montaña en Samaná.",
                v => v.SetBookingSettings(true, 10, 20, 250, 25, 2, 21, 12, true, 2500, "Aeropuerto El Catey y Las Terrenas.", false, false, airportDelivery: true)),
        };

        foreach (var item in demo)
        {
            var vehicle = new Vehicle(item.Owner.Id, item.Brand, item.Model, item.Year, item.Plate, item.Color, item.Transmission, item.Fuel,
                item.Category, 20_000 + item.Year % 10 * 3_500, item.Rate, item.Value, item.Description);
            vehicle.SetSeats(item.Seats);
            vehicle.SetLocation(item.Province, item.City, $"{item.City}, punto de entrega coordinado por el chat");
            item.Settings(vehicle);
            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync(ct);

            for (var i = 1; i <= 2; i++)
            {
                var path = Path.Combine(_environment.ContentRootPath, "SeedAssets", $"{item.Photo}-{i}.jpg");
                if (!File.Exists(path))
                {
                    path = Path.Combine(AppContext.BaseDirectory, "SeedAssets", $"{item.Photo}-{i}.jpg");
                }

                if (File.Exists(path))
                {
                    await using var stream = File.OpenRead(path);
                    vehicle.AddPhoto(await _storage.SaveAsync(stream, "vehicles", "jpg", ct));
                }
            }

            if (vehicle.Photos.Count > 0)
            {
                vehicle.Publish(providerVerified: true);
            }

            await _context.SaveChangesAsync(ct);
        }

        _logger.LogInformation("Datos de demostración cargados: {Count} vehículos.", demo.Length);
    }
}
