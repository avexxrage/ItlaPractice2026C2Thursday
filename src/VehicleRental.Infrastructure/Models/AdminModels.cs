using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Infrastructure.Models;

public sealed record AdminStatsModel(
    int Users,
    int PendingRenterVerifications,
    int PendingProviders,
    int PendingCompanies,
    int PendingVehicleDocuments,
    int PublishedVehicles,
    int ActiveReservations,
    int PendingReservations,
    int OpenDamageClaims);

/// <summary>Usuario en revisión: incluye referencias privadas a sus documentos (solo para administradores).</summary>
public sealed record RenterVerificationModel(
    int UserId,
    string FullName,
    string Email,
    string PhoneNumber,
    string IdentificationNumber,
    DateOnly? DateOfBirth,
    string? DriverLicenseNumber,
    DateOnly? DriverLicenseExpiration,
    string? IdentityDocumentFile,
    string? DriverLicenseFile,
    DateTime? SubmittedAt,
    VerificationStatus Status,
    string? Notes);

public sealed record AdminUserModel(
    int Id,
    string FullName,
    string Email,
    string PhoneNumber,
    UserRole Role,
    UserStatus Status,
    bool EmailConfirmed,
    VerificationStatus RenterVerificationStatus,
    int? ProviderId,
    DateTime RegisteredAt,
    DateTime? LastLoginAt);

public sealed record PendingDocumentModel(
    int Id,
    int VehicleId,
    string VehicleTitle,
    DocumentType DocumentType,
    string? DocumentNumber,
    DateTime ExpirationDate,
    string? FileReference,
    VerificationStatus ValidationStatus);

public sealed record OpenClaimModel(
    int Id,
    int ReservationId,
    string VehicleTitle,
    string RenterName,
    string Description,
    decimal ClaimedAmount,
    DamageClaimStatus Status,
    int? VehicleInspectionId,
    int EvidenceCount,
    DateTime CreatedAt);
