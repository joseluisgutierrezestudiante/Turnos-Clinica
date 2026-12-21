# TurnosClinica

Sistema de gestión de turnos para una clínica. Backend en ASP.NET Core 10 + MySQL 8, con una consola web liviana en **HTML/CSS/JavaScript** para operar la API.

## Estado real

- **Backend**: funcional (API REST, validaciones, JWT + refresh rotativo, reglas de agenda, health check). Suite automatizada en verde.
- **Frontend operativo**: consola estática en rontend/ (HTML/CSS/JS) servida también por la API desde wwwroot. Permite login, ver agenda, filtrar/paginar turnos y crear turnos consultando disponibilidad real.
- **Angular**: no es la UI activa en esta versión; la interfaz entregada y documentada es la consola HTML/CSS/JS.

## Stack

| Capa | Tecnología |
| --- | --- |
| API | ASP.NET Core 10, FluentValidation, Serilog, Scalar/OpenAPI |
| Dominio | C# 14, reglas de agenda y máquina de estados de turnos |
| Persistencia | EF Core 9 + Pomelo (MySQL 8) |
| Seguridad | JWT Bearer, refresh token rotativo en cookie HttpOnly, BCrypt, rate limiting, ProblemDetails |
| Frontend | HTML5, CSS3, JavaScript (sin frameworks) |
| Tests | xUnit + SQLite en memoria + coverlet |

## Arquitectura

`	ext
backend/src/
  TurnosClinica.Domain/          # Entidades, enums, excepciones, reglas (Turno, AgendaRules, DisponibilidadRules)
  TurnosClinica.Infrastructure/  # DbContext, configuraciones Fluent, migraciones, repositorios, seed
  TurnosClinica.Api/             # Controllers, DTOs, validadores, auth, middleware, servicios, wwwroot
backend/tests/
  TurnosClinica.Tests/           # Tests de dominio, validadores y servicios
frontend/                        # Consola web HTML/CSS/JS (fuente)
`

`mermaid
flowchart LR
  U[Usuario / Browser] --> FE[Consola HTML/CSS/JS]
  FE -->|JWT Bearer + cookie refresh| API[ASP.NET Core API]
  API --> APP[Servicios de aplicación]
  APP --> DOM[Dominio: reglas y estados]
  APP --> INFRA[Infraestructura EF Core]
  INFRA --> DB[(MySQL 8)]
`

### Máquina de estados (Turno)

`mermaid
stateDiagram-v2
  [*] --> PENDIENTE
  PENDIENTE --> CONFIRMADA: confirmar
  PENDIENTE --> CANCELADA: cancelar
  CONFIRMADA --> EN_ATENCION: atender
  CONFIRMADA --> CANCELADA: cancelar
  CONFIRMADA --> NO_ASISTIO: no asistió
  EN_ATENCION --> ATENDIDA: finalizar
  PENDIENTE --> PENDIENTE: reprogramar
  CONFIRMADA --> PENDIENTE: reprogramar
`

## Requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/)
- MySQL 8
- Docker Desktop (opcional, recomendado para levantar MySQL rápido)
- Node.js 22+ (opcional, solo para 
ode --check del frontend)

## Inicio rápido (con Docker)

1. Crear archivo de entorno:

`powershell
Copy-Item .env.example .env
`

2. Editar .env y definir contraseñas reales.

3. Levantar MySQL:

`powershell
docker compose up -d
`

4. Configurar secretos de la API (en la raíz del repo):

`powershell
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=turnos_clinica;User=turnos_app;Password=TU_CLAVE" --project backend/src/TurnosClinica.Api
dotnet user-secrets set "Jwt:Key" "una-clave-de-al-menos-32-caracteres-123456" --project backend/src/TurnosClinica.Api
`

5. Aplicar migraciones y ejecutar:

`powershell
dotnet ef database update --project backend/src/TurnosClinica.Infrastructure --startup-project backend/src/TurnosClinica.Api
dotnet run --project backend/src/TurnosClinica.Api
`

6. Abrir:
- API/Consola: http://localhost:5031
- Scalar (Development): http://localhost:5031/scalar/v1
- Health: http://localhost:5031/health

