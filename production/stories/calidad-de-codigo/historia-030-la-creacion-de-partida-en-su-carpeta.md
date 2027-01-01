# Historia 030: La creación de la partida, en la carpeta que dice su nombre

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A9)
> **Estado**: Bloqueada (029)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: los archivos de `GameStatus/` declaran `TheGrass.Simulation.Session`: la carpeta confunde y se esconde a cualquier test que mire por `namespace`.
**Qué hace**: los cinco que quedan pasan a `Session/`. No cambia ni una línea de código.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0024 y ADR-0029 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H030-1: `src/Simulation/GameStatus/` no existe.
- [ ] CA-H030-2: el diff es solo de cambio de sitio (`git diff -M` marca 100 % en los cinco).
- [ ] CA-H030-3: un test comprueba que en `src/Simulation` la carpeta y el `namespace` coinciden. Las excepciones que haya hoy van en una lista que solo encoge.
- [ ] CA-H030-4: sin cambio de comportamiento: batería rápida en verde; SimCli día 1 12:00 con el mismo hash que `main`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción, de `src/Simulation/GameStatus/` a `src/Simulation/Session/`:
- CreationContext.cs
- CreationOrchestrator.cs
- CreationRequest.cs
- CreationValidator.cs
- ICreationStep.cs

## Fuera de alcance
Activar IDE0130: el test de CA-H030-3 hace lo mismo sin tocar el build.

## Dependencias
Depende de: 029.

## Evidencias
**Exigido**: el test de CA-H030-3 y los existentes en verde.
**Fallo inicial** (lo rellena /dev-story: el test nombra estos cinco archivos):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
