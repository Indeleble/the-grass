# Revisión previa: sesion/r556-063 (historia 063, el hilo de trabajo tiene dueño)

> **Revisor**: r558-previa-063 (solo lectura, Opus) · **Fecha**: 2026-12-21
> **Diff**: `main...sesion/r556-063` (4 commits, `83794bbd..8f5e63d9`)

## Filtro sin modelo
- `comprobar-premisas.ps1 -Ruta src/Presentation/Tools,src/Game/Tools,src/Game/Valley`: sin hallazgos (la rama no toca Simulation).
- `comprobar-deuda.ps1 -Rama sesion/r556-063`: sin deuda abierta en lo tocado.
- Batería: último registro `baterias/2026-12-19-bateria-b.md` (PASS, anterior a la rama); la ficha anota la rápida en verde (Presentation 2072, Simulation 8978). No se recompila (solo lectura).

## Lo comprobado (sin defecto)
- **Premisa**: confirmada contra `main`: el único trabajador era el estático `PreviewWorker.Shared`, sin dueño, y `Dispose` hacía `_thread.Join()` sin límite.
- **CA-H063-1**: `git grep PreviewWorker.Shared -- src/Game` sin resultados. `ValleyView.cs:128` crea, `:157` lo da al ejecutor, `:180` a `PlanMarkModel`, `RoadToolSetup.Worker` a `PlanDrawing`; `:106-107` cierra y desecha.
- **TDD**: `test(...)` `83794bbd` antes que los dos `feat`. Fallo inicial por aserción en 6 de 8, con firmas que compilan.
- **Los 2 verdes desde el principio protegen algo**: `AfterCancelling_TheLaneIsAskedAgain_AndOnlyTheNewResultIsGiven` es la guarda del `ReferenceEquals` de `TryCollect` (`ThreadPreviewExecutor.cs:197`): si se quita con el `Cancel` nuevo (que pone `_running` a null), el `Done` de la petición 1 desecharía la fuente de la 2 y liberaría la lane (el test pasa a rojo). `TenWorkers…` es la guarda de que el límite de CA-2 no deja hilos vivos en el caso normal. Los dos sirven.
- **2 s de `Dispose`** (`ThreadPreviewExecutor.cs:44`): es un valor técnico (cuánto espera el cierre a un hilo que no mira su token), no de diseño. Tiene comentario y un constructor de test. No va a `data/`.
- **Carreras**:
  - `Cancel` desecha la fuente en curso (`:218-224`), pero los trabajos solo usan `IsCancellationRequested` y `ThrowIfCancellationRequested` (`PlanMarkModel.cs:280,282`, `PlanPieceMesh.cs:115`, `ThreadPreviewExecutor.cs:249`), que no lanzan sobre una fuente desechada. Ningún trabajo usa `WaitHandle` ni `Register`, y `Run` captura cualquier excepción. Sin `ObjectDisposedException` al otro lado.
  - `Post` sobre desechado: `Start` lo evita (`:233`), y la lane y quien desecha están en el hilo de la vista.
  - Doble `Dispose`: protegido por `_stopped`.
  - `Dispose` con el `Join` cumplido desecha `_stop`; después, `Stopping.IsCancellationRequested` no lanza, y desechar una fuente enlazada tampoco (camino cubierto por el test CA-3 a).
  - Orden `_planMarks.Close()` → `_previewWorker.Dispose()`: correcto (el corte se cancela antes del `Join`). `PlanDrawing` sale antes como hijo; cualquier orden es seguro.
- **Capas**: la lógica de dueño y apagado está en `src/Presentation`, con test; `src/Game` solo crea, reparte y desecha. 5 archivos de producción, en el tope.
- **Pendiente del usuario** (recuento de hilos «Preview worker» tras abrir y cerrar la partida 3 veces): bien anotado en CA-H063-5, en Evidencias y en la Definición de hecho. No es un hallazgo.

## Hallazgos