> Al iniciar, la API aplica un bootstrap de datos demo si la tabla de usuarios está vacía (útil para entorno local). También existe --seed para el seeder completo.

## Inicio rápido (sin Docker)

`powershell
mysql -u root -p < scripts/create-database.sql
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost;Port=3306;Database=turnos_clinica;User=turnos_app;Password=TU_CLAVE" --project backend/src/TurnosClinica.Api
dotnet user-secrets set "Jwt:Key" "una-clave-de-al-menos-32-caracteres-123456" --project backend/src/TurnosClinica.Api
dotnet ef database update --project backend/src/TurnosClinica.Infrastructure --startup-project backend/src/TurnosClinica.Api
dotnet run --project backend/src/TurnosClinica.Api
`

## Usuarios demo (seed real)

Credenciales creadas por el seed/bootstrap de desarrollo:

| Rol | Email | Contraseña |
| --- | --- | --- |
| ADMIN | admin@clinica.com | Admin123* |
| RECEPCION | recepcion@clinica.com | Recepcion123* |
| DOCTOR | laura.mendez@clinica.com | Doctor123* |
| PACIENTE | paciente@clinica.com | Paciente123* |

> El seeder completo (--seed) crea además otros doctores/pacientes de ejemplo con la misma clave por rol.

## Flujo de prueba end-to-end

1. Levantar MySQL y la API (dotnet run --project backend/src/TurnosClinica.Api).
2. Abrir http://localhost:5031 (consola HTML/CSS/JS).
3. Iniciar sesión con ecepcion@clinica.com / Recepcion123*.
4. Ir a **Turnos** y filtrar por rango/estado (paginación incluida).
5. Ir a **Nuevo turno**, elegir doctor + servicio + paciente + fecha, seleccionar un slot disponible y confirmar.
6. Volver a **Turnos** y ejecutar una acción válida (Confirmar, Atender, Cancelar o No asistió) según el estado.

## Endpoints principales

Base: /api. La autorización es obligatoria por defecto (excepto login/registro/refresh).

| Método | Ruta | Rol / Política |
| --- | --- | --- |
| POST | /api/auth/login | Público (rate limit) |
| POST | /api/auth/registro | Público (rate limit) |
| POST | /api/auth/refresh | Público con cookie refresh (rate limit) |
| POST | /api/auth/logout | Público (revoca refresh si existe) |
| GET | /api/auth/me | Autenticado |
| GET | /api/pacientes | PersonalClinica |
| POST/PUT/DELETE | /api/pacientes... | Staff / PersonalClinica (según acción) |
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
| PATCH | /api/turnos/{id}/cancelar | Autenticado (dueño o staff permitido) |
| PATCH | /api/turnos/{id}/reprogramar | PersonalClinica |
| PATCH | /api/turnos/{id}/atender | PersonalClinica |
| PATCH | /api/turnos/{id}/no-asistio | PersonalClinica |
| GET | /health | Público |

## Seguridad y decisiones técnicas

- **Separación por capas**: Domain / Infrastructure / Api.
- **Auth**: access token JWT corto + refresh token rotativo en cookie HttpOnly (hash en DB, revocación por reutilización/familia).
- **Contraseñas**: BCrypt.
- **Concurrencia de agenda**: validación de solape + transacción y bloqueo de recurso al reservar/reprogramar.
- **Errores**: respuestas ProblemDetails (400/401/403/404/409/429/500).
- **Observabilidad mínima**: Serilog + endpoint /health con chequeo de MySQL.
- **Validación**: FluentValidation en DTOs de entrada.

## Tests

`powershell
dotnet test
`

## Roadmap (honesto)

- Completar CRUD visual de pacientes/doctores/horarios/ausencias en la consola.
- Agregar pruebas de integración HTTP (WebApplicationFactory) para auth y turnos.
- Mejorar UX móvil y accesibilidad de la consola.
- Dockerizar API + frontend estático para demo de un solo comando.
- Pipeline CD (deploy) cuando haya entorno objetivo.

## Nota de configuración

No subas secretos reales. Usá dotnet user-secrets o variables de entorno (ConnectionStrings__Default, Jwt__Key) y el archivo .env local (ignorado por git).
