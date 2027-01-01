# Historia 062: El corte y la triangulación del plano se calculan fuera del hilo principal

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación (con una API pura en la simulación)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: decisión del usuario (2026-12-20) sobre CA-H059-3, que quedó PARCIAL: en un plano de 600 m, un tramo recto nuevo cuesta en el hilo principal 0,93 ms con la máquina libre, 1,8-2,1 ms en uso normal, 2,5 ms con medio procesador ocupado y 5,3 ms con todo ocupado, frente al presupuesto de 2 ms (ADR-0016 D6). Además, el corte de piezas de la simulación (`RoadPlanPieces`) cuesta unos 2,5 ms por clic. Medidas: `previa-r478-caminos-059.md` y la ficha 059.
**Qué hace**: lleva el corte de piezas (`RoadPlanPieces.Of`) y la triangulación (`EarCutter`/`PlanMeshCache`) a un trabajador, de modo que el clic no bloquee el hilo principal: mientras llega el resultado nuevo se sigue dibujando el último, y los resultados de planos ya superados se descartan.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), requisitos de rendimiento; ADR-0016 (aprobado) D4/D6; ADR-0017 D9.
**Decisión de arquitectura (usuario, 2026-12-20, alternativa A)**: nota posterior a ADR-0016 D6 (aplicada): el corte y la triangulación del plano colocado van al hilo de trabajo de D7 (una en vuelo y una pendiente, descarte por versión, casilla recogida en `OnFrame`, un solo hilo compartido con la validación); el tramo fantasma sigue síncrono. El ejecutor con hilo dedicado actual (`ThreadPreviewExecutor`) usa `Task.Run` (grupo compartido) y no cancela: se arregla en esta historia.
**Ensamblado**: Presentation y Game; Simulation (funciones puras, sin estado compartido).

## Criterios de aceptación (borrador, se afinan al resolver la pregunta)
- [x] CA-H062-1: el resultado del corte y de la triangulación es idéntico con y sin trabajador (misma malla, mismos triángulos, mismo orden) para los trazos del test de propiedad de la 040 (semilla fija); el trabajador no escribe estado compartido. — `PlanMarkModelWorkerTests.GridStrokes_AreCutAndTriangulatedTheSame_InLineAndOnTheWorker` (400 trazos, semilla 39, ~870 piezas: vértices, borde, clases, contornos, y malla por clase con triángulos y bordes en orden).
- [x] CA-H062-2: un clic nunca bloquea el hilo principal más de lo que fija el presupuesto de ADR-0016 D6 (2 ms, constante del test por decisión de la principal en la 059); un plano nuevo cancela o descarta el trabajo del plano anterior, y nunca se pinta un resultado de una versión superada. — `AClick_DoesNotCutThePlanInTheFrame`, `WhileTheNewCutComes_TheLastIsDrawn_AndASupersededOneNever`, `PreviewWorkerTests.TheResultOfASupersededVersion_IsNeverGiven`, `OneJobRuns_AndOnlyTheNewestWaits` y la medida `AClickOnThePlanOf600M_CostsTheFrameLessThanTheBudget` (`Slow`).
- [x] CA-H062-3: un fallo en el trabajador no repite el error cada fotograma ni deja de dibujar las etiquetas (como CA-H040-M1); se avisa una vez por versión. — `ACutThatFailsInTheWorker_IsToldOncePerVersion_AndTheMarksStay`, `AJobThatThrows_GivesNothing_AndTheNextRuns`; siguen en verde los de la 040 (`AFailingCut_…`).
- [x] CA-H062-4 (**solo herramienta y ejecutor; partida: historia 063**, `historia-063-el-hilo-de-trabajo-tiene-dueno.md`): sin reservar memoria por fotograma; el trabajador es un hilo propio (no `Task.Run` del grupo compartido), con cancelación cooperativa entre piezas cuando hay una petición pendiente, y termina limpio al cerrar la herramienta o la partida (test del ejecutor). — `TheThreadExecutor_RunsOnTheWorkersOwnThread_NotOnThePool`, `Disposing_CancelsTheRunningJob_AndEndsTheThread`, `ANewRequest_CancelsTheJobThatRuns`, `Cancelling_DropsTheWaitingRequest_AndGivesNothing`, `ACancelledTriangulation_Stops_AndTheNextMeshIsWhole`; un trabajo que lanza no mata el hilo (m2 de la previa): `AnExecutorJobThatThrows_GivesAFailure_AndTheNextRuns`, `AJobPostedToTheWorkerThatThrows_DoesNotEndItsThread`. El cierre al cerrar la partida (dueño del hilo, `Join` con tope, `Shared`) es de la 063 (m3 de la previa).
- [ ] CA-H062-5 (captura, la revisa el usuario): **PENDIENTE** (no se puede tomar desde un worktree). Qué debe mirar el usuario: trazar a mano un camino largo (≥ 600 m, varios clics seguidos rápidos): (a) sin tirones al hacer clic; (b) al llegar la malla nueva no hay fotograma vacío ni parpadeo (se sigue viendo la anterior hasta que llega la nueva); (c) las etiquetas aparecen en el clic, aunque la malla llegue un poco después; (d) con un plano que el corte no acepta, el aviso sale una sola vez en la consola y las etiquetas siguen.

