# Historia 143: Al borrar una rama, los dos tramos que quedan se unen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (137); preparada, con `qa-tester` del 2026-12-26: pasa a `Lista` al integrar la 137 · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, H10, N3 y N4: `DeleteSegmentHandler` no lo hace
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 («Si al borrar una rama un nodo queda con dos ramas…»); `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2, 4 y 11 · **ADR**: ADR-0003, ADR-0016 (aprobados)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Diseño
Después de eliminar **todos** los tramos del comando se miran, por id ascendente, los nodos donde acababan. El tramo unido no es obra: es la misma calzada con otra fila. Se consigue con lo que la red ya tiene, en este orden: `AddSection`, `Replace` de los dos viejos, y el nuevo a `UnderConstruction` y después a `Built` (de `ConfirmedNotStarted` no se pasa directo a `Built`), que los deja `Replaced`. La unión va **antes** de rehacer los vecinos (`LayNeighbours`), para que sus órdenes se calculen con la red ya unida. «El nodo desaparece» quiere decir que se queda sin tramos vivos, como tras cualquier borrado.

## Criterios de aceptación
- [ ] CA-H143-1 (caso principal): un camino recto construido A-B, una T en su mitad (que lo parte en A-N y N-B) y se borra el ramal: queda un solo tramo vivo A-B, `Built`, con el tipo y el ancho de antes y el eje de A-N seguido del de N-B, y N sin tramos vivos. El unido tiene `HasStarted`, no `IsCut` y no tiene orden de obra; los dos viejos quedan `Replaced`. Lo mismo si el ramal estaba sin terminar, y con un camino dibujado con un clic en N.
- [ ] CA-H143-2: el unido lleva los puntos y primitivas de los dos, con N una sola vez, sin recalcular. Va en el sentido del tramo del camino de id menor (mismo camino: del tramo de id menor); el otro se invierte si hace falta, con la flecha cambiada de signo. La unión no crea ni cancela órdenes (las de los vecinos son las que rehace el borrado) y el terreno no cambia. Tests: N final de los dos y N inicio de los dos, con un arco lejos de N.
- [ ] CA-H143-3 (cuándo se une): N tiene exactamente dos tramos vivos, los dos `Built`, ninguno pasarela, con el mismo tipo, ancho y modo en alzado, y sus otros extremos son nodos distintos. Si algo no se cumple, el nodo se queda. Un test por condición, incluidos: uno `Built` y otro `Cut`; uno `Built` y otro `BeingReplaced`; uno sin terminar; un tramo que empieza y acaba en N; los dos con el mismo otro extremo. Otro tramo directo entre A y B no impide la unión ni cambia.
- [ ] CA-H143-4 (curvas y esquinas): recta o arco se decide con la rama que lee `AxisBranch.Of` desde N, que reconoce las cuerdas de un arco cortado, no con la flecha de la primitiva. Se unen si las dos ramas son rectas con giro suave (`StraightStroke.IsGentleTurn`), o si las dos son partes del mismo arco cortado en N. Se queda si una es recta y la otra arco, o si hacen esquina. Tests: T en un recto; T en una curva de radio mínimo cortada en un vértice y a media cuerda (las dos se unen); nodo entre recto y curva, con la curva entera y con la curva ya cortada antes por otra T (se queda en los dos, y la curva se sigue borrando sola); dos ramas a 90° (se queda).
- [ ] CA-H143-5 (rasante fija): se une solo si la cota de N es la de la rampa única entre los otros dos extremos, con 1 mm como mucho (valor técnico, con comentario: las longitudes se redondean a 1 mm); si no, el nodo se queda. En «seguir el terreno» la cota de N no se mira. Tests: T en una rampa a la pendiente máxima del tipo, en diagonal (se une); dos T seguidas en ella (queda un tramo); N a 2 mm de la rampa (se queda).
- [ ] CA-H143-6 (dos caminos): si los dos tramos son de caminos distintos, el unido es del camino de id menor y los demás tramos de cada uno no cambian. Su modo en planta es el del primer tramo en el sentido del unido.
- [ ] CA-H143-7 (varios a la vez): borrar en un comando los ramales de dos T del mismo recto deja un solo tramo. En dos comandos, en los dos órdenes, coinciden eje, sentido, camino, modo en planta y nodos extremos (los ids pueden diferir). Test con tres tramos de modos en planta distintos.
- [ ] CA-H143-8: vale para `delete_segments`, `delete_segment` y `dismantle`; desmantelar un camino que era el ramal de otro une los tramos de ese otro. Borrar solo la obra nueva de un reemplazo no une nada. Mismo hash en dos ejecuciones y tras guardar y cargar.
- [ ] CA-H143-9: `roads.cancel` de un ramal sin terminar une igual que borrarlo.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 no exceptúa las curvas. El nodo entre una recta y una curva se queda porque está para poder borrar solo la curva (regla 11); si se uniera, borrar la curva se llevaría el recto.
- `[PREGUNTA: aplicada la recomendada]` Una T borrada en mitad de una curva la vuelve a unir, caiga el corte en un vértice o a media cuerda.
- `[PREGUNTA: aplicada la recomendada]` Tampoco exceptúa las esquinas. Unidas quedarían como un quiebro dentro de un tramo, más cerrado que el radio mínimo (caminos, regla 2) y estrechado al dibujarse (`StripRings.Beside`).
- `[PREGUNTA: aplicada la recomendada]` Cancelar un ramal une como borrarlo (CA-9), para que las dos acciones dejen la misma red.
- `[PREGUNTA: aplicada la recomendada]` Con la obra de alguno sin terminar el nodo se queda (una orden de obra no se funde con otra, D78), también cuando la obra termine después.
- `[PREGUNTA: aplicada la recomendada]` Dos caminos distintos: se unen en el de id menor. Dos pasarelas o dos alzados distintos: no se unen.

## Archivos (4)
`src/Simulation/Roads/NodeMerge.cs` (nuevo), `DeleteSegmentsHandler.cs`, `EditRoadHandlers.cs`, `CancelRoadHandler.cs`.
Tests: `tests/Simulation.Tests/Roads/NodeMergeTests.cs` (nuevo).

## Fuera de alcance
Unir al borrar un punto de dos tramos (138).

## Dependencias
137 y 146 (hecha; el tramo unido no lleva orden: sin la 146 terraformación dejaría de verlo). La 142 no se cierra sin esta.

## Rendimiento
Sin impacto esperado: solo mira los nodos tocados por un comando del jugador.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
