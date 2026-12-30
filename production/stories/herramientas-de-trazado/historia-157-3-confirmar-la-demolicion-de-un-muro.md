# Historia 157-3: Demoler un muro desde Editar: el diálogo de confirmación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1153-muro-editar
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: partición de la historia 157 (2026-12-30).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 y ADR-0027 (aprobados)

## Criterios de aceptación
- [ ] Al pedir confirmación se abre el diálogo del panel, con cuántos muros se van a demoler, en inglés y español.
- [ ] Aceptar envía la demolición; cerrar el diálogo no envía nada y deja la marca.
- [ ] Una orden devuelta muestra su motivo en el panel (captura).

## Archivos (5)
- src/Game/Tools/ToolPanelDialog.cs
- src/Game/Tools/ToolPanel.cs
- src/Game/Tools/RoadToolSession.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

## Qué mirar en la captura
El diálogo abierto en los dos idiomas y el motivo de un rechazo.

## Evidencias
**Fallo inicial** (solo los textos; el diálogo es presentación pura):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPanelTextsTests" -m:1` → 8 fallan de 90: `'tools.demolish.walls' has no text in 'en'` y, en `TheReasonOfNothingThere_AlsoSpeaksOfWalls`, `Assert.Contains() Failure: Sub-string not found`.

## Dependencias
Historia 157-2.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
