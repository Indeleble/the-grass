# Historia 098: La zanja sin confirmar y su fantasma se dibujan sobre la línea trazada, con bordes rectos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Presentación (con una función pura de geometría en Simulation)
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743)

## Decisión tomada (usuario, 2026-12-24)
Lo que menos le gusta de las capturas `production/informes/capturas/2026-12-24-088c-*` es que las diagonales salen en escalera, sin líneas rectas. Ya estaba decidido (D37, `production/informes/decisiones-2026-12-12.md`: la rejilla nunca se ve) y nunca llegó a una historia. El plano de terreno sin confirmar y el fantasma se dibujan sobre la línea trazada, con su ancho y bordes rectos, no casilla a casilla. El terreno ya excavado queda fuera: lo trata un prototipo aparte (pendiente del visto bueno del usuario).

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), «Requisitos visuales y sonoros»: «La rejilla nunca se ve» (D37), «Plano sobre el terreno» (transparencia constante, un borde), «Validez sin depender del color» (regla 3) y regla 18 (el fantasma se prolonga hasta el cursor).
**Pruebas**: CA-97 (captura).
**Requisitos**: TR-trazado-007 (dibujo del plano), TR-trazado-008 (lógica de presentación probada sin Godot).
**ADR**: ADR-0016 (aprobado), D4 y D5 (la banda de un trazo); ADR-0017 (aprobado), D9.
**Ensamblados**: Simulation (geometría pura) y Presentation · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código, `9c472de5`)
- `TrenchMarks.Build` y `TrenchMarks.Ghost` (`src/Presentation/Tools/TrenchMarks.cs:47-80`) piden `StrokeBand.Cells` y dibujan el contorno de la unión de celdas (`CellOutline.Rings`): de ahí la escalera. La 088c lo fijó así a propósito (criterio «la zanja se ve como las celdas que se van a excavar», H1 de la previa r684); esta historia lo sustituye.
- `StrokeBand.Polygons` (`src/Simulation/Geometry/StrokeBand.cs:18-32`) ya da la banda exacta: un rectángulo por cuerda y un triángulo que cierra el lado exterior de cada quiebro. Es la banda de la que el evaluador saca las celdas (`StrokeBand.Cells` → `PathFootprint.Cells`: celdas con el centro dentro, más las que cruza el eje). Los rectángulos de dos cuerdas seguidas se solapan por el lado interior del quiebro, así que no sirven tal cual como piezas.
- El evaluador da una parte por trazo, en su orden (`TerraformingPlanEvaluator.cs:66-69`), y `TrenchMarks.ClassAndTexts` le pone su clase a todas las piezas del trazo.

## Qué pasa con cada cosa (decidido aquí)
- **Estados por parte.** No cambian: una parte por trazo; la banda entera del trazo lleva el color y la trama de su clase (construible, con aviso, no construible, sin respuesta), y su marca de texto sigue en el mismo sitio. El aviso «tramo sin excavar (N m²)» sigue igual, con la superficie real de las celdas.
- **Lo que la simulación excava de verdad.** No cambia nada: `StrokeBand.Cells`, el comando, la huella y el hash son los de hoy. La banda dibujada es la forma pedida (ancho exacto); lo que se cava son las celdas de 2 m cuyo centro cae dentro de esa banda o que cruza el eje. En una diagonal el corte real seguirá en escalera y puede ser una fila más ancho o más estrecho que la banda según el desfase. Los costes del panel son los del corte real. `[PREGUNTA: aplicada la recomendada: se acepta esa diferencia entre el plano y el resultado hasta que el prototipo del terreno excavado diga cómo se ve lo cavado; es la segunda excepción a «lo dibujado es lo validado» y, si el usuario la acepta, se propone anotarla en la especificación]`.
- **Lo confirmado y lo excavado.** Fuera: el terreno excavado (prototipo aparte) y las marcas de obra de terreno (no existen aún).

