<#
.SYNOPSIS
    Genera una migración de datos (y su reversión) con los lugares o el blog de la base de desarrollo.

.EXAMPLE
    ./Export-ContentMigration.ps1 -Content Places -Description 'lugares de santa marta' -MunicipalityCode 47001
    ./Export-ContentMigration.ps1 -Content Places -Description 'ajustes diciembre' -Since 2026-12-04
    ./Export-ContentMigration.ps1 -Content Blog -Description 'articulos de enero' -Since 2027-01-01
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)] [ValidateSet('Places', 'Blog')] [string] $Content,
    [Parameter(Mandatory = $true)] [string] $Description,
    [string] $MunicipalityCode,
    [Nullable[datetime]] $Since,
    [string] $ConnectionString = $env:PG_CONNECTION_STRING
)

. (Join-Path $PSScriptRoot 'Database.Common.ps1')
if ($MunicipalityCode -and $MunicipalityCode -notmatch '^\d{5}$') { throw 'MunicipalityCode es el código DANE de 5 dígitos.' }
if (-not $ConnectionString) { $ConnectionString = Get-DevConnection }
Set-PgEnvironment $ConnectionString

# 'á' -> 'a': el nombre del archivo solo admite a-z, 0-9 y guiones.
$plain = $Description.ToLowerInvariant().Normalize('FormD') -replace '\p{Mn}', ''
$slug = ($plain -replace '[^a-z0-9]+', '-').Trim('-')
$last = (Get-Migrations | ForEach-Object { [int] $_.Name.Substring(0, 4) } | Measure-Object -Maximum).Maximum
$file = '{0:0000}__{1:yyyyMMdd}__{2}.sql' -f ([int] $last + 1), (Get-Date), $slug
$folder = if ($Content -eq 'Places') { 'Data/PLACES' } else { 'Data/BLOG' }
$sinceSql = if ($Since) { "'{0:yyyy-MM-dd HH:mm:ss}Z'::timestamptz" -f $Since.ToUniversalTime() } else { '' }

# Arma "col = EXCLUDED.col" para las columnas que se actualizan.
function Join-Excluded([string] $columns) { return (($columns -split ',\s*') | ForEach-Object { "$_ = EXCLUDED.$_" }) -join ', ' }

