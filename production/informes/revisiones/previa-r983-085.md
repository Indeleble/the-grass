# Revisión previa: `sesion/r983-085` (historia 085)

Revisor: r986, solo lectura, 2026-12-27. Diff `main...sesion/r983-085`, punta `b5709db4f`. Sin compilar ni pasar tests: build y baterías son los que declara la ficha. Pasados: `comprobar-historia.ps1` (sin problemas) y `comprobar-deuda.ps1` (ninguna deuda abierta tocada). No pasados: `comprobar-premisas.ps1` ni `comprobar-antes-de-revisar.ps1` (este compila); la ficha tampoco dice que la sesión los pasara.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso (r989, 2026-12-27, `b5709db4f..6957249ad`)
Solo lectura, sin compilar ni pasar tests: los resultados son los que declara la ficha (rápidas con 0 fallos, build y formato limpios). La mezcla de `main` solo trae documentos de `production/`.
- **Hallazgo 1, cerrado.** `CameraController.FlyTo` ignora la petición si `GestureRecognizer.IsDragging`, y `CameraNode.FlyTo` pasa por ahí; no queda otro vuelo que lo rodee, salvo el salto inicial al montar. La petición se descarta, no se aplaza, como pide la especificación. Con el botón pulsado sin mover sí vuela, y no hay salto después: el punto agarrado se calcula al empezar el arrastre, con la vista de ese momento. Tests con los dos botones, durante el arrastre y tras soltar.
- **Hallazgo 2, cerrado.** `ProblemView` vuela también con `Differs` si hay posición, que las dos herramientas rellenan con la primera diferencia. CA-H085-4 está corregido y su `[PREGUNTA]`, retirada. Marcar la diferencia sigue en la fila pendiente de la épica («Llevar la vista, lo que falta»).
- **TDD**: `9802070f2` (tests) va antes que `5fcda88fd`, con fallos de aserción anotados. 6 archivos de producción, dentro del límite.
- **Sin probar en el juego**: los dos arreglos; lo dice la ficha.
- **Para la principal**: el usuario ya aceptó la captura, pero la casilla de CA-H085-5 sigue sin marcar y dice «pendientes del usuario»; actualizarla al cerrar. Siguen en el worktree `r983-085` los archivos sin seguimiento de Godot.

Lo que sigue es la revisión original de r986, sobre `b5709db4f`; sus dos hallazgos están cerrados.

El caso normal funciona: un plano en rojo lleva la vista a su primera parte, una vez por confirmación. Los dos hallazgos salen de leer el código contra las especificaciones aprobadas; no los he reproducido en el juego.

## Hallazgos
1. **Medio. Confirmar con Intro durante un arrastre de la cámara la hace volar, y luego salta de vuelta** (`src/Game/Valley/CameraNode.cs:78`).
   - La especificación de cámara dice que una petición de llevar la vista se ignora mientras dura el arrastre (`camara-y-controles/especificacion.md:232` y `:422`). `CameraNode.FlyTo` llama a `Rig.FlyTo` sin mirarlo, y ni `CameraController` ni `CameraRig` lo comprueban. Es la primera petición real de vuelo del juego: el hueco estaba, pero nada lo alcanzaba.
   - **Escenario**: plano en rojo, botón derecho arrastrando el suelo y quieto, Intro. La vista vuela al problema; al mover o soltar el ratón, `CameraGestures.Pan` devuelve el punto agarrado bajo el cursor y la vista salta de golpe a donde estaba. Con el botón central, el vuelo empieza y se corta al mover.
   - **Arreglo**: que `CameraController` ofrezca el vuelo y lo ignore si `GestureRecognizer` está arrastrando; `CameraNode.FlyTo` lo usa. Test antes, en `CameraControllerTests`, con los dos botones y un caso tras soltar. Suma 2 archivos de producción (6 en total, dentro del límite).
2. **Medio. Con `Differs` la vista no va a la diferencia, y la especificación aprobada lo exige** (`src/Presentation/Tools/ProblemView.cs:22`).
   - Regla 4, «Revalidación» (`herramientas-de-trazado/especificacion.md:180`): la vista «va a la primera diferencia y la marca». Lo repiten CA-15 y CA-17b (`pruebas.md:63` y `:68`). La ficha solo cita la tabla de estados («va al problema **o** marca la diferencia»), que es menos precisa. CA-H085-4 contradice esos criterios.
   - **Escenario**: el jugador confirma mirando lejos y otra obra acaba de volver no construible un tramo. No se envía, el panel dice que el plano cambió y la vista se queda donde estaba. `Position` ya trae el punto en las dos herramientas (`PlanConfirmation.Settle`, `TerrainConfirmation.Settle`) y nadie la usa.
   - **Arreglo**: volar también con `Differs` si hay posición; cambiar el caso de `AnotherResult_DoesNotMoveTheView` y corregir CA-H085-4 y su `[PREGUNTA]`. El criterio lo escribió la principal: debe dar su visto bueno al cambio. Si prefiere otra historia, que la cree y lo anote aquí.

## Criterios
- **CA-H085-1**: cumplido, con test (posición en metros y con un `CameraRig` real).
- **CA-H085-2**: cumplido. Compara por referencia, y cada confirmación crea un resultado nuevo; ocultar y volver a abrir la herramienta no repite el vuelo.
- **CA-H085-3**: cumplido en tests: caminos por las tres vías y zanja con botón e Intro. El segundo clic de la zanja no existe todavía (088c).
- **CA-H085-4**: cumplido como está escrito, pero contradice la especificación (hallazgo 2).
- **CA-H085-5**: pendiente del usuario.
- **TDD**: `4910958a7` y `8411c361b` (tests) van antes que `f711119aa`, con fallos de aserción. **Simulación y `data/`**: no se tocan; ni soak ni hash.

## Captura para el usuario
Enseñar **`2-intro-la-vista-va-al-problema.png`**, con `1-antes-mirando-lejos.png` al lado para comparar (`production/informes/evidencias/herramientas-de-trazado-085/`). Qué mirar: en la 1 no se ve el camino; en la 2, tras Intro, su inicio en rojo queda en el centro. El panel de la derecha tapa parte del camino y de su motivo.

## Para la principal
- **Sin destino que yo haya encontrado** (busqué en `production/epics` y `production/stories`): el pulso de llegada del vuelo (`camara-y-controles/especificacion.md:499`), que la render 014 dejó fuera de alcance y ahora ya tiene un vuelo al que acompañar, y el botón «Siguiente problema» (regla 4), con `NextProblem` escrito y sin nadie que lo llame. Tampoco se marca la primera diferencia (regla 4): nadie lee `PartIndex`. No son defectos de esta rama; necesitan historia o fila de pendiente.
- El worktree `r983-085` tiene archivos sin seguimiento que genera Godot (`*.uid`, `src/Game/.gitignore`, un `.import`): limpiarlos antes de integrar.
- Al integrar: la 085 a `Implementada` en la tabla de la épica (`herramientas-de-trazado.md:140`).
