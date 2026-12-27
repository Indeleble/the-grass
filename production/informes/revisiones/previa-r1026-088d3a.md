# Revisión previa a integrar: r1026-088d3a (herramientas-de-trazado 088d3a, el perfil de la presa y sus teclas)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1027-previa-r1026 (solo lectura, Opus) · **Diff**: `main...sesion/r1026-088d3a` hasta `c573b58c1`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 0

La cuenta de alturas coincide con la de la simulación y las teclas están bien separadas. Falta probar la coronación única en el código que usará el juego, separar el tramo fantasma y cerrar cuatro menores. Todo cabe en los archivos de la historia. Rutas en `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/`.

## Hallazgos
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
