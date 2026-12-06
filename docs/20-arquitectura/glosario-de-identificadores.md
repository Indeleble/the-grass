---
titulo: Glosario de identificadores
sistema: arquitectura
estado: borrador
fecha: 2026-12-05
relacionados:
  - docs/40-decisiones/adr-0026-identificadores-en-ingles.md
  - docs/20-arquitectura/requisitos-tecnicos.md
---

# Glosario de identificadores

Una sola palabra inglesa por término de diseño, usada siempre igual en código, datos, rutas, identificadores y mods (`TR-idioma-001`). Ortografía británica, con los verbos en `-ise`; los nombres que impone .NET, Godot o una librería externa se escriben como en su API.

Lo mantiene la sesión principal. Un término que no esté se añade en la historia que lo introduce; no se improvisa en el código. La convención para formar nombres y las equivalencias de lo que ya existe están en [ADR-0026](../40-decisiones/adr-0026-identificadores-en-ingles.md). El punto de partida son sus tablas, aceptadas por el usuario el 2026-12-05.

## Sistemas

| Español | Inglés |
|---|---|
| partida | `game` |
| mundo | `world` |
| tiempo | `time` |
| clima | `climate` |
| guardado | `saves` |
| generación del mapa | `map_generation` |
| inicio y fin | `start_and_end` |
| opciones y mods | `options_and_mods` |
| suelo | `soil` |
| terraformación | `terraforming` |
| agua | `water` |
| ecología / vegetación | `ecology` / `vegetation` |
| hidrología | `hydrology` |
| agricultura / cultivos | `agriculture` / `crops` |
| obras hidráulicas | `waterworks` |
| riego | `irrigation` |
| producción | `production` |
| recursos y materiales | `resources` |
| minería | `mining` |
| procesos y subproductos | `processes` |
| recolección | `gathering` |
| zonas | `zones` |
| logística | `logistics` |
| almacenamiento | `storage` |
| caminos | `roads` |
| construcción | `construction` |
| edificios | `buildings` |
| obras | `worksites` |
| colonos | `settlers` |
| atributos y habilidades | `attributes` |
| ciclo de vida | `lifecycle` |
| necesidades | `needs` |
| ocio | `leisure` |
| trabajo | `work` |
| transporte | `transport` |
| interfaz | `ui` |
| avisos | `alerts` |
| cámara y controles | `camera_and_controls` |
| capas de información | `info_layers` |
| ciclo de luz | `daylight` |
| herramientas de trazado | `layout_tools` |
| idioma y textos | `language_and_text` |

## Términos

| Español | Inglés |
|---|---|
| paso (de mundo) | `step` |
| estación | `season` |
| jornada | `workday` |
| colono | `settler` |
| fundador | `founder` |
| puesto (de trabajo) | `post` |
| viaje | `trip` |
| acequia | `ditch` |
| compuerta | `gate` |
| montón | `pile` |
| caseta | `hut` |
| anegado / inundado / bajo agua | `waterlogged` / `flooded` / `underwater` |
| lámina (de agua) | `sheet` |
| cuenta de mundo | `world count` (sufijo `_world`) |
| etiqueta | `tag` |
| archivos de idioma | `locale` |
| sexo / mujer / hombre | `sex` / `female` / `male` |
| orientación / heterosexual / homosexual / bisexual | `orientation` / `heterosexual` / `homosexual` / `bisexual` |
| `prob_mujer`, `pesos_orientacion` | `female_probability`, `orientation_weights` |
| listas de nombres (mujer, hombre, neutra) | `female_names`, `male_names`, `neutral_names` |
| fertilidad por edad (mujer, hombre) | `female_fertility_by_age`, `male_fertility_by_age` |

## Preguntas abiertas

Ninguna.
