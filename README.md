# Directorio Comercial de Colombia

Aplicación ASP.NET Core MVC (.NET 10) monolítica por capas para descubrir, registrar y calificar negocios en
toda Colombia, con PostgreSQL + PostGIS, Tailwind CSS y autenticación propia.

- Documentación, índice de historias y estado: [docs/README.md](docs/README.md)
- Puesta en marcha: [docs/development/setup.md](docs/development/setup.md)
- Avance, pruebas y limitaciones: [docs/development/implementation-progress.md](docs/development/implementation-progress.md)

```
src/
  LocalBusinessDirectory.Domain          Entidades y reglas puras
  LocalBusinessDirectory.Application     Servicios (casos de uso), validaciones, contratos de repositorios
  LocalBusinessDirectory.Infrastructure  EF Core + PostGIS, repositorios, migraciones, correo, archivos
  LocalBusinessDirectory.Web             Controladores MVC, vistas Razor, Tailwind, JavaScript
tests/
  LocalBusinessDirectory.UnitTests
  LocalBusinessDirectory.IntegrationTests (PostgreSQL real)
```
