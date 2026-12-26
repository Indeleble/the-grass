# Historia 063: El hilo de trabajo del plano tiene dueño y se apaga con la partida

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r556-063
> **Capa**: Presentación / Game
> **Tipo**: Lógica + UI
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-21 (r556: implementada; pendiente del usuario el recuento de hilos en el juego)

## Contexto
**Origen**: hallazgo m3 de la previa de la 062 (`production/informes/revisiones/previa-r485-caminos-062.md`). La 062 lleva el corte y la triangulación del plano a un hilo propio (`PreviewWorker`), pero nadie lo crea ni lo desecha con la partida: `PreviewWorker.Shared` es estático, de fondo, y muere con el proceso. La parada limpia está probada en el ejecutor, no en el juego.
**Quién usa hoy `PreviewWorker.Shared`** (recontado por r507 contra `main`):
- `ThreadPreviewExecutor()`, `ThreadPreviewExecutor.cs:234-237`: lo usa `RoadToolWorld.NewExecutor` (`RoadPlanController.cs:16-20`), que llega a `RoadPlanController` en `ValleyView.cs:148` como `game.RoadWorld` (`HostedGame.cs:39`);
- `PlanMarkModel`, `PlanMarkModel.cs:74-81`, si no recibe trabajador: se crea en `ValleyView.cs:166`;
- `PlanDrawing`, `PlanDrawing.cs:50`, en la inicialización de un campo: la crea `RoadToolNode.cs:53`.

**ADR**: ADR-0016 D7 y su nota del 2026-12-20. **Ensamblado**: Game y Presentation.

## Criterios de aceptación
- [x] CA-H063-1 (Grep de `PreviewWorker.Shared` sobre `src/Game`: sin resultados; `ValleyView.cs:128` crea, `:157` lo da al ejecutor, `:179-182` a `PlanMarkModel` y a `RoadToolSetup.Worker`, `:106-107` cierra y desecha): `ValleyView` crea un `PreviewWorker`, se lo da a `RoadPlanController` (con `game.RoadWorld with { NewExecutor = () => new ThreadPreviewExecutor(worker) }` en `ValleyView.cs:148`, sin archivo más), a `PlanMarkModel` y, a través de `RoadToolNode`, a `PlanDrawing`, y lo desecha en `_ExitTree` (`ValleyView.cs:97-101`). `PreviewWorker.Shared` deja de usarse en `src/Game`.
  - Se comprueba en la revisión, con un Grep de `PreviewWorker.Shared` sobre `src/Game` que no da nada (hoy da `PlanDrawing.cs:50`).
  - No lleva test xUnit, porque es presentación con Godot.
  - `[PREGUNTA: aplicada la recomendada: Shared se queda para los constructores por defecto de Presentation, que solo usan los tests (SimCli no usa ni `ThreadPreviewExecutor`, ni `PlanMarkModel`, ni `RoadToolWorld`; corregido tras la previa r558, m2)]`
- [x] CA-H063-2 (`Dispose_Returns_WhenAJobIgnoresItsToken`): `PreviewWorker.Dispose` espera al hilo con un tiempo máximo (hoy `_thread.Join()` no lo tiene, `ThreadPreviewExecutor.cs:94`).
  - Test: un trabajo que espera un `ManualResetEventSlim` que nadie señala y no mira el token. `Dispose` vuelve antes de 1 s y el hilo queda abandonado, pero es de fondo.
  - El tiempo máximo es un valor técnico (constante con comentario) que el test puede bajar.
  - Aserción que falla hoy: `Dispose` no vuelve; el test lo lanza en una tarea y espera 1 s.
- [x] CA-H063-3 (`TheRequestThatWaited_IsNotStarted_OnAStoppedWorker`, `ARequest_OnAStoppedWorker_DoesNotThrow_AndIsNotCalculating`, `AJobDroppedByDispose_DoesNotLeaveItsLaneCalculating`): tras `Dispose` del trabajador, un `PreviewLane` no se queda «calculando» para siempre y no lanza.
  - Hoy `Post` lanza `ObjectDisposedException` (`ThreadPreviewExecutor.cs:73`) desde `Start` (`:198`), que se llama desde `TryCollect` (`:179`) al arrancar la petición que esperaba. Y si `Dispose` vacía la cola (`:89`), el trabajo nunca escribe `_done`, así que `IsCalculating` (`:148`) se queda en verdadero.
  - Test (a): petición 1 en curso (bloqueada en un evento) y petición 2 en espera; se desecha el trabajador y se suelta el evento. `TryCollect` no lanza e `IsCalculating` pasa a falso en la siguiente llamada.
  - Test (b): `Request` sobre un trabajador ya desechado no lanza y deja `IsCalculating` en falso.
