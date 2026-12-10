namespace GestorVideojuegos.Application.Common;

/// <summary>
/// Error de regla de negocio (por ejemplo, una reserva que choca con otra).
/// El middleware de la API la convierte en una respuesta 400 con un mensaje claro.
/// </summary>
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}