if ($Content -eq 'Places') {
    $filter = 'b.kind = 2 AND b.status = 1 AND NOT b.is_deleted'
    if ($MunicipalityCode) { $filter += " AND b.municipality_code = '$MunicipalityCode'" }
    if ($sinceSql) { $filter += " AND b.updated_at >= $sinceSql" }
    $text = 'name, normalized_name, slug, short_description, description, search_keywords'
    $contact = 'phone, whats_app, email, website, facebook_url, instagram_url, tik_tok_url, x_url, you_tube_url'
    $profile = 'type, history, visitor_info, admission, suggested_duration, best_time_to_visit, accessibility, features, seo_title, seo_description'
    $setPlace = Join-Excluded "$($text.Replace('slug, ', '')), primary_category_id, municipality_code, address, neighborhood, location, $contact, gallery_layout"
    $setProfile = Join-Excluded $profile
    # Cada lugar es un bloque contiguo. En la base de destino se busca por slug. Si una categoría no existe,
    # category_id queda nulo y el script falla en lugar de perderla.
    $up = @"
WITH p AS (SELECT * FROM businesses b WHERE $filter),
s AS (
  SELECT p.slug, 1 AS part, '' AS ord, format(E'\n-- %s\nINSERT INTO businesses (id, kind, $text, primary_category_id, municipality_code, address, neighborhood, location, $contact, gallery_layout, status, is_verified, rating_average, review_count, favorite_count, published_at, created_at, updated_at, is_deleted)\nVALUES (%L, 2, %L, %L, %L, %L, %L, %L, (SELECT id FROM categories WHERE slug = %L), %L, %L, %L, ST_SetSRID(ST_MakePoint(%s, %s), 4326)::geography, %L, %L, %L, %L, %L, %L, %L, %L, %L, %s, 1, false, 0, 0, 0, now(), now(), now(), false)\nON CONFLICT (slug) DO UPDATE SET $setPlace, updated_at = now()\nWHERE businesses.kind = 2;',
    p.slug, p.id, p.name, p.normalized_name, p.slug, p.short_description, p.description, p.search_keywords, c.slug, p.municipality_code, p.address, p.neighborhood, ST_X(p.location::geometry), ST_Y(p.location::geometry), p.phone, p.whats_app, p.email, p.website, p.facebook_url, p.instagram_url, p.tik_tok_url, p.x_url, p.you_tube_url, p.gallery_layout) AS sql
  FROM p JOIN categories c ON c.id = p.primary_category_id
  UNION ALL
  SELECT p.slug, 2, '', format(E'INSERT INTO place_profiles (business_id, $profile)\nSELECT id, %s, %L, %L, %L, %L, %L, %L, %L::text[], %L, %L FROM businesses WHERE kind = 2 AND slug = %L\nON CONFLICT (business_id) DO UPDATE SET $setProfile;',
    f.type, f.history, f.visitor_info, f.admission, f.suggested_duration, f.best_time_to_visit, f.accessibility, f.features, f.seo_title, f.seo_description, p.slug)
  FROM p JOIN place_profiles f ON f.business_id = p.id
  UNION ALL
  SELECT slug, 3, '', format('DELETE FROM business_categories x USING businesses b WHERE b.id = x.business_id AND b.kind = 2 AND b.slug = %L;', slug) FROM p
  UNION ALL
  SELECT p.slug, 4, c.slug, format('INSERT INTO business_categories (business_id, category_id) SELECT id, (SELECT id FROM categories WHERE slug = %L) FROM businesses WHERE kind = 2 AND slug = %L;', c.slug, p.slug)
  FROM p JOIN business_categories x ON x.business_id = p.id JOIN categories c ON c.id = x.category_id
  UNION ALL
  (SELECT DISTINCT p.slug, 5, '', format('DELETE FROM business_hours x USING businesses b WHERE b.id = x.business_id AND b.kind = 2 AND b.slug = %L;', p.slug)
  FROM p JOIN business_hours h ON h.business_id = p.id)
  UNION ALL
  SELECT p.slug, 6, h.id::text, format('INSERT INTO business_hours (id, business_id, day, opens_at, closes_at) SELECT %L::uuid, id, %s, %L::time, %L::time FROM businesses WHERE kind = 2 AND slug = %L;', h.id, h.day, h.opens_at, h.closes_at, p.slug)
  FROM p JOIN business_hours h ON h.business_id = p.id
  UNION ALL
  SELECT p.slug, 7, lpad(i.sort_order::text, 5, '0') || i.id, format(E'INSERT INTO business_images (id, business_id, kind, storage_key, content_type, size_bytes, caption, sort_order, created_at, credit, source_url)\nSELECT %L::uuid, id, %s, %L, %L, %s, %L, %s, now(), %L, %L FROM businesses WHERE kind = 2 AND slug = %L\nON CONFLICT (id) DO UPDATE SET caption = EXCLUDED.caption, sort_order = EXCLUDED.sort_order, credit = EXCLUDED.credit, source_url = EXCLUDED.source_url;',
    i.id, i.kind, i.storage_key, i.content_type, i.size_bytes, i.caption, i.sort_order, i.credit, i.source_url, p.slug)
  FROM p JOIN business_images i ON i.business_id = p.id
)
SELECT sql FROM s ORDER BY slug, part, ord;
"@
    $down = "SELECT format('DELETE FROM businesses b WHERE b.id = %L AND NOT EXISTS (SELECT 1 FROM reviews r WHERE r.business_id = b.id) AND NOT EXISTS (SELECT 1 FROM favorites f WHERE f.business_id = b.id);  -- %s', b.id, b.slug) FROM businesses b WHERE $filter ORDER BY b.slug;"
    $note = 'Busca cada lugar por slug. Actualiza el contenido editorial; nunca cambia estado, propietario, reseñas ni favoritos.'
} else {
    $where = if ($sinceSql) { "p.indexed_at >= $sinceSql" } else { 'true' }
    $local = Invoke-PsqlQuery "SELECT string_agg(source_path, ', ') FROM blog_posts p WHERE $where AND (html || markdown) ~* '(localhost|127\.0\.0\.1)';"
    if ($local) { throw "Hay artículos con direcciones locales: $local" }
    $author = 'name, job_title, bio, image, links_json, content_hash'
    $post = 'slug, content_hash, title, description, published_on, updated_on, update_note, category_id, author_id, author_name, hero_image, thumbnail_image, image_alt, hide_cta, markdown, html, plain_text, search_keywords, toc_json, word_count, reading_minutes, has_code'
    $setAuthor = Join-Excluded $author
    $setPost = Join-Excluded $post
    $up = @"
WITH p AS (SELECT * FROM blog_posts p WHERE $where),
s AS (
  SELECT 1 AS part, slug::text AS ord, format(E'INSERT INTO blog_authors (id, slug, $author)\nVALUES (%L, %L, %L, %L, %L, %L, %L::jsonb, %L)\nON CONFLICT (slug) DO UPDATE SET $setAuthor;', id, slug, name, job_title, bio, image, links_json, content_hash) AS sql
  FROM blog_authors WHERE id IN (SELECT author_id FROM p)
  UNION ALL
  SELECT 2, slug, format('INSERT INTO blog_categories (id, slug, name) VALUES (%L, %L, %L) ON CONFLICT (slug) DO NOTHING;', id, slug, name)
  FROM blog_categories WHERE id IN (SELECT category_id FROM p)
  UNION ALL
  SELECT 3, slug, format('INSERT INTO blog_tags (id, slug, name) VALUES (%L, %L, %L) ON CONFLICT (slug) DO NOTHING;', id, slug, name)
  FROM blog_tags WHERE id IN (SELECT t.tag_id FROM blog_post_tags t JOIN p ON p.id = t.post_id)
  UNION ALL
  SELECT 4, p.source_path, format(E'\n-- %s\nINSERT INTO blog_posts (id, source_path, $post, indexed_at, created_at, updated_at)\nVALUES (%L, %L, %L, %L, %L, %L, %L, %L, %L, (SELECT id FROM blog_categories WHERE slug = %L), (SELECT id FROM blog_authors WHERE slug = %L), %L, %L, %L, %L, %L, %L, %L, %L, %L, %L::jsonb, %s, %s, %L, now(), now(), now())\nON CONFLICT (source_path) DO UPDATE SET $setPost, indexed_at = now(), updated_at = now();',
    p.source_path, p.id, p.source_path, p.slug, p.content_hash, p.title, p.description, p.published_on, p.updated_on, p.update_note, c.slug, a.slug, p.author_name, p.hero_image, p.thumbnail_image, p.image_alt, p.hide_cta, p.markdown, p.html, p.plain_text, p.search_keywords, p.toc_json, p.word_count, p.reading_minutes, p.has_code)
  FROM p LEFT JOIN blog_categories c ON c.id = p.category_id LEFT JOIN blog_authors a ON a.id = p.author_id
  UNION ALL
  SELECT 5, source_path, format('DELETE FROM blog_post_tags t USING blog_posts p WHERE p.id = t.post_id AND p.source_path = %L;', source_path) FROM p
  UNION ALL
  SELECT 6, p.source_path || g.slug, format('INSERT INTO blog_post_tags (post_id, tag_id) SELECT p.id, t.id FROM blog_posts p, blog_tags t WHERE p.source_path = %L AND t.slug = %L;', p.source_path, g.slug)
  FROM p JOIN blog_post_tags t ON t.post_id = p.id JOIN blog_tags g ON g.id = t.tag_id
)
SELECT sql FROM s ORDER BY part, ord;
"@
    $down = "SELECT format('DELETE FROM blog_posts WHERE source_path = %L;', p.source_path) FROM blog_posts p WHERE $where ORDER BY 1;"
    $note = 'Busca cada artículo por source_path. Los .md siguen siendo la fuente: el indexador del sitio los reprocesa si difieren.'
}

