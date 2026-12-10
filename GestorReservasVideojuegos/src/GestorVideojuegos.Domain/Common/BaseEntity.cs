namespace GestorVideojuegos.Domain.Common;

/// <summary>
/// Clase base ABSTRACTA de todas las entidades. No se puede instanciar sola:
/// centraliza el Id y las columnas de auditoría (herencia) y obliga a cada
/// entidad derivada a implementar <see cref="ObtenerDescripcion"/> (método abstracto).
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaModificacion { get; set; }

    /// <summary>Constructor protegido: solo lo usan las clases derivadas.</summary>
    protected BaseEntity()
    {
        FechaCreacion = DateTime.UtcNow;
    }

    /// <summary>Texto corto que identifica el registro (lo define cada entidad).</summary>
    public abstract string ObtenerDescripcion();

    /// <summary>Marca el registro como modificado ahora.</summary>
    public void MarcarModificado() => FechaModificacion = DateTime.UtcNow;

    public override string ToString() => $"{GetType().Name} #{Id}: {ObtenerDescripcion()}";
}
