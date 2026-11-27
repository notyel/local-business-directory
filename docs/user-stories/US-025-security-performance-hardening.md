# US-025 · Endurecimiento de seguridad y rendimiento

**Prioridad:** P1 · **Dependencias:** US-001…US-024 · **Actor:** equipo de desarrollo

## Descripción
Como responsable técnico quiero que la aplicación aplique encabezados de seguridad, caché y compresión, y
que sus páginas sean accesibles y rápidas.

## Objetivo y valor de negocio
Reducir riesgos y mejorar el rendimiento percibido (impacta SEO y conversión).

## Contexto y alcance
- Middleware de encabezados: CSP con *nonce*, `nosniff`, `Referrer-Policy`, `frame-ancestors 'none'`,
  `Permissions-Policy`, HSTS (producción).
- Compresión Brotli/Gzip, caché de estáticos (1 año con versión), `IMemoryCache` para catálogos.
- Revisión de consultas: proyecciones, `AsNoTracking`, índices.
- Accesibilidad básica: etiquetas, foco visible, contraste, `alt` en imágenes, navegación por teclado.
- Limpieza programada: sesiones y tokens vencidos.

## Reglas de negocio
- Ninguna página pública ejecuta scripts en línea sin *nonce*.

## Criterios de aceptación
1. Toda respuesta HTML incluye los encabezados de seguridad (probado en integración).
2. Los archivos CSS/JS se sirven comprimidos y con `Cache-Control` largo cuando tienen versión.
3. La limpieza elimina sesiones vencidas hace más de 30 días y tokens consumidos/vencidos.

## Validaciones y escenarios alternativos
- Clave de Google Maps configurada → la CSP permite sus dominios.

## Requisitos técnicos
Middleware propio, `ResponseCompression`.

## Seguridad
Ver `docs/architecture/security.md`.

## Tareas
- [x] Middleware de encabezados y CSP.
- [x] Compresión y caché.
- [x] Limpieza programada.
- [x] Pruebas.
