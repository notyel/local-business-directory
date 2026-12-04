/*
 Migración   : Data/BLOG/0002__20261203__articulos-del-blog.sql
 Fecha       : 2026-12-03
 Descripción : artículos del blog
 Nota        : Busca cada artículo por source_path. Los .md siguen siendo la fuente: el indexador del sitio los reprocesa si difieren.
 Reversión   : Rollback/Data/BLOG/0002__20261203__articulos-del-blog.sql
 Generada con database/Tools/Export-ContentMigration.ps1. Idempotente; la transacción la abre el ejecutor.
*/
SET LOCAL standard_conforming_strings = on;

INSERT INTO blog_authors (id, slug, name, job_title, bio, image, links_json, content_hash)
VALUES ('01a225fb-122c-74aa-be70-d28d6f17a46b', 'leyton-espitia-diaz', 'Leyton Manuel Espitia Diaz', 'CEO y fundador de Nakanaba', 'Desarrollador de software y fundador de Nakanaba, la empresa detrás de Nayuba. Lidera la arquitectura del directorio: backend en .NET, PostgreSQL con PostGIS y la experiencia para que los negocios locales de Colombia sean fáciles de encontrar.', '/img/blog/autores/leyton-espitia-diaz.webp', '[{"url": "https://x.com/Leyton_Network", "label": "X"}, {"url": "https://www.facebook.com/leyton.network", "label": "Facebook"}, {"url": "https://github.com/notyel", "label": "GitHub"}]'::jsonb, 'bf4b1749c29b64253dc5b49243ae17220fcb497602391ccbf175cc35f8277244')
ON CONFLICT (slug) DO UPDATE SET name = EXCLUDED.name, job_title = EXCLUDED.job_title, bio = EXCLUDED.bio, image = EXCLUDED.image, links_json = EXCLUDED.links_json, content_hash = EXCLUDED.content_hash;
INSERT INTO blog_categories (id, slug, name) VALUES ('01a225fb-1699-7b0a-8d96-1b78a2a41640', 'resenas-y-reputacion', 'Reseñas y reputación') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_categories (id, slug, name) VALUES ('01a225fb-16fe-75e0-8504-e30f77ccd91d', 'tu-ficha-en-nayuba', 'Tu ficha en Nayuba') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_categories (id, slug, name) VALUES ('01a23dfe-5d78-7c76-8a28-072070516342', 'turismo', 'Turismo') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a2b-7038-a702-41a2c14d1a5a', 'arte-urbano', 'arte urbano') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-3971-744b-a457-54a603c84425', 'baru', 'Barú') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23dfe-5d79-796d-b49e-c8872a8bf0db', 'cartagena-de-indias', 'Cartagena de Indias') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a1d-7c6a-97f4-07abf2559221', 'castillo-de-san-felipe', 'castillo de San Felipe') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23dfe-5d79-78a9-b03f-84d3d2649112', 'centro-historico', 'centro histórico') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16ad-7465-966d-6dbf9688552d', 'clientes', 'clientes') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-41f1-793c-bee5-7ac2b1f62dd1', 'clima', 'clima') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-3980-739e-a0d4-fa1cac6fa801', 'comida-tipica', 'comida típica') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-5886-73a7-a0e5-ee5911041ce1', 'cultura-afro', 'cultura afro') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-41f1-7d6c-86ff-40db41a746bf', 'eventos', 'eventos') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-5886-760b-961e-97d68fedb39a', 'excursiones', 'excursiones') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-1701-7f1e-aa94-745bcc6bedd1', 'festivos', 'festivos') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16fe-74c0-92a5-dff7e04cf67d', 'ficha', 'ficha') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16fe-77a3-9f1f-9af4fca3066e', 'fotos', 'fotos') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-3980-7ad3-9fb3-ffe6626e77f5', 'fritos', 'fritos') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-3980-72c9-8afb-703298af8611', 'gastronomia', 'gastronomía') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a2b-74ae-9728-bd554bdfb91f', 'getsemani', 'Getsemaní') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a1d-7a67-91f1-67e2733de727', 'historia', 'historia') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16fe-7a97-8931-02f87ec0dfb4', 'horarios', 'horarios') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-3971-7ab8-a59d-355657a72e60', 'islas-del-rosario', 'Islas del Rosario') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-5894-7c5b-9f32-f34a752dc2d8', 'itinerario', 'itinerario') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23dfe-5d79-77a9-a48a-ad4488c22314', 'lugares-turisticos', 'lugares turísticos') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a1d-7ab8-a5e3-86fcd614b71a', 'murallas', 'murallas') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-5886-7d70-b2d3-c26394d341bd', 'palenque', 'Palenque') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-41f1-7857-8499-85bed7c72cc1', 'planear-el-viaje', 'planear el viaje') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23dfe-5d79-7e2d-991d-9ccc08713f24', 'playas', 'playas') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-1a0e-7a67-b4ed-a78455042cea', 'que-ver', 'qué ver') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16ad-710d-8448-2c9edb9a9bd5', 'reputacion', 'reputación') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16a5-7cb9-beda-606aa5561e22', 'resenas', 'reseñas') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e01-ec90-7e3d-a5a9-a823514fcfa9', 'rutas-a-pie', 'rutas a pie') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a23e00-5886-786a-afb6-bf25cb10069e', 'san-basilio-de-palenque', 'San Basilio de Palenque') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16fe-7aa2-9f84-660944e15b8c', 'seo-local', 'SEO local') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-1701-7f20-ba70-4b3925f9c53b', 'temporada', 'temporada') ON CONFLICT (slug) DO NOTHING;
INSERT INTO blog_tags (id, slug, name) VALUES ('01a225fb-16ad-7a76-b056-5d3e42b44540', 'whatsapp', 'WhatsApp') ON CONFLICT (slug) DO NOTHING;

-- posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a225fb-145c-7881-a566-44fe8151571e', 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md', 'como-conseguir-mas-resenas-para-tu-negocio', 'd5e6d16c6440028f2c895138f16bb0b2f44beb0958794ac8c98213d200906e40', 'Cómo conseguir más reseñas para tu negocio sin rogarle a nadie', 'Las reseñas deciden a quién llama un cliente nuevo. Cuándo pedirlas, cómo pedirlas y qué responder cuando llega una mala, con mensajes listos para copiar.', '2026-11-20', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'resenas-y-reputacion'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', NULL, NULL, 'Cómo conseguir más reseñas para tu negocio sin rogarle a nadie', 'f', 'Cuando alguien busca "panadería cerca" y ve dos opciones a la misma distancia, casi siempre elige la que tiene más reseñas recientes. No la que tiene la mejor foto ni el nombre más bonito: la que otros clientes ya recomendaron.

La buena noticia es que la mayoría de clientes satisfechos sí dejan una reseña. Solo hay que pedírsela en el momento correcto y ponérselo fácil.

## Por qué las reseñas pesan tanto

Una reseña es la única parte de tu ficha que no escribiste tú. Por eso el cliente nuevo le cree más que a tu descripción.

- **Generan confianza**: un negocio con reseñas parece abierto, activo y real.
- **Responden dudas**: "¿atienden rápido?", "¿hacen domicilios?", "¿es caro?". Otros clientes ya contestaron.
- **Mejoran tu posición**: en el directorio, la calificación y la cantidad de reseñas ayudan a ordenar los resultados.

## Cuándo pedir la reseña

El mejor momento es justo después de una buena experiencia, cuando el cliente todavía está contento:

1. Al entregar un pedido que salió bien.
2. Cuando el cliente te agradece o te felicita por chat.
3. Al terminar un servicio (un corte, una reparación, una consulta).

Evita pedirla en medio de un reclamo o antes de que el cliente reciba lo que compró.

## Cómo pedirla: mensajes listos para copiar

Pedir una reseña no es rogar. Es invitar a alguien que ya quedó satisfecho a contarlo. Estos mensajes funcionan por WhatsApp:

> ¡Gracias por tu compra, Andrea! Si te gustó, nos ayudaría muchísimo una reseña corta en nuestra ficha: [enlace]. Toma menos de un minuto.

> Qué bueno que quedaste contento con la reparación. ¿Nos regalas una reseña? Así más vecinos nos encuentran: [enlace].

El enlace directo a tu ficha es clave: cada paso extra hace que menos gente termine.

## Qué hacer con una reseña negativa

Una mala reseña no es el fin del mundo. Lo que más mira un cliente nuevo es **cómo respondiste**.

<!-- ancho: 30 70 -->

| Haz esto | Por qué |
|---|---|
| Responde en menos de 48 horas | Muestra que el negocio está pendiente |
| Agradece y reconoce el problema | Baja la tensión y se ve profesional |
| Ofrece una solución concreta | Otros clientes ven que no los vas a dejar tirados |
| Pasa los detalles a un chat privado | Evitas discutir en público |

Nunca respondas con ironía ni culpes al cliente, aunque creas que no tiene la razón. Esa respuesta la leerán cientos de personas que no conocen la historia.

## Una rutina sencilla

- [ ] Ten a mano el enlace de tu ficha en las respuestas rápidas de WhatsApp.
- [ ] Pide la reseña a tus mejores clientes de la semana.
- [ ] Responde todas las reseñas, buenas y malas.
- [ ] Revisa cada mes qué comentan más y mejora eso.

Con constancia, en pocas semanas tu ficha se verá mucho más viva que la de la competencia.', '<p>Cuando alguien busca &quot;panadería cerca&quot; y ve dos opciones a la misma distancia, casi siempre elige la que tiene más reseñas recientes. No la que tiene la mejor foto ni el nombre más bonito: la que otros clientes ya recomendaron.</p>
<p>La buena noticia es que la mayoría de clientes satisfechos sí dejan una reseña. Solo hay que pedírsela en el momento correcto y ponérselo fácil.</p>
<h2 id="por-que-las-resenas-pesan-tanto">Por qué las reseñas pesan tanto</h2>
<p>Una reseña es la única parte de tu ficha que no escribiste tú. Por eso el cliente nuevo le cree más que a tu descripción.</p>
<ul>
<li><strong>Generan confianza</strong>: un negocio con reseñas parece abierto, activo y real.</li>
<li><strong>Responden dudas</strong>: &quot;¿atienden rápido?&quot;, &quot;¿hacen domicilios?&quot;, &quot;¿es caro?&quot;. Otros clientes ya contestaron.</li>
<li><strong>Mejoran tu posición</strong>: en el directorio, la calificación y la cantidad de reseñas ayudan a ordenar los resultados.</li>
</ul>
<h2 id="cuando-pedir-la-resena">Cuándo pedir la reseña</h2>
<p>El mejor momento es justo después de una buena experiencia, cuando el cliente todavía está contento:</p>
<ol>
<li>Al entregar un pedido que salió bien.</li>
<li>Cuando el cliente te agradece o te felicita por chat.</li>
<li>Al terminar un servicio (un corte, una reparación, una consulta).</li>
</ol>
<p>Evita pedirla en medio de un reclamo o antes de que el cliente reciba lo que compró.</p>
<h2 id="como-pedirla-mensajes-listos-para-copiar">Cómo pedirla: mensajes listos para copiar</h2>
<p>Pedir una reseña no es rogar. Es invitar a alguien que ya quedó satisfecho a contarlo. Estos mensajes funcionan por WhatsApp:</p>
<blockquote>
<p>¡Gracias por tu compra, Andrea! Si te gustó, nos ayudaría muchísimo una reseña corta en nuestra ficha: [enlace]. Toma menos de un minuto.</p>
</blockquote>
<blockquote>
<p>Qué bueno que quedaste contento con la reparación. ¿Nos regalas una reseña? Así más vecinos nos encuentran: [enlace].</p>
</blockquote>
<p>El enlace directo a tu ficha es clave: cada paso extra hace que menos gente termine.</p>
<h2 id="que-hacer-con-una-resena-negativa">Qué hacer con una reseña negativa</h2>
<p>Una mala reseña no es el fin del mundo. Lo que más mira un cliente nuevo es <strong>cómo respondiste</strong>.</p>
<!-- ancho: 30 70 -->
<table>
<col style="width:30%" />
<col style="width:70%" />
<col style="width:0%" />
<thead>
<tr>
<th>Haz esto</th>
<th>Por qué</th>
</tr>
</thead>
<tbody>
<tr>
<td>Responde en menos de 48 horas</td>
<td>Muestra que el negocio está pendiente</td>
</tr>
<tr>
<td>Agradece y reconoce el problema</td>
<td>Baja la tensión y se ve profesional</td>
</tr>
<tr>
<td>Ofrece una solución concreta</td>
<td>Otros clientes ven que no los vas a dejar tirados</td>
</tr>
<tr>
<td>Pasa los detalles a un chat privado</td>
<td>Evitas discutir en público</td>
</tr>
</tbody>
</table>
<p>Nunca respondas con ironía ni culpes al cliente, aunque creas que no tiene la razón. Esa respuesta la leerán cientos de personas que no conocen la historia.</p>
<h2 id="una-rutina-sencilla">Una rutina sencilla</h2>
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Ten a mano el enlace de tu ficha en las respuestas rápidas de WhatsApp.</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Pide la reseña a tus mejores clientes de la semana.</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Responde todas las reseñas, buenas y malas.</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Revisa cada mes qué comentan más y mejora eso.</li>
</ul>
<p>Con constancia, en pocas semanas tu ficha se verá mucho más viva que la de la competencia.</p>
', 'Cuando alguien busca "panadería cerca" y ve dos opciones a la misma distancia, casi siempre elige la que tiene más reseñas recientes. No la que tiene la mejor foto ni el nombre más bonito: la que otros clientes ya recomendaron.
La buena noticia es que la mayoría de clientes satisfechos sí dejan una reseña. Solo hay que pedírsela en el momento correcto y ponérselo fácil.
Por qué las reseñas pesan tanto
Una reseña es la única parte de tu ficha que no escribiste tú. Por eso el cliente nuevo le cree más que a tu descripción.
Generan confianza: un negocio con reseñas parece abierto, activo y real.
Responden dudas: "¿atienden rápido?", "¿hacen domicilios?", "¿es caro?". Otros clientes ya contestaron.
Mejoran tu posición: en el directorio, la calificación y la cantidad de reseñas ayudan a ordenar los resultados.
Cuándo pedir la reseña
El mejor momento es justo después de una buena experiencia, cuando el cliente todavía está contento:
Al entregar un pedido que salió bien.
Cuando el cliente te agradece o te felicita por chat.
Al terminar un servicio (un corte, una reparación, una consulta).
Evita pedirla en medio de un reclamo o antes de que el cliente reciba lo que compró.
Cómo pedirla: mensajes listos para copiar
Pedir una reseña no es rogar. Es invitar a alguien que ya quedó satisfecho a contarlo. Estos mensajes funcionan por WhatsApp:
¡Gracias por tu compra, Andrea! Si te gustó, nos ayudaría muchísimo una reseña corta en nuestra ficha: [enlace]. Toma menos de un minuto.
Qué bueno que quedaste contento con la reparación. ¿Nos regalas una reseña? Así más vecinos nos encuentran: [enlace].
El enlace directo a tu ficha es clave: cada paso extra hace que menos gente termine.
Qué hacer con una reseña negativa
Una mala reseña no es el fin del mundo. Lo que más mira un cliente nuevo es cómo respondiste.
<!-- ancho: 30 70 -->
Haz esto Por qué Responde en menos de 48 horas Muestra que el negocio está pendiente Agradece y reconoce el problema Baja la tensión y se ve profesional Ofrece una solución concreta Otros clientes ven que no los vas a dejar tirados Pasa los detalles a un chat privado Evitas discutir en público Nunca respondas con ironía ni culpes al cliente, aunque creas que no tiene la razón. Esa respuesta la leerán cientos de personas que no conocen la historia.
Una rutina sencilla
[ ] Ten a mano el enlace de tu ficha en las respuestas rápidas de WhatsApp.
[ ] Pide la reseña a tus mejores clientes de la semana.
[ ] Responde todas las reseñas, buenas y malas.
[ ] Revisa cada mes qué comentan más y mejora eso.
Con constancia, en pocas semanas tu ficha se verá mucho más viva que la de la competencia.', 'Reseñas y reputación reseñas clientes WhatsApp reputación', '[{"id": "por-que-las-resenas-pesan-tanto", "text": "Por qué las reseñas pesan tanto", "level": 2}, {"id": "cuando-pedir-la-resena", "text": "Cuándo pedir la reseña", "level": 2}, {"id": "como-pedirla-mensajes-listos-para-copiar", "text": "Cómo pedirla: mensajes listos para copiar", "level": 2}, {"id": "que-hacer-con-una-resena-negativa", "text": "Qué hacer con una reseña negativa", "level": 2}, {"id": "una-rutina-sencilla", "text": "Una rutina sencilla", "level": 2}]'::jsonb, 453, 3, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a225fb-16fe-71f3-ad3e-66f506c39185', 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md', 'como-completar-la-ficha-de-tu-negocio', '5d64740ef5fd6ebcdba1fc083d5a5b07a4b08ea40cbb356ae8c76869cf79a46c', 'Cómo completar la ficha de tu negocio para que te encuentren', 'Una ficha completa aparece en más búsquedas y recibe más llamadas. Qué datos llenar primero, qué fotos subir y los errores que hacen que un cliente siga de largo.', '2026-11-25', '2026-11-28', 'Agregamos la lista de revisión final.', (SELECT id FROM blog_categories WHERE slug = 'tu-ficha-en-nayuba'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', NULL, NULL, 'Cómo completar la ficha de tu negocio para que te encuentren', 'f', 'Registrar tu negocio en Nayuba es gratis, pero una ficha a medias trabaja a medias. Un cliente que no encuentra tu horario o tu WhatsApp no te escribe para preguntar: sigue con el siguiente resultado.

Esta guía va en el orden en que conviene llenar la ficha, de lo que más pesa a lo que menos.

## 1. Nombre, categoría y ubicación

Son los datos que deciden **en qué búsquedas apareces**.

- **Nombre**: el mismo del aviso de tu local. No agregues palabras de relleno como "el mejor" o "barato".
- **Categoría principal**: elige la más específica. "Panadería" es mejor que "Comida".
- **Ubicación en el mapa**: mueve el marcador hasta la puerta exacta. Así funcionan bien las búsquedas "cerca de mí" y el botón de cómo llegar.

## 2. Horarios de atención

Un horario desactualizado es la queja más común. Llena cada día de la semana y agrega los días especiales, como festivos o temporada de fin de año.

Si atiendes en dos jornadas (por ejemplo, de 8 a 12 y de 2 a 6), regístralas por separado: la ficha mostrará "Abierto ahora" o "Cerrado" con precisión.

## 3. Contacto: teléfono y WhatsApp

Pon el número que realmente contestas. Si vendes por WhatsApp, actívalo: es el botón que más usan los clientes en el celular.

## 4. Fotos que venden

Las fotos son lo primero que se mira. Sube al menos:

- **La fachada**, para que te reconozcan al llegar.
- **El interior**, ordenado y bien iluminado.
- **Tus productos o trabajos**, los que más vendes.

Usa luz natural, limpia el lente del celular y evita los filtros. Una foto real y clara vende más que una muy editada.

## 5. Descripción y servicios

Cuenta en dos o tres frases qué haces, para quién y qué te diferencia. Luego agrega tus servicios o productos principales con precio si puedes: responde la pregunta antes de que el cliente la haga.

Con un plan pago puedes mostrar más fotos y más servicios; los planes empiezan desde $ 49.900 al mes.

## Lista de revisión final

| Dato | ¿Por qué importa? |
|---|---|
| Categoría específica | Te muestra en las búsquedas correctas |
| Marcador en la puerta | Funciona "cerca de mí" y "cómo llegar" |
| Horario de cada día | Evita clientes que llegan y encuentran cerrado |
| WhatsApp activo | Es el contacto más usado en el celular |
| Fotos reales | Generan confianza antes de la visita |

Revisa tu ficha una vez al mes. Un negocio que cambia de horario y no lo actualiza pierde clientes sin enterarse.', '<p>Registrar tu negocio en Nayuba es gratis, pero una ficha a medias trabaja a medias. Un cliente que no encuentra tu horario o tu WhatsApp no te escribe para preguntar: sigue con el siguiente resultado.</p>
<p>Esta guía va en el orden en que conviene llenar la ficha, de lo que más pesa a lo que menos.</p>
<h2 id="nombre-categoria-y-ubicacion">1. Nombre, categoría y ubicación</h2>
<p>Son los datos que deciden <strong>en qué búsquedas apareces</strong>.</p>
<ul>
<li><strong>Nombre</strong>: el mismo del aviso de tu local. No agregues palabras de relleno como &quot;el mejor&quot; o &quot;barato&quot;.</li>
<li><strong>Categoría principal</strong>: elige la más específica. &quot;Panadería&quot; es mejor que &quot;Comida&quot;.</li>
<li><strong>Ubicación en el mapa</strong>: mueve el marcador hasta la puerta exacta. Así funcionan bien las búsquedas &quot;cerca de mí&quot; y el botón de cómo llegar.</li>
</ul>
<h2 id="horarios-de-atencion">2. Horarios de atención</h2>
<p>Un horario desactualizado es la queja más común. Llena cada día de la semana y agrega los días especiales, como festivos o temporada de fin de año.</p>
<p>Si atiendes en dos jornadas (por ejemplo, de 8 a 12 y de 2 a 6), regístralas por separado: la ficha mostrará &quot;Abierto ahora&quot; o &quot;Cerrado&quot; con precisión.</p>
<h2 id="contacto-telefono-y-whatsapp">3. Contacto: teléfono y WhatsApp</h2>
<p>Pon el número que realmente contestas. Si vendes por WhatsApp, actívalo: es el botón que más usan los clientes en el celular.</p>
<h2 id="fotos-que-venden">4. Fotos que venden</h2>
<p>Las fotos son lo primero que se mira. Sube al menos:</p>
<ul>
<li><strong>La fachada</strong>, para que te reconozcan al llegar.</li>
<li><strong>El interior</strong>, ordenado y bien iluminado.</li>
<li><strong>Tus productos o trabajos</strong>, los que más vendes.</li>
</ul>
<p>Usa luz natural, limpia el lente del celular y evita los filtros. Una foto real y clara vende más que una muy editada.</p>
<h2 id="descripcion-y-servicios">5. Descripción y servicios</h2>
<p>Cuenta en dos o tres frases qué haces, para quién y qué te diferencia. Luego agrega tus servicios o productos principales con precio si puedes: responde la pregunta antes de que el cliente la haga.</p>
<p>Con un plan pago puedes mostrar más fotos y más servicios; los planes empiezan desde $ 49.900 al mes.</p>
<h2 id="lista-de-revision-final">Lista de revisión final</h2>
<table>
<thead>
<tr>
<th>Dato</th>
<th>¿Por qué importa?</th>
</tr>
</thead>
<tbody>
<tr>
<td>Categoría específica</td>
<td>Te muestra en las búsquedas correctas</td>
</tr>
<tr>
<td>Marcador en la puerta</td>
<td>Funciona &quot;cerca de mí&quot; y &quot;cómo llegar&quot;</td>
</tr>
<tr>
<td>Horario de cada día</td>
<td>Evita clientes que llegan y encuentran cerrado</td>
</tr>
<tr>
<td>WhatsApp activo</td>
<td>Es el contacto más usado en el celular</td>
</tr>
<tr>
<td>Fotos reales</td>
<td>Generan confianza antes de la visita</td>
</tr>
</tbody>
</table>
<p>Revisa tu ficha una vez al mes. Un negocio que cambia de horario y no lo actualiza pierde clientes sin enterarse.</p>
', 'Registrar tu negocio en Nayuba es gratis, pero una ficha a medias trabaja a medias. Un cliente que no encuentra tu horario o tu WhatsApp no te escribe para preguntar: sigue con el siguiente resultado.
Esta guía va en el orden en que conviene llenar la ficha, de lo que más pesa a lo que menos.
1. Nombre, categoría y ubicación
Son los datos que deciden en qué búsquedas apareces.
Nombre: el mismo del aviso de tu local. No agregues palabras de relleno como "el mejor" o "barato".
Categoría principal: elige la más específica. "Panadería" es mejor que "Comida".
Ubicación en el mapa: mueve el marcador hasta la puerta exacta. Así funcionan bien las búsquedas "cerca de mí" y el botón de cómo llegar.
2. Horarios de atención
Un horario desactualizado es la queja más común. Llena cada día de la semana y agrega los días especiales, como festivos o temporada de fin de año.
Si atiendes en dos jornadas (por ejemplo, de 8 a 12 y de 2 a 6), regístralas por separado: la ficha mostrará "Abierto ahora" o "Cerrado" con precisión.
3. Contacto: teléfono y WhatsApp
Pon el número que realmente contestas. Si vendes por WhatsApp, actívalo: es el botón que más usan los clientes en el celular.
4. Fotos que venden
Las fotos son lo primero que se mira. Sube al menos:
La fachada, para que te reconozcan al llegar.
El interior, ordenado y bien iluminado.
Tus productos o trabajos, los que más vendes.
Usa luz natural, limpia el lente del celular y evita los filtros. Una foto real y clara vende más que una muy editada.
5. Descripción y servicios
Cuenta en dos o tres frases qué haces, para quién y qué te diferencia. Luego agrega tus servicios o productos principales con precio si puedes: responde la pregunta antes de que el cliente la haga.
Con un plan pago puedes mostrar más fotos y más servicios; los planes empiezan desde $ 49.900 al mes.
Lista de revisión final
Dato ¿Por qué importa? Categoría específica Te muestra en las búsquedas correctas Marcador en la puerta Funciona "cerca de mí" y "cómo llegar" Horario de cada día Evita clientes que llegan y encuentran cerrado WhatsApp activo Es el contacto más usado en el celular Fotos reales Generan confianza antes de la visita Revisa tu ficha una vez al mes. Un negocio que cambia de horario y no lo actualiza pierde clientes sin enterarse.', 'Tu ficha en Nayuba ficha fotos horarios SEO local', '[{"id": "nombre-categoria-y-ubicacion", "text": "1. Nombre, categoría y ubicación", "level": 2}, {"id": "horarios-de-atencion", "text": "2. Horarios de atención", "level": 2}, {"id": "contacto-telefono-y-whatsapp", "text": "3. Contacto: teléfono y WhatsApp", "level": 2}, {"id": "fotos-que-venden", "text": "4. Fotos que venden", "level": 2}, {"id": "descripcion-y-servicios", "text": "5. Descripción y servicios", "level": 2}, {"id": "lista-de-revision-final", "text": "Lista de revisión final", "level": 2}]'::jsonb, 405, 3, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-03-lugares-turisticos-de-cartagena.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23dfe-5d75-7bf1-98a3-e598cbca6be2', 'posts/2026/12-03-lugares-turisticos-de-cartagena.md', 'lugares-turisticos-de-cartagena', '49688c582a702fc1c2983e35708c4ccc8a9f1179ea2fda28b3be0bb3aefebae4', 'Qué ver en Cartagena de Indias: 25 lugares imperdibles', 'Murallas, castillos, plazas, barrios con arte y playas: los mejores sitios turísticos de Cartagena, con fotos, consejos para cada visita e itinerarios de uno, tres y cinco días.', '2026-12-03', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = NULL), 'Equipo Nayuba', '/img/blog/lugares-cartagena/torre-reloj.webp', '/img/blog/lugares-cartagena/portada-mini.webp', 'Torre del Reloj de Cartagena de Indias vista desde el Camellón de los Mártires', 'f', 'Cartagena cabe en un fin de semana, pero se disfruta mejor sin prisa. En pocas cuadras hay murallas de piedra, plazas con historia, balcones llenos de flores y un barrio que convirtió sus paredes en galería. A una lancha de distancia, el mar cambia de color.

Reunimos los lugares que vale la pena conocer, agrupados por zonas para que camines menos y veas más.

> **Para planear rápido.** Con **un día**: el castillo por la mañana, el centro por la tarde y el atardecer en la muralla. Con **tres días**: suma Getsemaní, La Popa y una playa. Con **cinco**: agrega otra isla y el volcán del Totumo.

## El centro histórico

El puerto, las fortalezas y el conjunto monumental de Cartagena son Patrimonio de la Humanidad desde 1984. El centro es plano y compacto: lo mejor es recorrerlo a pie, temprano o cuando baja el sol.

:::lugar Murallas de Cartagena
![Camino sobre la muralla junto al baluarte de Santo Domingo](/img/blog/lugares-cartagena/murallas.webp "El camino sobre la muralla | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Muralla_%26_Baluarte_de_Santo_Domingo_CTG_11_2019_2149.jpg"}
![Dos personas sentadas en la muralla frente al mar al atardecer](/img/blog/lugares-cartagena/portada-atardecer.webp "Atardecer frente al mar | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Atardecer_CTG_11_2019_9832.jpg"}
![Galería de arcos de Las Bóvedas con cometas en un cielo naranja](/img/blog/lugares-cartagena/murallas-cometas.webp "Cometas al caer la tarde | Jami430 · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:City_walls_at_sunset_in_Cartagena,_Colombia_while_people_fly_kites.jpg"}

### 1. Murallas de Cartagena

Unos once kilómetros de muros y baluartes levantados desde finales del siglo XVI para defender la ciudad de piratas y flotas enemigas. Hoy son el mejor paseo gratuito: se camina por encima, con el Caribe a un lado y los tejados coloniales al otro. El tramo del Baluarte de Santo Domingo es el más buscado para ver caer el sol.

**Consejo:** llega una media hora antes del atardecer y lleva agua; casi no hay sombra.
:::

:::lugar Torre del Reloj
![Torre del Reloj y entrada a la ciudad amurallada](/img/blog/lugares-cartagena/torre-reloj.webp "La puerta de entrada al centro | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Puerta_del_Reloj,_Cartagena_03.jpg"}

### 2. Torre del Reloj

Es la entrada más fotografiada de la ciudad amurallada. Al cruzar sus arcos aparece la Plaza de los Coches, con sus balcones y los dulces típicos del Portal. Afuera esperan el Camellón de los Mártires y el Muelle de los Pegasos, frente a la bahía.

**Consejo:** vuelve de noche, cuando la torre se ilumina.
:::

### 3. Las plazas: Santo Domingo, Bolívar, Aduana y San Pedro

:::imagen-columnas
![Plaza de Santo Domingo con terrazas y fachadas amarillas](/img/blog/lugares-cartagena/plaza-santo-domingo.webp "Plaza de Santo Domingo | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plaza_Santo_Domingo,_Cartagena.jpg"}
![Plaza de San Pedro Claver con fachadas coloniales](/img/blog/lugares-cartagena/plaza-san-pedro.webp "Plaza de San Pedro Claver | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plaza_de_San_Pedro_Claver,_Cartagena_01.jpg"}
:::

Cada plaza tiene su carácter. La Plaza de Santo Domingo reúne terrazas, música y la *Gertrudis* de Botero frente a la Iglesia de Santo Domingo. La Plaza de Bolívar es la de la sombra y los bancos para descansar. La Plaza de la Aduana es la más amplia, y a pocos pasos está el Santuario de San Pedro Claver, dedicado al sacerdote que defendió a los africanos esclavizados.

:::lugar Catedral de Santa Catalina de Alejandría
![Portada lateral de piedra de la catedral](/img/blog/lugares-cartagena/catedral.webp "La portada de piedra de la catedral | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Catedral_de_Santa_Catalina_de_Alejandr%C3%ADa,_Cartagena_06.jpg"}

### 4. Catedral de Santa Catalina de Alejandría

Su torre de colores asoma entre los tejados y sirve para orientarse en el centro. La fachada de piedra es sobria y el interior, fresco: un buen alto en la caminata. Si hay misa, entra en silencio y sin fotos.
:::

:::lugar Palacio de la Inquisición
![Portada barroca del Palacio de la Inquisición](/img/blog/lugares-cartagena/inquisicion.webp "La portada barroca, frente a la plaza | Dr. Thomas Liptak · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Colombia,_Cartagena,_Palacio_de_la_Inquisici%C3%B3n.jpg"}

### 5. Palacio de la Inquisición

Una de las casas coloniales más bellas de la ciudad guarda uno de sus capítulos más duros: aquí funcionó el tribunal del Santo Oficio. Hoy es museo histórico y ayuda a entender la Cartagena virreinal más allá de la postal.

**Consejo:** es un buen plan para las horas de más calor o si llueve.
:::

:::lugar Museo del Oro Zenú
![Fachada del Museo del Oro Zenú](/img/blog/lugares-cartagena/museo-oro.webp "Fachada del museo | Xemenendura · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Museo_del_Oro_Zen%C3%BA_0.jpg"}

### 6. Museo del Oro Zenú

Pequeño y muy bien contado: orfebrería, cerámica y la ingeniería hidráulica del pueblo zenú, que habitó las llanuras inundables del Caribe mucho antes de la llegada de los españoles.
:::

:::lugar Teatro Adolfo Mejía
![Fachada del Teatro Adolfo Mejía](/img/blog/lugares-cartagena/teatro.webp "Fachada del antiguo Teatro Heredia | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Teatro_Adolfo_Mej%C3%ADa,_Cartagena_03.jpg"}

### 7. Teatro Adolfo Mejía

El antiguo Teatro Heredia abrió en 1911 y es una joya de la ciudad. Si no alcanzas a ver una función, su fachada y la plaza cercana justifican el desvío.
:::

:::lugar Las Bóvedas
![Galería de arcos amarillos de Las Bóvedas](/img/blog/lugares-cartagena/bovedas-galeria.webp "La larga galería de arcos | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Galeria_de_las_Bovedas,_Cartagena,_Colombia_(24051810139).jpg"}
![Placa de cerámica en un muro amarillo de Las Bóvedas](/img/blog/lugares-cartagena/bovedas.webp "Detalle en cerámica | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plaza_de_Las_B%C3%B3vedas,_Cartagena.jpg"}

### 8. Las Bóvedas

Construidas al final del periodo colonial, pegadas a la muralla, fueron depósito y cárcel. Hoy sus arcos amarillos protegen tiendas de artesanías: es un sitio cómodo para comprar mochilas, sombreros y recuerdos.
:::

¿Te sobra tiempo en el centro? Acércate al Museo Naval del Caribe, al Museo de Arte Moderno de Cartagena o a la Plaza de San Diego, rodeada de restaurantes y artesanos.

## Fuertes y miradores

:::lugar Castillo de San Felipe de Barajas
![Castillo de San Felipe de Barajas sobre el cerro de San Lázaro](/img/blog/lugares-cartagena/san-felipe.webp "La fortaleza sobre el cerro de San Lázaro | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Panorama_Castillo_San_Felipe_de_Barajas_CTG_11_2019_2864.jpg"}
![Garita y cañón en lo alto del castillo](/img/blog/lugares-cartagena/san-felipe-garita.webp "Garita y cañón | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Garita_Castillo_San_Felipe_de_Barajas_CTG_11_2019_3009.jpg"}
![Túnel del Castillo de San Felipe](/img/blog/lugares-cartagena/san-felipe-tunel.webp "Los túneles | O--o · CC BY 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cartagena_de_Indias_-_Castello_di_San_Felipe_de_Barajas_-_cunicolo.jpg"}

