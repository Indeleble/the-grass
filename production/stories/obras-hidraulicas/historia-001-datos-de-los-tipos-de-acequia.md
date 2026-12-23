# Historia 001: Datos de los tipos de acequia (estrecha y ancha)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH8 y OH2 (radio)
> **Estado**: Bloqueada (espera la respuesta del usuario sobre la carpeta nueva de `data/`; después, Lista)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: decisión del usuario del 2026-12-23 (acequia de 0,5 y 1 m justo después de la zanja de 2 m). Todo lo demás de la acequia lee estos valores: la solera (003), el comando (005) y la herramienta (014).
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Parámetros» (`ancho_acequia_m`, `profundidad_acequia_m`, `profundidad_max_acequia_m`, `pendiente_trazado_defecto`, `radio_curva_min_acequia_m`) y la validación del final de esa sección; regla 1 (tipos en datos, ampliables por mods).
**Pruebas**: CA-25, CA-40.
**Requisitos**: TR-trazado-012 (radio mínimo en datos).
**ADR**: ADR-0020 (aprobado), D2 (radio 2 m, rango 2–50 m, por tipo) y D10; ADR-0007 (aprobado), datos validados al arrancar; ADR-0026 (aprobado), nombres en inglés.
**Ensamblados**: Content y Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `data/water/` tiene `core/` e `hydrology/`; no hay carpeta de obras hidráulicas. La especificación propone `data/agua/obras-hidraulicas/` (nombre anterior a ADR-0026; la ruta en inglés es la que manda, y la especificación queda para la principal); la épica propone `data/water/hydraulic_works/`.
- Los tipos de camino son el modelo: `data/logistics/roads/types.jsonc` y su esquema, `src/Content/RoadTypeBinding.cs` y `RoadTypeValidator.cs`, registrados en `src/Content/BaseGameContent.cs:129`.
- Nombres ya en el glosario (`docs/20-arquitectura/glosario-de-identificadores.md`): `ditch_width_m` (:299), `ditch_depth_m` y `max_ditch_depth_m` (:324), `default_ditch_slope_m_m` (:340), `min_ditch_curve_radius_m` (:273).

## Criterios de aceptación
- [ ] `data/water/hydraulic_works/ditch_types.jsonc` `[PREGUNTA al usuario: carpeta nueva; propuesta `data/water/hydraulic_works/`, junto a `core` e `hydrology`]` con dos tipos de id estable, `narrow` y `wide` `[PREGUNTA: aplicada la recomendada: ids `narrow`/`wide`]`, cada uno con `ditch_width_m` (0,5 / 1; rango 0,5–1, D7), `ditch_depth_m` (0,3; 0,1–1), `max_ditch_depth_m` (1,2; 0,5–3), `default_ditch_slope_m_m` (0,003; 0–0,05) y `min_ditch_curve_radius_m` (2; 2–50). `[PREGUNTA: aplicada la recomendada: profundidad, tope y pendiente por tipo, como el radio, aunque la especificación los da como un valor; los dos tipos llevan los mismos]`. Test antes (aserción que falla: `Assert.Equal(0.5, types["narrow"].WidthM)`).
- [ ] CA-25: un tipo con `ditch_width_m` mayor que 1 (y uno mayor que la celda, 2,5) no carga y el mensaje nombra el parámetro; un mod de datos puede añadir un tipo dentro del rango.
- [ ] CA-40: sin `min_ditch_curve_radius_m`, o con 1,9 o 51, no carga y nombra el parámetro; con 2 y con 50 carga.
- [ ] Comprobación cruzada al arrancar: `ditch_depth_m` ≤ `max_ditch_depth_m`, con su error.
- [ ] Simulation recibe una tabla tipada (`DitchType`: ancho en cm, profundidades en unidades de `Elevation`, pendiente como `Ratio`, radio en mm), con los ids pasados a enteros al cargar. La tabla entra en la suma de contenido (es de simulación): el test de la suma lo comprueba.

## Archivos
Producción: 5 (≤ 5).
- data/water/hydraulic_works/ditch_types.jsonc (nuevo)
- data/water/hydraulic_works/ditch_types.schema.json (nuevo)
- src/Content/DitchTypeBinding.cs (nuevo; validación y conversión, como `RoadTypeBinding`)
- src/Content/BaseGameContent.cs (registro de la tabla)
- src/Simulation/HydraulicWorks/DitchType.cs (nuevo) `[PREGUNTA al usuario: carpeta nueva `src/Simulation/HydraulicWorks/`, junto a `Roads/`, para la entidad acequia (004, 005); alternativa: `src/Simulation/Water/Ditches/`]`
Tests: los de `DitchTypeBinding` (nuevos, en `tests/Simulation.Tests/Content/` o donde estén los de `RoadTypeBinding`) y el de la suma de contenido.

## Fuera de alcance
- Parámetros de compuerta, conducto, pozo y shaduf (OH5, OH7; se añaden con sus historias).
- `ditch_slope_step_m_m` y demás valores de la herramienta: van con los de presentación (014).

## Deuda
- `comprobar-deuda.ps1` en la fase 2 con los archivos de arriba (hoy solo hay deudas de CARPETA en `src/Content/`).

## Qué cambia en el hash, la huella y el soak
La suma de contenido cambia (tabla nueva de simulación); el hash de la partida no. Sin soak. Como cambia `data/`, pasar también las lentas de `Content`, `Session` y `SimCli`.

## Dependencias
- Depende de: la respuesta del usuario sobre las dos carpetas nuevas.
- Desbloquea: 003, 005, 014.
- En paralelo con: 002.

## Evidencias
**Tipo**: Datos · **Exigido**: test de carga y de esquema en verde (el fallo inicial se anota igual, con su aserción).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
