# Versiones de dependencias

Revisado el 2026-12-15 contra los registros oficiales de .NET y NuGet. Las versiones y huellas exactas de todos los paquetes, también los indirectos, están en los `packages.lock.json`.

| Componente | Versión | Publicada |
|---|---|---|
| .NET SDK / runtime | 10.0.405 / 10.0.16 (LTS, soporte hasta 2028-11-14) | 2026-12-08 |
| Microsoft.EntityFrameworkCore.SqlServer | 10.0.16 | 2026-12-08 |
| Microsoft.EntityFrameworkCore.Sqlite | 10.0.16 | 2026-12-08 |
| Microsoft.AspNetCore.Mvc.Testing (pruebas) | 10.0.16 | 2026-12-08 |
| xunit.v3 (pruebas) | 4.0.3 | 2026-11-09 |
| SQL Server (imagen) | 2025-CU11-GDR1-ubuntu-24.04 | — |
| actions/checkout | 7.0.1 | 2026-07-17 |
| actions/setup-dotnet | 6.1.0 | 2026-11-02 |

**Excepción a la regla de 2 semanas:** .NET 10.0.16 tiene una semana de publicado, pero es un parche de seguridad. EF Core y Mvc.Testing van en la misma versión.

**Por qué no .NET 11:** es la versión más nueva, pero no es LTS.

**Vulnerabilidades:** la restauración revisa los paquetes directos e indirectos (`NuGetAuditMode=all`) y las advertencias detienen la compilación. Al 2026-12-15 no reporta ninguna.

**No se agregaron:** FluentValidation, Swashbuckle, Polly ni AutoMapper. La plataforma ya cubre lo que este proyecto necesita.
