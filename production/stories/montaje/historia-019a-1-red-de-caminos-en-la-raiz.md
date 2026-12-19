# Historia 019a-1: La red de caminos y sus reglas en la raíz

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r253-montaje-019a-1
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 2, 3, 6 y 13
**Requisitos**: TR-cam-008, TR-cam-011
**ADR**: ADR-0029 (aprobado), D1, D2 y D3; ADR-0012, ADR-0016 D8 (aprobados)
**Resumen del ADR**: la raíz monta cada estado desde el contenido ya cargado; falla al montar si un estado del hash no se puede guardar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 75959549)**: `RoadNetwork.Create(...)` y su guardado existen (caminos 021a) y nombran los tipos por la tabla `road_types`, que `SessionLoad.Register` (`SessionLoad.cs:163`) no registra. `RoadType`, `RoadJunctionParameters` y `RoadMovementParameters` ya se leen con `SessionBase.TableOf<T>` (019p), igual que `RoadLimitParameters`. Nadie construye `RoadPlanRules` en `src/`. `GameSession` compone la lista del hash (`GameSession.cs:113-116`), así que añadir estados no toca `SessionStates.cs`.

## Criterios de aceptación
- [ ] CA-MON019a1-1: la `RoadPlanRules` de la partida se monta desde las tablas del contenido (`road_types`, uniones, límites y movimiento, con `smoothing_length_m` de la 032); un test comprueba en ella un valor de `types.jsonc`, otro de `junctions.jsonc`, `min_node_spacing_m` y `smoothing_length_m`. Sin pasarelas. Si falta algún valor en `data/`, se para y se consulta: no se escribe en el código. `MaxRisePpmByType` se obtiene de `max_slope_deg` como `WadiSection.Tangent(grados)` × 1 000 000 **redondeado hacia abajo**; el test comprueba, con el `max_slope_deg` de `types.jsonc`, que el entero es ese suelo, es decir, que no supera la pendiente máxima.
- [ ] CA-MON019a1-2: `GameSession.Build` crea la red con `RoadNetwork.Create(...)` y la mete en el hash y en el guardado (`roads.network`).
- [ ] CA-MON019a1-3: `SessionLoad` registra la tabla `road_types` en el `ContentIdResolver`: un mundo montado cuya red tiene un tramo (sembrado por el test) se guarda, se carga por `SessionLoad.Load` y da el mismo hash.
- [ ] CA-MON019a1-4: `SessionRoads` expone a `GameSession` la lista de estados del hash y la de procesos de caminos (vacía aquí), de modo que 019b, 019c-1 y 019c-2 añadan los suyos sin tocar `GameSession.cs` ni `SessionStates.cs`.

## Hash montado
**Lo cambia a propósito** (entra la sección de la red, aunque esté vacía): dos ejecuciones con el mismo hash nuevo y **renovar la línea base con OK del usuario** (017, D18). Si se integra en la misma tanda que la 019a-2, se renueva una sola vez.

## Notas de implementación
- **Aviso de caminos 021a (2026-12-17):** crear la red con `RoadNetwork.Create(...)`, porque con `new` falla en el primer hash; y registrar la tabla `road_types` en el `ContentIdResolver`, o se rechazará todo guardado con caminos.
- La raíz solo conecta. `SessionRoadRules.cs` convierte unidades y tipos, sin reglas propias.
- `[PREGUNTA: aplicada la recomendada — no hay en Simulation una función entera para pasar max_slope_deg a ppm (comprobado el 2026-12-17): se autoriza WadiSection.Tangent (double sobre DetMath, WadiSection.cs:66, ya determinista; Batter.cs:49 hace lo mismo) × 1 000 000 con Math.Floor, dentro de SessionRoadRules.cs; se prefiere a escribir una función entera nueva]`. `WadiSection` se llama tal cual: no se mueve ni se toca, así que siguen siendo 4 archivos de producción (recontado el 2026-12-17). El 1 000 000 es la conversión de unidades a partes por millón, no un valor de diseño.
- `roads` **sigue** en `AbsentSystems` hasta la 019a-2: sin comandos ni huellas no hay caminos para el jugador.

## Fuera de alcance
- Comandos, handlers, huellas y `AbsentSystems` (019a-2). Procesos (019b, 019c). Pasarelas.