- [x] CA-H063-4 (`Cancelling_DisposesTheSourceOfTheRunningRequest`, `AfterCancelling_TheLaneIsAskedAgain_AndOnlyTheNewResultIsGiven`, `PlanMarkModelWorkerTests.Closing_TheModel_DropsTheCutItAskedFor`; `PlanDrawing` en `_ExitTree`, sin test por ser Godot): el `CancellationTokenSource` enlazado de la petición en curso (`ThreadPreviewExecutor.cs:195`) se desecha cuando su dueño se cierra. Hoy solo se desecha en `TryCollect` (`:174`).
  - Test: un trabajo guarda su token y se bloquea; se cierra la lane (`PreviewLane.Dispose`, nombre provisional) y se suelta el trabajo.
  - Aserción: el token está cancelado y `token.WaitHandle` lanza `ObjectDisposedException` (la fuente está desechada).
  - `PlanMarkModel` y `PlanDrawing` cierran sus lanes al cerrarse ellos.
- [x] CA-H063-5 (no regresión, `TenWorkersCreatedAndDisposed_LeaveNoThreadAlive`; el recuento en el juego sigue pendiente del usuario): crear y desechar 10 `PreviewWorker` seguidos deja todos con `IsAlive` falso (`ThreadPreviewExecutor.cs:64`). Test xUnit, que sustituye al recuento manual de hilos.
  - Pasa ya hoy: `Dispose` espera al hilo (`_thread.Join()`, `:94`). Sirve de guarda para que el tiempo máximo de CA-H063-2 no deje hilos vivos en el caso normal.
  - **Pendiente del usuario (no es hallazgo)**: en el juego, abrir y cerrar la partida 3 veces con la herramienta de caminos en uso y comprobar en el depurador que no queda ningún hilo «Preview worker» (`ThreadName`, `:40`) de partidas cerradas. Una sesión sin ventana lo anota en la ficha como pendiente.

## Archivos
Producción: 5, recontados contra `main` (r507). Es el tope: si sale uno más, se para.
- src/Presentation/Tools/ThreadPreviewExecutor.cs (`Join` con tiempo máximo, `Post` sobre desechado, `PreviewLane.Dispose`)
- src/Presentation/Tools/PlanMarkModel.cs (cierra su lane; ya recibe el trabajador, `:74`)
- src/Game/Valley/ValleyView.cs (crea, reparte y desecha el trabajador)
- src/Game/Tools/RoadToolNode.cs (recibe el trabajador y se lo da a `PlanDrawing`)
- src/Game/Tools/PlanDrawing.cs (recibe el trabajador en vez de `PreviewWorker.Shared`, y cierra su lane en `_ExitTree`, `:86`)
`RoadPlanController.cs` no cambia: `NewExecutor` es `init` (`:20`) y lo fija `ValleyView`.

## Fuera de alcance
Cancelar la validación de la vista previa (los evaluadores no reciben token).

## Evidencias
**Exigido**: test xUnit antes que la implementación en CA-H063-2 a 4, con **Fallo inicial** (la aserción que falla) y **Verde final**. CA-H063-5 se anota como no regresión (verde desde el principio). CA-H063-1 se comprueba con el Grep de la revisión. El recuento de hilos en el juego queda pendiente del usuario.

**Premisa (r556, 2026-12-21)**: el defecto se da hoy. El único trabajador del juego es el estático `PreviewWorker.Shared` (`ThreadPreviewExecutor.cs:42,60`), que usan `PlanDrawing.cs:50`, `PlanMarkModel.cs:83` (sin trabajador desde `ValleyView.cs:170`) y `ThreadPreviewExecutor.cs:235` (por `RoadPlanController.cs:20`); nadie lo desecha, así que el hilo sigue vivo tras cerrar la partida hasta que muere el proceso, y `Dispose` espera sin límite (`ThreadPreviewExecutor.cs:94`).

