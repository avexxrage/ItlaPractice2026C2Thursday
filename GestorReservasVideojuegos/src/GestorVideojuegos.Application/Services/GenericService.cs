using AutoMapper;
using GestorVideojuegos.Application.Interfaces;
using GestorVideojuegos.Domain.Common;
using GestorVideojuegos.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GestorVideojuegos.Application.Services;

/// <summary>
/// Implementación base reutilizable del CRUD. Usa Unit of Work + Repository
/// (inyectados por abstracción) y AutoMapper para el mapeo Entidad &lt;-&gt; DTO.
/// Es ABSTRACTA: no se usa directamente, cada servicio concreto la hereda.
/// Las clases hijas solo sobrescriben lo que cambia: qué relaciones incluir
/// (<see cref="ConsultaDetallada"/>) y qué reglas validar (<see cref="ValidarAsync"/>).
/// </summary>
public abstract class GenericService<TEntity, TDto, TCreateDto> : IGenericService<TDto, TCreateDto>
    where TEntity : BaseEntity
{
    protected readonly IUnitOfWork _unitOfWork;
    protected readonly IMapper _mapper;

    protected GenericService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    protected IGenericRepository<TEntity> Repo => _unitOfWork.Repository<TEntity>();

    /// <summary>Consulta con las relaciones necesarias para llenar el DTO (Include).</summary>
    protected virtual IQueryable<TEntity> ConsultaDetallada() => Repo.Query();

    /// <summary>Orden del listado. Por defecto, los más recientes primero.</summary>
    protected virtual IQueryable<TEntity> Ordenar(IQueryable<TEntity> query) => query.OrderByDescending(e => e.Id);

    /// <summary>Reglas de negocio antes de guardar. <paramref name="id"/> es nulo al crear.</summary>
    protected virtual Task ValidarAsync(TCreateDto dto, int? id) => Task.CompletedTask;

    public virtual async Task<IEnumerable<TDto>> GetAllAsync()
    {
        var entities = await Ordenar(ConsultaDetallada().AsNoTracking()).ToListAsync();
        return _mapper.Map<IEnumerable<TDto>>(entities);
    }

    public virtual async Task<TDto?> GetByIdAsync(int id)
    {
        var entity = await ConsultaDetallada().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        return entity is null ? default : _mapper.Map<TDto>(entity);
    }

    public virtual async Task<TDto> CreateAsync(TCreateDto dto)
    {
        await ValidarAsync(dto, null);
        var entity = _mapper.Map<TEntity>(dto!);
        await Repo.AddAsync(entity);
        await _unitOfWork.SaveChangesAsync();
        return (await GetByIdAsync(entity.Id))!;
    }

    public virtual async Task<TDto?> UpdateAsync(int id, TCreateDto dto)
    {
        var entity = await Repo.GetByIdAsync(id);
        if (entity is null) return default;

        await ValidarAsync(dto, id);
        _mapper.Map(dto, entity);
        entity.MarcarModificado();
        Repo.Update(entity);
        await _unitOfWork.SaveChangesAsync();
        return await GetByIdAsync(id);
    }

    public virtual async Task<bool> DeleteAsync(int id)
    {
        var entity = await Repo.GetByIdAsync(id);
        if (entity is null) return false;

        Repo.Remove(entity);
        await _unitOfWork.SaveChangesAsync();
        return true;
    }
}
