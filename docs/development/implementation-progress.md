# Avance de implementación

Última actualización: 2026-11-27. Estado: **todas las historias en `COMPLETED`**.

## Resumen de verificación

| Verificación | Resultado |
| --- | --- |
| `dotnet build` (6 proyectos) | 0 errores, 0 advertencias |
| Pruebas unitarias (`LocalBusinessDirectory.UnitTests`) | 65 / 65 aprobadas |
| Pruebas de integración con PostgreSQL 17 + PostGIS 3.7 reales (`LocalBusinessDirectory.IntegrationTests`) | 85 / 85 aprobadas |
| Migración `InitialCreate` aplicada en base de datos limpia | OK (extensiones `postgis`, `unaccent`, `pg_trgm`; función `f_unaccent`; `tsvector` generado) |
| Semilla DIVIPOLA | 33 departamentos, 1.122 municipios |
| Verificación manual en navegador | Registro → verificación por enlace del correo → alta de negocio por formulario (selector dependiente departamento/municipio) → búsqueda sin tildes → ficha pública → panel de administración; sin errores de consola ni de CSP |

## Historias y evidencia de pruebas

| ID | Historia | Pruebas automatizadas principales |
| --- | --- | --- |
| US-001 | Fundación | `FoundationTests` (health, 404 propio, extensiones, semilla), `PagesTests` |
| US-002 | Correo | `FoundationTests.Email_*`, `EmailMessageTests`, `EmailTemplateTests` |
| US-003 | Cuenta propia | `AuthenticationTests` (hash PBKDF2, cookie `__Host-` segura, mensajes genéricos, bloqueo, revocación, fijación de sesión, CSRF, redirección abierta), `RateLimitTests`, `PasswordTests`, `UserLockoutTests` |
| US-004 | Verificación y recuperación | `AuthenticationTests.Email_verification_*`, `Expired_*`, `Forgot_password_*`, `SecureTokenTests` |
| US-005 | Autenticación externa | `ExternalAuthAndAdminTests` (creación, vinculación segura, bloqueo, desvinculación), `ExternalProviderTests` (botón condicional, desafío OAuth con PKCE y `state`) |
| US-006 | Perfil y sesiones | `AuthenticationTests.Changing_password_*`, `Session_list_*`, `Deleting_account_*`, `SessionCacheTests` |
| US-007 | Geografía | `FoundationTests.Divipola_*`, `Nearest_municipality_*`, `Municipality_selector_*`, `GeoPointTests` |
| US-008 | Administración base | `ExternalAuthAndAdminTests.Admin_area_*`, `Blocking_user_*`, `Last_admin_*`, `Granting_admin_*` |
| US-009 | Categorías | `BusinessTests.Category_*` |
| US-010 | Registro de negocios | `BusinessTests.Registering_*`, `Form_validation_*`, `Same_name_*`, `Same_phone_*`, `Unverified_*`, `PagesTests.Users_can_register_at_most_ten_*`, `ContactValidationTests` |
| US-011 | Gestión del propietario | `BusinessTests.Non_owner_*`, `Renaming_*`, `Weekly_hours_*`, `Services_*`, `OpeningHoursTests` |
| US-012 | Galería | `BusinessTests.Gallery_*`, `ImageSignatureTests` |
| US-013 | Ficha pública | `BusinessTests.Public_page_*`, `Weekly_hours_*` (estado abierto/cerrado en hora de Bogotá) |
| US-014 | Buscador | `SearchAndMonetizationTests.Full_text_*`, `Parent_category_*`, `Open_now_*`, `SearchRulesTests` |
| US-015 | Búsqueda geográfica | `SearchAndMonetizationTests.Geo_search_*`, `Geography_queries_use_the_gist_index`, `Map_view_*` |
| US-016 | Reseñas | `EngagementTests.Reviews_*`, `Unverified_users_cannot_review_*` |
| US-017 | Favoritos | `EngagementTests.Favorites_*` |
| US-018 | Reportes y moderación | `EngagementTests.Reports_moderation_and_audit`, `Approving_under_review_*` |
| US-019 | Reclamaciones | `EngagementTests.Ownership_claim_*` |
| US-020 | Órdenes y suscripciones | `SearchAndMonetizationTests.Subscription_order_*`, `Cancelling_an_order_*` |
| US-021 | Destacados | `SearchAndMonetizationTests.Municipal_featured_*` |
| US-022 | Publicidad | `SearchAndMonetizationTests.Ads_*` |
| US-023 | SEO | `SearchAndMonetizationTests.Sitemap_robots_and_directory_landing_pages`, `BusinessTests.Public_page_*` (JSON-LD, canonical) |
| US-024 | Analítica | `EngagementTests.Analytics_*`, `Search_impressions_*` |
| US-025 | Seguridad y rendimiento | `FoundationTests.Html_responses_include_security_headers_*`, `Versioned_static_assets_*`, limpieza en `MaintenanceService` (ejecutada en `Subscription_order_*` y `Ads_*`) |