## Archivos
Producción (a recontar contra `main`; máximo 5, si salen más, partir): `src/Presentation/Tools/ThreadPreviewExecutor.cs` (hilo propio y cancelación), `src/Presentation/Tools/PlanMarkModel.cs` (petición y casilla), `src/Presentation/Tools/PlanPieceMesh.cs` (caché por versión), `src/Game/Tools/PlanDrawing.cs` (recoger en `OnFrame`) y, si hace falta, `src/Presentation/Tools/PreviewQuery.cs`.

## Fuera de alcance
Hilos para el cálculo de la simulación (otro ADR); el presupuesto en `data/` (tarea aparte).

## Dependencias
- Depende de: 059 y 040 integradas (hecho), nota de ADR-0016 D6 aplicada (hecho). En serie con la 058 por `PlanMarkModel.cs`.

## Notas de implementación
- `ThreadPreviewExecutor.cs`: `IPreviewWorker` (en línea / con hilo), `PreviewWorker` (hilo propio de fondo, cola con `Monitor`, `Dispose` cancela lo que corre, vacía la cola y hace `Join`; `Shared`, perezoso, el de las herramientas de la partida) y `PreviewLane<T>` (una en vuelo y una pendiente, la nueva sustituye a la pendiente y cancela la que corre, descarte por versión, casilla recogida en el fotograma). `ThreadPreviewExecutor` corre en el trabajador compartido: la validación (`RoadToolWorld.NewExecutor`) y el plano comparten hilo y cola sin tocar `RoadPlanController`.
- `PlanMarkModel.cs`: el corte se pide una vez por versión con una copia de los trazos; `PieceCutter` ya no guarda estado entre cortes; se recoge al leer `Marks`/`Pieces`/`PiecesFailure` (lo hace `RoadToolNode._Process`). Mientras llega se sigue dando el último; una respuesta de otra versión que la del corte deja las piezas como están (sin parpadeo).
- `PlanPieceMesh.cs`: `PlanMeshCache.OfCancellable` mira el token antes de cada anillo (uno por pieza).
- `PlanDrawing.cs`: la malla se pide al carril al cambiar las piezas y se recoge en su `_Process`; `_ExitTree` cancela. Muestrear la cota del relieve y subir la `ImmediateMesh` sigue en el hilo principal (API de Godot).

