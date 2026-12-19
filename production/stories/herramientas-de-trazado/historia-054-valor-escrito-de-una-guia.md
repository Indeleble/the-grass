# Historia 054: El valor escrito de una guía (J y su campo de texto)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 053). **No prioritaria**, como la 049.
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: propuesta P-3 del análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` (segunda de dos fichas). La 049 acepta un valor escrito de ángulo o de distancia; falta el campo donde se escribe.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11, A4 («J abre un **campo de texto propio** (exclusivo; las cifras no chocan con 1 2 3 de velocidad) donde se escribe el ángulo o la distancia; Intro aplica, Esc revierte»); `interfaz/camara-y-controles` (aprobada), regla 15 (campo de texto exclusivo, como N «escribir altura») y regla 19, fila Trazar (4): «J: escribir el valor de la guía».
**Prototipo**: `prototypes/alineacion-trazado/INFORME.md`, choque de las cifras con 1 2 3 (línea 42) y C2 (distancia exacta escrita).
**ADR**: ADR-0011 (aprobado); ADR-0027 (aprobado): textos en `data/locale`.
**Ensamblado**: Game · **APIs de Godot**: `LineEdit` (o el control de texto que ya use «escribir altura»)

## Criterios de aceptación
- [ ] CA-H054-1: J, con una guía activa, abre junto al punto un campo de texto exclusivo con el valor actual de la guía (ángulo en grados o distancia en metros, con su unidad): mientras está abierto, las cifras escriben y no cambian la velocidad (1 2 3), y ninguna otra acción de Trazar actúa (regla 15).
- [ ] CA-H054-2: Intro aplica el valor a la guía como valor escrito (CA-H049-1) y cierra el campo; Esc revierte al valor anterior y cierra el campo sin cancelar el trazo; un valor fuera de rango o mal escrito no se aplica y el campo lo dice (texto de la 049, `tools.guide.typed_angle` o `tools.guide.typed_distance`).
- [ ] CA-H054-3 (captura, la revisa el usuario): campo abierto sobre una paralela con «4» escrito, y el resultado tras Intro; semilla anotada.

**Qué debe mirar el usuario en la captura**: que el campo se ve junto al punto y dice qué valor pide, y que tras Intro la guía queda en ese valor con su candado.

## Archivos
Producción: 3, recontados contra `0f66c30e`.
- src/Game/Tools/GuideValueField.cs (nuevo: el campo y su ciclo Intro/Esc)
- src/Game/Tools/RoadToolNode.cs (J abre el campo; foco exclusivo)
- data/game/controls/controls.jsonc (J en Trazar)

## Fuera de alcance
Las líneas y teclas de las guías (053); escribir valores en Pasarela, mover nodo y Acequia.

## Dependencias
- Depende de: 053 (y por ella 049 y 045). En serie por `RoadToolNode.cs` y `controls.jsonc` con 053.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura; el valor escrito lo aplica la 049, con test.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
