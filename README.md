# CariKeys: alquiler de vehículos entre personas y rent-a-cars (República Dominicana)

Plataforma tipo Airbnb para alquilar carros en RD. Conecta a **anfitriones** (personas o empresas
rent-a-car) con **clientes** (dominicanos, turistas y diáspora, choferes de Uber/InDrive).

- **API:** .NET 11 + ASP.NET Core, Entity Framework Core 11 con SQLite, xUnit.
- **App:** Angular 22 + Capacitor 9 (Android) en español e inglés, modo claro y oscuro.

## Marca

- **Nombre:** CariKeys (Caribe + llaves). Antes de publicar, registra la marca en ONAPI (clases 9,
  39 y 42) y compra los dominios (`carikeys.com`, `carikeys.do`). Las direcciones
  `api.carikeys.com` y `soporte@carikeys.com` del código asumen ese dominio.
- **Logo:** una llave con el sol del Caribe en el aro. Está en `frontend/src/app/shared/brand.ts`
  (logo dentro de la app) y en `frontend/public/favicon.svg`.
- **Letra del nombre:** Bricolage Grotesque ExtraBold (licencia libre SIL OFL), incluida en la
  app, sin depender de internet. En el nombre, el punto de la "i" es el mismo sol del logo.
- **Colores:** verde `#0b7a5e`, coral `#ff6a3d` (sol y detalles) y coral oscuro `#cc4519` para
  botones con texto blanco.
- **Imágenes para Google Play:** `frontend/resources/` (ícono 1024, pantalla de inicio y
  `feature-graphic.png` de 1024×500). El ícono de 512 está en `frontend/public/icon-512.png`.
- Si cambias el nombre: `App:Name` en `appsettings.json`, `appName` en
  `frontend/src/environments/*.ts`, `capacitor.config.ts`, `index.html`,
  `public/manifest.webmanifest` y `android/app/src/main/res/values/strings.xml`.

## Qué hace

**Clientes**

- Buscar por texto, provincia, fechas, categoría, transmisión, combustible, asientos y precio.
- Filtros rápidos: reserva inmediata, entrega a domicilio, entrega en el aeropuerto y vehículos
  aptos para Uber/InDrive.
- Ver el detalle con galería, calendario de disponibilidad, reglas, reseñas y precio total con
  descuentos por semana o mes.
- Reservar al instante o enviar una solicitud que el anfitrión responde en 24 h (si no, vence sola).
- Chat por reserva, avisos, favoritos y reseñas.
- Cancelación gratis hasta 24 h antes (o durante 1 h si se reservó a última hora).
- Verificación con foto de la cédula y de la licencia. Edad mínima para alquilar: 21 años.

**Anfitriones** (personas y rent-a-car)

- Panel con solicitudes, ocupación, ganancias y agenda de entregas y devoluciones.
- Asistente para publicar el vehículo: datos, ubicación, precio, reglas, fotos y documentos.
- Calendario de toda la flota y bloqueo de fechas.
- Inspecciones de entrega y devolución con fotos (mínimo 4). Ambas partes pueden agregar evidencias.
- Registro del depósito, reclamaciones por daños y kilómetros extra.
- Equipo para rent-a-cars: hasta 10 empleados por empresa.

**Administración**

- Verificar clientes, anfitriones, empresas (RNC) y documentos de vehículos.
- Resolver reclamaciones y retener depósitos.
- Suspender o reactivar usuarios.

**Cuenta y legal**

- Registro con código por correo.
- Términos y Política de Privacidad (Ley 172-13) aceptados al crear la cuenta. Se guardan la
  versión, la IP y la fecha.
- Si cambia la versión, la app pide aceptarlos de nuevo.
- Eliminación de la cuenta desde la app, como exige Google Play.

## Estructura

```
VehicleRental.slnx
src/
  VehicleRental.Domain/          Entidades, reglas de negocio, precio y depósito
  VehicleRental.Infrastructure/  EF Core (SQLite), repositorios, migraciones, archivos, correo, seguridad
  VehicleRental.API/             Controladores, servicios, JWT, límites de peticiones, textos legales (Legal/)
tests/VehicleRental.Tests/       Dominio, repositorios y flujo completo del API (40 pruebas)
tools/MigrationGenerator/        Genera migraciones sin la línea de comandos
frontend/                        App Angular + Capacitor (Android en frontend/android)
ejecutar-local.cmd               Arranca todo en http://localhost:5180 con datos de demostración
```

### Seguridad

- **Contraseñas:** BCrypt.
- **Sesión:**
  - Token de acceso JWT de 30 minutos.
  - Token de renovación de 30 días que rota en cada uso y se guarda cifrado.
  - Si un token ya usado se reutiliza, se cierran todas las sesiones.
- **Límite de intentos:** en el inicio de sesión y en los códigos por correo.
- **Datos de cada usuario:** cada uno solo ve sus propios recursos. El API responde 404 si el
  recurso es de otra persona.
- **Contacto:** el teléfono, el correo y la dirección exacta se comparten solo cuando la reserva
  está confirmada.
- **Archivos:**
  - Se validan por su contenido y se guardan con nombres aleatorios.
  - Los documentos y las fotos de inspección son privados.
- **Configuración:** el repositorio no tiene secretos. Se configuran con variables de entorno o
  con *user secrets*.

## Ejecutar en tu PC

1. Requisitos: .NET SDK 11. Para la app también Node.js 24.
2. Haz doble clic en `ejecutar-local.cmd`. El servidor queda en `http://localhost:5180`, con la
   base de datos, la migración y los datos de demostración.