### m1 (menor): `PlanMarkModel.Close` no deja volver a pedir el corte de la versión cerrada
- `PlanMarkModel.cs:87-88`: `Close()` cancela la lane, pero `_cutAsked` sigue en la versión actual. `AskAndTakeTheCut` (`:160`) ya no la vuelve a pedir.
- Escenario: se llama a `Close()` al cerrar la herramienta (su resumen dice «Closing the tool or the game») mientras se corta la versión 5. Se reabre la herramienta sin tocar el plano: `Pieces` no pide la versión 5 y el plano se queda con las piezas de la 4, sin volver a cortarse hasta el siguiente clic.
- Hoy no se da: solo se llama en `ValleyView._ExitTree`. Pero `PlanDrawing._ExitTree` sí se rearma (`_drawnPieces = null`) y la API promete lo mismo.
- Arreglo (TDD): en `Close`, `_cutAsked = -1`. Test: `Close` con un `ManualWorker` vivo, luego `Pieces` → `IsCutting` verdadero y el corte llega. Otra opción: limitar el resumen a «closing the game».

### m2 (menor): la ficha dice cosas inexactas sobre `Shared` y la reentrada
- **«`Shared` se queda para los tests y SimCli»** (CA-H063-1 y Decisiones propias): SimCli no lo usa (`git grep` sobre `tools/`: ninguna referencia a `ThreadPreviewExecutor`, `PlanMarkModel` ni `RoadToolWorld`). Solo lo usan los tests, de forma implícita.
- **El límite de la reentrada** (Revisión de código): no es solo que «el plano no se dibujaría». Si `ValleyView` volviera al árbol, `ThreadPreviewExecutor.Start` (`:285`) no tiene la guarda de la lane, y `PreviewQuery` → `worker.Post` lanzaría `ObjectDisposedException` en `_Process`.
- El límite en sí es aceptable: el valle no es reentrante, y `_uploader` se desecha igual. Lo que hay que corregir es el texto.
- Arreglo: corregir las dos frases de la ficha.

### Fuera de la rama (para `hallazgos-abiertos.md`, menor, lo apunta la principal)
- `Shared` sigue vivo de forma **implícita** como valor por defecto:
  - `RoadToolWorld.NewExecutor` (`RoadPlanController.cs:20`), que es el que lleva `HostedGame.RoadWorld` (`HostedGame.cs:39`);
  - `PlanMarkModel(..., worker = null)` (`PlanMarkModel.cs:83`).
- Escenario: un consumidor nuevo en `src/Game` usa `game.RoadWorld` sin `with`, o `new PlanMarkModel(plan, rules)`, y vuelve sin aviso al hilo sin dueño.
- Un test de arquitectura que busque `PreviewWorker.Shared` en `src/Game` no lo detecta, porque el uso es implícito. No lo recomiendo.
- Lo que cierra el hueco es hacer obligatorio el trabajador (en `PlanMarkModel` y en `RoadToolWorld`) y que los tests pasen el suyo. Eso son 2 o 3 archivos más (`RoadPlanController.cs`, `HostedGame.cs`), que no caben en esta historia (5/5).
- Se descarta de esta rama por presupuesto y porque la decisión se tomó con la recomendada (`[PREGUNTA]` de CA-1). Propuesta: una historia S en la épica.

## Descartados
- La validación de la vista previa no mira el token: un cierre con una validación larga espera 2 s y abandona el hilo, que es de fondo. Está fuera de alcance, como dice la ficha.

## Repaso de los arreglos (2026-12-21, commits `ce6c070d..0253eeef`)
- **m1, cerrado.** `test(...)` `ce6c070d` antes que el `fix` `93558767`. `AfterClosing_TheCutOfTheSameVersion_IsAskedAgain` (`PlanMarkModelWorkerTests.cs:88-102`) tiene una aserción real. Sin el arreglo, `_cutAsked` se queda en la versión, `AskAndTakeTheCut` no la vuelve a pedir y `IsCutting` es falso: así falló, por aserción. Con el arreglo, `Close()` pone `_cutAsked = -1` (`PlanMarkModel.cs:92-96`) y el test comprueba también que el corte llega (`Pieces` no vacío). El trabajo cancelado que `RunAll` ejecuta antes no da resultado, por la guarda `ReferenceEquals` de `TryCollect`. El resumen de `Close` dice ahora lo que hace.
- **m2, cerrado.** He comprobado los dos hechos de la ficha en la rama:
  - `git grep PreviewWorker.Shared sesion/r556-063 -- src/Game tools` no da ningún resultado.
  - `ThreadPreviewExecutor.Start` llama a `worker.Post` sin guarda, y `Post` hace `ObjectDisposedException.ThrowIf(_stopped, …)`.
- **Fuera de la rama:** queda como estaba. Lo apunta la principal en `hallazgos-abiertos.md`.

Veredicto: APROBADA
Hallazgos abiertos: 0
