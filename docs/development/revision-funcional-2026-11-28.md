# Revisión funcional — 2026-11-28

## Implementado en esta iteración
| Tema | Resultado |
| --- | --- |
| Búsqueda avanzada | Vista propia `/buscar/avanzada` (`Views/Search/Advanced.cshtml`), precargada con la búsqueda actual; envía a `/buscar`. |
| Área de usuario | `_AccountLayout`: menú lateral izquierdo (barra deslizable en móvil) y contenido al centro en perfil, seguridad, reseñas, favoritos, pagos, mis negocios y eliminar cuenta. |
| Correo | Nuevo proyecto `LocalBusinessDirectory.Mailing`, extraído de `Nakanaba.Services.Mailing`: plantillas incrustadas con colores y textos de Nayuba, valores codificados en HTML, versión en texto plano y SMTP con MailKit (`SmtpSettings`, con la misma forma que en Nakanaba). La configuración SMTP está en `appsettings.json` y `appsettings.Development.json`. |
| Fotos de la experiencia | Hasta 4 fotos por reseña (JPEG/PNG/WebP de hasta 5 MB, validadas por firma), con vista previa, opción de quitarlas y limpieza del almacenamiento. |
| Calificaciones destacadas | Resumen al estilo Mercado Libre: promedio, distribución, % que lo recomienda, galería "Fotos de clientes" con visor, opiniones destacadas (la positiva y la crítica más útiles) y filtro "Con fotos". |
| Cercanos | La ficha del negocio muestra "Negocios cerca de…" y "Lugares de interés", con enlace al mapa ordenado por distancia. |
| Concurrencia | `xmin` como token optimista en `Business` y `BillingOrder`, favoritos idempotentes, contadores recalculados con bloqueo de fila, carreras resueltas en el registro (mismo correo o mismo slug) y en la confirmación de pagos, outbox con `FOR UPDATE SKIP LOCKED` y un filtro web que convierte los conflictos en 409 o en un aviso. |

## Pendientes recomendados (por prioridad)
1. **Alta — privacidad de fotos:** quitar los metadatos EXIF (pueden traer el GPS de quien sube la foto), redimensionar y generar miniaturas.
2. **Alta — fotos ocultas:** al ocultar una reseña por moderación, sus fotos siguen accesibles por URL directa en `/media`.
3. **Alta — respuestas del propietario** a las reseñas.
4. **Alta — pasarela de pago** (Wompi, PayU o Mercado Pago); hoy los pagos se confirman a mano.
5. **Media — votos "¿Te fue útil?"** en las reseñas, para afinar las opiniones destacadas.
6. **Media — preguntas y respuestas** en la ficha, y reporte de fotos individuales.
7. **Media — preferencias y baja de correos** (Ley 1581 de 2012) y centro de notificaciones.
8. **Media — almacenamiento en la nube** (S3 o Blob) y caché distribuida, para poder correr varias instancias.
9. **Media — autocompletado** de negocios y categorías en el buscador.
10. **Baja — código QR** para pedir reseñas en el local, "vistos recientemente" y búsquedas guardadas.

## Deuda técnica
- **Aplicación de métricas (proyecto aparte):** una app propia para lanzar escenarios de carga y concurrencia contra Nayuba (registros, reseñas, favoritos, pagos, despacho de correo) y ver sus métricas: latencia p50/p95, errores, conflictos detectados y correos enviados. Las protecciones de concurrencia ya están en el código; falta esa herramienta para medirlas. Se eliminaron las pruebas de concurrencia del proyecto de pruebas.

## Defectos encontrados (sin corregir)
- La cabecera desborda en horizontal unos 120 px a 1280 px de ancho con la sesión iniciada (menú de usuario).
- Los módulos JS importados (`core/*.js`, `features/*.js`) no llevan versión: tras un despliegue, el navegador puede seguir usando la copia vieja.
- Dos pruebas estaban rotas desde el commit `a66563a` por cambios de texto ("(editada)" y "Destacados"); ya están corregidas.
