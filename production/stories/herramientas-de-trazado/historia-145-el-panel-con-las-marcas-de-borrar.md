# Historia 145: Lo que el panel muestra y hace con las marcas de borrar (sin Godot)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Bloqueada (133) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: previa r865, N5: era lógica de `Presentation` que no recogía ninguna ficha
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4, 6, 7, 8 y 15 · **ADR**: ADR-0016 (aprobado); ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H145-1 (de quién son los botones): si solo hay marcas, Confirmar, Deshacer, Rehacer y Descartar actúan sobre las marcas; si solo hay trazos, sobre el plano; con los dos (un plano rechazado que vuelve) o con ninguno, manda la subherramienta: Editar, las marcas; las demás, el plano. `CanUndo`, `CanRedo` y `HasPlan` salen de la misma fuente.
- [ ] CA-H145-2: con marcas, el estado del panel (`PanelPlanState`) da un resumen: tramos y metros que se borran, y uniones que desaparecen. Sale de los mismos tramos que se rayan y se envían.
- [ ] CA-H145-3: `Confirm()` con marcas no envía nada: pide el diálogo. Solo aceptarlo envía; cancelarlo deja las marcas igual. Sin marcas, `Confirm()` hace lo de hoy.
- [ ] CA-H145-4: si mientras el diálogo está abierto cambia lo marcado (una publicación mata un tramo), aceptar no envía y el diálogo se vuelve a pedir con el resumen nuevo.
- [ ] CA-H145-5: descartar con marcas las quita todas; el panel lo sigue preguntando antes (regla 7), porque `HasPlan` es cierto.
- [ ] CA-H145-6: el motivo de una orden de borrado rechazada tiene su clave de texto (`no_such_target`, `not_editable`, `not_buildable`, otro). Los códigos de `EditRoadRejections` y de `BuildRoadRejections` usan los mismos números, así que van por funciones distintas.
- [ ] CA-H145-7: con la herramienta cerrada no se da nada de esto, como con el plano.

## Archivos (4)
`src/Presentation/Tools/`: `EraseSummary.cs` (nuevo), `RoadToolFeed.cs`, `ActivePanelSource.cs` (`PanelPlanState`), `RoadRejectionTexts.cs`.
Tests: `tests/Presentation.Tests/Tools/EraseSummaryTests.cs` (nuevo), `RoadToolFeedTests.cs`, `ActivePanelSourceTests.cs`, `RoadRejectionTextsTests.cs`.

## Dependencias
133.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
