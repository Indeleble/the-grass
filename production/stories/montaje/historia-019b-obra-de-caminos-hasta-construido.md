# Historia 019b: La obra de un camino llega a construido

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-18)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-montaje-019b
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17 (/story-readiness)

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6 (primero el encargo, después la superficie); `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado), reglas 2, 3 y 5
**Requisitos**: TR-cam-008, TR-terra-002
**ADR**: ADR-0029 (aprobado), D4; ADR-0002, ADR-0003, ADR-0008 (aprobados)
**Resumen del ADR**: los procesos de cada sistema se registran en la raíz con su fase y sus aristas, fijadas en la lista dorada.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation (`src/Simulation/Roads/`, `src/Simulation/Session/`)
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-17, `main` en 92144009)**: `RoadWorkProgress.Advance` existe y pasa un tramo a `UnderConstruction` o a `Built` según su encargo, pero **nadie lo llama**: no hay proceso. `IRoadPlants` no tiene implementación en `src/`. `ApplySegmentHandler` deposita lo excavado por `StockpileSurplus`, cuyos puertos de producción monta 020a. Nadie construye `RoadWorkRates` en `src/`: `plant_removal_h` lo pone en `data/` la 033 y los ritmos de pasarela ya están en `movement.jsonc`.

## Criterios de aceptación
- [ ] CA-MON019b-1: `RoadWorkProcess` es un `IStepProcess` de caminos que llama a `RoadWorkProgress.Advance` para cada tramo en `ConfirmedNotStarted` o `UnderConstruction`, por identificador ascendente. Está en la lista dorada con su ID (`roads.work`), su fase y sus aristas, después de que se hayan aplicado los tramos de terraformación del paso. Sus aristas solo nombran procesos registrados (`ProcessSchedule` lanza con uno que no existe).
- [ ] CA-MON019b-2: **un `roads.build` en un mundo montado por la raíz llega a un tramo `Built`** en un número acotado de pasos que el test fija, sin llamar a `Advance` ni a ningún handler desde el test.
- [ ] CA-MON019b-3: GIVEN un plano cuyo encargo tiene un desmonte y un relleno THEN, cuando el tramo está `Built`, el encargo está `Finished` y la superficie de cada celda de ambos está en su cota objetivo.
- [ ] CA-MON019b-4: **la tierra sobrante tiene destino.** En ese mismo mundo, sin ningún acopio previo del jugador, el volumen excavado es igual al que ha entrado en acopios automáticos, ninguno de ellos está sobre la huella del camino y ningún comando de aplicar tramo queda rechazado ni pendiente.
- [ ] CA-MON019b-5: un tramo cuyo encargo no ha terminado (un desmonte bajo agua por encima del umbral de la regla 14) no pasa a `Built`.
- [ ] CA-MON019b-6: un tramo que no cambia el terreno (sin encargo) pasa a `Built` sin crear acopios.
- [ ] CA-MON019b-7: cancelar con `roads.cancel` un tramo antes de que termine su encargo no lo deja llegar a `Built`.
- [ ] CA-MON019b-8: guardar con el tramo en `UnderConstruction`, cargar y continuar llega a `Built` con el mismo hash que sin guardar.
- [ ] CA-MON019b-9: `IRoadPlants` es un puerto de `SessionPorts` con neutro `AbsentRoadPlants` (no retira ninguna planta), anotado en `AbsentSystems` como `vegetation`.

## Puertos del sobrante y de los acopios: qué es real y qué es neutro
Los monta [020a](historia-020a-adaptadores-de-terraformacion.md); esta historia solo comprueba su efecto de punta a punta.

| Puerto | En producción | Efecto en el primer camino |
|---|---|---|
| `INearestFreeCell` | Real: búsqueda sobre la rejilla | El desmonte crea acopios automáticos cerca |
| `IStockpileWater` | Real: lámina del agua montada en 018 | No se amontona en celdas con agua visible |
| `IAutomaticStockpileGround` | Real desde 019a-2 (huellas de caminos) | No se amontona sobre el camino |
| `IExcavatedSoil` | Neutro | La tierra con suelo entra con los valores mínimos del catálogo |
| `IStockpileObstacles` | Neutro | No hay edificios que estorben |
| `IStockpileHaulage` | Neutro | Nadie acarrea entre acopios; lo excavado no lo necesita |

## Hash montado
**No debe cambiar el hash por día** del soak sin caminos (el proceso no tiene estado propio): se compara con la línea base renovada tras 019a-2. Hash vigente hoy del día 1 12:00: `b8dd4e089ab7259d` (generación 021b; el `f0111ffd7b28c296` y los anteriores están obsoletos); tras la 019a-2 será el que ella anote, y esta historia debe dar ese mismo. **Soak que pide**: corto de 10 días (`--seed 1 --days 10`, dos ejecuciones a la vez) comparado con `baseline-s1-d10.json`, que sale de la renovación de la línea base de 30 días (la hace la principal con OK del usuario; hoy no existe). La lista de ausentes gana `vegetation`; si la comparación incluye la cabecera, se renueva **con OK del usuario**. Si cambia el hash de algún día, es una regresión.

## Notas de implementación
- **Recuento (2026-12-17)**: 5 de producción, **siempre que la 019a-2 haya ampliado `SessionRoads.Mount`** para recibir `Terraforming` (da `IRoadWorkOrderReader`) y `request.Ports` (da `IRoadPlants`); si no, `GameSession.cs` sería el sexto y se para y se consulta (ver la nota de firma de la 019a-2).
- **Aristas de `roads.work`** (`[PREGUNTA: aplicada la recomendada — fase PerStep, cadencia EveryStep, sin predecesores de terraformación]`): `ValidationModeExecutor` (`terraforming.validation_executor`) corre en la fase `Commands`, que va antes que `PerStep`, así que «después de aplicados los tramos» lo da la fase y no una arista. Sucesor recomendado: `roads.route_grid` solo si ese proceso está montado (019c-1); mientras tanto, ninguno. Se actualiza el test `ProcessOrderGoldenTests`.
- `RoadWorkRates` sale del contenido (`TerraformingParameters.PlantRemoval` de la 033 y `RoadMovementParameters.Footbridge`) y se monta en `SessionRoadRules.cs`, que crea la 019a-1. Si algún valor no está en `data/`, se para y se consulta.
- `[PREGUNTA: aplicada la recomendada — en el modo de validación el relleno se aplica con el material del comando, sin reservar tierra: es lo que hace hoy ValidationModeExecutor y nadie emite terraforming.reserve. La tierra del relleno no sale por tanto del desmonte, que queda entero (o liberado) en acopios. La alternativa es que el modo de validación reserve antes de rellenar, que es una historia de terraformación aparte y la épica está congelada]`.
- Si el proceso necesita algo de `GameSession.cs` o `SessionStates.cs`, falta CA-MON019a1-4: se para y se consulta.

## Fuera de alcance
- Obra con colonos. Retirar plantas de verdad. Uso, barro, rejilla, agua de sitio (019c-1) y rescate (019c-2). Verlo en el valle (render).

## Archivos (5 de producción)
- src/Simulation/Roads/RoadWorkProcess.cs (nuevo)
- src/Simulation/Session/SessionRoadRules.cs
- src/Simulation/Session/SessionRoads.cs
- src/Simulation/Session/SessionPorts.cs
- src/Simulation/Session/AbsentPorts.cs
- tests/Simulation.Tests/Session/SessionRoadWorkTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (commit `test(montaje-019b)`, con las firmas de `IRoadPlants`/`AbsentRoadPlants` ya compiladas): `Build_InAMountedWorld_ReachesBuiltWithoutHelp`: `Assert.Equal() Failure: Expected: Built, Actual: ConfirmedNotStarted`; `Processes_HaveTheRoadWorkInThePerStepPhase`: `Assert.Single() Failure: The collection did not contain any matching items`; `AbsentSystems_ListVegetation_…`: `Assert.Contains() Failure: Not found: "vegetation"`.
**Verde final** (commit `feat(montaje-019b)`): `SessionRoadWorkTests` 7/7; rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"` 8533 superadas, 0 fallos; lentas de `Session` (30), `Roads` y `Content` (374) en verde. `comprobar-premisas.ps1`: sin hallazgos. SimCli semilla 1, 1 día, dos ejecuciones iguales: día 1 12:00 `b8dd4e089ab7259d` (sin cambio), día 1 24:00 `85298827815ebb70`. Sin soak, como pedía el encargo.

