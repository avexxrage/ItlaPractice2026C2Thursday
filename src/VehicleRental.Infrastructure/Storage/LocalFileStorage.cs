using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using VehicleRental.Infrastructure.Interfaces;

namespace VehicleRental.Infrastructure.Storage;

/// <summary>
/// Guarda los archivos en disco con nombres aleatorios. Las claves se validan con una expresión
/// estricta para impedir rutas fuera de la carpeta raíz.
/// </summary>
public sealed partial class LocalFileStorage : IFileStorage
{
    private static readonly HashSet<string> Folders = ["vehicles", "users", "inspections", "documents"];
    private static readonly HashSet<string> Extensions = ["jpg", "png", "webp", "pdf"];

    private readonly string _root;

    public LocalFileStorage(IOptions<FileStorageSettings> options)
    {
        var configured = options.Value.RootPath;
        _root = Path.GetFullPath(Path.IsPathRooted(configured) ? configured : Path.Combine(AppContext.BaseDirectory, configured));
        Directory.CreateDirectory(_root);
    }

    public async Task<string> SaveAsync(Stream content, string folder, string extension, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (!Folders.Contains(folder) || !Extensions.Contains(extension))
        {
            throw new ArgumentException("Carpeta o extensión no permitida.");
        }

        var key = $"{folder}/{Guid.NewGuid():N}.{extension}";
        var path = ResolvePath(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await content.CopyToAsync(file, cancellationToken);
        return key;
    }

    public Task<Stream?> OpenReadAsync(string key, CancellationToken cancellationToken = default)
    {
        if (!IsValidKey(key))
        {
            return Task.FromResult<Stream?>(null);
        }

        var path = ResolvePath(key);
        Stream? stream = File.Exists(path)
            ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true)
            : null;
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        if (IsValidKey(key))
        {
            var path = ResolvePath(key);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        return Task.CompletedTask;
    }

    public bool IsValidKey(string key) => !string.IsNullOrEmpty(key) && KeyPattern().IsMatch(key);

    private string ResolvePath(string key)
    {
        var path = Path.GetFullPath(Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar)));
        if (!path.StartsWith(_root, StringComparison.Ordinal))
        {
            throw new UnauthorizedAccessException("Ruta de archivo no permitida.");
        }

        return path;
    }

    [GeneratedRegex("^(vehicles|users|inspections|documents)/[0-9a-f]{32}\\.(jpg|png|webp|pdf)$")]
    private static partial Regex KeyPattern();
}