## Decisiones técnicas relevantes tomadas durante la implementación
1. **Claves generadas en el dominio**: las entidades usan UUID v7 creados en el constructor; EF Core se
   configura con `ValueGeneratedNever` para que las entidades hijas nuevas agregadas a colecciones cargadas
   se inserten (y no se traten como existentes).
2. **Coordenadas**: PostGIS no ofrece `ST_X/ST_Y` sobre `geography`; las consultas proyectan el `Point` y
   las coordenadas se leen en memoria.
3. **Búsqueda de texto**: columna `search_vector` generada (`STORED`) con pesos A/B/C sobre nombre,
   descripción corta + palabras clave (categorías y servicios) y descripción; `f_unaccent` inmutable;
   coincidencia parcial adicional con `ILIKE` sobre `normalized_name` (índice GIN trigram).
4. **Token CSRF**: `AntiforgeryFormTagHelper` agrega el token a todo formulario POST local, porque el
   `FormTagHelper` nativo no lo hace cuando el `action` es explícito. La validación es global
   (`AutoValidateAntiforgeryToken`).
5. **Codificación HTML**: `WebEncoderOptions` permite todo Unicode (tildes y ñ legibles); los caracteres
   especiales de HTML se siguen codificando.
6. **Cultura**: los formularios se interpretan con cultura invariante (punto decimal en coordenadas) y la
   presentación usa `es-CO` de forma explícita.
7. **Reloj inyectable** (`IClock`): permite probar horarios en hora de Colombia, vencimientos y tokens.
8. **Paquetes**: .NET 10 con EF Core/Npgsql 10.0.x (las versiones 11 requieren .NET 11).
9. **Buenas prácticas .NET** (skill `.claude/skills/dotnet-best-practices`): dependencias con comprobación de
   nulos, `ConfigureAwait(false)` fuera de la capa Web, mensajes en `Resources/*.resx` (`ErrorMessages`,
   `LogMessages`, `UserMessages`), opciones tipadas y validadas al arrancar, y documentación XML obligatoria en
   `src` (CS1591 es error). No se aplica el patrón mediador ni manejadores de comandos, por decisión del proyecto.
10. **Pruebas**: MSTest (con sus propias aserciones, `Assert`) y Moq. No se usan librerías de pago; ver `AGENTS.md`.

## Limitaciones conocidas
- **Pagos**: no hay pasarela en línea; las órdenes se pagan por transferencia y un administrador confirma
  el pago (decisión de alcance, ver `product-decisions.md`).
- **Google Maps / Places y OAuth**: requieren claves propias. Sin clave, la aplicación funciona con
  coordenadas manuales y oculta los mapas. El desafío OAuth (redirección con PKCE y `state`) está probado;
  el intercambio real con Google/Microsoft/Facebook no se probó por no contar con credenciales.
- **SMTP**: el envío real por SMTP no se probó; se verificó el outbox y la escritura de `.eml`.
- **Caché de validación de sesión**: es por instancia (30 s). En un despliegue con varias instancias, una
  revocación puede tardar hasta 30 s en aplicarse en las demás.
- **Imágenes**: se validan por firma y tamaño, pero no se redimensionan ni se convierten.
- **Llaves de Data Protection**: se guardan en la base de datos sin cifrado adicional; en producción se
  recomienda `ProtectKeysWithCertificate`.
