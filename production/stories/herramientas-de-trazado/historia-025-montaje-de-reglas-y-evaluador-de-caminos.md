# Historia 025: Montaje de reglas y evaluador de caminos en `Presentation`

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-herramientas-025
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Origen**: informe de preparación del 2026-12-17; se saca de la [018b](historia-018b-confirmar-y-seguir-la-orden.md), que era presentación pura y escondía lógica: alguien tiene que dar a `RoadPlanEvaluator` sus reglas y unir captura, consulta y confirmación. Eso va con TDD en `Presentation`.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 4 y 8
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7 y D8; ADR-0011 (aprobado); ADR-0029 (aprobado) D1 (`Game` no carga `data/` por su cuenta).
**Versión del ADR**: ADR-0011 2026-12-01; ADR-0016 2026-12-02; ADR-0029 2026-12-12
**Ensamblado**: Presentation y Game (una propiedad) · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-17)**: `RoadPlanEvaluator` pide un `IRoadRulesReader` en el constructor; la clase `RoadPlanRules` existe y nadie la construye todavía en `src/`. Los parámetros de caminos en la raíz los ponen montaje 019p, 019a-1 y 019a-2.

## Criterios de aceptación
- [ ] CA-H025-1: la partida montada expone el `IRoadRulesReader` con el que evalúa `BuildRoadHandler`: la misma instancia o una con los mismos valores, sin volver a leer `data/`.
- [ ] CA-H025-2: `RoadPlanController` recibe reglas, `CaptureBuilder` (015b-3), ejecutor (012) y confirmación (016); dado un plano que cambia, lanza una consulta con la captura de la última publicación y, al recogerla, entrega el `PreviewResult` de ese plano y esa versión. Test con ejecutor inmediato.
- [ ] CA-H025-3: un resultado de una versión anterior del plano no se entrega.
- [ ] CA-H025-4: `Confirm()` delega en 016 con la última publicación; sin reglas o sin captura posible, el resultado es «consulta fallida» y no se envía nada.
- [ ] CA-H025-5: un fotograma sin cambios de plano ni resultados nuevos no asigna memoria.
- [ ] CA-H025-6: `IRoadRulesReader` se añade a lo que `ArchitectureTests` permite nombrar a `Presentation`, con su porqué.

## Archivos
Producción: 3, con tope de 5.
- src/Simulation/Session/SessionRoads.cs (de montaje 019a-1: expone las reglas)
- src/Presentation/Tools/RoadPlanController.cs (nuevo)
- src/Game/HostedGame.cs (existe: expone las reglas a `Game`)
- tests/Presentation.Tests/Tools/RoadPlanControllerTests.cs y tests/Simulation.Tests/ArchitectureTests.cs (no cuentan)

Si exponer las reglas pide tocar además `GameSession.cs` o más de un archivo de `Session/`, se recuenta antes de empezar.

