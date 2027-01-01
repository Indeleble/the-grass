# Historia 001: Datos de los tipos de acequia (estrecha y ancha)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), filas OH8 y OH2 (radio)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r1104-acequia-datos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1104: implementada)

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
- [x] `data/water/hydraulic_works/ditch_types.jsonc` (carpeta nueva autorizada por el usuario el 2026-12-23) con dos tipos de id estable, `narrow` y `wide` `[PREGUNTA: aplicada la recomendada: ids `narrow`/`wide`]`, cada uno con `ditch_width_m` (0,5 / 1; rango 0,5–1, D7), `ditch_depth_m` (0,3; 0,1–1), `max_ditch_depth_m` (1,2; 0,5–3), `default_ditch_slope_m_m` (0,003; 0–0,05) y `min_ditch_curve_radius_m` (2; 2–50). `[PREGUNTA: aplicada la recomendada: profundidad, tope y pendiente por tipo, como el radio, aunque la especificación los da como un valor; los dos tipos llevan los mismos]`. Test antes (aserción que falla: `Assert.Equal(0.5, types["narrow"].WidthM)`).
- [x] CA-25: un tipo con `ditch_width_m` mayor que 1 (y uno mayor que la celda, 2,5) no carga y el mensaje nombra el parámetro; un mod de datos puede añadir un tipo dentro del rango.
- [x] CA-40: sin `min_ditch_curve_radius_m`, o con 1,9 o 51, no carga y nombra el parámetro; con 2 y con 50 carga.
- [x] Comprobación cruzada al arrancar: `ditch_depth_m` ≤ `max_ditch_depth_m`, con su error.
- [x] Simulation recibe una tabla tipada (`DitchType`: ancho en cm, profundidades en unidades de `Elevation`, pendiente como `Ratio`, radio en mm), con los ids pasados a enteros al cargar. La tabla entra en la suma de contenido (es de simulación): el test de la suma lo comprueba.

## Archivos
Producción: 6 (la ficha contaba 5; se añade `QuantityConverter.TryLength`).
- data/water/hydraulic_works/ditch_types.jsonc (nuevo)
- data/water/hydraulic_works/ditch_types.schema.json (nuevo)
- src/Content/DitchTypeBinding.cs (nuevo; conversión y comprobación cruzada)
- src/Content/BaseGameContent.cs (registro de la tabla y del validador)
- src/Content/QuantityConverter.cs (`TryLength`: longitudes exactas en cm, mm o unidades de `Elevation`)
- src/Simulation/HydraulicWorks/DitchType.cs (nuevo)
Tests: tests/Simulation.Tests/Content/DitchTypeBindingTests.cs y QuantityConverterTests.cs.

## Fuera de alcance
- Parámetros de compuerta, conducto, pozo y shaduf (OH5, OH7; se añaden con sus historias).
- `ditch_slope_step_m_m` y demás valores de la herramienta: van con los de presentación (014).

## Deuda
- Exactas: TD-123 (`QuantityConverter.cs`) y TD-535 (`BaseGameContent.cs`); ninguna cumple su disparador (los mods no traen esquemas propios ni capas a `LoadWithPresentation`).

## Qué cambia en el hash, la huella y el soak
La suma de contenido cambia (tabla nueva de simulación); el hash de la partida no. Sin soak. Como cambia `data/`, pasar también las lentas de `Content`, `Session` y `SimCli`.

## Dependencias
- Depende de: nada (las dos carpetas nuevas, autorizadas el 2026-12-23).
- Desbloquea: 003, 005, 014.
- En paralelo con: 002.

## Evidencias
**Tipo**: Datos · **Exigido**: test de carga y de esquema en verde (el fallo inicial se anota igual, con su aserción).
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~DitchTypeBindingTests"` con firmas vacías: 10 fallan, 11 pasan (los de rango, que ya cumple el esquema).
- `LoadWithMods_ModThatAddsATypeInRange_AddsIt`: `Assert.Equal() Failure: Expected: 75, Actual: 0`
- `Load_DepthAboveItsMaximum_IsRejectedNamingTheType`: `Assert.Single() Failure: The collection was empty`
- `ContentHash_AnyValueOfAType_ChangesIt` (5 casos): `Assert.NotEqual() Failure: Strings are equal`
- `BaseData_Type_HasTheApprovedValues` (2 casos): la carga del juego base rechaza `ditch_types.jsonc`, que aún no tiene registro.
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Content|FullyQualifiedName~Architecture"`: 2791 pasan, 0 fallan. `dotnet build TheGrass.sln` con 0 avisos; `dotnet format --verify-no-changes` sin cambios.
Batería de la rama (2026-12-29, con la 001 y la 003): rápidas de `TheGrass.sln`, 3677 + 11361 pasan, 0 fallan, 1 omitido; lentas en Release: `Content` 381, `Session` 37, `SimCli` 30, 0 fallan. `dotnet format --verify-no-changes` sin cambios. SimCli `--seed 1 --days 1` con río: día 1 12:00 `b51f042d117a7f13` (igual que la referencia), 24:00 `6afe0a3b8f8d1725`; `data_hash` `ba4cc911cac4a8af…`. Tras los arreglos de la revisión (`6cbc0970e`, 2026-12-29): rápidas 3677 + 11379 pasan, 0 fallan, 1 omitido; lentas en Release de `Content`, `Session` y `SimCli`, 448 pasan, 0 fallan; formato sin cambios; hash con río y `data_hash` iguales a los de arriba.
**Desviaciones**: la tabla guarda el ancho en cm, así que el test compara `WidthCm == 50` y no `WidthM == 0.5` como decía el ejemplo del primer criterio. El mensaje de rango lo da el esquema.
**Decisiones propias**: `x-owner` `hydraulic_works`; una longitud más fina que la unidad guardada (p. ej. ancho 0,505 m) no carga; `ditch_depth_m` igual a `max_ditch_depth_m` carga.

## Revisión de código
Revisión independiente `r1106-revision-datos` (`previa-r1104-acequia-datos.md`, 2026-12-29): CON DEFECTOS. Arreglados aquí, aprobadas en el repaso (2026-12-29) del revisor:
- Hallazgo 3 (CA-25 sin test por mod): dos casos con `LoadWithMods`, ancho de 2,5 m y profundidad mayor que su máximo. Pasaban sin tocar el código: solo faltaba la cobertura.
- Hallazgo 4 (`TryLength` lanzaba): devuelve `AmountOutOfRange`. Fallo inicial: `Assert.Null() Failure: Value is not null`, con `System.OverflowException`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
