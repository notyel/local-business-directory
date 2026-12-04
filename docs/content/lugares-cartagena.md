# Plan de contenido: lugares emblemáticos de Cartagena de Indias

Objetivo: publicar **35 lugares de interés** de Cartagena (municipio 13001) con contenido editorial
completo y galería de fotos con licencia libre, y mejorar los 3 lugares que ya existían.

## Cómo se ejecuta

El contenido vive en [`tools/PlaceContent/cartagena.json`](../../tools/PlaceContent/cartagena.json) y lo carga el
script [`tools/PlaceContent`](../../tools/PlaceContent/Program.cs), que usa los mismos servicios de la aplicación
(registro/edición de lugares y galería). Es idempotente: crea los lugares que faltan, actualiza los existentes
(por nombre y municipio) y solo importa las fotos que aún no están en la galería.

```powershell
dotnet run --project tools/PlaceContent -- --admin admin@directorio.test
dotnet run --project tools/PlaceContent -- --admin admin@directorio.test --solo "Las Bóvedas"
dotnet run --project tools/PlaceContent -- --admin admin@directorio.test --sin-fotos
```

Usa la cadena de conexión de los *user-secrets* del proyecto Web (o `ConnectionStrings__Default`) y guarda las
fotos en el almacenamiento configurado (`Storage:RootPath`). Las fotos se descargan de Wikimedia Commons con su
autor, licencia y enlace de origen; la ficha los muestra como créditos.

## Proceso por lugar

1. **Ubicación:** coordenadas tomadas de Wikipedia (artículos geolocalizados) u OpenStreetMap (Nominatim), y
   dirección o referencia reconocible.
2. **Contenido:** descripción corta (≤200), descripción, historia y contexto, información para visitantes,
   entradas, duración sugerida, mejor momento, accesibilidad, características y SEO (título ≤70, meta ≤160).
3. **Clasificación:** tipo de lugar y categoría (Monumentos, Museos, Parques y plazas, Playas, Naturaleza,
   Iglesias, Espacios culturales).
4. **Fotos:** búsqueda en Commons por nombre y cercanía; revisión visual de candidatas; selección de 5 a 10
   fotos variadas (vista general, detalles, ambiente) con leyenda en español; solo licencias PD, CC0, CC BY y
   CC BY-SA. La primera foto es la principal.
5. **Plantilla de galería** según el material: Portada (fotos fuertes y variadas), Editorial (pocas fotos con
   una protagonista), Cinemática (panorámicas) o Esencial.

## Criterios editoriales

- Datos verificables; sin precios ni horarios inventados. Donde no hay certeza se indica «consulta valores
  vigentes» o se deja el horario sin publicar.
- Tono informativo y cercano, en español de Colombia; cada texto aporta algo distinto (no repetir la descripción
  en la historia).
- Lugares históricos: fechas y personajes clave solo cuando son ampliamente documentados.

## Lugares

Estado: ✅ cargado con galería (5 o más fotos) · 🟡 cargado con pocas fotos libres o ninguna.

