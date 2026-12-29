# Historia 010: Subpasos con acequias: `maxChannelDepth` y planificador SCp

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Implementada (criterio 3 cumplido solo en parte: pregunta abierta abajo)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1136-subpasos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1119: caso de la oscilación, de la revisión previa de la 009)

## Contexto
**Origen**: cuando una acequia es el agua más honda del mapa (lejos del río, con la zanja llena), sus caras cortas (1,414 m a 45°) piden más subpasos que la superficie. Sin esto, el paso puede ser inestable. Historia de núcleo (criterios revisados por `qa-tester` antes de `Lista`).
**Especificación**: `agua/obras-hidraulicas` (aprobada), caso límite 17 (la velocidad no cambia el resultado).
**Pruebas**: CA-23.
**Requisitos**: TR-agua-016.
**ADR**: ADR-0020 (aprobado), D4 (N = máx(N₁, N₂), global, con la cara más corta de la tabla en cm y el mayor `maxChannelDepth` del resumen k − R); notas del 2026-12-04 (el factor de la superficie no se aplica al canal); `agua-nucleo.md` §4.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `WaterSubstepPlanner.Plan(WaterChunkSummary laggedSummary, WaterSolverParameters parameters)` (`src/Simulation/Water/WaterSubstepPlanner.cs:18`) solo usa `maxDepth`. `WaterChunkSummary` (`WaterChunkSummary.cs:17`) no tiene campo de canal. Los R resúmenes pendientes se guardan con el agua.

## Criterios de aceptación
- [x] El resumen por trozo gana `MaxChannelDepth`: la mayor lámina sobre el fondo de zanja (η − fondo, 007) entre las celdas con zanja del trozo, en entero de 0,1 mm; 0 sin zanjas. Test antes (aserción que falla: un trozo con una celda de zanja con 0,2 m de agua da 2.000). — `Summary_TellsTheWaterOverTheFloorOfTheDitch`, `Summary_WithoutDitches_HasNoChannelDepth`, `Summary_OfTheChunkNextToANewDitch_ReadsIt`. El campo se llama `MaxChannelDepthTenthsOfMillimetre`, como el de la superficie.
- [x] `Plan` recibe además el largo de cara de canal más corto (cm, de la tabla cuantizada, en el propio paso) y devuelve máx(N₁, N₂); N₂ = 0 sin canales, así que sin acequias N no cambia (tests de hoy en verde sin tocarlos). — `Plan_TakesTheGreaterOfSurfaceAndChannel`, `Plan_OfADryMapWithChannels_TakesTheMinimum`, `TheShortestFaceOfTheTable_Rules`; los tests anteriores del planificador, sin tocar.
- [x] N₂ = ⌈`StepSeconds` · √(g · h) / (`cfl_alpha` · L_min)⌉, sin `cfl_surface_factor` (nota del 2026-12-04), con h = `MaxChannelDepth` en m y L_min en m. Caso numérico fijado en el test con los valores de `data/water/core/core.jsonc` (`cfl_alpha` 0,85), p. ej. h = 0,5 m, L_min = 141 cm. — `Plan_TakesTheGreaterOfSurfaceAndChannel` (h = 0,5 m, L = 141 cm → 111).
- [ ] Frontera: con el río más hondo que la acequia, N = N₁ (D4: «gratis con río»); con una acequia de 1 m llena como agua más honda, N₂ manda y, en el escenario sin río de la 009, el test mide en cada subpaso (|u| + √(g h)) · dt / L ≤ 1 en todas las caras de canal. **Cumplido en parte**: la frontera y «N₂ manda», sí (`Plan_TakesTheGreaterOfSurfaceAndChannel`); el Courant ≤ 1, solo en los 30 primeros pasos de una acequia cerrada de 1 m (`ADeepDitchAsTheDeepestWater_KeepsTheCourantNumberUnderOne`), no en general (ver «Pregunta abierta»).
- [x] La oscilación medida en la revisión previa de la 009 desaparece: acequia de 60 caras de 1,41 m, aporte de 5 L/s, sin río ni más agua en el mapa, 600 pasos de 60 s. Con el planificador de hoy (23 subpasos, Courant 1,20) la lámina oscila entre 19 y 42 mm en los 300 últimos pasos; con 12 veces más subpasos queda en 31-32 mm. Test antes: con los subpasos de `Plan`, la lámina de los 300 últimos pasos se queda entre 30 y 33 mm `[PREGUNTA: aplicada la recomendada: 1 mm de margen a cada lado de lo medido con 12 veces más subpasos]`, con balance 0. — `AFedDitchAsTheDeepestWater_DoesNotSwing`. El aporte es de 300 unidades de 0,1 L por paso, o sea **0,5 L/s y no 5** (geometría tomada de la sesión de la revisión; con ella salen los mismos 19-42 y 31-32 mm).
- [x] Un canal puesto en el paso n con su celda ya mojada: N₂ usa el largo del paso n y la profundidad del resumen de n − R; test que fija ese comportamiento `[PREGUNTA: aplicada la recomendada: es lo de D4; el riesgo de los R pasos se acota con el test de Courant de arriba]`. — `AChannelPutOrRemoved_CountsFromItsOwnStep`, `Loading_ForgetsTheFaces_UntilTheTableComesAgain`.
- [x] El campo nuevo va en el hash del resumen y en los R resúmenes guardados: ida y vuelta con el mismo hash, y un guardado de `main` (resúmenes sin el campo) carga con `MaxChannelDepth` = 0 y el mismo hash (cambia el formato: `WaterSaving.cs:186`). — `Summary_WithoutChannelDepth_IsSavedAsBefore`, `Summary_WithChannelDepth_IsReadBack`, `ADitchWithWater_SavedAndLoaded_GoesOnWithTheSameHash` y `WaterChannelFlowTests.SaveWithoutChannels_OfMain_LoadsWithTheSameHash`.

