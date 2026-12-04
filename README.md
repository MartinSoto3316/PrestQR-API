# PrestQR API

API REST de **PrestQR**, el sistema de préstamo y devolución de equipos escolares mediante códigos QR.
La consume la app móvil (PWA) del repositorio **[PrestQR-PWA](https://github.com/MartinSoto3316/PrestQR-PWA)**, donde también está la documentación del proyecto (`docs/`).

[![CircleCI](https://dl.circleci.com/status-badge/img/gh/MartinSoto3316/PrestQR-API/tree/main.svg?style=svg)](https://dl.circleci.com/status-badge/redirect/gh/MartinSoto3316/PrestQR-API/tree/main)

- **Producción:** https://prestqr.onrender.com (la primera petición puede tardar ~1 min: el plan gratuito de Render apaga el servicio tras 15 min sin uso)
- **Swagger (solo en desarrollo):** http://localhost:5279/swagger

> **¿Solo quieres probar la app?** No necesitas este repositorio: la API ya está desplegada y la app móvil la usa por defecto. Sigue el *Inicio rápido* de [PrestQR-PWA](https://github.com/MartinSoto3316/PrestQR-PWA#inicio-rápido).
> Las instrucciones de abajo son para **desarrollar la API** en tu computadora.

## Tecnologías

| Herramienta | Versión | Uso |
|---|---|---|
| .NET SDK / ASP.NET Core | 10.0 | API REST, inyección de dependencias, autorización por roles |
| Dapper | 2.1.89 | Consultas SQL y mapeo a objetos |
| Npgsql | 10.0.3 | Conexión a PostgreSQL |
| Microsoft.AspNetCore.Authentication.JwtBearer | 10.0.13 | Autenticación con JWT |
| BCrypt.Net-Next | 4.2.0 | Hash de contraseñas |
| Microsoft.AspNetCore.OpenApi + Swashbuckle.AspNetCore.SwaggerUI | 10.0.13 / 10.3.1 | Documentación y prueba de endpoints |
| PostgreSQL (Neon en producción) | 16 o superior | Base de datos |
| Docker | 24 o superior | Imagen para Render |
| CircleCI | config 2.1 | Integración y despliegue continuos |

## Estructura

```
Controllers/     Endpoints HTTP y autorización por rol
Services/        Lógica de aplicación y validaciones
Repositories/    Consultas SQL con Dapper
Models/          Entidades y DTOs
Auth/            Opciones y claims del JWT
Middleware/      Traducción de errores a respuestas ProblemDetails (400/401/404/409)
Exceptions/      Excepciones de negocio
Data/            Configuración de Dapper (DateOnly)
database/        schema.sql (tablas, restricciones, funciones), admin-perfil.sql, nombre-en-usuarios.sql,
                 fotos.sql, notificaciones.sql y seed.sql (datos de prueba)
scripts/         generar-hash.fsx (hash BCrypt para crear usuarios)
.circleci/       Pipeline: build → imagen Docker → despliegue en Render
```

## Requisitos previos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- PostgreSQL 16 o superior: local, en Docker o una base gratuita en [Neon](https://neon.tech)
- Git
- Docker (opcional, para levantar PostgreSQL o probar la imagen)

## Ejecución local (para desarrollar la API)

### 1. Clonar el repositorio

```bash
git clone https://github.com/MartinSoto3316/PrestQR-API.git
cd PrestQR-API
```

### 2. Crear la base de datos

Si no tienes PostgreSQL, puedes levantarlo con Docker:

```bash
docker run -d --name prestqr-db -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=prestqr -p 5432:5432 postgres:16
```

Crea las tablas, restricciones y funciones, y después carga los datos de prueba:

```bash
psql "postgresql://postgres:postgres@localhost:5432/prestqr" -f database/schema.sql
psql "postgresql://postgres:postgres@localhost:5432/prestqr" -f database/admin-perfil.sql
psql "postgresql://postgres:postgres@localhost:5432/prestqr" -f database/nombre-en-usuarios.sql
psql "postgresql://postgres:postgres@localhost:5432/prestqr" -f database/fotos.sql
psql "postgresql://postgres:postgres@localhost:5432/prestqr" -f database/seed.sql
```

> Sin `psql` instalado: abre cada archivo en pgAdmin, DBeaver o el SQL Editor de Neon y ejecútalo completo, en ese orden.

> **Base de datos que ya existía:** ejecuta los scripts que le falten, en orden: `admin-perfil.sql`
> (agrega `usuarios.nombre` y `fn_crear_admin`) y `nombre-en-usuarios.sql` (mueve el nombre de los alumnos a
> `usuarios` y quita `alumnos.nombre`). Despliega la API nueva **y en seguida** corre `nombre-en-usuarios.sql`:
> la API anterior todavía lee `alumnos.nombre`. Después corre `fotos.sql` **antes** de desplegar la versión con
> fotos: esa versión lee las tablas `fotos_equipo` y `fotos_usuario` al listar equipos, alumnos y al iniciar sesión.

**Dónde vive cada dato de una persona:** `usuarios` guarda la cuenta y el nombre (de admins y alumnos);
`alumnos` guarda solo lo propio del alumno (matrícula y carrera). La columna `rol` aparece también en
`alumnos` y como `rol_admin` en `prestamos` a propósito: junto con la llave foránea compuesta `(usuario_id, rol)`
garantiza en la base que solo un usuario alumno tenga fila en `alumnos` y que solo un admin registre préstamos.

### Administradores

Los administradores **no se crean desde la app** (no existe un endpoint para eso, a propósito). Se crean en la base de datos:

```bash
dotnet fsi scripts/generar-hash.fsx "ContraseñaSegura"
```

```sql
SELECT public.fn_crear_admin('encargado@escuela.edu.mx', '<hash del paso anterior>', 'Nombre Apellido');
```

- Para ponerle nombre a un admin que ya existía: `UPDATE public.usuarios SET nombre = 'Nombre Apellido' WHERE email = '...';`
- Para desactivarlo: `UPDATE public.usuarios SET activo = false WHERE email = '...';`
- Cada usuario (admin o alumno) cambia su contraseña desde **Perfil → Cambiar mi contraseña** (`PATCH /api/auth/password`).
- El admin de `seed.sql` (`admin@prestqr.test`) tiene una contraseña publicada en el repositorio:
  en la base de la demo o de producción, crea un admin propio y desactiva ese.

### 3. Configurar la API

Copia el archivo de ejemplo y completa tus valores:

```bash
cp appsettings.Development.example.json appsettings.Development.json
```

| Clave | Descripción |
|---|---|
| `ConnectionStrings:PrestQR` | Cadena de conexión a PostgreSQL. En Neon agrega `SSL Mode=Require`. |
| `Jwt:Clave` | Clave para firmar los tokens. **Mínimo 32 caracteres**; si falta, la API no arranca. |

`appsettings.Development.json` está en `.gitignore`: **nunca se sube al repositorio**.
El resto de la configuración (emisor, audiencia, expiración de 480 min) ya viene en `appsettings.json`.

### 4. Ejecutar

```bash
dotnet run --launch-profile http
```

- API: http://localhost:5279
- Swagger: http://localhost:5279/swagger

### 5. Probar

1. En Swagger, `POST /api/auth/login` con un usuario de prueba de `database/seed.sql`.
2. Copia el `token` de la respuesta, presiona **Authorize** y pégalo.
3. Prueba, por ejemplo, `GET /api/equipos/qr/LAP-001` (disponible) y `GET /api/equipos/qr/CAM-001` (prestado).

También puedes usar el archivo `PrestQR API.http` desde Visual Studio o VS Code.

## Configuración en producción (Render)

En Render las claves se definen como **variables de entorno** (`:` se escribe `__`):

| Variable | Obligatoria | Ejemplo |
|---|---|---|
| `ConnectionStrings__PrestQR` | Sí | `Host=<host>.neon.tech;Database=PrestQR;Username=<usuario>;Password=<contraseña>;SSL Mode=Require` |
| `Jwt__Clave` | Sí | Cadena aleatoria de 32 caracteres o más |
| `Cors__OrigenesPermitidos__0` | Sí | URL pública de la PWA, por ejemplo `https://prestqr-pwa.onrender.com` |
| `Notificaciones__VapidClavePublica` | Para push | Salida de `dotnet fsi scripts/generar-vapid.fsx` |
| `Notificaciones__VapidClavePrivada` | Para push | Salida de `dotnet fsi scripts/generar-vapid.fsx` (secreta) |
| `Notificaciones__ClaveCron` | Para recordatorios | Salida de `dotnet fsi scripts/generar-vapid.fsx` (secreta) |
| `Jwt__MinutosExpiracion` | No | `480` (valor por defecto) |
| `ASPNETCORE_ENVIRONMENT` | No | `Production` (valor por defecto en el contenedor) |

### Docker

```bash
docker build -t prestqr-api .
docker run -p 8080:8080 -e ConnectionStrings__PrestQR="<cadena>" -e Jwt__Clave="<clave>" prestqr-api
```

La API queda en http://localhost:8080.

## Fotos de equipos y perfiles

Las fotos se guardan **en PostgreSQL** (`bytea`, tablas `fotos_equipo` y `fotos_usuario`), no en disco:
el disco de Render gratis se borra en cada deploy. La PWA reduce y comprime cada foto antes de subirla
(foto de hasta 800 px y miniatura de hasta 160 px, en WebP o JPEG), así que cada una pesa decenas de KB.

- **Equipos:** el admin toma la foto con la cámara o la elige de la galería, al dar de alta el equipo o desde su detalle.
- **Perfiles:** cada usuario sube la suya desde **Perfil**; el admin puede revisar, reemplazar o quitar la de un alumno
  desde el detalle del alumno (por ejemplo, si no permite identificarlo).
- La API decide el formato por los primeros bytes del archivo (JPEG, PNG o WebP), no por lo que diga el navegador,
  y rechaza fotos de más de 1 MB o miniaturas de más de 256 KB.
- Las fotos **no tienen URL pública**: se piden con el token. Equipos, alumnos y la sesión traen `fotoActualizadaEn`
  (null si no hay foto); la PWA la agrega a la URL (`?v=`) para que, al cambiar la foto, no se muestre la anterior desde la caché.

| Endpoint | Rol | Uso |
|---|---|---|
| `GET /api/equipos/{id}/foto[?miniatura=true]` | admin | Foto del equipo |
| `PUT /api/equipos/{id}/foto` | admin | Crea o reemplaza (multipart: `foto` y `miniatura`) |
| `DELETE /api/equipos/{id}/foto` | admin | Quita la foto |
| `GET / PUT / DELETE /api/alumnos/{id}/foto` | admin | Foto de perfil de un alumno |
| `GET / PUT / DELETE /api/auth/foto` | cualquiera con sesión | Foto de perfil propia |

## Notificaciones push

El alumno recibe avisos en su celular cuando se **registra un préstamo**, cuando se **registra la devolución**,
**un día antes** de la fecha límite y cuando el préstamo **se vence**. Todos se guardan en la tabla `notificaciones`
(pestaña "Notificaciones" de la PWA) aunque el push no llegue.

1. **Tablas:** ejecuta `database/notificaciones.sql` una vez sobre la base de datos (en Neon: SQL Editor).
2. **Claves:** `dotnet fsi scripts/generar-vapid.fsx` y copia las tres variables a Render (o a `appsettings.Development.json`
   dentro de una sección `"Notificaciones"`). Genéralas una sola vez: si cambian, los alumnos tienen que reactivar las notificaciones.
   Sin claves VAPID la API funciona igual, pero no envía push.
3. **Recordatorios diarios (D-P5):** en [cron-job.org](https://cron-job.org) crea un trabajo:
   - URL: `https://prestqr.onrender.com/api/recordatorios`, método **POST**.
   - Encabezado `X-Clave-Cron` con el valor de `Notificaciones__ClaveCron`.
   - Horario: todos los días a las 08:00 (zona `America/Hermosillo`).
   - Crea un **segundo trabajo igual 10 minutos después**: Render gratis tarda ~1 min en despertar y el primero puede
     agotar su tiempo de espera. No se duplican avisos: cada préstamo recibe un solo recordatorio y un solo aviso de vencido.

| Endpoint | Rol | Uso |
|---|---|---|
| `GET /api/notificaciones` | alumno | Últimas 50 notificaciones |
| `PATCH /api/notificaciones/leidas` | alumno | Marca todas como leídas |
| `GET /api/notificaciones/clave-publica` | alumno | Clave VAPID pública (null si no hay push) |
| `POST /api/notificaciones/suscripcion` | alumno | Registra el celular (`PushSubscription.toJSON()`) |
| `DELETE /api/notificaciones/suscripcion` | alumno | Da de baja el celular (`{ "endpoint": "..." }`) |
| `POST /api/recordatorios` | cron (`X-Clave-Cron`) | Envía recordatorios y avisos de vencido |

## Integración y despliegue continuos

`.circleci/config.yml` se ejecuta en cada push:

1. **build:** `dotnet restore` y `dotnet build` en Release.
2. **docker-build:** verifica que la imagen Docker se construye.
3. **deploy** (solo `main`): llama al *deploy hook* de Render (`RENDER_DEPLOY_HOOK_URL`, configurado en CircleCI).

## Flujo de trabajo con Git

- `main`: versión estable y desplegada.
- Ramas de trabajo (`feature/...`, ramas personales): se fusionan a `main` mediante pull request revisado por otro integrante.
- Mensajes de commit con *Conventional Commits*: `feat:`, `fix:`, `docs:`, `refactor:`, `chore:`.

## Equipo

Martín Ricardo Soto Gastelo · Rodrigo Gutiérrez Morquecho · Norberto Carrillo Leyva
Universidad Tecnológica del Sur de Sonora · Desarrollo móvil integral
