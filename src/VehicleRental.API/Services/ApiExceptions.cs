namespace VehicleRental.API.Services;

/// <summary>403: el usuario no tiene permiso sobre el recurso.</summary>
public sealed class ForbiddenException(string message) : Exception(message);

/// <summary>400 con errores por campo (camelCase) para mostrarlos junto a cada campo del formulario.</summary>
public sealed class FieldValidationException : Exception
{
    public FieldValidationException(string field, string message)
        : base(message)
        => Errors = new Dictionary<string, string[]> { [field] = [message] };

    public IDictionary<string, string[]> Errors { get; }
}

/// <summary>428: hay una versión nueva de los términos que el usuario debe aceptar.</summary>
public sealed class TermsAcceptanceRequiredException()
    : Exception("Debes aceptar la versión actual de los Términos y Condiciones y de la Política de Privacidad para continuar.");
