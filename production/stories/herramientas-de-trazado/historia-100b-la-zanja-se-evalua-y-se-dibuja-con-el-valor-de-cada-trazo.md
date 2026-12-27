# Historia 100b: La zanja se evalúa, se envía y se dibuja con el ancho y la profundidad de cada trazo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica (con captura)
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743; sale de partir la 100, que al recontar tocaba 6 archivos)

## Decisión tomada (usuario, 2026-12-24)
«Solo lo nuevo»: cambiar el ancho o la profundidad a mitad de una zanja no toca lo ya dibujado (regla 6). Parte 3 de 3: el plano ya admite un valor por trazo (099) y la herramienta ya los guarda y corta el trazo (100); aquí se usan.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 8 («Plano que vuelve»), 18 y 19.
**Requisitos**: TR-trazado-003, TR-trazado-008.
**ADR**: ADR-0016 (aprobado), D2, D7 y D8.
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `TerrainPlanController.Assemble` (`TerrainPlanController.cs:150-157`) y `TrenchSight.PlanOf` (`TrenchSight.cs:114-116`) dan el ancho y la profundidad de `TrenchOptions` a todos los trazos; `ChunksOf` (`:215-236`) calcula el alcance con el ancho actual.
- `TerrainConfirmation` guarda los `PlanStroke` de cada orden en cola (`_queued`) y `Plan.Return` los devuelve: hoy vuelven con los valores actuales (`[PREGUNTA]` de la 088b, línea 77).
- El fantasma (`TrenchSight.cs:95-105`) es el tramo del último punto del trazo en curso al cursor.
- El evaluador fija el fondo de cada trazo en el terreno de su primer punto menos su profundidad, y donde dos trazos comparten celda queda el más bajo (`TerraformingPlanEvaluator.cs:194-225`). La banda de un trazo es un rectángulo por cuerda y un triángulo que cierra el exterior de cada quiebro **dentro del trazo** (`StrokeBand.Polygons`); sus celdas son las de centro dentro más las que cruza el eje.

## Qué pasa en la unión de dos trazos cortados (decidido aquí)
- **Fondo (regla 19).** El trazo nuevo es un trazo como cualquier otro: su fondo es el terreno de su primer punto (el punto de unión) menos su profundidad. En llano, cambiar solo el ancho no mueve el fondo. En ladera sí: el fondo se vuelve a medir desde el terreno de la unión, así que hay un escalón aunque la profundidad no haya cambiado. `[PREGUNTA: aplicada la recomendada: regla 19 tal cual, y es lo mismo que obtiene el jugador si termina el trazo y empieza otro en ese punto. Alternativa: que el trazo nuevo continúe el fondo del anterior más la diferencia de profundidad; pide una cota de referencia en `TerraformingStroke` (simulación) y cambiar el texto de la regla 19]`
- **Solape de bandas.** Las dos bandas acaban y empiezan rectas en el punto de unión. Las celdas que comparten se excavan una sola vez, al fondo más bajo (099, CA-H099-3). Si la unión es un quiebro, la cuña exterior entre los dos trazos no se cierra (el triángulo de cierre solo existe dentro de un trazo); la zanja sigue continua porque las celdas que cruza el eje siempre entran. `[PREGUNTA: aplicada la recomendada: sin cierre entre trazos, como hoy entre dos trazos que el jugador empieza en el mismo punto. Alternativa: cierre exterior entre trazos que comparten extremo, en `StrokeBand` (simulación), historia aparte]`
- **Partes y marcas.** Cada trazo es una parte de la evaluación, con su clase, su texto y su «tramo sin excavar»: una zanja cortada lleva dos marcas.
- **Dibujo.** Las dos piezas se solapan junto a la unión y, hasta la 101, esa zona se ve más oscura.

