# Historia 051: Subpasos al abrir una boca: la acequia nueva cuenta desde el paso en que se construye

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: En curso
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1176-subpasos-boca
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (creada; decisión del usuario)

## Contexto
**Origen**: decisión del usuario (2026-12-30): antes de poder trazar acequias, el agua se calcula más fino mientras la acequia se llena. Fuente: `production/informes/revisiones/previa-r1159-boca.md` (revisión de la 037).
**Especificación**: `agua/obras-hidraulicas` (aprobada).
**ADR**: ADR-0020 (aprobado), D4 y nota del 2026-12-30.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué pasa hoy (medido en la revisión, 50 caras, zanja a ras de suelo)
El planificador usa el resumen de 8 pasos atrás, que aún no trae la acequia recién construida, así que sus caras cortas no cuentan.

| Ancho × hondo | Cara | Hoy: litros fuera | Con los subpasos de la acequia llena |
|---|---|---|---|
| 1 × 0,9 | 1,41 m | 412 | 353 |
| 1 × 0,9 | 1 m | 11.460 | 197 |
| 0,5 × 0,5 | 1,41 m | 88 | 58 |
| 0,5 × 0,5 | 1 m | 112 | 41 |

## Criterios de aceptación
- [ ] Desde el paso en que se añade una cara de acequia y hasta que el resumen la trae, el planificador cuenta su largo y el hondo que puede llegar a tener. Test antes en `ChannelMouthTests` (aserción que falla: con caras de 1 m y 1 × 0,9 salen más de 300 L fuera).
- [ ] Litros fuera: 300 L como mucho con 1 × 0,9 y 1 m; 400 L con 1,41 m; 60 L con 0,5 × 0,5 y 1 m.
- [ ] Pasados esos pasos, los subpasos son los de hoy. Sin acequias, N, el hash y el arnés no cambian.
- [ ] Determinismo al guardar y cargar en mitad de esos pasos: mismo hash que sin guardar.
- [ ] El mismo N con la gemela y con la GPU (caso del arnés).
- [ ] Se mide, sin implementarlo, cuánto bajan los litros con un margen extra de velocidad solo en esos pasos, y lo que cuesta. Si compensa, se propone como historia aparte.

## Archivos
Producción: 3 o 4 (≤ 5).
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterSubstepPlanner.cs
- src/Simulation/Water/WaterSaving.cs
Tests: `tests/Simulation.Tests/Water/`; `tests/WaterGpu.Harness/`.

## Fuera de alcance
- La difusión y los subpasos en las acequias ([049](historia-049-la-difusion-y-los-subpasos-en-las-acequias.md)).
- El coste de un paso de agua en la GPU (046b de hidrología).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los de arriba.

## Qué cambia en el hash, la huella y el soak
Solo en partidas con acequias. Cambia el formato de la sección de agua del guardado si hay que guardar los pasos pendientes.

## Dependencias
- Depende de: 037 y 038.
- Desbloquea: 040.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial**: `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~ChannelMouthTests|FullyQualifiedName~ChannelNewFace"`: 5 fallan.
- `ADitchOfShortFacesJustOpened_HardlySpills`: `Range (0 - 300), Actual 11459,5`; `(0 - 400), 411,7`; `(0 - 60), 112,4`.
- `ANewFace_CountsItsDepth_UntilTheSummaryBringsIt`: `Expected [2, 263, 263, 263, 2], Actual [2, 2, 2, 2, 2]`.
- `AStepTheSolverRejects_LeavesTheFaceAsNew`: `Expected [263], Actual [2]`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
