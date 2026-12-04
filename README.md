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

1. Configurar las cadenas de conexión, JWT y correo en `appsettings.Development.json`
   de `ArtemisBankingPro.WebApp` y `ArtemisBankingPro.WebApi` (no subir secretos al repositorio).
2. Aplicar las migraciones:
   ```bash
   dotnet ef database update -p src/Infrastructure/ArtemisBankingPro.Infrastructure.Persistence -s src/Presentation/ArtemisBankingPro.WebApp
   dotnet ef database update -p src/Infrastructure/ArtemisBankingPro.Infrastructure.Identity    -s src/Presentation/ArtemisBankingPro.WebApp
   ```
3. Ejecutar:
   ```bash
   dotnet run --project src/Presentation/ArtemisBankingPro.WebApp
   dotnet run --project src/Presentation/ArtemisBankingPro.WebApi   # Swagger en /swagger
   ```
4. Pruebas: `dotnet test`

### Usuarios de prueba (seeding)

| Rol | Usuario | Contraseña |
|---|---|---|
| Administrador | _pendiente_ | _pendiente_ |
| Cajero | _pendiente_ | _pendiente_ |
| Cliente | _pendiente_ | _pendiente_ |
| Comercio | _pendiente_ | _pendiente_ |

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
