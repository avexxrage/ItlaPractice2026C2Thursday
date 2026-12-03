using VehicleRental.Domain.Core;
using VehicleRental.Domain.Core.Enums;

namespace VehicleRental.Domain.Entities;

/// <summary>
/// Persona registrada en la plataforma. Puede actuar como arrendatario y, si tiene un
/// <see cref="Entities.Provider"/> asociado, también como propietario particular.
/// </summary>
public sealed class User : Person
{
    private readonly List<Reservation> _reservations = new();

    private User()
    {
    }

    public User(string firstName, string lastName, string email, string phoneNumber, string identificationNumber)
    {
        SetName(firstName, lastName);
        SetContact(email, phoneNumber);
        SetIdentification(identificationNumber);
        Status = UserStatus.PendingVerification;
        RenterVerificationStatus = VerificationStatus.Pending;
        RegisteredAt = DateTime.UtcNow;
    }

    public const int PasswordHashMaxLength = 100;
    public const int DriverLicenseMaxLength = 30;
    public const int FileReferenceMaxLength = 500;
    public const int VerificationNotesMaxLength = 500;
    public const int MinimumAge = 18;

    public UserStatus Status { get; private set; }

    public UserRole Role { get; private set; } = UserRole.Customer;

    /// <summary>Hash BCrypt de la contraseña. Nunca se guarda la contraseña en texto plano.</summary>
    public string PasswordHash { get; private set; } = string.Empty;

    public bool EmailConfirmed { get; private set; }

    public DateOnly? DateOfBirth { get; private set; }

    public string? DriverLicenseNumber { get; private set; }

    public DateOnly? DriverLicenseExpiration { get; private set; }

    /// <summary>Referencia privada a la foto del documento de identidad.</summary>
    public string? IdentityDocumentFile { get; private set; }

    /// <summary>Referencia privada a la foto de la licencia de conducir.</summary>
    public string? DriverLicenseFile { get; private set; }

    public DateTime? RenterDocumentsSubmittedAt { get; private set; }

    public string? RenterVerificationNotes { get; private set; }

    public DateTime? LastLoginAt { get; private set; }

    public bool IsDeleted { get; private set; }

    /// <summary>Resultado de la verificación exigida para poder alquilar.</summary>
    public VerificationStatus RenterVerificationStatus { get; private set; }

    public DateTime RegisteredAt { get; private set; }

    public Provider? Provider { get; private set; }

    public IReadOnlyCollection<Reservation> Reservations => _reservations;

    public bool CanRent => Status == UserStatus.Active
        && RenterVerificationStatus == VerificationStatus.Verified
        && (DriverLicenseExpiration is null || DriverLicenseExpiration.Value >= DateOnly.FromDateTime(DateTime.UtcNow));

    public bool CanSignIn => !IsDeleted && (Status is UserStatus.Active or UserStatus.PendingVerification);

    /// <summary>Alta desde la app: datos personales, fecha de nacimiento y contraseña ya cifrada.</summary>
    public static User Register(
        string firstName,
        string lastName,
        string email,
        string phoneNumber,
        string identificationNumber,
        DateOnly dateOfBirth,
        string passwordHash,
        DateOnly today)
    {
        var user = new User(firstName, lastName, email, phoneNumber, identificationNumber);
        user.SetDateOfBirth(dateOfBirth, today);
        user.SetPasswordHash(passwordHash);
        return user;
    }

    /// <summary>Crea el administrador inicial (ya activo y con el correo confirmado).</summary>
    public static User CreateAdministrator(string firstName, string lastName, string email, string phoneNumber, string identificationNumber, string passwordHash)
    {
        var user = new User(firstName, lastName, email, phoneNumber, identificationNumber)
        {
            Role = UserRole.Admin,
            EmailConfirmed = true,
            Status = UserStatus.Active,
        };
        user.SetPasswordHash(passwordHash);
        return user;
    }

    public static int AgeOn(DateOnly dateOfBirth, DateOnly today)
    {
        var age = today.Year - dateOfBirth.Year;
        if (dateOfBirth > today.AddYears(-age))
        {
            age--;
        }

        return age;
    }

    public void SetDateOfBirth(DateOnly dateOfBirth, DateOnly today)
    {
        if (dateOfBirth > today)
        {
            throw new DomainException("La fecha de nacimiento no puede ser futura.");
        }

        var age = AgeOn(dateOfBirth, today);
        if (age < MinimumAge)
        {
            throw new DomainException($"Debes tener al menos {MinimumAge} años para crear una cuenta.");
        }

        if (age > 110)
        {
            throw new DomainException("La fecha de nacimiento no es válida.");
        }

        DateOfBirth = dateOfBirth;
    }

