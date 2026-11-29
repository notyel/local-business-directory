# 03 · Pantallas principales

Cada pantalla se describe con la misma plantilla. Los nombres de componentes remiten a
[04-sistema-diseno.md](04-sistema-diseno.md). Las referencias visuales están en el lienzo de diseño (artboard indicado).

Convenciones comunes a todas las pantallas:

- **Carga:** Razor renderiza en servidor, así que la "carga" de página completa es la del navegador. Los skeletons solo
  se usan en fragmentos que se piden con `fetch` (resultados al cambiar filtros, mapa, autocompletado, galería).
- **Error de servidor:** página `/error/{code}` con ilustración, mensaje humano y acciones (Reintentar, Ir al inicio).
- **Error de fragmento:** alerta en línea dentro del contenedor, con botón Reintentar; el resto de la página sigue usable.
- **Sin JavaScript:** formularios y enlaces funcionan con navegación completa; el mapa muestra un enlace "Ver en Google Maps".

---

## 1. Página de inicio — `/` · artboards `Inicio-Desktop`, `Inicio-Mobile`

**Objetivo:** que el usuario busque en menos de 5 segundos o descubra algo cercano sin escribir.

**Distribución (de arriba abajo)**

1. Header (sin buscador compacto).
2. **Hero:** fondo blanco con un marco suave `sol-50` → titular `display` "Encuentra lo mejor cerca de ti", subtítulo de
   una línea, **Buscador principal** (lg) y fila de **atajos de categoría** (chips con icono: Restaurantes, Salud,
   Belleza, Talleres, Hoteles, Mascotas).
3. **Cerca de ti:** carrusel horizontal de tarjetas de negocio (abiertos ahora, por distancia). Requiere ubicación; si no
   hay, muestra la ciudad seleccionada.
4. **Destacados:** grilla de 3–4 tarjetas con insignia Destacado (inventario pago, identificado como tal).
5. **Explora por categoría:** grilla de tarjetas de categoría (14 categorías raíz de la semilla).
6. **Ciudades populares:** enlaces al directorio geográfico (SEO).
7. **Banda para negocios:** "¿Tienes un negocio? Haz que te encuentren" + botón rojo Registra tu negocio. Fondo
   `piedra-50`, una sola franja.
8. Footer.

**Jerarquía:** buscador > cerca de ti > destacados > categorías > resto.

**Acciones:** buscar, usar ubicación actual, elegir categoría, abrir negocio, guardar favorito, registrar negocio.

**Estados**
- *Vacío* (no hay negocios cerca): la sección "Cerca de ti" se reemplaza por un estado vacío compacto "Aún no hay
  negocios registrados cerca. Prueba otra ciudad" + selector de ciudad.
- *Carga:* "Cerca de ti" se pide tras obtener la geolocalización: 4 skeletons de tarjeta.
- *Error:* permiso de ubicación denegado → aviso informativo en línea "Activa tu ubicación o elige una ciudad" (no modal).

**Responsive:** en móvil el titular baja a 34 px, el buscador se apila (qué / dónde / botón ancho completo), los chips de
categoría se desplazan horizontalmente, "Cerca de ti" es carrusel con *scroll-snap*, destacados en una columna, categorías
en grilla de 2. En escritorio: hero de dos líneas centrado, buscador en una fila de 680 px, grillas de 4 columnas.

---

## 2. Buscador principal — componente en Inicio, header y `/buscar`

**Distribución:** contenedor `radius-xl`, borde `piedra-300`, sombra `shadow-md`:
`[🔍 ¿Qué buscas?] | [📍 Dónde · Cerca de mí ▾] [Buscar]`.

**Comportamiento**
- Campo **Qué**: autocompletado (fetch con *debounce* 200 ms, mínimo 2 caracteres) con tres grupos: Categorías,
  Negocios, Búsquedas recientes (localStorage). Navegable con flechas; patrón ARIA *combobox*.
