# Artemis Banking Pro (ABP)

Proyecto final de **Programación III** — Instituto Tecnológico de Las Américas (ITLA), 2026.

Plataforma de banca digital para gestionar usuarios, cuentas de ahorro, préstamos,
tarjetas de crédito, pagos, depósitos, retiros, transferencias, beneficiarios y
avances de efectivo, con una Web API para comercios y el procesador de pagos **Hermes Pay**.

## Integrantes

| Nombre | Matrícula | GitHub |
|---|---|---|
| Ronel Mambru | 2024-2438 | [@Ronelmambru6](https://github.com/Ronelmambru6) |
| Ibn Frias | 2024-2504 | [@IbnFrias](https://github.com/IbnFrias) |

**Profesor:** Leonardo Enrique Tavarez
**Fecha de entrega:** 8 de diciembre de 2026

## Roles del sistema

| Rol | Acceso |
|---|---|
| Administrador | Dashboard, usuarios, préstamos, tarjetas de crédito y cuentas de ahorro (Web App y API). |
| Cajero | Depósitos, retiros, pagos a tarjetas y préstamos, transacciones a terceros (Web App). |
| Cliente | Productos, beneficiarios, transacciones, avances de efectivo y transferencias entre sus cuentas (Web App). |
| Comercio | Solo Web API y Hermes Pay. No accede a la Web App. |

## Tecnologías

- ASP.NET Core MVC (.NET 9) — Web App con autenticación por cookies (ASP.NET Identity)
- ASP.NET Core Web API (.NET 9) — autenticación JWT, documentación con Swagger
- Entity Framework Core — Code First, SQL Server
- CQRS + Mediator (MediatR) con *Behaviors* de validación (FluentValidation)
- AutoMapper (ViewModels ↔ Entities ↔ DTOs)
- Serilog — logging en Web App y Web API
- Global Exception Handler con Problem Details (RFC 7807)
- Bootstrap — interfaz de usuario
- xUnit + Moq — pruebas unitarias e integración

## Arquitectura (Onion)

```
src/
├── Core/
│   ├── ArtemisBankingPro.Core.Domain                  # Entidades, enums, clases base
│   └── ArtemisBankingPro.Core.Application             # Interfaces, servicios, DTOs, ViewModels,
│                                         # CQRS (Features), Behaviors, Mappings
├── Infrastructure/
│   ├── ArtemisBankingPro.Infrastructure.Persistence   # DbContext, configuraciones, repositorios, migraciones
│   ├── ArtemisBankingPro.Infrastructure.Identity      # ASP.NET Identity, JWT, seeds de usuarios y roles
│   └── ArtemisBankingPro.Infrastructure.Shared        # Servicio de correo
└── Presentation/
    ├── ArtemisBankingPro.WebApp                       # MVC (Administrador, Cajero, Cliente)
    └── ArtemisBankingPro.WebApi                       # API REST + Hermes Pay
tests/
├── ArtemisBankingPro.UnitTests                        # Commands, Queries y Services
└── ArtemisBankingPro.IntegrationTests                 # Repositorios contra base de datos
```

Regla de dependencias: Domain ← Application ← Infrastructure ← Presentation.
El núcleo no depende de ninguna capa externa.

## Cómo ejecutar

### Requisitos

- .NET 9 SDK
- SQL Server o SQL Server LocalDB (incluido con Visual Studio)

### Pasos

1. Abrir `ArtemisBankingPro.sln` en Visual Studio (o usar `dotnet` desde la carpeta raíz).
2. Revisar la configuración en `appsettings.json` de `ArtemisBankingPro.WebApp` y de
   `ArtemisBankingPro.WebApi` (ver la sección siguiente). Por defecto usa LocalDB y no necesita cambios.
3. Ejecutar la Web App y/o la Web API:
   ```bash
   dotnet run --project src/Presentation/ArtemisBankingPro.WebApp
   dotnet run --project src/Presentation/ArtemisBankingPro.WebApi   # Swagger en /swagger
   ```
   En Visual Studio basta con iniciar el proyecto deseado (o ambos como proyectos de inicio múltiples).
4. Pruebas: `dotnet test`

Al arrancar, ambas aplicaciones **aplican las migraciones automáticamente** (se crean las bases de datos
`ArtemisBankingPro` y `ArtemisBankingProIdentity`) y ejecutan el *seeding* de roles y usuarios de prueba.
Las migraciones también pueden aplicarse manualmente:

```bash
dotnet ef database update -p src/Infrastructure/ArtemisBankingPro.Infrastructure.Persistence -s src/Presentation/ArtemisBankingPro.WebApp
dotnet ef database update -p src/Infrastructure/ArtemisBankingPro.Infrastructure.Identity    -s src/Presentation/ArtemisBankingPro.WebApp
```

### Configuración

`appsettings.json` (en la Web App y en la Web API) incluye valores de desarrollo listos para ejecutar:

| Sección | Valor por defecto | Descripción |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | LocalDB, base `ArtemisBankingPro` | Datos del dominio (cuentas, préstamos, tarjetas, comercios) |
| `ConnectionStrings:IdentityConnection` | LocalDB, base `ArtemisBankingProIdentity` | Usuarios, roles y tokens de Identity |
| `JwtSettings` | Clave de desarrollo, 60 minutos | Tokens JWT de la Web API. Cambiar la clave en producción |
| `MailSettings` | `localhost:587`, sin credenciales | Servidor SMTP para correos de activación, restablecimiento y notificaciones |

Para usar otra base de datos o un servidor de correo real sin modificar el repositorio, usar `dotnet user-secrets`
(por ejemplo `dotnet user-secrets set "MailSettings:SmtpHost" "smtp.gmail.com" --project src/Presentation/ArtemisBankingPro.WebApp`).
Si el servidor de correo no está disponible, las operaciones se completan igualmente y se muestra una
advertencia indicando que el correo no pudo enviarse.

### Usuarios de prueba (seeding)

Estos usuarios se crean activos al iniciar la aplicación. Contraseña de todos: `123P@$$word!`

| Rol | Usuario | Correo | Acceso |
|---|---|---|---|
| Administrador | `admin` | admin@artemisbank.com | Web App y Web API |
| Cajero | `cajero` | cajero@artemisbank.com | Web App |
| Cliente | `cliente` | cliente@artemisbank.com | Web App (cuenta principal con RD$10,000.00) |
| Comercio | `comercio` | comercio@artemisbank.com | Web API / Hermes Pay (comercio "Tienda Demo") |

Web API: iniciar sesión con `POST /account/authenticate` usando el usuario y la contraseña, y enviar el token en el
encabezado `Authorization: Bearer {token}` (en Swagger, botón **Authorize**).

## Planificación (Sprints)

| Sprint | Fechas | Objetivo |
|---|---|---|
| Sprint 1 — Fundaciones | 3–4 dic | Solución, dominio, Identity, login, seguridad, logging, base de la API |
| Sprint 2 — Administrador y Cajero | 5 dic | Módulos completos del Administrador y del Cajero |
| Sprint 3 — Cliente, API y entrega | 6–7 dic | Módulos del Cliente, módulos de la API, Hermes Pay, pruebas y entrega |

El detalle de cada tarea y su responsable está en los
[Issues](https://github.com/Ronelmambru6/ArtemisBankingPro/issues) y
[Milestones](https://github.com/Ronelmambru6/ArtemisBankingPro/milestones) del repositorio.

## Flujo de trabajo con Git

- `main`: versión estable para entrega.
- `develop`: integración del sprint.
- Ramas por issue: `feature/<n°-issue>-descripcion-corta` (desde `develop`).
- Cada rama se integra a `develop` mediante Pull Request que cierre su issue (`Closes #n`).
- Al final de cada sprint se hace merge de `develop` a `main`.
