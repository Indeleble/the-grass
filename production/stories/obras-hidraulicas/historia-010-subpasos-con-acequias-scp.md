# Historia 010: Subpasos con acequias: `maxChannelDepth` y planificador SCp

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Hecha (2026-12-30)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1136-subpasos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (arreglos de la revisión previa r1140 y factor propio del canal)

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
- [x] N₂ = ⌈`StepSeconds` · √(g · h) / (`cfl_alpha` · `cfl_channel_factor` · L_min)⌉, sin `cfl_surface_factor` (nota del 2026-12-04; factor propio, decisión del usuario del 2026-12-29), con h = `MaxChannelDepth` en m y L_min en m. Caso numérico fijado en el test con los valores de `data/water/core/core.jsonc` (0,85 y 0,8), p. ej. h = 0,5 m, L_min = 141 cm. — `Plan_TakesTheGreaterOfSurfaceAndChannel` (h = 0,5 m, L = 141 cm → 139). El dato, su rango (0,1 a 1) y que es obligatorio: `WaterCoreDataTests`.
- [x] Frontera: con el río más hondo que la acequia, N = N₁ (D4: «gratis con río»); con una acequia de 1 m llena como agua más honda, N₂ manda y, en el escenario sin río de la 009, el test mide en cada subpaso (|u| + √(g h)) · dt / L ≤ 1 en todas las caras de canal. — `Plan_TakesTheGreaterOfSurfaceAndChannel` (frontera y «N₂ manda») y `ADeepDitchAsTheDeepestWater_KeepsTheCourantNumberUnderOne`: acequia cerrada con 1 m de agua, 120 pasos, Courant ≤ 1 en cada subpaso y 0 agua fuera de la zanja. No cubre un aporte grande de golpe (ver «Límite conocido»).
- [x] La oscilación medida en la revisión previa de la 009 desaparece: acequia de 60 caras de 1,41 m, aporte de 5 L/s, sin río ni más agua en el mapa, 600 pasos de 60 s. Con el planificador de hoy (23 subpasos, Courant 1,20) la lámina oscila entre 19 y 42 mm en los 300 últimos pasos; con 12 veces más subpasos queda en 31-32 mm. Test antes: con los subpasos de `Plan`, la lámina de los 300 últimos pasos se queda entre 30 y 33 mm `[PREGUNTA: aplicada la recomendada: 1 mm de margen a cada lado de lo medido con 12 veces más subpasos]`, con balance 0. — `AFedDitchAsTheDeepestWater_DoesNotSwing`. El aporte es de 300 unidades de 0,1 L por paso, o sea **0,5 L/s y no 5** (geometría tomada de la sesión de la revisión; con ella salen los mismos 19-42 y 31-32 mm).
- [x] Un canal puesto en el paso n con su celda ya mojada: N₂ usa el largo del paso n y la profundidad del resumen de n − R; test que fija ese comportamiento `[PREGUNTA: aplicada la recomendada: es lo de D4; el riesgo de los R pasos se acota con el test de Courant de arriba]`. — `AChannelPutOrRemoved_CountsFromItsOwnStep`, `Loading_ForgetsTheFaces_UntilTheTableComesAgain`.
- [x] El campo nuevo va en el hash del resumen y en los R resúmenes guardados: ida y vuelta con el mismo hash, y un guardado de `main` (resúmenes sin el campo) carga con `MaxChannelDepth` = 0 y el mismo hash (cambia el formato: `WaterSaving.cs:186`). — `Summary_WithoutChannelDepth_IsSavedAsBefore`, `Summary_WithChannelDepth_IsReadBack`, `ADitchWithWater_SavedAndLoaded_GoesOnWithTheSameHash` y `WaterChannelFlowTests.SaveWithoutChannels_OfMain_LoadsWithTheSameHash`.

## Archivos
Producción: 12 (la ficha preveía 4; 6 son del factor en `data/`, decidido por el usuario después).
- src/Simulation/Water/WaterChunkSummary.cs
- src/Simulation/Water/WaterChunkSummarizer.cs
- src/Simulation/Water/WaterSubstepPlanner.cs
- src/Simulation/Water/WaterSimulation.cs (quien llama al planificador; `WaterProcesses.cs` no cambia)
- src/Simulation/Water/WaterSaving.cs (formato del resumen)
- src/Simulation/Water/CpuWaterSolver.cs (da las zanjas al resumen; costura `Current` para los tests)
- Factor del canal: data/water/core/core.jsonc, data/water/core/core.schema.json, src/Content/WaterCoreBinding.cs, src/Simulation/Content/WaterCoreParameters.cs, src/Simulation/Water/WaterSolverParameters.cs, src/Simulation/Session/SessionWater.cs
Tests: `ChannelSubstepTests.cs` (nuevo), `WaterCoreDataTests.cs`, el comentario de `ChannelTestSolver.cs` y el campo nuevo donde se crean los parámetros (`WaterTestValley`, `WaterSubstepPlannerTests`, `SessionWater*Tests` y el arnés de GPU).

## Factor propio del canal (criterio 3, decidido)
Decisión del usuario, 2026-12-29: sí a los subcálculos de más. `cfl_channel_factor` = 0,8 en `data/water/core/core.jsonc`, solo en N₂. La nota en ADR-0020 D4 la pone la principal.

Por qué: N₂ no cuenta la velocidad del agua y, con 0,85 a secas, la oscilación de una acequia cerrada crece hasta pasar de Courant 1 y echar agua al campo, también con un río de 5 cm o de 1 m en el mapa. Medido en la revisión r1140 (60 caras de 1,41 m, 1 m de ancho, 1,2 m de hondo, 1 m de agua, pendiente 0,001, 120 pasos):