- Campo **Dónde**: "Cerca de mí" (geolocalización) o municipio de la DIVIPOLA (autocompletado).
- **Buscar** primario amarillo, 52 px. Enter envía. Sin término → explora todos los negocios de la zona.
- En móvil, tocar el buscador abre una **vista de búsqueda a pantalla completa** (`<dialog>`) con recientes, categorías
  populares y "Usar mi ubicación".

**Estados:** sin coincidencias en autocompletado → "Buscar «término»" como única opción; error del autocompletado →
se oculta la lista y el formulario sigue funcionando por envío normal; geolocalización denegada → el campo Dónde muestra
"Elige una ciudad" con borde de advertencia.

---

## 3. Resultados con lista y mapa — `/buscar/resultados` · `Resultados-Desktop`, `Resultados-Mobile`

**Objetivo:** comparar opciones rápido y entender dónde están.

**Distribución escritorio (≥1024 px): vista dividida**

```
Header con buscador compacto
Barra de filtros: [Categoría ▾] [Distancia ▾] [Calificación 4+] [Abierto ahora] [Precio ▾] [Más filtros]   Orden: [Relevancia ▾]
┌──────────── Lista 56 % ─────────────┬────────── Mapa 44 % (sticky) ───────────┐
│ "128 resultados para «café» en ..." │                                          │
│ [Tarjeta horizontal] ×N             │   Pines + tarjeta flotante del negocio   │
│ Paginación                          │   [Buscar en esta zona]                  │
└─────────────────────────────────────┴──────────────────────────────────────────┘
```

- Hover en tarjeta ↔ pin activo (rojo) en el mapa, y viceversa.
- Mover el mapa no recarga: aparece el botón flotante **Buscar en esta zona**.
- Conmutador Lista / Dividida / Mapa en la barra (recordado en la URL `vista=`).
- Los destacados (máx. 2) se muestran arriba con insignia; la publicidad aparece como tarjeta "Publicidad" tras el 5.º
  resultado.

**Componentes:** barra de filtros (chips), tarjeta de negocio horizontal, mapa con pines y clúster, tarjeta flotante,
paginación, insignias.

**Jerarquía en la tarjeta:** foto → nombre → calificación y nº de reseñas → categoría · distancia → abierto/cerrado →
dirección corta → acciones (Guardar, Llamar).

**Acciones:** filtrar, ordenar, cambiar vista, abrir negocio, guardar, llamar, cómo llegar, buscar en esta zona.

**Estados**
- *Vacío:* ilustración + "No encontramos «término» cerca" + sugerencias: quitar filtros (botón por cada filtro activo),
  ampliar radio, ver categorías relacionadas.
- *Carga:* al cambiar filtros se reemplaza solo la lista por 6 skeletons (fetch del parcial `_Results`) y se atenúa el
  mapa; la URL se actualiza con `history.pushState`.
- *Error:* "No pudimos cargar los resultados" + Reintentar en el área de la lista; mapa sin cargar → placeholder
  `piedra-100` con enlace a Google Maps.

**Responsive móvil:** lista a pantalla completa; filtros en fila de chips desplazable + botón **Filtros** que abre un
bottom sheet con todos los filtros y botón "Mostrar 128 resultados". Botón flotante **Mapa** (pill Tinta, centrado
abajo) alterna a mapa de pantalla completa con un carrusel de tarjetas compactas en la parte inferior sincronizado con
los pines. Tablet: lista de 2 columnas, mapa por conmutador.

---

## 4. Exploración por categorías — `/categorias`, `/categorias/{slug}` · `Categorias`

**Distribución `/categorias`:** título + buscador de categorías (filtra en cliente) → grilla de tarjetas de categoría raíz
(icono en círculo `sol-100`, nombre, nº de negocios) → cada tarjeta despliega subcategorías como enlaces.

**Distribución `/categorias/{slug}`:** migas → encabezado de categoría (icono, nombre, descripción corta, nº de negocios
en la ciudad) → chips de subcategoría → destacados de la categoría → resultados (misma composición que §3).

**Acciones:** filtrar categorías, abrir categoría o subcategoría, cambiar ciudad.

**Estados:** *vacío* (categoría sin negocios en la ciudad) → "Aún no hay {categoría} en {ciudad}" + "Ver en todo el país"
+ "¿Tienes uno? Regístralo"; *carga:* no aplica (SSR); *error:* slug inexistente → 404 con sugerencias de categorías.

