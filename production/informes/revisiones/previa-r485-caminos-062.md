---
titulo: Revisión independiente previa de sesion/r485-caminos-062 (historia herramientas 062)
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-12-20
relacionados:
  - production/stories/herramientas-de-trazado/historia-062-plano-calculado-fuera-del-hilo-principal.md
  - docs/40-decisiones/adr-0016-geometria-compartida.md
---

# Revisión previa: sesion/r485-caminos-062

Revisor: r486-previa-r485 (Opus, solo lectura). Diff `main...sesion/r485-caminos-062`, 10 commits (`6d43f7dd..a174aa1c`), 4 archivos de producción. Gobierna: ADR-0016 D6/D7 y su nota del 2026-12-20.

**Filtro sin modelo:** `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` y `-Ruta src/Game/Tools`: sin hallazgos. `validar-docs.ps1`: 1068 archivos, 0 errores, 0 avisos. Sin compilar ni pasar tests (verde de la ficha: Presentation 1933, Simulation 8857).

## Hallazgos

**M1 (medio) — dos pruebas lentas de la 059 siguen exigiendo los 2 ms del fotograma a un trabajo que ya no está en el fotograma.** `tests/Presentation.Tests/Tools/PlanTriangulationSpeedTests.cs:120` (`AClickOnThePlanOf600M_IsTriangulatedWithinTheBudget`, mínimo de 7) y `:85` (`AClickThatDrawsAStraightStrokeOf600M_…`, mediana) afirman `< BudgetMs` (2 ms, D6) sobre `PlanMeshCache.Of`, que desde esta rama corre en el trabajador. Escenario: la principal pasa la batería completa al integrar con otra sesión compilando → la primera da 2,11-2,30 ms (medido por la propia sesión, igual en `main`) → batería roja, y la principal tiene que buscar la rama culpable de un fallo que no es de nadie. Con la nota del 2026-12-20, el presupuesto de 2 ms del hilo principal lo comprueba ya `PlanMarkModelWorkerTests.AClickOnThePlanOf600M_CostsTheFrameLessThanTheBudget` (honesta: `ManualWorker`, el corte se ejecuta fuera del cronómetro y se mide solo pedir y recoger con sus clases); al trabajador le toca el presupuesto de D7 («hilo de vista previa: percentil 95 < 100 ms por consulta; un solo hilo»). **Proponer retirarla no es honesto del todo; dejarla roja tampoco.** Arreglo en la rama (solo tests): las dos pruebas pasan a medir el trabajo del trabajador contra el listón de D7 (constante del test con la cita, como `BudgetMs`) y siguen escribiendo la cifra en la salida, para que la deriva se vea. CA-H059-3 queda para la principal (cerrarla con esta historia o no), eso sí es decisión suya.

**m2 (menor) — un trabajo que lanza mata el hilo, y con él el proceso.** `src/Presentation/Tools/ThreadPreviewExecutor.cs:102` (`Run` llama a `job()` sin protección) y `:221` (`ThreadPreviewExecutor.Start` envía el `Func` tal cual). Antes, `Task.Run` se tragaba la excepción; ahora una excepción no controlada en un `Thread` propio termina el proceso en .NET. Hoy no hay escenario real: `PreviewQuery.Evaluate` (`PreviewQuery.cs:73-84`) y `PreviewLane.Run` lo capturan todo. Pero `IPreviewExecutor.Start` es pública y su contrato no dice «no debe lanzar» (solo lo dice `IPreviewWorker.Post`): un ejecutor usado por otro cliente futuro (la ficha de un sitio, nota D117) con `Start(() => throw …)` cierra el juego. Arreglo: un `try/catch` en `ThreadPreviewExecutor.Start` (deja la casilla vacía o un `PreviewResult.Failure`), o en el bucle `Run` del trabajador con su `#pragma CA1031` justificado. Test: el de `AJobThatThrows_…` contra el ejecutor.