## Criterios de aceptación
- [x] CA-H100b-1 (`TerrainPlanControllerTests`): `Assemble` da a cada trazo, terminado o en curso, su `Size`; un trazo en curso de un solo punto no entra (como hoy). Tras P1, P2 con 2 m, ensanchar a 4 m y P3, el plano lleva (P1, P2) con 2 m y (P2, P3) con 4 m. Test antes que el cambio (aserción que falla: el primer trazo lleva 2 m y no 4 m). — Test: `AStrokeWidenedHalfway_KeepsItsWidthUpToTheJunction`.
- [x] CA-H100b-2 (lo ya puesto no cambia): con (P1, P2) en curso a 2 m y 1 m de hondo, ensanchar y ahondar sin poner otro punto: `Assemble` sigue dando ese trazo con 2 m y 1 m, y la versión del plano cambia (se vuelve a preguntar, como hoy). — Test: `ChangingAnOptionWithoutANewPoint_LeavesTheStrokeInProgressAsItWas`.
- [x] CA-H100b-3 (regla 19, en llano, con el evaluador real): terreno a cota g; (P1, P2) con 2 m de ancho y 1 m de hondo, ahondar a 2 m, P3 en línea. La consulta y el comando confirmado llevan: las celdas solo del primer trazo a g − 1 m, las solo del segundo a g − 2 m y las que comparten junto a P2 a g − 2 m; cada celda una sola vez. — Test: `ADeeperStretch_DigsTheSharedCellsAtTheLowerBottom_EachOnce`.
- [x] CA-H100b-4 (regla 19, en ladera): terreno de 10 m en P1 y 8 m en P2, bajando; 1 m de hondo; ensanchar en P2 y seguir a P3. El primer trazo tiene el fondo a 9 m y el segundo a 7 m (terreno de P2 menos 1 m), aunque la profundidad no cambió. Fija la `[PREGUNTA]` aplicada de arriba. — Test: `WideningOnASlope_MeasuresTheBottomFromTheGroundOfTheJunction`.
- [x] CA-H100b-5 (quiebro en la unión): (P1, P2) hacia el este con 2 m y (P2, P3) hacia el norte con 6 m: la celda de P2 está en el comando, toda celda que cruza cualquiera de los dos ejes también, y ninguna celda está dos veces. El test no exige las celdas de la cuña exterior. — Test: `ACornerAtTheJunction_DigsBothAxes_AndNoCellTwice`.
- [x] CA-H100b-6 (regla 8): un plano rechazado o retirado vuelve con el ancho y la profundidad con que se envió cada trazo, aunque la opción haya cambiado mientras estaba en cola; el plano que se vuelve a montar da la misma evaluación que el enviado. Cierra la `[PREGUNTA]` de la 088b, línea 77; cambia el test que hoy fije lo contrario. — Test: `APlanRejected_ComesBackWithTheSizeOfEachStroke`.
- [x] CA-H100b-7 (región): la región declarada cubre la banda del trazo más ancho del plano y la del valor vigente (el fantasma), no solo la del ancho actual: un plano con un trazo de 6 m y la opción en 2 m declara los trozos del de 6 m. — Test: `TheDeclaredRegion_HoldsAStrokeWiderThanTheOption`.
- [x] CA-H100b-8 (`TrenchSightTests`): las piezas usan el ancho de cada trazo; el fantasma, el valor **vigente** desde el último punto del trazo en curso (lo que se va a dibujar), también cuando el trazo en curso tiene otro. Con un trazo en curso de un solo punto, el fantasma usa el vigente. Cambiar una opción no cambia ninguna pieza de los trazos ya puestos. — Test: `TrenchSightTests: EachStroke_IsDrawnWithItsOwnWidth_…, TheGhost_HasTheWidthOfTheOption`.
- [x] CA-H100b-9: tras ensanchar a mitad de zanja y poner un punto, la respuesta tiene dos partes y el dibujo dos marcas, una por trazo, cada una con su clase. — Test: `AStrokeCutByTheOption_IsAnsweredInTwoParts, AStrokeCutByTheOption_HasAMarkOfItsOwnClassForEachPart`.
- [ ] Captura (la revisa el usuario): una zanja ensanchada a mitad (2 m → 4 m) en un quiebro, con el fantasma, y otra ahondada a mitad en ladera. Qué debe mirar: lo ya puesto no cambia al ensanchar; el fantasma sale con el ancho nuevo; la unión (solape y cuña exterior). Sin ventana no se cierra: queda anotado con «qué debe mirar».

## Archivos
Producción: 3 (≤ 5); el tercero, `TrenchOptions.cs`, para no repetir en dos sitios «el tamaño del trazo o el vigente».
- src/Presentation/Tools/TerrainPlanController.cs (`Assemble`, `Strokes` y `ChunksOf`)
- src/Presentation/Tools/TrenchSight.cs (`PlanOf` y el fantasma)
- src/Presentation/Tools/TrenchOptions.cs (`StrokeOf`)
Si el fantasma pidiera tocar `TrenchMarks.cs`, serían 3: se puede; más allá, parar y consultar.
Tests: `TerrainPlanControllerTests.cs`, `TerrainPlanControllerHarness.cs`, `TrenchSightTests.cs`.

