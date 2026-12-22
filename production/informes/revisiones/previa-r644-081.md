# Revisión previa: sesion/r644-081 (historias 081a y 081b)

> **Revisor**: r646-previa-081 (solo lectura) · **Fecha**: 2026-12-22 · **Diff**: `main...sesion/r644-081` (9 commits, `60c317c8..29d4dff0`)
> **Contra**: `interfaz/herramientas-de-trazado` reglas 2b, 2c, 4 y 11, y `interfaz/camara-y-controles` regla 15 (cambio admin `e403722c`)

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos (la sesión lo pasó; sin cambios en Simulation ni `data/`).
- `comprobar-deuda.ps1 -Rama sesion/r644-081`: solo TD-519 (CARPETA, colores de la marca de la órbita); disparador no cumplido.
- TDD: `test` antes que `feat` en las dos (`60c317c8`→`ec266400`, `ff070881`→`c3017a3c`); el **Fallo inicial** tiene aserciones, no «no compila».

## Lo que está bien
Ctrl+Intro y la Intro del teclado numérico confirman (`PhysicalKeycode` sin mirar modificadores). Intro con un campo de texto: `_UnhandledInput`, el `LineEdit` se la queda. El doble clic termina sin confirmar (`doubleClick` se mira primero). Sin trazo en curso, el clic derecho no hace nada (`PlanHistory.UndoLastPoint` exige `Current.Count > 0`: CA-32g). Un clic derecho que es arrastre, sobre la interfaz o durante otro gesto no avisa. Las suscripciones nuevas se quitan en `Unsubscribe`. El gesto armado no existe en el modo recto: queda bien para la 048.

## Hallazgos
**M-1 (medio) · el diálogo de descartar no para Esc ni Intro.** `CameraNode.cs:164-171`, `RoadToolNode.cs:234`, `ValleyView.cs:146-147`. El diálogo es un `Control` (`ToolPanel.cs:117`), no una `Window`, y nadie lee `ToolPanel.IsDialogOpen` (`:111`). Las teclas llegan por `_Input` del adaptador (`GodotInputAdapter.cs:43`), antes de la interfaz. Escenario: trazo de 3 puntos, pulsar Descartar (se abre el diálogo) y luego Esc. Se deshace el punto 3 detrás del diálogo; con el trazo vacío, `Exit()` saca de la herramienta. La regla 15 pide que, con un diálogo abierto, «volver» lo cierre. Pasa lo mismo con Intro si ningún botón tiene el foco: llega a `RoadToolNode._UnhandledInput` → `Confirm` y **envía** el plano que se iba a descartar. Esto es nuevo de esta rama: antes Esc no hacía nada e Intro solo terminaba el trazo. La 018b-2c (Borrador) solo bloquea el adaptador y no cubre Intro, que entra por `_UnhandledInput`. Arreglo: con el diálogo abierto, `BackRequested` lo cierra y no llama a `selector.Back`, y `Confirm` no actúa. Mejor si esa guarda va en Presentation y lleva test.

**M-2 (medio) · el último punto gana a un candidato mejor.** `RoadMagnet.cs:106,126`, `RoadToolInput.cs:76`. `OnLastPoint` se pone a cierto siempre que el cursor engancharía el último punto, aunque `Best` elija otro candidato más cerca en pantalla. La regla 4 dice «engancharía con ese punto si fuera candidato». La tercera decisión propia de la 081a supone que a menos de `s` no hay otro nodo del plano, pero los nodos y tramos de la red sí pueden estar dentro de `distancia_iman_px`/`_max_m` y a más de `s`. Escenario: último punto A a 4 m de un nodo N de la red (máximo 5 m, unos 10 px). El jugador lleva el cursor sobre N para unirse y hace clic: se **confirma** y no se une a N. Arreglo: `OnLastPoint` solo si el último punto sería el elegido entre los enganchados (o no hay ninguno). Test: cursor a 1 px de N y a 9 px de A → une con N y no confirma.

**m-1 (menor) · el clic derecho no pasa por los controles de `data/`.** `CameraController.cs:114` fija `PointerButton.Right`, mientras que Esc se resuelve con `back` (`controls.jsonc:119-120`). Si el jugador reasigna «volver», el ratón no lo sigue. Arreglo: resolver el gesto `click` del botón con `ActionResolver` y la acción `back`, igual que Esc.