    public void SetPasswordHash(string passwordHash)
        => PasswordHash = Guard.NotEmpty(passwordHash, "contraseña", PasswordHashMaxLength);

    /// <summary>Confirma el correo. Una cuenta nueva queda activa al confirmar su correo.</summary>
    public void ConfirmEmail()
    {
        EmailConfirmed = true;
        if (Status == UserStatus.PendingVerification)
        {
            Status = UserStatus.Active;
        }
    }

    public void RegisterLogin() => LastLoginAt = DateTime.UtcNow;

    /// <summary>
    /// El arrendatario envía su licencia y documento de identidad para que un administrador los revise.
    /// </summary>
    public void SubmitRenterDocuments(string driverLicenseNumber, DateOnly driverLicenseExpiration, string identityDocumentFile, string driverLicenseFile, DateOnly today)
    {
        if (Status != UserStatus.Active)
        {
            throw new DomainException("Confirma tu correo antes de enviar tus documentos.");
        }

        if (RenterVerificationStatus == VerificationStatus.Verified)
        {
            throw new DomainException("Tu cuenta ya está verificada para alquilar.");
        }

        if (driverLicenseExpiration < today)
        {
            throw new DomainException("La licencia de conducir está vencida.");
        }

        DriverLicenseNumber = Guard.NotEmpty(driverLicenseNumber, "número de licencia", DriverLicenseMaxLength).ToUpperInvariant();
        DriverLicenseExpiration = driverLicenseExpiration;
        IdentityDocumentFile = Guard.NotEmpty(identityDocumentFile, "documento de identidad", FileReferenceMaxLength);
        DriverLicenseFile = Guard.NotEmpty(driverLicenseFile, "licencia de conducir", FileReferenceMaxLength);
        RenterDocumentsSubmittedAt = DateTime.UtcNow;
        RenterVerificationStatus = VerificationStatus.Pending;
        RenterVerificationNotes = null;
    }

    public void RejectRenterVerification(string reason)
    {
        if (RenterDocumentsSubmittedAt is null)
        {
            throw new DomainException("El usuario no ha enviado documentos.");
        }

        RenterVerificationNotes = Guard.NotEmpty(reason, "motivo del rechazo", VerificationNotesMaxLength);
        RenterVerificationStatus = VerificationStatus.Rejected;
    }

    public void Reactivate()
    {
        if (Status != UserStatus.Suspended)
        {
            throw new DomainException("Solo se puede reactivar un usuario suspendido.");
        }

        Status = UserStatus.Active;
    }

    /// <summary>
    /// Eliminación de la cuenta a petición del usuario: se borran los datos personales y se conserva
    /// solo lo mínimo para mantener el historial de reservas de la otra parte.
    /// </summary>
    public void Anonymize()
    {
        ReplacePersonalData("Usuario", "eliminado", $"eliminado-{Id}@cuenta-eliminada.invalid", "0000000", $"DEL{Id:D10}");
        PasswordHash = "-";
        DateOfBirth = null;
        DriverLicenseNumber = null;
        DriverLicenseExpiration = null;
        IdentityDocumentFile = null;
        DriverLicenseFile = null;
        RenterVerificationNotes = null;
        EmailConfirmed = false;
        IsDeleted = true;
        Status = UserStatus.Inactive;
    }

    public void UpdateProfile(string firstName, string lastName, string email, string phoneNumber)
    {
        SetName(firstName, lastName);
        SetContact(email, phoneNumber);
    }

    public void Activate()
    {
        if (Status == UserStatus.Active)
        {
            throw new DomainException("El usuario ya está activo.");
        }

        Status = UserStatus.Active;
    }

    public void Suspend()
    {
        if (Status != UserStatus.Active)
        {
            throw new DomainException("Solo se puede suspender un usuario activo.");
        }

        Status = UserStatus.Suspended;
    }

    public void Deactivate() => Status = UserStatus.Inactive;

    public void VerifyAsRenter()
    {
        if (Status != UserStatus.Active)
        {
            throw new DomainException("El usuario debe estar activo para verificarlo como arrendatario.");
        }

        RenterVerificationStatus = VerificationStatus.Verified;
        RenterVerificationNotes = null;
    }

    public void RejectRenterVerification() => RenterVerificationStatus = VerificationStatus.Rejected;
}
