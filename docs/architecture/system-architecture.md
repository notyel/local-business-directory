# Arquitectura del sistema

## 1. Estilo arquitectónico
Aplicación **ASP.NET Core MVC (.NET 10) monolítica, por capas y multiproyecto**, con renderizado en
servidor (Razor). El frontend MVC consume directamente las interfaces de la capa de servicios; **no
existe una API REST intermedia**. Flujo obligatorio:

```
Controller (Web) ──► IService (Application) ──► IRepository (Application) ◄── Repository (Infrastructure) ──► EF Core ──► PostgreSQL + PostGIS
```

Restricciones: sin MediatR/Mediator/Command Handlers, sin jQuery/Bootstrap/Font Awesome, sin SPA.

## 2. Proyectos

| Proyecto | Responsabilidad | Referencias |
| --- | --- | --- |
| `LocalBusinessDirectory.Domain` | Entidades, enumeraciones, reglas invariantes del dominio, utilidades puras (slugs, horarios). | NetTopologySuite |
| `LocalBusinessDirectory.Application` | Servicios (casos de uso), DTOs/modelos de entrada y salida, validaciones, reglas de negocio, interfaces de repositorios y de servicios externos (correo, archivos, reloj). | Domain |
| `LocalBusinessDirectory.Infrastructure` | `AppDbContext`, configuraciones EF, migraciones, repositorios, unidad de trabajo, envío de correo (outbox + SMTP), almacenamiento de archivos, trabajos en segundo plano, semillas. | Application, Domain |
| `LocalBusinessDirectory.Web` | Controladores MVC, vistas Razor, ViewModels, autenticación por cookies, autorización, middleware de seguridad, Tailwind CSS, JavaScript moderno (módulos ES). | Application, Infrastructure (solo para el registro de dependencias en `Program.cs`) |
| `LocalBusinessDirectory.UnitTests` | Pruebas unitarias de dominio y servicios. | Domain, Application |
| `LocalBusinessDirectory.IntegrationTests` | Pruebas de integración con PostgreSQL+PostGIS real y `WebApplicationFactory`. | Web, Infrastructure |

Regla de dependencias: los controladores nunca usan `AppDbContext` ni repositorios; solo servicios.

## 3. Capa Application
- Cada módulo expone una interfaz `I<Modulo>Service` y su implementación `<Modulo>Service`.
- Los servicios devuelven `Result`/`Result<T>` (éxito o lista de errores por campo) para que los
  controladores trasladen los errores a `ModelState` sin excepciones de control de flujo.
- Las validaciones de entrada se declaran con DataAnnotations en los modelos de entrada y las reglas de
  negocio se validan en los servicios (duplicados, límites del plan, permisos de propiedad, etc.).
- `IUnitOfWork.SaveChangesAsync` confirma los cambios; los repositorios solo agregan/consultan.
- `IClock` da la hora actual en UTC (`ColombiaNow()`/`ColombiaToday()` la llevan a Colombia) y `ColombiaTime`
  (Domain) es la única conversión entre UTC y `America/Bogota`. Todo instante se guarda en UTC (`timestamptz`).
  El servidor debe tener datos de zona horaria (ICU en Windows, `tzdata` en Linux).

## 4. Capa Infrastructure
- **EF Core 10 + Npgsql** con NetTopologySuite (`geography(Point,4326)`), índices GiST, búsqueda de texto
  completo (`tsvector` generado con `unaccent` inmutable + índice GIN) e índices trigram.
- Convención de nombres `snake_case` en la base de datos.
- Interceptor de auditoría: `created_at`/`updated_at` automáticos y borrado lógico (`is_deleted`) con
  filtros globales.
- Data Protection: llaves persistidas en la base de datos.
- `BackgroundService`s: despacho del outbox de correo, expiración de suscripciones/destacados/anuncios,
  avisos de vencimiento y limpieza de sesiones/tokens caducados.

## 5. Capa Web
- Controladores MVC con rutas en español (atributos): público (`Home`, `Search` —buscador, categorías y
  páginas de aterrizaje `/directorio/...`—, `Businesses`, `Geo`, `Seo`, `Tracking`, `Error`), cuenta
  (`Account`, `ExternalAuth`, `Profile`), usuario (`MyBusinesses`, `Engagement` —reseñas, favoritos, reportes
  y reclamaciones—, `Billing`) y área `Admin` (`Dashboard`, `Users`, `Businesses`, `Reviews`, `Reports`,
  `Claims`, `Categories`, `Billing`, `Ads`, `Audit`).
- Vistas Razor con layout único, componentes reutilizables mediante *partial views* y *tag helpers*.
- Actualizaciones parciales con `fetch()` que devuelve *partial views* (búsqueda geográfica, favoritos,
  reseñas); siempre con token antifalsificación.
- Tailwind CSS v4 compilado con el CLI oficial (`npm run build:css`) hacia `wwwroot/css/site.css`.
- JavaScript en módulos ES sin dependencias (`wwwroot/js/*.js`).

## 6. Integraciones externas
| Servicio | Uso | Configuración |
| --- | --- | --- |
| Google Maps JavaScript API | Mapas y marcadores | `GoogleMaps:ApiKey` |
| Google Places API (Autocomplete) | Direcciones en el registro | misma clave |
| Google / Microsoft / Facebook OAuth 2.0 / OIDC | Inicio de sesión externo | `Authentication:<Proveedor>:ClientId/ClientSecret` |
| SMTP | Correo transaccional | `Email:Smtp:*`; sin SMTP se escriben `.eml` en `App_Data/mail` |

Cada proveedor externo solo se registra si su configuración existe.

## 7. Servicios de la capa Application
`IAuthService`, `IAccountRecoveryService`, `IExternalAuthService`, `IProfileService`, `IAdminUserService`,
`IAuditService`, `IAdminDashboardService`, `IMaintenanceService`, `IGeographyService`, `ICategoryService`,
`IBusinessService`, `IGalleryService`, `IDirectoryService`, `IReviewService`, `IFavoriteService`,
`IReportService`, `IModerationService`, `IOwnershipClaimService`, `IPlanLimitService`, `IBillingService`,
`IPlanAdminService`, `IAdvertisingService`, `IAnalyticsService`, `ISeoService`, `IEmailQueue`.

## 8. Rendimiento
- `IMemoryCache` para catálogos (categorías, departamentos, municipios, planes).
- Consultas con proyección y `AsNoTracking`, paginación por página/tamaño con límites.
- Compresión de respuestas (Brotli/Gzip), caché de archivos estáticos con versión (`asp-append-version`).
- Imágenes con `loading="lazy"` y dimensiones declaradas.

## 9. Entornos y ejecución
- Base de datos de desarrollo: PostgreSQL 17 + PostGIS 3.7 portable en `.tools/` (puerto 5433), ver
  `docs/development/setup.md`.
- Las migraciones se aplican con `dotnet ef database update` o automáticamente al iniciar en desarrollo
  (`Database:MigrateOnStartup`).