## Evidencias
**Fallo inicial**
- Ciclo 1 (`6d43f7dd`, firmas con `Task.Run` y sin cancelar ni versión): 6 de 8 fallan por aserción: `TheThreadExecutor_RunsOnTheWorkersOwnThread_NotOnThePool` → `Assert.False() Failure` (`IsThreadPoolThread` verdadero); `Disposing_…` → `Assert.True() Failure` (no se cancela); `ANewRequest_CancelsTheJobThatRuns` → `Assert.True() Failure`; `TheResultOfASupersededVersion_IsNeverGiven` → `Assert.False() Failure` (da el de la versión 1); `OneJobRuns_AndOnlyTheNewestWaits` → `Assert.Equal() Failure: Values differ`; `Cancelling_…` → `Assert.False() Failure`. Pasan ya con el stub `TheInlineWorker_GivesTheResultAtOnce` y `AJobThatThrows_…`.
- Ciclo 2 (`94d57970`, firmas: el modelo ignora el trabajador y corta en línea): 4 fallan por aserción: `AClick_DoesNotCutThePlanInTheFrame` → `Assert.Equal() Failure: Expected: 0, Actual: 7` (el clic corta en el fotograma); `WhileTheNewCutComes_…` y `ACutThatFailsInTheWorker_…` → `No job waits in the worker` (`Assert.True` del trabajador manual: nada va al trabajador); `ACancelledTriangulation_…` → `Assert.Throws() Failure: No exception was thrown`. La propiedad CA-1 pasa ya con el stub (en línea las dos), como debe.

**Verde final**
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1933/1933, Simulation.Tests 8857/8857, 0 fallos.
- Lentas de `Tools` (`--filter "Category=Slow&FullyQualifiedName~Tools"`): 3 de 4 en verde. `AClickOnThePlanOf600M_CostsTheFrameLessThanTheBudget` (nueva): el clic cuesta al fotograma **0,003-0,005 ms** pedir y **0,005-0,011 ms** recoger. **En rojo con carga: `AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget` (de la 059)**: 2,11-2,30 ms (mínimo de 7), y lo mismo con el código de `main` medido A/B en la misma sesión (1,85-2,25 ms): es la carga de la máquina (el «peor clic» da 1,74-2,75 ms frente a 0,93 ms libre en la 059), no esta rama. Desde esta historia ese coste es del trabajador, no del fotograma.
- `dotnet format --verify-no-changes` de los archivos tocados: sin cambios. `comprobar-premisas.ps1` de los 4 archivos de producción: sin hallazgos.

**Arreglos de la previa (`previa-r485-caminos-062.md`)**
- **M1** (`db63e13d`, solo tests): las dos lentas de la 059 (`AClickThatDrawsAStraightStrokeOf600M_…` y `AClickOnThePlanOf600M_…`, ahora `…_IsTriangulatedInTheWorker_WithinItsObjective`) corren cada pasada como trabajo de un `PreviewWorker` real y comparan el percentil 95 de 20 pasadas con `WorkerBudgetMs = 100` (constante del test que cita ADR-0016 D7); siguen escribiendo la cifra. Sin fallo inicial propio (cambio de listón de un test, sin implementación): el rojo de partida es el de arriba, 2,11-2,30 ms contra 2 ms. Medido ahora: peor clic **2,34 ms**, clic sobre el plano de 600 m **1,38 ms** (p95 de 20, en el trabajador). La de 2 ms del fotograma (`…CostsTheFrameLessThanTheBudget`) se queda. CA-H059-3 queda para la principal.
- **m2** (`b3138aa7` test, `d11f45e0` arreglo). Fallo inicial: `AnExecutorJobThatThrows_GivesAFailure_AndTheNextRuns` → `Assert.Null() Failure: Value is not null. Actual: System.InvalidOperationException: broken`; `AJobPostedToTheWorkerThatThrows_DoesNotEndItsThread` → `[FATAL ERROR] System.InvalidOperationException` en el hilo del trabajador y el proceso de pruebas muere (no puede dar una aserción: es justo el defecto). Arreglo: `PreviewWorker.Run` protege cada trabajo y sigue con el siguiente; `ThreadPreviewExecutor.Start` entrega la excepción como `PreviewResult.Failure` (id de plano vacío, que ninguna petición tiene: nunca es la respuesta actual, pero libera al cliente). Verde: 68/68 de `PreviewWorkerTests`, `PreviewQueryTests` y `PlanMarkModel*`.
- Verde final tras los arreglos: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 1935/1935, Simulation.Tests 8857/8857; lentas de `Tools`: 4/4. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos. `comprobar-deuda.ps1`: solo TD-527, ya con destino (historia 058).

