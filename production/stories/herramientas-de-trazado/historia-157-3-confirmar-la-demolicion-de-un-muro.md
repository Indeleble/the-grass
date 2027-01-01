# Historia 157-3: Demoler un muro desde Editar: el diálogo de confirmación

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: partición de la historia 157 (2026-12-30).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 y ADR-0027 (aprobados)

## Criterios de aceptación
- [ ] Al pedir confirmación se abre el diálogo del panel, con cuántos muros se van a demoler, en inglés y español. — textos: `ToolPanelTextsTests`; **el diálogo abierto, pendiente de captura**.
- [ ] Aceptar envía la demolición; cerrar el diálogo no envía nada y deja la marca. — lógica: `RoadToolFeedTests.Walls` (157-2); **pulsar los botones, pendiente de ver en el juego**.
- [ ] Una orden devuelta muestra su motivo en el panel (captura). — `ADemolitionTurnedDown_MarksTheWallAgain_AndSaysWhyInTheState`; **captura pendiente**.

## Archivos (5)
- src/Game/Tools/ToolPanelDialog.cs
- src/Game/Tools/ToolPanel.cs
- src/Game/Tools/RoadToolSession.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

## Qué mirar en la captura
Captura **pendiente** (sesión sin Godot). En Editar, Supr sobre un muro terminado y luego Intro:
- el diálogo «Demoler muros» / «Demolish walls» con «Se demolerá 1 muro» (y con dos muros marcados, el plural); «Cancelar» deja la marca, «Demoler» envía;
- «Descartar» con muros marcados pregunta por los muros, no por el plano;
- Supr donde no hay nada: el aviso nombra también el muro;
- el motivo de un rechazo en el panel (p. ej. demoler el muro que sostiene a otro: «Rechazado: otro muro quedaría sin apoyo»).

## Evidencias
**Fallo inicial** (solo los textos; el diálogo es presentación pura):
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPanelTextsTests" -m:1` → 8 fallan de 90: `'tools.demolish.walls' has no text in 'en'` y, en `TheReasonOfNothingThere_AlsoSpeaksOfWalls`, `Assert.Contains() Failure: Sub-string not found`.

**Verde final** (2026-12-30): `dotnet build -m:1` 0 advertencias; `dotnet format --verify-no-changes` sin cambios; `dotnet test tests/Presentation.Tests --filter "Category!=Slow" -m:1` → 3797 de 3797. El diálogo no tiene test (presentación pura).

## Desviaciones y decisiones
- `[PREGUNTA: aplicada la recomendada]` El diálogo solo dice cuántos muros caen; no la longitud.
- `[PREGUNTA: aplicada la recomendada]` Descartar marcas de muro reutiliza el título y los botones de las de caminos, con su propia pregunta.
- «Aquí no hay nada que borrar» nombra ahora también el muro, en los dos idiomas.

## Revisión de código
Autorrevisión de la sesión, 2026-12-30. **No sustituye a la revisión independiente.** Sin hallazgos abiertos propios. Visto: `Game` solo abre el diálogo y avisa de la respuesta; sin captura todavía.

## Dependencias
Historia 157-2.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por bueno el aviso de confirmacion al demoler.
