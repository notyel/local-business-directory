# Reglas para agentes y colaboradores

## Librerías de terceros

- **No usar librerías que hayan pasado a ser de pago o que tengan una versión de pago.** Aplica a NuGet, npm y
  cualquier otra dependencia, tanto de la aplicación como de las pruebas y herramientas.
- Tampoco fijar una versión antigua gratuita de una librería que después pasó a ser de pago: se reemplaza.
- Antes de agregar o actualizar una dependencia, revisar su licencia y si el proyecto ofrece una edición comercial.
- Preferir lo que ya incluye .NET o el marco de pruebas antes de sumar una dependencia.

Librerías retiradas o que no se deben agregar:

| Librería | Motivo | En su lugar |
|---|---|---|
| FluentAssertions | De pago para uso comercial desde la versión 8 | `Assert` y `CollectionAssert` de MSTest |

## Skill `dotnet-best-practices`

Estas reglas prevalecen sobre la skill de `.claude/skills/dotnet-best-practices`:

- No usar FluentAssertions, aunque la skill lo recomiende: las pruebas usan MSTest con sus propias aserciones y Moq.
- No usar el patrón mediador ni manejadores de comandos.

## Fechas y zonas horarias (skill `dotnet-timezone`)

- Los instantes se guardan, comparan y pasan entre capas como `DateTime` con `Kind = Utc` (`timestamptz`). Las fechas
  de calendario van en `DateOnly` y las horas de atención en `TimeOnly`.
- La hora actual sale de `IClock` (en Mailing, de `TimeProvider`), nunca de `DateTime.Now`, `DateTime.Today` ni
  `DateTime.UtcNow`. En las vistas ya está inyectado como `Clock`.
- «Hoy» es `clock.ColombiaToday()`: `DateOnly.FromDateTime(utcNow)` da el día equivocado desde las 7:00 p. m.
- Toda conversión pasa por `ColombiaTime`; no se suman ni restan 5 horas a mano. Los meses se suman con
  `ColombiaTime.AddMonths`.
- No usar `DateTime.SpecifyKind` para tapar un `Unspecified`: es un error en el origen del dato.
- Aunque la skill los recomiende, no agregar `TimeZoneConverter` ni `NodaTime`: `TimeZoneInfo` ya resuelve IDs IANA y
  de Windows, y Colombia no tiene horario de verano.
