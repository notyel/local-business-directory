# Diseño de base de datos

Motor: **PostgreSQL 17 + PostGIS 3.7**. ORM: **EF Core 10 (Npgsql + NetTopologySuite)**.
Convención: tablas y columnas en `snake_case`; claves `uuid` (v7, ordenables) salvo catálogos con
código natural (DANE) y tablas de alto volumen (`bigint identity`). Fechas en `timestamptz` (UTC).

Extensiones: `postgis`, `unaccent`, `pg_trgm`. Función `f_unaccent(text)` inmutable para índices.

## 1. Identidad y seguridad

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `users` | id, email, normalized_email, display_name, email_verified_at, status (`Active`,`Blocked`,`Deleted`), security_stamp, failed_login_count, lockout_count, lockout_end, last_login_at, created_at, updated_at | único `normalized_email` |
| `password_credentials` | user_id (PK/FK), password_hash, updated_at | 1:1 con users |
| `external_logins` | id, user_id, provider, provider_key, provider_email, created_at, last_used_at | único (provider, provider_key) |
| `user_sessions` | id, user_id, created_at, last_seen_at, expires_at, revoked_at, revoked_reason, ip_address, user_agent, is_persistent, auth_method | índice (user_id, revoked_at) |
| `user_tokens` | id, user_id, purpose (`EmailVerification`,`PasswordReset`), token_hash, expires_at, consumed_at, created_at | único token_hash |
| `roles` | id, name | único name |
| `user_roles` | user_id, role_id | PK compuesta |
| `login_attempts` | id (bigint), normalized_email, user_id?, ip_address, succeeded, failure_reason, occurred_at | índice (normalized_email, occurred_at) |
| `audit_logs` | id (bigint), user_id?, action, entity_type, entity_id, details (jsonb), ip_address, occurred_at | índice occurred_at |
| `data_protection_keys` | id, friendly_name, xml | — |

## 2. Geografía y clasificación

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `departments` | code (PK, DANE 2 dígitos), name, slug, location `geography(Point)` | único slug |
| `municipalities` | code (PK, DANE 5 dígitos), department_code (FK), name, slug, kind, location `geography(Point)` | único (department_code, slug); GiST location |
| `categories` | id, parent_id? (FK self), name, slug, description, icon, sort_order, is_active, created_at, updated_at | único slug; jerarquía de 2 niveles |

## 3. Negocios

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `businesses` | id, owner_id (FK users), name, normalized_name, slug, short_description, description, search_keywords (categorías y servicios), primary_category_id, municipality_code, address, neighborhood, location `geography(Point,4326)`, phone, whatsapp (E.164), email, website, facebook_url, instagram_url, tiktok_url, x_url, youtube_url, logo_key?, cover_key? (denormalizados desde `business_images`), status (`Published`,`UnderReview`,`Unpublished`,`Suspended`), status_reason, is_verified, verified_at, rating_average, review_count, favorite_count, search_vector (tsvector generado y almacenado: nombre=A, descripción corta + palabras clave=B, descripción=C), is_deleted, deleted_at, created_at, updated_at, published_at | único slug; GiST location; GIN search_vector; GIN trigram normalized_name; índices (status, municipality_code), (primary_category_id) |
| `business_categories` | business_id, category_id | PK compuesta (categorías secundarias, máx. 3) |
| `business_slug_history` | old_slug (PK), business_id, created_at | redirección 301 |
| `business_hours` | id, business_id, day_of_week, opens_at (time), closes_at (time) | índice business_id; intervalos que cruzan medianoche permitidos |
| `business_hour_exceptions` | id, business_id, date, is_closed, opens_at?, closes_at?, note | único (business_id, date) |
| `business_services` | id, business_id, name, description, price_from?, sort_order | — |
| `business_images` | id, business_id, kind (`Logo`,`Cover`,`Gallery`), storage_key, content_type, size_bytes, caption, sort_order, created_at | índice (business_id, kind) |