**Responsive:** grilla 2 col (móvil) · 3 (tablet) · 4 (escritorio); subcategorías en acordeón en móvil.

---

## 5. Perfil público del negocio — `/negocios/{slug}` · `Negocio-Desktop`, `Negocio-Mobile`

**Objetivo:** decidir y actuar (ir, llamar, escribir) sin buscar la información.

**Distribución escritorio**

```
Migas
Galería: foto principal 16:9 (2/3) + 4 miniaturas (1/3), botón "Ver 24 fotos"
┌──────────────── Columna principal (8/12) ──────────────┬──── Lateral sticky (4/12) ────┐
│ [logo] Nombre (h1)  [Destacado] [Verificado]           │ Tarjeta de acción              │
│ ★ 4,6 (128 reseñas) · Restaurantes · $$ · 1,2 km       │  Abierto ahora · cierra 10 p.m.│
│ Acciones: Guardar · Compartir                          │  [Cómo llegar] (primario)      │
│ Pestañas fijas: Resumen Servicios Horarios Reseñas Ubic│  [Llamar] [WhatsApp]           │
│ Descripción                                            │  Sitio web · Redes             │
│ Servicios / productos (lista con precio)               │  Mini mapa + dirección         │
│ Horarios (hoy resaltado)                               │  Reportar · ¿Es tu negocio?    │
│ Reseñas: resumen (distribución 5→1) + lista + Escribir │                                │
│ Ubicación: mapa grande                                 │                                │
└────────────────────────────────────────────────────────┴───────────────────────────────┘
Negocios similares cerca (carrusel)
```

**Jerarquía:** nombre y foto → estado abierto + calificación → Cómo llegar / Llamar / WhatsApp → resto.

**Acciones:** cómo llegar (abre Google Maps con destino), llamar (`tel:`), WhatsApp (`wa.me`), guardar, compartir (Web
Share API con copia de enlace como respaldo), escribir reseña, reportar, reclamar propiedad, ver galería (modal).

**Estados**
- *Vacío de reseñas:* "Sé el primero en opinar" + Escribir reseña.
- *Sin fotos:* portada placeholder con icono de categoría; *sin horario:* "Horario no informado".
- *Carga:* galería con `aspect-ratio` reservado; mapa diferido hasta que entra en pantalla.
- *Error:* negocio suspendido o inexistente → 404/410 con negocios similares de la misma categoría y ciudad.

**Responsive móvil:** galería en carrusel deslizable a ancho completo con contador "1/24"; encabezado con nombre y
señales; **barra de acciones fija inferior** (Llamar · WhatsApp · Cómo llegar primario) que reemplaza la barra de
navegación en esta pantalla; pestañas de anclas fijas bajo el header; la tarjeta lateral se integra en el flujo tras el
encabezado.

---

## 6. Registro e inicio de sesión — `/cuenta/ingresar`, `/cuenta/registro` · `Acceso`

**Distribución escritorio:** dos columnas. Izquierda (5/12) panel de marca: fondo `sol-400`, isotipo grande, una frase
de valor y tres beneficios (Guarda favoritos · Opina · Registra tu negocio). Es el único gran plano amarillo permitido:
no contiene texto largo. Derecha (7/12) formulario centrado de 400 px máx.

**Formulario de ingreso:** botones de proveedor (Google, Microsoft, Facebook) → divisor "o con tu correo" → Correo →
Contraseña (con mostrar/ocultar) → "¿Olvidaste tu contraseña?" → **Ingresar** (primario ancho completo) → "¿No tienes
cuenta? Crear cuenta".

**Registro:** Nombre, Correo, Contraseña con indicador de requisitos en vivo, aceptación de términos y tratamiento de
datos (checkbox obligatorio, enlaces), **Crear cuenta**. Tras enviar → pantalla "Revisa tu correo" con reenviar.