$sql = Invoke-PsqlQuery $up
if (-not $sql) { throw 'No hay contenido que exportar con esos filtros.' }
$name = "$folder/$file"
$migration = @"
/*
 Migración   : $name
 Fecha       : $(Get-Date -Format 'yyyy-MM-dd')
 Descripción : $Description
 Nota        : $note
 Reversión   : Rollback/$name
 Generada con database/Tools/Export-ContentMigration.ps1. Idempotente; la transacción la abre el ejecutor.
*/
SET LOCAL standard_conforming_strings = on;

$sql

"@
$rollback = @"
/*
 Reversión de $name. No la ejecuta el pipeline.
 Quita las filas creadas (los lugares con reseñas o favoritos se conservan); lo que la migración
 actualizó no vuelve a su valor anterior.
*/
BEGIN;
$(Invoke-PsqlQuery $down)
DELETE FROM public.database_migrations WHERE script_name = '$name';
COMMIT;

"@
foreach ($target in @(@((Join-Path $MigrationsPath $name), $migration), @((Join-Path $RollbackPath $name), $rollback))) {
    New-Item -ItemType Directory -Force -Path (Split-Path $target[0]) | Out-Null
    [System.IO.File]::WriteAllText($target[0], $target[1].Replace("`r`n", "`n"), $Utf8)
    Write-Host "Creado: $($target[0])"
}