| # | Lugar | Tipo | Categoría | Fotos | Estado |
|---|-------|------|-----------|-------|--------|
| 1 | Castillo de San Felipe de Barajas (mejora) | Sitio histórico | Monumentos | 10 | ✅ |
| 2 | Torre del Reloj (mejora) | Lugar emblemático | Monumentos | 9 | ✅ |
| 3 | Centro Comercial Gran Manzana (mejora) | Otro | Lugares de interés | 0 | 🟡 |
| 4 | Murallas de Cartagena | Sitio histórico | Monumentos | 8 | ✅ |
| 5 | Plaza de Santo Domingo | Parque o plaza | Parques y plazas | 8 | ✅ |
| 6 | Iglesia de Santo Domingo | Sitio religioso | Iglesias | 8 | ✅ |
| 7 | Catedral de Santa Catalina de Alejandría | Sitio religioso | Iglesias | 9 | ✅ |
| 8 | Palacio de la Inquisición | Museo | Museos | 8 | ✅ |
| 9 | Plaza de Bolívar | Parque o plaza | Parques y plazas | 8 | ✅ |
| 10 | Santuario de San Pedro Claver | Sitio religioso | Iglesias | 10 | ✅ |
| 11 | Plaza de los Coches | Parque o plaza | Parques y plazas | 9 | ✅ |
| 12 | Las Bóvedas | Sitio histórico | Monumentos | 8 | ✅ |
| 13 | Baluarte de Santo Domingo | Mirador | Naturaleza y miradores | 8 | ✅ |
| 14 | Convento de La Popa | Mirador | Naturaleza y miradores | 8 | ✅ |
| 15 | Barrio Getsemaní | Espacio cultural | Espacios culturales | 10 | ✅ |
| 16 | Plaza de la Trinidad | Parque o plaza | Parques y plazas | 5 | ✅ |
| 17 | Plaza de San Diego | Parque o plaza | Parques y plazas | 5 | ✅ |
| 18 | Teatro Adolfo Mejía | Espacio cultural | Espacios culturales | 8 | ✅ |
| 19 | Museo del Oro Zenú | Museo | Museos | 8 | ✅ |
| 20 | Museo Naval del Caribe | Museo | Museos | 6 | ✅ |
| 21 | Museo de Arte Moderno de Cartagena | Museo | Museos | 2 | 🟡 |
| 22 | Casa Museo Rafael Núñez | Museo | Museos | 3 | 🟡 |
| 23 | Monumento a los Zapatos Viejos | Monumento | Monumentos | 6 | ✅ |
| 24 | Monumento a la India Catalina | Monumento | Monumentos | 7 | ✅ |
| 25 | Camellón de los Mártires | Parque o plaza | Parques y plazas | 4 | 🟡 |
| 26 | Parque del Centenario | Parque o plaza | Parques y plazas | 9 | ✅ |
| 27 | Muelle de los Pegasos | Lugar emblemático | Monumentos | 8 | ✅ |
| 28 | Plaza de la Aduana | Parque o plaza | Parques y plazas | 8 | ✅ |
| 29 | Iglesia de Santo Toribio | Sitio religioso | Iglesias | 6 | ✅ |
| 30 | Fuerte de San Sebastián del Pastelillo | Sitio histórico | Monumentos | 1 | 🟡 |
| 31 | Playa de Bocagrande | Playa | Playas | 8 | ✅ |
| 32 | Fuerte de San Fernando de Bocachica | Sitio histórico | Monumentos | 7 | ✅ |
| 33 | Islas del Rosario | Área natural | Naturaleza y miradores | 7 | ✅ |
| 34 | Playa Blanca (Barú) | Playa | Playas | 8 | ✅ |
| 35 | La Boquilla | Playa | Playas | 6 | ✅ |

## Pendientes conocidos

- **Horarios** de museos, iglesias y fuertes: verificar con cada institución antes de publicarlos.
- **Tarifas**: los valores cambian cada año; se remiten a la taquilla o al sitio oficial.
- **Espacios abiertos todo el día** (plazas, playas, monumentos): el modelo de horarios no tiene «abierto 24
  horas»; hoy se indica en el texto.
- **Accesibilidad**: solo está publicada en el Castillo de San Felipe. En los demás lugares falta confirmarla en sitio.
- **Pocas fotos libres**: Gran Manzana (0), Pastelillo (1), Museo de Arte Moderno (2), Casa Rafael Núñez (3) y
  Camellón de los Mártires (4) necesitan fotos propias.
- **Teatro Adolfo Mejía**: hay obras anunciadas en 2026; confirmar si está abierto.
- **Textos**: se contrastaron con fuentes los datos históricos de Castillo, Torre del Reloj, Teatro, Santo Toribio,
  Museo Naval, Pegasos, Pastelillo, Zapatos Viejos, La Popa y Bocachica. El resto necesita revisión editorial.
