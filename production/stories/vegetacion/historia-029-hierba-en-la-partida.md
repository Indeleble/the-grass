# Historia 029: La hierba en la partida: montaje y guardado

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r838-veg-029
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
**Condición previa**: ninguna (`src/Simulation/Vegetation/` ya existe y está autorizada).
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), Reglas 21 y 24; «Casos límite» (guardado)
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-01, CA-33, CA-35
**Requisitos**: TR-veg-005, TR-veg-006
**ADR**: [ADR-0029](../../../docs/40-decisiones/adr-0029-raiz-de-composicion-de-la-partida.md) — raíz de composición (estado: aprobado); [ADR-0012](../../../docs/40-decisiones/adr-0012-guardado-y-carga.md) — guardado (estado: aprobado); [ADR-0008](../../../docs/40-decisiones/adr-0008-rejilla-del-terreno.md) — rejilla del terreno, D7 (estado: aprobado)
**Resumen del ADR**: 0029: cada sistema se monta en la raíz con sus puertos; la lista dorada fija el orden de los procesos; 0012: cada dueño exporta e importa su estado en su sección; 0008 (D7): la rejilla publica al cerrar la fase 1 las celdas cambiadas de ese paso (`TerrainChangeSet`), y vegetación las lee en la fase 2 con un proceso suyo.
**Versión del ADR**: 0029 = 2026-12-12, 0012 = 2026-12-02, 0008 = 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista; valores en `data/`; escribir solo el estado propio.
- Prohibido: Godot, `float`, `Random` y fechas del sistema en `Simulation`.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [x] `GameSession` monta la hierba; SimCli y el juego usan esa misma raíz. (`Build_RegistersTheStatesByTheirWrappersAndSavesAtStepZero`; SimCli crea la partida con la misma raíz)
- [x] La raíz compone `FreeCells` (historia 026) con todos los dueños reales en `FreeCellSources`: agua, recursos (montones), acopios, caminos (`RoadSurfaceCells`), obras y edificios (`IRoadObstacleReader`). Si [caminos 010d-1](../caminos/historia-010d-1-pasarela-construir-sin-tocar-el-terreno.md) ya está hecha, `RoadSurfaceCells` recibe su `IRoadDecks` y un test en la partida comprueba que bajo el tablero crece hierba; si no, lo monta [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md). Un test en la partida comprueba que la celda bajo un camino empezado no está libre y no le crece hierba: esos dueños son opcionales y sin test uno sin montar no se notaría. (`Grass_DoesNotGrowOnWhatTheOwnersOfTheGameTakeUp`, con los cinco dueños que existen; `Grass_DoesNotGrowUnderTheBuildingsAndStoragesOfTheObstaclesOfTheGame` para los edificios: `Buildings` lee `SessionPorts.StockpileObstacles`, donde `Building` y `Storage` ocupan y `Footbridge` no. La 010d-1 no está hecha: los tableros quedan para la 031a)
- [x] Un proceso diario la actualiza una vez por día, con cadencia `DayClose`, en el paso que cierra el día (regla 24; `partida/tiempo`, regla 12). Lee los estados de las celdas del día anterior, porque los de este se publican R pasos después (ADR-0002 D5). La lista dorada de orden lo incluye. (`TheGrass_MovesOnceADayInTheStepThatClosesIt`, `Order_OfTheProcessesOfTheRoot_IsThisOne`)
- [x] Otro proceso, de cada paso (fase `PerStep`), lee `TerrainChangeSet` y vacía las celdas cambiadas con la operación de la 028. Solo usa los cambios si son del paso en curso. También está en la lista dorada. (`TerrainChanges_AreOnlyUsedInTheirStep`, `Order_OfTheProcessesOfTheRoot_IsThisOne`)
- [x] CA-33 en la partida: una obra a mediodía deja a 0 la hierba verde y seca de sus celdas y entrega su masa **en ese mismo paso**, sin esperar al cierre del día. El test hace la obra en un paso normal, y otro caso la hace en el paso que cierra el día, en el que corre el proceso diario de la hierba. (`AWork_TakesTheGrassOfItsCellsInItsOwnStep`, los dos casos)
- [x] La hierba lee la humedad por cercanía al agua (040), montada sobre los `CellWaterStates` de la partida. Si el puerto `SessionPorts.CellMoisture` trae una humedad de verdad, usa esa. La cercanía solo se crea si no la trae: con humedad de verdad no se reserva su memoria. Un test por caso. (`Moisture_RealOne_TakesThePlaceOfTheDistanceToTheWater`, `Moisture_WithoutARealOne_IsTheDistanceToTheWaterOfTheGame`)
- [x] En la partida, con un agua nueva que ya está al cerrar el día d, una celda de limo libre a 2 m empieza a reverdecer en el cierre del día d + 1; una a 20 m o más del agua sigue en 0. (`GroundBesideNewWater_StartsToGreenAtTheCloseOfTheNextDay`)
- [x] Con un solver que entrega la lámina tarde, como el de la tarjeta gráfica, el hash es el mismo que con la gemela. (`Days_WithASolverThatHandsItsSheetsLate_GiveTheSameHash`)
- [x] CA-35 con hierba (verde, seca y humedad efectiva): guardar a mitad de año, cargar y seguir da el mismo hash que no parar. Un guardado sin la sección de la hierba se rechaza con su mensaje. (`SavedInTheMiddleOfAYearAndLoaded_GoesOnWithTheHashOfTheGameNeverSaved`, `ASaveWithoutTheGrass_IsRefusedByItsName`, `HerbaceousSavingTests`)
- [x] Soak corto (`--seed 1 --days 10`), dos veces, con el mismo hash; línea base renovada con OK del usuario. Hecho el 2026-12-26 por la principal: dos ejecuciones idénticas y `baseline-s1-d10.json` creada (`production/informes/soak/soak-s1-d10-2026-12-26.md`).
- [x] Rendimiento: el de la 028, medido ahora en la partida. (`ADayOfTheGrass_InAGameOfFourKilometres_FitsItsTime`)
- [x] Memoria: con un mapa de 4 km, un test mide en la partida lo que añade la hierba sin contar sus tres capas (marcas, tablas, suelo por trozo y sobrante de la 028, más la humedad por cercanía de la 040) y no pasa de 20 MB `[PREGUNTA: aplicada la recomendada: los topes de los bancos de la 028 y la 040, redondeados]`. La cifra queda en Evidencias; si cuenta o no contra los 128 MB de D9 lo decide el usuario (ADR-0008, pregunta 11). (`Grass_InAGameOfFourKilometres_FitsItsMemory`)

