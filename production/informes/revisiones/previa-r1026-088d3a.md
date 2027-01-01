# Revisión previa a integrar: r1026-088d3a (herramientas-de-trazado 088d3a, el perfil de la presa y sus teclas)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1027-previa-r1026 (solo lectura, Opus) · **Diff**: `main...sesion/r1026-088d3a` hasta `c573b58c1`
> **Repaso**: 2026-12-27, sesión r1030-repaso-r1026 (solo lectura, Opus) · commits `df273bbbb..9518f241a`

Veredicto: APROBADA
Hallazgos abiertos: 0

**Repaso corto de la principal** (2026-12-27, `a71c579d1` y `1f8edfe93`, solo tests y fichas): coronación del fantasma y teclas con relleno pendiente, verde final anotado y señal de `WallSight.Refresh()` escrita en la 088d3b. La 088d3b queda en 6 archivos: la principal la parte antes de repartirla (práctica 1 de épica).
Deuda solucionable pendiente: 0

El código queda bien y no hay defectos de comportamiento abiertos. Quedan cuatro menores: dos huecos de test y dos de ficha. Son unas 20 líneas sin tocar `src/`: caben en la vía corta.

## Repaso de los arreglos (`9518f241a`)
| N.º | Estado | Comprobado |
|---|---|---|
| 1 | **Abierto en parte (menor)** | Lo colocado usa `WallProfile.Of` y hay test con dos suelos de partida. Falta el fantasma (abajo). |
| 2 | Cerrado | `TakeDrawing` y `TakeGhost` tienen cada uno su comprobación de cambios. `MovingTheCursor_GivesOnlyTheGhost` lo fija y el test de reserva cubre los dos. |
| 3 | Cerrado | `CellsAt` toma los dos lados de un borde y las cuatro celdas de una esquina, como `Supercover`. Fuera del mapa `HeightAt` da la celda del borde, así que no marca de más. Tests: borde, extremo en borde y esquina. |
| 4 | Cerrado | Hay un caso con `hidden`, otro con el paño demasiado alto que sí sale, y el recorte del borde inferior. |
| 5 | **Abierto en parte (menor)** | `Refresh()` vuelve a medir lo colocado y el fantasma, con test. Falta cerrar su destino en la 088d3b (abajo). |
| 6 | **Abierto en parte (menor)** | La profundidad y la altura del muro quedan fijadas. La cota del relleno, no (abajo). |
| 7 | **Nuevo (menor)** | La ficha no tiene el verde de los arreglos (abajo). |

### Lo que queda
- **1. La coronación del fantasma no está probada.** `WallSight.cs`, `GhostSpans`: al separarlo, el fantasma calcula su coronación por su cuenta (`PlacedStrokes().FirstOrDefault()?[0] ?? from`), así que siguen siendo dos caminos. El código es correcto, pero en todos los tests el fantasma sale del mismo suelo que el primer trazo: con `first = from` no fallaría ninguno, y el jugador vería el tramo a otra altura que el muro. Arreglo: un test con `Trace(2, 8)`, un punto en (14, 9) y el cursor en x = 18, que espere coronación 0,25 y no −3,75.
- **5. Nadie tiene encargado llamar a `Refresh()`.** Ficha de la 088d3b, «Para la 088d3b»: el aviso está en la nota, pero en ningún criterio, y no dice de dónde sale la señal. No la he encontrado en sus cinco archivos: `TerrainToolFeed.TryTakeNext` ve cada publicación, pero no expone que el relieve haya cambiado, y sería un sexto archivo («parar y consultar»). Arreglo: añadirlo a CA-H088d3-2 («si una obra cambia el terreno con el plano y el cursor quietos, el alzado se vuelve a medir»), decir de dónde sale la señal y recontar los archivos.
- **6. La comprobación de la cota no comprueba nada.** `TerrainToolKeysTests.cs`, `Walling_TheHeightKeysRaise…`: con el plano vacío, `FillOptions.Level` es null antes y después, y `Raise` no hace nada sin cota. Si las teclas de Muro moviesen también el relleno, el test pasaría. Arreglo: un caso con un punto de relleno puesto, cambiar a Muro, pulsar la tecla y comprobar que ni la cota ni la altura cambian.
- **7. Falta el verde final de los arreglos.** Ficha de la 088d3a, «Evidencias»: el **Verde final** es de `8db4a8384`, anterior a los cambios de `WallProfile` y `WallSight`; de los arreglos solo consta el fallo inicial. Arreglo: anotar commit y resultado de la tanda posterior. El hash no hace falta: solo cambia `src/Presentation`.