## 4. Interacción y moderación

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `reviews` | id, business_id, user_id, rating (1–5, CHECK), comment, status (`Published`,`Hidden`), moderation_note, created_at, updated_at, edited_at | único (business_id, user_id) |
| `favorites` | user_id, business_id, created_at | PK compuesta |
| `reports` | id, target_type (`Business`,`Review`), business_id?, review_id?, reporter_id, reason, details, status (`Open`,`Resolved`,`Dismissed`), resolved_by_id?, resolved_at?, resolution_note, created_at | índice (status, created_at); únicos parciales `ux_reports_open_business` (reporter_id, business_id) y `ux_reports_open_review` (reporter_id, review_id) para reportes abiertos |
| `ownership_claims` | id, business_id, claimant_id, position, contact_phone, evidence, status (`Pending`,`Approved`,`Rejected`), reviewed_by_id?, reviewed_at?, review_note, created_at | único parcial (business_id, claimant_id) pendientes |

## 5. Monetización

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `subscription_plans` | id, code, name, description, monthly_price_cop, max_gallery_photos, max_services, includes_analytics, search_boost, is_default, is_active, sort_order | único code |
| `business_subscriptions` | id, business_id, plan_id, months, starts_at?, ends_at?, status (`PendingPayment`,`Active`,`Expired`,`Cancelled`), order_id, expiry_notified_at?, created_at | índice (business_id, status) |
| `featured_offers` | id, name, scope (`National`,`Department`,`Municipality`), duration_days, price_cop, is_active | — |
| `featured_listings` | id, business_id, offer_id, scope, department_code?, municipality_code?, starts_at?, ends_at?, status, order_id, created_at | índice (status, ends_at) |
| `ad_campaigns` | id, advertiser_business_id?, advertiser_name, title, body, image_key?, target_url, slot (`HomeBanner`,`SearchResults`,`BusinessDetail`), department_code?, category_id?, starts_at, ends_at, status (`Draft`,`Active`,`Paused`,`Ended`), impressions, clicks, price_cop?, order_id?, created_at, updated_at | índice (slot, status, starts_at, ends_at) |
| `billing_orders` | id, number (secuencia `billing_order_numbers`, se muestra como `ORD-000001`), user_id, business_id?, kind (`Subscription`,`Featured`,`Advertising`), description, amount_cop, status (`Pending`,`Paid`,`Cancelled`), payment_method?, payment_reference?, paid_at?, confirmed_by_id?, notes, created_at | único number |

## 6. Analítica y notificaciones

| Tabla | Columnas principales | Restricciones / índices |
| --- | --- | --- |
| `business_events` | id (bigint), business_id, type (`View`,`PhoneClick`,`WhatsAppClick`,`WebsiteClick`,`DirectionsClick`,`EmailClick`,`SearchImpression`), visitor_hash, user_id?, occurred_at | índice (business_id, occurred_at) |
| `email_messages` | id, to_address, subject, html_body, text_body, status (`Pending`,`Sent`,`Failed`), attempts, last_error, next_attempt_at, created_at, sent_at | índice (status, next_attempt_at) |

## 7. Reglas transversales
- **Borrado lógico** en `businesses` (filtro global `is_deleted = false`). Usuarios: estado `Deleted` +
  anonimización. Las reseñas, favoritos y reportes de un usuario eliminado se eliminan/anonimizan.
- **Auditoría**: `created_at`/`updated_at` gestionados por interceptor; acciones administrativas en
  `audit_logs`.
- **Contadores desnormalizados** (`rating_average`, `review_count`, `favorite_count`) recalculados en la
  misma transacción de la operación que los modifica.
- **Migraciones**: una migración inicial con todo el esquema + SQL explícito para extensiones, la función
  `f_unaccent` y la columna generada `search_vector`. La semilla de geografía (DIVIPOLA), categorías,
  roles, planes y ofertas se aplica en el arranque mediante `DatabaseSeeder` (idempotente).

## 8. Notas de implementación
- Las claves `uuid` se generan en el dominio (UUID v7) y EF Core las configura con `ValueGeneratedNever`.
- Migración: `src/LocalBusinessDirectory.Infrastructure/Persistence/Migrations/*_InitialCreate.cs` (incluye la
  creación de `public.f_unaccent` antes de las tablas).
- Índices espaciales: `ix_businesses_location` y `ix_municipalities_location` (GiST); su uso en consultas
  `ST_DWithin` está verificado por prueba automatizada.
- Tabla `data_protection_keys`: llaves de ASP.NET Core Data Protection (cookies y tokens antifalsificación).