**Estados:** *error de validación* en línea bajo cada campo (icono + texto `brasa-700`, borde `brasa-600`) y resumen
arriba solo si hay más de un error; *credenciales inválidas* → alerta de error sin revelar si el correo existe;
*bloqueo* → alerta de advertencia con tiempo restante; *carga* → botón con spinner y deshabilitado para evitar doble envío.

**Responsive:** en móvil desaparece el panel de marca; queda el isotipo pequeño sobre el formulario a una columna.

---

## 7. Perfil del usuario — `/perfil`, `/perfil/seguridad` · `Cuenta`

**Distribución:** layout de Mi cuenta (navegación lateral). Encabezado con avatar (iniciales sobre `sol-100`), nombre,
"Miembro desde", contadores (favoritos, reseñas). Secciones en tarjetas: Datos personales (formulario), Cuentas
vinculadas (proveedores con Vincular/Desvincular), Sesiones activas (dispositivo, ubicación aproximada, último acceso,
Cerrar), Zona de peligro (Eliminar cuenta: botón de contorno rojo con confirmación por modal y contraseña).

**Acciones:** editar y guardar datos, cambiar contraseña, vincular proveedores, cerrar sesiones, eliminar cuenta.

**Estados:** guardado correcto → toast de éxito; error → alerta en la tarjeta; sin proveedores → texto de ayuda;
carga → botón Guardar con spinner.

**Responsive:** navegación como pestañas horizontales; tarjetas a una columna; tablas de sesiones como lista apilada.

---

## 8. Favoritos y reseñas — `/favoritos`, `/perfil/resenas` · `Cuenta`

**Favoritos:** título con contador → filtros por categoría (chips) y orden (recientes, distancia) → grilla de tarjetas
de negocio con corazón activo (rojo). Quitar favorito: acción inmediata con toast "Eliminado de favoritos · Deshacer"
(5 s). Conmutador Lista/Mapa para ver los favoritos en el mapa.

**Mis reseñas:** lista de tarjetas de reseña propia: miniatura y nombre del negocio, estrellas, fecha, texto, estado de
moderación (Publicada · En revisión · Rechazada con motivo) y acciones Editar / Eliminar.

**Estados**
- *Vacío favoritos:* ilustración corazón + "Guarda los lugares que te gustan para encontrarlos rápido" + Explorar.
- *Vacío reseñas:* "Tus opiniones ayudan a otros" + "Busca un lugar que hayas visitado".
- *Carga:* SSR; al quitar favorito, la tarjeta se atenúa durante la petición.
- *Error:* si falla quitar/editar, se revierte el cambio y se muestra toast de error con Reintentar.

**Responsive:** grilla 1 / 2 / 3 columnas; en móvil las acciones de la reseña van en un menú "⋯".

---

## 9. Panel administrativo — `/admin` · `Admin`

**Distribución:** layout de administración (barra lateral + barra superior), contenido sobre `piedra-50`.

**Dashboard**
1. Saludo y rango de fechas (7 / 30 / 90 días).
2. **Tarjetas de métricas** (4): Negocios activos, Usuarios nuevos, Reseñas pendientes de moderación, Ingresos del mes.
   Cada una con valor (Jakarta 28 px, `tabular-nums`), variación vs. periodo anterior y enlace.
3. **Requiere atención:** lista priorizada — reportes abiertos, reclamaciones, reseñas en revisión, pagos pendientes —
   con contador rojo y acción directa.
4. Gráfico de actividad (barras, parcial `_BarChart` existente) y Top categorías.
5. Actividad reciente (auditoría).

**Páginas de gestión (Usuarios, Negocios, Categorías, Reseñas, Publicidad, Suscripciones):** patrón único
- Encabezado: título + descripción + acción primaria (p. ej. "Nueva categoría").
- Barra de herramientas: búsqueda, filtros por estado (chips), exportar.
- **Tabla** con selección múltiple, columnas ordenables, estado como insignia, acciones por fila en menú "⋯".
- Acciones masivas en barra contextual cuando hay selección (Aprobar, Suspender…).
- Formularios de edición en página propia o en panel lateral (`<dialog>` a la derecha) para ediciones rápidas.

