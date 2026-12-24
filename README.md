# TurnosClinica

Sistema de gestión de turnos para una clínica. Backend en ASP.NET Core 10 + MySQL 8, con una consola web liviana en HTML/CSS/JavaScript para operar la API.

## Estado del proyecto

- **Backend**: funcional. API REST, validaciones, JWT con refresh token rotativo, reglas de agenda y health check. Tests automatizados pasando.
- **Frontend operativo**: consola estática en `frontend/` (HTML/CSS/JS), también servida por la API desde `wwwroot`. Permite login, ver agenda, filtrar y paginar turnos, y crear turnos consultando disponibilidad real.
- **Angular**: no es la UI activa en esta versión. La interfaz entregada es la consola HTML/CSS/JS.

## Stack

| Capa | Tecnología |
| --- | --- |
| API | ASP.NET Core 10, FluentValidation, Serilog, Scalar/OpenAPI |
| Dominio | C# 14, reglas de agenda y máquina de estados de turnos |
| Persistencia | EF Core 9 + Pomelo (MySQL 8) |
| Seguridad | JWT Bearer, refresh token rotativo en cookie HttpOnly, BCrypt, rate limiting, ProblemDetails |
| Frontend | HTML5, CSS3, JavaScript (sin frameworks) |
| Tests | xUnit + SQLite en memoria + coverlet |

## Estructura

```
backend/src/
  TurnosClinica.Domain/     # Entidades, enums, excepciones, reglas de negocio
  TurnosClinica.Infrastructure/  # DbContext, migraciones, repositorios, seed
  TurnosClinica.Api/        # Controllers, DTOs, auth, middleware, wwwroot
backend/tests/
  TurnosClinica.Tests/      # Tests de dominio, validadores y servicios
frontend/                   # Consola web HTML/CSS/JS
```

Flujo:

```
Usuario --> Consola HTML/CSS/JS --> ASP.NET Core API
                                      |
                                      v
                            Servicios --> Dominio --> EF Core --> MySQL 8
```

Máquina de estados de un turno:

```
[*] --> PENDIENTE
PENDIENTE --> CONFIRMADA : confirmar
PENDIENTE --> CANCELADA  : cancelar
CONFIRMADA --> EN_ATENCION : atender
CONFIRMADA --> CANCELADA   : cancelar
CONFIRMADA --> NO_ASISTIO  : no asistió
EN_ATENCION --> ATENDIDA   : finalizar
PENDIENTE --> PENDIENTE    : reprogramar
CONFIRMADA --> PENDIENTE   : reprogramar
```

## Requisitos

- .NET SDK 10
- MySQL 8
- Docker Desktop (opcional, recomendado para levantar MySQL rápido)
- Node.js 22+ (opcional, solo para revisar el frontend)

## Inicio rápido (con Docker)

1. Crear el archivo de entorno:

```
Copy-Item .env.example .env
```

2. Editar `.env` y definir contraseñas reales.

3. Levantar MySQL:

```
docker compose up -d
```

4. Configurar secretos de la API (en la raíz del repo):

```
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=turnos_clinica;User=turnos_app;Password=TU_CLAVE" --project backend/src/TurnosClinica.Api
dotnet user-secrets set "Jwt:Key" "una-clave-de-al-menos-32-caracteres-123456" --project backend/src/TurnosClinica.Api
```

5. Aplicar migraciones y ejecutar:

```
dotnet ef database update --project backend/src/TurnosClinica.Infrastructure --startup-project backend/src/TurnosClinica.Api
dotnet run --project backend/src/TurnosClinica.Api
```

6. Abrir:

- API / Consola: http://localhost:5031
- Scalar (Development): http://localhost:5031/scalar/v1
- Health: http://localhost:5031/health

Al iniciar, la API aplica un bootstrap de datos demo si la tabla de usuarios está vacía. También existe `--seed` para el seeder completo.

## Inicio rápido (sin Docker)

```
mysql -u root -p < scripts/create-database.sql
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=turnos_clinica;User=turnos_app;Password=TU_CLAVE" --project backend/src/TurnosClinica.Api
dotnet user-secrets set "Jwt:Key" "una-clave-de-al-menos-32-caracteres-123456" --project backend/src/TurnosClinica.Api
dotnet ef database update --project backend/src/TurnosClinica.Infrastructure --startup-project backend/src/TurnosClinica.Api
dotnet run --project backend/src/TurnosClinica.Api
```

