using GestorVideojuegos.Domain.Entities;
using GestorVideojuegos.Domain.Enums;

namespace GestorVideojuegos.Infrastructure.Persistence;

/// <summary>
/// Siembra (seed) de datos de ejemplo para poder probar el sistema de inmediato.
/// Las fechas de las reservas se calculan a partir del día en que se crea la base,
/// así siempre hay historial, reservas de hoy y reservas futuras.
/// </summary>
public static class DbInitializer
{
    public static void Seed(ApplicationDbContext context)
    {
        if (context.TiposEstacion.Any()) return; // Ya inicializado

        // ---------------- Horarios (Lunes a domingo)
        TimeSpan H(int h, int m = 0) => new(h, m, 0);
        context.Horarios.AddRange(
            new Horario { DiaSemana = DayOfWeek.Monday, HoraApertura = H(10), HoraCierre = H(22) },
            new Horario { DiaSemana = DayOfWeek.Tuesday, HoraApertura = H(10), HoraCierre = H(22) },
            new Horario { DiaSemana = DayOfWeek.Wednesday, HoraApertura = H(10), HoraCierre = H(22) },
            new Horario { DiaSemana = DayOfWeek.Thursday, HoraApertura = H(10), HoraCierre = H(22) },
            new Horario { DiaSemana = DayOfWeek.Friday, HoraApertura = H(10), HoraCierre = H(23, 30) },
            new Horario { DiaSemana = DayOfWeek.Saturday, HoraApertura = H(9), HoraCierre = H(23, 30) },
            new Horario { DiaSemana = DayOfWeek.Sunday, HoraApertura = H(12), HoraCierre = H(21) });

        // ---------------- Tipos de estación y zonas
        var pc = new TipoEstacion { Nombre = "PC Gamer", Descripcion = "PC de escritorio con monitor de 165 Hz, teclado mecánico y audífonos", PrecioBaseHora = 150 };
        var ps5 = new TipoEstacion { Nombre = "PlayStation 5", Descripcion = "Consola con TV 4K de 55\" y dos controles DualSense", PrecioBaseHora = 125 };
        var xbox = new TipoEstacion { Nombre = "Xbox Series X", Descripcion = "Consola con TV 4K de 55\" y dos controles", PrecioBaseHora = 125 };
        var sw = new TipoEstacion { Nombre = "Nintendo Switch", Descripcion = "Consola en modo TV con cuatro Joy-Con", PrecioBaseHora = 100 };
        var vr = new TipoEstacion { Nombre = "Realidad Virtual", Descripcion = "Visor VR con espacio libre de 3x3 m", PrecioBaseHora = 250 };
        var sim = new TipoEstacion { Nombre = "Simulador de carreras", Descripcion = "Asiento de cabina, volante con force feedback y pedales", PrecioBaseHora = 300 };
        context.TiposEstacion.AddRange(pc, ps5, xbox, sw, vr, sim);

        var principal = new Zona { Nombre = "Sala principal", Descripcion = "Área abierta de PC", Capacidad = 12 };
        var consolas = new Zona { Nombre = "Lounge de consolas", Descripcion = "Sofás frente a pantallas grandes", Capacidad = 8 };
        var vip = new Zona { Nombre = "Zona VIP", Descripcion = "Cabinas privadas con aire independiente", Capacidad = 4 };
        var arena = new Zona { Nombre = "Arena VR y simuladores", Descripcion = "Espacio amplio para juego de pie", Capacidad = 4 };
        context.Zonas.AddRange(principal, consolas, vip, arena);

        // ---------------- Tarifas por franja horaria
        context.Tarifas.AddRange(
            new Tarifa { Nombre = "Hora feliz", TipoEstacion = pc, PrecioHora = 100, HoraInicio = H(10), HoraFin = H(14) },
            new Tarifa { Nombre = "Noche gamer del viernes", TipoEstacion = pc, PrecioHora = 175, HoraInicio = H(19), HoraFin = H(23, 30), DiaSemana = DayOfWeek.Friday },
            new Tarifa { Nombre = "Hora feliz", TipoEstacion = ps5, PrecioHora = 90, HoraInicio = H(10), HoraFin = H(14) },
            new Tarifa { Nombre = "Hora feliz", TipoEstacion = xbox, PrecioHora = 90, HoraInicio = H(10), HoraFin = H(14) },
            new Tarifa { Nombre = "Tarde familiar del domingo", TipoEstacion = sw, PrecioHora = 75, HoraInicio = H(12), HoraFin = H(18), DiaSemana = DayOfWeek.Sunday },
            new Tarifa { Nombre = "Sábado VR", TipoEstacion = vr, PrecioHora = 275, HoraInicio = H(9), HoraFin = H(23, 30), DiaSemana = DayOfWeek.Saturday });

        // ---------------- Estaciones
        Estacion E(string codigo, string nombre, TipoEstacion t, Zona z, string spec, EstadoEstacion estado = EstadoEstacion.Disponible) =>
            new() { Codigo = codigo, Nombre = nombre, TipoEstacion = t, Zona = z, Especificaciones = spec, Estado = estado };

        const string specPc = "Ryzen 7 7800X3D, RTX 4070 Super, 32 GB RAM, monitor 27\" 165 Hz";
        var pc01 = E("PC-01", "PC 1", pc, principal, specPc);
        var pc02 = E("PC-02", "PC 2", pc, principal, specPc);
        var pc03 = E("PC-03", "PC 3", pc, principal, specPc);
        var pc04 = E("PC-04", "PC 4", pc, principal, specPc);
        var pc05 = E("PC-05", "PC 5", pc, principal, specPc, EstadoEstacion.FueraDeServicio);
        var vip1 = E("VIP-01", "Cabina VIP 1", pc, vip, "RTX 4080 Super, monitor 32\" 240 Hz, silla ergonómica");
        var vip2 = E("VIP-02", "Cabina VIP 2", ps5, vip, "PS5 Pro, TV OLED 65\", barra de sonido");
        var ps01 = E("PS5-01", "PlayStation 1", ps5, consolas, "TV 55\" 4K 120 Hz");
        var ps02 = E("PS5-02", "PlayStation 2", ps5, consolas, "TV 55\" 4K 120 Hz");
        var xb01 = E("XBX-01", "Xbox 1", xbox, consolas, "TV 55\" 4K 120 Hz");
        var sw01 = E("NSW-01", "Switch 1", sw, consolas, "TV 50\" y cuatro Joy-Con");
        var vr01 = E("VR-01", "Visor VR 1", vr, arena, "Meta Quest 3 conectado a PC");
        var sim1 = E("SIM-01", "Simulador 1", sim, arena, "Cabina con volante direct drive y triple monitor");
        context.Estaciones.AddRange(pc01, pc02, pc03, pc04, pc05, vip1, vip2, ps01, ps02, xb01, sw01, vr01, sim1);

        // ---------------- Géneros y juegos
        var accion = new GeneroJuego { Nombre = "Acción", Descripcion = "Combate y reflejos" };
        var shooter = new GeneroJuego { Nombre = "Disparos", Descripcion = "Shooters en primera o tercera persona" };
        var deportes = new GeneroJuego { Nombre = "Deportes", Descripcion = "Fútbol, baloncesto y más" };
        var carreras = new GeneroJuego { Nombre = "Carreras", Descripcion = "Conducción arcade y simulación" };
        var pelea = new GeneroJuego { Nombre = "Pelea", Descripcion = "Uno contra uno" };
        var moba = new GeneroJuego { Nombre = "MOBA / Estrategia", Descripcion = "Equipos y estrategia en tiempo real" };
        var familiar = new GeneroJuego { Nombre = "Familiar / Party", Descripcion = "Para jugar en grupo y todas las edades" };
        var vrGen = new GeneroJuego { Nombre = "Realidad virtual", Descripcion = "Experiencias inmersivas" };
        context.GenerosJuego.AddRange(accion, shooter, deportes, carreras, pelea, moba, familiar, vrGen);

        Juego J(string titulo, GeneroJuego g, ClasificacionEdad c, string dev, int anio, int jugadores) =>
            new() { Titulo = titulo, GeneroJuego = g, Clasificacion = c, Desarrolladora = dev, AnioLanzamiento = anio, JugadoresMaximos = jugadores };

        var valorant = J("Valorant", shooter, ClasificacionEdad.Adolescentes, "Riot Games", 2020, 10);
        var cs2 = J("Counter-Strike 2", shooter, ClasificacionEdad.Maduro, "Valve", 2023, 10);
        var lol = J("League of Legends", moba, ClasificacionEdad.Adolescentes, "Riot Games", 2009, 10);
        var fortnite = J("Fortnite", shooter, ClasificacionEdad.Adolescentes, "Epic Games", 2017, 4);
        var minecraft = J("Minecraft", familiar, ClasificacionEdad.Mayores10, "Mojang Studios", 2011, 8);
        var fc = J("EA Sports FC 25", deportes, ClasificacionEdad.Todos, "EA Sports", 2024, 4);
        var nba = J("NBA 2K25", deportes, ClasificacionEdad.Todos, "Visual Concepts", 2024, 4);
        var cod = J("Call of Duty: Black Ops 6", shooter, ClasificacionEdad.Maduro, "Treyarch", 2024, 4);
        var gow = J("God of War Ragnarök", accion, ClasificacionEdad.Maduro, "Santa Monica Studio", 2022, 1);
        var sf6 = J("Street Fighter 6", pelea, ClasificacionEdad.Adolescentes, "Capcom", 2023, 2);
        var mk1 = J("Mortal Kombat 1", pelea, ClasificacionEdad.Maduro, "NetherRealm Studios", 2023, 2);
        var gt7 = J("Gran Turismo 7", carreras, ClasificacionEdad.Todos, "Polyphony Digital", 2022, 2);
        var forza = J("Forza Horizon 5", carreras, ClasificacionEdad.Todos, "Playground Games", 2021, 1);
        var halo = J("Halo Infinite", shooter, ClasificacionEdad.Adolescentes, "343 Industries", 2021, 4);
        var mk8 = J("Mario Kart 8 Deluxe", familiar, ClasificacionEdad.Todos, "Nintendo", 2017, 4);
        var smash = J("Super Smash Bros. Ultimate", pelea, ClasificacionEdad.Mayores10, "Nintendo", 2018, 4);
        var beat = J("Beat Saber", vrGen, ClasificacionEdad.Mayores10, "Beat Games", 2019, 1);
        var alyx = J("Half-Life: Alyx", vrGen, ClasificacionEdad.Maduro, "Valve", 2020, 1);
        var acc = J("Assetto Corsa Competizione", carreras, ClasificacionEdad.Todos, "Kunos Simulazioni", 2019, 1);
        context.Juegos.AddRange(valorant, cs2, lol, fortnite, minecraft, fc, nba, cod, gow, sf6, mk1, gt7, forza, halo, mk8, smash, beat, alyx, acc);

        // ---------------- Juegos instalados por estación
        var instalacion = DateTime.Today.AddMonths(-2);
        void Instalar(Estacion e, params Juego[] juegos)
        {
            foreach (var j in juegos)
                context.EstacionJuegos.Add(new EstacionJuego { Estacion = e, Juego = j, FechaInstalacion = instalacion });
        }
        foreach (var e in new[] { pc01, pc02, pc03, pc04, pc05, vip1 })
            Instalar(e, valorant, cs2, lol, fortnite, minecraft, forza);
        foreach (var e in new[] { ps01, ps02, vip2 })
            Instalar(e, fc, nba, cod, gow, sf6, mk1, gt7, fortnite);
        Instalar(xb01, fc, cod, halo, forza, mk1, minecraft);
        Instalar(sw01, mk8, smash, minecraft, fortnite);
        Instalar(vr01, beat, alyx);
        Instalar(sim1, acc, gt7, forza);

        // ---------------- Membresías y clientes
        var basica = new Membresia { Nombre = "Básica", Descripcion = "Registro gratuito", PorcentajeDescuento = 0 };
        var plata = new Membresia { Nombre = "Plata", Descripcion = "Más de 10 horas al mes", PorcentajeDescuento = 10 };
        var oro = new Membresia { Nombre = "Oro", Descripcion = "Más de 25 horas al mes", PorcentajeDescuento = 20 };
        var estudiante = new Membresia { Nombre = "Estudiante", Descripcion = "Con carnet estudiantil vigente", PorcentajeDescuento = 15 };
        context.Membresias.AddRange(basica, plata, oro, estudiante);

        // Datos ficticios: cédulas con prefijo 000 y correos de ejemplo.
        Cliente C(string nombres, string apellidos, int n, int edad, Membresia? m, string tel) => new()
        {
            Nombres = nombres,
            Apellidos = apellidos,
            Cedula = $"000-{n:0000000}-{n % 10}",
            FechaNacimiento = DateTime.Today.AddYears(-edad).AddDays(-n * 23),
            Membresia = m,
            Telefono = tel,
            Email = $"{nombres.ToLowerInvariant()}.{apellidos.Split(' ')[0].ToLowerInvariant()}@ejemplo.com"
                .Replace('á', 'a').Replace('é', 'e').Replace('í', 'i').Replace('ó', 'o').Replace('ú', 'u').Replace('ñ', 'n')
        };
        var c1 = C("Carlos", "Peña Rosario", 1, 22, oro, "809-555-0101");
        var c2 = C("María", "Santos Díaz", 2, 19, estudiante, "829-555-0102");
        var c3 = C("José", "Fernández Cruz", 3, 27, plata, "849-555-0103");
        var c4 = C("Ana", "Rodríguez Gil", 4, 31, basica, "809-555-0104");
        var c5 = C("Luis", "Martínez Polanco", 5, 12, basica, "829-555-0105"); // menor: no puede reservar juegos para mayores de 13/17
        var c6 = C("Valeria", "Núñez Taveras", 6, 24, plata, "809-555-0106");
        var c7 = C("Miguel", "Batista Reyes", 7, 16, estudiante, "849-555-0107");
        var c8 = C("Paola", "Jiménez Ureña", 8, 35, oro, "809-555-0108");
        var c9 = C("Kevin", "Almonte Sosa", 9, 20, null, "829-555-0109");
        var c10 = C("Gabriela", "Castillo Mejía", 10, 28, basica, "809-555-0110");
        c10.Activo = false;
        context.Clientes.AddRange(c1, c2, c3, c4, c5, c6, c7, c8, c9, c10);

        context.SaveChanges();

        // ---------------- Reservas y pagos (fechas relativas a hoy)
        var tarifas = context.Tarifas.ToList();
        var horarios = context.Horarios.ToDictionary(h => h.DiaSemana);

        Reserva R(Cliente c, Estacion e, Juego? j, int dias, int hora, double horas, EstadoReserva estado, string? notas = null)
        {
            var dia = DateTime.Today.AddDays(dias);
            var h = horarios[dia.DayOfWeek];
            var inicioHora = Math.Max(hora, h.HoraApertura.Hours);
            var inicio = dia.AddHours(inicioHora);
            var fin = inicio.AddHours(horas);
            if (fin > dia + h.HoraCierre) { fin = dia + h.HoraCierre; inicio = fin.AddHours(-horas); }

            var tarifa = tarifas
                .Where(t => t.Activa && t.TipoEstacionId == e.TipoEstacionId)
                .Where(t => t.DiaSemana == null || t.DiaSemana == inicio.DayOfWeek)
                .Where(t => t.HoraInicio <= inicio.TimeOfDay && inicio.TimeOfDay < t.HoraFin)
                .OrderByDescending(t => t.DiaSemana.HasValue).ThenBy(t => t.PrecioHora)
                .FirstOrDefault();
            var precio = tarifa?.PrecioHora ?? e.TipoEstacion!.PrecioBaseHora;
            var cant = Math.Round((decimal)horas, 2);
            var subtotal = cant * precio;
            var descuento = Math.Round(subtotal * (c.Membresia?.PorcentajeDescuento ?? 0) / 100m, 2);

            return new Reserva
            {
                Cliente = c, Estacion = e, Juego = j, FechaInicio = inicio, FechaFin = fin, Estado = estado, Notas = notas,
                HorasReservadas = cant, PrecioHora = precio, Subtotal = subtotal, Descuento = descuento, Total = subtotal - descuento,
                FechaCreacion = inicio.AddDays(-1).ToUniversalTime()
            };
        }

        var historial = new List<Reserva>
        {
            R(c1, pc01, valorant, -12, 16, 3, EstadoReserva.Finalizada),
            R(c2, ps01, fc, -11, 15, 2, EstadoReserva.Finalizada),
            R(c3, pc02, cs2, -10, 18, 2, EstadoReserva.Finalizada),
            R(c8, vip1, lol, -9, 17, 4, EstadoReserva.Finalizada, "Torneo interno"),
            R(c6, sw01, mk8, -8, 15, 2, EstadoReserva.Finalizada),
            R(c1, sim1, acc, -7, 16, 1.5, EstadoReserva.Finalizada),
            R(c4, vr01, beat, -6, 14, 1, EstadoReserva.Finalizada),
            R(c9, ps02, cod, -5, 18, 2, EstadoReserva.Finalizada),
            R(c7, xb01, halo, -4, 16, 2, EstadoReserva.Finalizada),
            R(c3, pc03, valorant, -3, 19, 2, EstadoReserva.Finalizada),
            R(c5, sw01, smash, -3, 15, 1, EstadoReserva.Finalizada),
            R(c2, pc04, minecraft, -2, 16, 2, EstadoReserva.Cancelada, "Canceló por lluvia"),
            R(c8, vip2, gow, -2, 17, 3, EstadoReserva.Finalizada),
            R(c9, pc01, fortnite, -1, 18, 2, EstadoReserva.NoAsistio),
            R(c6, ps01, sf6, -1, 16, 2, EstadoReserva.Finalizada),
        };
        var futuras = new List<Reserva>
        {
            R(c1, pc02, valorant, 1, 17, 3, EstadoReserva.Confirmada),
            R(c2, ps02, fc, 1, 15, 2, EstadoReserva.Pendiente),
            R(c8, vip1, cs2, 1, 19, 3, EstadoReserva.Confirmada, "Pidió audífonos extra"),
            R(c4, vr01, beat, 2, 16, 1, EstadoReserva.Pendiente),
            R(c3, sim1, gt7, 2, 18, 2, EstadoReserva.Confirmada),
            R(c6, sw01, mk8, 3, 15, 2, EstadoReserva.Pendiente, "Cumpleaños, vienen 4 personas"),
            R(c7, xb01, forza, 3, 16, 2, EstadoReserva.Pendiente),
        };
        context.Reservas.AddRange(historial);
        context.Reservas.AddRange(futuras);

        // Pagos: las finalizadas quedan saldadas; algunas futuras con abono.
        var metodos = new[] { MetodoPago.Efectivo, MetodoPago.Tarjeta, MetodoPago.Transferencia };
        var i = 0;
        foreach (var r in historial.Where(r => r.Estado == EstadoReserva.Finalizada))
        {
            var metodo = metodos[i++ % metodos.Length];
            context.Pagos.Add(new Pago
            {
                Reserva = r, Monto = r.Total, Metodo = metodo, FechaPago = r.FechaFin,
                Referencia = metodo == MetodoPago.Efectivo ? null : $"REF-{1000 + i}"
            });
        }
        context.Pagos.Add(new Pago { Reserva = futuras[0], Monto = 200, Metodo = MetodoPago.Transferencia, FechaPago = DateTime.Today.AddHours(-2), Referencia = "REF-2001" });
        context.Pagos.Add(new Pago { Reserva = futuras[2], Monto = futuras[2].Total, Metodo = MetodoPago.Tarjeta, FechaPago = DateTime.Today.AddHours(-1), Referencia = "REF-2002" });

        // ---------------- Mantenimientos
        context.Mantenimientos.AddRange(
            new Mantenimiento { Estacion = pc05, FechaInicio = DateTime.Today.AddDays(-1).AddHours(10), FechaFin = DateTime.Today.AddDays(4).AddHours(18), Motivo = "Fuente de poder dañada, esperando repuesto" },
            new Mantenimiento { Estacion = vr01, FechaInicio = DateTime.Today.AddDays(-15).AddHours(9), FechaFin = DateTime.Today.AddDays(-15).AddHours(12), Motivo = "Limpieza y cambio de almohadillas del visor", Completado = true },
            new Mantenimiento { Estacion = ps01, FechaInicio = DateTime.Today.AddDays(5).AddHours(9), FechaFin = DateTime.Today.AddDays(5).AddHours(12), Motivo = "Actualización de firmware y limpieza de ventiladores" });

        context.SaveChanges();
    }
}
