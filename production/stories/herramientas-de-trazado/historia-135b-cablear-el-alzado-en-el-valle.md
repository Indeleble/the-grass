# Historia 135b: Elegir el alzado en el valle

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y tras la 135) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 9 y 12 · **ADR**: ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H135b-1: con Caminos en Trazar, el panel muestra las opciones; con otra herramienta o subherramienta, no.
- [ ] CA-H135b-2: pulsar una cambia el modo de lo que se dibuje desde ese momento y el coste y los motivos del panel se rehacen.
- [ ] CA-H135b-3: captura en los dos idiomas y con un plano en rasante fija sobre una ladera, revisada por el usuario.

## Archivos (2)
`src/Game/Valley/ValleyView.cs` (crea `RoadProfileOptions`, como `TrenchOptions`, y lo da al controlador), `src/Game/Tools/RoadToolSession.cs` (une el panel). `RoadToolNode.cs` no conoce el panel.

## Dependencias
135.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
