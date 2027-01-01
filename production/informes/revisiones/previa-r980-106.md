# Revisión previa: `sesion/r980-106` (historia 106)

Revisor: r981, solo lectura, 2026-12-27. Diff `main...sesion/r980-106`, punta `429da8aa2`. Sin compilar ni pasar tests: build y baterías son los que declara la ficha. Pasados: `comprobar-historia.ps1` (sin problemas) y `comprobar-deuda.ps1` (ninguna EXACTA; CARPETA TD-479, que no aplica). No pasados: `comprobar-premisas.ps1` ni `comprobar-antes-de-revisar.ps1` (este compila); la ficha tampoco dice que la sesión los pasara.

Veredicto: APROBADA
Repaso corto de la principal (vía corta, 2026-12-27): leídos `fb73cf7e0` (las dos guardas usan `GameSources()`, 61/61 en verde) y `c76863b99` (ficha). Los dos hallazgos quedan cerrados.
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

El código de producción es correcto. Los dos hallazgos son menores, de un test y de la ficha, y caben en la vía corta.

## Hallazgos
1. **Menor. El recorrido de las fuentes de `Game` queda escrito tres veces** (`tests/Simulation.Tests/Architecture/ArchitectureTests.cs`).
   - La rama añade `GameSources()` (`:268`), pero `Game_NamesNoWorkingStateOfTheSimulation` (`:197`) y `Game_NeverWaitsForTheSimulation` (`:281`) siguen con su propia copia de `Directory.EnumerateFiles(...)`, y con otro filtro: solo quitan `.godot`, no `bin` ni `obj`.
   - **Consecuencia**: con un `src/Game/bin` u `obj`, las tres guardas del mismo archivo no miran los mismos fuentes, y un cambio del filtro hay que hacerlo en tres sitios.
   - **Arreglo**: que las dos usen `GameSources()`, en un commit `refactor(...)` aparte.
2. **Menor. La ficha dice que TD-368 sigue abierta, y está cerrada** (ficha 106, línea 4).
   - `deuda-tecnica.md:374` la da por `Cerrada`: la pagó la 147 (`04a8a0846`). La previa de la 147 (`previa-r906-147.md:45`) ya pedía corregir esta línea y decidir si CA-H106-4 se quitaba o se quedaba como norma.
   - **Arreglo**: decir que TD-368 está cerrada y que CA-H106-4 se mantiene como norma: prohíbe todo `global using` en `Game`, no solo los de la Simulación.

## Hilos: quién crea, quién libera y cuándo
- **En el juego hay un solo hilo y un solo dueño.** `ValleyView.Start` crea el `PreviewWorker` (`ValleyView.cs:178`) y se lo pasa a `ValleyTools`, que lo da a los dos mundos (`ValleyTools.cs:117` y `:141`), a `PlanMarkModel` (`:184`) y a los dibujos. Nadie más crea uno en `src/`.
- **Se libera en `ValleyView._ExitTree`** (`:138-139`): primero `_planMarks.Close()`, que cancela el corte, y después `Dispose()`, que cancela el trabajo en curso, vacía la cola y espera al hilo hasta 2 s. Es el mismo orden que en `main`; la rama no lo toca. Los trabajos leen capturas inmutables, así que un hilo que pase de los 2 s no lee estado vivo.
- **La comprobación llega antes de crear nada**: los dos controladores miran `NewExecutor` antes de pedir los ejecutores, y `PlanMarkModel` mira el hilo antes de abrir su carril. Un rechazo no deja ningún hilo suelto.
- **Tests**: `PreviewQueryTests` crea un hilo por caso y lo libera en `Dispose`. En `PausedRoadToolFeedTests` el `using` del hilo va después del de la partida, así que se libera antes que ella. Los demás usan `InlinePreviewExecutor`, sin hilo.
- **Fuera de esta rama, solo apuntado**: si `ValleyView.Start` lanzara tras la línea 178, `_feed` seguiría nulo, el siguiente `_Process` volvería a llamarlo y cada intento dejaría sin dueño el hilo anterior. Ya era así en `main`, no conozco ningún caso que lo provoque y `ValleyView.cs` no está en el diff.

## Criterios
- **CA-H106-1**: cumplido, con test. Sin reglas sigue sin pedir hilo (lo usan los demás casos de `PlanMarkModelTests`).
- **CA-H106-2**: cumplido, con test en los dos controladores y otro del caso sin reglas. `HostedGame.cs:39` crea el mundo sin ejecutor y `ValleyTools` lo añade con `with`: el juego no llega al rechazo.
- **CA-H106-3**: cumplido. No queda ningún uso de `Shared` ni del constructor sin parámetros en `src/`, `tests/` ni `tools/`.
- **CA-H106-4**: cumplido. La expresión ve el `global using` normal, con `static` y con alias, y no marca `global::` ni un comentario de línea.
- **TDD**: `608e70037` (tests) va antes que `db236dd28`, con fallos de aserción. **Alcance**: los 4 archivos previstos. **Simulación**: no se toca; ni soak ni hash.

## Para la principal
- Al integrar: la 106 a `Implementada` en la tabla de la épica (`herramientas-de-trazado.md:175`) y cerrar P63-1 en `hallazgos-abiertos.md:279`.
