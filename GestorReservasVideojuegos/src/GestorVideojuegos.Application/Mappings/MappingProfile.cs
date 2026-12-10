using AutoMapper;
using GestorVideojuegos.Application.DTOs;
using GestorVideojuegos.Domain.Entities;

namespace GestorVideojuegos.Application.Mappings;

/// <summary>
/// Perfil de AutoMapper: define cómo se convierten las entidades en DTOs
/// (incluyendo nombres de las relaciones) y los DTOs de creación en entidades.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<TipoEstacion, TipoEstacionDto>();
        CreateMap<TipoEstacionCreateDto, TipoEstacion>();

        CreateMap<Zona, ZonaDto>();
        CreateMap<ZonaCreateDto, Zona>();

        CreateMap<Estacion, EstacionDto>()
            .ForMember(d => d.TipoEstacionNombre, o => o.MapFrom(s => s.TipoEstacion != null ? s.TipoEstacion.Nombre : null))
            .ForMember(d => d.PrecioBaseHora, o => o.MapFrom(s => s.TipoEstacion != null ? s.TipoEstacion.PrecioBaseHora : 0))
            .ForMember(d => d.ZonaNombre, o => o.MapFrom(s => s.Zona != null ? s.Zona.Nombre : null))
            .ForMember(d => d.CantidadJuegos, o => o.MapFrom(s => s.Juegos.Count));
        CreateMap<EstacionCreateDto, Estacion>();

        CreateMap<Tarifa, TarifaDto>()
            .ForMember(d => d.TipoEstacionNombre, o => o.MapFrom(s => s.TipoEstacion != null ? s.TipoEstacion.Nombre : null));
        CreateMap<TarifaCreateDto, Tarifa>();

        CreateMap<Horario, HorarioDto>();
        CreateMap<HorarioCreateDto, Horario>();

        CreateMap<GeneroJuego, GeneroJuegoDto>();
        CreateMap<GeneroJuegoCreateDto, GeneroJuego>();

        CreateMap<Juego, JuegoDto>()
            .ForMember(d => d.GeneroJuegoNombre, o => o.MapFrom(s => s.GeneroJuego != null ? s.GeneroJuego.Nombre : null));
        CreateMap<JuegoCreateDto, Juego>();

        CreateMap<EstacionJuego, EstacionJuegoDto>()
            .ForMember(d => d.EstacionCodigo, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Codigo : null))
            .ForMember(d => d.EstacionNombre, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Nombre : null))
            .ForMember(d => d.JuegoTitulo, o => o.MapFrom(s => s.Juego != null ? s.Juego.Titulo : null));
        CreateMap<EstacionJuegoCreateDto, EstacionJuego>();

        CreateMap<Membresia, MembresiaDto>();
        CreateMap<MembresiaCreateDto, Membresia>();

        CreateMap<Cliente, ClienteDto>()
            .ForMember(d => d.MembresiaNombre, o => o.MapFrom(s => s.Membresia != null ? s.Membresia.Nombre : null))
            .ForMember(d => d.PorcentajeDescuento, o => o.MapFrom(s => s.Membresia != null ? s.Membresia.PorcentajeDescuento : 0));
        CreateMap<ClienteCreateDto, Cliente>();

        CreateMap<Reserva, ReservaDto>()
            .ForMember(d => d.ClienteNombre, o => o.MapFrom(s => s.Cliente != null ? s.Cliente.Nombres + " " + s.Cliente.Apellidos : null))
            .ForMember(d => d.EstacionCodigo, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Codigo : null))
            .ForMember(d => d.EstacionNombre, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Nombre : null))
            .ForMember(d => d.JuegoTitulo, o => o.MapFrom(s => s.Juego != null ? s.Juego.Titulo : null))
            .ForMember(d => d.TotalPagado, o => o.MapFrom(s => s.Pagos.Sum(p => p.Monto)));
        CreateMap<ReservaCreateDto, Reserva>();

        CreateMap<Pago, PagoDto>()
            .ForMember(d => d.ClienteNombre, o => o.MapFrom(s => s.Reserva != null && s.Reserva.Cliente != null ? s.Reserva.Cliente.Nombres + " " + s.Reserva.Cliente.Apellidos : null))
            .ForMember(d => d.EstacionCodigo, o => o.MapFrom(s => s.Reserva != null && s.Reserva.Estacion != null ? s.Reserva.Estacion.Codigo : null));
        CreateMap<PagoCreateDto, Pago>();

        CreateMap<Mantenimiento, MantenimientoDto>()
            .ForMember(d => d.EstacionCodigo, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Codigo : null))
            .ForMember(d => d.EstacionNombre, o => o.MapFrom(s => s.Estacion != null ? s.Estacion.Nombre : null));
        CreateMap<MantenimientoCreateDto, Mantenimiento>();
    }
}
