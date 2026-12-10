# Gestor de Reservas para Centro de Videojuegos

Sistema para controlar las **estaciones** de un centro de videojuegos, los **clientes** y el **tiempo reservado**.
Backend en **.NET 8 con arquitectura N-Capas** y frontend en **Angular** con un CRUD por entidad.

## Arquitectura

```
src/
├── GestorVideojuegos.Domain          → Entidades, enums e interfaces (IGenericRepository, IUnitOfWork)
├── GestorVideojuegos.Application     → DTOs, servicios con las reglas de negocio, AutoMapper
├── GestorVideojuegos.Infrastructure  → EF Core + SQLite, Fluent API, repositorios, datos de ejemplo
└── GestorVideojuegos.API             → Controladores REST, middleware de errores, Swagger
frontend-angular/                     → Interfaz web (Angular, componentes standalone)
```

Patrones usados: **Repository genérico**, **Unit of Work**, **servicio genérico** (`GenericService`) heredado por
cada servicio, **controlador genérico** (`GenericController`) heredado por cada controlador, **DTOs** con validación
(DataAnnotations), **inyección de dependencias** por capa y **middleware** global de errores.
En el frontend, cada página hereda de `CrudPage`, que tiene la lógica común de listar, crear, editar y eliminar.

## Base de datos (13 tablas)

| Tabla | Para qué sirve |
|---|---|
| **TiposEstacion** | PC Gamer, PlayStation 5, Xbox, Switch, VR, simulador; precio base por hora |
| **Zonas** | Áreas físicas del centro y su capacidad |
| **Estaciones** | Puestos que se reservan (código único, tipo, zona, estado) |
| **Tarifas** | Precios por franja horaria y día (ej. "Hora feliz" de 10:00 a 14:00) |
| **Horarios** | Hora de apertura y cierre de cada día de la semana |
| **GenerosJuego** | Categorías del catálogo |
| **Juegos** | Títulos con clasificación por edad (E, E10+, T, M) |
| **EstacionJuegos** | Qué juegos están instalados en cada estación (muchos a muchos) |
| **Membresias** | Niveles de cliente con porcentaje de descuento |
| **Clientes** | Datos del cliente, cédula única y fecha de nacimiento |
| **Reservas** | Cliente + estación + juego + inicio/fin + precio calculado + estado |
| **Pagos** | Cobros (abonos o pago completo) de cada reserva |
| **Mantenimientos** | Periodos en que una estación no se puede reservar |

Las clases principales que pide el proyecto son **Estacion**, **Cliente**, **Reserva** y **Juego**;
las demás guardan los **horarios**, las **tarifas** y la **disponibilidad**.

## Reglas de negocio

Al crear o editar una reserva, el sistema comprueba que:

- la hora de fin sea posterior al inicio, con una duración de 30 minutos a 12 horas y no en el pasado;
- quede dentro del **horario** del centro ese día;
- la estación no esté en mantenimiento ni fuera de servicio;
- **no choque** con otra reserva activa de la misma estación, ni con un mantenimiento programado;
- el cliente esté activo y no tenga otra reserva a la misma hora;
- el juego elegido esté **instalado** en esa estación y el cliente tenga la **edad mínima** de su clasificación.

El precio se calcula solo: se busca la **tarifa** del tipo de estación para ese día y hora (la de un día concreto
gana a la de todos los días); si no hay, se usa el precio base. Luego se aplica el **descuento de la membresía**.

Estados de una reserva: `Pendiente → Confirmada → EnCurso → Finalizada`, o `Cancelada` / `NoAsistio`.
Al **iniciar** una sesión la estación pasa a *Ocupada*; al **finalizarla** vuelve a *Disponible*.
Un mantenimiento abierto pone la estación en *Mantenimiento* y al completarlo se libera.

Errores: las reglas de negocio responden **400**, un registro inexistente **404** y borrar algo con registros
relacionados **409**, siempre con el formato `{ estado, mensaje, detalle }`.

## Endpoints

Cada entidad tiene su CRUD: `GET /api/{recurso}`, `GET /api/{recurso}/{id}`, `POST`, `PUT /{id}`, `DELETE /{id}`.
Recursos: `tiposestacion`, `zonas`, `estaciones`, `tarifas`, `horarios`, `generosjuego`, `juegos`,
`estacionjuegos`, `membresias`, `clientes`, `reservas`, `pagos`, `mantenimientos`.

Además:

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/estaciones/disponibles?inicio=&fin=&tipoEstacionId=` | Estaciones libres en un rango |
| GET | `/api/reservas/cotizar?estacionId=&inicio=&fin=&clienteId=` | Precio y disponibilidad sin guardar |
| GET | `/api/reservas/agenda?fecha=` | Reservas de un día |
| POST | `/api/reservas/{id}/confirmar` · `iniciar` · `finalizar` · `cancelar` · `no-asistio` | Cambios de estado |
| GET | `/api/dashboard` | Resumen para la pantalla de inicio |

## Cómo ejecutarlo

Requisitos: **.NET SDK 8 o superior** y **Node.js 20 o superior**.

Forma rápida en Windows: doble clic en **`ejecutar.cmd`**. Abre la API y el frontend en dos ventanas.

Manual:

```bash
# 1) API  (http://localhost:5260/swagger)
cd src
dotnet run --project GestorVideojuegos.API --launch-profile http

# 2) Frontend (http://localhost:4200)
cd frontend-angular
npm install
npm start
```

La primera vez se crea `gestor_videojuegos.db` con datos de ejemplo (13 estaciones, 19 juegos, 10 clientes,
reservas pasadas y futuras). Para empezar de cero, borra ese archivo y vuelve a ejecutar la API.
