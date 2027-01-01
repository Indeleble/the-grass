# Historia 061: Los caminos definen lo que leen del agua y de los obstáculos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Bloqueada (nota ADR-0016)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `Preview/IWorldReaders.cs` define contratos que solo usan las reglas de caminos.
**Qué hace**: `IRoadWaterReader`, `IRoadObstacleReader` y `DeckObstacle` pasan, tal cual, a `Roads`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H061-1: los tres tipos están en `Roads`, con el mismo nombre, miembros y comentarios; la cifra de `Roads → Preview` en `folder-cycles-baseline.txt` baja y no aparece ningún cruce nuevo.
- [ ] CA-H061-2: sin cambio de comportamiento: batería rápida y lentas de `Roads` y `Preview` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H061-3: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Roads/IRoadSiteReaders.cs (nuevo; sale de `Preview/IWorldReaders.cs`)
- Preview/IWorldReaders.cs
- Roads/RoadObstacles.cs (sobra el `using`)
- Roads/FootbridgePlan.cs (sobra el `using`)
- Roads/RoadSectionsAgain.cs (sobra el `using`)

Los demás usuarios de `Roads` siguen necesitando `Preview` por `PlanEvaluation`.

## Fuera de alcance
Los contratos de terraformación (062) e `IWorldReaders` (063 y 074).

## Dependencias
Depende de: la nota al ADR-0016 y 060.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