## Notas de implementación
- Es el cableado pronto de la épica (práctica 4). Antes se apoyaba en la 012 y la 013, que son de plantas y quedan aplazadas: ahora crea ella `SessionVegetation`, como `SessionRoads`.
- El cambio de terreno no puede esperar al proceso diario: `TerrainChangeSet` solo guarda lo de un paso, así que al cerrar el día la obra de mediodía ya no está. El agua lo lee igual (`WaterProcesses.cs`, `TerrainChanges.Step == step`).
- Si la obra cae en el paso en que corre el proceso diario, primero se vacía la celda (fase 2) y luego corre el diario (fase 3): la hierba puede empezar a crecer desde 0 en ese mismo paso.
- El día de retraso frente al agua es el que ADR-0002 D5 fija para quien lee esos estados en el cierre, y con 10 días naturales de memoria de humedad no se nota. El primer cierre lee los estados del agua asentada al crear la partida.
- `SessionPorts.CellMoisture` sigue vacío: `soil_moisture` no sale de los sistemas ausentes y los estados de las celdas no cambian.
- El guardado va en la misma historia: `SessionStates.RequireSavable` no deja montar un estado del hash que no se pueda guardar.
- `vegetation` sigue entre los sistemas ausentes: faltan las plantas.

**Decisiones propias**
- `[PREGUNTA: aplicada la recomendada]` Lo que la hierba entrega al suelo solo se suma (`OrganicMatterTally`): ni se guarda ni entra en el hash, así que tras cargar la suma empieza en 0. Nadie de la partida la lee; el sistema de suelo la sustituirá por su propio estado, que sí irá en los dos.
- `[PREGUNTA: aplicada la recomendada]` El tope de tiempo en la partida es de 20 ms: los 15 de la 028 más los 5 de la cercanía al agua (040), que ahora corre en el mismo proceso.
- Los procesos se llaman `vegetation.daily` y `vegetation.terrain_changes`. La hierba reparte su trabajo con el mismo ejecutor que el agua (todos los núcleos).
- Un acopio que cierra el paso o un camino que no mueve tierra no son «cambios del terreno»: su hierba se seca poco a poco (regla 18), no se quita de golpe.
- En el guardado, una cobertura o una humedad fuera de rango se rechaza y no cambia nada.

## Fuera de alcance
- La humedad de verdad (021) y el arranque de la hierba en su objetivo (021b).
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Simulation/Session/SessionVegetation.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Vegetation/VegetationDayProcess.cs (nuevo)
- src/Simulation/Vegetation/VegetationTerrainChangeProcess.cs (nuevo)
- src/Simulation/Vegetation/HerbaceousSaving.cs (antes `HerbaceousHashing.cs`: el hash y el guardado escriben lo mismo)
- Test: tests/Simulation.Tests/Session/SessionVegetationTests.cs y SessionVegetationCostTests.cs (nuevos), tests/Simulation.Tests/Vegetation/HerbaceousSavingTests.cs (nuevo), ProcessOrderGoldenTests.cs y GameSessionTests.cs
- El refactor de la raíz (TD-521) va aparte, en [montaje 041](../montaje/historia-041-los-sistemas-del-terreno-salen-del-constructor.md).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test` si cambia la simulación.
**Fallo inicial**:

`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionVegetation|FullyQualifiedName~HerbaceousSavingTests|FullyQualifiedName~ProcessOrderGoldenTests|FullyQualifiedName~GameSessionTests.Build_Registers"`, 2026-12-26, con las firmas vacías: 21 fallan y pasa 1 (`AbsentSystems_StillNameVegetationAndTheMoisture`, que pide que nada cambie). Por ejemplo:

```
GroundBesideNewWater_StartsToGreen...       Assert.NotEqual() Failure  Expected: Not 0            Actual: 0
TheGrass_MovesOnceADayInTheStep...          Assert.Equal() Failure     Expected: 18,327129146614375  Actual: 0
AWork_TakesTheGrassOfItsCellsInItsOwnStep   Assert.Equal() Failure     Expected: (0, 0)           Actual: (2600, 400)
Order_OfTheProcessesOfTheRoot_IsThisOne     Assert.Equal() Failure     Expected: "PerStep: vegetation.terrain_changes"  Actual: "PerStep: water.inputs"
Build_RegistersTheStatesByTheirWrappers...  Assert.Equal() Failure     Expected: "vegetation.herbaceous"  Actual: "water"
ASaveWithoutTheGrass_IsRefusedByItsName     Assert.Null() Failure      Expected: null             Actual: GameSession
```
**Verde final** (2026-12-26): batería rápida (`Category!=Slow`): Presentation 2492 pasan; Simulation 9878 pasan y 1 omitido; 0 fallan. Lentas de `Session` y `Vegetation`: 34 pasan en Debug (4 bancos de tiempo omitidos) y los bancos de la 028, la 040 y la 029 pasan en Release. `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` sin cambios, `comprobar-premisas` sin hallazgos.

Tras la revisión r839 (2026-12-26): rápidas Presentation 2492 y Simulation 9879 pasan, 1 omitido; lentas de `Session` y `Vegetation`, 34 pasan y 4 bancos omitidos. SimCli no se ha repetido: la partida sin anfitrión usa el puerto neutro, con el que `Buildings` sigue vacío.

**Hash nuevo** (SimCli Release, semilla 1, día 1; no se ha renovado ninguna línea base):

| | `main` (`ece8602e`) | Con la hierba |
|---|---|---|
| 12:00 | `85950f9b58720786` | `1622e6deff71784a` |
| 24:00 | `6a4b46b6f363a794` | `1ba03d3a9faf04ae` |

Dos ejecuciones con el mismo hash (antes y después del refactor de la 041). Con `--per-system`, la única diferencia con `main` es la sección nueva `vegetation.herbaceous` (12:00 `825c47cdc947cb53`, 24:00 `20e4219f84b286b7`): las demás secciones son idénticas.

**Coste y memoria** (mapa de 4 km):
- El día de la hierba en la partida, con la cercanía al agua y toda la hierba agostándose: mediana 11,1 ms (9,7 a 11,9), tope 20. Una vez por día de juego.
- Lo que añade la hierba sin sus tres capas: 18,75 MB reservados (8,4 de ellos del primer día con la seca llena), tope 20. Las tres capas son 25,2 MB más.
- SimCli, los dos a la vez y con otra sesión en marcha: 449,0 ms por paso frente a 446,1 de `main` (ruido: casi todo es el agua) y pico de 1.720 MB frente a 1.688.

## Revisión de código
Fecha: 2026-12-26 · Veredicto: APPROVED (autorrevisión; falta la independiente antes de integrar) · Archivos: los de «Archivos» y los de montaje 041
1. Los sustratos en orden de carga se resolvían ya dos veces y aquí se repetían otra. Consecuencia: tres copias de la misma regla. Arreglado en la 041.
2. El constructor de `GameSession` llegaba a 87 líneas (TD-521). Arreglado en la 041.
3. Queda apuntado, porque no se puede resolver ahora: el tablero de la pasarela (montaje 031a) y `OrganicMatterTally`, que espera al sistema de suelo («Después del MVP» de la épica).
4. Revisión independiente (r839), H1: la hierba no miraba el puerto de edificios y almacenes. Arreglado con su test antes. Fallo inicial: `Assert.Equal() Failure: Expected [False, False, True] Actual [True, True, True]`. H2 (`using` sin uso), arreglado. H3, en [montaje 042](../montaje/historia-042-neutros-de-colonos-y-constructor-de-terraformacion.md).

## Dependencias
- Depende de: 028, 040.
- Desbloquea: 021b, 030; después del MVP, 012 y 033.
- Conflictos: `GameSession.cs` con r323, hidrología 033a y 034d.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit bc7a4362), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sí del usuario 2026-12-26; precierre limpio; soak de 10 días
