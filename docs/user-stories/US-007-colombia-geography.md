# US-007 · Geografía de Colombia

**Prioridad:** P0 · **Dependencias:** US-001 · **Actor:** sistema / visitante

## Descripción
Como visitante quiero seleccionar departamento y municipio, y como sistema necesito coordenadas de
referencia para cada municipio.

## Objetivo y valor de negocio
Cobertura nacional consistente con la codificación oficial DANE (DIVIPOLA), base para filtros, SEO y
búsqueda geográfica.

## Contexto y alcance
- Tablas `departments` (33) y `municipalities` (1.122) con código DANE, nombre, *slug* y punto
  geográfico (`geography`).
- Semilla idempotente desde `Seed/divipola.json` (datos abiertos datos.gov.co, recurso `gdxc-w37w`).
  El punto de cada departamento es el de su capital (o el promedio de sus municipios si falta).
- Selector dependiente departamento → municipio mediante *partial view*.
- Servicio para obtener el municipio más cercano a una coordenada.

## Reglas de negocio
- Los nombres se muestran en formato título respetando tildes ("Bogotá, D.C.", "San Andrés").
- Los *slugs* son únicos por departamento.

## Criterios de aceptación
1. Tras la semilla hay 33 departamentos y 1.122 municipios; ejecutarla otra vez no duplica datos.
2. `GET /geo/municipios?departamento=13` devuelve las opciones de Bolívar.
3. El municipio más cercano a (10.3910, -75.4794) es Cartagena de Indias.

## Validaciones y escenarios alternativos
- Departamento inexistente → lista vacía.

## Requisitos técnicos
NetTopologySuite, índice GiST, `IMemoryCache`.

## Seguridad
Datos públicos; sin entrada de usuario sin validar.

## Tareas
- [x] Entidades, configuración y semilla.
- [x] `IGeographyService` con caché.
- [x] Selector dependiente.
- [x] Pruebas.
