namespace VehicleRental.Infrastructure.Interfaces;

/// <summary>
/// Almacenamiento de archivos subidos. Las claves son generadas por el sistema (nunca por el cliente).
/// </summary>
public interface IFileStorage
{
    /// <param name="folder">Carpeta lógica: vehicles, users, inspections o documents.</param>
    /// <param name="extension">Extensión sin punto (jpg, png, webp o pdf).</param>
    Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default);

    Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, CancellationToken cancellationToken = default);

    bool IsValidKey(string key);
}
