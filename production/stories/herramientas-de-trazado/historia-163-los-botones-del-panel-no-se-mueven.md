# Historia 163: Los botones del panel no se mueven al cambiar su texto

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Arreglo de**: PJ-9
> **Estado**: Lista
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 5 · **ADR**: ADR-0011 (aprobado).
**Ensamblado**: Game (escena).

### Qué hay hoy (leído en el código, `ac6301e9f`)
- `ToolPanel.tscn`: `Panel` está centrado en vertical y crece hacia los dos lados (`anchor_top` 0,5, `grow_vertical` 2).
- Lo que cambia con el plano (motivos, estado, costes) ya está debajo de los botones: solo el centrado los mueve.

## Criterios de aceptación
- [ ] CA-H163-1: el panel cuelga de un punto fijo arriba y crece solo hacia abajo.
- [ ] CA-H163-2 (captura o `get_ui_elements`): con cada herramienta, «Confirmar», «Deshacer», «Rehacer» y «Descartar» tienen la misma posición antes y después de dibujar, confirmar en pausa y recibir un rechazo.
- [ ] CA-H163-3: a 1280×720 el panel más alto (acequias, y terreno con costes) cabe entero.

## Preguntas
- `[PREGUNTA: aplicada la recomendada]` Dónde: **borde superior fijo a unos 64 px de arriba**, a la derecha. Alternativa: centrado, reservando altura fija.

## Archivos
Producción: 1 (≤ 5).
- src/Game/Tools/ToolPanel.tscn

Sin test: presentación pura.

## Fuera de alcance
- El árbitro del panel (calidad 012). Los botones que cambian al pasar de herramienta o de sub-herramienta.

## Qué cambia en el hash, la huella y el soak
Nada.

## Evidencias
**Exigido**: posiciones o capturas en el juego, revisadas por el usuario.
**Capturas** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Sin test: presentación pura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
