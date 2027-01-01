# Historia 027: Quien coordina el guardado va con la sesión

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1i; Q-A9, primera parte)
> **Estado**: Bloqueada (002)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `SaveCoordinator` está en `Saving` y mira el estado de la partida, que es de `Session`. Además `GameStateMachine` y `GameStatePublisher` declaran `Session` y viven en la carpeta `GameStatus/`.
**Qué hace**: `SaveCoordinator` pasa a `Session` y pregunta a la máquina de estados si la partida ha terminado. `SaveMode` se queda en `Saving`, en su archivo. Los dos archivos de estado pasan a la carpeta `Session/`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0012, ADR-0025 y ADR-0029 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H027-1: el cruce `Saving → Session` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H027-2: `SaveCoordinator` no nombra `GameStatus`: usa una propiedad de `GameStateMachine` con nombre de intención (`IsFinished`).
- [ ] CA-H027-3: sin cambio de comportamiento: batería rápida y lentas de `Saving` y `Session` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H027-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/`):
- Session/SaveCoordinator.cs (viene de `Saving/`)
- Saving/SaveMode.cs (nuevo, sale de `SaveCoordinator.cs`)
- Session/GameStateMachine.cs (viene de `GameStatus/`)
- Session/GameStatePublisher.cs (viene de `GameStatus/`)

## Fuera de alcance
El cargador (028) y el resto de `GameStatus/` (029 y 030).

## Dependencias
Depende de: 002. En serie con montaje 049, que toca los fallos al arrancar y al salir.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
