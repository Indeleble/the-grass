# Historia 143: Al borrar una rama, los dos tramos que quedan se unen

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, H10, N3 y N4: `DeleteSegmentHandler` no lo hace
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 («Si al borrar una rama un nodo queda con dos ramas…»); `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 2, 4 y 11 · **ADR**: ADR-0003, ADR-0016 (aprobados)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **Cambia la simulación**: sí.

## Diseño
Después de eliminar **todos** los tramos del comando se miran, por id ascendente, los nodos donde acababan. El tramo unido no es obra: es la misma calzada con otra fila. Se consigue con lo que la red ya tiene: `AddSection`, `Replace` de los dos viejos y llevar el nuevo a `Built`, que los deja `Replaced`. «El nodo desaparece» quiere decir que se queda sin tramos vivos, como tras cualquier borrado.

## Criterios de aceptación
- [ ] CA-H143-1 (caso principal): un camino recto construido A-B, una T en su mitad (que lo parte en A-N y N-B) y se borra el ramal: queda un solo tramo vivo A-B, `Built`, con el tipo y el ancho de antes y el eje de A-N seguido del de N-B, y N sin tramos vivos. Lo mismo si el ramal estaba sin terminar, y con un camino dibujado con un clic en N.
- [ ] CA-H143-2: el tramo unido lleva los puntos y primitivas de los dos, en orden, sin recalcular; no se crea ni se cancela ninguna orden de obra y el terreno no cambia.
- [ ] CA-H143-3 (cuándo se une): N tiene exactamente dos tramos vivos, los dos `Built`, ninguno pasarela, con el mismo tipo, ancho y modo en alzado, y sus otros extremos son nodos distintos. Si algo no se cumple, el nodo se queda. Un caso de test por condición, incluido `Built` con `Cut` y con `BeingReplaced`.
- [ ] CA-H143-4 (curvas y esquinas): se une si las dos primitivas que tocan N son rectas y giran como mucho un giro suave (`StraightStroke.IsGentleTurn`, el de `RoadPlanJunctions.AddCurveCuts`). El nodo se queda si alguna es un arco o si hacen esquina. Tests: la T de CA-1 (se une), el nodo entre un recto y una curva al que se le quita un ramal (se queda y la curva se sigue borrando sola) y dos ramas a 90° (se queda).
- [ ] CA-H143-5 (rasante fija): se une solo si la cota de N es la de la rampa única entre los otros dos extremos, con un paso de la rejilla de cotas (`Exact.ToGrid`) como mucho; si no, el nodo se queda. En «seguir el terreno» la cota de N no se mira.
- [ ] CA-H143-6 (dos caminos): si los dos tramos son de caminos distintos, el unido es del camino de id menor y los demás tramos de cada uno no cambian.
- [ ] CA-H143-7 (varios a la vez): borrar en un comando los ramales de dos T del mismo recto deja un solo tramo. Mandar los dos ramales en dos comandos, en cualquier orden, deja el mismo eje.
- [ ] CA-H143-8: vale para `delete_segments`, `delete_segment` y `dismantle`. Mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 no exceptúa las curvas. El nodo entre una recta y una curva se queda porque está para poder borrar solo la curva (regla 11); si se uniera, borrar la curva se llevaría el recto.
- `[PREGUNTA: aplicada la recomendada]` Tampoco exceptúa las esquinas. Unidas quedarían como un quiebro dentro de un tramo, más cerrado que el radio mínimo (caminos, regla 2) y estrechado al dibujarse (`StripRings.Beside`).
- `[PREGUNTA: aplicada la recomendada]` Con la obra de alguno sin terminar el nodo se queda (una orden de obra no se funde con otra, D78), también cuando la obra termine después.
- `[PREGUNTA: aplicada la recomendada]` Dos caminos distintos: se unen en el de id menor. Dos pasarelas o dos alzados distintos: no se unen. Con modos en planta distintos, el unido lleva el del tramo de id menor (hoy solo se guarda y se publica).

## Archivos (3)
`src/Simulation/Roads/NodeMerge.cs` (nuevo), `DeleteSegmentsHandler.cs`, `EditRoadHandlers.cs`.
Tests: `tests/Simulation.Tests/Roads/NodeMergeTests.cs` (nuevo).

## Dependencias
137 y 146 (el tramo unido no lleva orden: sin la 146 terraformación dejaría de verlo). La 142 no se cierra sin esta.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
