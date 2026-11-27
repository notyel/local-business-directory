# US-010 · Registro de negocios

**Prioridad:** P0 · **Dependencias:** US-004, US-007, US-009 · **Actor:** usuario con correo verificado

## Descripción
Como usuario quiero registrar un negocio con su información básica, ubicación y contacto para que
aparezca en el directorio.

## Objetivo y valor de negocio
Crecimiento orgánico del catálogo mediante registro libre, con control de duplicados.

## Contexto y alcance
- Formulario: nombre, descripción corta y larga, categoría principal y hasta 3 secundarias,
  departamento, municipio, dirección, barrio, coordenadas (mapa con Places Autocomplete y marcador
  arrastrable; ingreso manual si no hay clave de Google Maps), teléfono, WhatsApp, correo, sitio web,
  redes sociales.
- El usuario queda como propietario. Se genera *slug* único `nombre-municipio`.
- Detección de duplicados y publicación según `product-decisions.md` §2.1.

## Reglas de negocio
- Requiere correo verificado.
- Las coordenadas deben estar dentro de Colombia (lat −4.3 a 13.6, lng −82 a −66.8) y a ≤ 60 km del
  municipio elegido.
- Teléfono/WhatsApp colombianos: 10 dígitos (celular `3xxxxxxxxx` o fijo `60xxxxxxxx`), se almacenan en
  formato E.164 (`+57…`).
- URLs solo `http`/`https`; redes sociales deben pertenecer al dominio correspondiente.
- Máximo 10 negocios por usuario con plan gratuito en un período de 24 h (antispam).
- Posible duplicado (mismo nombre normalizado ≤ 150 m o mismo teléfono) → `UnderReview`.

## Criterios de aceptación
1. Un registro válido crea el negocio `Published` y redirige a su ficha.
2. Un usuario no verificado es enviado a la página de verificación.
3. Un duplicado queda `UnderReview` y no aparece en búsquedas; el usuario ve el aviso.
4. Coordenadas fuera del municipio → error de validación.
5. Dos negocios con el mismo nombre en el mismo municipio obtienen *slugs* distintos.

## Validaciones y escenarios alternativos
- Categoría inactiva o inexistente → error.
- Más de 3 categorías secundarias → error.

## Requisitos técnicos
`IBusinessService.RegisterAsync`, `TextUtils.Slugify`, `ColombianPhone`, `WebUrl` (dominio), Maps JS + Places (`location-picker.js`).

## Seguridad
Propiedad derivada del usuario autenticado; CSRF; validación servidor de todos los campos.

## Tareas
- [x] Entidad `Business` y configuraciones.
- [x] Servicio de registro, normalización, duplicados y *slug*.
- [x] Vista con mapa y autocompletado.
- [x] Pruebas.
