# Migraciones de datos

Lleva a producción los lugares y el blog. Adapta a PostgreSQL las herramientas de `nakanaba-vitrin/backend/database`.

| Qué | Dónde | Quién lo aplica |
|---|---|---|
| Esquema | Migraciones de EF Core (`Infrastructure/Persistence/Migrations`) | `tools/DatabaseMigrator` |
| Semillas (DIVIPOLA, categorías, planes) | `DatabaseSeeder` | `tools/DatabaseMigrator` |
| Contenido (lugares, blog) | `database/Migrations/Data/{PLACES,BLOG}` | `Invoke-DatabaseScripts.ps1` |
| Fotos de los lugares | `database/Media/places.zip` (no versionado) | `Sync-PlaceMedia.ps1` |

## Publicar contenido nuevo

1. Crea o edita los lugares (o los `.md` del blog) en desarrollo y deja que el sitio indexe el blog.
2. Genera la migración y su reversión:

   ```powershell
   pwsh database/Tools/Export-ContentMigration.ps1 -Content Places -Description "lugares de santa marta" -MunicipalityCode 47001
   pwsh database/Tools/Export-ContentMigration.ps1 -Content Blog -Description "articulos de enero" -Since 2027-01-01
   ```

3. Si hay fotos nuevas: `pwsh database/Tools/Sync-PlaceMedia.ps1 -Mode Pack`.
4. Commit. Al llegar a `master`, GitHub Actions lo aplica.

## Reglas

- Nombre `NNNN__AAAAMMDD__descripcion.sql`, con consecutivo global que no se reutiliza.
- Idempotentes y sin `BEGIN`/`COMMIT`: el ejecutor abre una transacción por script e incluye en ella su registro en
  `public.database_migrations`.
- Un script aplicado no se edita: se crea otro. El ejecutor rechaza los editados (checksum SHA-256, sin contar CRLF/LF).
- Siempre se evalúan todos los pendientes, no solo los del último push: si una ejecución falla, la siguiente los retoma.
- Los lugares se buscan por `slug` y los artículos por `source_path`. Se **sobrescribe** el texto editorial, las categorías
  y, si vienen, los horarios. Nunca se tocan estado, propietario, reseñas ni favoritos, y no se borra ningún lugar.
- El indexador del sitio sigue mandando en el blog: reprocesa los artículos cuyo `.md` difiera y borra los que no tengan
  archivo. Despliega el sitio con los mismos `.md` de la migración.

## Automatización

[`database-migrations.yml`](../.github/workflows/database-migrations.yml): en cada PR y push a `master` prueba todo dos
veces en un PostGIS desechable; en `master`, después, lo aplica en producción. A mano (`workflow_dispatch`) arranca en
simulación.

Para producción:

1. Crea el entorno `production` (**Settings → Environments**); conviene exigir un revisor.
2. Agrega el secreto `PG_CONNECTION_STRING`, en formato Npgsql:
   `Host=…;Port=5432;Database=…;Username=…;Password=…;SSL Mode=Require`. Mientras falte, el paso se omite con un aviso.
3. La base necesita PostGIS, `unaccent` y `pg_trgm`, un usuario que pueda crearlas (o ya creadas) y acceso de red desde
   GitHub. Haz una copia de seguridad antes de la primera ejecución.
4. Copia `places.zip` al servidor y ejecuta
   `pwsh database/Tools/Sync-PlaceMedia.ps1 -Mode Restore -StoragePath <Storage:RootPath>`. Sin este paso las fichas
   quedan sin fotos. Las imágenes del blog van con el sitio (`wwwroot/img/blog`).

## A mano

```powershell
pwsh database/Tools/Invoke-DatabaseScripts.ps1 -ConnectionString $env:PG_CONNECTION_STRING -WhatIf
```

`Rollback/` no lo toca el pipeline; cada script se ejecuta con `psql -v ON_ERROR_STOP=1 -f` y vuelve a dejar pendiente su
migración.
