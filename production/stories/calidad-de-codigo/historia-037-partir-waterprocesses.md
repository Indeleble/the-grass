# Historia 037: Partir WaterProcesses y separar su formato de guardado

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-H4)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor puro)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `WaterProcesses.cs` tiene 772 líneas. `WaterRequests` (337) junta la cola, las reglas de fusión y el guardado (`WriteState` `:420`, `ReadState` `:480`).
**Qué hace**: primero mueve cada clase grande a su archivo; después separa `WaterRequestsFormat`. Dos commits.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0001, ADR-0002 y ADR-0012 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H037-1: `WaterProcesses.cs` queda con `WaterProcesses` y sus procesos; `WaterRequests` y `WaterChannelEdits`, cada una en su archivo. El primer commit solo mueve.
- [ ] CA-H037-2: `WaterRequestsFormat` lee y escribe los bytes; `WaterRequests` no llega a 300 líneas.
- [ ] CA-H037-3: los bytes de la sección guardada son iguales: se compara el hash de un guardado con peticiones pendientes, hecho con `main` y con la rama.
- [ ] CA-H037-4: sin cambio de comportamiento: batería rápida y lentas de `Water` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H037-5: commits solo `refactor(...)`; las entradas de `size-baseline.txt` bajan o se borran.

## Archivos
Contados sobre el código (2027-01-01), 4 de producción (`src/Simulation/Water/`):
- WaterProcesses.cs
- WaterRequests.cs (nuevo)
- WaterRequestsFormat.cs (nuevo)
- WaterChannelEdits.cs (nuevo, con `LoadedEdits`)

## Fuera de alcance
Los solucionadores (`CpuWaterSolver`, `GpuWaterSolver`).

## Dependencias
Ninguna de esta épica. Conviene antes de las muchas que tocan el archivo: acequias 003, 009, 021 y 034; hidrología 027, 033b, 033d, 034b, 037, 038 y 046b. Nunca a la vez que una de ellas.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- CA-3: un test previo, en verde con el código de `main`, fija el hash de un guardado con peticiones pendientes de los cuatro tipos; CA-5 admite ese commit `test(...)`.
- `WriteState` y `ReadState` quedan como línea de paso para seguir en 4 archivos; el formato va en métodos de 30 líneas o menos.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, `Water -> World/Terrain` de 42 a 45. En `size-baseline.txt` se borran `WaterRequests 326`, `ReadState 36` y `WriteState 47`.

## Evidencias
**Exigido**: los tests existentes en verde y los hashes.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