### Decisiones propias
- [PREGUNTA: aplicada la recomendada] **Dueño del hilo compartido.** `PreviewWorker.Shared` es perezoso y de fondo; nadie lo desecha en la partida, porque el dueño natural (la raíz de composición, `ValleyView`/`RoadToolNode`) no está reclamado. Al cerrar, `PlanDrawing._ExitTree` cancela su carril; el corte del modelo en vuelo no se cancela (termina y se descarta) y el hilo muere con el proceso. Queda para la historia 063 (`Lista`, en `main`): `ValleyView` crea el `PreviewWorker`, lo pasa a `PlanMarkModel`, a `RoadToolWorld.NewExecutor` y al dibujo, y lo desecha en `_ExitTree`.
- **Medida de la 059 (decisión aplicada, `db63e13d`; decisión de la principal, 2026-12-20).** Las dos pruebas lentas miden al trabajador contra `WorkerBudgetMs = 100` de ADR-0016 D7, y el coste en el fotograma lo cubre `…CostsTheFrameLessThanTheBudget` contra los 2 ms de D6. CA-H059-3 queda cerrada con esa medida, con la cifra impresa en cada pasada.
- `IPreviewExecutor` no cambia: la consulta de validación no se cancela entre tramos (los evaluadores no reciben token); su coalescencia ya existía. Cancelar la evaluación sería tocar `IPlanEvaluator` (otra historia).
- `PlanMarkModel.cs` queda en ~370 líneas (umbral orientativo 300): ~50 son las tablas de claves de texto; partirlo pediría un archivo nuevo, fuera del presupuesto.

## Revisión de código
Autorrevisión (sin subagentes, por las reglas de la sesión; la revisión independiente la reparte la principal), tras el filtro sin modelo (premisas y batería rápida):
- **Arquitectura:** Presentation sin Godot; Game solo recoge y sube la malla. La simulación no cambia (hash sin tocar): no hace falta soak.
- **Hilos:** el trabajo lee solo sus argumentos (copia de los trazos, conjunto de piezas inmutable, reglas inmutables `RoadPlanRules`) y escribe solo su casilla (`Volatile.Write`/`Interlocked.Exchange`). `RoadPlanAssembler` y `PlanMeshCache` los usa un solo trabajo a la vez (una en vuelo por carril). Sin estado estático mutable en `Simulation/Roads`.
- **Cancelación:** linked con `Stopping` del trabajador; `OperationCanceledException` no cuenta como fallo del corte (`when`), el carril no da nada por él.
- **Memoria por fotograma:** recoger es un `Interlocked.Exchange`; las reservas (copia de trazos, cierre, `CancellationTokenSource`) son por clic.
- **Arreglado en la revisión:** `PlanDrawing` vuelve a pedir la malla si sale del árbol con una en vuelo (`4468da51`); la caché sin cierre por malla (`44fe62d0`).

Revisión independiente previa (`production/informes/revisiones/previa-r485-caminos-062.md`, CON DEFECTOS, 3 hallazgos):
- **M1 (medio), corregido** en `db63e13d`: las lentas de la 059 miden el trabajador contra D7 (p95 < 100 ms), no el fotograma.
- **m2 (menor), corregido** en `b3138aa7`/`d11f45e0`: un trabajo que lanza ya no mata el hilo; el ejecutor lo da como fallo.
- **m3 (menor), cerrado con la ficha:** CA-H062-4 marcado solo para herramienta y ejecutor; el dueño del hilo en la partida y sus tres criterios van en la historia 063 (`Lista`, en `main`).
- Pendiente: repaso del revisor solo de lo cambiado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
