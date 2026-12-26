# Historia 141: En el valle: clic, resaltado, Supr y lo marcado rayado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (140, 145) · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Origen**: r417 H4 (pantalla de Editar)
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3, 15 y Requisitos visuales · **ADR**: ADR-0017 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H141-1: con Editar elegido, lo que hay bajo el cursor sobre un camino construido se resalta, y el clic lo selecciona (distinto del resaltado, y no solo por color).
- [ ] CA-H141-2: Supr deja lo seleccionado rayado; si no se puede borrar, el motivo aparece junto al cursor, en inglés y en español.
- [ ] CA-H141-3: sin herramienta, o en Trazar, no se ve resaltado ni selección de Editar.
- [ ] CA-H141-4: Intro en Editar no hace nada todavía: se conecta en la 142, con su diálogo. En esta historia no se puede enviar ningún borrado (el botón Confirmar tampoco: CA-H145-3).
- [ ] CA-H141-5: capturas (resaltado, seleccionado, marcado, motivo) revisadas por el usuario.

## Archivos (5)
`src/Game/Tools/RoadEditNode.cs` (nuevo), `src/Game/Tools/RoadToolSession.cs` (le da cada fotograma lo que dibuja), `src/Game/Valley/ValleyView.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Fuera de alcance
La ficha del camino y sus nodos dibujados (épica `edicion-de-caminos`); confirmar desde el panel (142).

## Dependencias
140 y 145.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
