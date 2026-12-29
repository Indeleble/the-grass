# Historia 010: Subpasos con acequias: `maxChannelDepth` y planificador SCp

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: En curso (tras 007 y 009: el criterio 3 usa el escenario de la 009)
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
- [ ] El resumen por trozo gana `MaxChannelDepth`: la mayor lámina sobre el fondo de zanja (η − fondo, 007) entre las celdas con zanja del trozo, en entero de 0,1 mm; 0 sin zanjas. Test antes (aserción que falla: un trozo con una celda de zanja con 0,2 m de agua da 2.000).
- [ ] `Plan` recibe además el largo de cara de canal más corto (cm, de la tabla cuantizada, en el propio paso) y devuelve máx(N₁, N₂); N₂ = 0 sin canales, así que sin acequias N no cambia (tests de hoy en verde sin tocarlos).
- [ ] N₂ = ⌈`StepSeconds` · √(g · h) / (`cfl_alpha` · L_min)⌉, sin `cfl_surface_factor` (nota del 2026-12-04), con h = `MaxChannelDepth` en m y L_min en m. Caso numérico fijado en el test con los valores de `data/water/core/core.jsonc` (`cfl_alpha` 0,85), p. ej. h = 0,5 m, L_min = 141 cm.
- [ ] Frontera: con el río más hondo que la acequia, N = N₁ (D4: «gratis con río»); con una acequia de 1 m llena como agua más honda, N₂ manda y, en el escenario sin río de la 009, el test mide en cada subpaso (|u| + √(g h)) · dt / L ≤ 1 en todas las caras de canal.
- [ ] La oscilación medida en la revisión previa de la 009 desaparece: acequia de 60 caras de 1,41 m, aporte de 5 L/s, sin río ni más agua en el mapa, 600 pasos de 60 s. Con el planificador de hoy (23 subpasos, Courant 1,20) la lámina oscila entre 19 y 42 mm en los 300 últimos pasos; con 12 veces más subpasos queda en 31-32 mm. Test antes: con los subpasos de `Plan`, la lámina de los 300 últimos pasos se queda entre 30 y 33 mm `[PREGUNTA: aplicada la recomendada: 1 mm de margen a cada lado de lo medido con 12 veces más subpasos]`, con balance 0.
- [ ] Un canal puesto en el paso n con su celda ya mojada: N₂ usa el largo del paso n y la profundidad del resumen de n − R; test que fija ese comportamiento `[PREGUNTA: aplicada la recomendada: es lo de D4; el riesgo de los R pasos se acota con el test de Courant de arriba]`.
- [ ] El campo nuevo va en el hash del resumen y en los R resúmenes guardados: ida y vuelta con el mismo hash, y un guardado de `main` (resúmenes sin el campo) carga con `MaxChannelDepth` = 0 y el mismo hash (cambia el formato: `WaterSaving.cs:186`).

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/Water/WaterChunkSummary.cs
- src/Simulation/Water/WaterChunkSummarizer.cs
- src/Simulation/Water/WaterSubstepPlanner.cs
- src/Simulation/Water/WaterProcesses.cs (le pasa al planificador la cara más corta)
Tests: los de planificador y resumen.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