| Subpasos | Courant máximo | N | Agua fuera de la zanja |
|---|---|---|---|
| Sin N₂ (antes) | 1,87 | 95-107 | 6.285 L |
| N₂ sin factor | 1,12 | 159-176 | 191 L |
| N₂ con 0,8 | 0,80 | 199-217 | 0 L |

Cuesta un 25 % más de subpasos, solo cuando la acequia manda.

**Límite conocido**: un aporte grande (0,06 m³/s) entra de golpe una vez por paso de 60 s en la celda de cabeza y allí el Courant llegó a 3,9 (medido sin el factor): ningún planificador con resumen atrasado lo ve. Destino: la 034 (en `main`), que exige Courant ≤ 1 en todas las caras con el N de la 010 y mide con aporte en la cabecera; le falta añadir el caso de la acequia cerrada.

## Pregunta abierta: acequias muy cortas (hallazgo 1 de la revisión r1140)
`BuildDitchHandler` acepta caras desde 5 mm y N₂ junta la cara más corta del mapa con la zanja más honda, aunque sean de acequias distintas. ADR-0020 D4 cuenta con caras de 1,41 m o más. Medido por la revisión con un río de 1 m (158 subpasos sin acequias), **antes del factor 0,8**; con él, los valores en que manda la acequia suben un 25 %:

| Cara más corta | Zanja con 0,3 m de agua | Zanja con 1,2 m de agua |
|---|---|---|
| 1 m | 158 | 243 |
| 10 cm | 1.211 | 2.422 |
| 1 cm | 12.110 | 24.220 |

Hoy no llega al jugador (no hay herramienta y el resumen de la GPU no trae el campo). Sí llega con una orden de construir en la gemela, y al juego con la 012a y la 016.

**Decidido** (usuario, 2026-12-29): un largo mínimo para el cálculo del agua, sin limitar el trazo (nota de ADR-0020). Historias 047 y 048, antes de la 012a y la 016.

## Desviaciones
- `WaterSimulation` lleva el largo de las caras a partir de las ediciones de cada paso (clase `ChannelLengths`, en su mismo archivo), no `WaterProcesses` leyendo la rejilla.
- El guardado no cambia de versión: un resumen con agua en zanja empieza por la marca -2; sin ella, son los mismos bytes que en `main`.
- La regla de subpasos usa solo la lámina sobre el fondo y el largo de cara: no depende del ancho ni del hondo nominal (vale para la propuesta de 0,2 a 1 m).

## Fuera de alcance
- La GPU calcula el mismo campo en la 012.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Sin acequias, el hash de la partida no cambia. El del contenido (`data_hash`) sí, por el parámetro nuevo. Con acequias, cambia el número de subpasos.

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
**Fallo inicial del factor** (2026-12-29, con solo las firmas; filtro `ChannelSubstepTests` y `WaterCoreDataTests`): 65 con error, 31 superados.
- `ADeepDitchAsTheDeepestWater_KeepsTheCourantNumberUnderOne`: Range (0.5 - 1), Actual 1.1227; mirando antes el agua, Expected 0, Actual 2710 (271 L en el campo).
- `Plan_TakesTheGreaterOfSurfaceAndChannel`: Expected 139, Actual 111 (y 197/157, 98/79).
- `WaterCoreDataTests`: `cfl_channel_factor` «key not allowed» en el esquema.
**Casos que faltaban (hallazgo 3)**: el código ya los cumplía; cada test se comprobó rompiendo el código a propósito.
- `ARejectedStep_LeavesTheTableAsItWas`: tabla guardada antes de que el solver acepte el paso → Expected 50, Actual 111.
- `Summary_MarkedWithoutAnyChannelDepth_IsRefused`: marca -2 sin láminas aceptada → no salta `InvalidDataException`.
- `Summary_OfADitchLeftOut_StillReadsIt`: `Still` sin mirar las zanjas → Expected 1, Actual 0.
- `Summary_OfLessThanAUnitInTheDitch_RoundsUp`: redondeo hacia abajo → Expected 1, Actual 0.
**Verde final** (2026-12-29, con el factor): rápidas de `TheGrass.sln`: 3747 + 11660 pasan, 0 fallan, 1 omitido. Lentas de `Water`, `Content`, `Session` y `SimCli` en Release: 477 pasan, 0 fallan. SimCli `--seed 1 --days 1` con río: día 1 12:00 `53c88b320adbd892` y 24:00 `0c6d60f624eafa2c`, iguales que la referencia; `data_hash` cambia (`1798d6f9…`). Soak y arnés de GPU no pasados.
**Verde antes del factor** (2026-12-29): `dotnet build` sin warnings y `dotnet format --verify-no-changes` sin cambios. Rápidas de `TheGrass.sln`: 3747 + 11651 pasan, 0 fallan, 1 omitido. `Water` en Release, rápidas y lentas: 822 pasan. SimCli `--seed 1 --days 1` con río: día 1 12:00 `53c88b320adbd892` (igual que la referencia), 24:00 `0c6d60f624eafa2c`. Soak no pasado (sin acequias el hash no cambia).
**Deuda**: `comprobar-deuda`: TD-452 (EXACTA, `WaterChunkSummary.cs`) tiene destino, hidrología 036; no se paga aquí. TD-485 (EXACTA, `WaterSimulation.cs`), historia 046b. TD-434 (CARPETA): disparador no cumplido (no hay molino).

## Revisión de código
Revisión independiente r1140 (`production/informes/revisiones/previa-r1136-subpasos.md`): CON DEFECTOS, 3 hallazgos. Los tres, atendidos en la rama: el 1, anotado como pregunta abierta; el 2, resuelto con el factor y con destino en la 034; el 3, con un test por caso. Pendiente el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
