# Decisiones funcionales del producto

Este documento consolida las decisiones del levantamiento funcional. Las decisiones marcadas como
**(definida por el equipo)** fueron confirmadas explícitamente. Las marcadas como **(propuesta técnica)**
resuelven las preguntas que quedaron abiertas en la segunda etapa; se tomaron siguiendo el criterio
de "no introducir complejidad innecesaria" y pueden cambiarse sin rediseñar el modelo.

## 1. Decisiones confirmadas (definidas por el equipo)

| Área                 | Decisión                                                                 |
| -------------------- | ------------------------------------------------------------------------ |
| Cobertura            | Toda Colombia (33 entidades territoriales de primer nivel, 1.122 municipios DIVIPOLA). |
| Registro de negocios | Libre para cualquier persona autenticada.                               |
| Usuarios             | Visitantes (usuarios registrados) y administradores. No hay rol "propietario": la propiedad es una relación usuario–negocio. |
| Ubicaciones          | Una ubicación por negocio (no hay sucursales).                           |
| Reputación           | Estrellas (1–5) y comentarios.                                           |
| Monetización         | Suscripciones, publicidad y negocios destacados, como funcionalidades independientes que comparten órdenes de cobro y vigencias. |
| Geolocalización      | Búsqueda por ubicación actual y distancia, con radio configurable.       |
| Ficha comercial      | Información básica, dirección y contacto (ampliada según 2.4).           |
| Autenticación        | Cuentas propias + Google y otras redes (Microsoft, Facebook). Modelo de datos propio, **sin tablas de ASP.NET Core Identity**. |
| Interacciones        | Favoritos y reseñas.                                                     |

## 2. Reglas de funcionamiento (propuesta técnica)

### 2.1 ¿Qué sucede cuando una persona registra un negocio? → Opción C + control de duplicados
- El negocio se **publica inmediatamente** si el usuario tiene el correo verificado.
- Si el sistema detecta un **posible duplicado** (mismo nombre normalizado a menos de 150 m, o mismo
  teléfono/WhatsApp en otro negocio activo), el negocio queda en estado `UnderReview` y lo revisa un
  administrador.
- Cualquier usuario autenticado puede **reportar** un negocio; los administradores moderan
  (ocultar/suspender/restaurar).

### 2.2 ¿Cómo se administran los negocios? → Opciones B + C
- Quien registra el negocio queda como **propietario** y puede editarlo desde "Mis negocios".
- Un usuario puede **reclamar la propiedad** de un negocio existente; un administrador aprueba o rechaza
  la reclamación y, si la aprueba, la propiedad se transfiere.
- Un negocio tiene un único propietario (sin empleados ni coadministradores).

### 2.3 ¿Cómo se verifica la autenticidad? → Opciones B + D
- El registro de negocios y la escritura de reseñas exigen **correo verificado**.
- Un administrador puede otorgar la insignia **"Verificado"** tras revisar la información comercial.

### 2.4 Información adicional de la ficha → Sí
Logo, portada, galería (límite según plan), categoría principal + hasta 3 secundarias, sitio web,
WhatsApp, redes sociales (Facebook, Instagram, TikTok, X, YouTube), horarios semanales con varios
intervalos por día y excepciones por fecha, y lista de servicios/productos ofrecidos.
Quedan fuera: promociones, sucursales, citas, reservas y cotizaciones.

### 2.5 Reseñas → Opciones B + C
- Solo usuarios con correo verificado.
- **Una reseña por usuario y negocio**, editable y eliminable por su autor.
- El propietario no puede reseñar su propio negocio.
- Las reseñas pueden reportarse; los administradores pueden ocultarlas.
- No hay respuestas del propietario ni fotografías en reseñas (decisión "estrellas y comentarios").

### 2.6 Monetización
- **Suscripciones**: planes (Gratis, Profesional, Premium) que amplían límites (fotos, servicios),
  habilitan estadísticas avanzadas y aportan un impulso de posicionamiento.
- **Destacados**: ofertas de posicionamiento por ámbito (nacional, departamento, municipio) y duración.
- **Publicidad**: campañas de anuncios en espacios definidos (inicio, resultados de búsqueda, ficha),
  gestionadas por administradores, con conteo de impresiones y clics.
- **Cobro**: se generan órdenes de cobro en pesos colombianos (COP). El pago se realiza por
  transferencia/consignación y un administrador lo **confirma manualmente**, lo que activa la vigencia.
  La integración con una pasarela de pago en línea queda fuera del alcance inicial (ver limitaciones).

### 2.7 Google Maps
- Maps JavaScript API para mapas y marcadores (ficha, búsqueda geográfica, registro).
- Places API (Autocomplete) en el formulario de registro para sugerir direcciones y coordenadas.
- La Geocoding API no es necesaria: las coordenadas se obtienen del autocompletado o arrastrando el
  marcador. Sin clave configurada, el sistema funciona con ingreso manual de coordenadas y oculta los
  mapas.

## 3. Fuera de alcance (explícito)
- Sucursales, empleados, citas, reservas, cotizaciones, promociones.
- Respuestas del propietario y fotos en reseñas.
- Pasarela de pago en línea y facturación electrónica DIAN.
- API REST pública.

## Lugares de interés (no comerciales)

- Se modelan en la misma tabla de fichas (`businesses`) con `kind = Place` y un perfil editorial 1:1 en
  `place_profiles` (tipo, historia, información para visitantes, entradas, duración, mejor momento, accesibilidad,
  características, título y descripción SEO). Reutilizan búsqueda, mapa, galería, horarios, reseñas, favoritos,
  analítica y sitemap sin duplicar código, pero no se comportan como comercios: no tienen propietario, no se pueden
  reclamar, no exigen datos de contacto y tienen URL (`/lugares/{slug}`) y perfil propios.
- Solo los administradores los registran y editan. En desarrollo se siembran dos ejemplos de Cartagena
  (`Database:SeedSamplePlaces`), sin horarios ni tarifas inventadas.
