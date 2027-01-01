# Historia 035: Lo excavado que se publica va con su sistema

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h)
> **Estado**: Bloqueada (034)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: segunda mitad de la 034. `PublishedExcavation` es lo último de `Publication` que usa terraformación.
**Qué hace**: pasa a `World/Terraforming`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 (aprobado) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H035-1: el cruce `Publication → World.Terraforming` no existe y se borra de `folder-cycles-baseline.txt`. Con 029 y 031 a 033 hechas, `Publication` no está en ningún círculo.
- [ ] CA-H035-2: sin cambio de comportamiento: batería rápida y lentas de `World` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H035-3: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/World/Terraforming/PublishedExcavation.cs (viene de `Publication/`)
- src/Presentation/View/DugField.cs
- src/Presentation/View/DugHistory.cs
- src/Presentation/View/UndugGround.cs
- src/Presentation/View/DugTrialShapes.cs (solo si le falta el `using`)

## Fuera de alcance
Cambiar lo que se publica.

## Dependencias
Depende de: 034.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