**m-2 (menor) · reservas en cada resolución.** `RoadMagnet.cs:131` usa `_plan.CurrentPlanStroke`, que hace `new PlanStroke` con tres copias de listas (`ToolPlan.cs:85`, `PlanStroke.cs:40-43`). Ocurre en cada `Resolve`, es decir, en cada fotograma con el cursor en movimiento, y ahora también con el imán desactivado (antes, desactivado, no reservaba). La autorrevisión de la 081a dice «sin reservas nuevas», y no es así. Arreglo: leer el último punto de `CurrentStroke` (lista de solo lectura), sin copiar.

**m-3 (menor) · CA-H081a-4 marcada sin cumplirse entera.** Pide que «la vista va a la primera parte no construible». La ficha reconoce que el botón tampoco lo hace, pero marca el criterio `[x]`. No hay historia que lo recoja (grep en `production/`). Arreglo: anotarlo en la ficha como pendiente, fuera de lo cumplido; la principal le da destino en `hallazgos-abiertos.md`.

**m-4 (menor, documentación) · fichas desfasadas.** En la 081a, «Archivos» aún dice que `RoadScenarioRunner` «termina el trazo con un doble clic», y CA-5 conserva el texto de la desviación ya cerrada. Las dos cosas contradicen `d42c25df`.

## CA sin test (Esc en el valle, CA-H081b-3)
La cadena está probada en `ToolSelectorTests` y el cableado es un nodo de Godot: vale verificarla por captura, **una vez cerrado M-1**. M-1 muestra que ese cableado ya tiene lógica (campo de texto, perfil activo, diálogo). Al arreglarlo, conviene llevar esa guarda a una clase de Presentation con su test, en vez de añadir más condiciones a `CameraNode`.

## Pendiente que no es hallazgo
Capturas CA-H081a-6 y CA-H081b-4, y `--road-scenarios` (CA-H081a-5): las revisa el usuario.

## Repaso de los arreglos (2026-12-22, `a547165d..adb59d83`, 8 commits)
Solo lectura, sin `dotnet`: me fío del **Verde final** de la ficha 081b (rápidas de la solución, build sin warnings, format, hash `b8dd4e089ab7259d`). TDD: `29c23aa9` y `c247d7b5` (`test`) van antes de sus `fix`; los refactors (`b42fcc6d`, `2f4e88a8`) van aparte.
- **M-1 cerrado.** `DialogInputGuard` (Presentation, con test) se pone entre `BackRequested` y `selector.Back` (`ValleyView.cs:148-149`): con el diálogo abierto, Esc o clic lo cierra como «Conservar» (`ToolPanel.Close`, igual que el botón, `:141`). Intro pasa por `DialogGuard.Confirm` (`RoadToolNode.cs:237-238`) y no confirma.
- **M-2 cerrado.** `WouldChooseTheLastPoint` (`RoadMagnet.cs:132-136`) mete el último punto como candidato `PlanPoint` en `Best` y compara con `ReferenceEquals`; `Candidate` es un `record` de clase, así que es válido. Sin candidatos enganchados conserva `OnLastPoint`, como pide la regla 4. El caso del escenario está probado en las dos direcciones.
- **m-1 cerrado.** `CameraActions.IsBackClick` resuelve el `click` del botón con la acción `back` de `data/`, y hay test con `back` reasignado al botón central. Al dejar el clic con modificadores fuera de «volver», la decisión queda anotada en la ficha.
- **m-2 cerrado.** `IsOnTheLastPoint` lee `CurrentStroke` sin copiar.
- **m-3 cerrado en la rama.** CA-H081a-4 queda desmarcado y lo pendiente se remite a la historia 085. **Para la principal**: escribir la 085 y apuntarla en `hallazgos-abiertos.md`.
- **m-4 cerrado.** Corregidos los textos de `finish` y CA-5.
- Sin hallazgos nuevos. Detalle sin consecuencia: `BackTrigger.RightClick` conserva su nombre aunque el botón ya sea configurable.

Veredicto: APROBADA
Hallazgos abiertos: 0
