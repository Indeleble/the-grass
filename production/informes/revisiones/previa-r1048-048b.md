# Revisión previa: sesion/r1048-048b (historia herramientas 048b, el modo curva en el panel y junto al cursor)

> **Fecha**: 2026-12-28 · **Revisor**: sesión r1050-previa-r1048 (solo lectura, Opus) · **Diff**: `main...sesion/r1048-048b` (`3c9fb9111` test → `af56a9247` feat → `b64098a71` docs)

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2 (el 3 y el 4, del repaso; el 1 y el 2 están cerrados)
Deuda solucionable pendiente: 0

## Filtro sin modelo (primera revisión)
- `comprobar-historia.ps1 -Rama` y `comprobar-deuda.ps1 -Rama`: sin hallazgos. Árbol limpio y fusión con `main` sin conflictos.
- `comprobar-premisas.ps1` solo lo he pasado sobre mi worktree (`main`), no sobre la rama. En el diff no hay nada de lo que busca.
- No he compilado ni pasado tests, como pedía el encargo: el verde es el de la ficha. Nada se ha visto en el juego.

## Repaso de los arreglos (2026-12-28, sesión r1053-repaso-r1048, `4bd1a865c~1..ae43f9fbd`)
Solo lectura del diff, sin compilar ni pasar tests; nada visto en el juego. `comprobar-historia.ps1` y `comprobar-deuda.ps1` sobre la rama: sin hallazgos.

### Cerrados
1. **[MEDIO] El texto del gesto tapaba el anuncio del imán: cerrado.** Ahora va a la izquierda del cursor (`CursorTextPlacement`). Con las cámaras del hallazgo (inicial, 45° a 300 m y vertical lejana) ya no se tapan, tampoco junto a los bordes derecho e inferior. Queda un caso más estrecho, el hallazgo 3.
2. **[MENOR, deuda] Botones de modo dentro de `ToolPanel`: cerrado** con `ToolPanelModeButtons` (`23eb1a8cd`), sin cambio de comportamiento:
   - **Señales**: la misma llamada a `Choose`, que lee `_selector` al pulsar; `SetPressedNoSignal` en cada fotograma, como antes.
   - **Foco y orden**: siguen con `FocusMode.None` y en el mismo sitio, bajo las subherramientas.
   - **Idioma**: `Retext` se llama desde el mismo punto de `Redraw`.
   - **Nodos**: cuelgan del árbol, que los libera; la clase no se suscribe a nada externo.

### Abiertos
3. **[MENOR] Con la cámara casi vertical y muy cerca, el texto aún tapa el principio del anuncio en la parte izquierda de la pantalla.**
   - **Dónde**: `CursorTextPlacement.cs`, que da por hecho que el anuncio siempre empieza a la derecha del cursor.
   - **Por qué**: la marca está a 3 m de altura; vista desde arriba y de cerca, la perspectiva la aleja del centro de la pantalla, es decir, hacia la izquierda en la mitad izquierda.
   - **Cálculo** (no captura; 1920×1080, dos líneas, cursor sobre el punto, 600 px a la izquierda del centro y 160 px por debajo). El texto del gesto acaba en -20 px y empieza en +20 px de alto:

     | Cámara | Inicio del anuncio | Final por abajo | Solape a lo ancho |
     |---|---|---|---|
     | 90°, 50 m | -3 px | +49 px | No |
     | 90°, 30 m | -32 px | +57 px | 12 px |
     | 90°, 20 m | -71 px | +67 px | 51 px (varias letras) |
     | 75°, 30 m | -32 px | +22 px | Roza |
     | 60° o menos | - | - | No: el anuncio queda más arriba |

     Más abajo en la pantalla (400 px bajo el centro), a 75° y 30 m, el solape ya es de 16 px de ancho y 30 de alto. Junto al borde izquierdo el 6 % del alto (65 px) tampoco basta: a 90° y 20 m, el anuncio baja hasta 67 a 110 px.
4. **[MENOR] En la esquina inferior izquierda el texto salta arriba y tapa el reloj.**
   - **Dónde**: `CursorTextPlacement.cs`, última línea (devuelve `0, 0`), frente a `ClockLabel.cs` (arriba a la izquierda, margen de 8 px, capa inferior). El fondo del texto es negro opaco: oculta fecha, estación y hora.
   - **Escenario**: gesto armado y cursor a menos de un ancho de texto (más 20 px) del borde izquierdo y en los últimos 95 px, más o menos, a 1080 px de alto.
   - **Además**: el texto queda a casi una pantalla del cursor, y la regla 2c pide que sea el cursor quien lo indique. Salta aunque no haya ningún anuncio que esquivar.
   - **Valoración de la `[PREGUNTA]` de la ficha**: no recomiendo mantener la opción aplicada.

**Arreglo propuesto para los dos**: pasar a la función el rectángulo real del anuncio en pantalla (o nada si no hay). Sin anuncio, el texto va junto al cursor y se ajusta a la ventana. Con anuncio, va en el primer hueco libre: izquierda, debajo o encima de él. Con esto sobra el 6 % fijo. Necesita test antes, con un anuncio desplazado a la izquierda y con la esquina.

**Pruebas actuales**: el test va antes que el arreglo y falla por aserción, pero supone el anuncio a la derecha (51 px como máximo) y da por bueno el `(0, 0)` de la esquina, así que no detecta ninguno de los dos casos.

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
| CA-H048-3 | Cumple; ver los hallazgos 3 y 4. |
| CA-H048-7 | Cumple. |
| CA-H048b2-1 | A medias: hallazgos 3 y 4. |
| CA-H048b2-2 | Cumple en código. |
| CA-H048-4 y CA-H048b2-3 | Captura pendiente del usuario; no es un hallazgo. |

## Sin hallazgo
- **TDD**: el test va antes y el fallo inicial es por aserción.
- **Pulsar el modo ya activo**: Godot soltaría el botón, pero `ShowPlanMode` repone su estado en cada fotograma, y `Choose` no toca ni el gesto ni el historial.
- **Memoria por fotograma**: el código nuevo no reserva nada en cada fotograma.
- **Para la principal**: la épica (`herramientas-de-trazado.md:94`) sigue con la 048b en «Lista»; falta la fila de la 048b2.
