# Historia 074: IWorldReaders, por encima de los sistemas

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). Tras la 065, ningún sistema usa `IWorldReaders`: solo la raíz y Presentation.
**Qué hace**: `IWorldReaders` pasa a `Preview/Captures`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H074-1: los cruces `Preview → Roads`, `Preview → World/Terraforming`, `Preview → World/Terrain` y `Session → Preview` no existen y se borran de `folder-cycles-baseline.txt`; no aparece ningún par nuevo.
- [ ] CA-H074-2: `ReadOnlyReadersTests` sigue recorriendo todos los contratos de lectura, con el `namespace` nuevo.
- [ ] CA-H074-3: sin cambio de comportamiento: batería rápida y lentas de `Preview`, `Roads`, `World` y `Session` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H074-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/Preview/Captures/IWorldReaders.cs (viene de `Preview/`)
- src/Simulation/Session/SessionRoads.cs (sobra un `using`)
- src/Presentation/Tools/PreviewQuery.cs (`using`)
- src/Presentation/Tools/TerrainConfirmation.cs (`using`)
- src/Presentation/Tools/TerrainPlanController.cs (sobra un `using`)

`RoadPlanController` y `DitchPreview` ya tienen el `using` y conservan el de `Preview`.

## Fuera de alcance
Lo que queda de acequias en `Preview` (075).

## Dependencias
Depende de: la nota al ADR-0016, 065 y 073.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