3. Para ver la app en ese mismo servidor, compílala una vez y copia el resultado a
   `src/VehicleRental.API/wwwroot`:
   ```
   cd frontend
   npm install
   npm run build
   ```
   Copia `frontend/dist/frontend/browser/*` a `src/VehicleRental.API/wwwroot/`.
4. Para trabajar en la app con recarga automática:
   ```
   cd frontend
   npm start
   ```
   Se abre en `http://localhost:4200` y usa el API de `5180`.

**Cuentas de demostración** (solo en desarrollo, contraseña `Demo12345`):

| Cuenta | Para qué sirve |
|---|---|
| `cliente@demo.do` | Cliente verificado que puede reservar |
| `rentacar@demo.do` | Rent-a-car con flota |
| `anfitrion@demo.do` | Anfitrión particular |
| `admin@demo.do` | Administración (contraseña `Admin12345`) |

En desarrollo los correos no se envían: el código de verificación aparece en la consola del servidor.

**Pruebas**

- API: en Visual Studio, **Test > Run All Tests**. También con `dotnet test`.
- App:
  ```
  cd frontend
  npm run test:ci
  npm run check:i18n
  ```
  `check:i18n` verifica que cada texto exista en español y en inglés.

**Nueva migración** (si cambias el modelo): compila y ejecuta `tools/MigrationGenerator`. Equivale
a `dotnet ef migrations add NombreDeLaMigracion`.

## Publicar el servidor (producción)

Usa un hosting con HTTPS (Azure App Service, un VPS con Nginx, Railway…). Configura con variables
de entorno; no se ponen en el código:

| Variable | Valor |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `Jwt__Key` | Clave aleatoria de al menos 32 caracteres. Sin ella el servidor no arranca. |
| `ConnectionStrings__VehicleRental` | Ej.: `Data Source=/data/vehiclerental.db` (en un disco persistente) |
| `FileStorage__RootPath` | Carpeta persistente para fotos y documentos |
| `Seed__AdminEmail`, `Seed__AdminPassword` | Primera cuenta de administración |
| `Email__Host`, `Email__Port`, `Email__UserName`, `Email__Password`, `Email__FromAddress` | Servidor SMTP para los correos |
| `App__PublicUrl` | Dirección pública de la app (se usa en los enlaces de los correos) |
| `App__OperatorName`, `App__OperatorRnc`, `App__Address`, `App__ContactEmail` | Datos legales del operador (aparecen en los Términos) |
| `Cors__Origins__0`… | Dominios permitidos. La app Android usa `https://localhost` y `capacitor://localhost`. |

`Seed__DemoData` debe quedar en `false` en producción (es el valor por defecto).

## Generar la app para Google Play

1. En `frontend/src/environments/environment.mobile.ts` pon la dirección HTTPS del API (`apiUrl`)
   y la de la app web (`publicUrl`, se usa al compartir un vehículo).
2. Compila y copia la app al proyecto Android:
   ```
   cd frontend
   npm install
   npm run android:sync
   ```
3. Abre `frontend/android` en Android Studio (`npm run android:open`).
4. Crea la clave de firma una sola vez y guárdala fuera del repositorio. Copia
   `android/keystore.properties.example` como `keystore.properties` y complétalo.
5. En Android Studio: **Build > Generate Signed App Bundle** (`.aab`). Súbelo a Google Play Console.
6. Para cada versión nueva, sube `versionCode` y `versionName` en `android/app/build.gradle`.

El identificador de la app es `com.carikeys.app`. No se puede cambiar después de publicar.

### Lista para Google Play Console

- [ ] Cuenta de desarrollador y verificación de identidad.
- [ ] Ficha: nombre, descripción corta y larga, ícono 512×512 (`frontend/public/icon-512.png`),
      gráfico destacado 1024×500 (`frontend/resources/feature-graphic.png`) y capturas de pantalla.
- [ ] **Política de privacidad**: URL pública, por ejemplo `https://TU-DOMINIO/legal/privacidad`.
- [ ] **Eliminación de cuenta**: dentro de la app en Perfil → Eliminar mi cuenta. Play también pide
      una URL web; puede ser la misma app web en `/cuenta/eliminar`.
- [ ] **Seguridad de los datos (Data safety):**
  - Se recopilan nombre, correo, teléfono, documento de identidad, fecha de nacimiento, fotos
    (documentos y vehículos), mensajes e historial de reservas.
  - No se venden ni se comparten con fines publicitarios.
  - Se cifran en tránsito.
  - El usuario puede pedir su eliminación.
- [ ] Clasificación de contenido y público objetivo: mayores de 18 años.
- [ ] Cuenta de prueba para la revisión de Google (crea una con la app ya publicada).
- [ ] Prueba interna o cerrada antes de producción. Google exige probar con un grupo de testers
      en cuentas personales nuevas.

### Antes de abrir al público

- [ ] Revisión de los **Términos y la Política** por un abogado dominicano
      (`src/VehicleRental.API/Legal/`). Completa los datos del operador.
- [ ] Definir con el área financiera la fórmula del **depósito**. Se configura en la sección
      `SecurityDeposit` de `appsettings.json`; los valores actuales son provisionales.
- [ ] Copias de seguridad de la base de datos y de la carpeta de archivos.
- [ ] Correo SMTP propio (por ejemplo Brevo, Amazon SES o Mailgun) con dominio verificado.

## Próximas mejoras sugeridas

- Pagos en línea (Azul o CardNet) y retención automática del depósito. Hoy el pago se hace
  directamente al anfitrión y la app solo lo registra.
- Notificaciones push (Firebase).
- Mapa con la ubicación aproximada de los vehículos.
- Versión iOS (Capacitor ya lo permite con `npx cap add ios` en una Mac).
