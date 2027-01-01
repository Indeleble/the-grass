# Historia 138b: En Editar, marcar un nodo de dos ramas

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y tras la 138 y la 140) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: previa r865, N1: la 133 lo rechaza hasta que exista la 138
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0016 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H138b-1: Supr con un nodo de dos ramas seleccionado lo marca para unir: sus dos tramos salen rayados y se da el recto que los sustituye. Sustituye a CA-H133-3.
- [ ] CA-H138b-2: lo que se dibuja y lo que se envía salen del mismo conjunto, con las reglas de CA-H138-5 y 6: si después se marca uno de sus tramos, el recto deja de darse y los dos tramos siguen rayados. El resultado es el mismo marcando en el orden contrario.
- [ ] CA-H138b-3: lo que la 138 rechaza por `not_editable` no se marca y devuelve el motivo.
- [ ] CA-H138b-4: confirmar manda tramos y nodos en un solo comando; un rechazo `not_buildable` devuelve las marcas con su motivo.
- [ ] CA-H138b-5 (una obra que reemplaza a varios): con un recto P-Q pendiente que reemplaza a P-N y N-Q, marcar P-N raya P-N y P-Q, y N-Q no: al confirmar vuelve a `Built`, como hace la simulación al cancelar la obra. Marcar P-Q raya los tres. Precisa CA-H133-5, que con un solo tramo viejo no cambia. Test de los dos casos, el primero también con la simulación: lo no rayado es lo que queda vivo.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` La especificación no dice qué se borra cuando una obra reemplaza a varios tramos: marcar uno viejo borra ese y la obra; marcar la obra los borra todos, como en CA-H133-5.

## Archivos (3)
`src/Presentation/Tools/RoadEditMarks.cs`, `RoadEditController.cs`, `RoadEditSight.cs`.
Tests: `tests/Presentation.Tests/Tools/RoadEditMarksTests.cs`, `RoadEditControllerTests.cs`, `RoadEditSightTests.cs`.

## Dependencias
138 y 140.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