## Criterios de aceptación
- [ ] CA-H098-1 (`StrokeBandTests`): `StrokeBand.Outline(eje, ancho)` da, para un trazo recto en diagonal de (0, 0) a (20 m, 14 m) y ancho 2 m, un solo anillo de 4 vértices, antihorario, cada uno a 1 m del eje en perpendicular (± 1 mm). Test antes que el cambio (firma que compile primero y devuelva vacío; aserción que falla: el anillo tiene 4 vértices).
- [ ] CA-H098-2: con un quiebro, un solo anillo simple: en el lado exterior, las dos esquinas de los rectángulos (el mismo triángulo de cierre que `Polygons`); en el lado interior, un único vértice donde se cortan los dos bordes. Su área es la de la unión de `Polygons` (± 1 mm por vértice) y contiene todos sus vértices: lo dibujado es la banda de la que salen las celdas. Cuerdas en línea no añaden vértices; cuerdas de longitud cero se saltan.
- [ ] CA-H098-3: si el vértice interior no cabe (un tramo más corto que lo que pide el quiebro, o un quiebro de casi 180°), `Outline` no devuelve un anillo que se cruza: da varios anillos simples (por tramo, como `Polygons`). Cada anillo devuelto lo cubre entero `EarCutting.Of` (ninguno incompleto).
- [ ] CA-H098-4 (`TrenchMarksTests`): un trazo da una pieza por anillo, con la clase de su parte; dos trazos con partes Construible y No construible dan piezas de esas dos clases; sin respuesta, clase desconocida y «calculando». Las marcas (una por trazo, sus textos y sus puntos) no cambian.
- [ ] CA-H098-5 (la rejilla no interviene): desplazar el trazo (700 mm, 300 mm) desplaza todos los vértices de las piezas exactamente lo mismo; ningún test exige vértices en múltiplos de la celda. Cambian los tests de `TrenchMarksTests` que hoy fijan el contorno de celdas.
- [ ] CA-H098-6: el fantasma es el anillo del tramo del último punto al cursor, con el ancho del plano y clase desconocida; ninguno sin trazo en curso ni con el cursor sobre el último punto. `[PREGUNTA: aplicada la recomendada: el fantasma no recorta el final del plano; en el interior del quiebro se solapan una cuña hasta el clic (historia 101)]`
- [ ] CA-H098-7: el mismo conjunto mientras no cambian plano ni respuesta (el test de hoy, en verde).
- [ ] `CellOutline` y lo que quede sin uso se retiran en un commit `refactor(...)` aparte (si la 089b ya lo usa para el área, se avisa en el informe: el área también debe seguir el polígono dibujado).
- [ ] Captura (la revisa el usuario): la misma escena de `2026-12-24-088c-1-antes-de-confirmar.png` (vertical, diagonal y quiebro, con fantasma), más un trazo no construible. Qué debe mirar: bordes rectos en la diagonal, ancho constante, un solo borde, trama por clase, ninguna casilla.

## Archivos
Producción: 2 (≤ 5).
- src/Simulation/Geometry/StrokeBand.cs (`Outline`: pura, junto a `Polygons` para compartir las esquinas exactas; no la usa ningún proceso)
- src/Presentation/Tools/TrenchMarks.cs (piezas desde `Outline`; sin `CellOutline`)
Tests: `tests/Simulation.Tests/Geometry/StrokeBandTests.cs`, `tests/Presentation.Tests/Tools/TrenchMarksTests.cs` (y `TrenchSightTests.cs` si alguno fija vértices).

## Fuera de alcance
- Donde dos trazos se cruzan, o uno pasa sobre sí mismo, las piezas se solapan y se ven más oscuras (hoy una celda compartida se dibuja una vez): historia 101.
- El terreno ya excavado y su borde: prototipo aparte, pendiente del usuario.
- El plano de área (089b) y el muro (088d): quien los añada dibuja también la forma trazada (el polígono o la banda), nunca celdas.

## Dependencias
Depende de: 088c (integrada). No depende de 094-097.
En serie (mismo archivo `TrenchMarks.cs`) con 089b y 099 (y con la 100b si su fantasma lo pide): va **antes** de ellas (la 089b parte ya de piezas sin celdas; la 099 solo cambia de dónde sale el ancho). No toca `TrenchSight.cs`, `TerrainPlanController.cs` ni `TerrainToolNode.cs`: puede ir en paralelo con 094-097, 088e, 088e2, 088d y 092.
Desbloquea: 101.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: `Outline` es una función pura que solo usa la presentación; las celdas, el comando y la huella no cambian. Basta el punto del día 1 12:00.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: función pura sin uso en procesos.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
