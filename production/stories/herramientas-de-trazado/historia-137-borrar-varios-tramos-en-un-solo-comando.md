# Historia 137: Borrar varios tramos en un solo comando, todos o ninguno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: regla 15, «borrar un nodo»; previa r865, N1 y N2
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4 y 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 y «Estados y transiciones» · **ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
> **Cambia la simulación**: sí (comando nuevo).

## Diseño
Lo que el jugador confirma es un conjunto de tramos rayados, así que se envía **un comando con la lista de tramos** (`roads.delete_segments`, `DeleteSegmentsCommand`), no uno por marca. Borrar un nodo de extremo o de unión es borrar los tramos que llegan a él: la herramienta los pone en la lista (133) y la simulación no necesita un comando de nodo. Así el resultado no depende del orden de las marcas ni de cómo cambie el grado de un nodo a mitad.
`roads.delete_segment` y `roads.dismantle` se quedan como están (los usan los mods).

## Criterios de aceptación
- [ ] CA-H137-1: con la lista de los tres tramos de una unión, los tres se eliminan como con `DeleteSegment` (lo terminado queda `Dismantled`; lo que no, `Cancelled` con su orden) y los vecinos que compartían bordes o unión se rehacen una sola vez, sin ellos.
- [ ] CA-H137-2 (todo o nada): si uno de la lista no cumple `RoadEliminations.CanEnd` (`Dismantling`, pasarela terminada también si está `BeingReplaced`, u orden que no se puede soltar), se rechaza con `not_editable`; si uno no existe o está en estado final, con `no_such_target`. En los dos casos red, órdenes y hash no cambian.
- [ ] CA-H137-3 (en reemplazo): un tramo `BeingReplaced` que no es pasarela se elimina y su obra nueva se cancela. Da la misma red con la lista {viejo}, {viejo, obra nueva} y estando la obra nueva antes que el viejo. Con solo la obra nueva en la lista, esta se cancela y el viejo vuelve a `Built`, como hoy.
- [ ] CA-H137-4 (el orden no cuenta): dos uniones vecinas con un tramo común, marcadas en los dos órdenes, producen el mismo comando (lista ascendente, sin repetidos) y el mismo hash. `CheckShape` rechaza una lista vacía, con repetidos o sin ordenar.
- [ ] CA-H137-5: una lista de un solo tramo deja la misma red y las mismas órdenes que `DeleteSegmentCommand`.
- [ ] CA-H137-6: ida y vuelta exacta del códec; mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 dice qué pasa con dos ramas y con una unión, no con un extremo: borrar un extremo borra su único tramo (lo aplica la 133).

## Archivos (4)
`src/Simulation/Roads/EditRoadCommands.cs`, `EditRoadCodecs.cs`, `DeleteSegmentsHandler.cs` (nuevo: `EditRoadHandlers.cs` ya pasa de 300 líneas), `src/Simulation/Session/SessionRoads.cs`.
Tests: `tests/Simulation.Tests/Roads/DeleteSegmentsTests.cs` (nuevo).
El identificador `roads.delete_segments` lo añade la principal al glosario.

## Fuera de alcance
Unir lo que queda (143); borrar un nodo de dos ramas (138, épica `edicion-de-caminos`).

## Dependencias
La 079 integrada (mismo módulo, tests de `Roads/`).

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