**Moderación:** vista de cola: elemento reportado a la izquierda (contenido, contexto, historial del autor) y panel de
decisión a la derecha (Aprobar · Ocultar · Advertir · Suspender, con motivo obligatorio). Atajos de teclado documentados.

**Estados:** tabla vacía → "No hay {elementos} con estos filtros" + Limpiar filtros; cola de moderación vacía →
"Todo al día" (estado positivo); carga → filas skeleton; error → alerta en la tabla con Reintentar; acciones
destructivas siempre con modal de confirmación que nombra el elemento.

**Responsive:** el admin se diseña para escritorio (≥1024 px) pero es usable en tablet y móvil: barra lateral en
`<dialog>`, tablas con desplazamiento horizontal dentro de su contenedor y columna de acciones fija, métricas en 2
columnas.

---

## 10. Perfil de lugar de interés — `/lugares/{slug}` (implementado)

**Objetivo:** ser la mejor página de referencia sobre el lugar (superior a una ficha comercial) y posicionar en buscadores.

**Distribución:** migas → rótulo rojo (tipo · ciudad) → H1 grande → calificación, categoría y estado → acciones
(Cómo llegar *primaria*, Guardar, Compartir, Editar si es administrador) → galería en mosaico (o bloque Carbón si no hay
fotos) → navegación de secciones fija (Resumen, Historia, Planea tu visita, Fotos, Reseñas, Ubicación, Cerca) →
contenido en dos columnas: *Resumen con datos clave* (tipo, horario de hoy, entradas, duración, mejor momento,
dirección), *Historia y contexto*, *Planea tu visita* (información práctica, características, accesibilidad), *Fotos*,
*Reseñas*; lateral fijo con mapa, horario de visita y enlaces → *Otros lugares cerca* y *Negocios cerca*.

**SEO:** título y meta descripción propios (o generados), canónica, Open Graph con la primera foto, JSON-LD con tipo
específico, geo, dirección, imágenes, horarios, `amenityFeature` y `aggregateRating`; sitemap con `/lugares/…`.

**Estados:** sin fotos → bloque Carbón con el nombre; sin horario → aviso para verificar antes de la visita; sin
reseñas → invitación a escribir la primera; no publicado → aviso visible solo para administradores.

## 11. Búsqueda principal y avanzada (implementado)

- **Básica** (inicio y cabecera de resultados): País → Ciudad (autocompletado, persistente) → ¿Qué buscas? → Buscar.
  Debajo: *Usar mi ubicación* y *Búsqueda avanzada*.
- **Avanzada** (`/buscar#busqueda-avanzada`): panel plegable, abierto solo si hay filtros activos (con contador).
  Tipo de resultado (Todo / Negocios / Lugares), palabras clave, categoría y subcategoría, departamento y municipio,
  orden, abierto ahora, verificados, calificación mínima y distancia con radio.

## 12. Resultados con filtros laterales (implementado)

Aplica a `/buscar`, `/lugares`, `/categorias/{slug}` y `/directorio/…` (`Views/Search/Index.cshtml`).

- **Escritorio (≥1024 px):** columna izquierda de 17 rem que crece con la página (sin scroll propio) con los filtros por grupos (Mostrar, Categoría o
  subcategorías como enlaces, Disponibilidad, Calificación con estrellas, Distancia, Ubicación). Cada cambio se aplica
  al instante. A la derecha: "Ordenar por", Lista/Mapa, chips de filtros activos con ✕ y "Limpiar todo", y resultados
  en filas numeradas (`Cards/_ListingRow`: foto a la izquierda, calificación, tipo, categoría, ciudad, distancia,
  descripción y estado).
- **Móvil:** barra fija con **Filtros (n)**, orden y vista; debajo, filtros rápidos deslizables (Abierto ahora,
  4+ estrellas, Verificados, Cerca de mí). "Filtros" abre una hoja a pantalla completa con controles de 44 px, cierre
  con ✕ o Esc, y pie fijo con **Limpiar** y **Ver resultados**. La página no se desplaza mientras la hoja está abierta.
- Las URL omiten parámetros vacíos y el orden por defecto. Sin JavaScript, el formulario se envía con un botón.
