# Historia 133: En Editar, añadir un nodo, borrar y desmantelar

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Borrador (bloqueada, ver abajo) · **Capa**: Presentación · **Tipo**: Lógica
> **Origen**: r417 H4
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0016 (aprobado); ADR-0003 (aprobado)
> **Manifiesto de control**: 2026-12-12b

## Criterios de aceptación
- [ ] CA-H133-1: Ctrl+clic sobre un tramo del camino seleccionado añade un nodo (`SplitSectionCommand`); a menos de `separacion_nodos_min_m` de un nodo se rechaza y dice por qué; Ctrl+clic sin objetivo no hace nada y dice «no hay ningún nodo aquí».
- [ ] CA-H133-2: borrar un recto seleccionado quita solo ese tramo (`DeleteSegmentCommand`).
- [ ] CA-H133-3: desmantelar el camino seleccionado manda `DismantleRoadCommand`.
- [ ] CA-H133-4: lo que destruye algo construido se raya en el plano y el diálogo de confirmar lo desglosa; si toca un tramo en obra, se pide confirmación aparte.

## Qué la bloquea
1. El mismo de la 132: cómo acumula el plano las ediciones hasta confirmar.
2. **Partir en obra**: `SplitSectionHandler` rechaza un tramo sin terminar (D78) y la regla 15 edita también lo confirmado.
3. Partes de la regla 15 **sin comando en la simulación** (no entran aquí y piden historia de caminos, épica congelada salvo defectos): borrar un nodo uniendo sus vecinos, borrar una curva entera (herramientas 080), cambiar ancho o tipo, dividir el camino en un nodo y reunir dos nodos sueltos.

Se cuentan los archivos y pasa a `Lista` cuando estén 1 y 2.

## Dependencias
131; el diseño de las ediciones acumuladas.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
