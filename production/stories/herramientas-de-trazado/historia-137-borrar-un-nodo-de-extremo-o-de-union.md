# Historia 137: Borrar un nodo de extremo o de unión, de una vez

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (falta `qa-tester`, es núcleo) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: regla 15, «borrar un nodo»; no hay comando en la simulación
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0003 (aprobado); ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
> **Cambia la simulación**: sí (comando nuevo).

## Criterios de aceptación
- [ ] CA-H137-1: `DeleteNodeCommand` sobre un nodo de unión (3 tramos vivos o más) elimina todos, como `DeleteSegment` sobre cada uno, y los vecinos que compartían bordes o unión se rehacen sin ellos.
- [ ] CA-H137-2: sobre un nodo de extremo (1 tramo vivo) elimina su tramo.
- [ ] CA-H137-3: todo o nada: si algún tramo no admite eliminarse (pasarela terminada, `BeingReplaced`, `Dismantling`, orden que no se puede soltar), se rechaza con `not_editable` y red, órdenes y hash no cambian.
- [ ] CA-H137-4: un nodo que no existe o sin tramos vivos: `no_such_target`.
- [ ] CA-H137-5: sobre un nodo de dos tramos vivos: `not_editable` y nada cambia (lo abre la 138).
- [ ] CA-H137-6: ida y vuelta exacta del códec y mismo hash en dos ejecuciones y tras guardar y cargar.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La regla 15 dice qué pasa con dos ramas y con una unión, no con un extremo: borrar un extremo borra su único tramo.

## Archivos (4)
`src/Simulation/Roads/EditRoadCommands.cs`, `EditRoadCodecs.cs`, `DeleteNodeHandler.cs` (nuevo: `EditRoadHandlers.cs` ya pasa de 300 líneas), `src/Simulation/Session/SessionRoads.cs`.
Tests: `tests/Simulation.Tests/Roads/DeleteNodeTests.cs` (nuevo).
El identificador `roads.delete_node` lo añade la principal al glosario.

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
