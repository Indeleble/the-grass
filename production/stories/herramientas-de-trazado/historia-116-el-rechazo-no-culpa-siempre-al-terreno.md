# Historia 116: El rechazo no culpa siempre al terreno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación · **Tipo**: Datos · **Estimación**: XS
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md`
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), regla 8 (orden rechazada, con su motivo) · **ADR**: ADR-0027 (textos)
> **Cambia la simulación**: no
> **Última actualización**: 2026-12-25

## Contexto
`tools.rejected.result_changed` dice «Rechazado: el terreno cambió desde que confirmaste». El motivo `ResultChanged` solo significa que el plano ya no sale como lo vio el jugador, y la causa puede ser otro camino suyo que se aplicó antes, sin que el terreno haya cambiado (`src/Simulation/Roads/BuildRoadHandler.cs:29-38`). El texto le lleva a buscar un cambio que no existe. La clave la comparten caminos y zanjas. Aunque la 114 y la 115 quiten el caso de F3, el motivo sigue saliendo en otros, por ejemplo al retirar una orden de la que dependía otra.

## Criterios de aceptación
- [ ] CA-H116-1: el texto en inglés es «Turned down: the plan no longer comes out as you saw it, because the ground or another work changed».
- [ ] CA-H116-2: el texto en español es «Rechazado: el plano ya no sale como lo viste, porque cambió el terreno u otra obra». `[PREGUNTA: aplicada la recomendada: redacción propuesta]`
- [ ] CA-H116-3: la clave no cambia y el validador de textos de `Presentation` acepta los dos archivos.
- [ ] CA-H116-4: el texto cabe en el panel en los dos idiomas. Captura para el usuario: en pausa, dos caminos que se cruzan, y reanudar. Se toma antes de integrar la 115, que quita ese rechazo (retirar una orden no se puede hacer todavía desde el juego).

## Fuera de alcance
Decir qué obra cambió: el motivo no lo lleva, y ADR-0003 (D7) descartó enviar la evaluación completa.

## Archivos (2)
- data/locale/en/tools.po
- data/locale/es/tools.po

## Dependencias
Ninguna para empezar; va antes que la 115 (CA-H116-4). En serie con cualquier otra historia que toque los `tools.po`.

## Evidencias
**Exigido**: validador de textos en verde y captura (tipo Datos).
**Verde final** (2026-12-25): build con 0 avisos; rápidas en verde (Presentation 2468, con los validadores de textos; Simulation 9650 y 1 omitida); lentas de `Content`, `Session` y `SimCli`, 438 superadas.

**Captura pendiente (CA-H116-4)**: no se ha tomado; la confirmación para lanzar el juego se canceló en esta sesión sin usuario. Qué mirar: en pausa, confirmar dos caminos que se cruzan y reanudar; el texto de rechazo debe verse entero dentro del panel, en inglés y en español. Tomarla antes de integrar la 115.

**Archivos**: además de los dos `.po`, `src/Game/Tools/ToolPanel.tscn` (`autowrap_mode` en la etiqueta de estado, para que el texto largo se parta).

## Revisión de código
2026-12-25, autorrevisión. Sin defectos en el código: la clave no cambia y el ajuste de línea es solo de presentación. Que el texto quepa no está verificado (captura pendiente). Falta la revisión independiente previa a la integración.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