### 9. Castillo de San Felipe de Barajas

La gran fortaleza de Cartagena impresiona por fuera y sorprende por dentro: rampas, baterías escalonadas y túneles pensados para escuchar al enemigo. Formó parte de la defensa que rechazó el ataque del almirante Vernon en 1741.

**Consejo:** ve a primera hora, con calzado cómodo, y reserva entre hora y media y dos horas.
:::

:::lugar Monumento a los Zapatos Viejos
![Escultura de los Zapatos Viejos](/img/blog/lugares-cartagena/zapatos-viejos.webp "La escultura, cerca del castillo | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Zapatos_Viejos_CTG_11_2019_2831.jpg"}

### 10. Monumento a los Zapatos Viejos

Muy cerca del castillo, estas botas gigantes homenajean el poema en el que Luis Carlos López comparó el cariño por su ciudad con el que se les tiene a los zapatos viejos. Foto obligada y rápida.
:::

:::lugar Convento de La Popa
![Vista de Cartagena desde el cerro de La Popa](/img/blog/lugares-cartagena/popa-vista.webp "La ciudad y el mar desde el cerro | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:View_of_Cartagena_from_Convento_de_Santa_Cruz_de_la_Popa_02.jpg"}
![Patio con arcos y plantas del convento](/img/blog/lugares-cartagena/popa-patio.webp "El patio del convento | Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Patio_Convento_de_la_Popa_CTG_11_2019_1844.jpg"}

### 11. Convento de La Popa

En la cima del cerro más alto de la ciudad, a unos 150 metros, un convento del siglo XVII cuida a la Virgen de la Candelaria. El patio florecido es hermoso, pero la razón para subir es la vista: el castillo, la bahía y Bocagrande en un solo cuadro.

**Consejo:** sube en taxi o con transporte acordado, ida y vuelta; no es una subida para hacer a pie.
:::

Para una fortaleza más tranquila, el Fuerte de San Fernando de Bocachica vigila la entrada de la bahía y se llega en lancha. El Fuerte de San Sebastián del Pastelillo queda en Manga.

## Getsemaní y sus alrededores

:::lugar Barrio Getsemaní
![Esquina de Getsemaní con balcón de madera y zócalo azul](/img/blog/lugares-cartagena/getsemani-calle.webp "Una esquina del barrio | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Getsemani_Street_Scene,_Cartagena,_Colombia_(24290038690).jpg"}

### 12. Barrio Getsemaní

Fue el barrio popular extramuros y cuna de la independencia; hoy mezcla murales, hostales, cafés y vecinos que sacan la silla a la puerta. Camínalo de día por el color y de noche por el ambiente.
:::

:::lugar Plaza de la Trinidad
![Plaza de la Trinidad con árboles y bancas](/img/blog/lugares-cartagena/trinidad.webp "La plaza, de día | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plaza_Trinidad,_Getsemani_Street_Scene,_Cartagena,_Colombia_(24503272541).jpg"}

### 13. Plaza de la Trinidad

El corazón de Getsemaní. Al caer la tarde se llena de comida callejera, música y conversaciones. No hace falta plan: basta con sentarse.
:::

:::lugar Parque del Centenario
![Perezoso entre las ramas del parque](/img/blog/lugares-cartagena/centenario.webp "Un perezoso entre las ramas | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Sloth_in_Centenario_Park,_Cartagena_02.jpg"}

### 14. Parque del Centenario

Un respiro verde entre el centro y Getsemaní, creado para los cien años de la independencia. Mira hacia arriba: en sus árboles viven perezosos y monos. Obsérvalos sin tocarlos ni darles comida.
:::

## Islas y playas

:::imagen-carrusel
![Vista aérea de Playa Blanca, en Barú](/img/blog/lugares-cartagena/playa-blanca.webp "Playa Blanca desde el aire | Felipeortegag · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Playa_Blanca,_Bar%C3%BA.jpg"}
![Vista aérea de las Islas del Rosario](/img/blog/lugares-cartagena/islas-rosario.webp "Islas del Rosario desde el aire | República de Colombia · Dominio público · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:20251217_Islas_del_Rosario_Comunidad_Energetica_-_888.jpg"}
![Atardecer rojo sobre la playa de Bocagrande](/img/blog/lugares-cartagena/bocagrande.webp "Atardecer en Bocagrande | Pedro Szekely · CC BY 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Playa_de_Bocagrande,_Cartagena,_Colombia.jpg"}
![Olas en Playa Blanca al atardecer](/img/blog/lugares-cartagena/playa-blanca-atardecer.webp "Fin de tarde en Barú | TitiNicola · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Atardecer_en_Playa_Blanca_-_Isla_Bar%C3%BA_2.jpg"}
![Palmeras junto al mar en las Islas del Rosario](/img/blog/lugares-cartagena/islas-rosario-palmeras.webp "Sombra de palmeras | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23938738774).jpg"}
:::

Las playas de la ciudad son prácticas; las de postal están en las islas y en Barú. Esta comparación te ayuda a escoger:

<!-- ancho: 28 36 36 -->

| Lugar | Cómo es | Ideal para |
|---|---|---|
| Islas del Rosario | Archipiélago con corales, en lancha | Careteo y un día completo de mar |
| Playa Blanca (Barú) | Arena clara, por lancha o carretera | Playa clásica, mejor entre semana |
| Tierra Bomba | Isla cercana, frente a la ciudad | Medio día sin ir lejos |
| Cholón | Bahía de aguas bajas y ambiente de fiesta | Grupos y música |
| Playa de Bocagrande | Playa urbana junto a los hoteles | Un baño rápido |
| La Boquilla | Pueblo de pescadores y manglar | Cocina local y naturaleza |

### 15. Islas del Rosario

Un conjunto de islas coralinas dentro de un parque nacional natural. El agua transparente invita a caretear. Elige operadores formales, usa chaleco y no toques los corales.

### 16. Playa Blanca (Barú)

La arena más famosa de la zona. En temporada alta se llena mucho: madruga o ve entre semana.

### 17. Tierra Bomba

A pocos minutos en lancha, regala una de las mejores vistas del perfil de Bocagrande.

:::imagen-panoramica
![Perfil de edificios de Cartagena visto desde Tierra Bomba](/img/blog/lugares-cartagena/tierra-bomba.webp "Cartagena vista desde Tierra Bomba | LauFlorez · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cartagena_desde_tierra_bomba.jpg"}
:::

### 18. Cholón

Una bahía tranquila de Barú convertida en punto de encuentro de lanchas. Los fines de semana manda la fiesta; si buscas silencio, elige otra playa.

### 19. Playa de Bocagrande

Larga, urbana y sin lanchas de por medio. Los atardeceres compensan el agua oscura.

### 20. La Boquilla

:::imagen-horizontal
![Playa amplia de La Boquilla con kioscos de palma](/img/blog/lugares-cartagena/boquilla.webp "La playa de La Boquilla | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Playa_La_Boquilla,_Cartagena.jpg"}
:::

Al norte, esta comunidad de pescadores ofrece playas amplias, recorridos por los manglares y pescado recién hecho.

## Un poco más lejos

:::lugar Volcán del Totumo
![Cono del volcán de lodo del Totumo](/img/blog/lugares-cartagena/totumo.webp "El cono del volcán de lodo | Dasha Shishkova · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Volc%C3%A1n_del_Totumo.jpg"}

### 21. Volcán del Totumo

A unos cincuenta kilómetros, en Santa Catalina, un pequeño cono guarda un baño de lodo tibio en el que se flota sin esfuerzo. Lleva ropa que se pueda ensuciar y muda de repuesto.
:::

### 22. Aviario Nacional de Colombia

En Barú, senderos a la sombra recorren ambientes de selva, costa y desierto con aves de todo el país. Combina bien con una visita a la playa y gusta mucho a los niños.

## Tres paradas para cerrar

### 23. Monumento a la India Catalina

Símbolo de la ciudad, a la salida del centro y cerca de la muralla.

### 24. Casa Museo Rafael Núñez

La casa del presidente y autor de la letra del himno nacional, en el barrio El Cabrero. De madera, luminosa y poco concurrida.

### 25. Baluarte de Santo Domingo

Termina donde empezaste: sobre la muralla, mirando el mar.

## Cómo organizar tu visita

<!-- ancho: 18 82 -->

| Días | Ruta sugerida |
|---|---|
| 1 | Castillo temprano, plazas y Las Bóvedas, atardecer en la muralla |
| 3 | Lo anterior, más Getsemaní y La Popa el segundo día, e islas o Barú el tercero |
| 5 | Suma el Totumo o La Boquilla, museos y otra playa |

- **Con lluvia:** Palacio de la Inquisición, Museo del Oro y Museo Naval.
- **Con niños:** castillo, Parque del Centenario y aviario.
- **Sin gastar:** murallas, plazas, murales de Getsemaní y playas urbanas.
- **De noche:** Plaza de la Trinidad y el centro iluminado.

## Preguntas frecuentes

### ¿Cuántos días se necesitan para conocer Cartagena?

Tres días bastan para el centro, el castillo, Getsemaní y una playa. Con cinco puedes ir sin afán.

### ¿Cuál es la mejor época para ir?

De diciembre a abril llueve menos, pero hay más visitantes. De mayo a noviembre hay más lluvia, por lo general repartida en aguaceros.

### ¿Se puede recorrer el centro sin guía?

Sí. Es plano y se camina fácil. Un guía acreditado aporta contexto en el castillo y en Getsemaní.

### ¿Cuánto cuestan las entradas?

Las murallas, las plazas y los barrios son gratuitos. Los museos, el castillo y el convento pueden cobrar; confirma tarifas y horarios antes de ir.

---

*Las fotos conservan la licencia libre que indica cada pie; se redujeron y, en algunos casos, se recortan al mostrarse. La portada es de Bernard Gagnon (CC BY-SA 4.0, Wikimedia Commons).*', '<p>Cartagena cabe en un fin de semana, pero se disfruta mejor sin prisa. En pocas cuadras hay murallas de piedra, plazas con historia, balcones llenos de flores y un barrio que convirtió sus paredes en galería. A una lancha de distancia, el mar cambia de color.</p>
<p>Reunimos los lugares que vale la pena conocer, agrupados por zonas para que camines menos y veas más.</p>
<blockquote>
<p><strong>Para planear rápido.</strong> Con <strong>un día</strong>: el castillo por la mañana, el centro por la tarde y el atardecer en la muralla. Con <strong>tres días</strong>: suma <a href="/lugares/barrio-getsemani-cartagena-de-indias">Getsemaní</a>, La Popa y una playa. Con <strong>cinco</strong>: agrega otra isla y el volcán del Totumo.</p>
</blockquote>
<h2 id="el-centro-historico">El centro histórico</h2>
<p>El puerto, las fortalezas y el conjunto monumental de Cartagena son Patrimonio de la Humanidad desde 1984. El centro es plano y compacto: lo mejor es recorrerlo a pie, temprano o cuando baja el sol.</p>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-3">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/murallas.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El camino sobre la muralla · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/murallas.webp" alt="Camino sobre la muralla junto al baluarte de Santo Domingo" loading="lazy" decoding="async" /></a><figcaption>El camino sobre la muralla <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Muralla_%26_Baluarte_de_Santo_Domingo_CTG_11_2019_2149.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/portada-atardecer.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Atardecer frente al mar · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/portada-atardecer.webp" alt="Dos personas sentadas en la muralla frente al mar al atardecer" loading="lazy" decoding="async" /></a><figcaption>Atardecer frente al mar <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Atardecer_CTG_11_2019_9832.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/murallas-cometas.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Cometas al caer la tarde · Foto: Jami430 · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/murallas-cometas.webp" alt="Galería de arcos de Las Bóvedas con cometas en un cielo naranja" loading="lazy" decoding="async" /></a><figcaption>Cometas al caer la tarde <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:City_walls_at_sunset_in_Cartagena,_Colombia_while_people_fly_kites.jpg" target="_blank" rel="noopener nofollow">Foto: Jami430 · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="murallas-de-cartagena"><a href="/lugares/murallas-de-cartagena-cartagena-de-indias">1. Murallas de Cartagena</a></h3>
<p>Unos once kilómetros de muros y baluartes levantados desde finales del siglo XVI para defender la ciudad de piratas y flotas enemigas. Hoy son el mejor paseo gratuito: se camina por encima, con el Caribe a un lado y los tejados coloniales al otro. El tramo del <a href="/lugares/baluarte-de-santo-domingo-cartagena-de-indias">Baluarte de Santo Domingo</a> es el más buscado para ver caer el sol.</p>
<p><strong>Consejo:</strong> llega una media hora antes del atardecer y lleva agua; casi no hay sombra.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/murallas-de-cartagena-cartagena-de-indias">Ver la ficha de Murallas de Cartagena</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/torre-reloj.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La puerta de entrada al centro · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/torre-reloj.webp" alt="Torre del Reloj y entrada a la ciudad amurallada" loading="lazy" decoding="async" /></a><figcaption>La puerta de entrada al centro <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Puerta_del_Reloj,_Cartagena_03.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="torre-del-reloj"><a href="/lugares/torre-del-reloj-cartagena-de-indias">2. Torre del Reloj</a></h3>
<p>Es la entrada más fotografiada de la ciudad amurallada. Al cruzar sus arcos aparece la <a href="/lugares/plaza-de-los-coches-cartagena-de-indias">Plaza de los Coches</a>, con sus balcones y los dulces típicos del Portal. Afuera esperan el <a href="/lugares/camellon-de-los-martires-cartagena-de-indias">Camellón de los Mártires</a> y el <a href="/lugares/muelle-de-los-pegasos-cartagena-de-indias">Muelle de los Pegasos</a>, frente a la bahía.</p>
<p><strong>Consejo:</strong> vuelve de noche, cuando la torre se ilumina.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/torre-del-reloj-cartagena-de-indias">Ver la ficha de Torre del Reloj</a></p>
</div>
</section>
<h3 id="las-plazas-santo-domingo-bolivar-aduana-y-san-pedro">3. Las plazas: Santo Domingo, Bolívar, Aduana y San Pedro</h3>
<div class="blog-media blog-media--columns blog-media--cols-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/plaza-santo-domingo.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Plaza de Santo Domingo · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/plaza-santo-domingo.webp" alt="Plaza de Santo Domingo con terrazas y fachadas amarillas" loading="lazy" decoding="async" /></a><figcaption>Plaza de Santo Domingo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plaza_Santo_Domingo,_Cartagena.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/plaza-san-pedro.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Plaza de San Pedro Claver · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/plaza-san-pedro.webp" alt="Plaza de San Pedro Claver con fachadas coloniales" loading="lazy" decoding="async" /></a><figcaption>Plaza de San Pedro Claver <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plaza_de_San_Pedro_Claver,_Cartagena_01.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>Cada plaza tiene su carácter. La <a href="/lugares/plaza-de-santo-domingo-cartagena-de-indias">Plaza de Santo Domingo</a> reúne terrazas, música y la <em>Gertrudis</em> de Botero frente a la <a href="/lugares/iglesia-de-santo-domingo-cartagena-de-indias">Iglesia de Santo Domingo</a>. La <a href="/lugares/plaza-de-bolivar-cartagena-de-indias">Plaza de Bolívar</a> es la de la sombra y los bancos para descansar. La <a href="/lugares/plaza-de-la-aduana-cartagena-de-indias">Plaza de la Aduana</a> es la más amplia, y a pocos pasos está el <a href="/lugares/santuario-de-san-pedro-claver-cartagena-de-indias">Santuario de San Pedro Claver</a>, dedicado al sacerdote que defendió a los africanos esclavizados.</p>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/catedral.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La portada de piedra de la catedral · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/catedral.webp" alt="Portada lateral de piedra de la catedral" loading="lazy" decoding="async" /></a><figcaption>La portada de piedra de la catedral <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Catedral_de_Santa_Catalina_de_Alejandr%C3%ADa,_Cartagena_06.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="catedral-de-santa-catalina-de-alejandria"><a href="/lugares/catedral-de-santa-catalina-de-alejandria-cartagena-de-indias">4. Catedral de Santa Catalina de Alejandría</a></h3>
<p>Su torre de colores asoma entre los tejados y sirve para orientarse en el centro. La fachada de piedra es sobria y el interior, fresco: un buen alto en la caminata. Si hay misa, entra en silencio y sin fotos.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/catedral-de-santa-catalina-de-alejandria-cartagena-de-indias">Ver la ficha de Catedral de Santa Catalina de Alejandría</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/inquisicion.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La portada barroca, frente a la plaza · Foto: Dr. Thomas Liptak · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/inquisicion.webp" alt="Portada barroca del Palacio de la Inquisición" loading="lazy" decoding="async" /></a><figcaption>La portada barroca, frente a la plaza <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Colombia,_Cartagena,_Palacio_de_la_Inquisici%C3%B3n.jpg" target="_blank" rel="noopener nofollow">Foto: Dr. Thomas Liptak · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="palacio-de-la-inquisicion"><a href="/lugares/palacio-de-la-inquisicion-cartagena-de-indias">5. Palacio de la Inquisición</a></h3>
<p>Una de las casas coloniales más bellas de la ciudad guarda uno de sus capítulos más duros: aquí funcionó el tribunal del Santo Oficio. Hoy es museo histórico y ayuda a entender la Cartagena virreinal más allá de la postal.</p>
<p><strong>Consejo:</strong> es un buen plan para las horas de más calor o si llueve.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/palacio-de-la-inquisicion-cartagena-de-indias">Ver la ficha de Palacio de la Inquisición</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/museo-oro.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Fachada del museo · Foto: Xemenendura · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/museo-oro.webp" alt="Fachada del Museo del Oro Zenú" loading="lazy" decoding="async" /></a><figcaption>Fachada del museo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Museo_del_Oro_Zen%C3%BA_0.jpg" target="_blank" rel="noopener nofollow">Foto: Xemenendura · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="museo-del-oro-zenu"><a href="/lugares/museo-del-oro-zenu-cartagena-de-indias">6. Museo del Oro Zenú</a></h3>
<p>Pequeño y muy bien contado: orfebrería, cerámica y la ingeniería hidráulica del pueblo zenú, que habitó las llanuras inundables del Caribe mucho antes de la llegada de los españoles.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/museo-del-oro-zenu-cartagena-de-indias">Ver la ficha de Museo del Oro Zenú</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/teatro.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Fachada del antiguo Teatro Heredia · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/teatro.webp" alt="Fachada del Teatro Adolfo Mejía" loading="lazy" decoding="async" /></a><figcaption>Fachada del antiguo Teatro Heredia <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Teatro_Adolfo_Mej%C3%ADa,_Cartagena_03.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="teatro-adolfo-mejia"><a href="/lugares/teatro-adolfo-mejia-cartagena-de-indias">7. Teatro Adolfo Mejía</a></h3>
<p>El antiguo Teatro Heredia abrió en 1911 y es una joya de la ciudad. Si no alcanzas a ver una función, su fachada y la plaza cercana justifican el desvío.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/teatro-adolfo-mejia-cartagena-de-indias">Ver la ficha de Teatro Adolfo Mejía</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/bovedas-galeria.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La larga galería de arcos · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/bovedas-galeria.webp" alt="Galería de arcos amarillos de Las Bóvedas" loading="lazy" decoding="async" /></a><figcaption>La larga galería de arcos <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Galeria_de_las_Bovedas,_Cartagena,_Colombia_(24051810139).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/bovedas.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Detalle en cerámica · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/bovedas.webp" alt="Placa de cerámica en un muro amarillo de Las Bóvedas" loading="lazy" decoding="async" /></a><figcaption>Detalle en cerámica <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plaza_de_Las_B%C3%B3vedas,_Cartagena.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="las-bovedas"><a href="/lugares/las-bovedas-cartagena-de-indias">8. Las Bóvedas</a></h3>
<p>Construidas al final del periodo colonial, pegadas a la muralla, fueron depósito y cárcel. Hoy sus arcos amarillos protegen tiendas de artesanías: es un sitio cómodo para comprar mochilas, sombreros y recuerdos.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/las-bovedas-cartagena-de-indias">Ver la ficha de Las Bóvedas</a></p>
</div>
</section>
<p>¿Te sobra tiempo en el centro? Acércate al <a href="/lugares/museo-naval-del-caribe-cartagena-de-indias">Museo Naval del Caribe</a>, al <a href="/lugares/museo-de-arte-moderno-de-cartagena-cartagena-de-indias">Museo de Arte Moderno de Cartagena</a> o a la <a href="/lugares/plaza-de-san-diego-cartagena-de-indias">Plaza de San Diego</a>, rodeada de restaurantes y artesanos.</p>
<h2 id="fuertes-y-miradores">Fuertes y miradores</h2>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-3">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/san-felipe.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La fortaleza sobre el cerro de San Lázaro · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/san-felipe.webp" alt="Castillo de San Felipe de Barajas sobre el cerro de San Lázaro" loading="lazy" decoding="async" /></a><figcaption>La fortaleza sobre el cerro de San Lázaro <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Panorama_Castillo_San_Felipe_de_Barajas_CTG_11_2019_2864.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/san-felipe-garita.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Garita y cañón · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/san-felipe-garita.webp" alt="Garita y cañón en lo alto del castillo" loading="lazy" decoding="async" /></a><figcaption>Garita y cañón <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Garita_Castillo_San_Felipe_de_Barajas_CTG_11_2019_3009.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/san-felipe-tunel.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Los túneles · Foto: O--o · CC BY 3.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/san-felipe-tunel.webp" alt="Túnel del Castillo de San Felipe" loading="lazy" decoding="async" /></a><figcaption>Los túneles <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cartagena_de_Indias_-_Castello_di_San_Felipe_de_Barajas_-_cunicolo.jpg" target="_blank" rel="noopener nofollow">Foto: O--o · CC BY 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="castillo-de-san-felipe-de-barajas"><a href="/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias">9. Castillo de San Felipe de Barajas</a></h3>
<p>La gran fortaleza de Cartagena impresiona por fuera y sorprende por dentro: rampas, baterías escalonadas y túneles pensados para escuchar al enemigo. Formó parte de la defensa que rechazó el ataque del almirante Vernon en 1741.</p>
<p><strong>Consejo:</strong> ve a primera hora, con calzado cómodo, y reserva entre hora y media y dos horas.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias">Ver la ficha de Castillo de San Felipe de Barajas</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/zapatos-viejos.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La escultura, cerca del castillo · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/zapatos-viejos.webp" alt="Escultura de los Zapatos Viejos" loading="lazy" decoding="async" /></a><figcaption>La escultura, cerca del castillo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Zapatos_Viejos_CTG_11_2019_2831.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="monumento-a-los-zapatos-viejos"><a href="/lugares/monumento-a-los-zapatos-viejos-cartagena-de-indias">10. Monumento a los Zapatos Viejos</a></h3>
<p>Muy cerca del castillo, estas botas gigantes homenajean el poema en el que Luis Carlos López comparó el cariño por su ciudad con el que se les tiene a los zapatos viejos. Foto obligada y rápida.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/monumento-a-los-zapatos-viejos-cartagena-de-indias">Ver la ficha de Monumento a los Zapatos Viejos</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/popa-vista.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La ciudad y el mar desde el cerro · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/popa-vista.webp" alt="Vista de Cartagena desde el cerro de La Popa" loading="lazy" decoding="async" /></a><figcaption>La ciudad y el mar desde el cerro <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:View_of_Cartagena_from_Convento_de_Santa_Cruz_de_la_Popa_02.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/popa-patio.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El patio del convento · Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/popa-patio.webp" alt="Patio con arcos y plantas del convento" loading="lazy" decoding="async" /></a><figcaption>El patio del convento <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Patio_Convento_de_la_Popa_CTG_11_2019_1844.jpg" target="_blank" rel="noopener nofollow">Foto: Mario Roberto Durán Ortiz · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="convento-de-la-popa"><a href="/lugares/convento-de-la-popa-cartagena-de-indias">11. Convento de La Popa</a></h3>
<p>En la cima del cerro más alto de la ciudad, a unos 150 metros, un convento del siglo XVII cuida a la Virgen de la Candelaria. El patio florecido es hermoso, pero la razón para subir es la vista: el castillo, la bahía y Bocagrande en un solo cuadro.</p>
<p><strong>Consejo:</strong> sube en taxi o con transporte acordado, ida y vuelta; no es una subida para hacer a pie.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/convento-de-la-popa-cartagena-de-indias">Ver la ficha de Convento de La Popa</a></p>
</div>
</section>
<p>Para una fortaleza más tranquila, el <a href="/lugares/fuerte-de-san-fernando-de-bocachica-cartagena-de-indias">Fuerte de San Fernando de Bocachica</a> vigila la entrada de la bahía y se llega en lancha. El <a href="/lugares/fuerte-de-san-sebastian-del-pastelillo-cartagena-de-indias">Fuerte de San Sebastián del Pastelillo</a> queda en Manga.</p>
<h2 id="getsemani-y-sus-alrededores">Getsemaní y sus alrededores</h2>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/getsemani-calle.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Una esquina del barrio · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/getsemani-calle.webp" alt="Esquina de Getsemaní con balcón de madera y zócalo azul" loading="lazy" decoding="async" /></a><figcaption>Una esquina del barrio <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Getsemani_Street_Scene,_Cartagena,_Colombia_(24290038690).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="barrio-getsemani"><a href="/lugares/barrio-getsemani-cartagena-de-indias">12. Barrio Getsemaní</a></h3>
<p>Fue el barrio popular extramuros y cuna de la independencia; hoy mezcla murales, hostales, cafés y vecinos que sacan la silla a la puerta. Camínalo de día por el color y de noche por el ambiente.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/barrio-getsemani-cartagena-de-indias">Ver la ficha de Barrio Getsemaní</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/trinidad.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La plaza, de día · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/trinidad.webp" alt="Plaza de la Trinidad con árboles y bancas" loading="lazy" decoding="async" /></a><figcaption>La plaza, de día <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plaza_Trinidad,_Getsemani_Street_Scene,_Cartagena,_Colombia_(24503272541).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="plaza-de-la-trinidad"><a href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">13. Plaza de la Trinidad</a></h3>
<p>El corazón de Getsemaní. Al caer la tarde se llena de comida callejera, música y conversaciones. No hace falta plan: basta con sentarse.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">Ver la ficha de Plaza de la Trinidad</a></p>
</div>
</section>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/centenario.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Un perezoso entre las ramas · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/centenario.webp" alt="Perezoso entre las ramas del parque" loading="lazy" decoding="async" /></a><figcaption>Un perezoso entre las ramas <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Sloth_in_Centenario_Park,_Cartagena_02.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="parque-del-centenario"><a href="/lugares/parque-del-centenario-cartagena-de-indias">14. Parque del Centenario</a></h3>
<p>Un respiro verde entre el centro y Getsemaní, creado para los cien años de la independencia. Mira hacia arriba: en sus árboles viven perezosos y monos. Obsérvalos sin tocarlos ni darles comida.</p>
<p class="blog-place__more"><a class="blog-place__link" href="/lugares/parque-del-centenario-cartagena-de-indias">Ver la ficha de Parque del Centenario</a></p>
</div>
</section>
<h2 id="islas-y-playas">Islas y playas</h2>
<div class="blog-media blog-media--carousel" data-gallery-carousel>
<div class="blog-carousel__track" data-gallery-track tabindex="0" role="group" aria-label="Galería de fotos">
<figure class="blog-media__item" data-gallery-slide><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/playa-blanca.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Playa Blanca desde el aire · Foto: Felipeortegag · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/playa-blanca.webp" alt="Vista aérea de Playa Blanca, en Barú" loading="lazy" decoding="async" /></a><figcaption>Playa Blanca desde el aire <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Playa_Blanca,_Bar%C3%BA.jpg" target="_blank" rel="noopener nofollow">Foto: Felipeortegag · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item" data-gallery-slide><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/islas-rosario.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Islas del Rosario desde el aire · Foto: República de Colombia · Dominio público · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/islas-rosario.webp" alt="Vista aérea de las Islas del Rosario" loading="lazy" decoding="async" /></a><figcaption>Islas del Rosario desde el aire <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:20251217_Islas_del_Rosario_Comunidad_Energetica_-_888.jpg" target="_blank" rel="noopener nofollow">Foto: República de Colombia · Dominio público · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item" data-gallery-slide><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/bocagrande.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Atardecer en Bocagrande · Foto: Pedro Szekely · CC BY 2.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/bocagrande.webp" alt="Atardecer rojo sobre la playa de Bocagrande" loading="lazy" decoding="async" /></a><figcaption>Atardecer en Bocagrande <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Playa_de_Bocagrande,_Cartagena,_Colombia.jpg" target="_blank" rel="noopener nofollow">Foto: Pedro Szekely · CC BY 2.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item" data-gallery-slide><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/playa-blanca-atardecer.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Fin de tarde en Barú · Foto: TitiNicola · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/playa-blanca-atardecer.webp" alt="Olas en Playa Blanca al atardecer" loading="lazy" decoding="async" /></a><figcaption>Fin de tarde en Barú <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Atardecer_en_Playa_Blanca_-_Isla_Bar%C3%BA_2.jpg" target="_blank" rel="noopener nofollow">Foto: TitiNicola · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item" data-gallery-slide><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/islas-rosario-palmeras.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Sombra de palmeras · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/islas-rosario-palmeras.webp" alt="Palmeras junto al mar en las Islas del Rosario" loading="lazy" decoding="async" /></a><figcaption>Sombra de palmeras <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23938738774).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-carousel__bar"><button type="button" data-gallery-prev aria-label="Foto anterior">‹</button>
<span data-gallery-count>1 de 5</span>
<button type="button" data-gallery-next aria-label="Foto siguiente">›</button></div>
</div>
<p>Las playas de la ciudad son prácticas; las de postal están en las islas y en Barú. Esta comparación te ayuda a escoger:</p>
<!-- ancho: 28 36 36 -->
<table>
<col style="width:28%" />
<col style="width:36%" />
<col style="width:36%" />
<col style="width:0%" />
<thead>
<tr>
<th>Lugar</th>
<th>Cómo es</th>
<th>Ideal para</th>
</tr>
</thead>
<tbody>
<tr>
<td><a href="/lugares/islas-del-rosario-cartagena-de-indias">Islas del Rosario</a></td>
<td>Archipiélago con corales, en lancha</td>
<td>Careteo y un día completo de mar</td>
</tr>
<tr>
<td><a href="/lugares/playa-blanca-baru-cartagena-de-indias">Playa Blanca (Barú)</a></td>
<td>Arena clara, por lancha o carretera</td>
<td>Playa clásica, mejor entre semana</td>
</tr>
<tr>
<td>Tierra Bomba</td>
<td>Isla cercana, frente a la ciudad</td>
<td>Medio día sin ir lejos</td>
</tr>
<tr>
<td>Cholón</td>
<td>Bahía de aguas bajas y ambiente de fiesta</td>
<td>Grupos y música</td>
</tr>
<tr>
<td><a href="/lugares/playa-de-bocagrande-cartagena-de-indias">Playa de Bocagrande</a></td>
<td>Playa urbana junto a los hoteles</td>
<td>Un baño rápido</td>
</tr>
<tr>
<td><a href="/lugares/la-boquilla-cartagena-de-indias">La Boquilla</a></td>
<td>Pueblo de pescadores y manglar</td>
<td>Cocina local y naturaleza</td>
</tr>
</tbody>
</table>
<h3 id="islas-del-rosario"><a href="/lugares/islas-del-rosario-cartagena-de-indias">15. Islas del Rosario</a></h3>
<p>Un conjunto de islas coralinas dentro de un parque nacional natural. El agua transparente invita a caretear. Elige operadores formales, usa chaleco y no toques los corales.</p>
<h3 id="playa-blanca-baru"><a href="/lugares/playa-blanca-baru-cartagena-de-indias">16. Playa Blanca (Barú)</a></h3>
<p>La arena más famosa de la zona. En temporada alta se llena mucho: madruga o ve entre semana.</p>
<h3 id="tierra-bomba">17. Tierra Bomba</h3>
<p>A pocos minutos en lancha, regala una de las mejores vistas del perfil de Bocagrande.</p>
<div class="blog-media blog-media--panorama">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/tierra-bomba.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Cartagena vista desde Tierra Bomba · Foto: LauFlorez · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/tierra-bomba.webp" alt="Perfil de edificios de Cartagena visto desde Tierra Bomba" loading="lazy" decoding="async" /></a><figcaption>Cartagena vista desde Tierra Bomba <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cartagena_desde_tierra_bomba.jpg" target="_blank" rel="noopener nofollow">Foto: LauFlorez · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="cholon">18. Cholón</h3>
<p>Una bahía tranquila de Barú convertida en punto de encuentro de lanchas. Los fines de semana manda la fiesta; si buscas silencio, elige otra playa.</p>
<h3 id="playa-de-bocagrande"><a href="/lugares/playa-de-bocagrande-cartagena-de-indias">19. Playa de Bocagrande</a></h3>
<p>Larga, urbana y sin lanchas de por medio. Los atardeceres compensan el agua oscura.</p>
<h3 id="la-boquilla"><a href="/lugares/la-boquilla-cartagena-de-indias">20. La Boquilla</a></h3>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/boquilla.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La playa de La Boquilla · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/boquilla.webp" alt="Playa amplia de La Boquilla con kioscos de palma" loading="lazy" decoding="async" /></a><figcaption>La playa de La Boquilla <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Playa_La_Boquilla,_Cartagena.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>Al norte, esta comunidad de pescadores ofrece playas amplias, recorridos por los manglares y pescado recién hecho.</p>
<h2 id="un-poco-mas-lejos">Un poco más lejos</h2>
<section class="blog-place">
<div class="blog-media blog-media--mosaic blog-media--mosaic-1">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/lugares-cartagena/totumo.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El cono del volcán de lodo · Foto: Dasha Shishkova · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/lugares-cartagena/totumo.webp" alt="Cono del volcán de lodo del Totumo" loading="lazy" decoding="async" /></a><figcaption>El cono del volcán de lodo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Volc%C3%A1n_del_Totumo.jpg" target="_blank" rel="noopener nofollow">Foto: Dasha Shishkova · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<div class="blog-place__body">
<h3 id="volcan-del-totumo">21. Volcán del Totumo</h3>
<p>A unos cincuenta kilómetros, en Santa Catalina, un pequeño cono guarda un baño de lodo tibio en el que se flota sin esfuerzo. Lleva ropa que se pueda ensuciar y muda de repuesto.</p>
</div>
</section>
<h3 id="aviario-nacional-de-colombia">22. Aviario Nacional de Colombia</h3>
<p>En Barú, senderos a la sombra recorren ambientes de selva, costa y desierto con aves de todo el país. Combina bien con una visita a la playa y gusta mucho a los niños.</p>
<h2 id="tres-paradas-para-cerrar">Tres paradas para cerrar</h2>
<h3 id="monumento-a-la-india-catalina"><a href="/lugares/monumento-a-la-india-catalina-cartagena-de-indias">23. Monumento a la India Catalina</a></h3>
<p>Símbolo de la ciudad, a la salida del centro y cerca de la muralla.</p>
<h3 id="casa-museo-rafael-nunez"><a href="/lugares/casa-museo-rafael-nunez-cartagena-de-indias">24. Casa Museo Rafael Núñez</a></h3>
<p>La casa del presidente y autor de la letra del himno nacional, en el barrio El Cabrero. De madera, luminosa y poco concurrida.</p>
<h3 id="baluarte-de-santo-domingo"><a href="/lugares/baluarte-de-santo-domingo-cartagena-de-indias">25. Baluarte de Santo Domingo</a></h3>
<p>Termina donde empezaste: sobre la muralla, mirando el mar.</p>
<h2 id="como-organizar-tu-visita">Cómo organizar tu visita</h2>
<!-- ancho: 18 82 -->
<table>
<col style="width:18%" />
<col style="width:82%" />
<col style="width:0%" />
<thead>
<tr>
<th>Días</th>
<th>Ruta sugerida</th>
</tr>
</thead>
<tbody>
<tr>
<td>1</td>
<td>Castillo temprano, plazas y <a href="/lugares/las-bovedas-cartagena-de-indias">Las Bóvedas</a>, atardecer en la muralla</td>
</tr>
<tr>
<td>3</td>
<td>Lo anterior, más Getsemaní y La Popa el segundo día, e islas o Barú el tercero</td>
</tr>
<tr>
<td>5</td>
<td>Suma el Totumo o La Boquilla, museos y otra playa</td>
</tr>
</tbody>
</table>
<ul>
<li><strong>Con lluvia:</strong> <a href="/lugares/palacio-de-la-inquisicion-cartagena-de-indias">Palacio de la Inquisición</a>, Museo del Oro y Museo Naval.</li>
<li><strong>Con niños:</strong> castillo, <a href="/lugares/parque-del-centenario-cartagena-de-indias">Parque del Centenario</a> y aviario.</li>
<li><strong>Sin gastar:</strong> murallas, plazas, murales de Getsemaní y playas urbanas.</li>
<li><strong>De noche:</strong> <a href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">Plaza de la Trinidad</a> y el centro iluminado.</li>
</ul>
<h2 id="preguntas-frecuentes">Preguntas frecuentes</h2>
<h3 id="cuantos-dias-se-necesitan-para-conocer-cartagena">¿Cuántos días se necesitan para conocer Cartagena?</h3>
<p>Tres días bastan para el centro, el castillo, Getsemaní y una playa. Con cinco puedes ir sin afán.</p>
<h3 id="cual-es-la-mejor-epoca-para-ir">¿Cuál es la mejor época para ir?</h3>
<p>De diciembre a abril llueve menos, pero hay más visitantes. De mayo a noviembre hay más lluvia, por lo general repartida en aguaceros.</p>
<h3 id="se-puede-recorrer-el-centro-sin-guia">¿Se puede recorrer el centro sin guía?</h3>
<p>Sí. Es plano y se camina fácil. Un guía acreditado aporta contexto en el castillo y en Getsemaní.</p>
<h3 id="cuanto-cuestan-las-entradas">¿Cuánto cuestan las entradas?</h3>
<p>Las murallas, las plazas y los barrios son gratuitos. Los museos, el castillo y el convento pueden cobrar; confirma tarifas y horarios antes de ir.</p>
<hr />
<p><em>Las fotos conservan la licencia libre que indica cada pie; se redujeron y, en algunos casos, se recortan al mostrarse. La portada es de Bernard Gagnon (CC BY-SA 4.0, Wikimedia Commons).</em></p>
', 'Cartagena cabe en un fin de semana, pero se disfruta mejor sin prisa. En pocas cuadras hay murallas de piedra, plazas con historia, balcones llenos de flores y un barrio que convirtió sus paredes en galería. A una lancha de distancia, el mar cambia de color.
Reunimos los lugares que vale la pena conocer, agrupados por zonas para que camines menos y veas más.
Para planear rápido. Con un día: el castillo por la mañana, el centro por la tarde y el atardecer en la muralla. Con tres días: suma Getsemaní, La Popa y una playa. Con cinco: agrega otra isla y el volcán del Totumo.
El centro histórico
El puerto, las fortalezas y el conjunto monumental de Cartagena son Patrimonio de la Humanidad desde 1984. El centro es plano y compacto: lo mejor es recorrerlo a pie, temprano o cuando baja el sol.
Camino sobre la muralla junto al baluarte de Santo DomingoDos personas sentadas en la muralla frente al mar al atardecerGalería de arcos de Las Bóvedas con cometas en un cielo naranja
1. Murallas de Cartagena
Unos once kilómetros de muros y baluartes levantados desde finales del siglo XVI para defender la ciudad de piratas y flotas enemigas. Hoy son el mejor paseo gratuito: se camina por encima, con el Caribe a un lado y los tejados coloniales al otro. El tramo del Baluarte de Santo Domingo es el más buscado para ver caer el sol.
Consejo: llega una media hora antes del atardecer y lleva agua; casi no hay sombra.
Torre del Reloj y entrada a la ciudad amurallada
2. Torre del Reloj
Es la entrada más fotografiada de la ciudad amurallada. Al cruzar sus arcos aparece la Plaza de los Coches, con sus balcones y los dulces típicos del Portal. Afuera esperan el Camellón de los Mártires y el Muelle de los Pegasos, frente a la bahía.
Consejo: vuelve de noche, cuando la torre se ilumina.
3. Las plazas: Santo Domingo, Bolívar, Aduana y San Pedro
Plaza de Santo Domingo con terrazas y fachadas amarillasPlaza de San Pedro Claver con fachadas coloniales
Cada plaza tiene su carácter. La Plaza de Santo Domingo reúne terrazas, música y la Gertrudis de Botero frente a la Iglesia de Santo Domingo. La Plaza de Bolívar es la de la sombra y los bancos para descansar. La Plaza de la Aduana es la más amplia, y a pocos pasos está el Santuario de San Pedro Claver, dedicado al sacerdote que defendió a los africanos esclavizados.
Portada lateral de piedra de la catedral
4. Catedral de Santa Catalina de Alejandría
Su torre de colores asoma entre los tejados y sirve para orientarse en el centro. La fachada de piedra es sobria y el interior, fresco: un buen alto en la caminata. Si hay misa, entra en silencio y sin fotos.
Portada barroca del Palacio de la Inquisición
5. Palacio de la Inquisición
Una de las casas coloniales más bellas de la ciudad guarda uno de sus capítulos más duros: aquí funcionó el tribunal del Santo Oficio. Hoy es museo histórico y ayuda a entender la Cartagena virreinal más allá de la postal.
Consejo: es un buen plan para las horas de más calor o si llueve.
Fachada del Museo del Oro Zenú
6. Museo del Oro Zenú
Pequeño y muy bien contado: orfebrería, cerámica y la ingeniería hidráulica del pueblo zenú, que habitó las llanuras inundables del Caribe mucho antes de la llegada de los españoles.
Fachada del Teatro Adolfo Mejía
7. Teatro Adolfo Mejía
El antiguo Teatro Heredia abrió en 1911 y es una joya de la ciudad. Si no alcanzas a ver una función, su fachada y la plaza cercana justifican el desvío.
Galería de arcos amarillos de Las BóvedasPlaca de cerámica en un muro amarillo de Las Bóvedas
8. Las Bóvedas
Construidas al final del periodo colonial, pegadas a la muralla, fueron depósito y cárcel. Hoy sus arcos amarillos protegen tiendas de artesanías: es un sitio cómodo para comprar mochilas, sombreros y recuerdos.
¿Te sobra tiempo en el centro? Acércate al Museo Naval del Caribe, al Museo de Arte Moderno de Cartagena o a la Plaza de San Diego, rodeada de restaurantes y artesanos.
Fuertes y miradores
Castillo de San Felipe de Barajas sobre el cerro de San LázaroGarita y cañón en lo alto del castilloTúnel del Castillo de San Felipe
9. Castillo de San Felipe de Barajas
La gran fortaleza de Cartagena impresiona por fuera y sorprende por dentro: rampas, baterías escalonadas y túneles pensados para escuchar al enemigo. Formó parte de la defensa que rechazó el ataque del almirante Vernon en 1741.
Consejo: ve a primera hora, con calzado cómodo, y reserva entre hora y media y dos horas.
Escultura de los Zapatos Viejos
10. Monumento a los Zapatos Viejos
Muy cerca del castillo, estas botas gigantes homenajean el poema en el que Luis Carlos López comparó el cariño por su ciudad con el que se les tiene a los zapatos viejos. Foto obligada y rápida.
Vista de Cartagena desde el cerro de La PopaPatio con arcos y plantas del convento
11. Convento de La Popa
En la cima del cerro más alto de la ciudad, a unos 150 metros, un convento del siglo XVII cuida a la Virgen de la Candelaria. El patio florecido es hermoso, pero la razón para subir es la vista: el castillo, la bahía y Bocagrande en un solo cuadro.
Consejo: sube en taxi o con transporte acordado, ida y vuelta; no es una subida para hacer a pie.
Para una fortaleza más tranquila, el Fuerte de San Fernando de Bocachica vigila la entrada de la bahía y se llega en lancha. El Fuerte de San Sebastián del Pastelillo queda en Manga.
Getsemaní y sus alrededores
Esquina de Getsemaní con balcón de madera y zócalo azul
12. Barrio Getsemaní
Fue el barrio popular extramuros y cuna de la independencia; hoy mezcla murales, hostales, cafés y vecinos que sacan la silla a la puerta. Camínalo de día por el color y de noche por el ambiente.
Plaza de la Trinidad con árboles y bancas
13. Plaza de la Trinidad
El corazón de Getsemaní. Al caer la tarde se llena de comida callejera, música y conversaciones. No hace falta plan: basta con sentarse.
Perezoso entre las ramas del parque
14. Parque del Centenario
Un respiro verde entre el centro y Getsemaní, creado para los cien años de la independencia. Mira hacia arriba: en sus árboles viven perezosos y monos. Obsérvalos sin tocarlos ni darles comida.
Islas y playas
Vista aérea de Playa Blanca, en BarúVista aérea de las Islas del RosarioAtardecer rojo sobre la playa de BocagrandeOlas en Playa Blanca al atardecerPalmeras junto al mar en las Islas del Rosario
Las playas de la ciudad son prácticas; las de postal están en las islas y en Barú. Esta comparación te ayuda a escoger:
<!-- ancho: 28 36 36 -->
Lugar Cómo es Ideal para Islas del Rosario Archipiélago con corales, en lancha Careteo y un día completo de mar Playa Blanca (Barú) Arena clara, por lancha o carretera Playa clásica, mejor entre semana Tierra Bomba Isla cercana, frente a la ciudad Medio día sin ir lejos Cholón Bahía de aguas bajas y ambiente de fiesta Grupos y música Playa de Bocagrande Playa urbana junto a los hoteles Un baño rápido La Boquilla Pueblo de pescadores y manglar Cocina local y naturaleza 15. Islas del Rosario
Un conjunto de islas coralinas dentro de un parque nacional natural. El agua transparente invita a caretear. Elige operadores formales, usa chaleco y no toques los corales.
16. Playa Blanca (Barú)
La arena más famosa de la zona. En temporada alta se llena mucho: madruga o ve entre semana.
17. Tierra Bomba
A pocos minutos en lancha, regala una de las mejores vistas del perfil de Bocagrande.
Perfil de edificios de Cartagena visto desde Tierra Bomba
18. Cholón
Una bahía tranquila de Barú convertida en punto de encuentro de lanchas. Los fines de semana manda la fiesta; si buscas silencio, elige otra playa.
19. Playa de Bocagrande
Larga, urbana y sin lanchas de por medio. Los atardeceres compensan el agua oscura.
20. La Boquilla
Playa amplia de La Boquilla con kioscos de palma
Al norte, esta comunidad de pescadores ofrece playas amplias, recorridos por los manglares y pescado recién hecho.
Un poco más lejos
Cono del volcán de lodo del Totumo
21. Volcán del Totumo
A unos cincuenta kilómetros, en Santa Catalina, un pequeño cono guarda un baño de lodo tibio en el que se flota sin esfuerzo. Lleva ropa que se pueda ensuciar y muda de repuesto.
22. Aviario Nacional de Colombia
En Barú, senderos a la sombra recorren ambientes de selva, costa y desierto con aves de todo el país. Combina bien con una visita a la playa y gusta mucho a los niños.
Tres paradas para cerrar
23. Monumento a la India Catalina
Símbolo de la ciudad, a la salida del centro y cerca de la muralla.
24. Casa Museo Rafael Núñez
La casa del presidente y autor de la letra del himno nacional, en el barrio El Cabrero. De madera, luminosa y poco concurrida.
25. Baluarte de Santo Domingo
Termina donde empezaste: sobre la muralla, mirando el mar.
Cómo organizar tu visita
<!-- ancho: 18 82 -->
Días Ruta sugerida 1 Castillo temprano, plazas y Las Bóvedas, atardecer en la muralla 3 Lo anterior, más Getsemaní y La Popa el segundo día, e islas o Barú el tercero 5 Suma el Totumo o La Boquilla, museos y otra playa 
Con lluvia: Palacio de la Inquisición, Museo del Oro y Museo Naval.
Con niños: castillo, Parque del Centenario y aviario.
Sin gastar: murallas, plazas, murales de Getsemaní y playas urbanas.
De noche: Plaza de la Trinidad y el centro iluminado.
Preguntas frecuentes
¿Cuántos días se necesitan para conocer Cartagena?
Tres días bastan para el centro, el castillo, Getsemaní y una playa. Con cinco puedes ir sin afán.
¿Cuál es la mejor época para ir?
De diciembre a abril llueve menos, pero hay más visitantes. De mayo a noviembre hay más lluvia, por lo general repartida en aguaceros.
¿Se puede recorrer el centro sin guía?
Sí. Es plano y se camina fácil. Un guía acreditado aporta contexto en el castillo y en Getsemaní.
¿Cuánto cuestan las entradas?
Las murallas, las plazas y los barrios son gratuitos. Los museos, el castillo y el convento pueden cobrar; confirma tarifas y horarios antes de ir.
Las fotos conservan la licencia libre que indica cada pie; se redujeron y, en algunos casos, se recortan al mostrarse. La portada es de Bernard Gagnon (CC BY-SA 4.0, Wikimedia Commons).', 'Turismo Cartagena de Indias lugares turísticos playas centro histórico', '[{"id": "el-centro-historico", "text": "El centro histórico", "level": 2}, {"id": "murallas-de-cartagena", "text": "1. Murallas de Cartagena", "level": 3}, {"id": "torre-del-reloj", "text": "2. Torre del Reloj", "level": 3}, {"id": "las-plazas-santo-domingo-bolivar-aduana-y-san-pedro", "text": "3. Las plazas: Santo Domingo, Bolívar, Aduana y San Pedro", "level": 3}, {"id": "catedral-de-santa-catalina-de-alejandria", "text": "4. Catedral de Santa Catalina de Alejandría", "level": 3}, {"id": "palacio-de-la-inquisicion", "text": "5. Palacio de la Inquisición", "level": 3}, {"id": "museo-del-oro-zenu", "text": "6. Museo del Oro Zenú", "level": 3}, {"id": "teatro-adolfo-mejia", "text": "7. Teatro Adolfo Mejía", "level": 3}, {"id": "las-bovedas", "text": "8. Las Bóvedas", "level": 3}, {"id": "fuertes-y-miradores", "text": "Fuertes y miradores", "level": 2}, {"id": "castillo-de-san-felipe-de-barajas", "text": "9. Castillo de San Felipe de Barajas", "level": 3}, {"id": "monumento-a-los-zapatos-viejos", "text": "10. Monumento a los Zapatos Viejos", "level": 3}, {"id": "convento-de-la-popa", "text": "11. Convento de La Popa", "level": 3}, {"id": "getsemani-y-sus-alrededores", "text": "Getsemaní y sus alrededores", "level": 2}, {"id": "barrio-getsemani", "text": "12. Barrio Getsemaní", "level": 3}, {"id": "plaza-de-la-trinidad", "text": "13. Plaza de la Trinidad", "level": 3}, {"id": "parque-del-centenario", "text": "14. Parque del Centenario", "level": 3}, {"id": "islas-y-playas", "text": "Islas y playas", "level": 2}, {"id": "islas-del-rosario", "text": "15. Islas del Rosario", "level": 3}, {"id": "playa-blanca-baru", "text": "16. Playa Blanca (Barú)", "level": 3}, {"id": "tierra-bomba", "text": "17. Tierra Bomba", "level": 3}, {"id": "cholon", "text": "18. Cholón", "level": 3}, {"id": "playa-de-bocagrande", "text": "19. Playa de Bocagrande", "level": 3}, {"id": "la-boquilla", "text": "20. La Boquilla", "level": 3}, {"id": "un-poco-mas-lejos", "text": "Un poco más lejos", "level": 2}, {"id": "volcan-del-totumo", "text": "21. Volcán del Totumo", "level": 3}, {"id": "aviario-nacional-de-colombia", "text": "22. Aviario Nacional de Colombia", "level": 3}, {"id": "tres-paradas-para-cerrar", "text": "Tres paradas para cerrar", "level": 2}, {"id": "monumento-a-la-india-catalina", "text": "23. Monumento a la India Catalina", "level": 3}, {"id": "casa-museo-rafael-nunez", "text": "24. Casa Museo Rafael Núñez", "level": 3}, {"id": "baluarte-de-santo-domingo", "text": "25. Baluarte de Santo Domingo", "level": 3}, {"id": "como-organizar-tu-visita", "text": "Cómo organizar tu visita", "level": 2}, {"id": "preguntas-frecuentes", "text": "Preguntas frecuentes", "level": 2}, {"id": "cuantos-dias-se-necesitan-para-conocer-cartagena", "text": "¿Cuántos días se necesitan para conocer Cartagena?", "level": 3}, {"id": "cual-es-la-mejor-epoca-para-ir", "text": "¿Cuál es la mejor época para ir?", "level": 3}, {"id": "se-puede-recorrer-el-centro-sin-guia", "text": "¿Se puede recorrer el centro sin guía?", "level": 3}, {"id": "cuanto-cuestan-las-entradas", "text": "¿Cuánto cuestan las entradas?", "level": 3}]'::jsonb, 1765, 9, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e01-ec8e-7e49-9c47-e992980813ce', 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md', 'ruta-a-pie-centro-historico-cartagena', 'bd1a0ce59306a32b8501e50f765d494ca4d200b5009ed78ee88f9aa90c574b4a', 'Centro histórico de Cartagena a pie: ruta de 10 paradas', 'Diez paradas en orden para recorrer la ciudad amurallada en una mañana o una tarde, con la historia de cada una y consejos para el calor.', '2026-12-03', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/iglesia-san-pedro-claver-ctg-11-2019-2734-portada.webp', '/img/blog/cartagena/iglesia-san-pedro-claver-ctg-11-2019-2734-mini.webp', 'Plaza e iglesia de San Pedro Claver con fachadas amarillas y balcones blancos', 't', 'El centro histórico de Cartagena se recorre a pie. Las paradas principales están a pocas cuadras una de otra; lo que cansa no es la distancia sino el sol. Esta ruta entra por la Torre del Reloj, cruza las plazas en un orden que no te hace devolverte y termina frente al mar, a la hora del atardecer.

