using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VehicleRental.Infrastructure.Migrations;

/// <inheritdoc />
public partial class _20261202000546_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Companies",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                TradeName = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Rnc = table.Column<string>(type: "TEXT", maxLength: 11, nullable: false),
                CommercialRegistry = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ContactEmail = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                ContactPhone = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                Address = table.Column<string>(type: "TEXT", maxLength: 250, nullable: false),
                VerificationStatus = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Companies", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Role = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PasswordHash = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                EmailConfirmed = table.Column<bool>(type: "INTEGER", nullable: false),
                DateOfBirth = table.Column<DateOnly>(type: "TEXT", nullable: true),
                DriverLicenseNumber = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                DriverLicenseExpiration = table.Column<DateOnly>(type: "TEXT", nullable: true),
                IdentityDocumentFile = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                DriverLicenseFile = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                RenterDocumentsSubmittedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                RenterVerificationNotes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                LastLoginAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                IsDeleted = table.Column<bool>(type: "INTEGER", nullable: false),
                RenterVerificationStatus = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                RegisteredAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                FirstName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                LastName = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Email = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                PhoneNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                IdentificationNumber = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Notifications",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                Title = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                Body = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                Link = table.Column<string>(type: "TEXT", maxLength: 200, nullable: true),
                ReadAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Notifications", x => x.Id);
                table.ForeignKey(
                    name: "FK_Notifications_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Providers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: true),
                CompanyId = table.Column<int>(type: "INTEGER", nullable: true),
                Type = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                VerificationStatus = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                VerifiedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Providers", x => x.Id);
                table.CheckConstraint("CK_Providers_Type", "(\"Type\" = 'Individual' AND \"UserId\" IS NOT NULL AND \"CompanyId\" IS NULL) OR (\"Type\" = 'RentACarCompany' AND \"CompanyId\" IS NOT NULL)");
                table.ForeignKey(
                    name: "FK_Providers_Companies_CompanyId",
                    column: x => x.CompanyId,
                    principalTable: "Companies",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Providers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                TokenHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                RevokedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                ReplacedByHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_RefreshTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TermsAcceptances",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                TermsVersion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                PrivacyVersion = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                AcceptedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                IpAddress = table.Column<string>(type: "TEXT", maxLength: 45, nullable: true),
                UserAgent = table.Column<string>(type: "TEXT", maxLength: 300, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TermsAcceptances", x => x.Id);
                table.ForeignKey(
                    name: "FK_TermsAcceptances_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "UserTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                Purpose = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                CodeHash = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                ExpiresAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UsedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                FailedAttempts = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ProviderMembers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ProviderId = table.Column<int>(type: "INTEGER", nullable: false),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ProviderMembers", x => x.Id);
                table.ForeignKey(
                    name: "FK_ProviderMembers_Providers_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "Providers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ProviderMembers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Vehicles",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ProviderId = table.Column<int>(type: "INTEGER", nullable: false),
                Brand = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Model = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false),
                Year = table.Column<int>(type: "INTEGER", nullable: false),
                LicensePlate = table.Column<string>(type: "TEXT", maxLength: 10, nullable: false),
                Color = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Transmission = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                FuelType = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Category = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Mileage = table.Column<int>(type: "INTEGER", nullable: false),
                DailyRate = table.Column<double>(type: "REAL", nullable: false),
                EstimatedCommercialValue = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Seats = table.Column<int>(type: "INTEGER", nullable: false),
                Province = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                City = table.Column<string>(type: "TEXT", maxLength: 80, nullable: true),
                PickupAddress = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                InstantBook = table.Column<bool>(type: "INTEGER", nullable: false),
                WeeklyDiscountPercent = table.Column<int>(type: "INTEGER", nullable: false),
                MonthlyDiscountPercent = table.Column<int>(type: "INTEGER", nullable: false),
                DailyDistanceLimitKm = table.Column<int>(type: "INTEGER", nullable: true),
                ExtraKmPrice = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: true),
                MinTripDays = table.Column<int>(type: "INTEGER", nullable: false),
                MaxTripDays = table.Column<int>(type: "INTEGER", nullable: false),
                AdvanceNoticeHours = table.Column<int>(type: "INTEGER", nullable: false),
                OffersDelivery = table.Column<bool>(type: "INTEGER", nullable: false),
                DeliveryFee = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: true),
                DeliveryNotes = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                SmokingAllowed = table.Column<bool>(type: "INTEGER", nullable: false),
                PetsAllowed = table.Column<bool>(type: "INTEGER", nullable: false),
                RideshareAllowed = table.Column<bool>(type: "INTEGER", nullable: false),
                AirportDelivery = table.Column<bool>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Vehicles", x => x.Id);
                table.CheckConstraint("CK_Vehicles_Mileage", "\"Mileage\" >= 0");
                table.CheckConstraint("CK_Vehicles_Year", "\"Year\" >= 1980");
                table.ForeignKey(
                    name: "FK_Vehicles_Providers_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "Providers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Favorites",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                UserId = table.Column<int>(type: "INTEGER", nullable: false),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Favorites", x => x.Id);
                table.ForeignKey(
                    name: "FK_Favorites_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Favorites_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reservations",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                RenterId = table.Column<int>(type: "INTEGER", nullable: false),
                ProviderId = table.Column<int>(type: "INTEGER", nullable: false),
                StartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                EndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                DailyRate = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                TotalPrice = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                RiskLevel = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                CancellationReason = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                Subtotal = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                DiscountAmount = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                DeliveryFee = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                DeliveryRequested = table.Column<bool>(type: "INTEGER", nullable: false),
                DeliveryAddress = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                IncludedKm = table.Column<int>(type: "INTEGER", nullable: true),
                ExtraKmPrice = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: true),
                InstantBooked = table.Column<bool>(type: "INTEGER", nullable: false),
                CancelledBy = table.Column<string>(type: "TEXT", maxLength: 30, nullable: true),
                CancelledAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                LateCancellation = table.Column<bool>(type: "INTEGER", nullable: false),
                ConfirmedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                StartedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reservations", x => x.Id);
                table.CheckConstraint("CK_Reservations_Range", "\"EndDate\" > \"StartDate\"");
                table.ForeignKey(
                    name: "FK_Reservations_Providers_ProviderId",
                    column: x => x.ProviderId,
                    principalTable: "Providers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reservations_Users_RenterId",
                    column: x => x.RenterId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reservations_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "VehicleAvailabilities",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                StartDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                EndDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                IsAvailable = table.Column<bool>(type: "INTEGER", nullable: false),
                Notes = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehicleAvailabilities", x => x.Id);
                table.CheckConstraint("CK_VehicleAvailabilities_Range", "\"EndDate\" > \"StartDate\"");
                table.ForeignKey(
                    name: "FK_VehicleAvailabilities_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "VehicleDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                DocumentType = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                DocumentNumber = table.Column<string>(type: "TEXT", maxLength: 50, nullable: true),
                ExpirationDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                FileReference = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                ValidationStatus = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ValidationNotes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehicleDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_VehicleDocuments_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "VehiclePhotos",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                FileReference = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehiclePhotos", x => x.Id);
                table.ForeignKey(
                    name: "FK_VehiclePhotos_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ReservationMessages",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                SenderId = table.Column<int>(type: "INTEGER", nullable: false),
                Body = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                SentAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                ReadAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReservationMessages", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReservationMessages_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ReservationMessages_Users_SenderId",
                    column: x => x.SenderId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                VehicleId = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                AuthorId = table.Column<int>(type: "INTEGER", nullable: false),
                SubjectUserId = table.Column<int>(type: "INTEGER", nullable: true),
                Rating = table.Column<int>(type: "INTEGER", nullable: false),
                Comment = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviews", x => x.Id);
                table.CheckConstraint("CK_Reviews_Rating", "\"Rating\" BETWEEN 1 AND 5");
                table.ForeignKey(
                    name: "FK_Reviews_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Users_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Users_SubjectUserId",
                    column: x => x.SubjectUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Vehicles_VehicleId",
                    column: x => x.VehicleId,
                    principalTable: "Vehicles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "SecurityDeposits",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                CalculatedAmount = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                HeldAmount = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                RetainedAmount = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                PaymentProviderReference = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                Notes = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                HeldAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                ReleasedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SecurityDeposits", x => x.Id);
                table.ForeignKey(
                    name: "FK_SecurityDeposits_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "VehicleInspections",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                Type = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Mileage = table.Column<int>(type: "INTEGER", nullable: false),
                FuelLevelPercentage = table.Column<int>(type: "INTEGER", nullable: false),
                Observations = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: true),
                InspectedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_VehicleInspections", x => x.Id);
                table.CheckConstraint("CK_VehicleInspections_Fuel", "\"FuelLevelPercentage\" BETWEEN 0 AND 100");
                table.CheckConstraint("CK_VehicleInspections_Mileage", "\"Mileage\" >= 0");
                table.ForeignKey(
                    name: "FK_VehicleInspections_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "DamageClaims",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                ReservationId = table.Column<int>(type: "INTEGER", nullable: false),
                VehicleInspectionId = table.Column<int>(type: "INTEGER", nullable: true),
                Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                ClaimedAmount = table.Column<decimal>(type: "TEXT", precision: 14, scale: 2, nullable: false),
                Status = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                ResolutionNotes = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: true),
                ResolvedAt = table.Column<DateTime>(type: "TEXT", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DamageClaims", x => x.Id);
                table.ForeignKey(
                    name: "FK_DamageClaims_Reservations_ReservationId",
                    column: x => x.ReservationId,
                    principalTable: "Reservations",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_DamageClaims_VehicleInspections_VehicleInspectionId",
                    column: x => x.VehicleInspectionId,
                    principalTable: "VehicleInspections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionEvidences",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                VehicleInspectionId = table.Column<int>(type: "INTEGER", nullable: false),
                FileReference = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                EvidenceType = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 250, nullable: true),
                RegisteredAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionEvidences", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionEvidences_VehicleInspections_VehicleInspectionId",
                    column: x => x.VehicleInspectionId,
                    principalTable: "VehicleInspections",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Companies_CommercialRegistry",
            table: "Companies",
            column: "CommercialRegistry",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Companies_Rnc",
            table: "Companies",
            column: "Rnc",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_DamageClaims_ReservationId_Status",
            table: "DamageClaims",
            columns: new[] { "ReservationId", "Status" });

        migrationBuilder.CreateIndex(
            name: "IX_DamageClaims_VehicleInspectionId",
            table: "DamageClaims",
            column: "VehicleInspectionId");

        migrationBuilder.CreateIndex(
            name: "IX_Favorites_UserId_VehicleId",
            table: "Favorites",
            columns: new[] { "UserId", "VehicleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Favorites_VehicleId",
            table: "Favorites",
            column: "VehicleId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionEvidences_VehicleInspectionId",
            table: "InspectionEvidences",
            column: "VehicleInspectionId");

        migrationBuilder.CreateIndex(
            name: "IX_Notifications_UserId_ReadAt",
            table: "Notifications",
            columns: new[] { "UserId", "ReadAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ProviderMembers_ProviderId",
            table: "ProviderMembers",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_ProviderMembers_UserId",
            table: "ProviderMembers",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Providers_CompanyId",
            table: "Providers",
            column: "CompanyId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Providers_UserId",
            table: "Providers",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_ReservationMessages_ReservationId_SentAt",
            table: "ReservationMessages",
            columns: new[] { "ReservationId", "SentAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ReservationMessages_SenderId",
            table: "ReservationMessages",
            column: "SenderId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_ProviderId",
            table: "Reservations",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_RenterId",
            table: "Reservations",
            column: "RenterId");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_Status",
            table: "Reservations",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Reservations_VehicleId_StartDate_EndDate",
            table: "Reservations",
            columns: new[] { "VehicleId", "StartDate", "EndDate" });

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_AuthorId",
            table: "Reviews",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_ReservationId_Type",
            table: "Reviews",
            columns: new[] { "ReservationId", "Type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_SubjectUserId",
            table: "Reviews",
            column: "SubjectUserId");

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_VehicleId_Type",
            table: "Reviews",
            columns: new[] { "VehicleId", "Type" });

        migrationBuilder.CreateIndex(
            name: "IX_SecurityDeposits_ReservationId",
            table: "SecurityDeposits",
            column: "ReservationId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TermsAcceptances_UserId_AcceptedAt",
            table: "TermsAcceptances",
            columns: new[] { "UserId", "AcceptedAt" });

        migrationBuilder.CreateIndex(
            name: "IX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_IdentificationNumber",
            table: "Users",
            column: "IdentificationNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_Status",
            table: "Users",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_UserTokens_UserId_Purpose",
            table: "UserTokens",
            columns: new[] { "UserId", "Purpose" });

        migrationBuilder.CreateIndex(
            name: "IX_VehicleAvailabilities_VehicleId_StartDate_EndDate",
            table: "VehicleAvailabilities",
            columns: new[] { "VehicleId", "StartDate", "EndDate" });

        migrationBuilder.CreateIndex(
            name: "IX_VehicleDocuments_VehicleId_DocumentType",
            table: "VehicleDocuments",
            columns: new[] { "VehicleId", "DocumentType" });

        migrationBuilder.CreateIndex(
            name: "IX_VehicleInspections_ReservationId_Type",
            table: "VehicleInspections",
            columns: new[] { "ReservationId", "Type" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_VehiclePhotos_VehicleId_SortOrder",
            table: "VehiclePhotos",
            columns: new[] { "VehicleId", "SortOrder" });

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_Brand_Model",
            table: "Vehicles",
            columns: new[] { "Brand", "Model" });

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_LicensePlate",
            table: "Vehicles",
            column: "LicensePlate",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_ProviderId",
            table: "Vehicles",
            column: "ProviderId");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_Status",
            table: "Vehicles",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Vehicles_Status_Province_City",
            table: "Vehicles",
            columns: new[] { "Status", "Province", "City" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DamageClaims");

        migrationBuilder.DropTable(
            name: "Favorites");

        migrationBuilder.DropTable(
            name: "InspectionEvidences");

        migrationBuilder.DropTable(
            name: "Notifications");

        migrationBuilder.DropTable(
            name: "ProviderMembers");

        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.DropTable(
            name: "ReservationMessages");

        migrationBuilder.DropTable(
            name: "Reviews");

        migrationBuilder.DropTable(
            name: "SecurityDeposits");

        migrationBuilder.DropTable(
            name: "TermsAcceptances");

        migrationBuilder.DropTable(
            name: "UserTokens");

        migrationBuilder.DropTable(
            name: "VehicleAvailabilities");

        migrationBuilder.DropTable(
            name: "VehicleDocuments");

        migrationBuilder.DropTable(
            name: "VehiclePhotos");

        migrationBuilder.DropTable(
            name: "VehicleInspections");

        migrationBuilder.DropTable(
            name: "Reservations");

        migrationBuilder.DropTable(
            name: "Vehicles");

        migrationBuilder.DropTable(
            name: "Providers");

        migrationBuilder.DropTable(
            name: "Companies");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