**m3 (menor) — el cierre del trabajador está hecho pero no tiene dueño, y la ficha marca CA-H062-4 entera.** La nota del ADR pide «parada al cerrar la herramienta o la partida». `PreviewWorker.Shared` (`ThreadPreviewExecutor.cs:42`) es perezoso, de fondo (`:55`) y nadie lo desecha; `PlanMarkModel` (`ValleyView.cs:133`), `PlanDrawing` (`PlanDrawing.cs:50`) y `ThreadPreviewExecutor()` lo cogen solos. **Decisión sobre el punto 7: aceptable como historia aparte, no como defecto de comportamiento de esta rama**, porque: (a) con el hilo ocioso en `Monitor.Wait` no hay coste ni estado que cruce de partida (la cola queda vacía, cada carril es suyo, `Stopping` nunca se cancela); al salir del proceso el hilo de fondo muere sin recursos que liberar (solo datos puros); (b) conectarlo exige `ValleyView` y `RoadToolNode`, no reclamados, y pasaría de 5 archivos. Pero hay tres cosas que esa historia debe llevar como criterios y que hoy son latentes, con escenario:
1. `Dispose` hace `_thread.Join()` sin tiempo máximo (`:94`). Al cerrar la partida con una validación en vuelo (los evaluadores no reciben token, D7 admite 100 ms y un evaluador defectuoso no tiene tope), el hilo principal se queda esperando: el cierre puede colgarse. Pedir `Join(<tiempo técnico>)` y que la casilla de un trabajo que acaba tarde no se use.
2. Tras `Dispose`, `PreviewLane.Start` asigna `_running` (`:181`) antes de que `Post` lance `ObjectDisposedException` (`:183`): el carril queda «calculando» para siempre y `Request` revienta en el hilo de la vista. Si alguien desecha `Shared` (es estático y `IDisposable`), la siguiente partida reutiliza el `Lazy` ya desechado y el primer clic lanza. La historia debe quitar `Shared` (trabajador por partida, inyectado) o impedir desecharlo.
3. Fuga pequeña: un carril abandonado con un trabajo en vuelo (`PlanDrawing` liberado tras `_ExitTree`; el `PlanMarkModel` de una partida cerrada, que no cancela) no desecha su `CancellationTokenSource` enlazado, que queda registrado en el `_stop` de `Shared` mientras viva el proceso: uno por partida cerrada a mitad de corte. Con un trabajador por partida desechado, desaparece.

Para cerrar m3 en la rama: la ficha deja CA-H062-4 como `[x]` solo para la herramienta y el ejecutor, con «partida: historia <id>», y la principal escribe esa historia `Lista` (≤ 5 archivos) con los tres criterios de arriba antes de integrar (regla 2b).

## Comprobado sin hallazgo
- **Cola del trabajador:** `Queue` bajo `lock` + `Monitor.Wait/Pulse`, bucle `while` contra despertares espurios; ni pérdidas ni duplicados; `Dispose` idempotente; `Post` tras cerrar lanza.
- **Carril:** como mucho uno en vuelo (`Start` solo con `_running` nulo o desde `TryCollect` tras consumir la casilla; `Cancel` no anula `_running`, así que no se lanza otro encima). La versión se comprueba **al recoger** (`done.Version == _asked`), no solo al empezar: un resultado que acaba después de la cancelación se descarta. `Volatile.Write`/`Interlocked.Exchange` en la casilla; `Dispose` del CTS en el hilo de la vista, después de que el trabajo dejó de usar el token. Cancelación cooperativa: antes de cada anillo (`PlanPieceMesh.cs:110`) y entre ensamblar y cortar (`PlanMarkModel`); `OperationCanceledException` excluida del fallo con `when`.
- **Caché cancelada:** `_used` parcial + `_kept` intactos; el siguiente `Of` da la malla entera (test `ACancelledTriangulation_…`). Un solo trabajo a la vez por caché.
- **Mezcla de versiones:** las piezas de un corte solo se clasifican con la respuesta de **su** versión (`EvaluationOf(_cut.Version)`), si no, desconocidas; nunca piezas N con clases N+1. Fallo como estado, por corte llegado.
- **Captura inmutable:** los trazos van copiados (`ToArray` de `PlanStroke`, que copia sus puntos), `PlanPieceSet` inmutable, reglas y `EmptyNetwork` inmutables; los cierres no capturan `this` ni nodos. `RoadPlanPieces.Of` no lee estado vivo de Simulation.
- **Godot fuera del trabajador:** el trabajo de `PlanDrawing` solo llama a `PlanMeshCache.OfCancellable` (Presentation pura); `ArrayMesh`, materiales y etiquetas solo en `DrawMesh` desde `_Process`. Recoger cada fotograma no reserva memoria. (Latente, sin escenario hoy: el comentario de `_ExitTree` dice que al volver al árbol se piden las piezas de nuevo, pero `RoadToolNode` solo redibuja si cambian las marcas; `RoadToolNode` nunca sale del árbol, así que no ocurre.)
- **CA-H062-1:** compara de verdad vértices, borde, clases, contornos y, por clase, triángulos y bordes en orden, en 400 trazos de semilla fija, con el hilo real.
- **TDD:** `test` antes de cada `feat` (`6d43→6dc7`, `94d5→d03d/8c5e`); fallos iniciales por aserción; sin `Thread.Sleep` (esperas `SpinUntil` con tope de 10 s solo como red, y `ManualWorker` donde importa el orden). Refactor en commit aparte. 4 archivos de producción.
- **Tamaño:** `PlanMarkModel.cs` ~370 líneas, con ~50 de tablas de claves; aceptable con la justificación de la ficha (partir pide archivo nuevo). Sin números de diseño nuevos sin sitio (el 2 ms y el nombre del hilo son de test o técnicos y comentados).

## Resultado
Arreglar en la rama M1 y m2 (tests antes); m3 se cierra con la corrección de la ficha y la historia `Lista` del dueño del hilo. Después, repaso solo de lo cambiado.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