## Archivos (4 de producción)
- src/Simulation/Session/SessionRoadRules.cs (nuevo)
- src/Simulation/Session/SessionRoads.cs (nuevo)
- src/Simulation/Session/GameSession.cs
- src/Simulation/Session/SessionLoad.cs
- tests/Simulation.Tests/Session/SessionRoadNetworkTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~SessionRoadNetworkTests"`, solo con firmas (reglas de relleno, lista de estados vacía): 12 fallan de 12, todos por aserción.
- `Build_PutsTheNetworkInTheHash`: `Assert.Contains() Failure: Item not found in collection · Not found: "roads.network"` (CA-2)
- `Rules_TakeTheNodeSpacingFromTheLimitsTable`: `Assert.Equal() Failure · Expected: 2000 · Actual: 1` (CA-1)
- `Rules_TakeTheSmoothingLengthAndTheTerrainAdjustmentFromTheMovementTable`: `Expected: 8000 · Actual: 0` (CA-1)
- `Rules_TheSteepestRiseIsTheFloorOfTheTangentOfTheMaxSlope`: `Expected: 267949 · Actual: 0` (CA-1)
- `AWorldWithASection_SavedAndLoadedByTheRoot_GivesTheSameHash`: `Assert.Single() Failure: The collection was empty` (CA-3, no hay red en la partida)
- `Roads_HandTheirStatesToTheHash`: `Assert.Single() Failure: The collection was empty` (CA-4)

**Verde final** (lo rellena /dev-story): 12/12 de `SessionRoadNetworkTests`; rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9.961 pasan, 0 fallan (8.480 + 1.481); lentas de `Session` y `Content`: 385 pasan, 0 fallan; `dotnet format --verify-no-changes` limpio en `src/Simulation/Session/` y `tests/Simulation.Tests/Session/`. Se actualizó la lista de estados guardables de `GameSessionTests.Build_RegistersTheStatesByTheirWrappersAndSavesAtStepZero`, que ahora incluye `roads.network`.

**Hash montado nuevo** (2026-12-17, implementación en 2c20d5eb; `dotnet run --project tools/SimCli -c Release -- --seed 1 --days 1 --per-system`, dos ejecuciones seguidas):

| Punto | Ejecución 1 | Ejecución 2 |
|---|---|---|
| día 1 12:00, paso 360, total (antes en main: `4adbe9a3cfd22e95`) | `6d3abf55e47410c0` | `6d3abf55e47410c0` |
| día 1 12:00, `roads.network` | `217a8c4a746bd4d2` | `217a8c4a746bd4d2` |

La primera se paró tras las 12:00; la segunda llegó a las 24:00 (total `f7f59fff8f79e6dc`, una sola medida). Sin soak y sin renovar la línea base.

## Dependencias
- Depende de: [032](historia-032-longitud-de-suavizado-en-datos.md). Implementadas: [019p](historia-019p-parametros-de-caminos-visibles-para-la-raiz.md), [020a](historia-020a-adaptadores-de-terraformacion.md) y [caminos 021a](../caminos/historia-021a-guardado-de-la-red.md).
- **No depende de 020b**: la red, sus reglas y su guardado no piden nada a terraformación. Solo comparten `GameSession.cs`, así que van en serie, en cualquier orden. **No** depende de caminos 020, 021b ni 029c, ni de la pasarela.
- Desbloquea: [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md).

## Revisión de código
Fecha: 2026-12-17 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `GameSession.cs`, `SessionLoad.cs`, `SessionRoadRules.cs`, `SessionRoads.cs` y sus tests
Comprobado: premisas sin hallazgos; rápidas y lentas de Session y Content en verde; tests antes que la implementación; ADR-0029 D2 y D3 cumplidos. Sin cambios obligatorios.
1. `SessionRoadRules.From` lee `max_slope_deg` con `WadiSection.Tangent`, una función de la generación del mapa (autorizado en las notas de la ficha) — Consecuencia: un cambio en esa función por motivos del uadi cambiaría la pendiente máxima de los caminos y el comportamiento de la partida — Propuesta: deuda (disparador: la próxima historia que modifique `WadiSection.Tangent`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash cambia a propósito: renovar la línea base con OK del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS; 019a-2: Cut->Built y BeingReplaced/Dismantling->Replacing aplicados como recomendada
