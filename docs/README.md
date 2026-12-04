# Directorio Comercial de Colombia — Documentación

Fuente principal del avance del proyecto. Estados: `PENDING`, `IN_PROGRESS`, `COMPLETED`, `BLOCKED`.

- Decisiones de producto: [architecture/product-decisions.md](architecture/product-decisions.md)
- Arquitectura: [architecture/system-architecture.md](architecture/system-architecture.md)
- Base de datos: [architecture/database-design.md](architecture/database-design.md)
- Seguridad: [architecture/security.md](architecture/security.md)
- Entorno de desarrollo: [development/setup.md](development/setup.md)
- Avance de implementación: [development/implementation-progress.md](development/implementation-progress.md)
- Arquitectura del frontend (estructura, convenciones, formularios): [development/frontend-architecture.md](development/frontend-architecture.md)
- Blog (formato de los artículos, indexación en PostgreSQL y búsqueda): [development/blog.md](development/blog.md)
- Migraciones de datos (lugares y blog, GitHub Actions): [../database/README.md](../database/README.md)
- Diseño de producto (identidad Nayuba, navegación, pantallas, sistema de diseño): [design/README.md](design/README.md)

## Índice de historias de usuario

| ID | Historia | Prioridad | Dependencias | Estado |
| --- | --- | --- | --- | --- |
| [US-001](user-stories/US-001-project-foundation.md) | Fundación del proyecto | P0 | — | COMPLETED |
| [US-002](user-stories/US-002-email-notifications.md) | Notificaciones por correo | P0 | US-001 | COMPLETED |
| [US-003](user-stories/US-003-local-authentication.md) | Registro e inicio de sesión con cuenta propia | P0 | US-001, US-002 | COMPLETED |
| [US-004](user-stories/US-004-email-verification-recovery.md) | Verificación de correo y recuperación de cuenta | P0 | US-003 | COMPLETED |
| [US-005](user-stories/US-005-external-authentication.md) | Autenticación externa (Google, Microsoft, Facebook) | P1 | US-003 | COMPLETED |
| [US-006](user-stories/US-006-profile-sessions.md) | Perfil, sesiones activas y eliminación de cuenta | P1 | US-003, US-004, US-005 | COMPLETED |
| [US-007](user-stories/US-007-colombia-geography.md) | Geografía de Colombia | P0 | US-001 | COMPLETED |
| [US-008](user-stories/US-008-admin-foundation.md) | Administración base: panel, usuarios y auditoría | P0 | US-003 | COMPLETED |
| [US-009](user-stories/US-009-categories.md) | Categorías comerciales jerárquicas | P0 | US-001, US-008 | COMPLETED |
| [US-010](user-stories/US-010-business-registration.md) | Registro de negocios | P0 | US-004, US-007, US-009 | COMPLETED |
| [US-011](user-stories/US-011-owner-business-management.md) | Gestión del negocio por el propietario | P0 | US-010 | COMPLETED |
| [US-012](user-stories/US-012-business-gallery.md) | Galería: logo, portada y fotografías | P1 | US-011 | COMPLETED |
| [US-013](user-stories/US-013-public-business-page.md) | Ficha pública del negocio | P0 | US-011, US-012 | COMPLETED |
| [US-014](user-stories/US-014-search-directory.md) | Buscador y directorio público | P0 | US-013 | COMPLETED |
| [US-015](user-stories/US-015-geo-search-map.md) | Búsqueda geográfica y mapa interactivo | P0 | US-014 | COMPLETED |
| [US-016](user-stories/US-016-reviews.md) | Reseñas y calificaciones | P0 | US-013 | COMPLETED |
| [US-017](user-stories/US-017-favorites.md) | Favoritos | P1 | US-013 | COMPLETED |
| [US-018](user-stories/US-018-reports-moderation.md) | Reportes y moderación | P0 | US-016, US-008 | COMPLETED |
| [US-019](user-stories/US-019-ownership-claims.md) | Reclamación de propiedad | P1 | US-010, US-008 | COMPLETED |
| [US-020](user-stories/US-020-billing-subscriptions.md) | Órdenes de cobro y planes de suscripción | P1 | US-011, US-008 | COMPLETED |
| [US-021](user-stories/US-021-featured-listings.md) | Negocios destacados | P1 | US-020, US-014 | COMPLETED |
| [US-022](user-stories/US-022-advertising.md) | Publicidad | P2 | US-020, US-014 | COMPLETED |
| [US-023](user-stories/US-023-seo.md) | SEO y URLs amigables | P1 | US-013, US-014 | COMPLETED |
| [US-024](user-stories/US-024-analytics.md) | Analítica de negocios | P1 | US-013, US-020 | COMPLETED |
| [US-025](user-stories/US-025-security-performance-hardening.md) | Endurecimiento de seguridad y rendimiento | P1 | US-001…US-024 | COMPLETED |

## Orden de implementación
US-001 → US-002 → US-003 → US-004 → US-005 → US-006 → US-007 → US-008 → US-009 → US-010 → US-011 →
US-012 → US-013 → US-014 → US-015 → US-016 → US-017 → US-018 → US-019 → US-020 → US-021 → US-022 →
US-023 → US-024 → US-025.