## Usuarios de prueba (seed)

Credenciales creadas por el seed de desarrollo:

| Rol | Email | Contraseña |
| --- | --- | --- |
| ADMIN | admin@clinica.com | Admin123* |
| RECEPCION | recepcion@clinica.com | Recepcion123* |
| DOCTOR | laura.mendez@clinica.com | Doctor123* |
| PACIENTE | paciente@clinica.com | Paciente123* |

El seeder completo (`--seed`) crea además otros doctores y pacientes de ejemplo.

## Flujo de prueba end-to-end

1. Levantar MySQL y la API (`dotnet run --project backend/src/TurnosClinica.Api`).
2. Abrir http://localhost:5031 (consola HTML/CSS/JS).
3. Iniciar sesión con recepcion@clinica.com / Recepcion123*.
4. Ir a Turnos y filtrar por rango o estado (paginación incluida).
5. Ir a Nuevo turno, elegir doctor + servicio + paciente + fecha, seleccionar un slot disponible y confirmar.
6. Volver a Turnos y ejecutar una acción válida (Confirmar, Atender, Cancelar o No asistió) según el estado.

## Endpoints principales

Base: `/api`. La autorización es obligatoria por defecto (excepto login, registro y refresh).

| Método | Ruta | Rol / Política |
| --- | --- | --- |
| POST | /api/auth/login | Público (rate limit) |
| POST | /api/auth/registro | Público (rate limit) |
| POST | /api/auth/refresh | Público con cookie refresh (rate limit) |
| POST | /api/auth/logout | Público |
| GET | /api/auth/me | Autenticado |
| GET | /api/pacientes | PersonalClinica |
| POST/PUT/DELETE | /api/pacientes... | Staff / PersonalClinica |
| GET | /api/doctores | Autenticado |
| POST/PUT/DELETE | /api/doctores... | SoloAdmin |
| GET | /api/servicios | Autenticado |
| POST/PUT/DELETE | /api/servicios... | SoloAdmin |
| GET | /api/horarios | PersonalClinica |
| POST/PUT/DELETE | /api/horarios... | GestionAgenda / Admin |
| GET | /api/turnos | Autenticado (filtrado por rol) |
| GET | /api/turnos/disponibles | Autenticado |
| POST | /api/turnos | Autenticado (reglas por rol) |
| PATCH | /api/turnos/{id}/confirmar | PersonalClinica |
| PATCH | /api/turnos/{id}/cancelar | Autenticado (dueño o staff) |
| PATCH | /api/turnos/{id}/reprogramar | PersonalClinica |
| PATCH | /api/turnos/{id}/atender | PersonalClinica |
| PATCH | /api/turnos/{id}/no-asistio | PersonalClinica |
| GET | /health | Público |

## Decisiones técnicas

- Separación por capas: Domain / Infrastructure / Api.
- Auth: access token JWT corto + refresh token rotativo en cookie HttpOnly (hash en DB, revocación por reutilización/familia).
- Contraseñas: BCrypt.
- Concurrencia de agenda: validación de solape + transacción y bloqueo de recurso al reservar o reprogramar.
- Errores: respuestas ProblemDetails (400/401/403/404/409/429/500).
- Observabilidad mínima: Serilog + endpoint `/health` con chequeo de MySQL.
- Validación: FluentValidation en DTOs de entrada.

## Tests

```
dotnet test
```

## Roadmap (honesto)

- Completar CRUD visual de pacientes, doctores, horarios y ausencias en la consola.
- Agregar pruebas de integración HTTP (WebApplicationFactory) para auth y turnos.
- Mejorar UX móvil y accesibilidad de la consola.
- Dockerizar API + frontend estático para demo de un solo comando.
- Pipeline CD cuando haya un entorno objetivo.

## Configuración

No subas secretos reales. Usá `dotnet user-secrets` o variables de entorno (`ConnectionStrings__Default`, `Jwt__Key`) y el archivo `.env` local (ignorado por git).

## Licencia

MIT