### El resto de «Para la 088d3b»
`ShowResult`, las dos llamadas por fotograma, el `null` y el alzado vacío, `WallGround`, `ToolWall` y el aviso para la captura coinciden con el código. El enlace desde la ficha de la 088d3a es correcto.

### Filtro y proceso
`comprobar-historia.ps1 -Rama` y `git diff --check`: sin problemas. `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; las 17 de CARPETA son las mismas, en `src/Content`, que los arreglos no tocan. El commit de test (`49231853c`) va antes que el arreglo (`2fe15655b`), y el refactor va aparte. Árbol de la rama limpio. No he compilado ni pasado tests, por encargo: los huecos de 1 y 6 salen de leer el código.

## Hallazgos de la primera revisión (texto original; su estado, en la tabla)
1. **[MEDIO] La coronación única se prueba en una función que el juego no usa.** `WallProfile.cs:43` y `WallSight.cs:96`.
   - `WallProfile.Of` solo la llaman los tests. `WallSight` repite por su cuenta «primer trazo, su coronación, muestrear cada uno» con `CrownOf` y `Sample`, y ninguna ficha posterior pide `Of` (la 088d4b usa `Sample`).
   - Todos los trazos de `WallSightTests` empiezan sobre el mismo suelo (x = 2). Si `WallSight` calculase una coronación por trazo, no fallaría ningún test, y esa es la decisión del usuario que motiva la historia.
   - Arreglo: dejar un solo camino (que `WallSight` use `Of`, o quitar `Of`) y añadir en `WallSightTests` dos trazos con suelos de partida distintos y la misma coronación.
2. **[MEDIO] El tramo fantasma sale mezclado con lo ya colocado.** `WallSight.cs:13` y `:98-109`.
   - `WallSpan` no dice si es fantasma. Los requisitos visuales («Camino fantasma») piden distinguirlo de lo colocado. Mientras se calcula, los dos son `Unknown`; un fantasma demasiado alto sale igual que un paño rechazado. La 088d3b no podría distinguirlos sin volver a tocar esta clase.
   - Además, cada movimiento del cursor vuelve a muestrear y entregar el muro entero, y «Respuesta» pide que al mover el cursor solo se redibuje lo que cambia. `TrenchSight` lo resuelve con `TakeDrawing` y `TakeGhost` aparte.
   - Arreglo: entregar el fantasma aparte, con su propia comprobación de cambios, y un test de que mover el cursor no vuelve a dar los trazos colocados.
3. **[MENOR] Un muro rechazado por altura puede salir entero como construible.** `WallProfile.cs:81` y `WallSight.cs:128`.
   - La simulación levanta muro en toda celda que la línea **toca** (`Supercover`, cuadrado cerrado); el perfil mira solo la celda del centro de cada paño. Con la línea justo sobre un borde (x = 10 000 mm), la simulación mira las columnas 4 y 5, y el perfil solo la 5. Lo mismo si un extremo cae en el borde.
   - Si la que pasa del máximo es la 4, la respuesta es `wall_too_high`, ningún paño queda marcado y todos salen `Buildable`. Es raro con el ratón (coordenada exacta al milímetro), pero contradice D100. Deducido leyendo el código, sin confirmar ejecutando.
   - Arreglo: mirar también la celda vecina cuando el paño va por un borde o acaba en él; o, como mínimo, pintar todo el muro no construible si hay `wall_too_high` y ningún paño marcado. Con test.
4. **[MENOR] La cuarta `[PREGUNTA]` no tiene test.** `WallProfile.cs:87` y `:103`.
   - Ningún caso tiene el suelo de la celda bajo la coronación y el que se ve por encima en los dos extremos: se puede borrar `hidden` sin que falle nada. Tampoco se comprueba que el borde inferior se recorte a la coronación (`Math.Min`).
   - Arreglo: un caso de cada, y el de `hidden` con el paño demasiado alto, que sí debe salir.
5. **[MENOR] El alzado no se entera de que ha cambiado el suelo.** `WallSight.cs:44`.
   - `Take` solo mira versión, pendiente, cursor y respuesta. Con el plano evaluado y la herramienta abierta basta, porque llega otra respuesta. No llega con un solo punto colocado (no se evalúa) ni con otra herramienta abierta: si una obra cambia el terreno, el alzado queda con el suelo viejo hasta mover el cursor o cambiar el plano. La nota «Para la 088d3b» solo pide `ShowResult` «cuando cambie la respuesta».
   - Arreglo: un aviso propio de suelo cambiado (como `TrenchSight.Refresh`), con test y anotado en «Para la 088d3b».
6. **[MENOR] Los tests de teclas no cubren todo lo que no debe cambiar.** `TerrainToolKeysTests.cs:88`.
   - Con Muro se comprueba el ancho de la zanja, no su profundidad ni la cota del relleno (ahí `Fill` es null). Tampoco se prueba que excavando o rellenando, con `Wall` montado, la altura del muro no cambie. El código está bien: falta fijarlo.

## Lo que se pidió mirar
- **Suelo de la celda**: correcto. La coronación sale de la celda del primer punto más la altura, como `FaultOfFreeWall`; el paño desaparece con suelo ≥ coronación, como en `WallPlan.Plan`; la marca es `coronación − suelo > máximo`, como `Holds`, y `WallOptions` redondea el máximo igual. En el centro de la celda `HeightAt` no interpola, y el paso por `float` devuelve la unidad exacta hasta unos 800 m de cota. Única diferencia: qué celdas se miran (hallazgo 3).
- **Reserva por fotograma**: si nada cambia, `Take` compara valores y devuelve null; lo mide un test. Si el cursor se mueve, reserva (hallazgo 2).
- **Teclas**: `Apply` separa por subherramienta y `WallOptions` ignora el cambio si el plano es de otra. Las de ancho no hacen nada con Muro. Sin `WallOptions`, `Listens` es falso, así que hoy no cambia nada en el juego.
- **Material**: el índice sale de la misma lista que usa el evaluador, y un material inexistente ya lo rechaza la validación cruzada.

## Las cuatro [PREGUNTA] frente a la especificación
1. **Visibilidad como la zanja**: es la regla 7 tal cual (tenue y pendiente con otra herramienta, nada sin herramienta).
2. **`wall_too_high` con otro motivo, todo no construible**: compatible con la regla 23, que solo pide acotar la zona del exceso de altura.
3. **Fantasma sin clase salvo lo que pasa del máximo**: compatible con D100 y con «la misma marca que tendrá al hacer clic»; no pega motivos ni iconos. Efecto que conviene mirar en la captura de la 088d3b: tras el clic, ese paño pasa a sin clase hasta que llega la respuesta y luego vuelve a no construible.
4. **Sin paño donde el suelo llega a la coronación**: la parte de la celda es D101. La del suelo que se ve es un añadido razonable, porque ahí no se vería muro; falta su test (hallazgo 4).

## Filtro, proceso y deuda
- `comprobar-premisas.ps1`, `comprobar-historia.ps1 -Rama` y `git diff --check`: sin hallazgos. Test antes que implementación (`08ecfb2c5`, `8db4a8384`), con fallo por aserción. 4 archivos de producción, árbol limpio.
- Sin compilar ni pasar tests, por encargo: las cifras de pruebas son las de la ficha.
- `comprobar-deuda.ps1 -Rama`: ninguna EXACTA; 17 de CARPETA en `src/Content`, de validadores y enlaces que la rama no toca. No queda deuda apuntada aparte de los hallazgos.
- Para la principal: la fila de la 088d3a en la épica sigue en «Lista».