## Archivos
Producción: 6 (la ficha preveía 4).
- src/Simulation/Water/WaterChunkSummary.cs
- src/Simulation/Water/WaterChunkSummarizer.cs
- src/Simulation/Water/WaterSubstepPlanner.cs
- src/Simulation/Water/WaterSimulation.cs (quien llama al planificador; `WaterProcesses.cs` no cambia)
- src/Simulation/Water/WaterSaving.cs (formato del resumen)
- src/Simulation/Water/CpuWaterSolver.cs (da las zanjas al resumen; costura `Current` para los tests)
Tests: `ChannelSubstepTests.cs` (nuevo) y el comentario de `ChannelTestSolver.cs`.

## Pregunta abierta (criterio 3)
N₂ no cuenta la velocidad (ADR-0020, nota del 2026-12-04: «SCp no lleva la velocidad») y con `cfl_alpha` 0,85 queda un margen de Froude de 0,18. Medido con el planificador nuevo, acequia de 60 caras de 1,41 m con 1 m de agua y sin más agua, 120 pasos:

| Factor extra en N₂ | Courant máximo |
|---|---|
| ninguno (lo implementado) | 1,10-1,14 (con fondo 0,001 y 1 m de ancho pasa de 1 en el paso 59); quieta, 0,85 |
| 0,8 | 0,80-0,93 |
| 0,7 | 0,70-0,84 |
| sin N₂ (antes) | 1,9-3,7 |

Con 0,85 la oscilación de una acequia cerrada crece despacio hasta llenar la zanja (1,2 m); balance 0. Además, un aporte grande (0,06 m³/s) entra de golpe una vez por paso de 60 s en la celda de cabeza y allí el Courant llega a 3,9: ningún planificador con resumen atrasado lo ve.

`[PREGUNTA: factor propio del canal en data/water/core (p. ej. cfl_channel_factor 0,8), con nota en ADR-0020 D4; unos +25 % de subpasos solo cuando una acequia es el agua más honda. Recomendado: sí. No aplicado: cambia un ADR aprobado y la fórmula del criterio 3 de esta ficha.]`

## Desviaciones
- `WaterSimulation` lleva el largo de las caras a partir de las ediciones de cada paso (clase `ChannelLengths`, en su mismo archivo), no `WaterProcesses` leyendo la rejilla.
- El guardado no cambia de versión: un resumen con agua en zanja empieza por la marca -2; sin ella, son los mismos bytes que en `main`.
- La regla de subpasos usa solo la lámina sobre el fondo y el largo de cara: no depende del ancho ni del hondo nominal (vale para la propuesta de 0,2 a 1 m).

## Fuera de alcance
- La GPU calcula el mismo campo en la 012.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Sin acequias, nada. Con acequias, el número de subpasos.

## Dependencias
- Depende de: 007 y 009 (el escenario sin río de S-7c es de la 009; aquí se comprueba que el Courant del canal queda ≤ 1 con el planificador).
- Desbloquea: 012.
- En serie con: 002 y 009 (comparten `WaterProcesses.cs` y el solver).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~ChannelSubstepTests`, con solo las firmas): 10 con error, 6 superados.
- `Summary_TellsTheWaterOverTheFloorOfTheDitch`: Expected 2000, Actual 0.
- `Plan_TakesTheGreaterOfSurfaceAndChannel`: Expected 111, Actual 50 (y 157/79, 79/50).
- `AChannelPutOrRemoved_CountsFromItsOwnStep`: Expected 111, Actual 50.
- `Summary_WithChannelDepth_IsReadBack`: Expected 5000, Actual 0.
- `AFedDitchAsTheDeepestWater_DoesNotSwing`: Range (0.030 - 0.033), Actual 0.019275.
**Verde final** (2026-12-29): `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. Rápidas de `TheGrass.sln`: 3747 + 11651 pasan, 0 fallan, 1 omitido. `Water` en Release, rápidas y lentas: 822 pasan. SimCli `--seed 1 --days 1` con río: día 1 12:00 `53c88b320adbd892` (igual que la referencia), 24:00 `0c6d60f624eafa2c`. Soak no pasado (sin acequias el hash no cambia).
**Deuda**: `comprobar-deuda`: TD-452 (EXACTA, `WaterChunkSummary.cs`) tiene destino, hidrología 036; no se paga aquí. TD-485 (EXACTA, `WaterSimulation.cs`), historia 046b. TD-434 (CARPETA): disparador no cumplido (no hay molino).

## Revisión de código
Pendiente: revisión independiente (agua y simulación), `production/informes/revisiones/previa-r1136-subpasos.md`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