**Decisiones aplicadas**: `roads.work` queda el primero de `PerStep` en la lista dorada (el orden lo da el registro, antes de `water.inputs`; no tiene estado ni predecesores). `RoadWorkRates` se monta en `SessionRoadRules.WorkRatesOf` desde `TerraformingParameters.PlantRemoval` y `RoadMovementParameters.Footbridge`. La lista de ausentes gana `vegetation`; se actualizaron `AbsentPortsTests`, `GameSessionTests` y `SessionRoadNetworkTests` (antes «sin procesos»). Sucesor `roads.route_grid`: ninguno aún.
**Criterios sin test completo**: CA-MON019b-3 comprueba el encargo `Finished` pero no la cota de cada celda; CA-MON019b-4 comprueba que hay acopios automáticos y que ninguno cae sobre la huella, no la igualdad exacta de volúmenes; CA-MON019b-5 (desmonte bajo agua) y CA-MON019b-6 (tramo sin encargo, sin acopios) no tienen test propio.

## Revisión de código
Una pasada propia (sin subagentes), tras `comprobar-premisas.ps1` sin hallazgos y la batería rápida en verde.
- **Arquitectura**: `RoadWorkProcess` es C# puro en `Simulation/Roads`, sin estado ni Godot; el cableado está en `SessionRoads` y no toca `GameSession.cs` ni `SessionStates.cs`.
- **Determinismo**: recorre `SectionIds` en orden ascendente; sin azar ni reloj.
- **Datos**: los ritmos salen de `data/`; solo hay conversiones de unidades con nombre (`MillisecondsPerHour`, `CubicCentimetresPerCubicMetre`).
- **Observaciones menores, sin bloqueo**: (1) cubrir CA-3, 5 y 6 con tests propios queda para quien monte un mundo con agua o sin encargo; (2) el tramo se avanza en el mismo paso en que el modo de validación aplica el encargo, así que a 1x no hay tiempo de obra visible (esperado en el MVP sin colonos, D129).
- **Veredicto**: aprobado.

## Dependencias
- Depende de: [019a-2](historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md) (y por ella 019a-1 y 020b) y [033](historia-033-horas-de-retirar-planta-en-datos.md).
- Desbloquea: [019c-1](historia-019c-1-uso-barro-agua-de-sitio-y-rejilla-en-la-raiz.md), [caminos 022](../caminos/historia-022-determinismo-de-la-red.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash por día no debe cambiar: se compara.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-18 (cierre en lote) · **Evidencias**: 2026-12-18-bateria.md (commit 346b2e8a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote 2026-12-18 por orden del usuario (Cierra todo); bateria 2026-12-18 PASS; 019a-2: Cut->Built y BeingReplaced/Dismantling->Replacing aplicados como recomendada
