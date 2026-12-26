# Historia 043: Reservas por fotograma del valle en reposo

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Lista (2026-12-26; propuesta por la revisión previa de r860, hallazgo H3)
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sin asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-26

## Contexto
La sonda `--valley-probe` mide **432 B de mediana** reservados por fotograma en reposo, con la cámara por teclas y en la ruta con rueda (2026-12-26). El 2026-12-19 eran 48 B ([035](historia-035-sonda-sin-asignaciones-propias.md), CA-H035-2, que además pedía historia aparte por esos 48 B y los picos de 17-323 KB). Los encontró la [023c-2](historia-023c-2-medida-de-las-teselas-de-camino.md); no los trae la comprobación del faldón (041). Origen sin localizar.

Pistas sin confirmar: 432 = 9 × 48, lo que apunta a una reserva repetida por nodo o por llamada al motor. Leídos sin ver reservas en reposo: `StepClock`, `GameClock`, los `Frame` de las dos herramientas, el imán, `PlanMarkModel`, `TrenchSight`, `ClockTextGate`, `RefreshSurface` y `UploadScheduler`. Queda por mirar la frontera con Godot.

**Requisitos**: TR-render-002
**ADR**: ADR-0017 (estado: aprobado), D3 y D6
**Ensamblado**: Game (y el que resulte ser el origen)
**Reglas**: en `_Process` no se reserva memoria por fotograma (`.claude/rules/game.md`); la sonda solo existe con la línea de órdenes.

## Criterios de aceptación
- [ ] CA-H043-1: localizado el origen apagando `_Process` nodo a nodo, con una tabla de bytes por nodo en Evidencias.
- [ ] CA-H043-2: la mediana en reposo queda en 48 B o menos, o se escribe por qué lo que quede es del motor.
- [ ] CA-H043-3: la sonda avisa si la mediana supera ese valor.

Los bytes no dependen de la carga: no hace falta la máquina en reposo.

## Archivos
- src/Game/Valley/ValleyFrameProbe.cs (el aviso)
- Los del origen, que se conocen al cumplir CA-H043-1. Si el total pasa de 5, la sesión para y se parte la historia.

## Fuera de alcance
- Las reservas al reconstruir el faldón (041) y las de la simulación.

## Evidencias
**Tipo**: Integración · **Exigido**: salida de la sonda antes y después.
**Fallo inicial** (medido el 2026-12-26, sesión r860): `probe: allocated per frame (rest), main thread: median 432 B, max 528 B, mean 432.2 B` frente a los 48 B o menos de CA-H043-2.

## Dependencias
- Depende de: 023c-2 integrada.
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
