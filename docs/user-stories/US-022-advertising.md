# US-022 · Publicidad

**Prioridad:** P2 · **Dependencias:** US-020, US-014 · **Actor:** administrador, visitante

## Descripción
Como administrador quiero publicar campañas de anuncios en espacios del sitio, segmentadas por
departamento o categoría, y medir su desempeño.

## Objetivo y valor de negocio
Fuente de ingresos por publicidad para anunciantes (negocios del directorio o externos).

## Contexto y alcance
- Campañas: anunciante (negocio del directorio o nombre externo), título, texto, imagen opcional, URL de
  destino, espacio (`HomeBanner`, `SearchResults`, `BusinessDetail`), segmentación opcional por
  departamento y categoría, vigencia, estado, valor y orden de cobro opcional.
- Selección del anuncio por espacio y contexto (rotación aleatoria entre los que aplican).
- Conteo de impresiones y clics (redirección `/anuncios/{id}/clic` que registra y redirige).
- Reporte de desempeño (impresiones, clics, CTR).

## Reglas de negocio
- Solo campañas `Active` dentro de su vigencia.
- La segmentación vacía aplica a todo el país/todas las categorías.
- Si la campaña tiene orden de cobro, solo puede activarse cuando la orden está `Paid`.
- URL de destino `https` obligatoria.

## Criterios de aceptación
1. Un anuncio segmentado a Bolívar aparece en búsquedas en Bolívar y no en Antioquia.
2. Cada visualización incrementa impresiones; el clic incrementa clics y redirige a la URL.
3. Una campaña fuera de vigencia no se muestra y el trabajo diario la marca `Ended`.
4. Los anuncios se identifican como "Publicidad".

## Validaciones y escenarios alternativos
- Fecha final anterior a la inicial → error.

## Requisitos técnicos
`IAdvertisingService`, parcial `_AdSlot`.

## Seguridad
Enlaces con `rel="sponsored noopener"`; redirección solo a la URL almacenada (sin redirección abierta).

## Tareas
- [x] Entidad y servicio.
- [x] CRUD administrativo y reporte.
- [x] Componente de espacio publicitario y clic.
- [x] Pruebas.
