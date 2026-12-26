# Historia 133: En Editar, borrar lo seleccionado (la lógica: marcas, confirmar y deshacer)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (131, 137) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: r417 H4; decisión del usuario, 2026-12-26: borrar un camino construido entra en el MVP
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 6, 8 («Plano que vuelve») y 15 · **ADR**: ADR-0016 (aprobado); ADR-0003 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna
> **Cambia la simulación**: no.

## Criterios de aceptación
Entrada: la selección de la 131 y la red publicada. «Marcar» es anotar un borrado en el plano; nada se envía hasta confirmar (regla 15: las ediciones se acumulan).

- [ ] CA-H133-1: borrar con un tramo seleccionado (recto, o curva que es un tramo propio) marca ese tramo; confirmar envía un `DeleteSegmentCommand`.
- [ ] CA-H133-2: borrar con un nodo de extremo o de unión seleccionado marca el nodo y todos los tramos que llegan a él; confirmar envía un `DeleteNodeCommand` (137).
- [ ] CA-H133-3: con un nodo de dos ramas seleccionado no marca nada y devuelve el motivo, hasta que la 138 esté integrada (entonces lo marca como CA-2).
- [ ] CA-H133-4: con un camino entero seleccionado, o sin selección, no marca nada y devuelve el motivo («selecciona un tramo o un nodo»).
- [ ] CA-H133-5: una pasarela terminada, o un nodo con una pasarela terminada entre sus tramos, no se marca y devuelve el motivo (`RoadEliminations.CanEnd`: su desmantelamiento pide obras que no existen). Lo mismo un tramo `BeingReplaced` o `Dismantling`.
- [ ] CA-H133-6: marcar dos veces lo mismo, o un tramo ya cubierto por un nodo marcado, no añade nada.
- [ ] CA-H133-7: cada marca es un paso de deshacer y rehacer; descartar las quita todas.
- [ ] CA-H133-8: confirmar envía los comandos en el orden de las marcas y deja el plano sin ellas. Una orden rechazada devuelve su marca con el motivo («Plano que vuelve»).
- [ ] CA-H133-9: una marca cuyo tramo o nodo ya no está vivo en una publicación nueva desaparece.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` En este primer corte el plano no mezcla borrados y trazos: con trazos sin confirmar no se marca y se dice «confirma o descarta antes el trazado». Mezclarlos exige evaluar el trazado contra una red sin lo borrado.
- `[PREGUNTA: aplicada la recomendada]` Las marcas viven en `Presentation`, junto al plano, sin ADR nuevo: son una lista de ids.
- `[PREGUNTA]` Borrar un camino entero: la especificación no lo define en Editar (la regla 15 borra nodo, curva o recto, y la tabla de acciones solo cancela un camino sin terminar). No entra: se borra tramo a tramo o por nodos. `DismantleRoadCommand` queda sin uso en pantalla.

## Límite conocido
Una curva de **un solo nodo** comparte cada mitad con el recto de su lado: hasta la 080 (y que la vista sepa cuál es ese nodo), borrar ese tramo quita el recto y la media curva juntos, no «solo el recto» ni «la curva completa» como pide la regla 15.

## Archivos (3)
`src/Presentation/Tools/`: `RoadEditMarks.cs` (nuevo), `RoadEditController.cs` (nuevo, con su propio `OrderTracker`), `RoadToolFeed.cs` (le pasa las publicaciones).
Tests: `tests/Presentation.Tests/Tools/RoadEditMarksTests.cs`, `RoadEditControllerTests.cs` (nuevos).

## Fuera de alcance
El clic, el resaltado y el rayado (140, 141); el panel y el diálogo (142); añadir y mover nodos, nodos del plano y planos en cola (épica `edicion-de-caminos`).

## Dependencias
131 y 137. La 079 integrada (un tramo por cada par de nodos).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
