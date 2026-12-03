namespace VehicleRental.Infrastructure.Storage;

public sealed class FileStorageSettings
{
    public const string SectionName = "FileStorage";

    /// <summary>Carpeta raíz de los archivos. Relativa al directorio de la aplicación si no es absoluta.</summary>
    public string RootPath { get; set; } = "App_Data/files";
}
