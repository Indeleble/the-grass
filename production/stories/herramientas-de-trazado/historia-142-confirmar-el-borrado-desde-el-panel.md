# Historia 142: Confirmar el borrado desde el panel, con su diálogo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: En curso (2026-12-27; 141 y 143 integradas) · **Rama**: sesion/r936-142 · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4, 6, 7, 15 y Requisitos de interfaz (diálogos) · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game · **Visible**: sí.

## Criterios de aceptación
- [ ] CA-H142-1: `RoadToolSession.RoadsState()` toma el estado del panel que compone `RoadToolFeed` (145), en vez de componerlo con el `StatusOf` de construir; con marcas, el panel muestra el resumen de la 145 (tramos, metros, uniones) y sus botones, en inglés y en español.
- [ ] CA-H142-2: confirmar (botón o Intro) abre el diálogo que desglosa lo que se destruye (regla 15); aceptar envía, cancelar deja las marcas. Intro se conecta en esta historia, no antes. Con el diálogo abierto, Intro lo acepta y Esc lo cierra, sin llegar a nada de debajo (`DialogInputGuard`).
- [ ] CA-H142-3: confirmado, el camino borrado deja de dibujarse en el valle. Quitar el ramal de una T sobre un camino recto deja el recto entero, sin marca de unión, y un clic sobre él lo selecciona como un solo tramo (143).
- [ ] CA-H142-4: una orden rechazada dice su motivo en el panel, en inglés y en español.
- [ ] CA-H142-5: Descartar con marcas pregunta antes (regla 7); aceptar las quita y conservar las deja. Con marcas, la pregunta tiene su propio texto (no «el plano que has dibujado»), en inglés y en español.
- [ ] CA-H142-6: capturas en los dos idiomas (panel, diálogo, antes y después) revisadas por el usuario, jugando el flujo entero.
- [ ] CA-H142-7: si un tramo marcado pierde la marca, el panel lo avisa con cuántos (`PanelPlanState.LostMarks`, 145), en inglés y en español (CA-H133-11). El aviso no sigue sobre un plano nuevo de Trazar (como el motivo de rechazo, 145).
- [ ] CA-H142-8: si cambia lo que se descarta mientras el diálogo de descartar está abierto (vuelve un plano o unas marcas), el diálogo se cierra sin descartar nada (previa r915-145, m1).

## Archivos (5)
`src/Game/Tools/RoadToolSession.cs`, `ToolPanel.cs`, `ToolPanel.tscn` (solo si el desglose no cabe en el diálogo que ya hay), `data/locale/en/tools.po`, `data/locale/es/tools.po`. La lógica está en la 145 y los textos del rechazo en la 147. `RoadEditNode.cs` no cambia: ya publica la petición de confirmar (CA-H141-5) y `RoadToolSession` ya lo tiene. Si el desglose cabe en la pregunta del diálogo, son 4.
Tests: las claves nuevas, en `tests/Presentation.Tests/Locale/ToolPanelTextsTests.cs`.

## Fuera de alcance
Cambios en el diálogo de descartar el plano de trazos; sonido.

## Dependencias
141 y 143.

## Rendimiento
Sin impacto esperado: el panel se redibuja solo cuando cambia su estado.

## Evidencias
**Fallo inicial** (solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolFeedTests|FullyQualifiedName~ToolPanelTexts" -m:1` — 21 fallan y 125 pasan, por aserción:
- `TheLostMarks_WithNoneLeft_AreForgottenWhenThePlanChanges`: `Assert.Equal() Failure: Values differ` (el aviso seguía sobre el plano nuevo).
- `WhatIsDiscarded_ChangesWithThePlan` y otras dos: `Assert.NotEqual() Failure: Values are equal`.
- Textos nuevos: sin texto en `en` ni `es`; `Assert.Contains() Failure: Sub-string not found`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
