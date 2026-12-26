# Historia 138: Borrar un nodo de dos ramas une sus vecinos

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (falta historia previa y `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: regla 15, «borrar un nodo: si tiene dos ramas, sus vecinos se unen con un tramo»; previa r865, N1 y N4
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 · **ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Diseño
`DeleteSegmentsCommand` (137) lleva además la lista de **nodos que se unen** (versión 2 del comando; la 1 se lee con esa lista vacía). Va en el mismo comando para que el resultado dependa del conjunto y no del orden. El tramo recto sigue otro trazado que los viejos, así que es obra nueva: se trata como en `MoveNodeHandler.Retire`.

## Criterios de aceptación
- [ ] CA-H138-1: con un nodo N entre P y Q y sus dos tramos `Built`, del mismo tipo y ancho, nace un tramo recto P-Q de ese tipo y ancho, `ConfirmedNotStarted` y con su orden de obra; los dos viejos quedan `BeingReplaced` por él y se siguen recorriendo. Al terminar la obra pasan a `Replaced`; si se cancela, vuelven a `Built`.
- [ ] CA-H138-2: el tramo nuevo es del camino de los viejos; si son de varios, del de id menor **entre los dos tramos extremos de la serie** (los que llegan a P y a Q), nunca del de uno del medio. Los demás tramos de cada camino no cambian de camino. La simulación reconoce una obra de reemplazo porque comparte camino y un extremo con un tramo viejo (`RoadPlanEvaluator.IsReplacing`). Test: P-N1-N2-Q de tres caminos, con el de id menor en el medio; una T sobre el recto P-Q pendiente se rechaza con `unfinished_road` y la red no cambia.
- [ ] CA-H138-3: si el tramo nuevo no se puede construir (pendiente, solape), se rechaza el comando entero con `not_buildable` y no cambia nada.
- [ ] CA-H138-4: se rechaza entero con `not_editable` si N no tiene exactamente dos tramos vivos, alguno no está `Built`, alguno es una pasarela, o difieren el tipo, el ancho o el modo en alzado.
- [ ] CA-H138-5 (nodos seguidos): con P-N1-N2-Q y los dos nodos en la lista, nace un solo recto P-Q. Mismo comando y mismo hash en los dos órdenes de marcado.
- [ ] CA-H138-6 (nodo y tramo): si uno de los tramos de esa serie está también en la lista de borrar, o los dos extremos de la serie son el mismo nodo, la serie entera se elimina sin tramo nuevo.
- [ ] CA-H138-7: ida y vuelta del códec, una orden guardada con la versión 1 se lee, y mismo hash en dos ejecuciones y tras guardar y cargar.

## Criterio pendiente (previa r865, S1)
- [ ] CA-H138-8: con P-N de un camino, N-Q de otro y el recto P-Q pendiente, `RoadTerraformingRequest.BranchesAt` cuenta en P y en Q el recto y no el tramo viejo al que reemplaza, aunque sean de caminos distintos. Test: con un tercer camino Q-R, Q da dos ramas (P-Q y Q-R), en la red viva y en su captura.

Necesita una **historia previa** (depende de la 144, y esta depende de ella) que se lleve el criterio: son 3 archivos más (`IRoadNetworkReader`, `CaptureRoadReader` y `RoadTerraformingRequest`) y aquí no caben. Se escribe al recuperar la épica.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La especificación dice «con un tramo», sin forma: es un recto entre los dos vecinos.
- `[PREGUNTA: aplicada la recomendada]` Con tipos, anchos o alzados distintos no dice qué tramo nace: se rechaza. Con caminos distintos, gana el de id menor de los dos tramos extremos.
- `[PREGUNTA: aplicada la recomendada]` El jugador no ve antes de confirmar si el recto es construible (la vista no puede evaluarlo fuera del dueño: 132, «Qué la bloquea», punto 2); se entera por el rechazo, que devuelve las marcas.

## Archivos (5, recontar tras la 137 y la 143)
`src/Simulation/Roads/EditRoadCommands.cs`, `EditRoadCodecs.cs`, `DeleteSegmentsHandler.cs`, `NodeJoins.cs` (nuevo), `RoadSectionsAgain.cs`.
Tests: `tests/Simulation.Tests/Roads/NodeJoinsTests.cs` (nuevo).

## Dependencias
137 y 143 (mismo archivo del manejador). En pantalla la usa la 138b.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
