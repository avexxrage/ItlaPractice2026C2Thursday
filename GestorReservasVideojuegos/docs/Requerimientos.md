# Documento de requerimientos base
## Gestor de Reservas para Centro de Videojuegos

**Estudiante:** Dylan Hidalgo

### 1. Idea del proyecto

Un centro de videojuegos alquila por tiempo sus estaciones de juego (PC gamer, PlayStation 5, Xbox, Nintendo Switch,
realidad virtual y simulador de carreras). Hoy las reservas se anotan a mano, lo que provoca choques de horario,
cobros inconsistentes y estaciones dañadas que se siguen reservando.

El sistema permite controlar las **estaciones**, los **clientes** y el **tiempo reservado**, con una base de datos
para los **horarios**, las **tarifas** y la **disponibilidad**.

**Objetivos**

- Registrar estaciones, clientes y juegos, y reservar tiempo sin choques de horario.
- Calcular el precio automáticamente según la tarifa vigente y la membresía del cliente.
- Saber en todo momento qué estaciones están libres, ocupadas o en mantenimiento.
- Llevar el control de los pagos de cada reserva.

### 2. Actores

- **Recepcionista / encargado:** registra clientes, crea y gestiona reservas, cobra y controla las estaciones.
- **Administrador:** configura estaciones, juegos, tarifas, horarios y membresías.

### 3. Requerimientos funcionales

| Código | Requerimiento |
|---|---|
| RF-01 | Registrar, consultar, editar y eliminar **estaciones** (código único, tipo, zona y estado). |
| RF-02 | Registrar, consultar, editar y eliminar **clientes** (cédula única, fecha de nacimiento, membresía). |
| RF-03 | Registrar el catálogo de **juegos** con su género y clasificación por edad (E, E10+, T, M). |
| RF-04 | Indicar qué juegos están **instalados** en cada estación. |
| RF-05 | Configurar el **horario** de apertura y cierre de cada día de la semana. |
| RF-06 | Configurar **tarifas** por tipo de estación, día y franja horaria. |
| RF-07 | Crear **reservas** de una estación para un cliente con hora de inicio y fin. |
| RF-08 | Mostrar las **estaciones disponibles** para un horario y calcular el precio antes de reservar. |
| RF-09 | Cambiar el estado de una reserva: confirmar, iniciar, finalizar, cancelar o marcar "no asistió". |
| RF-10 | Registrar **pagos** completos o abonos de una reserva. |
| RF-11 | Programar **mantenimientos** que bloqueen una estación durante un periodo. |
| RF-12 | Mostrar un **resumen** del día: estado de las estaciones, próximas reservas e ingresos. |

### 4. Reglas de negocio

1. Una reserva dura entre 30 minutos y 12 horas y no puede empezar en el pasado.
2. La reserva debe quedar dentro del horario del centro ese día.
3. Una estación no puede tener dos reservas activas en el mismo horario ni reservarse durante un mantenimiento.
4. Un cliente no puede tener dos reservas al mismo tiempo, y debe estar activo.
5. El juego elegido debe estar instalado en la estación y ser apto para la edad del cliente
   (E10+: 10 años, T: 13 años, M: 17 años).
6. Precio = horas × precio por hora de la tarifa aplicable (o el precio base del tipo de estación),
   menos el descuento de la membresía.
7. Al iniciar una sesión la estación pasa a "Ocupada"; al finalizarla vuelve a "Disponible".
8. No se puede cobrar más de lo pendiente ni registrar pagos de reservas canceladas.

### 5. Requerimientos no funcionales

- Conexión a base de datos relacional (SQLite con Entity Framework Core).
- Separación en capas: Dominio, Aplicación, Infraestructura y API.
- Arquitectura distribuida: API REST independiente consumida por un cliente web.
- Frontend en Angular con TypeScript.
- Mensajes de error claros y en español.
- Código fuente en un repositorio público.

### 6. Entidades principales

Estacion, Cliente, Reserva y Juego, apoyadas por TipoEstacion, Zona, Tarifa, Horario, GeneroJuego,
EstacionJuego, Membresia, Pago y Mantenimiento (13 tablas). Ver el diagrama de clases en `diagrama-clases.png`.
