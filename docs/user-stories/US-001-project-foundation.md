# US-001 · Fundación del proyecto

**Prioridad:** P0 · **Dependencias:** ninguna · **Actor:** equipo de desarrollo

## Descripción
Como equipo de desarrollo quiero una solución multiproyecto por capas, con persistencia en PostgreSQL +
PostGIS y frontend Razor + Tailwind, para construir el directorio sobre una base estable.

## Objetivo y valor de negocio
Establecer la arquitectura Controller → Service → Repository, la base de datos y el sistema visual que
usarán todas las historias, evitando retrabajos.

## Contexto y alcance
- Solución `LocalBusinessDirectory.slnx` con proyectos Domain, Application, Infrastructure, Web,
  UnitTests e IntegrationTests (.NET 10).
- `AppDbContext` con Npgsql + NetTopologySuite, convención `snake_case`, interceptor de auditoría,
  borrado lógico, migración inicial y semillas idempotentes.
- Layout Razor responsive, Tailwind CSS v4 compilado, módulo JS base (token CSRF para `fetch`).
- Manejo de errores (páginas 404/500), registro estructurado, *health check* de base de datos.

## Reglas de negocio
- Los controladores solo dependen de interfaces de servicios.
- Toda escritura pasa por `IUnitOfWork`.

## Criterios de aceptación
1. `dotnet build` compila la solución sin errores ni advertencias tratadas como errores.
2. `dotnet ef database update` crea el esquema con extensiones `postgis`, `unaccent`, `pg_trgm`.
3. La aplicación arranca y `/health` responde `Healthy` con la base de datos disponible.
4. Una ruta inexistente muestra la página 404 propia con el layout.
5. `npm run build:css` genera `wwwroot/css/site.css` minificado.
6. Las pruebas de integración crean una base de datos efímera, aplican migraciones y la eliminan.

## Validaciones y escenarios alternativos
- Base de datos no disponible: `/health` responde `Unhealthy` (503) y la aplicación registra el error.
- Excepción no controlada en producción: página 500 sin detalles técnicos.

## Requisitos técnicos
EF Core 10, Npgsql 10, NetTopologySuite, Tailwind CLI 4, MSTest, Moq, `Microsoft.AspNetCore.Mvc.Testing`.

## Seguridad
HTTPS obligatorio, HSTS fuera de desarrollo, secretos fuera del repositorio (`user-secrets`/variables).

## Tareas
- [x] Crear solución y proyectos con referencias por capa.
- [x] Configurar EF Core, PostGIS, convención de nombres, interceptores y migración inicial.
- [x] Configurar Tailwind CSS, layout, parciales de error y JS base.
- [x] Configurar health checks, logging y manejo de errores.
- [x] Infraestructura de pruebas de integración con PostgreSQL real.