**En resumen:** calcula unas tres horas sin entrar a museos, o un día tranquilo si entras a dos o tres. Comienza antes de las 9 de la mañana o después de las 3 de la tarde.

## Antes de empezar: qué estás viendo

Pedro de Heredia fundó Cartagena el 1 de junio de 1533. El puerto se volvió uno de los más importantes de la Corona española en el Caribe, y también uno de los principales lugares de llegada de africanos esclavizados a América. Las murallas, los conventos y las casas de balcón se entienden mejor con las dos caras de esa historia.

En 1984, la Unesco inscribió en su lista de Patrimonio Mundial el «Puerto, fortalezas y conjunto monumental» de Cartagena. Dentro del recinto distingue tres barrios: San Pedro, de la catedral y los palacios; San Diego, de comerciantes; y Getsemaní, el barrio popular.

:::imagen-horizontal
![Vista elevada de la Torre del Reloj y la muralla con los edificios del centro detrás](/img/blog/cartagena/puerta-del-reloj-cartagena-03.webp "La Torre del Reloj, la entrada más conocida al centro amurallado | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Puerta_del_Reloj,_Cartagena_03.jpg"}
:::

## La ruta, parada por parada

### 1. Torre del Reloj

La [Torre del Reloj](/lugares/torre-del-reloj-cartagena-de-indias) marca la antigua puerta principal. La puerta es colonial; la torre que hoy la identifica se agregó después. Crúzala despacio: el paso de la avenida ruidosa a la plaza es la mejor bienvenida.

### 2. Plaza de los Coches y Portal de los Dulces

Al otro lado está la [Plaza de los Coches](/lugares/plaza-de-los-coches-cartagena-de-indias), con la estatua de Pedro de Heredia. En tiempos coloniales aquí se vendían personas esclavizadas. Hoy, bajo los arcos del costado, se venden cocadas, alegrías y otros dulces tradicionales.

:::imagen-horizontal
![Fachadas de colores con balcones de madera sobre una galería de arcos](/img/blog/cartagena/cartagena-d-indies-2.webp "Balcones y arcadas en el centro histórico | Jordiipa · CC BY-SA 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cartagena_d%27Indies_2.JPG"}
:::

### 3. Plaza de la Aduana

A pocos pasos se abre la [Plaza de la Aduana](/lugares/plaza-de-la-aduana-cartagena-de-indias), amplia y con poca sombra. En ella está la sede de la Alcaldía.

### 4. San Pedro Claver

El [santuario de San Pedro Claver](/lugares/santuario-de-san-pedro-claver-cartagena-de-indias) honra al jesuita (1580-1654) que dedicó su vida a atender a los africanos esclavizados que llegaban al puerto. Sus restos reposan en el altar mayor. El claustro, con su jardín, es un buen descanso del calor.

### 5. Plaza de Bolívar y Palacio de la Inquisición

La [Plaza de Bolívar](/lugares/plaza-de-bolivar-cartagena-de-indias) es la más arbolada del recorrido. En uno de sus costados está el [Palacio de la Inquisición](/lugares/palacio-de-la-inquisicion-cartagena-de-indias), con su portada barroca: Cartagena fue sede de este tribunal desde 1610. En la misma plaza, el [Museo del Oro Zenú](/lugares/museo-del-oro-zenu-cartagena-de-indias) explica las sociedades que vivían en la región antes de la Conquista.

:::imagen-columnas
![Mujeres con trajes amarillo, azul y rojo caminan bajo los árboles junto a la catedral](/img/blog/cartagena/palenqueras-catedral-cartagena-ctg-11-2019-2067.webp "Palenqueras en la Plaza de Bolívar | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Palenqueras_Catedral_Cartagena_CTG_11_2019_2067.jpg"}
![Puerta de piedra en el costado de la catedral](/img/blog/cartagena/catedral-santa-catalina-ctg-11-2019-1698.webp "Entrada lateral de la catedral | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Catedral_Santa_Catalina_CTG_11_2019_1698.jpg"}
:::

### 6. Catedral de Santa Catalina

La [catedral](/lugares/catedral-de-santa-catalina-de-alejandria-cartagena-de-indias) se empezó en el siglo XVI y tuvo una historia accidentada: el ataque de Francis Drake en 1586 dañó la obra. Su torre se ve desde varios puntos del centro y sirve para orientarse.

### 7. Plaza de Santo Domingo

En la [Plaza de Santo Domingo](/lugares/plaza-de-santo-domingo-cartagena-de-indias) están la [iglesia](/lugares/iglesia-de-santo-domingo-cartagena-de-indias) del mismo nombre y la escultura reclinada de Fernando Botero, conocida como *La Gorda Gertrudis*. Es una de las plazas con más restaurantes y vendedores.

:::imagen-horizontal
![Plaza con mesas y sombrillas frente a un edificio amarillo de balcones](/img/blog/cartagena/plaza-santo-domingo-cartagena.webp "Las mesas ocupan buena parte de la Plaza de Santo Domingo | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plaza_Santo_Domingo,_Cartagena.jpg"}
:::

### 8. Teatro Adolfo Mejía

Camino a San Diego aparece la fachada clara del [Teatro Adolfo Mejía](/lugares/teatro-adolfo-mejia-cartagena-de-indias), antes Teatro Heredia. Si hay función o visita disponible, vale la pena ver el interior.

### 9. Plaza de San Diego y Las Bóvedas

La [Plaza de San Diego](/lugares/plaza-de-san-diego-cartagena-de-indias) tiene un ambiente más tranquilo que las anteriores. Unas cuadras después están [Las Bóvedas](/lugares/las-bovedas-cartagena-de-indias), una galería de arcos construida a finales del siglo XVIII dentro del sistema defensivo. Fue depósito militar y también cárcel; hoy alberga tiendas de artesanías.

:::imagen-horizontal
![Pasillo de paredes amarillas con puertas de madera y artesanías colgadas](/img/blog/cartagena/galeria-de-las-bovedas-cartagena-colombia-24393397026.webp "Tiendas de artesanías en la galería de Las Bóvedas | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Galeria_de_las_Bovedas,_Cartagena,_Colombia_(24393397026).jpg"}
:::

### 10. La muralla y el atardecer

Sube a las [murallas](/lugares/murallas-de-cartagena-cartagena-de-indias) y camina con el mar a tu derecha hasta el [baluarte de Santo Domingo](/lugares/baluarte-de-santo-domingo-cartagena-de-indias). El sol suele ponerse entre las 5:30 y las 6:20 de la tarde, según la época del año; llega media hora antes.

## Cómo dividirla según tu tiempo

<!-- ancho: 24 76 -->

| Tienes… | Haz esto |
|---|---|
| 2 horas | Paradas 1 a 5 y termina en la catedral |
| Media tarde | Paradas 1 a 7 y sube a la muralla al atardecer |
| Un día | Ruta completa, con pausa al mediodía y dos museos |

## Consejos que hacen la diferencia

- **Agua y sombrero.** La humedad engaña: la sed llega antes de lo que esperas.
- **Zapatos cerrados y cómodos.** Hay adoquines, andenes estrechos y rampas sin baranda en la muralla.
- **Precio antes que servicio.** Con mototaxis, coches, masajes, músicos o fotos, acuerda el valor antes de aceptar.
- **Pide permiso para fotografiar personas.** Las palenqueras trabajan: si quieres una foto con ellas, pregunta y acuerda el pago.
- **Iglesias y museos** cambian sus horarios en festivos y celebraciones. Confirma el mismo día.

¿Quieres ver más allá del centro? En [25 lugares imperdibles de Cartagena](/blog/2026/12/3/lugares-turisticos-de-cartagena) están también los miradores, las islas y las excursiones. Y en el [directorio de lugares](/lugares) de Nayuba cada parada tiene su ficha con fotos, historia y ubicación en el mapa.

---

