# Revisión previa: sesion/r1048-048b (historia herramientas 048b, el modo curva en el panel y junto al cursor)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1050-previa-r1048 (solo lectura, Opus) · **Diff**: `main...sesion/r1048-048b` (`3c9fb9111` test → `af56a9247` feat → `b64098a71` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 1 (el hallazgo 2)

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos.
- `comprobar-premisas.ps1` solo lo he pasado sobre mi worktree (`main`), no sobre la rama. En el diff no hay nada de lo que busca.
- No he compilado ni pasado tests, como pedía el encargo: el verde es el de la ficha. Nada se ha visto en el juego.

## Hallazgos
1. **[MEDIO] El texto del gesto puede tapar el anuncio del imán, sobre todo el motivo de «No se puede unir aquí».**
   - **Dónde**: `src/Game/Tools/RoadEditNode.cs`, `FollowCursor`, frente a `MagnetMarker.cs` (`ShowMagnet` lo sigue dibujando con el gesto armado; `RoadMagnetCursor.TheClickCanJoin` lo permite).
   - **Por qué**: la caja del texto tiene fondo negro opaco, va en una capa por encima del mundo y empieza 20 px a la derecha y 20 px por debajo del cursor. El anuncio empieza unos 35 px a la derecha del punto, centrado en una marca a 3 m de altura. Si esos 3 m ocupan pocos píxeles, los dos textos coinciden.
   - **Escenario**: gesto de tres puntos armado y cursor junto a un nodo donde la unión no es posible (anuncio de dos líneas).
   - **Cálculo** (no captura; ventana de 1080 px, campo de visión de 50°, línea de unos 39 px):

     | Cámara | Una línea | Dos líneas |
     |---|---|---|
     | Inicial (45°, 150 m) | No se tapa | 3 a 15 px |
     | 45°, 300 m | Hasta 3 px | 11 a 23 px |
     | Vertical | Hasta 11 px | 19 a 31 px |

     El máximo es con el cursor 12 px por encima del punto, el alcance del imán en pantalla.
   - **Junto al borde derecho o inferior** la caja se desplaza hacia dentro (`Min(room)`) y puede tapar más, también el cursor.
   - **Por qué es de esta rama**: antes esa etiqueta solo salía tras un rechazo. Ahora está fija todo el tiempo que dura el gesto, justo cuando se busca dónde unir. La ficha lo deja como comprobación de la captura (paso 5), pero se puede evitar ya.
   - **Arreglo**: colocar el texto del gesto donde no llegue el anuncio, por ejemplo a la izquierda del cursor (el anuncio siempre va a la derecha), también junto a los bordes. Cabe en `RoadEditNode.cs`; es presentación pura y se confirma en la captura ya pendiente.
2. **[MENOR, deuda] `ToolPanel.cs` pasa de 361 a 426 líneas con una pieza que se puede separar.**
   - **Dónde**: `PlanModeLooks`, `IconStart`, `IconEnd`, `CreatePlanModeButtons`, `IconOf`, `ShowPlanMode` y sus textos en `Redraw`.
   - **Por qué cuenta**: la ficha lo deja porque sería un séptimo archivo, pero «Antes de integrar, todo lo solucionable» (punto 3) dice que el tamaño no lo convierte en deuda. El umbral de 300 líneas es orientativo (`tech-debt`, sin confirmar).
   - **Arreglo**: una clase propia para los botones de modo, como se hizo con `ToolPanelDialog` (142b), en un commit `refactor(...)` aparte. Al ser el séptimo archivo, necesita el visto bueno de la principal; si prefiere descartarlo, basta con anotar aquí el motivo.

## Decisiones de la sesión
| Decisión | Valoración |
|---|---|
| 6 archivos en vez de 5 | Correcta: `CLAUDE.md` obliga a parar con más de 6. `ToolSelector.PlanModes` evita tocar el cableado, y la entrada de terreno no lo pisa porque no recibe curvas. |
| CA-H048-7 sin `Refused` | Correcta. `RoadEditReason` calla cuando cambian la subherramienta, `ToolPlan.Version`, las marcas o lo que hay bajo el cursor en Editar. Soltar el gesto no cambia `Version`, así que el mensaje podría seguir tras Esc. El test cubre que no pase al gesto siguiente. |
| Clave nueva `tools.gesture.no_point` | Correcta: la regla 2c pide que un mensaje lo diga y no había clave. Está en los dos idiomas y en `ToolPanelTextsTests`. |

## Lo que pedía mirar el encargo
- **Textos**: la especificación no fija frases literales. Los nombres corresponden a la regla 10 (recto; curva tangente o de tres puntos) y los del cursor a la 2c. Inglés y español dicen lo mismo. El modo libre no se ofrece, como en la 048.
- **El texto desaparece**: `CursorHint` depende de `ToolPlan.ArmedControl`, que se borra con Esc o clic derecho (`Back`), al cambiar de herramienta (`Select`) o de subherramienta (`SelectSubTool`), al salir (`Exit`), al deshacer, al descartar, al confirmar y al cambiar de modo. La cruz lo sigue en cada fotograma y se restaura en `_ExitTree`.
- **Un motivo de rechazo y el gesto a la vez**: gana el motivo, y calla en cuanto cambia lo que lo causó. No se queda ninguno fijo.
- **Foco**: los botones de modo llevan `FocusMode.None`. Los de subherramienta sí lo toman, desde antes, pero `GodotInputAdapter` les quita Intro, Espacio, Tab y flechas. No roban teclas.

## Criterios
| Criterio | Resultado |
|---|---|
| CA-H048-2 | Cumple en código: icono propio por modo, texto en dos idiomas, cambio con el ratón en un solo paso de deshacer. Las teclas y el panel leen lo mismo. |
| CA-H048-3 | Cumple; ver el hallazgo 1. |
| CA-H048-7 | Cumple. |
| CA-H048-4 | Captura pendiente del usuario; no es un hallazgo. |

## Sin hallazgo
- **TDD**: el test va antes y el fallo inicial es por aserción.
- **Pulsar el modo ya activo**: Godot soltaría el botón, pero `ShowPlanMode` repone su estado en cada fotograma, y `Choose` no toca ni el gesto ni el historial.
- **Memoria por fotograma**: el código nuevo no reserva nada en cada fotograma.
- **Para la principal**: la épica (`herramientas-de-trazado.md:94`) sigue con la 048b en «Lista».
