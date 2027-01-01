# Historia 071: Los lectores de obras de la captura, en su carpeta

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1g)
> **Estado**: Bloqueada (062, 034, 070)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: propuesta de la 036 (`production/informes/revisiones/propuesta-036-lectores-de-la-vista-previa-2027-01-01.md`). `CaptureReaders` junta los lectores de la captura; ya nadie de `Preview` lo usa.
**Qué hace**: `CaptureReaders`, `CaptureEarthworksReader`, `CaptureStores` y `CaptureWorkOrderSites` pasan a `Preview/Captures`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D8 y su nota de 2027-01-01 (por aprobar) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H071-1: los cuatro declaran `TheGrass.Simulation.Preview.Captures`; ningún archivo de `Preview/` usa esa carpeta. El cruce `Preview → MapGeneration` se borra de `folder-cycles-baseline.txt` y no aparece ningún par nuevo.
- [ ] CA-H071-2: sin cambio de comportamiento: batería rápida y lentas de `Preview` y `Session` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H071-3: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Preview/Captures/CaptureReaders.cs (viene de `Preview/`)
- Preview/Captures/CaptureEarthworksReader.cs (viene de `Preview/`)
- Preview/Captures/CaptureStores.cs (viene de `Preview/`)
- Preview/Captures/CaptureWorkOrderSites.cs (viene de `Preview/`)
- Session/SessionRoads.cs (`using`)

## Fuera de alcance
Los lectores de red y de terreno (072).

## Dependencias
Depende de: la nota al ADR-0016, 062, 034 (obras publicadas) y 070.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