**Fallo inicial** (firmas sin comportamiento: `PreviewWorker(TimeSpan)` que no usa el tiempo y `PlanMarkModel.Close()` vacío):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PreviewWorkerOwnershipTests|FullyQualifiedName~Closing_TheModel" -m:1` → 8 tests, 6 con error, 2 correctos:
- `Dispose_Returns_WhenAJobIgnoresItsToken` (CA-2): `Dispose did not return` (`Assert.True` del `Join` de 1 s).
- `TheRequestThatWaited_IsNotStarted_OnAStoppedWorker` (CA-3 a): `Assert.Null() Failure … System.ObjectDisposedException` desde `TryCollect`.
- `ARequest_OnAStoppedWorker_DoesNotThrow_AndIsNotCalculating` (CA-3 b): `Assert.Null() Failure … System.ObjectDisposedException` desde `Request`.
- `AJobDroppedByDispose_DoesNotLeaveItsLaneCalculating` (CA-3): `Assert.False() Failure Expected: False Actual: True` (`IsCalculating`).
- `Cancelling_DisposesTheSourceOfTheRunningRequest` (CA-4): `Assert.Throws() Failure: No exception was thrown` (`token.WaitHandle`).
- `Closing_TheModel_DropsTheCutItAskedFor` (CA-4): `Assert.False() Failure Expected: False Actual: True` (`IsCutting`).
- Correctos desde el principio: `TenWorkersCreatedAndDisposed_LeaveNoThreadAlive` (CA-5, no regresión) y `AfterCancelling_TheLaneIsAskedAgain_AndOnlyTheNewResultIsGiven` (guarda de que el resultado de una petición cerrada no libera la nueva).

