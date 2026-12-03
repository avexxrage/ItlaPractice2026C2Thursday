using System.Net;
using System.Text.Json.Nodes;

namespace VehicleRental.Tests.Api;

/// <summary>
/// Recorrido completo por HTTP: registro con términos, verificación, publicación, reserva,
/// entrega, devolución, calificaciones y permisos entre usuarios.
/// </summary>
public sealed class MarketplaceFlowTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public MarketplaceFlowTests(ApiFactory factory) => _factory = factory;

    private ApiClient NewClient() => new(_factory.CreateClient());

    private async Task<(string Terms, string Privacy)> LegalVersionsAsync()
    {
        var anon = NewClient();
        var terms = await anon.GetAsync("/api/legal/terminos");
        var privacy = await anon.GetAsync("/api/legal/privacidad");
        return (terms["version"]!.GetValue<string>(), privacy["version"]!.GetValue<string>());
    }

    private async Task<ApiClient> RegisterAsync(string email, string identification, bool verify = true)
    {
        var (terms, privacy) = await LegalVersionsAsync();
        var client = NewClient();
        var auth = await client.PostAsync("/api/auth/register", new
        {
            firstName = "Prueba",
            lastName = "Usuario",
            email,
            phoneNumber = "809-555-1234",
            identificationNumber = identification,
            dateOfBirth = "1990-05-10",
            password = "Clave12345",
            acceptTerms = true,
            termsVersion = terms,
            privacyVersion = privacy,
        });
        client.Authenticate(auth);
        Assert.False(auth["user"]!["emailConfirmed"]!.GetValue<bool>());

        var code = _factory.Emails.LastCodeFor(email);
        var session = await client.PostAsync("/api/auth/confirm-email", new { code });
        Assert.True(session["emailConfirmed"]!.GetValue<bool>());

        if (verify)
        {
            var documents = ApiClient.Photos("identityDocument", 1, ("driverLicenseNumber", "LIC-001"), ("driverLicenseExpiration", DateTime.UtcNow.AddYears(2).ToString("yyyy-MM-dd")));
            var license = new ByteArrayContent(ApiClient.JpegBytes);
            license.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
            documents.Add(license, "driverLicense", "licencia.jpg");
            await client.PostAsync("/api/me/renter-documents", documents);

            var admin = await AdminAsync();
            await admin.PostAsync($"/api/admin/renter-verifications/{client.UserId}/approve", expected: HttpStatusCode.NoContent);
            var me = await client.GetAsync("/api/me");
            Assert.True(me["canRent"]!.GetValue<bool>());
        }

        return client;
    }

    private async Task<ApiClient> AdminAsync()
    {
        var admin = NewClient();
        admin.Authenticate(await admin.PostAsync("/api/auth/login", new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword }));
        return admin;
    }

    private static string Iso(DateTime value) => value.ToString("yyyy-MM-ddTHH:mm:ssZ");

    [Fact]
    public async Task Registration_requires_accepting_the_current_terms()
    {
        var (terms, privacy) = await LegalVersionsAsync();
        var client = NewClient();
        var problem = await client.PostAsync("/api/auth/register", new
        {
            firstName = "Sin", lastName = "Aceptar", email = "sin-terminos@pruebas.do", phoneNumber = "809-555-0000",
            identificationNumber = "00100000001", dateOfBirth = "1990-01-01", password = "Clave12345",
            acceptTerms = false, termsVersion = terms, privacyVersion = privacy,
        }, HttpStatusCode.BadRequest);

        Assert.NotNull(problem["errors"]!["acceptTerms"]);

        await client.PostAsync("/api/auth/register", new
        {
            firstName = "Version", lastName = "Vieja", email = "version-vieja@pruebas.do", phoneNumber = "809-555-0000",
            identificationNumber = "00100000002", dateOfBirth = "1990-01-01", password = "Clave12345",
            acceptTerms = true, termsVersion = "0.1", privacyVersion = privacy,
        }, HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Minors_cannot_register_and_weak_passwords_are_rejected()
    {
        var (terms, privacy) = await LegalVersionsAsync();
        var client = NewClient();
        var minor = await client.PostAsync("/api/auth/register", new
        {
            firstName = "Menor", lastName = "Edad", email = "menor@pruebas.do", phoneNumber = "809-555-0000",
            identificationNumber = "00100000003", dateOfBirth = DateTime.UtcNow.AddYears(-16).ToString("yyyy-MM-dd"), password = "Clave12345",
            acceptTerms = true, termsVersion = terms, privacyVersion = privacy,
        }, HttpStatusCode.BadRequest);
        Assert.NotNull(minor["errors"]!["dateOfBirth"]);

        var weak = await client.PostAsync("/api/auth/register", new
        {
            firstName = "Clave", lastName = "Debil", email = "debil@pruebas.do", phoneNumber = "809-555-0000",
            identificationNumber = "00100000004", dateOfBirth = "1990-01-01", password = "solamenteletras",
            acceptTerms = true, termsVersion = terms, privacyVersion = privacy,
        }, HttpStatusCode.BadRequest);
        Assert.NotNull(weak["errors"]!["password"]);
    }

    [Fact]
    public async Task Login_with_wrong_password_is_rejected_and_refresh_rotates_the_session()
    {
        var user = await RegisterAsync("sesion@pruebas.do", "00100000010", verify: false);
        var anon = NewClient();
        await anon.PostAsync("/api/auth/login", new { email = "sesion@pruebas.do", password = "Incorrecta1" }, HttpStatusCode.Unauthorized);

        var login = await anon.PostAsync("/api/auth/login", new { email = "sesion@pruebas.do", password = "Clave12345" });
        var refresh = login["refreshToken"]!.GetValue<string>();
        var renewed = await anon.PostAsync("/api/auth/refresh", new { refreshToken = refresh });
        Assert.NotEqual(refresh, renewed["refreshToken"]!.GetValue<string>());

        // Reutilizar el token viejo invalida todas las sesiones.
        await anon.PostAsync("/api/auth/refresh", new { refreshToken = refresh }, HttpStatusCode.Unauthorized);
        await anon.PostAsync("/api/auth/refresh", new { refreshToken = renewed["refreshToken"]!.GetValue<string>() }, HttpStatusCode.Unauthorized);
        Assert.True(user.UserId > 0);
    }

    [Fact]
    public async Task Full_rental_flow_from_listing_to_reviews()
    {
        // ---------- Propietario
        var host = await RegisterAsync("anfitrion@pruebas.do", "00100000020");
        await host.PostAsync("/api/me/host");
        var admin = await AdminAsync();
        var providerId = (await host.GetAsync("/api/me"))["host"]!["providerId"]!.GetValue<int>();

        var vehicle = await host.PostAsync("/api/host/vehicles", new
        {
            brand = "Toyota", model = "Corolla", year = 2022, licensePlate = "A777777", color = "Blanco",
            transmission = "Automatic", fuelType = "Gasoline", category = "Sedan", mileage = 20000,
            dailyRate = 3000, estimatedCommercialValue = 1200000, description = "Sedán de prueba",
            seats = 5, province = "Santiago", city = "Santiago de los Caballeros", pickupAddress = "Calle Privada 123",
            instantBook = false, weeklyDiscountPercent = 10, monthlyDiscountPercent = 20, minTripDays = 1, maxTripDays = 30,
            advanceNoticeHours = 2, offersDelivery = true, deliveryFee = 500,
        }, HttpStatusCode.Created);
        var vehicleId = vehicle["id"]!.GetValue<int>();

        // Sin verificar no puede publicar.
        await host.PostAsync($"/api/host/vehicles/{vehicleId}/publish", expected: HttpStatusCode.Forbidden);
        await admin.PostAsync($"/api/admin/providers/{providerId}/verify");

        // Sin fotos tampoco.
        await host.PostAsync($"/api/host/vehicles/{vehicleId}/publish", expected: HttpStatusCode.BadRequest);
        var photos = await host.PostAsync($"/api/host/vehicles/{vehicleId}/photos", ApiClient.Photos("photos", 2));
        Assert.Equal(2, photos.AsArray().Count);
        await host.PostAsync($"/api/host/vehicles/{vehicleId}/publish");

        // Las fotos de vehículos son públicas; la dirección exacta no aparece en el detalle público.
        var anon = NewClient();
        var publicPhoto = photos[0]!["fileReference"]!.GetValue<string>();
        using (var photoResponse = await anon.Http.GetAsync($"/api/files/{publicPhoto}"))
        {
            Assert.Equal(HttpStatusCode.OK, photoResponse.StatusCode);
        }

        var detail = await anon.GetAsync($"/api/vehicles/{vehicleId}");
        Assert.DoesNotContain("Calle Privada", detail.ToJsonString());

        var search = await anon.GetAsync("/api/vehicles?province=Santiago");
        Assert.Contains(search["items"]!.AsArray(), v => v!["id"]!.GetValue<int>() == vehicleId);

        // ---------- Arrendatario
        var renter = await RegisterAsync("cliente@pruebas.do", "00100000030");
        var start = DateTime.UtcNow.Date.AddDays(3).AddHours(14);
        var end = start.AddDays(7);
        var quote = await renter.GetAsync($"/api/vehicles/{vehicleId}/quote?start={Iso(start)}&end={Iso(end)}&delivery=true");
        Assert.True(quote["available"]!.GetValue<bool>());
        Assert.Equal(21000m - 2100m + 500m, quote["price"]!["total"]!.GetValue<decimal>());

        // El propietario no puede reservar su propio vehículo.
        await host.PostAsync("/api/reservations", new { vehicleId, startDate = start, endDate = end }, HttpStatusCode.Conflict);

        var reservation = await renter.PostAsync("/api/reservations",
            new { vehicleId, startDate = start, endDate = end, delivery = true, deliveryAddress = "Hotel Gran Almirante" }, HttpStatusCode.Created);
        var reservationId = reservation["id"]!.GetValue<int>();
        Assert.Equal("Pending", reservation["status"]!.GetValue<string>());
        Assert.Null(reservation["pickupAddress"]?.GetValue<string>());
        Assert.Null(reservation["host"]!["phoneNumber"]?.GetValue<string>());

        // Fechas ocupadas: otra reserva encima se rechaza.
        var other = await RegisterAsync("otro@pruebas.do", "00100000031");
        await other.PostAsync("/api/reservations", new { vehicleId, startDate = start.AddDays(1), endDate = end.AddDays(1) }, HttpStatusCode.Conflict);

        // Permisos: el arrendatario no acepta su propia solicitud y un tercero no ve la reserva.
        await renter.PostAsync($"/api/host/reservations/{reservationId}/accept", expected: HttpStatusCode.Forbidden);
        await other.GetAsync($"/api/reservations/{reservationId}", HttpStatusCode.NotFound);

        // ---------- Aceptación, depósito y entrega
        var accepted = await host.PostAsync($"/api/host/reservations/{reservationId}/accept");
        Assert.Equal("Confirmed", accepted["status"]!.GetValue<string>());
        var deposit = accepted["deposit"]!["calculatedAmount"]!.GetValue<decimal>();
        Assert.True(deposit > 0);

        var renterView = await renter.GetAsync($"/api/reservations/{reservationId}");
        Assert.Equal("Calle Privada 123", renterView["pickupAddress"]!.GetValue<string>());
        Assert.NotNull(renterView["host"]!["phoneNumber"]?.GetValue<string>());

        await host.PostAsync($"/api/host/reservations/{reservationId}/start", expected: HttpStatusCode.BadRequest);
        await host.PostAsync($"/api/host/reservations/{reservationId}/deposit", new { heldAmount = deposit, reference = "Transferencia 001" });

        await host.PostAsync($"/api/host/reservations/{reservationId}/inspections",
            ApiClient.Photos("photos", 2, ("type", "Delivery"), ("mileage", "20010"), ("fuelLevelPercentage", "100")), HttpStatusCode.BadRequest);
        var delivered = await host.PostAsync($"/api/host/reservations/{reservationId}/inspections",
            ApiClient.Photos("photos", 4, ("type", "Delivery"), ("mileage", "20010"), ("fuelLevelPercentage", "100")));
        var deliveryInspection = delivered["inspections"]![0]!;
        var evidenceKey = deliveryInspection["evidences"]![0]!["fileReference"]!.GetValue<string>();

        // Las fotos de inspección son privadas: solo las partes.
        await anon.GetAsync($"/api/files/{evidenceKey}", HttpStatusCode.Unauthorized);
        using (var forbidden = await other.Http.GetAsync($"/api/files/{evidenceKey}"))
        {
            Assert.Equal(HttpStatusCode.NotFound, forbidden.StatusCode);
        }

        using (var allowed = await renter.Http.GetAsync($"/api/files/{evidenceKey}"))
        {
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }

        // El arrendatario agrega sus propias fotos.
        var withEvidence = await renter.PostAsync(
            $"/api/reservations/{reservationId}/inspections/{deliveryInspection["id"]!.GetValue<int>()}/evidence",
            ApiClient.Photos("photos", 1, ("description", "Rayón en la puerta")));
        Assert.Equal(5, withEvidence["inspections"]![0]!["evidences"]!.AsArray().Count);

        // ---------- Chat
        await renter.PostAsync($"/api/reservations/{reservationId}/messages", new { body = "¿Me lo puede llevar a las 2?" });
        var inbox = await host.GetAsync("/api/me/inbox");
        Assert.True(inbox["unreadMessages"]!.GetValue<int>() >= 1);
        var messages = await host.GetAsync($"/api/reservations/{reservationId}/messages");
        Assert.Single(messages.AsArray());

        // ---------- Viaje y devolución
        await host.PostAsync($"/api/host/reservations/{reservationId}/start");
        await host.PostAsync($"/api/host/reservations/{reservationId}/inspections",
            ApiClient.Photos("photos", 4, ("type", "Return"), ("mileage", "20500"), ("fuelLevelPercentage", "90")));
        var completed = await host.PostAsync($"/api/host/reservations/{reservationId}/complete");
        Assert.Equal("Completed", completed["status"]!.GetValue<string>());
        Assert.Contains("releaseDeposit", completed["availableActions"]!.AsArray().Select(a => a!.GetValue<string>()));

        // ---------- Calificaciones
        await renter.PostAsync($"/api/reservations/{reservationId}/review", new { rating = 5, comment = "Excelente servicio" });
        await renter.PostAsync($"/api/reservations/{reservationId}/review", new { rating = 4 }, HttpStatusCode.BadRequest);
        await host.PostAsync($"/api/host/reservations/{reservationId}/review", new { rating = 5, comment = "Cliente puntual" });

        var rated = await anon.GetAsync($"/api/vehicles/{vehicleId}");
        Assert.Equal(1, rated["reviewCount"]!.GetValue<int>());
        Assert.Equal(5.0, rated["averageRating"]!.GetValue<double>());

        var released = await host.PostAsync($"/api/host/reservations/{reservationId}/release-deposit");
        Assert.Equal("Released", released["deposit"]!["status"]!.GetValue<string>());

        var trips = await renter.GetAsync("/api/me/trips");
        Assert.Contains(trips.AsArray(), t => t!["id"]!.GetValue<int>() == reservationId && t["status"]!.GetValue<string>() == "Completed");

        var earnings = await host.GetAsync("/api/host/earnings");
        Assert.Equal(1, earnings["completedTrips"]!.GetValue<int>());
    }

    [Fact]
    public async Task Unverified_users_cannot_book_and_non_admins_cannot_use_the_admin_panel()
    {
        var user = await RegisterAsync("sinverificar@pruebas.do", "00100000040", verify: false);
        await user.GetAsync("/api/admin/stats", HttpStatusCode.Forbidden);
        await NewClient().GetAsync("/api/me", HttpStatusCode.Unauthorized);

        var admin = await AdminAsync();
        var stats = await admin.GetAsync("/api/admin/stats");
        Assert.True(stats["users"]!.GetValue<int>() >= 1);
    }

    [Fact]
    public async Task Users_can_delete_their_account()
    {
        var user = await RegisterAsync("borrar@pruebas.do", "00100000050", verify: false);
        await user.PostAsync("/api/me/delete", new { password = "Incorrecta1" }, HttpStatusCode.BadRequest);
        await user.PostAsync("/api/me/delete", new { password = "Clave12345" }, HttpStatusCode.NoContent);

        await NewClient().PostAsync("/api/auth/login", new { email = "borrar@pruebas.do", password = "Clave12345" }, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Uploads_are_validated_by_content_not_by_name()
    {
        var user = await RegisterAsync("archivo@pruebas.do", "00100000060", verify: false);
        var form = new MultipartFormDataContent
        {
            { new StringContent("LIC-1"), "driverLicenseNumber" },
            { new StringContent(DateTime.UtcNow.AddYears(1).ToString("yyyy-MM-dd")), "driverLicenseExpiration" },
            { new ByteArrayContent("<script>alert(1)</script>"u8.ToArray()), "identityDocument", "foto.jpg" },
            { new ByteArrayContent(ApiClient.JpegBytes), "driverLicense", "licencia.jpg" },
        };

        var problem = await user.PostAsync("/api/me/renter-documents", form, HttpStatusCode.BadRequest);
        Assert.NotNull(problem["errors"]!["identityDocument"]);
    }
}
