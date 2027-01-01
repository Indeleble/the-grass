# Historia 073: La captura del mundo, en su carpeta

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
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). Con la 069 a la 072 hechas, todo lo que lee `WorldCapture` está ya en `Preview/Captures`.
**Qué hace**: `WorldCapture.cs`, con los tipos de sus trozos y objetos, pasa a `Preview/Captures`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D7 y D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H073-1: el archivo declara `TheGrass.Simulation.Preview.Captures`; ningún archivo de `Preview/` usa esa carpeta. El cruce `Preview → Publication` no existe y no aparece ningún par nuevo en `folder-cycles-baseline.txt`.
- [ ] CA-H073-2: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `Session` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H073-3: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/Preview/Captures/WorldCapture.cs (viene de `Preview/`)
- src/Presentation/Tools/CaptureBuilder.cs (`using`)
- src/Presentation/Tools/RegionMirror.cs (`using`)
- src/Presentation/Tools/RoadPlanController.cs (`using`)
- src/Presentation/Tools/TerrainPlanController.cs (`using`)

`DitchPreview` tiene el `using` desde la 069, y `SessionRoads`, desde la 071.

## Fuera de alcance
Partir `WorldCapture.cs`.

## Dependencias
Depende de: la nota al ADR-0016, 033 y 034 (tocan `WorldCapture.cs`) y 072.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
