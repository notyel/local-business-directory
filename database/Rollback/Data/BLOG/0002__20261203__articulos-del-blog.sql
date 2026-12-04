/*
 Reversión de Data/BLOG/0002__20261203__articulos-del-blog.sql. No la ejecuta el pipeline.
 Quita las filas creadas (los lugares con reseñas o favoritos se conservan); lo que la migración
 actualizó no vuelve a su valor anterior.
*/
BEGIN;
DELETE FROM blog_posts WHERE source_path = 'posts/2026/11-20-como-conseguir-mas-resenas-para-tu-negocio.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/11-25-como-completar-la-ficha-de-tu-negocio.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-03-lugares-turisticos-de-cartagena.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-03-ruta-a-pie-centro-historico-cartagena.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-04-horarios-de-fin-de-ano-para-tu-negocio.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-05-murallas-y-castillo-de-san-felipe-cartagena.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-08-getsemani-cartagena-historia-y-que-ver.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-10-playas-e-islas-de-cartagena-cual-elegir.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-12-que-comer-en-cartagena-platos-tipicos.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-15-mejor-epoca-para-viajar-a-cartagena.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-17-san-basilio-de-palenque-desde-cartagena.md';
DELETE FROM blog_posts WHERE source_path = 'posts/2026/12-19-cartagena-en-3-dias-itinerario.md';
DELETE FROM public.database_migrations WHERE script_name = 'Data/BLOG/0002__20261203__articulos-del-blog.sql';
COMMIT;
