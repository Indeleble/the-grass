# Historia 029: El estado de la partida que se publica es de la publicación

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h)
> **Estado**: Bloqueada (027)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `GameStatePublication` usa `GameStatus` y `GameSummary`, que declaran `Session`.
**Qué hace**: los dos tipos, que son datos sin lógica, pasan a `Publication`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 y ADR-0029 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H029-1: el cruce `Publication → Session` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H029-2: los valores de `GameStatus` conservan nombre y número, que van en el guardado.
- [ ] CA-H029-3: sin cambio de comportamiento: batería rápida y lentas de `Session` y `Publication` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H029-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Publication/GameStatus.cs (viene de `GameStatus/`)
- Publication/GameSummary.cs (viene de `GameStatus/`)
- Publication/GameStatePublication.cs
- Session/GameStateMachine.cs
- GameStatus/CreationOrchestrator.cs

Si otro usuario pide un `using` nuevo y se pasa de 6, se para y se consulta.

## Fuera de alcance
El resto de la carpeta `GameStatus/` (030).

## Dependencias
Depende de: 027 (deja de nombrar `GameStatus` en el guardado).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
