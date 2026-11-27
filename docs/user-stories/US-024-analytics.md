# US-024 · Analítica de negocios

**Prioridad:** P1 · **Dependencias:** US-013, US-020 · **Actor:** propietario, administrador

## Descripción
Como propietario quiero conocer cuántas personas ven mi ficha y cuántas me contactan; como administrador
quiero estadísticas globales del directorio.

## Objetivo y valor de negocio
Demostrar el valor del directorio a los negocios y motivar la mejora a planes pagos.

## Contexto y alcance
- Eventos: vista de ficha, impresión en resultados, clic en teléfono, WhatsApp, sitio web, correo y
  "cómo llegar" (enlace de seguimiento `POST` con `navigator.sendBeacon`).
- Identificador anónimo de visitante: cookie aleatoria esencial (`lbd.vid`) + HMAC; nunca IP en claro.
- Deduplicación: una vista por visitante y negocio cada 30 minutos.
- Exclusión: visitas del propietario y de bots conocidos (User-Agent).
- Panel del propietario: últimos 7/30/90 días, totales y serie diaria. Plan Gratis: totales de 30 días;
  planes con `includes_analytics`: serie diaria, desglose por tipo y 90 días.
- Panel administrativo: negocios nuevos, usuarios nuevos, reseñas, vistas totales por día y top 10
  negocios más vistos.
- Retención: eventos crudos 13 meses (limpieza diaria).

## Reglas de negocio
- Solo el propietario o un administrador ve las estadísticas de un negocio.

## Criterios de aceptación
1. Dos vistas del mismo visitante en 30 minutos cuentan como una.
2. Un clic en WhatsApp registra el evento y no bloquea la navegación.
3. El propietario con plan Gratis no ve la serie diaria; con Profesional sí.
4. Las vistas del propietario no se cuentan.

## Validaciones y escenarios alternativos
- Tipo de evento inválido → 400.

## Requisitos técnicos
`IAnalyticsService`, índice (business_id, occurred_at), gráficos SVG renderizados en servidor.

## Seguridad
Datos anonimizados, CSRF exento solo para el *beacon* con validación de origen y limitación de
peticiones.

## Tareas
- [x] Entidad y servicio.
- [x] Registro de eventos y beacon.
- [x] Paneles de propietario y administrador.
- [x] Pruebas.