**Verde final**:
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools" -m:1` → 333 correctas, 0 con error.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 2072 y Simulation 8978 correctas, 0 con error. No se tocan pruebas lentas ni `data/`.
- Build sin warnings; `dotnet format --verify-no-changes` sobre los archivos tocados sin cambios; `comprobar-premisas.ps1` sin hallazgos; `comprobar-deuda.ps1 -Rama sesion/r556-063` sin deuda abierta en lo tocado.
- SimCli Release `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (igual; la simulación no cambia).
- Commits: test `83794bbd` → feat `888b7626` (Presentation) → feat `1a4b5e6a` (Game).

**Recuento en el juego, hecho por la principal (2026-12-21)**: tres arranques y paradas seguidos del juego desde `main` (sin ventana, con el MCP de Godot). Con la partida creada y en pausa, el proceso tiene exactamente **1** hilo «Preview worker» (y 1 «simulation») en las tres ejecuciones, leído con `GetThreadDescription` sobre los hilos del proceso; al parar, el proceso desaparece cada vez sin quedarse colgado y sin errores en la salida de Godot. Limitación: el juego aún no cierra y reabre la partida dentro de un mismo proceso (no hay menú), así que no se ha podido medir un reinicio interno; lo cubre `TenWorkersCreatedAndDisposed_LeaveNoThreadAlive`. Incidencia aparte: el binario del juego estaba desactualizado (compilado antes de la 042) y la partida no arrancaba con «game/tools/drawing.jsonc no loader reads this file»; se recompiló `src/Game` y arrancó. Lo visible no cambia.

**Decisiones propias** (r556):
- Tiempo máximo de `Dispose`: 2 s (`ThreadPreviewExecutor.cs`, `DefaultJoinTimeout`, valor técnico con comentario). Si el hilo no acaba, la fuente `_stop` no se desecha, porque un trabajo abandonado aún puede leer su token.
- La lane no pasa a `IDisposable`: cerrarla es `PreviewLane.Cancel()`, que ahora también desecha la fuente de la petición en curso, y la lane se puede volver a pedir (`PlanDrawing` vuelve a pedir sus piezas al entrar otra vez en el árbol). Con `IDisposable` los analizadores habrían exigido `IDisposable` en `PlanMarkModel` y sus clientes, fuera del presupuesto de archivos. `PlanMarkModel.Close()` cierra la suya; la llama `ValleyView._ExitTree`.
- Cada `Done` lleva la fuente de su petición: el final de una petición cerrada no libera la nueva (`ReferenceEquals` en `TryCollect`).
- `Start` no publica nada en un trabajador parado, y `TryCollect` sin resultado sobre un trabajador parado cierra la lane (el trabajo que `Dispose` sacó de la cola nunca acaba). `Post` sigue lanzando sobre un trabajador desechado (test de la 062); la lane y quien para el trabajador están en el hilo de la vista, así que no hay carrera entre la comprobación y `Post`.
- Test CA-3 (a): la petición 1 espera su token en vez de un evento que se suelta tras `Dispose`, porque con el `Join` sin límite de hoy el test se colgaría en lugar de fallar por su aserción. Al llegar la petición 2 el token de la 1 se cancela; el test cubre las dos órdenes posibles (resultado antes o después de `Dispose`).
- `PreviewWorker.Shared` se queda para los constructores por defecto de Presentation, que solo usan los tests (de forma implícita: `ThreadPreviewExecutor()`, `PlanMarkModel(worker = null)` y `RoadToolWorld.NewExecutor`), como decía la `[PREGUNTA]` de CA-1. SimCli no los usa (`git grep` sobre `tools/`: ninguna referencia).

## Revisión de código
**Autorrevisión (r556, 2026-12-21)**, tras el filtro sin modelo (premisas sin hallazgos, batería rápida en verde). Falta la revisión independiente previa a la integración (`previa-r556-063.md`).
- Arquitectura: la lógica del dueño y del apagado está en `src/Presentation` con test; `src/Game` solo crea, reparte y desecha. Sin Godot en Presentation.
- Archivos de producción: 5 de 5 (`ThreadPreviewExecutor.cs`, `PlanMarkModel.cs`, `ValleyView.cs`, `RoadToolNode.cs`, `PlanDrawing.cs`). `RoadPlanController.cs` no cambia.
- Orden de `_ExitTree`: da igual que `PlanDrawing` cierre su lane antes o después de que `ValleyView` deseche el trabajador; `Cancel` sobre una fuente enlazada a otra ya desechada no lanza.
- Límite conocido (menor, sin arreglo): si `ValleyView` saliera del árbol y volviera sin liberarse, el trabajador ya estaría parado: el plano no se dibujaría y, además, la vista previa fallaría, porque `ThreadPreviewExecutor.Start` no tiene la guarda de la lane y `PreviewQuery` → `PreviewWorker.Post` lanzaría `ObjectDisposedException` en `_Process`. Hoy no pasa: el valle sale del árbol solo al liberarse, igual que `_uploader`, que también se desecha en `_ExitTree`.
- Fuera de alcance, como dice la ficha: la validación de la vista previa no mira el token, así que una validación de más de 2 s al cerrar deja su hilo abandonado (de fondo, no retiene el proceso).
- Sin defectos abiertos.

**Revisión independiente previa (r558, 2026-12-21)**: `previa-r556-063.md`, CON DEFECTOS, 2 menores, arreglados en la rama:
- m1: `PlanMarkModel.Close()` reinicia `_cutAsked`, así que la versión cuyo corte se cerró se vuelve a pedir si el modelo se lee otra vez (como promete su resumen, «closing the tool or the game»). Test `AfterClosing_TheCutOfTheSameVersion_IsAskedAgain`: fallo inicial `Assert.True() Failure Expected: True Actual: False` (`IsCutting`, `PlanMarkModelWorkerTests.cs:99`) en `ce6c070d`; arreglo en `93558767`; `Tools` 334 correctas.
- m2: corregidas las dos frases (SimCli no usa `Shared`; el límite de la reentrada incluye la `ObjectDisposedException` de `Post`). Comprobado con Grep.
- Fuera de la rama (lo apunta la principal): `Shared` sigue como valor por defecto implícito en `RoadToolWorld.NewExecutor` y `PlanMarkModel(worker = null)`; propuesta de historia S que haga obligatorio el trabajador.

## Dependencias
- Depende de: 062 integrada.
- En serie por `ValleyView.cs` con render 020, 023b, 023c y 026.
- **En serie con la 065a y la 065b** (previa r508, S1; partida tras la previa r509, M3): la 065b toca `PlanDrawing.cs` y la 065a toca `PlanMarkModel.cs` (`ReasonKeys`), los dos también de esta. La triangulación corre en la lane de `PlanDrawing` (`:49-50`, `:128-133`), no en `PlanMarkModel.CutOf`, y la 065b lleva allí el aviso del corte incompleto. No van en paralelo: la que empiece segunda sale de `main` con la otra integrada. `[PREGUNTA: aplicada la recomendada: la 065 primero, dentro de la cadena 066 → 067 → 065 → 061; la 063 después]`. Tras el partido, el orden es 066 → 067 → 065a → 065b → 063 (la 061 tras la 065a, en paralelo con la 065b).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia lo visible: el recuento de hilos queda pendiente del usuario.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
