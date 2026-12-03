using Microsoft.AspNetCore.Mvc;
using VehicleRental.API.Services;
using VehicleRental.Domain.Core;
using VehicleRental.Infrastructure.Exceptions;

namespace VehicleRental.API.Middleware;

/// <summary>
/// Traduce las excepciones a respuestas ProblemDetails con mensajes en español.
/// Los detalles técnicos solo se registran en el log.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // El cliente cerró la conexión.
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var (status, title) = ex switch
            {
                FieldValidationException => (StatusCodes.Status400BadRequest, "Datos inválidos"),
                EntityNotFoundException => (StatusCodes.Status404NotFound, "No encontrado"),
                DomainException => (StatusCodes.Status400BadRequest, "No se pudo completar la operación"),
                UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, "No autorizado"),
                ForbiddenException => (StatusCodes.Status403Forbidden, "Acceso denegado"),
                TermsAcceptanceRequiredException => (StatusCodes.Status428PreconditionRequired, "Términos actualizados"),
                PersistenceException => (StatusCodes.Status409Conflict, "Conflicto con los datos existentes"),
                BadHttpRequestException => (StatusCodes.Status400BadRequest, "Petición inválida"),
                _ => (StatusCodes.Status500InternalServerError, "Error inesperado"),
            };

            if (status >= 500)
            {
                _logger.LogError(ex, "Error no controlado procesando {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                _logger.LogInformation("Petición rechazada ({Status}) en {Path}: {Message}", status, context.Request.Path, ex.Message);
            }

            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = status switch
                {
                    >= 500 => "Ocurrió un error inesperado. Inténtalo de nuevo en unos minutos.",
                    StatusCodes.Status400BadRequest when ex is BadHttpRequestException => "La petición no tiene un formato válido.",
                    _ => ex.Message,
                },
                Instance = context.Request.Path,
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;
            if (ex is FieldValidationException validation)
            {
                problem.Extensions["errors"] = validation.Errors;
            }

            if (ex is TermsAcceptanceRequiredException)
            {
                problem.Extensions["code"] = "terms_outdated";
            }

            context.Response.Clear();
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
        }
    }
}
