# Historia 055: Una acequia no es mayor que su celda

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH11
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: `sesion/r1238-031-032`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (creada e implementada)

## Contexto
Hallazgo de la [032](historia-032-uniones-de-acequias-con-agua.md): un trazo en zigzag da a sus caras más largo del que cabe en la celda. Una cruz de 1 m llegaba a 98.800 cm² en una celda de 40.000, y guardaba más agua de la que cabe.
**ADR**: ADR-0020 (aprobado), D1. El tope acota su fórmula de superficie en planta: la nota la escribe la principal.

## Criterios de aceptación
- [x] La superficie en planta de la acequia de una celda no pasa de los 40.000 cm² de la celda, en uniones y en extremos. — `Junction_IsNeverLargerThanItsCell`, `EndCell_IsNeverLargerThanItsCell`
- [x] Lo mismo con trazos construidos por `ditches.build`. — `AWeavingCross_IsBuiltWithAJunctionNoLargerThanItsCell`
- [x] Los trazos normales no cambian: por debajo del tope, la fórmula es la de antes (filas de 200 y 266 cm del primer test). La cruz de 1 m con caras de 2 m mide justo 40.000.
- [x] La gemela y la GPU usan el mismo valor: las dos lo leen de `DitchCells` (`GpuChannelRecords` lo empaqueta). El arnés de canales sigue en verde.

## Solución
El tope va en `DitchCells`, no en la validación de `ditches.build`: es una línea, no rechaza ningún trazo y vale también para las acequias ya guardadas, porque la zanja se deriva de las caras.

## Archivos
Producción: 2 (`src/Simulation/Water/DitchCells.cs`, `DitchLevel.cs`). Tests: `DitchCellsTests.cs`, `DitchJunctionTests.cs`.

## Qué cambia en el hash
Nada sin acequias ni con trazos normales. Con una celda que pasara del tope, sí cambia.

## Evidencias
**Fallo inicial** (`dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~DitchCellsTests|FullyQualifiedName~AWeavingCross"`): 7 fallos, todos `Assert.Equal() Expected: 40000`; `Actual: 40050`, `45000`, `76650` (uniones), `50000` (extremo) y `52200`, `77600`, `98800` (trazos construidos).
**Verde final**: los mismos tests pasan.
- Rápidas de `TheGrass.sln`: 3.975 + 12.263 pasan, 1 omitido. Lentas en Release: `Water`, 152 pasan y 6 omitidos (uno es el de la 054); `Session`, `SimCli` y `HydraulicWorks`, 69 pasan.
- Arnés de GPU: los 46 casos de canales, PASS. Ninguno tiene una celda que llegue al tope: la GPU recibe el valor ya acotado.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `53c88b320adbd892` y 24:00 `0c6d60f624eafa2c`, sin cambios.

## Revisión de código
Sin revisión propia. Pendiente de la revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (hash con río sin cambios; el soak, por tanda, la principal)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
