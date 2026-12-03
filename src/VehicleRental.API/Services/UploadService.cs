using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.API.Services;

/// <summary>
/// Valida y guarda archivos subidos. El tipo se comprueba por el contenido (firma del archivo),
/// no por el nombre ni por lo que declara el cliente.
/// </summary>
public sealed class UploadService
{
    public const long MaxImageBytes = 8 * 1024 * 1024;
    public const long MaxDocumentBytes = 10 * 1024 * 1024;

    private readonly IFileStorage _storage;

    public UploadService(IFileStorage storage) => _storage = storage;

    public Task<string> SaveImageAsync(IFormFile? file, string folder, string field, CancellationToken cancellationToken)
        => SaveAsync(file, folder, field, allowPdf: false, cancellationToken);

    public Task<string> SaveDocumentAsync(IFormFile? file, string folder, string field, CancellationToken cancellationToken)
        => SaveAsync(file, folder, field, allowPdf: true, cancellationToken);

    public Task DeleteQuietlyAsync(string? key, CancellationToken cancellationToken)
        => string.IsNullOrEmpty(key) ? Task.CompletedTask : _storage.DeleteAsync(key, cancellationToken);

    public static string ContentTypeFor(string key) => Path.GetExtension(key).ToLowerInvariant() switch
    {
        ".jpg" => "image/jpeg",
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        _ => "application/octet-stream",
    };

    private async Task<string> SaveAsync(IFormFile? file, string folder, string field, bool allowPdf, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new FieldValidationException(field, "Selecciona un archivo.");
        }

        var max = allowPdf ? MaxDocumentBytes : MaxImageBytes;
        if (file.Length > max)
        {
            throw new FieldValidationException(field, $"El archivo no puede superar {max / (1024 * 1024)} MB.");
        }

        await using var stream = file.OpenReadStream();
        var header = new byte[12];
        var read = await stream.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, cancellationToken);
        var extension = Detect(header.AsSpan(0, read), allowPdf)
            ?? throw new FieldValidationException(field, allowPdf
                ? "Formato no permitido. Usa una foto (JPG, PNG o WEBP) o un PDF."
                : "Formato no permitido. Usa una foto JPG, PNG o WEBP.");

        stream.Position = 0;
        return await _storage.SaveAsync(stream, folder, extension, cancellationToken);
    }

    private static string? Detect(ReadOnlySpan<byte> h, bool allowPdf)
    {
        if (h.Length >= 3 && h[0] == 0xFF && h[1] == 0xD8 && h[2] == 0xFF)
        {
            return "jpg";
        }

        if (h.Length >= 8 && h[0] == 0x89 && h[1] == 0x50 && h[2] == 0x4E && h[3] == 0x47 && h[4] == 0x0D && h[5] == 0x0A && h[6] == 0x1A && h[7] == 0x0A)
        {
            return "png";
        }

        if (h.Length >= 12 && h[0] == 'R' && h[1] == 'I' && h[2] == 'F' && h[3] == 'F' && h[8] == 'W' && h[9] == 'E' && h[10] == 'B' && h[11] == 'P')
        {
            return "webp";
        }

        if (allowPdf && h.Length >= 4 && h[0] == '%' && h[1] == 'P' && h[2] == 'D' && h[3] == 'F')
        {
            return "pdf";
        }

        return null;
    }
}
