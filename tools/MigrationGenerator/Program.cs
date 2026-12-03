using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Design.Internal;
using Microsoft.EntityFrameworkCore.Migrations.Design;
using Microsoft.Extensions.DependencyInjection;
using VehicleRental.Infrastructure.Context;

// Genera una migración de EF Core sin usar la línea de comandos (equivale a "dotnet ef migrations add").
var log = new List<string>();
void Log(string message) { Console.WriteLine(message); log.Add(message); }

var dir = new DirectoryInfo(AppContext.BaseDirectory);
string? root = null;
while (dir is not null)
{
    if (Directory.Exists(Path.Combine(dir.FullName, "src", "VehicleRental.Infrastructure")))
    {
        root = dir.FullName;
        break;
    }

    dir = dir.Parent;
}

var resultFile = Path.Combine(root ?? AppContext.BaseDirectory, "migracion-resultado.txt");
try
{
    if (root is null)
    {
        throw new DirectoryNotFoundException("No se encontró src/VehicleRental.Infrastructure.");
    }

    var projectDir = Path.Combine(root, "src", "VehicleRental.Infrastructure");
    var outputDir = Path.Combine(projectDir, "Migrations");
    var name = args.Length > 0 ? args[0] : "InitialCreate";

    if (Directory.Exists(outputDir) && Directory.EnumerateFiles(outputDir, $"*_{name}.cs").Any())
    {
        Log($"La migración {name} ya existe. No se hizo nada.");
    }
    else
    {
        var assembly = typeof(VehicleRentalContext).Assembly;
        var reporter = new OperationReporter(new OperationReportHandler(m => Log("ERROR: " + m), m => Log("AVISO: " + m), m => Log(m), _ => { }));
        using var context = new DesignTimeContextFactory().CreateDbContext([]);
        var services = new DesignTimeServicesBuilder(assembly, assembly, reporter, []).Build(context);
        var scaffolder = services.GetRequiredService<IMigrationsScaffolder>();
        var migration = scaffolder.ScaffoldMigration(name, "VehicleRental.Infrastructure", "Migrations", "C#");
        var files = scaffolder.Save(projectDir, migration, outputDir);
        Log("OK");
        Log(files.MigrationFile);
        Log(files.SnapshotFile);
    }
}
catch (Exception ex)
{
    Log("FALLO: " + ex);
}

File.WriteAllLines(resultFile, log);
