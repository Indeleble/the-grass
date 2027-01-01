# Historia 018: La sonda y los escenarios de prueba salen de ValleyView

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H3)
> **Estado**: Bloqueada (017)
> **Capa**: Presentación
> **Tipo**: UI (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `ValleyView` tiene 5 bloques `#if TOOLS` y monta la sonda de medida y los escenarios de caminos entre el código del juego.
**Qué hace**: `ValleyDevTools` reúne sonda, escenarios y muestra de caminos. `ValleyView` lo llama en un solo sitio.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0011 (aprobado) · **Ensamblado**: Game · **APIs de Godot**: las que ya usa

## Criterios de aceptación
- [ ] CA-H018-1: `ValleyView` tiene como mucho un bloque `#if TOOLS`.
- [ ] CA-H018-2: compila en Debug y en Release, y en Release no entra código de los escenarios.
- [ ] CA-H018-3: la sonda y los escenarios arrancan con los mismos argumentos que hoy y dan el mismo informe. La ficha anota la orden usada y su salida.
- [ ] CA-H018-4: `ValleyView` queda por debajo de 300 líneas; su entrada de `size-baseline.txt` se borra. Su comentario dice lo que hace de verdad.
- [ ] CA-H018-5: sin cambio de comportamiento: batería rápida en verde sin tocar tests.

## Archivos
Contados sobre el código (2027-01-01), 2 de producción:
- src/Game/Valley/ValleyDevTools.cs (nuevo)
- src/Game/Valley/ValleyView.cs

## Fuera de alcance
Partir `ValleyFrameProbe` (389 líneas) y `RoadScenarioRunner` (358): quedan en la línea base.

## Dependencias
Depende de: 017 (mismo archivo).

## Evidencias
**Exigido**: los tests existentes en verde y la salida de la sonda y de un escenario.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