## Fuera de alcance
Enganchar el controlador a la escena (018b-1 y 018b-2); textos.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial** (commit `test(...)` 4feb85a7, firmas con cuerpos vacíos): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadPlanControllerTests"`: 8 de 9 fallan por aserción: `ThePlanThatChanges_IsAskedWithTheLatestPublication…` y `Confirm_WithNoCapturePossible…` (`View` nulo: la vista no recibe respuesta), `ANewPublication_AsksAgainWithItsStep` (`Assert.Equal([7, 8], StepsRead)`, real `[]`), `Confirm_RevalidatesWithTheLatestPublication…` (`Assert.Equal([7, 9], StepsRead)`, real `[]`), `Declare_AsksTheReplicaFor…` (esperaba `[0,1,2,4,5,6,8,9,10]`, real `[]`), etc. `SessionRoadPlanningTests.TheGame_ExposesTheVeryRulesTheHandlersEvaluateWith`: `Assert.Same` falla (real `null`). `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation`: `Assert.Empty` falla con `["TheGrass.Simulation.Roads.IRoadRulesReader"]` (CA-H025-6). · **Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"` (Presentation.Tests 1666 pasan; Simulation.Tests 8583 pasan y 1 fallaba: el guardián, que se cerró añadiendo a `ConfirmsARoadsPlan` `RoadTypeLimits`, `IRoadNetworkReader` e `ITerrainReader`; las 44 de `ArchitectureTests` + `SessionRoadPlanningTests` pasan después); lentas de `Session`: 30 pasan; `HostedGameTests.Create_ExposesTheRulesAndTheMapForTheRoadsTool` pasa; build sin warnings; `tools/comprobar-premisas.ps1` sin hallazgos. Hash de estado sin cambio: `SessionRoads` solo añade una propiedad de lectura (`Planning`) y no monta procesos ni estados; sin SimCli ni soak.
**Criterios**: CA-H025-1 `SessionRoadPlanningTests` y `HostedGameTests` · CA-H025-2 `ThePlanThatChanges…`, `TheStrokeInProgress…`, `ANewPublication…` · CA-H025-3 `TheResultOfAnOlderVersion_IsNotDelivered` · CA-H025-4 `Confirm_RevalidatesWith…`, `Confirm_WithNoRules…`, `Confirm_WithNoCapturePossible…` · CA-H025-5 `AFrameWithNothingNew_AllocatesNothing` · CA-H025-6 `ArchitectureTests`.

## Dependencias
- Depende de: 015b-3, 016 y montaje [019a-2](../montaje/historia-019a-2-comandos-y-huellas-de-caminos-en-la-raiz.md).
- Desbloquea: 018b-1.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no cambia.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS).

## Decisiones propias
- Se exponen cinco archivos de producción, no tres: `GameSession.cs` (`RoadPlanning`, porque `SessionRoads` es interno y `Game` no lo ve) y `PlanConfirmation.cs` (dos deudas de la revisión de 016). Dentro del tope de 5.
- `RoadPlanning(Rules, ReadersOf, Shape)` vive en `SessionRoads.cs`; `Rules` es la misma instancia de los manejadores y `ReadersOf` es `CaptureReaders` con los sustratos y los parámetros de terraformación (sin ellos la tasación de una captura falla). `HostedGame.RoadWorld` lo traslada a `RoadToolWorld` (en `Presentation`) sin nombrar tipos de `Simulation`, así que `MountsTheGame` no cambia.
- [PREGUNTA: aplicada la recomendada — el tipo de camino de la herramienta es el primero de la tabla (tierra) y su ancho el mínimo, hasta que las herramientas ofrezcan tipos]
- [PREGUNTA: aplicada la recomendada — sin reglas o sin captura posible, la consulta falla con su motivo (`RequiresCapture`/`MissingReaders`) y confirmar da «consulta fallida»; nunca se evalúa sobre datos ausentes]
- Dos consultas distintas (vista y revalidación), cada una con su evaluador y su ejecutor (`RoadToolWorld.EvaluatorFor` y `NewExecutor` se pueden sustituir en los tests). Frame: `Poll` de la confirmación, pregunta si cambió la versión o hubo publicación, y `Collect`.
- `PublicationApplied()` marca el plano como desfasado: quien lo enganche (018b-1) decide con qué cadencia.
- Deudas de la revisión de 016 resueltas: el cursor de `NextProblem` se reinicia con `plan.Version`; el trazo en curso entra en la vista evaluada (`PlanConfirmation.StrokesSeen`). `Poll` no pide al seguidor las órdenes liquidadas mientras no haya ninguna enviada (así el fotograma sin cambios no asigna).
- `ArchitectureTests`: `ConfirmsARoadsPlan` gana `IRoadRulesReader`, `RoadTypeLimits`, `IRoadNetworkReader` e `ITerrainReader`, cada uno con su porqué.

## Revisión de código
Fecha: 2026-12-18 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `RoadPlanController.cs`, `PlanConfirmation.cs`, `SessionRoads.cs`, `GameSession.cs`, `HostedGame.cs`, `ArchitectureTests.cs`
Filtro previo: `comprobar-premisas.ps1` sin hallazgos; batería rápida en verde.
1. `PublicationApplied()` obliga a evaluar de nuevo en el siguiente fotograma, también si la publicación no toca el plano — Consecuencia: con la herramienta abierta, una evaluación por paso publicado (sin acumulación: una corre y una espera) — Propuesta: deuda (disparador: 018b-1, que decide cuándo llamarlo, p. ej. solo si cambió un trozo de la región o la red de caminos)
2. `ChunksOf` muestrea cada segmento a medio trozo, no recorre las celdas — Consecuencia: ninguna con el margen de trozos de `CaptureBuilder` (≥1); si se pusiera margen 0, un segmento diagonal podría rozar un trozo sin pedirlo — Propuesta: ninguna hoy; anotar si el margen pasa a datos con 0
3. `RoadPlanController` mezcla el montaje de las consultas, el cálculo de trozos y el muestreo (~190 líneas, bajo el umbral de 300) — Consecuencia: ninguna ahora — Propuesta: extraer el cálculo de trozos a una clase propia si lo necesita otra herramienta (muros, 018b-2)
4. Pruebas: la captura publicada se copia de `CaptureBuilderTests` — Consecuencia: duplicación en tests — Propuesta: extraer un doble compartido cuando haya una tercera suite que lo use

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