*Portada: [Iglesia San Pedro Claver CTG 11 2019 2734](<https://commons.wikimedia.org/wiki/File:Iglesia_San_Pedro_Claver_CTG_11_2019_2734.jpg>), Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0), [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>El centro histórico de Cartagena se recorre a pie. Las paradas principales están a pocas cuadras una de otra; lo que cansa no es la distancia sino el sol. Esta ruta entra por la Torre del Reloj, cruza las plazas en un orden que no te hace devolverte y termina frente al mar, a la hora del atardecer.</p>
<p><strong>En resumen:</strong> calcula unas tres horas sin entrar a museos, o un día tranquilo si entras a dos o tres. Comienza antes de las 9 de la mañana o después de las 3 de la tarde.</p>
<h2 id="antes-de-empezar-que-estas-viendo">Antes de empezar: qué estás viendo</h2>
<p>Pedro de Heredia fundó Cartagena el 1 de junio de 1533. El puerto se volvió uno de los más importantes de la Corona española en el Caribe, y también uno de los principales lugares de llegada de africanos esclavizados a América. Las murallas, los conventos y las casas de balcón se entienden mejor con las dos caras de esa historia.</p>
<p>En 1984, la Unesco inscribió en su lista de Patrimonio Mundial el «Puerto, fortalezas y conjunto monumental» de Cartagena. Dentro del recinto distingue tres barrios: San Pedro, de la catedral y los palacios; San Diego, de comerciantes; y Getsemaní, el barrio popular.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/puerta-del-reloj-cartagena-03.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La Torre del Reloj, la entrada más conocida al centro amurallado · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/puerta-del-reloj-cartagena-03.webp" alt="Vista elevada de la Torre del Reloj y la muralla con los edificios del centro detrás" loading="lazy" decoding="async" /></a><figcaption>La Torre del Reloj, la entrada más conocida al centro amurallado <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Puerta_del_Reloj,_Cartagena_03.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="la-ruta-parada-por-parada">La ruta, parada por parada</h2>
<h3 id="torre-del-reloj">1. Torre del Reloj</h3>
<p>La <a href="/lugares/torre-del-reloj-cartagena-de-indias">Torre del Reloj</a> marca la antigua puerta principal. La puerta es colonial; la torre que hoy la identifica se agregó después. Crúzala despacio: el paso de la avenida ruidosa a la plaza es la mejor bienvenida.</p>
<h3 id="plaza-de-los-coches-y-portal-de-los-dulces">2. Plaza de los Coches y Portal de los Dulces</h3>
<p>Al otro lado está la <a href="/lugares/plaza-de-los-coches-cartagena-de-indias">Plaza de los Coches</a>, con la estatua de Pedro de Heredia. En tiempos coloniales aquí se vendían personas esclavizadas. Hoy, bajo los arcos del costado, se venden cocadas, alegrías y otros dulces tradicionales.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/cartagena-d-indies-2.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Balcones y arcadas en el centro histórico · Foto: Jordiipa · CC BY-SA 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/cartagena-d-indies-2.webp" alt="Fachadas de colores con balcones de madera sobre una galería de arcos" loading="lazy" decoding="async" /></a><figcaption>Balcones y arcadas en el centro histórico <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cartagena_d%27Indies_2.JPG" target="_blank" rel="noopener nofollow">Foto: Jordiipa · CC BY-SA 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="plaza-de-la-aduana">3. Plaza de la Aduana</h3>
<p>A pocos pasos se abre la <a href="/lugares/plaza-de-la-aduana-cartagena-de-indias">Plaza de la Aduana</a>, amplia y con poca sombra. En ella está la sede de la Alcaldía.</p>
<h3 id="san-pedro-claver">4. San Pedro Claver</h3>
<p>El <a href="/lugares/santuario-de-san-pedro-claver-cartagena-de-indias">santuario de San Pedro Claver</a> honra al jesuita (1580-1654) que dedicó su vida a atender a los africanos esclavizados que llegaban al puerto. Sus restos reposan en el altar mayor. El claustro, con su jardín, es un buen descanso del calor.</p>
<h3 id="plaza-de-bolivar-y-palacio-de-la-inquisicion">5. Plaza de Bolívar y Palacio de la Inquisición</h3>
<p>La <a href="/lugares/plaza-de-bolivar-cartagena-de-indias">Plaza de Bolívar</a> es la más arbolada del recorrido. En uno de sus costados está el <a href="/lugares/palacio-de-la-inquisicion-cartagena-de-indias">Palacio de la Inquisición</a>, con su portada barroca: Cartagena fue sede de este tribunal desde 1610. En la misma plaza, el <a href="/lugares/museo-del-oro-zenu-cartagena-de-indias">Museo del Oro Zenú</a> explica las sociedades que vivían en la región antes de la Conquista.</p>
<div class="blog-media blog-media--columns blog-media--cols-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/palenqueras-catedral-cartagena-ctg-11-2019-2067.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Palenqueras en la Plaza de Bolívar · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/palenqueras-catedral-cartagena-ctg-11-2019-2067.webp" alt="Mujeres con trajes amarillo, azul y rojo caminan bajo los árboles junto a la catedral" loading="lazy" decoding="async" /></a><figcaption>Palenqueras en la Plaza de Bolívar <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Palenqueras_Catedral_Cartagena_CTG_11_2019_2067.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/catedral-santa-catalina-ctg-11-2019-1698.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Entrada lateral de la catedral · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/catedral-santa-catalina-ctg-11-2019-1698.webp" alt="Puerta de piedra en el costado de la catedral" loading="lazy" decoding="async" /></a><figcaption>Entrada lateral de la catedral <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Catedral_Santa_Catalina_CTG_11_2019_1698.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="catedral-de-santa-catalina">6. Catedral de Santa Catalina</h3>
<p>La <a href="/lugares/catedral-de-santa-catalina-de-alejandria-cartagena-de-indias">catedral</a> se empezó en el siglo XVI y tuvo una historia accidentada: el ataque de Francis Drake en 1586 dañó la obra. Su torre se ve desde varios puntos del centro y sirve para orientarse.</p>
<h3 id="plaza-de-santo-domingo">7. Plaza de Santo Domingo</h3>
<p>En la <a href="/lugares/plaza-de-santo-domingo-cartagena-de-indias">Plaza de Santo Domingo</a> están la <a href="/lugares/iglesia-de-santo-domingo-cartagena-de-indias">iglesia</a> del mismo nombre y la escultura reclinada de Fernando Botero, conocida como <em>La Gorda Gertrudis</em>. Es una de las plazas con más restaurantes y vendedores.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/plaza-santo-domingo-cartagena.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Las mesas ocupan buena parte de la Plaza de Santo Domingo · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/plaza-santo-domingo-cartagena.webp" alt="Plaza con mesas y sombrillas frente a un edificio amarillo de balcones" loading="lazy" decoding="async" /></a><figcaption>Las mesas ocupan buena parte de la Plaza de Santo Domingo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plaza_Santo_Domingo,_Cartagena.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="teatro-adolfo-mejia">8. Teatro Adolfo Mejía</h3>
<p>Camino a San Diego aparece la fachada clara del <a href="/lugares/teatro-adolfo-mejia-cartagena-de-indias">Teatro Adolfo Mejía</a>, antes Teatro Heredia. Si hay función o visita disponible, vale la pena ver el interior.</p>
<h3 id="plaza-de-san-diego-y-las-bovedas">9. Plaza de San Diego y Las Bóvedas</h3>
<p>La <a href="/lugares/plaza-de-san-diego-cartagena-de-indias">Plaza de San Diego</a> tiene un ambiente más tranquilo que las anteriores. Unas cuadras después están <a href="/lugares/las-bovedas-cartagena-de-indias">Las Bóvedas</a>, una galería de arcos construida a finales del siglo XVIII dentro del sistema defensivo. Fue depósito militar y también cárcel; hoy alberga tiendas de artesanías.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/galeria-de-las-bovedas-cartagena-colombia-24393397026.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Tiendas de artesanías en la galería de Las Bóvedas · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/galeria-de-las-bovedas-cartagena-colombia-24393397026.webp" alt="Pasillo de paredes amarillas con puertas de madera y artesanías colgadas" loading="lazy" decoding="async" /></a><figcaption>Tiendas de artesanías en la galería de Las Bóvedas <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Galeria_de_las_Bovedas,_Cartagena,_Colombia_(24393397026).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="la-muralla-y-el-atardecer">10. La muralla y el atardecer</h3>
<p>Sube a las <a href="/lugares/murallas-de-cartagena-cartagena-de-indias">murallas</a> y camina con el mar a tu derecha hasta el <a href="/lugares/baluarte-de-santo-domingo-cartagena-de-indias">baluarte de Santo Domingo</a>. El sol suele ponerse entre las 5:30 y las 6:20 de la tarde, según la época del año; llega media hora antes.</p>
<h2 id="como-dividirla-segun-tu-tiempo">Cómo dividirla según tu tiempo</h2>
<!-- ancho: 24 76 -->
<table>
<col style="width:24%" />
<col style="width:76%" />
<col style="width:0%" />
<thead>
<tr>
<th>Tienes…</th>
<th>Haz esto</th>
</tr>
</thead>
<tbody>
<tr>
<td>2 horas</td>
<td>Paradas 1 a 5 y termina en la catedral</td>
</tr>
<tr>
<td>Media tarde</td>
<td>Paradas 1 a 7 y sube a la muralla al atardecer</td>
</tr>
<tr>
<td>Un día</td>
<td>Ruta completa, con pausa al mediodía y dos museos</td>
</tr>
</tbody>
</table>
<h2 id="consejos-que-hacen-la-diferencia">Consejos que hacen la diferencia</h2>
<ul>
<li><strong>Agua y sombrero.</strong> La humedad engaña: la sed llega antes de lo que esperas.</li>
<li><strong>Zapatos cerrados y cómodos.</strong> Hay adoquines, andenes estrechos y rampas sin baranda en la muralla.</li>
<li><strong>Precio antes que servicio.</strong> Con mototaxis, coches, masajes, músicos o fotos, acuerda el valor antes de aceptar.</li>
<li><strong>Pide permiso para fotografiar personas.</strong> Las palenqueras trabajan: si quieres una foto con ellas, pregunta y acuerda el pago.</li>
<li><strong>Iglesias y museos</strong> cambian sus horarios en festivos y celebraciones. Confirma el mismo día.</li>
</ul>
<p>¿Quieres ver más allá del centro? En <a href="/blog/2026/12/3/lugares-turisticos-de-cartagena">25 lugares imperdibles de Cartagena</a> están también los miradores, las islas y las excursiones. Y en el <a href="/lugares">directorio de lugares</a> de Nayuba cada parada tiene su ficha con fotos, historia y ubicación en el mapa.</p>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Iglesia_San_Pedro_Claver_CTG_11_2019_2734.jpg">Iglesia San Pedro Claver CTG 11 2019 2734</a>, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by-sa/2.0">CC BY-SA 2.0</a>, <a href="https://creativecommons.org/licenses/by-sa/3.0">CC BY-SA 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'El centro histórico de Cartagena se recorre a pie. Las paradas principales están a pocas cuadras una de otra; lo que cansa no es la distancia sino el sol. Esta ruta entra por la Torre del Reloj, cruza las plazas en un orden que no te hace devolverte y termina frente al mar, a la hora del atardecer.
En resumen: calcula unas tres horas sin entrar a museos, o un día tranquilo si entras a dos o tres. Comienza antes de las 9 de la mañana o después de las 3 de la tarde.
Antes de empezar: qué estás viendo
Pedro de Heredia fundó Cartagena el 1 de junio de 1533. El puerto se volvió uno de los más importantes de la Corona española en el Caribe, y también uno de los principales lugares de llegada de africanos esclavizados a América. Las murallas, los conventos y las casas de balcón se entienden mejor con las dos caras de esa historia.
En 1984, la Unesco inscribió en su lista de Patrimonio Mundial el «Puerto, fortalezas y conjunto monumental» de Cartagena. Dentro del recinto distingue tres barrios: San Pedro, de la catedral y los palacios; San Diego, de comerciantes; y Getsemaní, el barrio popular.
Vista elevada de la Torre del Reloj y la muralla con los edificios del centro detrás
La ruta, parada por parada
1. Torre del Reloj
La Torre del Reloj marca la antigua puerta principal. La puerta es colonial; la torre que hoy la identifica se agregó después. Crúzala despacio: el paso de la avenida ruidosa a la plaza es la mejor bienvenida.
2. Plaza de los Coches y Portal de los Dulces
Al otro lado está la Plaza de los Coches, con la estatua de Pedro de Heredia. En tiempos coloniales aquí se vendían personas esclavizadas. Hoy, bajo los arcos del costado, se venden cocadas, alegrías y otros dulces tradicionales.
Fachadas de colores con balcones de madera sobre una galería de arcos
3. Plaza de la Aduana
A pocos pasos se abre la Plaza de la Aduana, amplia y con poca sombra. En ella está la sede de la Alcaldía.
4. San Pedro Claver
El santuario de San Pedro Claver honra al jesuita (1580-1654) que dedicó su vida a atender a los africanos esclavizados que llegaban al puerto. Sus restos reposan en el altar mayor. El claustro, con su jardín, es un buen descanso del calor.
5. Plaza de Bolívar y Palacio de la Inquisición
La Plaza de Bolívar es la más arbolada del recorrido. En uno de sus costados está el Palacio de la Inquisición, con su portada barroca: Cartagena fue sede de este tribunal desde 1610. En la misma plaza, el Museo del Oro Zenú explica las sociedades que vivían en la región antes de la Conquista.
Mujeres con trajes amarillo, azul y rojo caminan bajo los árboles junto a la catedralPuerta de piedra en el costado de la catedral
6. Catedral de Santa Catalina
La catedral se empezó en el siglo XVI y tuvo una historia accidentada: el ataque de Francis Drake en 1586 dañó la obra. Su torre se ve desde varios puntos del centro y sirve para orientarse.
7. Plaza de Santo Domingo
En la Plaza de Santo Domingo están la iglesia del mismo nombre y la escultura reclinada de Fernando Botero, conocida como La Gorda Gertrudis. Es una de las plazas con más restaurantes y vendedores.
Plaza con mesas y sombrillas frente a un edificio amarillo de balcones
8. Teatro Adolfo Mejía
Camino a San Diego aparece la fachada clara del Teatro Adolfo Mejía, antes Teatro Heredia. Si hay función o visita disponible, vale la pena ver el interior.
9. Plaza de San Diego y Las Bóvedas
La Plaza de San Diego tiene un ambiente más tranquilo que las anteriores. Unas cuadras después están Las Bóvedas, una galería de arcos construida a finales del siglo XVIII dentro del sistema defensivo. Fue depósito militar y también cárcel; hoy alberga tiendas de artesanías.
Pasillo de paredes amarillas con puertas de madera y artesanías colgadas
10. La muralla y el atardecer
Sube a las murallas y camina con el mar a tu derecha hasta el baluarte de Santo Domingo. El sol suele ponerse entre las 5:30 y las 6:20 de la tarde, según la época del año; llega media hora antes.
Cómo dividirla según tu tiempo
<!-- ancho: 24 76 -->
Tienes… Haz esto 2 horas Paradas 1 a 5 y termina en la catedral Media tarde Paradas 1 a 7 y sube a la muralla al atardecer Un día Ruta completa, con pausa al mediodía y dos museos Consejos que hacen la diferencia
Agua y sombrero. La humedad engaña: la sed llega antes de lo que esperas.
Zapatos cerrados y cómodos. Hay adoquines, andenes estrechos y rampas sin baranda en la muralla.
Precio antes que servicio. Con mototaxis, coches, masajes, músicos o fotos, acuerda el valor antes de aceptar.
Pide permiso para fotografiar personas. Las palenqueras trabajan: si quieres una foto con ellas, pregunta y acuerda el pago.
Iglesias y museos cambian sus horarios en festivos y celebraciones. Confirma el mismo día.
¿Quieres ver más allá del centro? En 25 lugares imperdibles de Cartagena están también los miradores, las islas y las excursiones. Y en el directorio de lugares de Nayuba cada parada tiene su ficha con fotos, historia y ubicación en el mapa.
Portada: Iglesia San Pedro Claver CTG 11 2019 2734, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY-SA 2.0, CC BY-SA 3.0, CC BY-SA 4.0.', 'Turismo Cartagena de Indias centro histórico qué ver rutas a pie', '[{"id": "antes-de-empezar-que-estas-viendo", "text": "Antes de empezar: qué estás viendo", "level": 2}, {"id": "la-ruta-parada-por-parada", "text": "La ruta, parada por parada", "level": 2}, {"id": "torre-del-reloj", "text": "1. Torre del Reloj", "level": 3}, {"id": "plaza-de-los-coches-y-portal-de-los-dulces", "text": "2. Plaza de los Coches y Portal de los Dulces", "level": 3}, {"id": "plaza-de-la-aduana", "text": "3. Plaza de la Aduana", "level": 3}, {"id": "san-pedro-claver", "text": "4. San Pedro Claver", "level": 3}, {"id": "plaza-de-bolivar-y-palacio-de-la-inquisicion", "text": "5. Plaza de Bolívar y Palacio de la Inquisición", "level": 3}, {"id": "catedral-de-santa-catalina", "text": "6. Catedral de Santa Catalina", "level": 3}, {"id": "plaza-de-santo-domingo", "text": "7. Plaza de Santo Domingo", "level": 3}, {"id": "teatro-adolfo-mejia", "text": "8. Teatro Adolfo Mejía", "level": 3}, {"id": "plaza-de-san-diego-y-las-bovedas", "text": "9. Plaza de San Diego y Las Bóvedas", "level": 3}, {"id": "la-muralla-y-el-atardecer", "text": "10. La muralla y el atardecer", "level": 3}, {"id": "como-dividirla-segun-tu-tiempo", "text": "Cómo dividirla según tu tiempo", "level": 2}, {"id": "consejos-que-hacen-la-diferencia", "text": "Consejos que hacen la diferencia", "level": 2}]'::jsonb, 935, 5, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a225fb-1701-7de0-a798-f943b6baef9a', 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md', 'horarios-de-fin-de-ano-para-tu-negocio', '99605f397a1cece36feb819c34626c4dfcd9f0ca1539cb9825f56559b5780a07', 'Horarios de fin de año: cómo avisar a tus clientes a tiempo', 'Diciembre trae festivos, temporada alta y horarios especiales. Cómo planearlos y avisarlos para no perder ventas ni recibir clientes frente a una puerta cerrada.', '2026-12-04', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'tu-ficha-en-nayuba'), (SELECT id FROM blog_authors WHERE slug = NULL), 'Equipo Nayuba', NULL, NULL, 'Horarios de fin de año: cómo avisar a tus clientes a tiempo', 'f', 'Diciembre es el mes de más ventas para muchos negocios de barrio, pero también el de más cambios de horario: festivos, novenas, jornadas extendidas y cierres por vacaciones.

## Planea el calendario con anticipación

Marca en un calendario los días festivos, los días en que abrirás más tarde y las fechas de cierre. Hazlo antes del 1 de diciembre.

## Registra los días especiales en tu ficha

En la sección de horarios de tu ficha puedes agregar excepciones por fecha. Así tu ficha mostrará "Cerrado" el día que no abres, aunque tu horario normal diga lo contrario.

## Avísalo por todos tus canales

- Estado de WhatsApp con el horario especial.
- Un aviso impreso en la puerta del local.
- La ficha actualizada en el directorio.

Un cliente que encuentra la información correcta vuelve; uno que llega y encuentra cerrado, quizá no.', '<p>Diciembre es el mes de más ventas para muchos negocios de barrio, pero también el de más cambios de horario: festivos, novenas, jornadas extendidas y cierres por vacaciones.</p>
<h2 id="planea-el-calendario-con-anticipacion">Planea el calendario con anticipación</h2>
<p>Marca en un calendario los días festivos, los días en que abrirás más tarde y las fechas de cierre. Hazlo antes del 1 de diciembre.</p>
<h2 id="registra-los-dias-especiales-en-tu-ficha">Registra los días especiales en tu ficha</h2>
<p>En la sección de horarios de tu ficha puedes agregar excepciones por fecha. Así tu ficha mostrará &quot;Cerrado&quot; el día que no abres, aunque tu horario normal diga lo contrario.</p>
<h2 id="avisalo-por-todos-tus-canales">Avísalo por todos tus canales</h2>
<ul>
<li>Estado de WhatsApp con el horario especial.</li>
<li>Un aviso impreso en la puerta del local.</li>
<li>La ficha actualizada en el directorio.</li>
</ul>
<p>Un cliente que encuentra la información correcta vuelve; uno que llega y encuentra cerrado, quizá no.</p>
', 'Diciembre es el mes de más ventas para muchos negocios de barrio, pero también el de más cambios de horario: festivos, novenas, jornadas extendidas y cierres por vacaciones.
Planea el calendario con anticipación
Marca en un calendario los días festivos, los días en que abrirás más tarde y las fechas de cierre. Hazlo antes del 1 de diciembre.
Registra los días especiales en tu ficha
En la sección de horarios de tu ficha puedes agregar excepciones por fecha. Así tu ficha mostrará "Cerrado" el día que no abres, aunque tu horario normal diga lo contrario.
Avísalo por todos tus canales
Estado de WhatsApp con el horario especial.
Un aviso impreso en la puerta del local.
La ficha actualizada en el directorio.
Un cliente que encuentra la información correcta vuelve; uno que llega y encuentra cerrado, quizá no.', 'Tu ficha en Nayuba horarios festivos temporada', '[{"id": "planea-el-calendario-con-anticipacion", "text": "Planea el calendario con anticipación", "level": 2}, {"id": "registra-los-dias-especiales-en-tu-ficha", "text": "Registra los días especiales en tu ficha", "level": 2}, {"id": "avisalo-por-todos-tus-canales", "text": "Avísalo por todos tus canales", "level": 2}]'::jsonb, 137, 1, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-1a1d-76e9-9054-05dbff579253', 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md', 'murallas-y-castillo-de-san-felipe-cartagena', '19e998d36768b1678bdbb0bf52f5d6fe13ddcddffbf6846b020810827b255027', 'Murallas de Cartagena y castillo de San Felipe: guía', 'Por qué se fortificó Cartagena, qué pasó en 1697 y 1741, y cómo visitar las murallas y el castillo de San Felipe sin perderte lo importante.', '2026-12-05', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/castillo-san-felipe-de-barajas-ctg-11-2019-2874-portada.webp', '/img/blog/cartagena/castillo-san-felipe-de-barajas-ctg-11-2019-2874-mini.webp', 'Castillo de San Felipe de Barajas visto desde abajo, con rampas de piedra y la bandera de Colombia', 't', 'Las murallas de Cartagena no son un decorado: son la respuesta de piedra a más de un siglo de ataques. Conocer esa historia en diez minutos cambia la visita, porque cada baluarte, rampa y túnel tiene una razón de estar donde está.

**En resumen:** la muralla se camina libremente y luce mejor al atardecer. El castillo requiere entrada y entre hora y media y dos horas; ve temprano.

## Una ciudad rica y expuesta

Cartagena era una parada clave de las flotas que llevaban a España las riquezas de América. Eso la convirtió en blanco de corsarios y armadas rivales. Francis Drake la tomó en 1586, y ese mismo año comenzó la planeación de un sistema de defensa a gran escala, asociado al ingeniero Bautista Antonelli.

La muralla se construyó por tramos, desde comienzos del siglo XVII hasta finales del XVIII. El [baluarte de Santo Domingo](/lugares/baluarte-de-santo-domingo-cartagena-de-indias) es uno de los más antiguos; [Las Bóvedas](/lugares/las-bovedas-cartagena-de-indias) pertenecen a la etapa final.

## Cuatro fechas para entender las defensas

<!-- ancho: 16 84 -->

| Año | Qué ocurrió |
|---|---|
| 1586 | Francis Drake toma la ciudad y exige un rescate |
| 1657 | Termina la primera gran etapa del castillo de San Felipe |
| 1697 | El barón de Pointis, al servicio de Francia, toma el castillo y saquea Cartagena |
| 1741 | La ciudad resiste el asedio británico dirigido por Edward Vernon |

Después de 1741, las defensas se siguieron reforzando. El ingeniero Antonio de Arévalo amplió el castillo desde la década de 1760 y le dio buena parte de la forma que hoy se visita.

## 1741: el asedio más recordado

Entre el 13 de marzo y el 20 de mayo de 1741, una enorme expedición británica intentó tomar Cartagena durante la llamada guerra del Asiento. Vernon salió de Jamaica con cerca de 186 barcos y más de 27.000 hombres. En la ciudad había entre 3.000 y 4.000 defensores y seis navíos de línea. Las cifras exactas varían según la fuente; la desproporción, no.

La defensa la encabezaron el virrey Sebastián de Eslava y el almirante Blas de Lezo. El asalto al castillo fracasó en la madrugada del 20 de abril, y las enfermedades tropicales hicieron el resto: un mes después se retiraron los últimos barcos.

:::imagen-columnas
![Garita de piedra junto a un cañón en lo alto del castillo, con un visitante de camiseta roja](/img/blog/cartagena/garita-castillo-san-felipe-de-barajas-ctg-11-2019-3009.webp "Garita y cañón en lo alto del castillo | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Garita_Castillo_San_Felipe_de_Barajas_CTG_11_2019_3009.jpg"}
![Túnel abovedado de ladrillo con iluminación tenue](/img/blog/cartagena/cartagena-de-indias-castello-di-san-felipe-de-barajas-cunico.webp "Uno de los túneles defensivos | O--o · CC BY 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cartagena_de_Indias_-_Castello_di_San_Felipe_de_Barajas_-_cunicolo.jpg"}
:::

## Cómo recorrer el castillo de San Felipe

El [castillo de San Felipe de Barajas](/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias) está sobre el cerro de San Lázaro, fuera del recinto amurallado. Se llega a pie desde Getsemaní en unos 15 o 20 minutos, aunque con sol fuerte conviene ir en taxi.

1. **La rampa.** Larga y expuesta: quien atacaba subía sin protección. Hoy el visitante lo siente en las piernas.
2. **Las baterías.** Están escalonadas para cubrirse unas a otras. Aunque cayera una, desde otra se le podía disparar.
3. **Los túneles.** Conectaban posiciones y ayudaban a escuchar al enemigo. Son estrechos y algunos tramos tienen poca luz; evítalos si sufres de claustrofobia.
4. **La cima.** Mira hacia el centro, la bahía y el cerro de La Popa: desde aquí se ve por qué este cerro era decisivo.

A los pies del castillo está la estatua de Blas de Lezo y, muy cerca, el [monumento a los Zapatos Viejos](/lugares/monumento-a-los-zapatos-viejos-cartagena-de-indias), homenaje a un poema de Luis Carlos López.

## Cómo recorrer la muralla

:::imagen-horizontal
![Cañones sobre la muralla, una garita y el mar al atardecer](/img/blog/cartagena/sunset-santo-domingo-bastion-ctg-11-2019-9793.webp "Atardecer en el baluarte de Santo Domingo | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Sunset_Santo_Domingo_Bastion_CTG_11_2019_9793.jpg"}
:::

El tramo más agradable va de Las Bóvedas al baluarte de Santo Domingo, con el mar a un lado y los techos del centro al otro. Busca tres cosas:

- **Baluartes:** las puntas que sobresalen. Permitían disparar a lo largo del muro, sin puntos ciegos.
- **Garitas:** las casetas de vigilancia que hoy son símbolo de la ciudad.
- **Troneras:** las aberturas por donde asomaban los cañones.

Hay bordes altos sin baranda. Si vas con niños, llévalos de la mano y bájate antes de que oscurezca.

## Para quien quiere más: las defensas de la bahía

El sistema no acababa en la ciudad. El [fuerte de San Sebastián del Pastelillo](/lugares/fuerte-de-san-sebastian-del-pastelillo-cartagena-de-indias), en Manga, vigilaba la bahía interior. Y en la entrada marítima, el [fuerte de San Fernando de Bocachica](/lugares/fuerte-de-san-fernando-de-bocachica-cartagena-de-indias) cruzaba fuegos con la batería de San José. A Bocachica se va en lancha.

:::imagen-horizontal
![Fuerte de piedra a la orilla del agua con bandera y una canoa al frente](/img/blog/cartagena/vista-lateral-del-fuerte-de-san-fernando-de-bocachica.webp "El fuerte de San Fernando, en la entrada de la bahía | Dagarciamarquez · CC BY-SA 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Vista_lateral_del_Fuerte_de_San_Fernando_de_Bocachica.jpg"}
:::

## Antes de ir

- Confirma horario y tarifa del castillo en la taquilla o los canales oficiales: cambian y hay condiciones especiales para algunos visitantes.
- Lleva agua, sombrero y zapatos con buen agarre.
- La mejor hora para el castillo es la apertura; para la muralla, el final de la tarde.
- Si tienes movilidad reducida, pregunta por los accesos: las rampas son empinadas.

Para unir esta visita con el resto de la ciudad, sigue la [ruta a pie por el centro histórico](/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena).

## Preguntas frecuentes

### ¿Cuánto se demora la visita al castillo?

Entre hora y media y dos horas. Con guía, reserva las dos completas.

### ¿Hay que pagar por subir a las murallas?

Caminar por ellas es gratis. Los bares y restaurantes instalados en algunos baluartes cobran su consumo.

### ¿Se pueden ver castillo y murallas el mismo día?

Sí: castillo a primera hora, descanso al mediodía y muralla al atardecer.

#### Fuentes consultadas

- [Unesco: Puerto, fortalezas y conjunto monumental de Cartagena](<https://whc.unesco.org/es/list/285>)
- [Sitio de Cartagena de Indias (1741), Wikipedia](<https://es.wikipedia.org/wiki/Sitio_de_Cartagena_de_Indias_(1741)>)
- [Castillo San Felipe de Barajas, Wikipedia](<https://en.wikipedia.org/wiki/Castillo_San_Felipe_de_Barajas>)

---

*Portada: [Castillo San Felipe de Barajas CTG 11 2019 2874](<https://commons.wikimedia.org/wiki/File:Castillo_San_Felipe_de_Barajas_CTG_11_2019_2874.jpg>), Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY 3.0](https://creativecommons.org/licenses/by/3.0), [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>Las murallas de Cartagena no son un decorado: son la respuesta de piedra a más de un siglo de ataques. Conocer esa historia en diez minutos cambia la visita, porque cada baluarte, rampa y túnel tiene una razón de estar donde está.</p>
<p><strong>En resumen:</strong> la muralla se camina libremente y luce mejor al atardecer. El castillo requiere entrada y entre hora y media y dos horas; ve temprano.</p>
<h2 id="una-ciudad-rica-y-expuesta">Una ciudad rica y expuesta</h2>
<p>Cartagena era una parada clave de las flotas que llevaban a España las riquezas de América. Eso la convirtió en blanco de corsarios y armadas rivales. Francis Drake la tomó en 1586, y ese mismo año comenzó la planeación de un sistema de defensa a gran escala, asociado al ingeniero Bautista Antonelli.</p>
<p>La muralla se construyó por tramos, desde comienzos del siglo XVII hasta finales del XVIII. El <a href="/lugares/baluarte-de-santo-domingo-cartagena-de-indias">baluarte de Santo Domingo</a> es uno de los más antiguos; <a href="/lugares/las-bovedas-cartagena-de-indias">Las Bóvedas</a> pertenecen a la etapa final.</p>
<h2 id="cuatro-fechas-para-entender-las-defensas">Cuatro fechas para entender las defensas</h2>
<!-- ancho: 16 84 -->
<table>
<col style="width:16%" />
<col style="width:84%" />
<col style="width:0%" />
<thead>
<tr>
<th>Año</th>
<th>Qué ocurrió</th>
</tr>
</thead>
<tbody>
<tr>
<td>1586</td>
<td>Francis Drake toma la ciudad y exige un rescate</td>
</tr>
<tr>
<td>1657</td>
<td>Termina la primera gran etapa del castillo de San Felipe</td>
</tr>
<tr>
<td>1697</td>
<td>El barón de Pointis, al servicio de Francia, toma el castillo y saquea Cartagena</td>
</tr>
<tr>
<td>1741</td>
<td>La ciudad resiste el asedio británico dirigido por Edward Vernon</td>
</tr>
</tbody>
</table>
<p>Después de 1741, las defensas se siguieron reforzando. El ingeniero Antonio de Arévalo amplió el castillo desde la década de 1760 y le dio buena parte de la forma que hoy se visita.</p>
<h2 id="el-asedio-mas-recordado">1741: el asedio más recordado</h2>
<p>Entre el 13 de marzo y el 20 de mayo de 1741, una enorme expedición británica intentó tomar Cartagena durante la llamada guerra del Asiento. Vernon salió de Jamaica con cerca de 186 barcos y más de 27.000 hombres. En la ciudad había entre 3.000 y 4.000 defensores y seis navíos de línea. Las cifras exactas varían según la fuente; la desproporción, no.</p>
<p>La defensa la encabezaron el virrey Sebastián de Eslava y el almirante Blas de Lezo. El asalto al castillo fracasó en la madrugada del 20 de abril, y las enfermedades tropicales hicieron el resto: un mes después se retiraron los últimos barcos.</p>
<div class="blog-media blog-media--columns blog-media--cols-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/garita-castillo-san-felipe-de-barajas-ctg-11-2019-3009.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Garita y cañón en lo alto del castillo · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/garita-castillo-san-felipe-de-barajas-ctg-11-2019-3009.webp" alt="Garita de piedra junto a un cañón en lo alto del castillo, con un visitante de camiseta roja" loading="lazy" decoding="async" /></a><figcaption>Garita y cañón en lo alto del castillo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Garita_Castillo_San_Felipe_de_Barajas_CTG_11_2019_3009.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/cartagena-de-indias-castello-di-san-felipe-de-barajas-cunico.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Uno de los túneles defensivos · Foto: O--o · CC BY 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/cartagena-de-indias-castello-di-san-felipe-de-barajas-cunico.webp" alt="Túnel abovedado de ladrillo con iluminación tenue" loading="lazy" decoding="async" /></a><figcaption>Uno de los túneles defensivos <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cartagena_de_Indias_-_Castello_di_San_Felipe_de_Barajas_-_cunicolo.jpg" target="_blank" rel="noopener nofollow">Foto: O--o · CC BY 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="como-recorrer-el-castillo-de-san-felipe">Cómo recorrer el castillo de San Felipe</h2>
<p>El <a href="/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias">castillo de San Felipe de Barajas</a> está sobre el cerro de San Lázaro, fuera del recinto amurallado. Se llega a pie desde Getsemaní en unos 15 o 20 minutos, aunque con sol fuerte conviene ir en taxi.</p>
<ol>
<li><strong>La rampa.</strong> Larga y expuesta: quien atacaba subía sin protección. Hoy el visitante lo siente en las piernas.</li>
<li><strong>Las baterías.</strong> Están escalonadas para cubrirse unas a otras. Aunque cayera una, desde otra se le podía disparar.</li>
<li><strong>Los túneles.</strong> Conectaban posiciones y ayudaban a escuchar al enemigo. Son estrechos y algunos tramos tienen poca luz; evítalos si sufres de claustrofobia.</li>
<li><strong>La cima.</strong> Mira hacia el centro, la bahía y el cerro de La Popa: desde aquí se ve por qué este cerro era decisivo.</li>
</ol>
<p>A los pies del castillo está la estatua de Blas de Lezo y, muy cerca, el <a href="/lugares/monumento-a-los-zapatos-viejos-cartagena-de-indias">monumento a los Zapatos Viejos</a>, homenaje a un poema de Luis Carlos López.</p>
<h2 id="como-recorrer-la-muralla">Cómo recorrer la muralla</h2>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/sunset-santo-domingo-bastion-ctg-11-2019-9793.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Atardecer en el baluarte de Santo Domingo · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/sunset-santo-domingo-bastion-ctg-11-2019-9793.webp" alt="Cañones sobre la muralla, una garita y el mar al atardecer" loading="lazy" decoding="async" /></a><figcaption>Atardecer en el baluarte de Santo Domingo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Sunset_Santo_Domingo_Bastion_CTG_11_2019_9793.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>El tramo más agradable va de Las Bóvedas al baluarte de Santo Domingo, con el mar a un lado y los techos del centro al otro. Busca tres cosas:</p>
<ul>
<li><strong>Baluartes:</strong> las puntas que sobresalen. Permitían disparar a lo largo del muro, sin puntos ciegos.</li>
<li><strong>Garitas:</strong> las casetas de vigilancia que hoy son símbolo de la ciudad.</li>
<li><strong>Troneras:</strong> las aberturas por donde asomaban los cañones.</li>
</ul>
<p>Hay bordes altos sin baranda. Si vas con niños, llévalos de la mano y bájate antes de que oscurezca.</p>
<h2 id="para-quien-quiere-mas-las-defensas-de-la-bahia">Para quien quiere más: las defensas de la bahía</h2>
<p>El sistema no acababa en la ciudad. El <a href="/lugares/fuerte-de-san-sebastian-del-pastelillo-cartagena-de-indias">fuerte de San Sebastián del Pastelillo</a>, en Manga, vigilaba la bahía interior. Y en la entrada marítima, el <a href="/lugares/fuerte-de-san-fernando-de-bocachica-cartagena-de-indias">fuerte de San Fernando de Bocachica</a> cruzaba fuegos con la batería de San José. A Bocachica se va en lancha.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/vista-lateral-del-fuerte-de-san-fernando-de-bocachica.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El fuerte de San Fernando, en la entrada de la bahía · Foto: Dagarciamarquez · CC BY-SA 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/vista-lateral-del-fuerte-de-san-fernando-de-bocachica.webp" alt="Fuerte de piedra a la orilla del agua con bandera y una canoa al frente" loading="lazy" decoding="async" /></a><figcaption>El fuerte de San Fernando, en la entrada de la bahía <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Vista_lateral_del_Fuerte_de_San_Fernando_de_Bocachica.jpg" target="_blank" rel="noopener nofollow">Foto: Dagarciamarquez · CC BY-SA 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="antes-de-ir">Antes de ir</h2>
<ul>
<li>Confirma horario y tarifa del castillo en la taquilla o los canales oficiales: cambian y hay condiciones especiales para algunos visitantes.</li>
<li>Lleva agua, sombrero y zapatos con buen agarre.</li>
<li>La mejor hora para el castillo es la apertura; para la muralla, el final de la tarde.</li>
<li>Si tienes movilidad reducida, pregunta por los accesos: las rampas son empinadas.</li>
</ul>
<p>Para unir esta visita con el resto de la ciudad, sigue la <a href="/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena">ruta a pie por el centro histórico</a>.</p>
<h2 id="preguntas-frecuentes">Preguntas frecuentes</h2>
<h3 id="cuanto-se-demora-la-visita-al-castillo">¿Cuánto se demora la visita al castillo?</h3>
<p>Entre hora y media y dos horas. Con guía, reserva las dos completas.</p>
<h3 id="hay-que-pagar-por-subir-a-las-murallas">¿Hay que pagar por subir a las murallas?</h3>
<p>Caminar por ellas es gratis. Los bares y restaurantes instalados en algunos baluartes cobran su consumo.</p>
<h3 id="se-pueden-ver-castillo-y-murallas-el-mismo-dia">¿Se pueden ver castillo y murallas el mismo día?</h3>
<p>Sí: castillo a primera hora, descanso al mediodía y muralla al atardecer.</p>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://whc.unesco.org/es/list/285">Unesco: Puerto, fortalezas y conjunto monumental de Cartagena</a></li>
<li><a href="https://es.wikipedia.org/wiki/Sitio_de_Cartagena_de_Indias_(1741)">Sitio de Cartagena de Indias (1741), Wikipedia</a></li>
<li><a href="https://en.wikipedia.org/wiki/Castillo_San_Felipe_de_Barajas">Castillo San Felipe de Barajas, Wikipedia</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Castillo_San_Felipe_de_Barajas_CTG_11_2019_2874.jpg">Castillo San Felipe de Barajas CTG 11 2019 2874</a>, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by/3.0">CC BY 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/3.0">CC BY-SA 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'Las murallas de Cartagena no son un decorado: son la respuesta de piedra a más de un siglo de ataques. Conocer esa historia en diez minutos cambia la visita, porque cada baluarte, rampa y túnel tiene una razón de estar donde está.
En resumen: la muralla se camina libremente y luce mejor al atardecer. El castillo requiere entrada y entre hora y media y dos horas; ve temprano.
Una ciudad rica y expuesta
Cartagena era una parada clave de las flotas que llevaban a España las riquezas de América. Eso la convirtió en blanco de corsarios y armadas rivales. Francis Drake la tomó en 1586, y ese mismo año comenzó la planeación de un sistema de defensa a gran escala, asociado al ingeniero Bautista Antonelli.
La muralla se construyó por tramos, desde comienzos del siglo XVII hasta finales del XVIII. El baluarte de Santo Domingo es uno de los más antiguos; Las Bóvedas pertenecen a la etapa final.
Cuatro fechas para entender las defensas
<!-- ancho: 16 84 -->
Año Qué ocurrió 1586 Francis Drake toma la ciudad y exige un rescate 1657 Termina la primera gran etapa del castillo de San Felipe 1697 El barón de Pointis, al servicio de Francia, toma el castillo y saquea Cartagena 1741 La ciudad resiste el asedio británico dirigido por Edward Vernon Después de 1741, las defensas se siguieron reforzando. El ingeniero Antonio de Arévalo amplió el castillo desde la década de 1760 y le dio buena parte de la forma que hoy se visita.
1741: el asedio más recordado
Entre el 13 de marzo y el 20 de mayo de 1741, una enorme expedición británica intentó tomar Cartagena durante la llamada guerra del Asiento. Vernon salió de Jamaica con cerca de 186 barcos y más de 27.000 hombres. En la ciudad había entre 3.000 y 4.000 defensores y seis navíos de línea. Las cifras exactas varían según la fuente; la desproporción, no.
La defensa la encabezaron el virrey Sebastián de Eslava y el almirante Blas de Lezo. El asalto al castillo fracasó en la madrugada del 20 de abril, y las enfermedades tropicales hicieron el resto: un mes después se retiraron los últimos barcos.
Garita de piedra junto a un cañón en lo alto del castillo, con un visitante de camiseta rojaTúnel abovedado de ladrillo con iluminación tenue
Cómo recorrer el castillo de San Felipe
El castillo de San Felipe de Barajas está sobre el cerro de San Lázaro, fuera del recinto amurallado. Se llega a pie desde Getsemaní en unos 15 o 20 minutos, aunque con sol fuerte conviene ir en taxi.
La rampa. Larga y expuesta: quien atacaba subía sin protección. Hoy el visitante lo siente en las piernas.
Las baterías. Están escalonadas para cubrirse unas a otras. Aunque cayera una, desde otra se le podía disparar.
Los túneles. Conectaban posiciones y ayudaban a escuchar al enemigo. Son estrechos y algunos tramos tienen poca luz; evítalos si sufres de claustrofobia.
La cima. Mira hacia el centro, la bahía y el cerro de La Popa: desde aquí se ve por qué este cerro era decisivo.
A los pies del castillo está la estatua de Blas de Lezo y, muy cerca, el monumento a los Zapatos Viejos, homenaje a un poema de Luis Carlos López.
Cómo recorrer la muralla
Cañones sobre la muralla, una garita y el mar al atardecer
El tramo más agradable va de Las Bóvedas al baluarte de Santo Domingo, con el mar a un lado y los techos del centro al otro. Busca tres cosas:
Baluartes: las puntas que sobresalen. Permitían disparar a lo largo del muro, sin puntos ciegos.
Garitas: las casetas de vigilancia que hoy son símbolo de la ciudad.
Troneras: las aberturas por donde asomaban los cañones.
Hay bordes altos sin baranda. Si vas con niños, llévalos de la mano y bájate antes de que oscurezca.
Para quien quiere más: las defensas de la bahía
El sistema no acababa en la ciudad. El fuerte de San Sebastián del Pastelillo, en Manga, vigilaba la bahía interior. Y en la entrada marítima, el fuerte de San Fernando de Bocachica cruzaba fuegos con la batería de San José. A Bocachica se va en lancha.
Fuerte de piedra a la orilla del agua con bandera y una canoa al frente
Antes de ir
Confirma horario y tarifa del castillo en la taquilla o los canales oficiales: cambian y hay condiciones especiales para algunos visitantes.
Lleva agua, sombrero y zapatos con buen agarre.
La mejor hora para el castillo es la apertura; para la muralla, el final de la tarde.
Si tienes movilidad reducida, pregunta por los accesos: las rampas son empinadas.
Para unir esta visita con el resto de la ciudad, sigue la ruta a pie por el centro histórico.
Preguntas frecuentes
¿Cuánto se demora la visita al castillo?
Entre hora y media y dos horas. Con guía, reserva las dos completas.
¿Hay que pagar por subir a las murallas?
Caminar por ellas es gratis. Los bares y restaurantes instalados en algunos baluartes cobran su consumo.
¿Se pueden ver castillo y murallas el mismo día?
Sí: castillo a primera hora, descanso al mediodía y muralla al atardecer.
Fuentes consultadas
Unesco: Puerto, fortalezas y conjunto monumental de Cartagena
Sitio de Cartagena de Indias (1741), Wikipedia
Castillo San Felipe de Barajas, Wikipedia
Portada: Castillo San Felipe de Barajas CTG 11 2019 2874, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY 3.0, CC BY-SA 3.0, CC BY-SA 4.0.', 'Turismo Cartagena de Indias murallas castillo de San Felipe historia', '[{"id": "una-ciudad-rica-y-expuesta", "text": "Una ciudad rica y expuesta", "level": 2}, {"id": "cuatro-fechas-para-entender-las-defensas", "text": "Cuatro fechas para entender las defensas", "level": 2}, {"id": "el-asedio-mas-recordado", "text": "1741: el asedio más recordado", "level": 2}, {"id": "como-recorrer-el-castillo-de-san-felipe", "text": "Cómo recorrer el castillo de San Felipe", "level": 2}, {"id": "como-recorrer-la-muralla", "text": "Cómo recorrer la muralla", "level": 2}, {"id": "para-quien-quiere-mas-las-defensas-de-la-bahia", "text": "Para quien quiere más: las defensas de la bahía", "level": 2}, {"id": "antes-de-ir", "text": "Antes de ir", "level": 2}, {"id": "preguntas-frecuentes", "text": "Preguntas frecuentes", "level": 2}, {"id": "cuanto-se-demora-la-visita-al-castillo", "text": "¿Cuánto se demora la visita al castillo?", "level": 3}, {"id": "hay-que-pagar-por-subir-a-las-murallas", "text": "¿Hay que pagar por subir a las murallas?", "level": 3}, {"id": "se-pueden-ver-castillo-y-murallas-el-mismo-dia", "text": "¿Se pueden ver castillo y murallas el mismo día?", "level": 3}]'::jsonb, 926, 5, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-1a2b-7f01-b13f-e5de4c095e81', 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md', 'getsemani-cartagena-historia-y-que-ver', 'ddb6e48711ead76d2b8ff13525e9bbf678d3be151b230894cf23ce729f0ea1af', 'Getsemaní, Cartagena: historia, murales y qué ver', 'Del grito de independencia de 1811 a los murales de hoy: qué ver en Getsemaní, un recorrido corto y cómo visitar el barrio sin incomodar a sus vecinos.', '2026-12-08', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/getsemani-30677449-portada.webp', '/img/blog/cartagena/getsemani-30677449-mini.webp', 'Casa esquinera de Getsemaní con balcón de madera, flores y puertas rojas', 't', 'Getsemaní es el barrio que muchos visitantes recuerdan con más cariño y el que menos se deja resumir en una foto. Aquí hay murales y cafés, pero también familias que llevan generaciones en la misma cuadra y un papel central en la independencia de Cartagena.

**En resumen:** recórrelo a pie en hora y media, al final de la tarde, y termina en la Plaza de la Trinidad.

## El barrio de los artesanos

Mientras las familias ricas vivían cerca de la catedral, en [Getsemaní](/lugares/barrio-getsemani-cartagena-de-indias) se asentaron artesanos, trabajadores del puerto y población negra y mulata libre y esclavizada. La Unesco lo describe como el «barrio popular» del conjunto amurallado. Estaba separado del centro por agua y tenía sus propias murallas, que en parte aún existen.

## 11 de noviembre de 1811

El 11 de noviembre es la fecha grande de Cartagena, y Getsemaní es protagonista. Ese día, según el relato de Radio Nacional de Colombia, la gente se reunió en la casa de Pedro Romero, en la calle Larga. Los llamados Lanceros de Getsemaní se armaron, tomaron puntos clave de la ciudad y entraron al salón donde sesionaba la junta de gobierno.

La presión funcionó: la junta firmó el acta que declaraba a la provincia «Estado libre, soberano e independiente». Fue una independencia absoluta de España, empujada desde la calle.

Sobre Romero hay un debate vivo. Por años se dijo que había nacido en Matanzas, Cuba; el historiador Sergio Solano sostiene, con base en una carta de 1810, que era cartagenero.

:::imagen-horizontal
![Iglesia amarilla de la Santísima Trinidad con mucha gente en la plaza](/img/blog/cartagena/iglesia-de-la-santisima-trinidad-cartagena-01.webp "La iglesia de la Santísima Trinidad y su plaza | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Iglesia_de_la_Sant%C3%ADsima_Trinidad,_Cartagena_01.jpg"}
:::

## Qué ver: un recorrido corto

1. **[Parque del Centenario](/lugares/parque-del-centenario-cartagena-de-indias).** Abierto para los cien años de la independencia. Entre sus árboles a veces se dejan ver perezosos, iguanas y monos: míralos sin alimentarlos.
2. **[Camellón de los Mártires](/lugares/camellon-de-los-martires-cartagena-de-indias).** Recuerda a los patriotas fusilados en 1816, durante la reconquista española.
3. **Calle Larga.** El eje histórico del barrio, ligado a Pedro Romero.
4. **Plazuela del Pozo.** Pequeña, con sombra y esculturas. Buena para una pausa.
5. **Calles de murales.** Camina sin prisa por las calles de San Juan, del Guerrero y de la Sierpe y por los callejones Ancho y Angosto. El arte cambia con los años.
6. **[Plaza de la Trinidad](/lugares/plaza-de-la-trinidad-cartagena-de-indias).** El corazón del barrio: iglesia, figuras de bronce en homenaje a Pedro Romero y vecinos, niños, músicos y turistas en el mismo espacio.

:::imagen-horizontal
![Plazuela con árboles, bancas y casas de colores](/img/blog/cartagena/plazuela-del-pozo-getsemani-cartagena-02.webp "La plazuela del Pozo | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Plazuela_del_Pozo,_Getseman%C3%AD,_Cartagena_02.jpg"}
:::

## Los murales

El arte urbano de Getsemaní mezcla retratos de mujeres afrocaribeñas, fauna, palabras y escenas de la vida del barrio. No es solo adorno: muchas obras hablan de identidad y de quién tiene derecho a quedarse.

:::imagen-columnas
![Mural de una mujer con afro, gafas rosadas y una flor roja sobre pared naranja](/img/blog/cartagena/graffiti-in-getsemani-cartagena-03.webp "Un retrato entre flores | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Graffiti_in_Getseman%C3%AD,_Cartagena_03.jpg"}
![Mural en blanco y negro de un rostro de mujer con labios rojos](/img/blog/cartagena/graffiti-in-getsemani-cartagena-02.webp "Un rostro ocupa toda la esquina | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Graffiti_in_Getseman%C3%AD,_Cartagena_02.jpg"}
:::

Con un guía del barrio entiendes lo que un paseo solo no alcanza a contar, y el dinero se queda allí.

## Un barrio que cambia

Getsemaní pasó en pocas décadas de barrio popular a destino de moda. Con los hoteles, los restaurantes y los alquileres turísticos subieron los precios, y muchas familias se fueron. Quienes se quedan defienden una vida hecha de puertas abiertas, sillas en la acera y fiestas compartidas.

Visitarlo bien es sencillo:

- **Baja el volumen** en los callejones residenciales, sobre todo de noche.
- **No fotografíes hacia adentro** de las casas ni a los niños sin permiso.
- **Compra en negocios de vecinos**: la tienda, la venta de fritos, la peluquería.
- **No bloquees las puertas** para posar.

:::imagen-horizontal
![Placa de baldosas con el nombre Callejón Angosto sobre una pared azul](/img/blog/cartagena/callejon-angosto-getsemani-cartagena.webp "Las placas de las calles son parte del paisaje | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Callej%C3%B3n_Angosto,_Getseman%C3%AD,_Cartagena.jpg"}
:::

## ¿A qué hora ir?

<!-- ancho: 26 74 -->

| Momento | Qué encuentras |
|---|---|
| Mañana | Luz limpia para fotos y pocas personas |
| Mediodía | Mucho calor; mejor un almuerzo bajo techo |
| Tarde | Las calles se animan y el sol baja |
| Noche | Música y comida en la plaza; más ruido |

De noche, quédate en las calles concurridas, cuida el celular y regresa en transporte de confianza.

## Cómo llegar

Desde la Torre del Reloj se llega caminando en menos de diez minutos por el Camellón de los Mártires. Puedes hacerlo al terminar la [ruta por el centro histórico](/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena) o combinarlo con el [castillo de San Felipe](/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena), que queda a unos 15 o 20 minutos a pie.

#### Fuentes consultadas

- [Radio Nacional de Colombia: la independencia de Cartagena](<https://www.radionacional.co/cultura/historia-colombiana/independencia-cartagena-11-noviembre>)
- [El Universal: Pedro Romero, el héroe sin rostro](<https://www.eluniversal.com.co/suplementos/facetas/2017/11/12/pedro-romero-el-heroe-sin-rostro/>)

---

*Portada: [Getsemaní (30677449)](<https://commons.wikimedia.org/wiki/File:Getseman%C3%AD_(30677449).jpeg>), Fernan Acosta, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY 3.0](https://creativecommons.org/licenses/by/3.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>Getsemaní es el barrio que muchos visitantes recuerdan con más cariño y el que menos se deja resumir en una foto. Aquí hay murales y cafés, pero también familias que llevan generaciones en la misma cuadra y un papel central en la independencia de Cartagena.</p>
<p><strong>En resumen:</strong> recórrelo a pie en hora y media, al final de la tarde, y termina en la Plaza de la Trinidad.</p>
<h2 id="el-barrio-de-los-artesanos">El barrio de los artesanos</h2>
<p>Mientras las familias ricas vivían cerca de la catedral, en <a href="/lugares/barrio-getsemani-cartagena-de-indias">Getsemaní</a> se asentaron artesanos, trabajadores del puerto y población negra y mulata libre y esclavizada. La Unesco lo describe como el «barrio popular» del conjunto amurallado. Estaba separado del centro por agua y tenía sus propias murallas, que en parte aún existen.</p>
<h2 id="de-noviembre-de-1811">11 de noviembre de 1811</h2>
<p>El 11 de noviembre es la fecha grande de Cartagena, y Getsemaní es protagonista. Ese día, según el relato de Radio Nacional de Colombia, la gente se reunió en la casa de Pedro Romero, en la calle Larga. Los llamados Lanceros de Getsemaní se armaron, tomaron puntos clave de la ciudad y entraron al salón donde sesionaba la junta de gobierno.</p>
<p>La presión funcionó: la junta firmó el acta que declaraba a la provincia «Estado libre, soberano e independiente». Fue una independencia absoluta de España, empujada desde la calle.</p>
<p>Sobre Romero hay un debate vivo. Por años se dijo que había nacido en Matanzas, Cuba; el historiador Sergio Solano sostiene, con base en una carta de 1810, que era cartagenero.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/iglesia-de-la-santisima-trinidad-cartagena-01.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La iglesia de la Santísima Trinidad y su plaza · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/iglesia-de-la-santisima-trinidad-cartagena-01.webp" alt="Iglesia amarilla de la Santísima Trinidad con mucha gente en la plaza" loading="lazy" decoding="async" /></a><figcaption>La iglesia de la Santísima Trinidad y su plaza <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Iglesia_de_la_Sant%C3%ADsima_Trinidad,_Cartagena_01.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="que-ver-un-recorrido-corto">Qué ver: un recorrido corto</h2>
<ol>
<li><strong><a href="/lugares/parque-del-centenario-cartagena-de-indias">Parque del Centenario</a>.</strong> Abierto para los cien años de la independencia. Entre sus árboles a veces se dejan ver perezosos, iguanas y monos: míralos sin alimentarlos.</li>
<li><strong><a href="/lugares/camellon-de-los-martires-cartagena-de-indias">Camellón de los Mártires</a>.</strong> Recuerda a los patriotas fusilados en 1816, durante la reconquista española.</li>
<li><strong>Calle Larga.</strong> El eje histórico del barrio, ligado a Pedro Romero.</li>
<li><strong>Plazuela del Pozo.</strong> Pequeña, con sombra y esculturas. Buena para una pausa.</li>
<li><strong>Calles de murales.</strong> Camina sin prisa por las calles de San Juan, del Guerrero y de la Sierpe y por los callejones Ancho y Angosto. El arte cambia con los años.</li>
<li><strong><a href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">Plaza de la Trinidad</a>.</strong> El corazón del barrio: iglesia, figuras de bronce en homenaje a Pedro Romero y vecinos, niños, músicos y turistas en el mismo espacio.</li>
</ol>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/plazuela-del-pozo-getsemani-cartagena-02.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La plazuela del Pozo · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/plazuela-del-pozo-getsemani-cartagena-02.webp" alt="Plazuela con árboles, bancas y casas de colores" loading="lazy" decoding="async" /></a><figcaption>La plazuela del Pozo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Plazuela_del_Pozo,_Getseman%C3%AD,_Cartagena_02.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="los-murales">Los murales</h2>
<p>El arte urbano de Getsemaní mezcla retratos de mujeres afrocaribeñas, fauna, palabras y escenas de la vida del barrio. No es solo adorno: muchas obras hablan de identidad y de quién tiene derecho a quedarse.</p>
<div class="blog-media blog-media--columns blog-media--cols-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/graffiti-in-getsemani-cartagena-03.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Un retrato entre flores · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/graffiti-in-getsemani-cartagena-03.webp" alt="Mural de una mujer con afro, gafas rosadas y una flor roja sobre pared naranja" loading="lazy" decoding="async" /></a><figcaption>Un retrato entre flores <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Graffiti_in_Getseman%C3%AD,_Cartagena_03.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/graffiti-in-getsemani-cartagena-02.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Un rostro ocupa toda la esquina · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/graffiti-in-getsemani-cartagena-02.webp" alt="Mural en blanco y negro de un rostro de mujer con labios rojos" loading="lazy" decoding="async" /></a><figcaption>Un rostro ocupa toda la esquina <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Graffiti_in_Getseman%C3%AD,_Cartagena_02.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>Con un guía del barrio entiendes lo que un paseo solo no alcanza a contar, y el dinero se queda allí.</p>
<h2 id="un-barrio-que-cambia">Un barrio que cambia</h2>
<p>Getsemaní pasó en pocas décadas de barrio popular a destino de moda. Con los hoteles, los restaurantes y los alquileres turísticos subieron los precios, y muchas familias se fueron. Quienes se quedan defienden una vida hecha de puertas abiertas, sillas en la acera y fiestas compartidas.</p>
<p>Visitarlo bien es sencillo:</p>
<ul>
<li><strong>Baja el volumen</strong> en los callejones residenciales, sobre todo de noche.</li>
<li><strong>No fotografíes hacia adentro</strong> de las casas ni a los niños sin permiso.</li>
<li><strong>Compra en negocios de vecinos</strong>: la tienda, la venta de fritos, la peluquería.</li>
<li><strong>No bloquees las puertas</strong> para posar.</li>
</ul>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/callejon-angosto-getsemani-cartagena.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Las placas de las calles son parte del paisaje · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/callejon-angosto-getsemani-cartagena.webp" alt="Placa de baldosas con el nombre Callejón Angosto sobre una pared azul" loading="lazy" decoding="async" /></a><figcaption>Las placas de las calles son parte del paisaje <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Callej%C3%B3n_Angosto,_Getseman%C3%AD,_Cartagena.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="a-que-hora-ir">¿A qué hora ir?</h2>
<!-- ancho: 26 74 -->
<table>
<col style="width:26%" />
<col style="width:74%" />
<col style="width:0%" />
<thead>
<tr>
<th>Momento</th>
<th>Qué encuentras</th>
</tr>
</thead>
<tbody>
<tr>
<td>Mañana</td>
<td>Luz limpia para fotos y pocas personas</td>
</tr>
<tr>
<td>Mediodía</td>
<td>Mucho calor; mejor un almuerzo bajo techo</td>
</tr>
<tr>
<td>Tarde</td>
<td>Las calles se animan y el sol baja</td>
</tr>
<tr>
<td>Noche</td>
<td>Música y comida en la plaza; más ruido</td>
</tr>
</tbody>
</table>
<p>De noche, quédate en las calles concurridas, cuida el celular y regresa en transporte de confianza.</p>
<h2 id="como-llegar">Cómo llegar</h2>
<p>Desde la Torre del Reloj se llega caminando en menos de diez minutos por el Camellón de los Mártires. Puedes hacerlo al terminar la <a href="/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena">ruta por el centro histórico</a> o combinarlo con el <a href="/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena">castillo de San Felipe</a>, que queda a unos 15 o 20 minutos a pie.</p>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://www.radionacional.co/cultura/historia-colombiana/independencia-cartagena-11-noviembre">Radio Nacional de Colombia: la independencia de Cartagena</a></li>
<li><a href="https://www.eluniversal.com.co/suplementos/facetas/2017/11/12/pedro-romero-el-heroe-sin-rostro/">El Universal: Pedro Romero, el héroe sin rostro</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Getseman%C3%AD_(30677449).jpeg">Getsemaní (30677449)</a>, Fernan Acosta, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by/3.0">CC BY 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'Getsemaní es el barrio que muchos visitantes recuerdan con más cariño y el que menos se deja resumir en una foto. Aquí hay murales y cafés, pero también familias que llevan generaciones en la misma cuadra y un papel central en la independencia de Cartagena.
En resumen: recórrelo a pie en hora y media, al final de la tarde, y termina en la Plaza de la Trinidad.
El barrio de los artesanos
Mientras las familias ricas vivían cerca de la catedral, en Getsemaní se asentaron artesanos, trabajadores del puerto y población negra y mulata libre y esclavizada. La Unesco lo describe como el «barrio popular» del conjunto amurallado. Estaba separado del centro por agua y tenía sus propias murallas, que en parte aún existen.
11 de noviembre de 1811
El 11 de noviembre es la fecha grande de Cartagena, y Getsemaní es protagonista. Ese día, según el relato de Radio Nacional de Colombia, la gente se reunió en la casa de Pedro Romero, en la calle Larga. Los llamados Lanceros de Getsemaní se armaron, tomaron puntos clave de la ciudad y entraron al salón donde sesionaba la junta de gobierno.
La presión funcionó: la junta firmó el acta que declaraba a la provincia «Estado libre, soberano e independiente». Fue una independencia absoluta de España, empujada desde la calle.
Sobre Romero hay un debate vivo. Por años se dijo que había nacido en Matanzas, Cuba; el historiador Sergio Solano sostiene, con base en una carta de 1810, que era cartagenero.
Iglesia amarilla de la Santísima Trinidad con mucha gente en la plaza
Qué ver: un recorrido corto
Parque del Centenario. Abierto para los cien años de la independencia. Entre sus árboles a veces se dejan ver perezosos, iguanas y monos: míralos sin alimentarlos.
Camellón de los Mártires. Recuerda a los patriotas fusilados en 1816, durante la reconquista española.
Calle Larga. El eje histórico del barrio, ligado a Pedro Romero.
Plazuela del Pozo. Pequeña, con sombra y esculturas. Buena para una pausa.
Calles de murales. Camina sin prisa por las calles de San Juan, del Guerrero y de la Sierpe y por los callejones Ancho y Angosto. El arte cambia con los años.
Plaza de la Trinidad. El corazón del barrio: iglesia, figuras de bronce en homenaje a Pedro Romero y vecinos, niños, músicos y turistas en el mismo espacio.
Plazuela con árboles, bancas y casas de colores
Los murales
El arte urbano de Getsemaní mezcla retratos de mujeres afrocaribeñas, fauna, palabras y escenas de la vida del barrio. No es solo adorno: muchas obras hablan de identidad y de quién tiene derecho a quedarse.
Mural de una mujer con afro, gafas rosadas y una flor roja sobre pared naranjaMural en blanco y negro de un rostro de mujer con labios rojos
Con un guía del barrio entiendes lo que un paseo solo no alcanza a contar, y el dinero se queda allí.
Un barrio que cambia
Getsemaní pasó en pocas décadas de barrio popular a destino de moda. Con los hoteles, los restaurantes y los alquileres turísticos subieron los precios, y muchas familias se fueron. Quienes se quedan defienden una vida hecha de puertas abiertas, sillas en la acera y fiestas compartidas.
Visitarlo bien es sencillo:
Baja el volumen en los callejones residenciales, sobre todo de noche.
No fotografíes hacia adentro de las casas ni a los niños sin permiso.
Compra en negocios de vecinos: la tienda, la venta de fritos, la peluquería.
No bloquees las puertas para posar.
Placa de baldosas con el nombre Callejón Angosto sobre una pared azul
¿A qué hora ir?
<!-- ancho: 26 74 -->
Momento Qué encuentras Mañana Luz limpia para fotos y pocas personas Mediodía Mucho calor; mejor un almuerzo bajo techo Tarde Las calles se animan y el sol baja Noche Música y comida en la plaza; más ruido De noche, quédate en las calles concurridas, cuida el celular y regresa en transporte de confianza.
Cómo llegar
Desde la Torre del Reloj se llega caminando en menos de diez minutos por el Camellón de los Mártires. Puedes hacerlo al terminar la ruta por el centro histórico o combinarlo con el castillo de San Felipe, que queda a unos 15 o 20 minutos a pie.
Fuentes consultadas
Radio Nacional de Colombia: la independencia de Cartagena
El Universal: Pedro Romero, el héroe sin rostro
Portada: Getsemaní (30677449), Fernan Acosta, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY 3.0, CC BY-SA 4.0.', 'Turismo Cartagena de Indias Getsemaní arte urbano historia', '[{"id": "el-barrio-de-los-artesanos", "text": "El barrio de los artesanos", "level": 2}, {"id": "de-noviembre-de-1811", "text": "11 de noviembre de 1811", "level": 2}, {"id": "que-ver-un-recorrido-corto", "text": "Qué ver: un recorrido corto", "level": 2}, {"id": "los-murales", "text": "Los murales", "level": 2}, {"id": "un-barrio-que-cambia", "text": "Un barrio que cambia", "level": 2}, {"id": "a-que-hora-ir", "text": "¿A qué hora ir?", "level": 2}, {"id": "como-llegar", "text": "Cómo llegar", "level": 2}]'::jsonb, 749, 4, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-3970-7cbc-a8eb-c79ebe7adc7c', 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md', 'playas-e-islas-de-cartagena-cual-elegir', '6b812d1542b96f1becd8025b4acc8f8c666e3c1d482869989d4197d97e618aee', 'Playas e islas de Cartagena: cuál elegir según tu plan', 'Bocagrande, La Boquilla, Playa Blanca, Tierra Bomba e Islas del Rosario: diferencias, cómo llegar, qué preguntar al reservar y cómo cuidar el arrecife.', '2026-12-10', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/playa-blanca-baru-portada.webp', '/img/blog/cartagena/playa-blanca-baru-mini.webp', 'Vista aérea de Playa Blanca con sombrillas azules, lanchas y mar verde', 't', 'La primera sorpresa de muchos viajeros: el mar turquesa de las fotos no está frente al centro histórico. Cerca de la ciudad, las playas son de arena oscura y agua más turbia; el color de postal aparece hacia Barú y las islas. Ambas opciones valen, si sabes qué esperar.

## Comparación rápida

<!-- ancho: 24 26 50 -->

| Lugar | Cómo se llega | Ideal para |
|---|---|---|
| Bocagrande | Taxi o bus | Un baño sin gastar el día en traslados |
| La Boquilla | Taxi | Comer pescado, paseo en canoa por el manglar |
| Tierra Bomba | Lancha corta | Día de playa y fuertes de Bocachica |
| Playa Blanca, Barú | Carretera o lancha | Arena clara y mar turquesa, con mucha gente |
| Islas del Rosario | Lancha | Arrecife, careteo y agua clara |

## Bocagrande: la más práctica

[Bocagrande](/lugares/playa-de-bocagrande-cartagena-de-indias) es la playa urbana, rodeada de edificios, hoteles y comercio. No es la más bonita, pero en pocos minutos estás en el agua. Los vendedores son insistentes: un «no, gracias» amable y firme basta. Acuerda el precio de la carpa antes de sentarte.

:::imagen-horizontal
![Vista desde lo alto de la playa con hileras de carpas y olas](/img/blog/cartagena/playa-bocagrande-cartagena-colombia-january-2016.webp "Bocagrande: carpas, espolones y ciudad | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Playa_Bocagrande_-_Cartagena,_Colombia_-_January_2016.jpg"}
:::

## La Boquilla: pescadores y manglar

Al norte, [La Boquilla](/lugares/la-boquilla-cartagena-de-indias) es una comunidad afrodescendiente de tradición pesquera. El plan es doble: almuerzo de pescado frito frente al mar y paseo en canoa por los túneles de mangle de la ciénaga, con guías locales.

:::imagen-horizontal
![Botes de madera en la orilla de una ciénaga](/img/blog/cartagena/boats-in-la-boquilla.webp "Botes en La Boquilla | Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Boats_in_La_Boquilla.jpg"}
:::

## Playa Blanca: la postal (y su multitud)

[Playa Blanca](/lugares/playa-blanca-baru-cartagena-de-indias), en Barú, tiene la arena clara y el agua que todos buscan. También es muy popular, y las autoridades han llegado a cerrar el acceso en días de máxima afluencia, como ocurrió en Semana Santa.

- Evita festivos, puentes y fines de semana si puedes.
- El mayor lleno suele darse entre las 11 a. m. y las 3 p. m., cuando coinciden las excursiones.
- En Cartagena, el uso de las playas se ha regulado en la franja de 6 a. m. a 6 p. m. Confirma la norma vigente antes de planear quedarte después.
- Pregunta siempre el precio total de carpa, comida y masajes antes de aceptar cualquier «cortesía».

:::imagen-horizontal
![Playa de arena blanca con palmeras y mar turquesa](/img/blog/cartagena/015-playa-blanca-beach-cartagena-colombia.webp "El mar de Playa Blanca | David Shankbone · CC BY-SA 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:015_Playa_Blanca_Beach_Cartagena_Colombia.JPG"}
:::

## Islas del Rosario: el arrecife

Las [Islas del Rosario](/lugares/islas-del-rosario-cartagena-de-indias) hacen parte del Parque Nacional Natural Los Corales del Rosario y de San Bernardo, creado en 1977 y de unas 120.000 hectáreas, casi todas marinas. Protege arrecifes, manglares y praderas de pastos marinos, y recibe más de 1,6 millones de visitantes al año según su jefatura. Ahí está el reto.

:::imagen-columnas
![Raíces de mangle sobre agua verde](/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23940100883.webp "Raíces de manglar | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23940100883).jpg"}
![Muelle largo sobre el agua con islas verdes al fondo](/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23938766464.webp "Un muelle en las islas | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23938766464).jpg"}
:::

Solo se llega por mar. El muelle de La Bodeguita es el punto autorizado para el zarpe de turistas hacia la zona insular, con presencia de la autoridad marítima. Desconfía de quien te ofrezca salir de otro sitio sin control.

### Qué preguntar antes de reservar

- [ ] ¿El precio incluye el derecho de ingreso al parque y la tasa del muelle?
- [ ] ¿A qué isla voy exactamente y cuántas horas estaré allí?
- [ ] ¿Incluye almuerzo, silla y careteo?
- [ ] ¿Hay chaleco salvavidas para todos, también de talla infantil?
- [ ] ¿Está incluido el seguro de asistencia?
- [ ] ¿A qué hora regresa la lancha?

Las lanchas rápidas golpean con el oleaje, sobre todo de regreso en la tarde. Si estás en embarazo, tienes problemas de espalda o te mareas, dilo antes y busca una embarcación más estable.

## Tierra Bomba: la cercana

Frente a la ciudad, la isla de Tierra Bomba permite un día de playa con un traslado breve. En su extremo sur está el pueblo de Bocachica, con el [fuerte de San Fernando](/lugares/fuerte-de-san-fernando-de-bocachica-cartagena-de-indias). Si te interesa esa parte, lee la [guía de murallas y fortalezas](/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena).

## Cómo cuidar el mar que viniste a ver

1. No pises ni toques los corales; son animales vivos y crecen muy lento.
2. No saques estrellas de mar del agua para la foto.
3. No compres piezas de coral ni conchas.
4. Usa camiseta con protección UV: reduce la cantidad de bloqueador que llega al agua.
5. Lleva botella reutilizable y trae de vuelta tu basura.

## Seguridad en el agua

Respeta las banderas y a los salvavidas. Entre diciembre y marzo, la temporada más seca, suele haber brisa fuerte y más oleaje. Si la autoridad marítima restringe el zarpe, el paseo se aplaza: no busques quién te lleve igual.

## Entonces, ¿cuál elijo?

- **Solo tengo una mañana:** Bocagrande.
- **Quiero comer bien y conocer una comunidad:** La Boquilla.
- **Sueño con el mar turquesa:** Playa Blanca entre semana.
- **Quiero ver peces y corales:** Islas del Rosario, con operador formal.
- **Me gusta mezclar playa e historia:** Tierra Bomba y Bocachica.

#### Fuentes consultadas

- [El Espectador: Corales del Rosario y San Bernardo en 2026](<https://www.elespectador.com/turismo/parque-corales-del-rosario-y-de-san-bernardo-2026-todo-lo-que-necesita-saber-antes-de-ir/>)
- [El Universal: muelle de La Bodeguita](<https://www.eluniversal.com.co/cartagena/2026/10/10/muelle-de-la-bodeguita-proyecta-mas-de-6-mil-pasajeros-este-puente-festivo/>)
- [El País: cierre de Playa Blanca por capacidad](<https://www.elpais.com.co/colombia/playa-blanca-en-isla-baru-fue-cerrada-este-jueves-tras-llegar-al-tope-de-su-capacidad.html>)

---

*Portada: [Playa Blanca, Barú](<https://commons.wikimedia.org/wiki/File:Playa_Blanca,_Bar%C3%BA.jpg>), Felipeortegag, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0), [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>La primera sorpresa de muchos viajeros: el mar turquesa de las fotos no está frente al centro histórico. Cerca de la ciudad, las playas son de arena oscura y agua más turbia; el color de postal aparece hacia Barú y las islas. Ambas opciones valen, si sabes qué esperar.</p>
<h2 id="comparacion-rapida">Comparación rápida</h2>
<!-- ancho: 24 26 50 -->
<table>
<col style="width:24%" />
<col style="width:26%" />
<col style="width:50%" />
<col style="width:0%" />
<thead>
<tr>
<th>Lugar</th>
<th>Cómo se llega</th>
<th>Ideal para</th>
</tr>
</thead>
<tbody>
<tr>
<td>Bocagrande</td>
<td>Taxi o bus</td>
<td>Un baño sin gastar el día en traslados</td>
</tr>
<tr>
<td>La Boquilla</td>
<td>Taxi</td>
<td>Comer pescado, paseo en canoa por el manglar</td>
</tr>
<tr>
<td>Tierra Bomba</td>
<td>Lancha corta</td>
<td>Día de playa y fuertes de Bocachica</td>
</tr>
<tr>
<td>Playa Blanca, Barú</td>
<td>Carretera o lancha</td>
<td>Arena clara y mar turquesa, con mucha gente</td>
</tr>
<tr>
<td>Islas del Rosario</td>
<td>Lancha</td>
<td>Arrecife, careteo y agua clara</td>
</tr>
</tbody>
</table>
<h2 id="bocagrande-la-mas-practica">Bocagrande: la más práctica</h2>
<p><a href="/lugares/playa-de-bocagrande-cartagena-de-indias">Bocagrande</a> es la playa urbana, rodeada de edificios, hoteles y comercio. No es la más bonita, pero en pocos minutos estás en el agua. Los vendedores son insistentes: un «no, gracias» amable y firme basta. Acuerda el precio de la carpa antes de sentarte.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/playa-bocagrande-cartagena-colombia-january-2016.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Bocagrande: carpas, espolones y ciudad · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/playa-bocagrande-cartagena-colombia-january-2016.webp" alt="Vista desde lo alto de la playa con hileras de carpas y olas" loading="lazy" decoding="async" /></a><figcaption>Bocagrande: carpas, espolones y ciudad <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Playa_Bocagrande_-_Cartagena,_Colombia_-_January_2016.jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="la-boquilla-pescadores-y-manglar">La Boquilla: pescadores y manglar</h2>
<p>Al norte, <a href="/lugares/la-boquilla-cartagena-de-indias">La Boquilla</a> es una comunidad afrodescendiente de tradición pesquera. El plan es doble: almuerzo de pescado frito frente al mar y paseo en canoa por los túneles de mangle de la ciénaga, con guías locales.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/boats-in-la-boquilla.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Botes en La Boquilla · Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/boats-in-la-boquilla.webp" alt="Botes de madera en la orilla de una ciénaga" loading="lazy" decoding="async" /></a><figcaption>Botes en La Boquilla <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Boats_in_La_Boquilla.jpg" target="_blank" rel="noopener nofollow">Foto: Bernard Gagnon · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="playa-blanca-la-postal-y-su-multitud">Playa Blanca: la postal (y su multitud)</h2>
<p><a href="/lugares/playa-blanca-baru-cartagena-de-indias">Playa Blanca</a>, en Barú, tiene la arena clara y el agua que todos buscan. También es muy popular, y las autoridades han llegado a cerrar el acceso en días de máxima afluencia, como ocurrió en Semana Santa.</p>
<ul>
<li>Evita festivos, puentes y fines de semana si puedes.</li>
<li>El mayor lleno suele darse entre las 11 a. m. y las 3 p. m., cuando coinciden las excursiones.</li>
<li>En Cartagena, el uso de las playas se ha regulado en la franja de 6 a. m. a 6 p. m. Confirma la norma vigente antes de planear quedarte después.</li>
<li>Pregunta siempre el precio total de carpa, comida y masajes antes de aceptar cualquier «cortesía».</li>
</ul>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/015-playa-blanca-beach-cartagena-colombia.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El mar de Playa Blanca · Foto: David Shankbone · CC BY-SA 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/015-playa-blanca-beach-cartagena-colombia.webp" alt="Playa de arena blanca con palmeras y mar turquesa" loading="lazy" decoding="async" /></a><figcaption>El mar de Playa Blanca <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:015_Playa_Blanca_Beach_Cartagena_Colombia.JPG" target="_blank" rel="noopener nofollow">Foto: David Shankbone · CC BY-SA 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="islas-del-rosario-el-arrecife">Islas del Rosario: el arrecife</h2>
<p>Las <a href="/lugares/islas-del-rosario-cartagena-de-indias">Islas del Rosario</a> hacen parte del Parque Nacional Natural Los Corales del Rosario y de San Bernardo, creado en 1977 y de unas 120.000 hectáreas, casi todas marinas. Protege arrecifes, manglares y praderas de pastos marinos, y recibe más de 1,6 millones de visitantes al año según su jefatura. Ahí está el reto.</p>
<div class="blog-media blog-media--columns blog-media--cols-2">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23940100883.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Raíces de manglar · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23940100883.webp" alt="Raíces de mangle sobre agua verde" loading="lazy" decoding="async" /></a><figcaption>Raíces de manglar <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23940100883).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23938766464.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Un muelle en las islas · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/cocolise-isla-resort-islas-del-rosario-23938766464.webp" alt="Muelle largo sobre el agua con islas verdes al fondo" loading="lazy" decoding="async" /></a><figcaption>Un muelle en las islas <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Cocolise_Isla_Resort,_Islas_del_Rosario_(23938766464).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>Solo se llega por mar. El muelle de La Bodeguita es el punto autorizado para el zarpe de turistas hacia la zona insular, con presencia de la autoridad marítima. Desconfía de quien te ofrezca salir de otro sitio sin control.</p>
<h3 id="que-preguntar-antes-de-reservar">Qué preguntar antes de reservar</h3>
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿El precio incluye el derecho de ingreso al parque y la tasa del muelle?</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿A qué isla voy exactamente y cuántas horas estaré allí?</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿Incluye almuerzo, silla y careteo?</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿Hay chaleco salvavidas para todos, también de talla infantil?</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿Está incluido el seguro de asistencia?</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> ¿A qué hora regresa la lancha?</li>
</ul>
<p>Las lanchas rápidas golpean con el oleaje, sobre todo de regreso en la tarde. Si estás en embarazo, tienes problemas de espalda o te mareas, dilo antes y busca una embarcación más estable.</p>
<h2 id="tierra-bomba-la-cercana">Tierra Bomba: la cercana</h2>
<p>Frente a la ciudad, la isla de Tierra Bomba permite un día de playa con un traslado breve. En su extremo sur está el pueblo de Bocachica, con el <a href="/lugares/fuerte-de-san-fernando-de-bocachica-cartagena-de-indias">fuerte de San Fernando</a>. Si te interesa esa parte, lee la <a href="/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena">guía de murallas y fortalezas</a>.</p>
<h2 id="como-cuidar-el-mar-que-viniste-a-ver">Cómo cuidar el mar que viniste a ver</h2>
<ol>
<li>No pises ni toques los corales; son animales vivos y crecen muy lento.</li>
<li>No saques estrellas de mar del agua para la foto.</li>
<li>No compres piezas de coral ni conchas.</li>
<li>Usa camiseta con protección UV: reduce la cantidad de bloqueador que llega al agua.</li>
<li>Lleva botella reutilizable y trae de vuelta tu basura.</li>
</ol>
<h2 id="seguridad-en-el-agua">Seguridad en el agua</h2>
<p>Respeta las banderas y a los salvavidas. Entre diciembre y marzo, la temporada más seca, suele haber brisa fuerte y más oleaje. Si la autoridad marítima restringe el zarpe, el paseo se aplaza: no busques quién te lleve igual.</p>
<h2 id="entonces-cual-elijo">Entonces, ¿cuál elijo?</h2>
<ul>
<li><strong>Solo tengo una mañana:</strong> Bocagrande.</li>
<li><strong>Quiero comer bien y conocer una comunidad:</strong> La Boquilla.</li>
<li><strong>Sueño con el mar turquesa:</strong> Playa Blanca entre semana.</li>
<li><strong>Quiero ver peces y corales:</strong> Islas del Rosario, con operador formal.</li>
<li><strong>Me gusta mezclar playa e historia:</strong> Tierra Bomba y Bocachica.</li>
</ul>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://www.elespectador.com/turismo/parque-corales-del-rosario-y-de-san-bernardo-2026-todo-lo-que-necesita-saber-antes-de-ir/">El Espectador: Corales del Rosario y San Bernardo en 2026</a></li>
<li><a href="https://www.eluniversal.com.co/cartagena/2026/10/10/muelle-de-la-bodeguita-proyecta-mas-de-6-mil-pasajeros-este-puente-festivo/">El Universal: muelle de La Bodeguita</a></li>
<li><a href="https://www.elpais.com.co/colombia/playa-blanca-en-isla-baru-fue-cerrada-este-jueves-tras-llegar-al-tope-de-su-capacidad.html">El País: cierre de Playa Blanca por capacidad</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Playa_Blanca,_Bar%C3%BA.jpg">Playa Blanca, Barú</a>, Felipeortegag, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by-sa/2.0">CC BY-SA 2.0</a>, <a href="https://creativecommons.org/licenses/by-sa/3.0">CC BY-SA 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'La primera sorpresa de muchos viajeros: el mar turquesa de las fotos no está frente al centro histórico. Cerca de la ciudad, las playas son de arena oscura y agua más turbia; el color de postal aparece hacia Barú y las islas. Ambas opciones valen, si sabes qué esperar.
Comparación rápida
<!-- ancho: 24 26 50 -->
Lugar Cómo se llega Ideal para Bocagrande Taxi o bus Un baño sin gastar el día en traslados La Boquilla Taxi Comer pescado, paseo en canoa por el manglar Tierra Bomba Lancha corta Día de playa y fuertes de Bocachica Playa Blanca, Barú Carretera o lancha Arena clara y mar turquesa, con mucha gente Islas del Rosario Lancha Arrecife, careteo y agua clara Bocagrande: la más práctica
Bocagrande es la playa urbana, rodeada de edificios, hoteles y comercio. No es la más bonita, pero en pocos minutos estás en el agua. Los vendedores son insistentes: un «no, gracias» amable y firme basta. Acuerda el precio de la carpa antes de sentarte.
Vista desde lo alto de la playa con hileras de carpas y olas
La Boquilla: pescadores y manglar
Al norte, La Boquilla es una comunidad afrodescendiente de tradición pesquera. El plan es doble: almuerzo de pescado frito frente al mar y paseo en canoa por los túneles de mangle de la ciénaga, con guías locales.
Botes de madera en la orilla de una ciénaga
Playa Blanca: la postal (y su multitud)
Playa Blanca, en Barú, tiene la arena clara y el agua que todos buscan. También es muy popular, y las autoridades han llegado a cerrar el acceso en días de máxima afluencia, como ocurrió en Semana Santa.
Evita festivos, puentes y fines de semana si puedes.
El mayor lleno suele darse entre las 11 a. m. y las 3 p. m., cuando coinciden las excursiones.
En Cartagena, el uso de las playas se ha regulado en la franja de 6 a. m. a 6 p. m. Confirma la norma vigente antes de planear quedarte después.
Pregunta siempre el precio total de carpa, comida y masajes antes de aceptar cualquier «cortesía».
Playa de arena blanca con palmeras y mar turquesa
Islas del Rosario: el arrecife
Las Islas del Rosario hacen parte del Parque Nacional Natural Los Corales del Rosario y de San Bernardo, creado en 1977 y de unas 120.000 hectáreas, casi todas marinas. Protege arrecifes, manglares y praderas de pastos marinos, y recibe más de 1,6 millones de visitantes al año según su jefatura. Ahí está el reto.
Raíces de mangle sobre agua verdeMuelle largo sobre el agua con islas verdes al fondo
Solo se llega por mar. El muelle de La Bodeguita es el punto autorizado para el zarpe de turistas hacia la zona insular, con presencia de la autoridad marítima. Desconfía de quien te ofrezca salir de otro sitio sin control.
Qué preguntar antes de reservar
[ ] ¿El precio incluye el derecho de ingreso al parque y la tasa del muelle?
[ ] ¿A qué isla voy exactamente y cuántas horas estaré allí?
[ ] ¿Incluye almuerzo, silla y careteo?
[ ] ¿Hay chaleco salvavidas para todos, también de talla infantil?
[ ] ¿Está incluido el seguro de asistencia?
[ ] ¿A qué hora regresa la lancha?
Las lanchas rápidas golpean con el oleaje, sobre todo de regreso en la tarde. Si estás en embarazo, tienes problemas de espalda o te mareas, dilo antes y busca una embarcación más estable.
Tierra Bomba: la cercana
Frente a la ciudad, la isla de Tierra Bomba permite un día de playa con un traslado breve. En su extremo sur está el pueblo de Bocachica, con el fuerte de San Fernando. Si te interesa esa parte, lee la guía de murallas y fortalezas.
Cómo cuidar el mar que viniste a ver
No pises ni toques los corales; son animales vivos y crecen muy lento.
No saques estrellas de mar del agua para la foto.
No compres piezas de coral ni conchas.
Usa camiseta con protección UV: reduce la cantidad de bloqueador que llega al agua.
Lleva botella reutilizable y trae de vuelta tu basura.
Seguridad en el agua
Respeta las banderas y a los salvavidas. Entre diciembre y marzo, la temporada más seca, suele haber brisa fuerte y más oleaje. Si la autoridad marítima restringe el zarpe, el paseo se aplaza: no busques quién te lleve igual.
Entonces, ¿cuál elijo?
Solo tengo una mañana: Bocagrande.
Quiero comer bien y conocer una comunidad: La Boquilla.
Sueño con el mar turquesa: Playa Blanca entre semana.
Quiero ver peces y corales: Islas del Rosario, con operador formal.
Me gusta mezclar playa e historia: Tierra Bomba y Bocachica.
Fuentes consultadas
El Espectador: Corales del Rosario y San Bernardo en 2026
El Universal: muelle de La Bodeguita
El País: cierre de Playa Blanca por capacidad
Portada: Playa Blanca, Barú, Felipeortegag, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY-SA 2.0, CC BY-SA 3.0, CC BY-SA 4.0.', 'Turismo Cartagena de Indias playas Islas del Rosario Barú', '[{"id": "comparacion-rapida", "text": "Comparación rápida", "level": 2}, {"id": "bocagrande-la-mas-practica", "text": "Bocagrande: la más práctica", "level": 2}, {"id": "la-boquilla-pescadores-y-manglar", "text": "La Boquilla: pescadores y manglar", "level": 2}, {"id": "playa-blanca-la-postal-y-su-multitud", "text": "Playa Blanca: la postal (y su multitud)", "level": 2}, {"id": "islas-del-rosario-el-arrecife", "text": "Islas del Rosario: el arrecife", "level": 2}, {"id": "que-preguntar-antes-de-reservar", "text": "Qué preguntar antes de reservar", "level": 3}, {"id": "tierra-bomba-la-cercana", "text": "Tierra Bomba: la cercana", "level": 2}, {"id": "como-cuidar-el-mar-que-viniste-a-ver", "text": "Cómo cuidar el mar que viniste a ver", "level": 2}, {"id": "seguridad-en-el-agua", "text": "Seguridad en el agua", "level": 2}, {"id": "entonces-cual-elijo", "text": "Entonces, ¿cuál elijo?", "level": 2}]'::jsonb, 825, 5, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-3980-70b3-a431-3e409939fc1a', 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md', 'que-comer-en-cartagena-platos-tipicos', '0cb31f13550d7c98987869d7e993ae2e7bf4c6c585346868634ff8a3b6b4c6a3', 'Qué comer en Cartagena: 12 sabores típicos y cómo pedirlos', 'Arepa de huevo, posta negra, mojarra con arroz con coco, cocadas y jugo de corozo: qué lleva cada plato, cuándo se come y cómo pedirlo como local.', '2026-12-12', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/arepas-de-huevo-portada.webp', '/img/blog/cartagena/arepas-de-huevo-mini.webp', 'Arepas de huevo doradas recién fritas en un puesto callejero', 't', 'La cocina cartagenera junta maíz indígena, técnicas africanas, guisos españoles y lo que dan el mar y las ciénagas. No hace falta un restaurante caro para probarla: buena parte se come de pie, en una esquina, con una servilleta en la mano.

**Si solo pruebas tres cosas:** una arepa de huevo recién hecha, un pescado frito con arroz con coco y una cocada.

## Los fritos: el desayuno de la calle

Se venden temprano en la mañana y al caer la tarde. Pídelos recién salidos del caldero y con **suero costeño** o ají.

### 1. Arepa de huevo

Masa de maíz amarillo que se fríe, se abre, recibe un huevo crudo y vuelve al aceite. La buena tiene la corteza crujiente y el huevo en su punto. En Cartagena también oirás *empanada con huevo*.

:::imagen-horizontal
![Arepa de huevo partida con la yema a la vista](/img/blog/cartagena/arepa-de-huevo-por-dentro.webp "Por dentro: masa, clara y yema | Jdvillalobos · CC BY 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Arepa_de_huevo_por_dentro.jpg"}
:::

### 2. Carimañola

Masa de yuca cocida, alargada y rellena de carne o queso. Más suave por dentro que la arepa.

### 3. Empanada

De masa de maíz con achiote, rellena de carne o pollo guisado.

### 4. Papa rellena

Puré de papa con relleno de carne o pollo, rebozado y frito.

### 5. Arepa dulce de anís

Pequeña, ligeramente dulce y perfumada con anís. Va muy bien con queso costeño.

:::imagen-horizontal
![Canasta con carimañolas, empanadas y arepas de huevo](/img/blog/cartagena/carimanolas-empanadas-arepas-de-huevo.webp "Carimañolas, empanadas y arepa de huevo | Jdvillalobos · CC BY 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Carima%C3%B1olas_empanadas_arepas_de_huevo.jpg"}
:::

## Los platos fuertes

### 6. Posta negra cartagenera

Carne de res cocida a fuego lento hasta quedar oscura y tierna, con un punto dulce de panela y especias. Se acompaña con arroz con coco. Es el plato de las ocasiones especiales en muchas casas.

### 7. Pescado frito con arroz con coco

El almuerzo de playa: mojarra o pargo entero, patacones y ensalada. El arroz viene **blanco** o **negro**; este último se hace con el *titoté*, el coco caramelizado que le da color y dulzor.

:::imagen-horizontal
![Mojarra frita con arroz con coco, patacones y ensalada](/img/blog/cartagena/typical-cartagena-food.webp "Mojarra frita, el almuerzo de playa | Luz Adriana Villa · CC BY 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Typical_Cartagena_Food.jpg"}
:::

### 8. Patacones

Plátano verde frito, aplastado y vuelto a freír. Con suero, queso o guiso dejan de ser acompañamiento.

### 9. Mote de queso

Sopa espesa de ñame y queso costeño, muy querida en las sabanas del Caribe colombiano y presente en las mesas de Cartagena.

### 10. Cóctel de camarón

Camarones frescos preparados al momento con su salsa y galletas de sal. Cómelo solo donde veas hielo, buena rotación y limpieza.

## Los dulces

### 11. Cocadas, alegrías y enyucado

Las **cocadas** son de coco, con versiones de panela, guayaba o maracuyá. Las **alegrías** llevan maíz inflado, panela, coco y anís, y están muy ligadas a las mujeres de Palenque. El **enyucado** es una torta horneada de yuca, coco y anís. También verás **caballitos**, de papaya verde.

El lugar clásico para comprarlos es el Portal de los Dulces, en la [Plaza de los Coches](/lugares/plaza-de-los-coches-cartagena-de-indias).

:::imagen-vertical
![Caballitos de papaya y cocadas en un recipiente](/img/blog/cartagena/caballito-y-cocada.webp "Caballitos y cocadas, dulces tradicionales de Bolívar | Libardomm · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Caballito-y-Cocada.jpg"}
:::

## Para beber

### 12. Jugo de corozo

Se hace hirviendo el fruto rojo de una palma de la región. Es ácido, refrescante y difícil de encontrar lejos del Caribe. Otras opciones: limonada de coco, jugo de níspero o de zapote y agua de coco.

## ¿Cuándo se come cada cosa?

<!-- ancho: 28 72 -->

| Momento | Qué pedir |
|---|---|
| Desayuno | Arepa de huevo, carimañola o arepa de anís, con café |
| Media mañana | Fruta fresca o cóctel de camarón |
| Almuerzo | Pescado frito, posta negra o mote de queso |
| Tarde | Cocada o enyucado con jugo de corozo |
| Noche | Fritos en una plaza |

:::imagen-horizontal
![Mujeres con frutas y puestos de colores en una calle del centro](/img/blog/cartagena/street-side-food-vendors-and-their-carts-cartagena-colombia.webp "Venta de frutas en el centro de Cartagena | Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Street_side_food_vendors_and_their_carts,_Cartagena_Colombia_(23884056873).jpg"}
:::

## Dónde buscar

- **Plazas:** la prensa local destaca los fritos en las plazas de [San Diego](/lugares/plaza-de-san-diego-cartagena-de-indias), Fernández de Madrid, de los Estudiantes y de la [Trinidad](/lugares/plaza-de-la-trinidad-cartagena-de-indias).
- **La Boquilla:** pescado frente al mar. Mira la [guía de playas](/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir).
- **Mercado de Bazurto:** el más auténtico y también el más caótico. Ve de día, con alguien que lo conozca y sin objetos de valor a la vista.

## Cómo comer bien y sin sustos

1. Elige el puesto con fila: la rotación es la mejor garantía.
2. Prefiere lo que se fríe o se cocina frente a ti.
3. En la playa, pide ver la carta con precios antes de ordenar.
4. Revisa si la propina ya viene en la cuenta: es **voluntaria** y puedes cambiarla o rechazarla.
5. Si tienes alergia a mariscos, huevo o coco, avisa y pregunta por el aceite: suele usarse el mismo para todo.

#### Fuentes consultadas

- [El Universal: diez platos típicos](<https://www.eluniversal.com.co/cartagena/2026/05/27/gastronomia-de-cartagena-10-platos-tipicos-que-no-puedes-dejar-de-probar/>)
- [El Universal: cinco fritos cartageneros](<https://www.eluniversal.com.co/turismo/2025/01/27/5-fritos-cartageneros-exquisita-tradicion-que-deleita-a-locales-y-turistas/>)

---

*Portada: [Arepas de huevo](<https://commons.wikimedia.org/wiki/File:Arepas_de_huevo.jpg>), Jdvillalobos, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY 2.0](https://creativecommons.org/licenses/by/2.0), [CC BY 3.0](https://creativecommons.org/licenses/by/3.0), [CC BY-SA 2.0](https://creativecommons.org/licenses/by-sa/2.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>La cocina cartagenera junta maíz indígena, técnicas africanas, guisos españoles y lo que dan el mar y las ciénagas. No hace falta un restaurante caro para probarla: buena parte se come de pie, en una esquina, con una servilleta en la mano.</p>
<p><strong>Si solo pruebas tres cosas:</strong> una arepa de huevo recién hecha, un pescado frito con arroz con coco y una cocada.</p>
<h2 id="los-fritos-el-desayuno-de-la-calle">Los fritos: el desayuno de la calle</h2>
<p>Se venden temprano en la mañana y al caer la tarde. Pídelos recién salidos del caldero y con <strong>suero costeño</strong> o ají.</p>
<h3 id="arepa-de-huevo">1. Arepa de huevo</h3>
<p>Masa de maíz amarillo que se fríe, se abre, recibe un huevo crudo y vuelve al aceite. La buena tiene la corteza crujiente y el huevo en su punto. En Cartagena también oirás <em>empanada con huevo</em>.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/arepa-de-huevo-por-dentro.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Por dentro: masa, clara y yema · Foto: Jdvillalobos · CC BY 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/arepa-de-huevo-por-dentro.webp" alt="Arepa de huevo partida con la yema a la vista" loading="lazy" decoding="async" /></a><figcaption>Por dentro: masa, clara y yema <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Arepa_de_huevo_por_dentro.jpg" target="_blank" rel="noopener nofollow">Foto: Jdvillalobos · CC BY 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="carimanola">2. Carimañola</h3>
<p>Masa de yuca cocida, alargada y rellena de carne o queso. Más suave por dentro que la arepa.</p>
<h3 id="empanada">3. Empanada</h3>
<p>De masa de maíz con achiote, rellena de carne o pollo guisado.</p>
<h3 id="papa-rellena">4. Papa rellena</h3>
<p>Puré de papa con relleno de carne o pollo, rebozado y frito.</p>
<h3 id="arepa-dulce-de-anis">5. Arepa dulce de anís</h3>
<p>Pequeña, ligeramente dulce y perfumada con anís. Va muy bien con queso costeño.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/carimanolas-empanadas-arepas-de-huevo.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Carimañolas, empanadas y arepa de huevo · Foto: Jdvillalobos · CC BY 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/carimanolas-empanadas-arepas-de-huevo.webp" alt="Canasta con carimañolas, empanadas y arepas de huevo" loading="lazy" decoding="async" /></a><figcaption>Carimañolas, empanadas y arepa de huevo <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Carima%C3%B1olas_empanadas_arepas_de_huevo.jpg" target="_blank" rel="noopener nofollow">Foto: Jdvillalobos · CC BY 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="los-platos-fuertes">Los platos fuertes</h2>
<h3 id="posta-negra-cartagenera">6. Posta negra cartagenera</h3>
<p>Carne de res cocida a fuego lento hasta quedar oscura y tierna, con un punto dulce de panela y especias. Se acompaña con arroz con coco. Es el plato de las ocasiones especiales en muchas casas.</p>
<h3 id="pescado-frito-con-arroz-con-coco">7. Pescado frito con arroz con coco</h3>
<p>El almuerzo de playa: mojarra o pargo entero, patacones y ensalada. El arroz viene <strong>blanco</strong> o <strong>negro</strong>; este último se hace con el <em>titoté</em>, el coco caramelizado que le da color y dulzor.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/typical-cartagena-food.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Mojarra frita, el almuerzo de playa · Foto: Luz Adriana Villa · CC BY 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/typical-cartagena-food.webp" alt="Mojarra frita con arroz con coco, patacones y ensalada" loading="lazy" decoding="async" /></a><figcaption>Mojarra frita, el almuerzo de playa <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Typical_Cartagena_Food.jpg" target="_blank" rel="noopener nofollow">Foto: Luz Adriana Villa · CC BY 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="patacones">8. Patacones</h3>
<p>Plátano verde frito, aplastado y vuelto a freír. Con suero, queso o guiso dejan de ser acompañamiento.</p>
<h3 id="mote-de-queso">9. Mote de queso</h3>
<p>Sopa espesa de ñame y queso costeño, muy querida en las sabanas del Caribe colombiano y presente en las mesas de Cartagena.</p>
<h3 id="coctel-de-camaron">10. Cóctel de camarón</h3>
<p>Camarones frescos preparados al momento con su salsa y galletas de sal. Cómelo solo donde veas hielo, buena rotación y limpieza.</p>
<h2 id="los-dulces">Los dulces</h2>
<h3 id="cocadas-alegrias-y-enyucado">11. Cocadas, alegrías y enyucado</h3>
<p>Las <strong>cocadas</strong> son de coco, con versiones de panela, guayaba o maracuyá. Las <strong>alegrías</strong> llevan maíz inflado, panela, coco y anís, y están muy ligadas a las mujeres de Palenque. El <strong>enyucado</strong> es una torta horneada de yuca, coco y anís. También verás <strong>caballitos</strong>, de papaya verde.</p>
<p>El lugar clásico para comprarlos es el Portal de los Dulces, en la <a href="/lugares/plaza-de-los-coches-cartagena-de-indias">Plaza de los Coches</a>.</p>
<div class="blog-media blog-media--vertical">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/caballito-y-cocada.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Caballitos y cocadas, dulces tradicionales de Bolívar · Foto: Libardomm · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/caballito-y-cocada.webp" alt="Caballitos de papaya y cocadas en un recipiente" loading="lazy" decoding="async" /></a><figcaption>Caballitos y cocadas, dulces tradicionales de Bolívar <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Caballito-y-Cocada.jpg" target="_blank" rel="noopener nofollow">Foto: Libardomm · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="para-beber">Para beber</h2>
<h3 id="jugo-de-corozo">12. Jugo de corozo</h3>
<p>Se hace hirviendo el fruto rojo de una palma de la región. Es ácido, refrescante y difícil de encontrar lejos del Caribe. Otras opciones: limonada de coco, jugo de níspero o de zapote y agua de coco.</p>
<h2 id="cuando-se-come-cada-cosa">¿Cuándo se come cada cosa?</h2>
<!-- ancho: 28 72 -->
<table>
<col style="width:28%" />
<col style="width:72%" />
<col style="width:0%" />
<thead>
<tr>
<th>Momento</th>
<th>Qué pedir</th>
</tr>
</thead>
<tbody>
<tr>
<td>Desayuno</td>
<td>Arepa de huevo, carimañola o arepa de anís, con café</td>
</tr>
<tr>
<td>Media mañana</td>
<td>Fruta fresca o cóctel de camarón</td>
</tr>
<tr>
<td>Almuerzo</td>
<td>Pescado frito, posta negra o mote de queso</td>
</tr>
<tr>
<td>Tarde</td>
<td>Cocada o enyucado con jugo de corozo</td>
</tr>
<tr>
<td>Noche</td>
<td>Fritos en una plaza</td>
</tr>
</tbody>
</table>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/street-side-food-vendors-and-their-carts-cartagena-colombia.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Venta de frutas en el centro de Cartagena · Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons"><img src="/img/blog/cartagena/street-side-food-vendors-and-their-carts-cartagena-colombia.webp" alt="Mujeres con frutas y puestos de colores en una calle del centro" loading="lazy" decoding="async" /></a><figcaption>Venta de frutas en el centro de Cartagena <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Street_side_food_vendors_and_their_carts,_Cartagena_Colombia_(23884056873).jpg" target="_blank" rel="noopener nofollow">Foto: Joe Ross · CC BY-SA 2.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="donde-buscar">Dónde buscar</h2>
<ul>
<li><strong>Plazas:</strong> la prensa local destaca los fritos en las plazas de <a href="/lugares/plaza-de-san-diego-cartagena-de-indias">San Diego</a>, Fernández de Madrid, de los Estudiantes y de la <a href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">Trinidad</a>.</li>
<li><strong>La Boquilla:</strong> pescado frente al mar. Mira la <a href="/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir">guía de playas</a>.</li>
<li><strong>Mercado de Bazurto:</strong> el más auténtico y también el más caótico. Ve de día, con alguien que lo conozca y sin objetos de valor a la vista.</li>
</ul>
<h2 id="como-comer-bien-y-sin-sustos">Cómo comer bien y sin sustos</h2>
<ol>
<li>Elige el puesto con fila: la rotación es la mejor garantía.</li>
<li>Prefiere lo que se fríe o se cocina frente a ti.</li>
<li>En la playa, pide ver la carta con precios antes de ordenar.</li>
<li>Revisa si la propina ya viene en la cuenta: es <strong>voluntaria</strong> y puedes cambiarla o rechazarla.</li>
<li>Si tienes alergia a mariscos, huevo o coco, avisa y pregunta por el aceite: suele usarse el mismo para todo.</li>
</ol>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://www.eluniversal.com.co/cartagena/2026/05/27/gastronomia-de-cartagena-10-platos-tipicos-que-no-puedes-dejar-de-probar/">El Universal: diez platos típicos</a></li>
<li><a href="https://www.eluniversal.com.co/turismo/2025/01/27/5-fritos-cartageneros-exquisita-tradicion-que-deleita-a-locales-y-turistas/">El Universal: cinco fritos cartageneros</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Arepas_de_huevo.jpg">Arepas de huevo</a>, Jdvillalobos, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by/2.0">CC BY 2.0</a>, <a href="https://creativecommons.org/licenses/by/3.0">CC BY 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/2.0">CC BY-SA 2.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'La cocina cartagenera junta maíz indígena, técnicas africanas, guisos españoles y lo que dan el mar y las ciénagas. No hace falta un restaurante caro para probarla: buena parte se come de pie, en una esquina, con una servilleta en la mano.
Si solo pruebas tres cosas: una arepa de huevo recién hecha, un pescado frito con arroz con coco y una cocada.
Los fritos: el desayuno de la calle
Se venden temprano en la mañana y al caer la tarde. Pídelos recién salidos del caldero y con suero costeño o ají.
1. Arepa de huevo
Masa de maíz amarillo que se fríe, se abre, recibe un huevo crudo y vuelve al aceite. La buena tiene la corteza crujiente y el huevo en su punto. En Cartagena también oirás empanada con huevo.
Arepa de huevo partida con la yema a la vista
2. Carimañola
Masa de yuca cocida, alargada y rellena de carne o queso. Más suave por dentro que la arepa.
3. Empanada
De masa de maíz con achiote, rellena de carne o pollo guisado.
4. Papa rellena
Puré de papa con relleno de carne o pollo, rebozado y frito.
5. Arepa dulce de anís
Pequeña, ligeramente dulce y perfumada con anís. Va muy bien con queso costeño.
Canasta con carimañolas, empanadas y arepas de huevo
Los platos fuertes
6. Posta negra cartagenera
Carne de res cocida a fuego lento hasta quedar oscura y tierna, con un punto dulce de panela y especias. Se acompaña con arroz con coco. Es el plato de las ocasiones especiales en muchas casas.
7. Pescado frito con arroz con coco
El almuerzo de playa: mojarra o pargo entero, patacones y ensalada. El arroz viene blanco o negro; este último se hace con el titoté, el coco caramelizado que le da color y dulzor.
Mojarra frita con arroz con coco, patacones y ensalada
8. Patacones
Plátano verde frito, aplastado y vuelto a freír. Con suero, queso o guiso dejan de ser acompañamiento.
9. Mote de queso
Sopa espesa de ñame y queso costeño, muy querida en las sabanas del Caribe colombiano y presente en las mesas de Cartagena.
10. Cóctel de camarón
Camarones frescos preparados al momento con su salsa y galletas de sal. Cómelo solo donde veas hielo, buena rotación y limpieza.
Los dulces
11. Cocadas, alegrías y enyucado
Las cocadas son de coco, con versiones de panela, guayaba o maracuyá. Las alegrías llevan maíz inflado, panela, coco y anís, y están muy ligadas a las mujeres de Palenque. El enyucado es una torta horneada de yuca, coco y anís. También verás caballitos, de papaya verde.
El lugar clásico para comprarlos es el Portal de los Dulces, en la Plaza de los Coches.
Caballitos de papaya y cocadas en un recipiente
Para beber
12. Jugo de corozo
Se hace hirviendo el fruto rojo de una palma de la región. Es ácido, refrescante y difícil de encontrar lejos del Caribe. Otras opciones: limonada de coco, jugo de níspero o de zapote y agua de coco.
¿Cuándo se come cada cosa?
<!-- ancho: 28 72 -->
Momento Qué pedir Desayuno Arepa de huevo, carimañola o arepa de anís, con café Media mañana Fruta fresca o cóctel de camarón Almuerzo Pescado frito, posta negra o mote de queso Tarde Cocada o enyucado con jugo de corozo Noche Fritos en una plaza 
Mujeres con frutas y puestos de colores en una calle del centro
Dónde buscar
Plazas: la prensa local destaca los fritos en las plazas de San Diego, Fernández de Madrid, de los Estudiantes y de la Trinidad.
La Boquilla: pescado frente al mar. Mira la guía de playas.
Mercado de Bazurto: el más auténtico y también el más caótico. Ve de día, con alguien que lo conozca y sin objetos de valor a la vista.
Cómo comer bien y sin sustos
Elige el puesto con fila: la rotación es la mejor garantía.
Prefiere lo que se fríe o se cocina frente a ti.
En la playa, pide ver la carta con precios antes de ordenar.
Revisa si la propina ya viene en la cuenta: es voluntaria y puedes cambiarla o rechazarla.
Si tienes alergia a mariscos, huevo o coco, avisa y pregunta por el aceite: suele usarse el mismo para todo.
Fuentes consultadas
El Universal: diez platos típicos
El Universal: cinco fritos cartageneros
Portada: Arepas de huevo, Jdvillalobos, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY 2.0, CC BY 3.0, CC BY-SA 2.0, CC BY-SA 4.0.', 'Turismo Cartagena de Indias gastronomía comida típica fritos', '[{"id": "los-fritos-el-desayuno-de-la-calle", "text": "Los fritos: el desayuno de la calle", "level": 2}, {"id": "arepa-de-huevo", "text": "1. Arepa de huevo", "level": 3}, {"id": "carimanola", "text": "2. Carimañola", "level": 3}, {"id": "empanada", "text": "3. Empanada", "level": 3}, {"id": "papa-rellena", "text": "4. Papa rellena", "level": 3}, {"id": "arepa-dulce-de-anis", "text": "5. Arepa dulce de anís", "level": 3}, {"id": "los-platos-fuertes", "text": "Los platos fuertes", "level": 2}, {"id": "posta-negra-cartagenera", "text": "6. Posta negra cartagenera", "level": 3}, {"id": "pescado-frito-con-arroz-con-coco", "text": "7. Pescado frito con arroz con coco", "level": 3}, {"id": "patacones", "text": "8. Patacones", "level": 3}, {"id": "mote-de-queso", "text": "9. Mote de queso", "level": 3}, {"id": "coctel-de-camaron", "text": "10. Cóctel de camarón", "level": 3}, {"id": "los-dulces", "text": "Los dulces", "level": 2}, {"id": "cocadas-alegrias-y-enyucado", "text": "11. Cocadas, alegrías y enyucado", "level": 3}, {"id": "para-beber", "text": "Para beber", "level": 2}, {"id": "jugo-de-corozo", "text": "12. Jugo de corozo", "level": 3}, {"id": "cuando-se-come-cada-cosa", "text": "¿Cuándo se come cada cosa?", "level": 2}, {"id": "donde-buscar", "text": "Dónde buscar", "level": 2}, {"id": "como-comer-bien-y-sin-sustos", "text": "Cómo comer bien y sin sustos", "level": 2}]'::jsonb, 757, 4, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-41f1-711f-aca2-a85d6652d61c', 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md', 'mejor-epoca-para-viajar-a-cartagena', '2678fcb8698bdede9a512f88ec1aa04bf31e84efdb9c446b78b9f47b63b86566', 'Mejor época para ir a Cartagena: clima y eventos de 2027', 'Lluvia y temperatura mes a mes, temporadas más llenas y fechas del Festival de Música, el Hay Festival y el FICCI de 2027 para planear tu viaje.', '2026-12-15', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/tourists-sunset-santo-domingo-bastion-ctg-11-2019-9782-portada.webp', '/img/blog/cartagena/tourists-sunset-santo-domingo-bastion-ctg-11-2019-9782-mini.webp', 'Personas sentadas en la muralla frente al atardecer, junto a una garita', 't', 'En Cartagena hace calor siempre. La temperatura casi no cambia entre enero y octubre; lo que cambia es la lluvia, la brisa y la cantidad de gente. Por eso, la mejor época depende de qué te importa más.

**En resumen:**

- **Menos lluvia:** de enero a marzo.
- **Buen clima con menos gente:** la segunda mitad de enero y febrero, fuera de festivos y grandes eventos.
- **Más tranquilo, con lluvias:** mayo y junio, o septiembre.
- **El mes más lluvioso:** octubre.

## El clima mes a mes

Promedios de 1991 a 2020 publicados por Climates to Travel:

| Mes | Mín. – máx. | Lluvia | Días de lluvia |
|---|---|---|---|
| Enero | 24 – 31 °C | 4 mm | 1 |
| Febrero | 24 – 31 °C | 1 mm | 0 |
| Marzo | 25 – 31 °C | 2 mm | 1 |
| Abril | 26 – 32 °C | 25 mm | 3 |
| Mayo | 26 – 32 °C | 115 mm | 10 |
| Junio | 26 – 32 °C | 100 mm | 12 |
| Julio | 26 – 32 °C | 110 mm | 10 |
| Agosto | 26 – 32 °C | 125 mm | 13 |
| Septiembre | 26 – 32 °C | 135 mm | 14 |
| Octubre | 26 – 32 °C | 230 mm | 16 |
| Noviembre | 25 – 31 °C | 140 mm | 11 |
| Diciembre | 25 – 32 °C | 35 mm | 3 |

El mar se mantiene entre 27 y 29 °C, así que bañarse es agradable todo el año.

### Cómo leer la tabla

Un mes lluvioso no significa días enteros grises: muchas veces es un aguacero fuerte y corto. El problema es que algunas calles se inundan y los paseos en lancha pueden aplazarse. En la temporada seca, la brisa refresca pero también levanta oleaje.

:::imagen-horizontal
![Dos personas en silueta sentadas sobre la muralla al atardecer](/img/blog/cartagena/atardecer-ctg-11-2019-9832.webp "El cierre del día en el baluarte de Santiago | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Atardecer_CTG_11_2019_9832.jpg"}
:::

## Cuándo hay más gente

<!-- ancho: 34 66 -->

| Temporada | Qué esperar |
|---|---|
| Fin de año y primeros días de enero | Ocupación y precios altos; reserva con meses |
| Semana Santa (21 al 28 de marzo de 2027) | Playas llenas y posibles restricciones de acceso |
| Mitad de año, junio y julio | Vacaciones escolares y clima variable |
| Semana de receso, en octubre | Muchas familias colombianas, pese a la lluvia |
| Puentes festivos | Aumento corto y fuerte; evita viajar al islario |

## Eventos de 2027 con fecha

Fechas tomadas de los sitios de cada festival. Revisa su programación antes de comprar tiquetes.

<!-- ancho: 40 60 -->

| Evento | Fecha |
|---|---|
| [Cartagena Festival de Música](https://cartagenamusicfestival.com) | 9 al 17 de enero |
| [Hay Festival Cartagena](https://www.hayfestival.com/cartagena/inicio) | 28 al 31 de enero |
| [FICCI, festival de cine](https://ficcifestival.com) | 6 al 11 de abril |
| Fiestas de Independencia | Alrededor del 11 de noviembre |

### Festival de Música

Música clásica en escenarios patrimoniales de la ciudad. Si te gusta, es la ocasión de escuchar un concierto en lugares como el [Teatro Adolfo Mejía](/lugares/teatro-adolfo-mejia-cartagena-de-indias).

:::imagen-vertical
![Interior del teatro con palcos, silletería roja y fresco en el techo](/img/blog/cartagena/teatro-adolfo-mejia-cartagena-interior-con-el-fresco-del-tec.webp "Interior del Teatro Adolfo Mejía | Diego F. Parra · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Teatro_Adolfo_Mejia,_Cartagena,_interior_con_el_fresco_del_techo.jpg"}
:::

### Hay Festival

Literatura, periodismo y conversaciones. La edición de 2027 anuncia 135 eventos y más de 180 participantes de 26 países. Además, su programa comunitario lleva actividades gratuitas a barrios y municipios de Bolívar.

### FICCI

El Festival Internacional de Cine de Cartagena de Indias llega a su edición 66. Cae después de Semana Santa, cuando baja el flujo de vacaciones y todavía llueve poco.

### Fiestas de Independencia

Son la celebración más propia de los cartageneros: cabildos, desfiles, música y disfraces alrededor del 11 de noviembre de 1811. Su historia está en la [guía de Getsemaní](/blog/2026/12/8/getsemani-cartagena-historia-y-que-ver).

## Elige según tu plan

- **Playa e islas:** enero a abril, entre semana y fuera de Semana Santa.
- **Cultura:** enero, que reúne música y literatura.
- **Fiesta popular:** la primera mitad de noviembre, con paraguas.
- **Presupuesto corto:** mayo, la primera mitad de junio o septiembre, comparando precios y con planes bajo techo de respaldo.
- **Fotografía:** la luz es mejor antes de las 9 a. m. y después de las 4:30 p. m., en cualquier mes.

## Qué empacar

- [ ] Ropa ligera de algodón o lino
- [ ] Sombrero, gafas y camiseta con protección UV
- [ ] Zapatos con buena suela para adoquines y murallas
- [ ] Impermeable liviano entre mayo y noviembre
- [ ] Botella reutilizable
- [ ] Repelente, sobre todo si vas al manglar
- [ ] Bolsa seca para el celular en las lanchas

Cuando tengas las fechas, decide la parte de mar con la [comparación de playas e islas](/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir).

#### Fuentes consultadas

- [Climates to Travel: clima de Cartagena](<https://climatestotravel.com/climate/colombia/cartagena>)

---

*Portada: [Tourists sunset Santo Domingo bastion CTG 11 2019 9782](<https://commons.wikimedia.org/wiki/File:Tourists_sunset_Santo_Domingo_bastion_CTG_11_2019_9782.jpg>), Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>En Cartagena hace calor siempre. La temperatura casi no cambia entre enero y octubre; lo que cambia es la lluvia, la brisa y la cantidad de gente. Por eso, la mejor época depende de qué te importa más.</p>
<p><strong>En resumen:</strong></p>
<ul>
<li><strong>Menos lluvia:</strong> de enero a marzo.</li>
<li><strong>Buen clima con menos gente:</strong> la segunda mitad de enero y febrero, fuera de festivos y grandes eventos.</li>
<li><strong>Más tranquilo, con lluvias:</strong> mayo y junio, o septiembre.</li>
<li><strong>El mes más lluvioso:</strong> octubre.</li>
</ul>
<h2 id="el-clima-mes-a-mes">El clima mes a mes</h2>
<p>Promedios de 1991 a 2020 publicados por Climates to Travel:</p>
<table>
<thead>
<tr>
<th>Mes</th>
<th>Mín. – máx.</th>
<th>Lluvia</th>
<th>Días de lluvia</th>
</tr>
</thead>
<tbody>
<tr>
<td>Enero</td>
<td>24 – 31 °C</td>
<td>4 mm</td>
<td>1</td>
</tr>
<tr>
<td>Febrero</td>
<td>24 – 31 °C</td>
<td>1 mm</td>
<td>0</td>
</tr>
<tr>
<td>Marzo</td>
<td>25 – 31 °C</td>
<td>2 mm</td>
<td>1</td>
</tr>
<tr>
<td>Abril</td>
<td>26 – 32 °C</td>
<td>25 mm</td>
<td>3</td>
</tr>
<tr>
<td>Mayo</td>
<td>26 – 32 °C</td>
<td>115 mm</td>
<td>10</td>
</tr>
<tr>
<td>Junio</td>
<td>26 – 32 °C</td>
<td>100 mm</td>
<td>12</td>
</tr>
<tr>
<td>Julio</td>
<td>26 – 32 °C</td>
<td>110 mm</td>
<td>10</td>
</tr>
<tr>
<td>Agosto</td>
<td>26 – 32 °C</td>
<td>125 mm</td>
<td>13</td>
</tr>
<tr>
<td>Septiembre</td>
<td>26 – 32 °C</td>
<td>135 mm</td>
<td>14</td>
</tr>
<tr>
<td>Octubre</td>
<td>26 – 32 °C</td>
<td>230 mm</td>
<td>16</td>
</tr>
<tr>
<td>Noviembre</td>
<td>25 – 31 °C</td>
<td>140 mm</td>
<td>11</td>
</tr>
<tr>
<td>Diciembre</td>
<td>25 – 32 °C</td>
<td>35 mm</td>
<td>3</td>
</tr>
</tbody>
</table>
<p>El mar se mantiene entre 27 y 29 °C, así que bañarse es agradable todo el año.</p>
<h3 id="como-leer-la-tabla">Cómo leer la tabla</h3>
<p>Un mes lluvioso no significa días enteros grises: muchas veces es un aguacero fuerte y corto. El problema es que algunas calles se inundan y los paseos en lancha pueden aplazarse. En la temporada seca, la brisa refresca pero también levanta oleaje.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/atardecer-ctg-11-2019-9832.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El cierre del día en el baluarte de Santiago · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/atardecer-ctg-11-2019-9832.webp" alt="Dos personas en silueta sentadas sobre la muralla al atardecer" loading="lazy" decoding="async" /></a><figcaption>El cierre del día en el baluarte de Santiago <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Atardecer_CTG_11_2019_9832.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="cuando-hay-mas-gente">Cuándo hay más gente</h2>
<!-- ancho: 34 66 -->
<table>
<col style="width:34%" />
<col style="width:66%" />
<col style="width:0%" />
<thead>
<tr>
<th>Temporada</th>
<th>Qué esperar</th>
</tr>
</thead>
<tbody>
<tr>
<td>Fin de año y primeros días de enero</td>
<td>Ocupación y precios altos; reserva con meses</td>
</tr>
<tr>
<td>Semana Santa (21 al 28 de marzo de 2027)</td>
<td>Playas llenas y posibles restricciones de acceso</td>
</tr>
<tr>
<td>Mitad de año, junio y julio</td>
<td>Vacaciones escolares y clima variable</td>
</tr>
<tr>
<td>Semana de receso, en octubre</td>
<td>Muchas familias colombianas, pese a la lluvia</td>
</tr>
<tr>
<td>Puentes festivos</td>
<td>Aumento corto y fuerte; evita viajar al islario</td>
</tr>
</tbody>
</table>
<h2 id="eventos-de-2027-con-fecha">Eventos de 2027 con fecha</h2>
<p>Fechas tomadas de los sitios de cada festival. Revisa su programación antes de comprar tiquetes.</p>
<!-- ancho: 40 60 -->
<table>
<col style="width:40%" />
<col style="width:60%" />
<col style="width:0%" />
<thead>
<tr>
<th>Evento</th>
<th>Fecha</th>
</tr>
</thead>
<tbody>
<tr>
<td><a href="https://cartagenamusicfestival.com">Cartagena Festival de Música</a></td>
<td>9 al 17 de enero</td>
</tr>
<tr>
<td><a href="https://www.hayfestival.com/cartagena/inicio">Hay Festival Cartagena</a></td>
<td>28 al 31 de enero</td>
</tr>
<tr>
<td><a href="https://ficcifestival.com">FICCI, festival de cine</a></td>
<td>6 al 11 de abril</td>
</tr>
<tr>
<td>Fiestas de Independencia</td>
<td>Alrededor del 11 de noviembre</td>
</tr>
</tbody>
</table>
<h3 id="festival-de-musica">Festival de Música</h3>
<p>Música clásica en escenarios patrimoniales de la ciudad. Si te gusta, es la ocasión de escuchar un concierto en lugares como el <a href="/lugares/teatro-adolfo-mejia-cartagena-de-indias">Teatro Adolfo Mejía</a>.</p>
<div class="blog-media blog-media--vertical">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/teatro-adolfo-mejia-cartagena-interior-con-el-fresco-del-tec.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Interior del Teatro Adolfo Mejía · Foto: Diego F. Parra · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/teatro-adolfo-mejia-cartagena-interior-con-el-fresco-del-tec.webp" alt="Interior del teatro con palcos, silletería roja y fresco en el techo" loading="lazy" decoding="async" /></a><figcaption>Interior del Teatro Adolfo Mejía <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Teatro_Adolfo_Mejia,_Cartagena,_interior_con_el_fresco_del_techo.jpg" target="_blank" rel="noopener nofollow">Foto: Diego F. Parra · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h3 id="hay-festival">Hay Festival</h3>
<p>Literatura, periodismo y conversaciones. La edición de 2027 anuncia 135 eventos y más de 180 participantes de 26 países. Además, su programa comunitario lleva actividades gratuitas a barrios y municipios de Bolívar.</p>
<h3 id="ficci">FICCI</h3>
<p>El Festival Internacional de Cine de Cartagena de Indias llega a su edición 66. Cae después de Semana Santa, cuando baja el flujo de vacaciones y todavía llueve poco.</p>
<h3 id="fiestas-de-independencia">Fiestas de Independencia</h3>
<p>Son la celebración más propia de los cartageneros: cabildos, desfiles, música y disfraces alrededor del 11 de noviembre de 1811. Su historia está en la <a href="/blog/2026/12/8/getsemani-cartagena-historia-y-que-ver">guía de Getsemaní</a>.</p>
<h2 id="elige-segun-tu-plan">Elige según tu plan</h2>
<ul>
<li><strong>Playa e islas:</strong> enero a abril, entre semana y fuera de Semana Santa.</li>
<li><strong>Cultura:</strong> enero, que reúne música y literatura.</li>
<li><strong>Fiesta popular:</strong> la primera mitad de noviembre, con paraguas.</li>
<li><strong>Presupuesto corto:</strong> mayo, la primera mitad de junio o septiembre, comparando precios y con planes bajo techo de respaldo.</li>
<li><strong>Fotografía:</strong> la luz es mejor antes de las 9 a. m. y después de las 4:30 p. m., en cualquier mes.</li>
</ul>
<h2 id="que-empacar">Qué empacar</h2>
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Ropa ligera de algodón o lino</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Sombrero, gafas y camiseta con protección UV</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Zapatos con buena suela para adoquines y murallas</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Impermeable liviano entre mayo y noviembre</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Botella reutilizable</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Repelente, sobre todo si vas al manglar</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Bolsa seca para el celular en las lanchas</li>
</ul>
<p>Cuando tengas las fechas, decide la parte de mar con la <a href="/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir">comparación de playas e islas</a>.</p>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://climatestotravel.com/climate/colombia/cartagena">Climates to Travel: clima de Cartagena</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:Tourists_sunset_Santo_Domingo_bastion_CTG_11_2019_9782.jpg">Tourists sunset Santo Domingo bastion CTG 11 2019 9782</a>, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'En Cartagena hace calor siempre. La temperatura casi no cambia entre enero y octubre; lo que cambia es la lluvia, la brisa y la cantidad de gente. Por eso, la mejor época depende de qué te importa más.
En resumen:
Menos lluvia: de enero a marzo.
Buen clima con menos gente: la segunda mitad de enero y febrero, fuera de festivos y grandes eventos.
Más tranquilo, con lluvias: mayo y junio, o septiembre.
El mes más lluvioso: octubre.
El clima mes a mes
Promedios de 1991 a 2020 publicados por Climates to Travel:
Mes Mín. – máx. Lluvia Días de lluvia Enero 24 – 31 °C 4 mm 1 Febrero 24 – 31 °C 1 mm 0 Marzo 25 – 31 °C 2 mm 1 Abril 26 – 32 °C 25 mm 3 Mayo 26 – 32 °C 115 mm 10 Junio 26 – 32 °C 100 mm 12 Julio 26 – 32 °C 110 mm 10 Agosto 26 – 32 °C 125 mm 13 Septiembre 26 – 32 °C 135 mm 14 Octubre 26 – 32 °C 230 mm 16 Noviembre 25 – 31 °C 140 mm 11 Diciembre 25 – 32 °C 35 mm 3 El mar se mantiene entre 27 y 29 °C, así que bañarse es agradable todo el año.
Cómo leer la tabla
Un mes lluvioso no significa días enteros grises: muchas veces es un aguacero fuerte y corto. El problema es que algunas calles se inundan y los paseos en lancha pueden aplazarse. En la temporada seca, la brisa refresca pero también levanta oleaje.
Dos personas en silueta sentadas sobre la muralla al atardecer
Cuándo hay más gente
<!-- ancho: 34 66 -->
Temporada Qué esperar Fin de año y primeros días de enero Ocupación y precios altos; reserva con meses Semana Santa (21 al 28 de marzo de 2027) Playas llenas y posibles restricciones de acceso Mitad de año, junio y julio Vacaciones escolares y clima variable Semana de receso, en octubre Muchas familias colombianas, pese a la lluvia Puentes festivos Aumento corto y fuerte; evita viajar al islario Eventos de 2027 con fecha
Fechas tomadas de los sitios de cada festival. Revisa su programación antes de comprar tiquetes.
<!-- ancho: 40 60 -->
Evento Fecha Cartagena Festival de Música 9 al 17 de enero Hay Festival Cartagena 28 al 31 de enero FICCI, festival de cine 6 al 11 de abril Fiestas de Independencia Alrededor del 11 de noviembre Festival de Música
Música clásica en escenarios patrimoniales de la ciudad. Si te gusta, es la ocasión de escuchar un concierto en lugares como el Teatro Adolfo Mejía.
Interior del teatro con palcos, silletería roja y fresco en el techo
Hay Festival
Literatura, periodismo y conversaciones. La edición de 2027 anuncia 135 eventos y más de 180 participantes de 26 países. Además, su programa comunitario lleva actividades gratuitas a barrios y municipios de Bolívar.
FICCI
El Festival Internacional de Cine de Cartagena de Indias llega a su edición 66. Cae después de Semana Santa, cuando baja el flujo de vacaciones y todavía llueve poco.
Fiestas de Independencia
Son la celebración más propia de los cartageneros: cabildos, desfiles, música y disfraces alrededor del 11 de noviembre de 1811. Su historia está en la guía de Getsemaní.
Elige según tu plan
Playa e islas: enero a abril, entre semana y fuera de Semana Santa.
Cultura: enero, que reúne música y literatura.
Fiesta popular: la primera mitad de noviembre, con paraguas.
Presupuesto corto: mayo, la primera mitad de junio o septiembre, comparando precios y con planes bajo techo de respaldo.
Fotografía: la luz es mejor antes de las 9 a. m. y después de las 4:30 p. m., en cualquier mes.
Qué empacar
[ ] Ropa ligera de algodón o lino
[ ] Sombrero, gafas y camiseta con protección UV
[ ] Zapatos con buena suela para adoquines y murallas
[ ] Impermeable liviano entre mayo y noviembre
[ ] Botella reutilizable
[ ] Repelente, sobre todo si vas al manglar
[ ] Bolsa seca para el celular en las lanchas
Cuando tengas las fechas, decide la parte de mar con la comparación de playas e islas.
Fuentes consultadas
Climates to Travel: clima de Cartagena
Portada: Tourists sunset Santo Domingo bastion CTG 11 2019 9782, Mariordo, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY-SA 4.0.', 'Turismo Cartagena de Indias clima eventos planear el viaje', '[{"id": "el-clima-mes-a-mes", "text": "El clima mes a mes", "level": 2}, {"id": "como-leer-la-tabla", "text": "Cómo leer la tabla", "level": 3}, {"id": "cuando-hay-mas-gente", "text": "Cuándo hay más gente", "level": 2}, {"id": "eventos-de-2027-con-fecha", "text": "Eventos de 2027 con fecha", "level": 2}, {"id": "festival-de-musica", "text": "Festival de Música", "level": 3}, {"id": "hay-festival", "text": "Hay Festival", "level": 3}, {"id": "ficci", "text": "FICCI", "level": 3}, {"id": "fiestas-de-independencia", "text": "Fiestas de Independencia", "level": 3}, {"id": "elige-segun-tu-plan", "text": "Elige según tu plan", "level": 2}, {"id": "que-empacar", "text": "Qué empacar", "level": 2}]'::jsonb, 704, 4, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-5886-7164-92ae-0030cb82eb48', 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md', 'san-basilio-de-palenque-desde-cartagena', '3bcd4dd3cdd8b5433c09d83511c3488ad2cd52776cab119a3bb5f6da3a7b4c99', 'San Basilio de Palenque desde Cartagena: guía respetuosa', 'Historia de Benkos Biohó, lengua palenquera, tambores y lumbalú: por qué Palenque es patrimonio de la humanidad y cómo visitarlo con respeto.', '2026-12-17', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/san-basilio-de-palenque-panoramio-1-portada.webp', '/img/blog/cartagena/san-basilio-de-palenque-panoramio-1-mini.webp', 'Estatua de Benkos Biohó con un brazo en alto y cadenas rotas contra el cielo azul', 't', 'A las palenqueras las ves en casi todas las fotos de Cartagena. Pocas personas saben de dónde vienen: de San Basilio de Palenque, un pueblo de Bolívar fundado por personas que escaparon de la esclavitud y que conservaron una lengua, una música y una forma de organizarse propias.

**En resumen:** es una visita de un día, mejor con un guía de la comunidad. No es un parque temático ni una sesión de fotos: es un pueblo donde vive gente.

## La historia: Benkos Biohó y los cimarrones

Se llamaba *cimarrones* a quienes huían de la esclavitud y *palenques* a los poblados fortificados que levantaban en el monte. El líder más recordado es **Benkos Biohó**, nacido en África Occidental, esclavizado en Cartagena y fugado hacia 1599 con un grupo de compañeros.

Los españoles no lograron someterlos y acabaron negociando. La paz se rompió en 1619, cuando Benkos fue capturado. Lo ejecutaron en Cartagena el 16 de marzo de 1621.

La resistencia siguió sin él. La Corona terminó por reconocer la libertad del palenque a comienzos del siglo XVIII; suele citarse el año **1713**. Por eso se le conoce como el primer pueblo libre de América.

> **Lo que se sabe y lo que se discute.** Las fuentes difieren en cuántas personas escaparon con Benkos, en los años de los acuerdos de paz y en si fundó el pueblo actual. La estatua de la plaza recoge la tradición; los historiadores siguen investigando.

## Por qué es patrimonio de la humanidad

En 2005, la Unesco proclamó el espacio cultural de Palenque de San Basilio como obra maestra del patrimonio oral e inmaterial, y en 2008 lo incorporó a su Lista Representativa. No se protege un edificio, sino una manera de vivir.

### La lengua palenquera

Según la Unesco, es la única lengua criolla de América que combina base léxica española con rasgos gramaticales de lenguas bantúes. Se habla en las casas y se enseña a los niños.

### Los tambores y el canto

La música acompaña nacimientos, celebraciones y duelos. Bullerengue, son palenquero y champeta suenan en el pueblo.

### El lumbalú

Es el ritual fúnebre: tambores y cantos reúnen a la comunidad y los días de duelo se extienden hasta el noveno. Si coincides con uno, no grabes ni te acerques sin invitación.

### Los kuagros

Son grupos de edad que se forman desde la infancia y crean lazos de solidaridad para toda la vida.

## Qué ver en el pueblo

- **La plaza y la estatua de Benkos**, con las cadenas rotas.
- **La iglesia** de San Basilio.
- **Las expresiones musicales**, si hay ensayo o muestra acordada.
- **La medicina tradicional y la cocina**, de la mano de quienes las practican.
- **Las huellas del boxeo**: de aquí es Antonio Cervantes, *Kid Pambelé*, campeón mundial en los años setenta.

:::imagen-horizontal
![Camino de tierra entre árboles frondosos](/img/blog/cartagena/san-basilio-de-palenque-panoramio-3.webp "Un camino en San Basilio de Palenque | kosmel bonfante · CC BY 3.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:San_basilio_de_palenque_-_panoramio_(3).jpg"}
:::

## Cómo llegar desde Cartagena

Está al suroriente de la ciudad, en la zona de Mahates. Las distancias publicadas van de unos 50 km en adelante, y los tiempos, de 55 minutos a dos horas según el transporte.

<!-- ancho: 30 70 -->

| Opción | Ten en cuenta |
|---|---|
| Tour con guía palenquero | Lo más completo: entiendes lo que ves y el ingreso queda en la comunidad |
| Bus desde la Terminal | Económico; confirma la ruta y, sobre todo, el último regreso |
| Bus al cruce y mototaxi | Más flexible; acuerda el precio y pide casco |
| Taxi o carro | Cómodo en grupo; pacta la espera por adelantado |

## La fiesta de los tambores

El Festival de Tambores y Expresiones Culturales se celebra tradicionalmente en **octubre**. Las fechas cambian: consulta los canales del festival y reserva con tiempo, porque hay poco alojamiento.

## Cómo visitar con respeto

1. **Contrata a alguien del pueblo.** Pregunta a la agencia quién guía y cuánto le pagan.
2. **Pide permiso para cada foto**, en especial de niños y mayores.
3. **Compra directo:** dulces, artesanías, almuerzo.
4. **No regales dulces ni monedas a los niños.** Si quieres apoyar, pregunta por proyectos comunitarios.
5. **Evita palabras como «exótico» o «primitivo».** Es una cultura viva y contemporánea.
6. **Aprende un saludo** en palenquero con tu guía.

## Las palenqueras en Cartagena

:::imagen-horizontal
![Dos palenqueras de espaldas con frutas sobre la cabeza, caminando por la muralla](/img/blog/cartagena/palenqueras-ctg-11-2019-2503.webp "Palenqueras en el baluarte de Santiago | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Palenqueras_CTG_11_2019_2503.jpg"}
:::

La venta de frutas y dulces es un oficio con el que generaciones de mujeres sostuvieron a sus familias. Cuando te cruces con ellas en la [ruta por el centro histórico](/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena), cómprales fruta. Es mejor recuerdo que una foto robada. En la [guía de comida](/blog/2026/12/12/que-comer-en-cartagena-platos-tipicos) están los dulces que debes probar.

## Preguntas frecuentes

### ¿Se puede ir y volver el mismo día?

Sí. Sal temprano y confirma el transporte de regreso antes de empezar el recorrido.

### ¿Es obligatorio ir con guía?

No, pero sin alguien de la comunidad te pierdes la mayor parte de lo que hace especial al lugar.

### ¿Es lo mismo que ver palenqueras en Cartagena?

No. En la ciudad ves un oficio; en el pueblo conoces la lengua, la música y la historia que hay detrás.

#### Fuentes consultadas

- [Radio Nacional de Colombia: San Basilio de Palenque](<https://radionacional.co/actualidad/san-basilio-de-palenque-simbolo-de-libertad-y-resistencia-en-america>)
- [Palenque de San Basilio, Wikipedia](<https://es.wikipedia.org/wiki/Palenque_de_San_Basilio>)
- [Benkos Biohó, Wikipedia](<https://en.wikipedia.org/wiki/Benkos_Bioh%C3%B3>)

---

*Portada: [San basilio de palenque - panoramio (1)](<https://commons.wikimedia.org/wiki/File:San_basilio_de_palenque_-_panoramio_(1).jpg>), kosmel bonfante, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY 3.0](https://creativecommons.org/licenses/by/3.0), [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>A las palenqueras las ves en casi todas las fotos de Cartagena. Pocas personas saben de dónde vienen: de San Basilio de Palenque, un pueblo de Bolívar fundado por personas que escaparon de la esclavitud y que conservaron una lengua, una música y una forma de organizarse propias.</p>
<p><strong>En resumen:</strong> es una visita de un día, mejor con un guía de la comunidad. No es un parque temático ni una sesión de fotos: es un pueblo donde vive gente.</p>
<h2 id="la-historia-benkos-bioho-y-los-cimarrones">La historia: Benkos Biohó y los cimarrones</h2>
<p>Se llamaba <em>cimarrones</em> a quienes huían de la esclavitud y <em>palenques</em> a los poblados fortificados que levantaban en el monte. El líder más recordado es <strong>Benkos Biohó</strong>, nacido en África Occidental, esclavizado en Cartagena y fugado hacia 1599 con un grupo de compañeros.</p>
<p>Los españoles no lograron someterlos y acabaron negociando. La paz se rompió en 1619, cuando Benkos fue capturado. Lo ejecutaron en Cartagena el 16 de marzo de 1621.</p>
<p>La resistencia siguió sin él. La Corona terminó por reconocer la libertad del palenque a comienzos del siglo XVIII; suele citarse el año <strong>1713</strong>. Por eso se le conoce como el primer pueblo libre de América.</p>
<blockquote>
<p><strong>Lo que se sabe y lo que se discute.</strong> Las fuentes difieren en cuántas personas escaparon con Benkos, en los años de los acuerdos de paz y en si fundó el pueblo actual. La estatua de la plaza recoge la tradición; los historiadores siguen investigando.</p>
</blockquote>
<h2 id="por-que-es-patrimonio-de-la-humanidad">Por qué es patrimonio de la humanidad</h2>
<p>En 2005, la Unesco proclamó el espacio cultural de Palenque de San Basilio como obra maestra del patrimonio oral e inmaterial, y en 2008 lo incorporó a su Lista Representativa. No se protege un edificio, sino una manera de vivir.</p>
<h3 id="la-lengua-palenquera">La lengua palenquera</h3>
<p>Según la Unesco, es la única lengua criolla de América que combina base léxica española con rasgos gramaticales de lenguas bantúes. Se habla en las casas y se enseña a los niños.</p>
<h3 id="los-tambores-y-el-canto">Los tambores y el canto</h3>
<p>La música acompaña nacimientos, celebraciones y duelos. Bullerengue, son palenquero y champeta suenan en el pueblo.</p>
<h3 id="el-lumbalu">El lumbalú</h3>
<p>Es el ritual fúnebre: tambores y cantos reúnen a la comunidad y los días de duelo se extienden hasta el noveno. Si coincides con uno, no grabes ni te acerques sin invitación.</p>
<h3 id="los-kuagros">Los kuagros</h3>
<p>Son grupos de edad que se forman desde la infancia y crean lazos de solidaridad para toda la vida.</p>
<h2 id="que-ver-en-el-pueblo">Qué ver en el pueblo</h2>
<ul>
<li><strong>La plaza y la estatua de Benkos</strong>, con las cadenas rotas.</li>
<li><strong>La iglesia</strong> de San Basilio.</li>
<li><strong>Las expresiones musicales</strong>, si hay ensayo o muestra acordada.</li>
<li><strong>La medicina tradicional y la cocina</strong>, de la mano de quienes las practican.</li>
<li><strong>Las huellas del boxeo</strong>: de aquí es Antonio Cervantes, <em>Kid Pambelé</em>, campeón mundial en los años setenta.</li>
</ul>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/san-basilio-de-palenque-panoramio-3.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Un camino en San Basilio de Palenque · Foto: kosmel bonfante · CC BY 3.0 · Wikimedia Commons"><img src="/img/blog/cartagena/san-basilio-de-palenque-panoramio-3.webp" alt="Camino de tierra entre árboles frondosos" loading="lazy" decoding="async" /></a><figcaption>Un camino en San Basilio de Palenque <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:San_basilio_de_palenque_-_panoramio_(3).jpg" target="_blank" rel="noopener nofollow">Foto: kosmel bonfante · CC BY 3.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="como-llegar-desde-cartagena">Cómo llegar desde Cartagena</h2>
<p>Está al suroriente de la ciudad, en la zona de Mahates. Las distancias publicadas van de unos 50 km en adelante, y los tiempos, de 55 minutos a dos horas según el transporte.</p>
<!-- ancho: 30 70 -->
<table>
<col style="width:30%" />
<col style="width:70%" />
<col style="width:0%" />
<thead>
<tr>
<th>Opción</th>
<th>Ten en cuenta</th>
</tr>
</thead>
<tbody>
<tr>
<td>Tour con guía palenquero</td>
<td>Lo más completo: entiendes lo que ves y el ingreso queda en la comunidad</td>
</tr>
<tr>
<td>Bus desde la Terminal</td>
<td>Económico; confirma la ruta y, sobre todo, el último regreso</td>
</tr>
<tr>
<td>Bus al cruce y mototaxi</td>
<td>Más flexible; acuerda el precio y pide casco</td>
</tr>
<tr>
<td>Taxi o carro</td>
<td>Cómodo en grupo; pacta la espera por adelantado</td>
</tr>
</tbody>
</table>
<h2 id="la-fiesta-de-los-tambores">La fiesta de los tambores</h2>
<p>El Festival de Tambores y Expresiones Culturales se celebra tradicionalmente en <strong>octubre</strong>. Las fechas cambian: consulta los canales del festival y reserva con tiempo, porque hay poco alojamiento.</p>
<h2 id="como-visitar-con-respeto">Cómo visitar con respeto</h2>
<ol>
<li><strong>Contrata a alguien del pueblo.</strong> Pregunta a la agencia quién guía y cuánto le pagan.</li>
<li><strong>Pide permiso para cada foto</strong>, en especial de niños y mayores.</li>
<li><strong>Compra directo:</strong> dulces, artesanías, almuerzo.</li>
<li><strong>No regales dulces ni monedas a los niños.</strong> Si quieres apoyar, pregunta por proyectos comunitarios.</li>
<li><strong>Evita palabras como «exótico» o «primitivo».</strong> Es una cultura viva y contemporánea.</li>
<li><strong>Aprende un saludo</strong> en palenquero con tu guía.</li>
</ol>
<h2 id="las-palenqueras-en-cartagena">Las palenqueras en Cartagena</h2>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/palenqueras-ctg-11-2019-2503.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="Palenqueras en el baluarte de Santiago · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/palenqueras-ctg-11-2019-2503.webp" alt="Dos palenqueras de espaldas con frutas sobre la cabeza, caminando por la muralla" loading="lazy" decoding="async" /></a><figcaption>Palenqueras en el baluarte de Santiago <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Palenqueras_CTG_11_2019_2503.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p>La venta de frutas y dulces es un oficio con el que generaciones de mujeres sostuvieron a sus familias. Cuando te cruces con ellas en la <a href="/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena">ruta por el centro histórico</a>, cómprales fruta. Es mejor recuerdo que una foto robada. En la <a href="/blog/2026/12/12/que-comer-en-cartagena-platos-tipicos">guía de comida</a> están los dulces que debes probar.</p>
<h2 id="preguntas-frecuentes">Preguntas frecuentes</h2>
<h3 id="se-puede-ir-y-volver-el-mismo-dia">¿Se puede ir y volver el mismo día?</h3>
<p>Sí. Sal temprano y confirma el transporte de regreso antes de empezar el recorrido.</p>
<h3 id="es-obligatorio-ir-con-guia">¿Es obligatorio ir con guía?</h3>
<p>No, pero sin alguien de la comunidad te pierdes la mayor parte de lo que hace especial al lugar.</p>
<h3 id="es-lo-mismo-que-ver-palenqueras-en-cartagena">¿Es lo mismo que ver palenqueras en Cartagena?</h3>
<p>No. En la ciudad ves un oficio; en el pueblo conoces la lengua, la música y la historia que hay detrás.</p>
<h4 id="fuentes-consultadas">Fuentes consultadas</h4>
<ul>
<li><a href="https://radionacional.co/actualidad/san-basilio-de-palenque-simbolo-de-libertad-y-resistencia-en-america">Radio Nacional de Colombia: San Basilio de Palenque</a></li>
<li><a href="https://es.wikipedia.org/wiki/Palenque_de_San_Basilio">Palenque de San Basilio, Wikipedia</a></li>
<li><a href="https://en.wikipedia.org/wiki/Benkos_Bioh%C3%B3">Benkos Biohó, Wikipedia</a></li>
</ul>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:San_basilio_de_palenque_-_panoramio_(1).jpg">San basilio de palenque - panoramio (1)</a>, kosmel bonfante, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by/3.0">CC BY 3.0</a>, <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'A las palenqueras las ves en casi todas las fotos de Cartagena. Pocas personas saben de dónde vienen: de San Basilio de Palenque, un pueblo de Bolívar fundado por personas que escaparon de la esclavitud y que conservaron una lengua, una música y una forma de organizarse propias.
En resumen: es una visita de un día, mejor con un guía de la comunidad. No es un parque temático ni una sesión de fotos: es un pueblo donde vive gente.
La historia: Benkos Biohó y los cimarrones
Se llamaba cimarrones a quienes huían de la esclavitud y palenques a los poblados fortificados que levantaban en el monte. El líder más recordado es Benkos Biohó, nacido en África Occidental, esclavizado en Cartagena y fugado hacia 1599 con un grupo de compañeros.
Los españoles no lograron someterlos y acabaron negociando. La paz se rompió en 1619, cuando Benkos fue capturado. Lo ejecutaron en Cartagena el 16 de marzo de 1621.
La resistencia siguió sin él. La Corona terminó por reconocer la libertad del palenque a comienzos del siglo XVIII; suele citarse el año 1713. Por eso se le conoce como el primer pueblo libre de América.
Lo que se sabe y lo que se discute. Las fuentes difieren en cuántas personas escaparon con Benkos, en los años de los acuerdos de paz y en si fundó el pueblo actual. La estatua de la plaza recoge la tradición; los historiadores siguen investigando.
Por qué es patrimonio de la humanidad
En 2005, la Unesco proclamó el espacio cultural de Palenque de San Basilio como obra maestra del patrimonio oral e inmaterial, y en 2008 lo incorporó a su Lista Representativa. No se protege un edificio, sino una manera de vivir.
La lengua palenquera
Según la Unesco, es la única lengua criolla de América que combina base léxica española con rasgos gramaticales de lenguas bantúes. Se habla en las casas y se enseña a los niños.
Los tambores y el canto
La música acompaña nacimientos, celebraciones y duelos. Bullerengue, son palenquero y champeta suenan en el pueblo.
El lumbalú
Es el ritual fúnebre: tambores y cantos reúnen a la comunidad y los días de duelo se extienden hasta el noveno. Si coincides con uno, no grabes ni te acerques sin invitación.
Los kuagros
Son grupos de edad que se forman desde la infancia y crean lazos de solidaridad para toda la vida.
Qué ver en el pueblo
La plaza y la estatua de Benkos, con las cadenas rotas.
La iglesia de San Basilio.
Las expresiones musicales, si hay ensayo o muestra acordada.
La medicina tradicional y la cocina, de la mano de quienes las practican.
Las huellas del boxeo: de aquí es Antonio Cervantes, Kid Pambelé, campeón mundial en los años setenta.
Camino de tierra entre árboles frondosos
Cómo llegar desde Cartagena
Está al suroriente de la ciudad, en la zona de Mahates. Las distancias publicadas van de unos 50 km en adelante, y los tiempos, de 55 minutos a dos horas según el transporte.
<!-- ancho: 30 70 -->
Opción Ten en cuenta Tour con guía palenquero Lo más completo: entiendes lo que ves y el ingreso queda en la comunidad Bus desde la Terminal Económico; confirma la ruta y, sobre todo, el último regreso Bus al cruce y mototaxi Más flexible; acuerda el precio y pide casco Taxi o carro Cómodo en grupo; pacta la espera por adelantado La fiesta de los tambores
El Festival de Tambores y Expresiones Culturales se celebra tradicionalmente en octubre. Las fechas cambian: consulta los canales del festival y reserva con tiempo, porque hay poco alojamiento.
Cómo visitar con respeto
Contrata a alguien del pueblo. Pregunta a la agencia quién guía y cuánto le pagan.
Pide permiso para cada foto, en especial de niños y mayores.
Compra directo: dulces, artesanías, almuerzo.
No regales dulces ni monedas a los niños. Si quieres apoyar, pregunta por proyectos comunitarios.
Evita palabras como «exótico» o «primitivo». Es una cultura viva y contemporánea.
Aprende un saludo en palenquero con tu guía.
Las palenqueras en Cartagena
Dos palenqueras de espaldas con frutas sobre la cabeza, caminando por la muralla
La venta de frutas y dulces es un oficio con el que generaciones de mujeres sostuvieron a sus familias. Cuando te cruces con ellas en la ruta por el centro histórico, cómprales fruta. Es mejor recuerdo que una foto robada. En la guía de comida están los dulces que debes probar.
Preguntas frecuentes
¿Se puede ir y volver el mismo día?
Sí. Sal temprano y confirma el transporte de regreso antes de empezar el recorrido.
¿Es obligatorio ir con guía?
No, pero sin alguien de la comunidad te pierdes la mayor parte de lo que hace especial al lugar.
¿Es lo mismo que ver palenqueras en Cartagena?
No. En la ciudad ves un oficio; en el pueblo conoces la lengua, la música y la historia que hay detrás.
Fuentes consultadas
Radio Nacional de Colombia: San Basilio de Palenque
Palenque de San Basilio, Wikipedia
Benkos Biohó, Wikipedia
Portada: San basilio de palenque - panoramio (1), kosmel bonfante, CC BY 3.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY 3.0, CC BY-SA 4.0.', 'Turismo Palenque San Basilio de Palenque cultura afro excursiones', '[{"id": "la-historia-benkos-bioho-y-los-cimarrones", "text": "La historia: Benkos Biohó y los cimarrones", "level": 2}, {"id": "por-que-es-patrimonio-de-la-humanidad", "text": "Por qué es patrimonio de la humanidad", "level": 2}, {"id": "la-lengua-palenquera", "text": "La lengua palenquera", "level": 3}, {"id": "los-tambores-y-el-canto", "text": "Los tambores y el canto", "level": 3}, {"id": "el-lumbalu", "text": "El lumbalú", "level": 3}, {"id": "los-kuagros", "text": "Los kuagros", "level": 3}, {"id": "que-ver-en-el-pueblo", "text": "Qué ver en el pueblo", "level": 2}, {"id": "como-llegar-desde-cartagena", "text": "Cómo llegar desde Cartagena", "level": 2}, {"id": "la-fiesta-de-los-tambores", "text": "La fiesta de los tambores", "level": 2}, {"id": "como-visitar-con-respeto", "text": "Cómo visitar con respeto", "level": 2}, {"id": "las-palenqueras-en-cartagena", "text": "Las palenqueras en Cartagena", "level": 2}, {"id": "preguntas-frecuentes", "text": "Preguntas frecuentes", "level": 2}, {"id": "se-puede-ir-y-volver-el-mismo-dia", "text": "¿Se puede ir y volver el mismo día?", "level": 3}, {"id": "es-obligatorio-ir-con-guia", "text": "¿Es obligatorio ir con guía?", "level": 3}, {"id": "es-lo-mismo-que-ver-palenqueras-en-cartagena", "text": "¿Es lo mismo que ver palenqueras en Cartagena?", "level": 3}]'::jsonb, 864, 5, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();

-- posts/2026/12-19-cartagena-en-3-dias-itinerario.md
INSERT INTO blog_posts (id, source_path, slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code, indexed_at, created_at, updated_at)
VALUES ('01a23e00-5894-79f1-9805-d4b63b3dd54c', 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md', 'cartagena-en-3-dias-itinerario', 'd750d2ea046e84cfcf53df83f1787468e29541e60751685bc38ee6204da92d8f', 'Cartagena en 3 días: itinerario realista hora por hora', 'Centro histórico, castillo, Getsemaní e islas en tres días, con pausas para el calor, plan B para la lluvia y variantes con niños o poco presupuesto.', '2026-12-19', NULL, NULL, (SELECT id FROM blog_categories WHERE slug = 'turismo'), (SELECT id FROM blog_authors WHERE slug = 'leyton-espitia-diaz'), 'Leyton Manuel Espitia Diaz', '/img/blog/cartagena/view-of-cartagena-from-convento-de-santa-cruz-de-la-popa-02-portada.webp', '/img/blog/cartagena/view-of-cartagena-from-convento-de-santa-cruz-de-la-popa-02-mini.webp', 'Vista panorámica de Cartagena y el mar desde el cerro de La Popa', 't', 'Tres días alcanzan para conocer lo esencial de Cartagena si no intentas verlo todo a mediodía. La regla de este itinerario es simple: calle temprano y tarde, sombra entre las 12 y las 3.

## El plan de un vistazo

<!-- ancho: 14 29 28 29 -->

| Día | Mañana | Mediodía | Tarde y noche |
|---|---|---|---|
| 1 | Plazas del centro | Almuerzo y museo | Muralla al atardecer |
| 2 | Islas o playa | Almuerzo frente al mar | Descanso y Getsemaní |
| 3 | Castillo y La Popa | Almuerzo típico | Compras y despedida |

## Día 1: la ciudad amurallada

**8:00 a. m.** Entra por la [Torre del Reloj](/lugares/torre-del-reloj-cartagena-de-indias) y sigue la [ruta a pie por el centro](/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena) hasta la Plaza de Bolívar.

**11:00 a. m.** Museo con sombra: el [Palacio de la Inquisición](/lugares/palacio-de-la-inquisicion-cartagena-de-indias) o el [Museo del Oro Zenú](/lugares/museo-del-oro-zenu-cartagena-de-indias). Elige uno.

**1:00 p. m.** Almuerzo y descanso. En la [guía de comida](/blog/2026/12/12/que-comer-en-cartagena-platos-tipicos) tienes qué pedir.

**3:30 p. m.** San Diego y [Las Bóvedas](/lugares/las-bovedas-cartagena-de-indias).

**5:00 p. m.** Sube a la muralla y quédate al atardecer.

:::imagen-vertical
![Torre del Reloj y estatua de Pedro de Heredia al final de la tarde](/img/blog/cartagena/atardecer-torre-del-reloj-ctg-11-2019-1374.webp "La Torre del Reloj al caer la tarde | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Atardecer_Torre_del_Reloj_CTG_11_2019_1374.jpg"}
:::

## Día 2: mar

Pon la excursión en el segundo día, no en el último: si el mal tiempo la cancela, todavía puedes moverla.

**7:00 a. m.** Desayuna ligero y llega con tiempo al muelle si vas a las [Islas del Rosario](/lugares/islas-del-rosario-cartagena-de-indias). Si prefieres tierra firme, elige con la [comparación de playas](/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir).

**4:00 p. m.** Regreso, ducha y pausa. El sol y la lancha cansan más de lo que parece.

**6:30 p. m.** [Getsemaní](/blog/2026/12/8/getsemani-cartagena-historia-y-que-ver): murales, fritos y la [Plaza de la Trinidad](/lugares/plaza-de-la-trinidad-cartagena-de-indias).

:::imagen-horizontal
![Mar turquesa en calma con dos bañistas](/img/blog/cartagena/vista-de-playa-blanca-isla-baru.webp "El mar en Playa Blanca, en Barú | TitiNicola · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Vista_de_Playa_Blanca_-_Isla_Bar%C3%BA.jpg"}
:::

## Día 3: las alturas

**8:00 a. m.** [Castillo de San Felipe](/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias) a la hora de apertura. Repasa antes la [historia del asedio de 1741](/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena): la visita gana mucho.

**10:30 a. m.** Taxi al [convento de La Popa](/lugares/convento-de-la-popa-cartagena-de-indias), en el punto más alto de la ciudad. Tiene un claustro florido y la mejor vista. Sube y baja en vehículo, y acuerda la espera; no hagas el camino a pie.

:::imagen-horizontal
![Claustro con plantas, arcos y un pozo](/img/blog/cartagena/patio-convento-de-santa-cruz-de-la-popa-ctg-11-2019-1835.webp "El claustro del convento de La Popa | Mariordo · CC BY-SA 4.0 · Wikimedia Commons"){fuente="https://commons.wikimedia.org/wiki/File:Patio_Convento_de_Santa_Cruz_de_la_Popa_CTG_11_2019_1835.jpg"}
:::

**12:30 p. m.** Almuerzo. Buen momento para la posta negra.

**3:30 p. m.** Dulces en la [Plaza de los Coches](/lugares/plaza-de-los-coches-cartagena-de-indias), una última vuelta y al aeropuerto. Calcula el trayecto con margen en hora pico.

## Si llueve

- Cambia la playa por museos: [Naval del Caribe](/lugares/museo-naval-del-caribe-cartagena-de-indias), [Arte Moderno](/lugares/museo-de-arte-moderno-de-cartagena-cartagena-de-indias) o la [Casa Rafael Núñez](/lugares/casa-museo-rafael-nunez-cartagena-de-indias).
- Espera el aguacero bajo techo: muchos pasan rápido.
- Mueve el castillo: las rampas mojadas resbalan.

Mira qué esperar de cada mes en la [guía de clima y eventos](/blog/2026/12/15/mejor-epoca-para-viajar-a-cartagena).

## Adáptalo

<!-- ancho: 28 72 -->

| Viajas… | Cambia esto |
|---|---|
| Con niños | Día 2 en una playa cercana; parada en el [Parque del Centenario](/lugares/parque-del-centenario-cartagena-de-indias) |
| Con adultos mayores | Taxi entre paradas, sin túneles del castillo y bote estable |
| Con poco presupuesto | Plazas y muralla, fritos y playa urbana |
| Por segunda vez | Cambia el día 3 por [San Basilio de Palenque](/blog/2026/12/17/san-basilio-de-palenque-desde-cartagena) |
| Con un solo día | Día 1 completo y noche en Getsemaní |

## Dónde quedarse

- **Centro y San Diego:** todo a pie; suele ser lo más costoso.
- **Getsemaní:** ambiente y vida nocturna; pide habitación alejada de la calle.
- **Bocagrande y El Laguito:** playa urbana y hoteles grandes.
- **Crespo y La Boquilla:** cerca del aeropuerto, más lejos del centro.

## Antes de viajar

- [ ] Verifica que el alojamiento tenga Registro Nacional de Turismo (RNT)
- [ ] Reserva las islas con un operador formal
- [ ] Confirma horarios de museos y castillo
- [ ] Lleva algo de efectivo para fritos, dulces y propinas
- [ ] Guarda los números de emergencia: 123, la línea única nacional

Y guarda el [directorio de lugares](/lugares) de Nayuba: cada sitio de este plan tiene su ficha y su ubicación en el mapa.

---

*Portada: [View of Cartagena from Convento de Santa Cruz de la Popa 02](<https://commons.wikimedia.org/wiki/File:View_of_Cartagena_from_Convento_de_Santa_Cruz_de_la_Popa_02.jpg>), Bernard Gagnon, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0).*', '<p>Tres días alcanzan para conocer lo esencial de Cartagena si no intentas verlo todo a mediodía. La regla de este itinerario es simple: calle temprano y tarde, sombra entre las 12 y las 3.</p>
<h2 id="el-plan-de-un-vistazo">El plan de un vistazo</h2>
<!-- ancho: 14 29 28 29 -->
<table>
<col style="width:14%" />
<col style="width:29%" />
<col style="width:28%" />
<col style="width:29%" />
<col style="width:0%" />
<thead>
<tr>
<th>Día</th>
<th>Mañana</th>
<th>Mediodía</th>
<th>Tarde y noche</th>
</tr>
</thead>
<tbody>
<tr>
<td>1</td>
<td>Plazas del centro</td>
<td>Almuerzo y museo</td>
<td>Muralla al atardecer</td>
</tr>
<tr>
<td>2</td>
<td>Islas o playa</td>
<td>Almuerzo frente al mar</td>
<td>Descanso y Getsemaní</td>
</tr>
<tr>
<td>3</td>
<td>Castillo y La Popa</td>
<td>Almuerzo típico</td>
<td>Compras y despedida</td>
</tr>
</tbody>
</table>
<h2 id="dia-1-la-ciudad-amurallada">Día 1: la ciudad amurallada</h2>
<p><strong>8:00 a. m.</strong> Entra por la <a href="/lugares/torre-del-reloj-cartagena-de-indias">Torre del Reloj</a> y sigue la <a href="/blog/2026/12/3/ruta-a-pie-centro-historico-cartagena">ruta a pie por el centro</a> hasta la Plaza de Bolívar.</p>
<p><strong>11:00 a. m.</strong> Museo con sombra: el <a href="/lugares/palacio-de-la-inquisicion-cartagena-de-indias">Palacio de la Inquisición</a> o el <a href="/lugares/museo-del-oro-zenu-cartagena-de-indias">Museo del Oro Zenú</a>. Elige uno.</p>
<p><strong>1:00 p. m.</strong> Almuerzo y descanso. En la <a href="/blog/2026/12/12/que-comer-en-cartagena-platos-tipicos">guía de comida</a> tienes qué pedir.</p>
<p><strong>3:30 p. m.</strong> San Diego y <a href="/lugares/las-bovedas-cartagena-de-indias">Las Bóvedas</a>.</p>
<p><strong>5:00 p. m.</strong> Sube a la muralla y quédate al atardecer.</p>
<div class="blog-media blog-media--vertical">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/atardecer-torre-del-reloj-ctg-11-2019-1374.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="La Torre del Reloj al caer la tarde · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/atardecer-torre-del-reloj-ctg-11-2019-1374.webp" alt="Torre del Reloj y estatua de Pedro de Heredia al final de la tarde" loading="lazy" decoding="async" /></a><figcaption>La Torre del Reloj al caer la tarde <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Atardecer_Torre_del_Reloj_CTG_11_2019_1374.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="dia-2-mar">Día 2: mar</h2>
<p>Pon la excursión en el segundo día, no en el último: si el mal tiempo la cancela, todavía puedes moverla.</p>
<p><strong>7:00 a. m.</strong> Desayuna ligero y llega con tiempo al muelle si vas a las <a href="/lugares/islas-del-rosario-cartagena-de-indias">Islas del Rosario</a>. Si prefieres tierra firme, elige con la <a href="/blog/2026/12/10/playas-e-islas-de-cartagena-cual-elegir">comparación de playas</a>.</p>
<p><strong>4:00 p. m.</strong> Regreso, ducha y pausa. El sol y la lancha cansan más de lo que parece.</p>
<p><strong>6:30 p. m.</strong> <a href="/blog/2026/12/8/getsemani-cartagena-historia-y-que-ver">Getsemaní</a>: murales, fritos y la <a href="/lugares/plaza-de-la-trinidad-cartagena-de-indias">Plaza de la Trinidad</a>.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/vista-de-playa-blanca-isla-baru.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El mar en Playa Blanca, en Barú · Foto: TitiNicola · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/vista-de-playa-blanca-isla-baru.webp" alt="Mar turquesa en calma con dos bañistas" loading="lazy" decoding="async" /></a><figcaption>El mar en Playa Blanca, en Barú <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Vista_de_Playa_Blanca_-_Isla_Bar%C3%BA.jpg" target="_blank" rel="noopener nofollow">Foto: TitiNicola · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<h2 id="dia-3-las-alturas">Día 3: las alturas</h2>
<p><strong>8:00 a. m.</strong> <a href="/lugares/castillo-de-san-felipe-de-barajas-cartagena-de-indias">Castillo de San Felipe</a> a la hora de apertura. Repasa antes la <a href="/blog/2026/12/5/murallas-y-castillo-de-san-felipe-cartagena">historia del asedio de 1741</a>: la visita gana mucho.</p>
<p><strong>10:30 a. m.</strong> Taxi al <a href="/lugares/convento-de-la-popa-cartagena-de-indias">convento de La Popa</a>, en el punto más alto de la ciudad. Tiene un claustro florido y la mejor vista. Sube y baja en vehículo, y acuerda la espera; no hagas el camino a pie.</p>
<div class="blog-media blog-media--horizontal">
<figure class="blog-media__item"><a class="blog-media__zoom" href="/img/blog/cartagena/patio-convento-de-santa-cruz-de-la-popa-ctg-11-2019-1835.webp" target="_blank" rel="noopener" data-photo-viewer="articulo" data-caption="El claustro del convento de La Popa · Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons"><img src="/img/blog/cartagena/patio-convento-de-santa-cruz-de-la-popa-ctg-11-2019-1835.webp" alt="Claustro con plantas, arcos y un pozo" loading="lazy" decoding="async" /></a><figcaption>El claustro del convento de La Popa <small class="blog-media__credit"><a href="https://commons.wikimedia.org/wiki/File:Patio_Convento_de_Santa_Cruz_de_la_Popa_CTG_11_2019_1835.jpg" target="_blank" rel="noopener nofollow">Foto: Mariordo · CC BY-SA 4.0 · Wikimedia Commons</a></small></figcaption></figure>
</div>
<p><strong>12:30 p. m.</strong> Almuerzo. Buen momento para la posta negra.</p>
<p><strong>3:30 p. m.</strong> Dulces en la <a href="/lugares/plaza-de-los-coches-cartagena-de-indias">Plaza de los Coches</a>, una última vuelta y al aeropuerto. Calcula el trayecto con margen en hora pico.</p>
<h2 id="si-llueve">Si llueve</h2>
<ul>
<li>Cambia la playa por museos: <a href="/lugares/museo-naval-del-caribe-cartagena-de-indias">Naval del Caribe</a>, <a href="/lugares/museo-de-arte-moderno-de-cartagena-cartagena-de-indias">Arte Moderno</a> o la <a href="/lugares/casa-museo-rafael-nunez-cartagena-de-indias">Casa Rafael Núñez</a>.</li>
<li>Espera el aguacero bajo techo: muchos pasan rápido.</li>
<li>Mueve el castillo: las rampas mojadas resbalan.</li>
</ul>
<p>Mira qué esperar de cada mes en la <a href="/blog/2026/12/15/mejor-epoca-para-viajar-a-cartagena">guía de clima y eventos</a>.</p>
<h2 id="adaptalo">Adáptalo</h2>
<!-- ancho: 28 72 -->
<table>
<col style="width:28%" />
<col style="width:72%" />
<col style="width:0%" />
<thead>
<tr>
<th>Viajas…</th>
<th>Cambia esto</th>
</tr>
</thead>
<tbody>
<tr>
<td>Con niños</td>
<td>Día 2 en una playa cercana; parada en el <a href="/lugares/parque-del-centenario-cartagena-de-indias">Parque del Centenario</a></td>
</tr>
<tr>
<td>Con adultos mayores</td>
<td>Taxi entre paradas, sin túneles del castillo y bote estable</td>
</tr>
<tr>
<td>Con poco presupuesto</td>
<td>Plazas y muralla, fritos y playa urbana</td>
</tr>
<tr>
<td>Por segunda vez</td>
<td>Cambia el día 3 por <a href="/blog/2026/12/17/san-basilio-de-palenque-desde-cartagena">San Basilio de Palenque</a></td>
</tr>
<tr>
<td>Con un solo día</td>
<td>Día 1 completo y noche en Getsemaní</td>
</tr>
</tbody>
</table>
<h2 id="donde-quedarse">Dónde quedarse</h2>
<ul>
<li><strong>Centro y San Diego:</strong> todo a pie; suele ser lo más costoso.</li>
<li><strong>Getsemaní:</strong> ambiente y vida nocturna; pide habitación alejada de la calle.</li>
<li><strong>Bocagrande y El Laguito:</strong> playa urbana y hoteles grandes.</li>
<li><strong>Crespo y La Boquilla:</strong> cerca del aeropuerto, más lejos del centro.</li>
</ul>
<h2 id="antes-de-viajar">Antes de viajar</h2>
<ul class="contains-task-list">
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Verifica que el alojamiento tenga Registro Nacional de Turismo (RNT)</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Reserva las islas con un operador formal</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Confirma horarios de museos y castillo</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Lleva algo de efectivo para fritos, dulces y propinas</li>
<li class="task-list-item"><input disabled="disabled" type="checkbox" aria-hidden="true" tabindex="-1" /> Guarda los números de emergencia: 123, la línea única nacional</li>
</ul>
<p>Y guarda el <a href="/lugares">directorio de lugares</a> de Nayuba: cada sitio de este plan tiene su ficha y su ubicación en el mapa.</p>
<hr />
<p><em>Portada: <a href="https://commons.wikimedia.org/wiki/File:View_of_Cartagena_from_Convento_de_Santa_Cruz_de_la_Popa_02.jpg">View of Cartagena from Convento de Santa Cruz de la Popa 02</a>, Bernard Gagnon, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: <a href="https://creativecommons.org/licenses/by-sa/4.0">CC BY-SA 4.0</a>.</em></p>
', 'Tres días alcanzan para conocer lo esencial de Cartagena si no intentas verlo todo a mediodía. La regla de este itinerario es simple: calle temprano y tarde, sombra entre las 12 y las 3.
El plan de un vistazo
<!-- ancho: 14 29 28 29 -->
Día Mañana Mediodía Tarde y noche 1 Plazas del centro Almuerzo y museo Muralla al atardecer 2 Islas o playa Almuerzo frente al mar Descanso y Getsemaní 3 Castillo y La Popa Almuerzo típico Compras y despedida Día 1: la ciudad amurallada
8:00 a. m. Entra por la Torre del Reloj y sigue la ruta a pie por el centro hasta la Plaza de Bolívar.
11:00 a. m. Museo con sombra: el Palacio de la Inquisición o el Museo del Oro Zenú. Elige uno.
1:00 p. m. Almuerzo y descanso. En la guía de comida tienes qué pedir.
3:30 p. m. San Diego y Las Bóvedas.
5:00 p. m. Sube a la muralla y quédate al atardecer.
Torre del Reloj y estatua de Pedro de Heredia al final de la tarde
Día 2: mar
Pon la excursión en el segundo día, no en el último: si el mal tiempo la cancela, todavía puedes moverla.
7:00 a. m. Desayuna ligero y llega con tiempo al muelle si vas a las Islas del Rosario. Si prefieres tierra firme, elige con la comparación de playas.
4:00 p. m. Regreso, ducha y pausa. El sol y la lancha cansan más de lo que parece.
6:30 p. m. Getsemaní: murales, fritos y la Plaza de la Trinidad.
Mar turquesa en calma con dos bañistas
Día 3: las alturas
8:00 a. m. Castillo de San Felipe a la hora de apertura. Repasa antes la historia del asedio de 1741: la visita gana mucho.
10:30 a. m. Taxi al convento de La Popa, en el punto más alto de la ciudad. Tiene un claustro florido y la mejor vista. Sube y baja en vehículo, y acuerda la espera; no hagas el camino a pie.
Claustro con plantas, arcos y un pozo
12:30 p. m. Almuerzo. Buen momento para la posta negra.
3:30 p. m. Dulces en la Plaza de los Coches, una última vuelta y al aeropuerto. Calcula el trayecto con margen en hora pico.
Si llueve
Cambia la playa por museos: Naval del Caribe, Arte Moderno o la Casa Rafael Núñez.
Espera el aguacero bajo techo: muchos pasan rápido.
Mueve el castillo: las rampas mojadas resbalan.
Mira qué esperar de cada mes en la guía de clima y eventos.
Adáptalo
<!-- ancho: 28 72 -->
Viajas… Cambia esto Con niños Día 2 en una playa cercana; parada en el Parque del Centenario Con adultos mayores Taxi entre paradas, sin túneles del castillo y bote estable Con poco presupuesto Plazas y muralla, fritos y playa urbana Por segunda vez Cambia el día 3 por San Basilio de Palenque Con un solo día Día 1 completo y noche en Getsemaní Dónde quedarse
Centro y San Diego: todo a pie; suele ser lo más costoso.
Getsemaní: ambiente y vida nocturna; pide habitación alejada de la calle.
Bocagrande y El Laguito: playa urbana y hoteles grandes.
Crespo y La Boquilla: cerca del aeropuerto, más lejos del centro.
Antes de viajar
[ ] Verifica que el alojamiento tenga Registro Nacional de Turismo (RNT)
[ ] Reserva las islas con un operador formal
[ ] Confirma horarios de museos y castillo
[ ] Lleva algo de efectivo para fritos, dulces y propinas
[ ] Guarda los números de emergencia: 123, la línea única nacional
Y guarda el directorio de lugares de Nayuba: cada sitio de este plan tiene su ficha y su ubicación en el mapa.
Portada: View of Cartagena from Convento de Santa Cruz de la Popa 02, Bernard Gagnon, CC BY-SA 4.0. Las fotos vienen de Wikimedia Commons, se redujeron o recortaron y conservan su licencia: CC BY-SA 4.0.', 'Turismo Cartagena de Indias itinerario planear el viaje qué ver', '[{"id": "el-plan-de-un-vistazo", "text": "El plan de un vistazo", "level": 2}, {"id": "dia-1-la-ciudad-amurallada", "text": "Día 1: la ciudad amurallada", "level": 2}, {"id": "dia-2-mar", "text": "Día 2: mar", "level": 2}, {"id": "dia-3-las-alturas", "text": "Día 3: las alturas", "level": 2}, {"id": "si-llueve", "text": "Si llueve", "level": 2}, {"id": "adaptalo", "text": "Adáptalo", "level": 2}, {"id": "donde-quedarse", "text": "Dónde quedarse", "level": 2}, {"id": "antes-de-viajar", "text": "Antes de viajar", "level": 2}]'::jsonb, 647, 4, 'f', now(), now(), now())
ON CONFLICT (source_path) DO UPDATE SET slug = EXCLUDED.slug, content_hash = EXCLUDED.content_hash, title = EXCLUDED.title, description = EXCLUDED.description, published_on = EXCLUDED.published_on, updated_on = EXCLUDED.updated_on, update_note = EXCLUDED.update_note, category_id = EXCLUDED.category_id, author_id = EXCLUDED.author_id, author_name = EXCLUDED.author_name, hero_image = EXCLUDED.hero_image, thumbnail_image = EXCLUDED.thumbnail_image, image_alt = EXCLUDED.image_alt, hide_cta = EXCLUDED.hide_cta, markdown = EXCLUDED.markdown, html = EXCLUDED.html, plain_text = EXCLUDED.plain_text, search_keywords = EXCLUDED.search_keywords, toc_json = EXCLUDED.toc_json, word_count = EXCLUDED.word_count, reading_minutes = EXCLUDED.reading_minutes, has_code = EXCLUDED.has_code, indexed_at = now(), updated_at = now();
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md';
DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md' AND t.slug = 'clientes';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md' AND t.slug = 'reputacion';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md' AND t.slug = 'resenas';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md' AND t.slug = 'whatsapp';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md' AND t.slug = 'ficha';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md' AND t.slug = 'fotos';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md' AND t.slug = 'horarios';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md' AND t.slug = 'seo-local';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md' AND t.slug = 'centro-historico';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md' AND t.slug = 'lugares-turisticos';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md' AND t.slug = 'playas';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md' AND t.slug = 'centro-historico';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md' AND t.slug = 'que-ver';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md' AND t.slug = 'rutas-a-pie';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md' AND t.slug = 'festivos';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md' AND t.slug = 'horarios';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md' AND t.slug = 'temporada';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md' AND t.slug = 'castillo-de-san-felipe';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md' AND t.slug = 'historia';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md' AND t.slug = 'murallas';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md' AND t.slug = 'arte-urbano';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md' AND t.slug = 'getsemani';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md' AND t.slug = 'historia';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md' AND t.slug = 'baru';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md' AND t.slug = 'islas-del-rosario';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md' AND t.slug = 'playas';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md' AND t.slug = 'comida-tipica';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md' AND t.slug = 'fritos';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md' AND t.slug = 'gastronomia';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md' AND t.slug = 'clima';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md' AND t.slug = 'eventos';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md' AND t.slug = 'planear-el-viaje';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md' AND t.slug = 'cultura-afro';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md' AND t.slug = 'excursiones';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md' AND t.slug = 'palenque';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md' AND t.slug = 'san-basilio-de-palenque';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md' AND t.slug = 'cartagena-de-indias';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md' AND t.slug = 'itinerario';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md' AND t.slug = 'planear-el-viaje';
INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md' AND t.slug = 'que-ver';
