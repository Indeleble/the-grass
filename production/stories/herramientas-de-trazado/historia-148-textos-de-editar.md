# Historia 148: Los motivos de Editar junto al cursor, en los dos idiomas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: partida de la 141 (previa r913-140, M1: con el cableado de Trazar salía en 6 archivos)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 15 · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna · **Cambia la simulación**: no.

## Criterios de aceptación
- [ ] CA-H148-1: las seis claves de Editar (`tools.edit.two_branch_node`, `whole_road`, `not_erasable`, `pending_strokes`, `marks_pending`, `nothing_there`) existen, con texto, en inglés y en español.
- [ ] CA-H148-2: cada texto dice lo que pasa y, si la hay, qué hacer, sin términos internos; `whole_road` dice que se borra por tramos y que otro clic elige el tramo (CA-H141-2).

## Archivos (2)
`data/locale/en/tools.po`, `data/locale/es/tools.po`.
Tests: las seis claves, en `tests/Presentation.Tests/Locale/ToolPanelTextsTests.cs`.

## Fuera de alcance
Enseñarlos junto al cursor (141).

## Dependencias
La 140 (dice cuándo sale cada motivo). La 141 depende de esta.

## Rendimiento
Sin impacto esperado.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPanelTextsTests" -m:1` → 8 fallan, 30 pasan.
- Las seis claves: `'tools.edit.whole_road' has no text in 'en'.` (igual las otras cinco).
- `TheReasonOfAWholeRoad_SaysSectionBySectionAndToClick`: `Assert.Contains() Failure: Sub-string not found · Not found: "section"` (y `"tramo"`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: se ve en la 141)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
