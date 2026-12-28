# Revisión previa: sesion/r1048-048b (historia herramientas 048b, el modo curva en el panel y junto al cursor)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1050-previa-r1048 (solo lectura, Opus) · **Diff**: `main...sesion/r1048-048b` (`3c9fb9111` test → `af56a9247` feat → `b64098a71` docs)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

**Repaso corto de la principal (2026-12-28), `d2e02d76d..c5f296232`:** el 5 está cerrado: el rectángulo del anuncio empieza en el borde del icono. Test antes (`2c0b06af0`); leído el diff, el verde (1393 de `Tools`) es el de la sesión. Nada visto en el juego. Lo de abajo son los repasos anteriores.

## Filtro sin modelo (primera revisión)
- `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos.
- `comprobar-premisas.ps1` solo lo he pasado sobre mi worktree (`main`), no sobre la rama. En el diff no hay nada de lo que busca.
- No he compilado ni pasado tests, como pedía el encargo: el verde es el de la ficha. Nada se ha visto en el juego.

## Repaso de los arreglos (2026-12-28, sesión r1053-repaso-r1048, `4bd1a865c~1..ae43f9fbd`)
Solo lectura del diff, sin compilar ni pasar tests; nada visto en el juego. `comprobar-historia.ps1` y `comprobar-deuda.ps1` sobre la rama: sin hallazgos.

### Cerrados
1. **[MEDIO] El texto del gesto tapaba el anuncio del imán: cerrado.** Ahora va a la izquierda del cursor (`CursorTextPlacement`). Con las cámaras del hallazgo (inicial, 45° a 300 m y vertical lejana) ya no se tapan, tampoco junto a los bordes derecho e inferior. Quedaba un caso más estrecho, el hallazgo 3.
2. **[MENOR, deuda] Botones de modo dentro de `ToolPanel`: cerrado** con `ToolPanelModeButtons` (`23eb1a8cd`), sin cambio de comportamiento:
   - **Señales**: la misma llamada a `Choose`, que lee `_selector` al pulsar; `SetPressedNoSignal` en cada fotograma, como antes.
   - **Foco y orden**: siguen con `FocusMode.None` y en el mismo sitio, bajo las subherramientas.
   - **Idioma**: `Retext` se llama desde el mismo punto de `Redraw`.
   - **Nodos**: cuelgan del árbol, que los libera; la clase no se suscribe a nada externo.

## Tercera vuelta (2026-12-28, sesión r1056-repaso-r1048, `daa18a1c1~1..d2e02d76d`)
Solo lectura, sin compilar ni pasar tests; nada visto en el juego. `comprobar-historia.ps1` y `comprobar-deuda.ps1` sobre la rama: sin hallazgos.

### Cerrados
3. **[MENOR] Con la cámara casi vertical y cerca, el texto tapaba el principio del texto del anuncio: cerrado.** `MagnetMarker.TextOnScreen` da el rectángulo real del texto. Comprobado leyendo: escala de tamaño fijo, desplazamiento, contorno, dos líneas, cambio de idioma y anuncio oculto o detrás de la cámara.
4. **[MENOR] En la esquina inferior izquierda el texto saltaba arriba y tapaba el reloj: cerrado.** Sin anuncio va junto al cursor, ajustado a la ventana; con anuncio y sin sitio a la izquierda ni debajo, va justo encima de él.

### Abierto
5. **[MENOR] El texto del gesto tapa parte del icono del anuncio cuando la marca queda a la izquierda del cursor.**
   - **Dónde**: `MagnetMarker.cs:99-115`. El rectángulo solo cubre el texto, pero la regla 11 define el anuncio como «un texto con icono», y CA-H048b2-1 pide no cubrirlo.
   - **Por qué**: el icono va centrado en la marca, a la izquierda del texto (acaba 5 px antes). El texto del gesto se coloca a 20 px del texto del anuncio, es decir, encima del icono, con fondo negro opaco y en una capa superior.
   - **Cálculo** (no captura; 1920×1080, campo de visión de 50°, icono de 46 px, cursor sobre el punto, 600 px a la izquierda del centro y 160 px por debajo, como en el hallazgo 3):

     | Cámara | Marca respecto al cursor | Parte del icono tapada (ancho × alto) |
     |---|---|---|
     | 90°, 20 m | 106 px a la izquierda, 28 px abajo | 31 × 31 px, centro incluido |
     | 90°, 30 m | 67 px, 18 px | 31 × 21 px |
     | 90°, 50 m | 38 px, 10 px | 31 × 13 px |

     Con cámaras más inclinadas la marca sube y el solape desaparece.
   - **Arreglo**: que el rectángulo empiece en el borde izquierdo del icono (marca menos la mitad de `icon_size_ratio` en píxeles), y renombrar el método y su comentario. En alto no hace falta: el icono cabe en la altura del texto, también con una sola línea. `CursorTextPlacement` no cambia. Son pocas líneas de presentación: cabe en la vía corta.

### Sin hallazgo
- **TDD**: el test va antes que el arreglo, con fallo por aserción, y cubre el anuncio desplazado, el borde y la esquina.
- **Nodos**: `ValleyView` añade `RoadToolNode` antes que `RoadEditNode`, y hay uno solo; `Single()` no falla.
- **Un fotograma de retraso**: `ValleyView` coloca el texto antes de que `RoadToolNode` actualice la marca. Solo se notaría, si acaso, al mover la cámara: para la captura.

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
| CA-H048-3 | Cumple; ver el hallazgo 5. |
| CA-H048-7 | Cumple. |
| CA-H048b2-1 | A medias: hallazgo 5. |
| CA-H048b2-2 | Cumple en código. |
| CA-H048-4 y CA-H048b2-3 | Captura pendiente del usuario; no es un hallazgo. |

## Sin hallazgo
- **TDD**: el test va antes y el fallo inicial es por aserción.
- **Pulsar el modo ya activo**: Godot soltaría el botón, pero `ShowPlanMode` repone su estado en cada fotograma, y `Choose` no toca ni el gesto ni el historial.
- **Memoria por fotograma**: el código nuevo no reserva nada en cada fotograma.
- **Para la principal**: la épica (`herramientas-de-trazado.md:94`) sigue con la 048b en «Lista»; falta la fila de la 048b2.