## Fuera de alcance
- El tono más oscuro donde se solapan las piezas: 101.
- Continuar el fondo del trazo anterior y cerrar la cuña exterior entre trazos: las dos alternativas de arriba, si el usuario las elige.
- La etiqueta del cursor y el panel: siguen mostrando el valor vigente, que es el de lo que se va a dibujar.

## Dependencias
Depende de: **099** y **100**. En serie con 096, 088e y 092 (`TerrainPlanController.cs`) y con 096 (`TrenchSight.cs`). Recomendado: tras 096 y 088e. No toca `TerrainToolNode.cs` (compatible con 097 y 088e2).

Repaso r788 contra `af97825f` (leído, sin ejecutar): `TerrainPlanController.cs` lo reclama `r774-herramientas-105-104`, sin integrar, y esa rama reescribe `ChunksOf` (cajas por segmento, `ChunkBoxes.AddAlong` con `_capture.ReachBeyondMargin`): CA-H100b-7 se implementa sobre esa forma.

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación; el comando sigue llevando celdas.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio y captura.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~TerrainPlanControllerTests|FullyQualifiedName~TrenchSightTests"`: 7 fallan, 35 pasan, todos por aserción.
- `AStrokeWidenedHalfway_KeepsItsWidthUpToTheJunction`: Expected `[20]`, Actual `[19, 20, 21]` (el primer trazo lleva el ancho nuevo).
- `ChangingAnOptionWithoutANewPoint_LeavesTheStrokeInProgressAsItWas`: igual.
- `ADeeperStretch_DigsTheSharedCellsAtTheLowerBottom_EachOnce`: Expected 990000, Actual 980000.
- `WideningOnASlope_…`: la fila 19 entra en el primer trazo con el ancho nuevo.
- `APlanRejected_ComesBackWithTheSizeOfEachStroke`: el área reenviada lleva otro fondo (982500 frente a 980000).
- `TheDeclaredRegion_HoldsAStrokeWiderThanTheOption`: no contiene el trozo 9.
- `TrenchSightTests.EachStroke_IsDrawnWithItsOwnWidth_AlsoAfterTheOptionChanges`: Expected 1000, Actual 2000.
- CA-H100b-8 (fantasma) y CA-H100b-9 ya pasaban: quedan como caracterización.
**Verde final** (lo rellena /dev-story): sobre el `feat(herramientas-100b)`: `dotnet build TheGrass.sln` sin avisos, `dotnet format --verify-no-changes` limpio, rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"` 2884 + 10703 pasan (1 omitida), 0 fallan; lentas de `Tools` en Release 4/4. Sin cambios de simulación ni de `data/`: ni hash ni soak.
- Cambiado un test que fijaba lo contrario: `AfterConfirmingAndAfterDiscarding_TheNextTrenchKeepsTheOptions` cambiaba las opciones con el trazo ya cerrado y esperaba que las tomara; ahora las cambia antes de dibujar (sigue probando la regla 9).

**Capturas** (juego con el MCP en modo attach, 1280x720, semilla 1), en `production/informes/evidencias/herramientas-de-trazado-100b/`; las revisa el usuario:
- `01-ensanchada-2-a-4-en-quiebro-con-fantasma.png`: primer tramo 2 m, segundo 4 m tras el quiebro, fantasma a 4 m. Qué mirar: lo ya puesto no cambia; la unión (solape y cuña exterior), muy pequeña a esta distancia.
- `02-ahondada-a-mitad-en-ladera.png`: 1,00 m y después 2,00 m bajando a la orilla, con el fantasma. Qué mirar: lo ya puesto no cambia; la profundidad solo se lee en la etiqueta del cursor y en los costes, el dibujo no la muestra.
- Jugado además: confirmar la zanja de dos valores la deja «En cola: 1». La zanja en cola no se ve en el mundo: historia 117, ya `Lista`.

## Revisión de código
Autorrevisión de la sesión sobre el `feat(herramientas-100b)` (no sustituye a la independiente antes de integrar). Sin defectos encontrados: solo Presentation, sin Godot ni números de diseño, test antes que el cambio, 3 archivos de producción. El tamaño de cada trazo se decide en un solo sitio (`TrenchOptions.StrokeOf`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

**Captura aceptada por el usuario el 2026-12-27** (`01-ensanchada-2-a-4-en-quiebro-con-fantasma`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
