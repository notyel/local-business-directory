# Entorno de desarrollo

## Requisitos
- .NET SDK 10 (`dotnet --list-sdks`).
- Node.js 20+ y npm (solo para compilar Tailwind CSS).
- PostgreSQL 17 con PostGIS 3.x (extensiones `postgis`, `unaccent`, `pg_trgm`).

## Base de datos local (PostgreSQL portable, sin servicio ni permisos de administrador)
El repositorio usa un clúster portable en `.tools/` (ignorado por git), escuchando en el puerto **5433**:

```powershell
.\.tools\pgsql\bin\pg_ctl.exe -D .\.tools\pgdata -l .\.tools\pg.log -o "-p 5433" -w start
```

```powershell
.\.tools\pgsql\bin\pg_ctl.exe -D .\.tools\pgdata stop
```

La contraseña del usuario `postgres` de ese clúster está en `.tools/pgpass.txt` (generada al crear el clúster).
Para recrearlo: descargar los binarios de PostgreSQL 17 para Windows (EDB) y el paquete de PostGIS para
pg17 (download.osgeo.org), copiar `bin`, `lib` y `share` de PostGIS dentro de `pgsql`, y ejecutar `initdb`.

## Configuración (secretos de usuario)
`appsettings.json` no contiene secretos. En **Desarrollo**, si `ConnectionStrings:Default` no está configurada,
la aplicación usa automáticamente el clúster local de `.tools` (puerto 5433, base `lbd_dev`, contraseña de
`.tools/pgpass.txt`), y si falta `Analytics:VisitorHashKey` genera una clave estable solo para desarrollo.
En cualquier otro entorno, la falta de estos valores detiene el arranque con un mensaje explícito.

Para usar otro servidor, configura *user-secrets* del proyecto Web:

```powershell
dotnet user-secrets --project src/LocalBusinessDirectory.Web set "ConnectionStrings:Default" "Host=localhost;Port=5433;Database=lbd_dev;Username=postgres;Password=<contraseña>"
```

```powershell
dotnet user-secrets --project src/LocalBusinessDirectory.Web set "Analytics:VisitorHashKey" "<cadena aleatoria de 64 caracteres>"
```

```powershell
dotnet user-secrets --project src/LocalBusinessDirectory.Web set "Bootstrap:AdminEmails:0" "admin@directorio.test"
```

Configuración opcional:

| Clave | Uso |
| --- | --- |
| `GoogleMaps:ApiKey`, `GoogleMaps:MapId` | Mapas (Maps JavaScript API) y autocompletado (Places API New). Sin clave, los mapas se ocultan y las coordenadas se ingresan manualmente. |
| `Authentication:Google:ClientId/ClientSecret` | Inicio de sesión con Google (URI de retorno: `/signin-google`). |
| `Authentication:Microsoft:ClientId/ClientSecret` | Inicio de sesión con Microsoft (`/signin-microsoft`). |
| `Authentication:Facebook:AppId/AppSecret` | Inicio de sesión con Facebook (`/signin-facebook`). |
| `Email:Smtp:Host/Port/UserName/Password/Security` | Envío SMTP real. Sin `Host`, los correos se guardan como `.eml` en `src/LocalBusinessDirectory.Web/App_Data/mail`. |
| `Billing:PaymentInstructions` | Texto con los datos de pago mostrados en las órdenes. |
| `App:BaseUrl` | URL pública usada en correos, canonical y sitemap. |

## Ejecutar
```powershell
npm --prefix src/LocalBusinessDirectory.Web install
```

```powershell
dotnet run --project src/LocalBusinessDirectory.Web --launch-profile https
```

En `Development` las migraciones se aplican al iniciar (`Database:MigrateOnStartup`) y la semilla (DIVIPOLA,
categorías, planes y ofertas) es idempotente. La aplicación queda en `https://localhost:7006`.

El correo configurado en `Bootstrap:AdminEmails` recibe el rol de administrador cuando verifica su correo
(el enlace de verificación se encuentra en el `.eml` generado en `App_Data/mail`). Para crear un administrador
local, regístrate con el correo configurado en `Bootstrap:AdminEmails` y verifica el correo.

## Migraciones
```powershell
$env:LBD_CONNECTION_STRING = "Host=localhost;Port=5433;Database=lbd_dev;Username=postgres;Password=<contraseña>"
```

```powershell
dotnet ef migrations add <Nombre> -p src/LocalBusinessDirectory.Infrastructure -s src/LocalBusinessDirectory.Infrastructure -o Persistence/Migrations
```

```powershell
dotnet ef database update -p src/LocalBusinessDirectory.Infrastructure -s src/LocalBusinessDirectory.Infrastructure
```

(`dotnet-ef` 10 está declarado como herramienta local en `dotnet-tools.json`: `dotnet tool restore`.)

## Pruebas
```powershell
dotnet test
```

Las pruebas de integración crean una base de datos efímera `lbd_test_<guid>` en el clúster local (o en el
servidor indicado por la variable `LBD_TEST_CONNECTION`), aplican las migraciones reales con PostGIS y la
eliminan al terminar.

## Tailwind CSS
`dotnet build` del proyecto Web ejecuta `npm run build:css` si existe `node_modules`. Para desarrollo continuo:

```powershell
npm --prefix src/LocalBusinessDirectory.Web run watch:css
```
