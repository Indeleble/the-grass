# Historia 143: Al borrar una rama, los dos tramos que quedan se unen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Implementada (137 integrada el 2026-12-27; `qa-tester` del 2026-12-26) · **Rama**: sesion/r903-143 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, H10, N3 y N4: `DeleteSegmentHandler` no lo hace
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 («Si al borrar una rama un nodo queda con dos ramas…»); `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2, 4 y 11 · **ADR**: ADR-0003, ADR-0016 (aprobados)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Diseño
Después de eliminar **todos** los tramos del comando se miran, por id ascendente, los nodos donde acababan. El tramo unido no es obra: es la misma calzada con otra fila. Se consigue con lo que la red ya tiene, en este orden: `AddSection`, `Replace` de los dos viejos, y el nuevo a `UnderConstruction` y después a `Built` (de `ConfirmedNotStarted` no se pasa directo a `Built`), que los deja `Replaced`. La unión va **antes** de rehacer los vecinos (`LayNeighbours`), para que sus órdenes se calculen con la red ya unida. «El nodo desaparece» quiere decir que se queda sin tramos vivos, como tras cualquier borrado.

## Criterios de aceptación
- [x] CA-H143-1 (caso principal): [`TheBranchOfAT_Goes_…`, `TheNodeOfAClick_IsMergedToo`] un camino recto construido A-B, una T en su mitad (que lo parte en A-N y N-B) y se borra el ramal: queda un solo tramo vivo A-B, `Built`, con el tipo y el ancho de antes y el eje de A-N seguido del de N-B, y N sin tramos vivos. El unido tiene `HasStarted`, no `IsCut` y no tiene orden de obra; los dos viejos quedan `Replaced`. Lo mismo si el ramal estaba sin terminar, y con un camino dibujado con un clic en N.
- [x] CA-H143-2: [`SectionsDrawnTheOtherWayRound_…`, `ThePointOfTheNode_…`, `ATeeOnACurveOfTheMinimumRadius_…`; terreno y órdenes en `TheBranchOfAT_…`] el unido lleva los puntos y primitivas de los dos, con N una sola vez, sin recalcular (excepción: unidos como partes de un mismo arco (CA-4) y con N a media cuerda, es decir a 1 mm como mucho de la recta entre sus dos vértices vecinos, N no se pone: vuelve la cuerda original del arco). Va en el sentido del tramo del camino de id menor (mismo camino: del tramo de id menor); el otro se invierte si hace falta, con la flecha cambiada de signo. La unión no crea ni cancela órdenes (las de los vecinos son las que rehace el borrado) y el terreno no cambia. Tests: N final de los dos y N inicio de los dos, con un arco lejos de N.
- [x] CA-H143-3 (cuándo se une): [`TwoSectionsThatAreNotAlike_…`, `TwoTypes_…`, `AnotherSectionBetweenTheSameEnds_…`] N tiene exactamente dos tramos vivos, los dos `Built`, ninguno pasarela, con el mismo tipo, ancho y modo en alzado, y sus otros extremos son nodos distintos. Si algo no se cumple, el nodo se queda. Un test por condición, incluidos: uno `Built` y otro `Cut`; uno `Built` y otro `BeingReplaced`; uno sin terminar; un tramo que empieza y acaba en N; los dos con el mismo otro extremo. Otro tramo directo entre A y B no impide la unión ni cambia.
- [x] CA-H143-4 (curvas y esquinas), en este orden: [`NodeMergeTests.Curves.cs`]
  1. **Nodo del trazado:** si en N acaba una primitiva de arco (flecha ≠ 0) del `Stroke` de alguno de los dos tramos, el nodo se queda. Lo puso el trazado (regla 11 de la herramienta: inicio o fin de curva, clic entre dos arcos o nodo único de una curva corta); un corte en mitad de un arco deja cuerdas rectas a los dos lados (`SplitSectionHandler.PartOf`, `BuildRoadHandler.StrokeOf`).
  2. Si no, cada lado se lee desde N con `AxisBranch.Of` (con los `StopsOf` de su trazo), no con la flecha de la primitiva. Si las dos ramas son rectas, se unen con giro suave (`StraightStroke.IsGentleTurn`) y se queda si hacen esquina. Si algún lado tiene solo dos vértices (puede ser una cuerda de una curva ya cortada), unirlas como rectas exige además que N esté a 10 mm como mucho (`ArcSampling.ToleranceMm`) de la recta entre los otros dos extremos; si no, el nodo se queda.
  3. Si alguna es arco, se unen solo si son **partes del mismo arco**: existe un arco por los vértices de los dos ejes, en orden, con N y los dos extremos a 10 mm como mucho (`ArcSampling.ToleranceMm`) y los demás vértices a 3 mm (`AxisBranch.RoundingMm`). No basta comparar las dos ramas: `AxisBranch.Of` lee como recta un trozo de una sola cuerda (dos vértices).

  Tests: T en un recto; T en una curva de radio mínimo cortada en un vértice y a media cuerda (se unen); T en una curva de unos 50 m de radio a una cuerda de su final (se unen, aunque ese lado se lea recta); nodo único de una curva corta con un ramal (se queda); nodo entre recto y curva, con la curva entera y con una curva de unos 100 m de radio ya cortada antes por otra T a una cuerda de N (se queda en los dos, y la curva se sigue borrando sola); dos arcos tangentes distintos, en S y de radios distintos, enteros y ya cortados antes por otras T a una cuerda de N a cada lado (se quedan los cuatro casos); dos ramas a 90° (se queda).
- [x] CA-H143-5 (rasante fija): [`TeesOnASteepRamp_…`, `TheHeightOfTheNode_…`] se une solo si la cota de N es la de la rampa única entre los otros dos extremos, con 1 mm como mucho (valor técnico, con comentario: las longitudes se redondean a 1 mm); si no, el nodo se queda. En «seguir el terreno» la cota de N no se mira. Tests: T en una rampa a la pendiente máxima del tipo, en diagonal (se une); dos T seguidas en ella (queda un tramo); N a 2 mm de la rampa (se queda).
- [x] CA-H143-6 (dos caminos): [`SectionsOfTwoRoads_…`] si los dos tramos son de caminos distintos, el unido es del camino de id menor y los demás tramos de cada uno no cambian. Su modo en planta es el del primer tramo en el sentido del unido.
- [x] CA-H143-7 (varios a la vez): [`TwoTeesOfAStraight_…`; límite en Preguntas abiertas] borrar en un comando los ramales de dos T del mismo recto deja un solo tramo. En dos comandos, en los dos órdenes, coinciden eje, sentido, camino, modo en planta y nodos extremos (los ids pueden diferir). Test con tres tramos de modos en planta distintos.
- [x] CA-H143-8: [`TheBranchOfAT_…`, `TheNewWorksOfAMove_…`, `AMerge_RepeatedOrSavedAndLoaded_…`] vale para `delete_segments`, `delete_segment` y `dismantle`; desmantelar un camino que era el ramal de otro une los tramos de ese otro. Borrar solo la obra nueva de un reemplazo no une nada: el viejo vuelve y sus nodos no se miran. Mismo hash en dos ejecuciones y tras guardar y cargar.
- [x] CA-H143-9: [`TheBranchOfAT_…(Cancel)`, `TheNewWorksOfAMove_…(Cancel)`] `roads.cancel` de un ramal sin terminar une igual que borrarlo, con la misma excepción de CA-8: los tramos cancelados que devuelven el viejo de un reemplazo no hacen mirar sus nodos. Test: X-A y A-B construidos, mover B y cancelar; quedan X-A y A-B separados en A.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 no exceptúa las curvas. El nodo entre una recta y una curva se queda porque está para poder borrar solo la curva (regla 11); si se uniera, borrar la curva se llevaría el recto.
- `[PREGUNTA: aplicada la recomendada]` Una T borrada en mitad de una curva la vuelve a unir, caiga el corte en un vértice, a media cuerda o a una cuerda del final.
- `[PREGUNTA: aplicada la recomendada]` El nodo único de una curva corta se queda al quitarle un ramal: la regla 11 de la herramienta lo pone haya ramal o no.
- `[PREGUNTA: aplicada la recomendada]` Dos arcos distintos (en S o de radios distintos) no se unen: la regla 11 pone ahí un nodo para borrar sola cada curva. Son el mismo arco solo con las tolerancias de CA-4.
- `[PREGUNTA: aplicada la recomendada]` Un lado de dos vértices no se distingue de una cuerda: con él, dos rectas solo se unen si N está alineado (CA-4, paso 2), aunque el giro sea suave. Se prefiere dejar un nodo de más a que una curva deje de poder borrarse sola.
- `[PREGUNTA: aplicada la recomendada]` Tampoco exceptúa las esquinas. Unidas quedarían como un quiebro dentro de un tramo, más cerrado que el radio mínimo (caminos, regla 2) y estrechado al dibujarse (`StripRings.Beside`).
- `[PREGUNTA: aplicada la recomendada]` Cancelar un ramal une como borrarlo (CA-9), para que las dos acciones dejen la misma red.
- `[PREGUNTA: aplicada la recomendada]` Con la obra de alguno sin terminar el nodo se queda (una orden de obra no se funde con otra, D78), también cuando la obra termine después.
- `[PREGUNTA: aplicada la recomendada]` Dos caminos distintos: se unen en el de id menor. Dos pasarelas o dos alzados distintos: no se unen.
- `[PREGUNTA: aplicada la recomendada]` CA-7 no se puede cumplir siempre en dos comandos. El tramo unido estrena id y guarda un solo modo en planta, así que si los dos tramos de los extremos van en sentidos contrarios (dos trazos del mismo plano, o caminos dibujados uno hacia el otro), el modo o el sentido pueden depender de qué ramal se borró antes; el eje y los nodos no. Se dejan las reglas de CA-2 y CA-6 por parejas: el resultado es determinista.
- `[PREGUNTA: aplicada la recomendada]` Dos arcos en S de radio parecido, cortados los dos a una cuerda de N, dejan N a menos de 10 mm de la recta entre sus vecinos y se unen por el paso 2 de CA-4: con dos cuerdas no se distinguen de un recto. El test de la S usa radios de 55 m y 1 km, que sí se distinguen.
- `[PREGUNTA: aplicada la recomendada]` En CA-4, paso 2, «los otros dos extremos» son los de las dos ramas leídas desde N, no los de los tramos: con los de los tramos, una curva lejos de N impediría unir un recto (CA-2).
- `[PREGUNTA: aplicada la recomendada]` Los cortes de un recto en diagonal se redondean a 1 mm y `AxisBranch.Of` los lee como un arco casi plano. Si todos los vértices están a 3 mm de la recta (`AxisBranch.RoundingMm`), la rama se trata como recta y se exige que N esté a 10 mm; si no, dos T borradas en distinto orden dejarían ejes distintos (CA-7).
- `[PREGUNTA: aplicada la recomendada]` Los nodos de un comando se repasan mientras alguno se una: el primero puede necesitar los vértices que le da la unión del segundo.

## Archivos (5)
`src/Simulation/Roads/NodeMerge.cs` (nuevo), `DeleteSegmentsHandler.cs`, `EditRoadHandlers.cs`, `CancelRoadHandler.cs`, `AxisBranch.cs` (`RoundingMm` pasa a ser visible en el ensamblado).
Tests: `tests/Simulation.Tests/Roads/NodeMergeTests.cs`, `NodeMergeTests.Curves.cs`, `NodeMergeGame.cs` (nuevos); `CurveNodeBesideACrossingTests.LooseEnds.cs` (borraba un tramo que ahora se une con otro: borra los que quedan).

## Deuda
TD-465 (EXACTA por `EditRoadHandlers.cs`: filas muertas al editar): cada unión añade dos tramos y un nodo muertos. No se paga aquí; la paga `production/stories/caminos/historia-035-purgar-filas-muertas.md`.

## Fuera de alcance
Unir al borrar un punto de dos tramos (138).

## Dependencias
137 y 146 (hecha; el tramo unido no lleva orden: sin la 146 terraformación dejaría de verlo). La 142 no se cierra sin esta.

## Rendimiento
Sin impacto esperado: solo mira los nodos tocados por un comando del jugador.

## Evidencias
**Fallo inicial** (2026-12-27): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~NodeMergeTests"`: 46 fallan y 26 pasan. Los 46 son los de «se unen», por aserción: `Assert.Single() Failure: The collection contained 2 items` (CA-1, 2, 4, 5, 6 y 8), `The collection contained 3 items` (CA-7 y las dos T de CA-4 y CA-5), `Assert.Equal() Failure · Expected: 1 · Actual: 2` (CA-3, 4 y 5). Los 26 que ya pasan son los de «el nodo se queda» (CA-3, 4, 5, 8 y 9): sin unión no pueden fallar, y guardan la implementación.
**Verde final** (2026-12-27, sobre `46caf8f7f`; después solo se quitaron tres `using` de los tests, con los suyos en verde):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation 10.610 pasan (6 omitidos), Presentation 2.619 pasan, 0 fallan. Build sin warnings; `dotnet format --verify-no-changes` sin cambios.
- Lentas en Release de `Roads`, `Session` y `SimCli`: 86 pasan, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base (SimCli no envía estos comandos).
- Deuda: EXACTA, TD-465, con destino en caminos 035 (ver «Deuda»). De las de CARPETA, ningún disparador cumplido por esta historia.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Archivos: los cinco de producción y los de test
1. Arreglado (`46caf8f7f`): `SectionRemoval` guardaba el puerto de escritura de encargos, que solo pueden tener los manejadores (`CommandRulesTests`); ahora se lo pasan en la llamada.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
