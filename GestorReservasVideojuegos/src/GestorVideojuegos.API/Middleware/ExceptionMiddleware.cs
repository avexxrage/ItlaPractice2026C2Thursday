using System.Net;
using System.Text.Json;
using GestorVideojuegos.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.API.Middleware;

/// <summary>
/// Middleware global de manejo de errores: captura las excepciones y devuelve
/// siempre el mismo formato JSON { estado, mensaje, detalle }.
/// - BusinessException     → 400 (regla de negocio)
/// - KeyNotFoundException  → 404
/// - DbUpdateException     → 409 (por ejemplo, borrar algo que tiene registros relacionados)
/// - cualquier otra        → 500
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            var (estado, mensaje, detalle) = ex switch
            {
                BusinessException => (HttpStatusCode.BadRequest, "No se pudo completar la operación.", ex.Message),
                KeyNotFoundException => (HttpStatusCode.NotFound, "Registro no encontrado.", ex.Message),
                DbUpdateException => (HttpStatusCode.Conflict, "Conflicto con datos relacionados.",
                    "No se puede eliminar o modificar este registro porque tiene registros relacionados (reservas, pagos, estaciones...)."),
                _ => (HttpStatusCode.InternalServerError, "Ocurrió un error interno en el servidor.", ex.Message)
            };

            if (estado == HttpStatusCode.InternalServerError)
                _logger.LogError(ex, "Error no controlado: {Mensaje}", ex.Message);
            else
                _logger.LogWarning("{Estado}: {Detalle}", (int)estado, ex.Message);

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = (int)estado;
            var payload = JsonSerializer.Serialize(new { estado = (int)estado, mensaje, detalle });
            await context.Response.WriteAsync(payload);
        }
    }
}
