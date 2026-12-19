# Historia 048: Al cargar una partida, el agua ve las obras guardadas

> **Épica**: hidrología · **Estado**: Lista (prioridad: serio; bloquea construir sobre guardado y obras con agua: 047, 033b, 034b) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: hallazgo S1 (serio) de `2026-12-19-hidrologia-revision-independiente.md` (r354): `CpuWaterSolver.cs:84` (`_bed` solo se rellena en el constructor) y `:111-126` (`Load` copia el agua, no el lecho); igual en `src/WaterGpu/GpuWaterSolver.cs:63,106`; `SessionWater.cs:44` construye el solver con `BedOf(terrain)` al montar; `SessionLoad.cs:44` monta el valle de la semilla y luego importa las secciones; `TerrainGridSaving.cs:37-55` carga ediciones «sin anotar cambios»; `WaterSaving.cs:124` (`RebuildDerived`) no hace nada.
> **Especificación**: `agua/hidrologia` (aprobada) · **ADR**: ADR-0029 (criterio 4: guardar y cargar da el mismo hash), TR-guardado-002

## Criterios de aceptación
- [ ] CA-H048-1 (test primero, `SessionContinuityTests`): cavar una zanja en una celda que moja el río, guardar, cargar, y comparar hash y lámina de agua N pasos después con la partida que no se guardó: iguales. Hoy falla (el test guarda siempre antes de editar el terreno y por eso no lo veía).
- [ ] CA-H048-2: tras la carga, el primer `water.inputs` emite como `ElevationEdits` las celdas cuyo lecho efectivo difiere del generado (`RebuildDerived` deja pendiente esa emisión), sin cambiar `IWaterSolver`; sirve igual a CPU y GPU.
- [ ] CA-H048-3: una partida sin obras no emite nada extra y su hash del día 1 no cambia (`b8dd4e089ab7259d` / `85298827815ebb70`).
- [ ] CA-H048-4: levantar un obstáculo (cota por encima de la generada) también queda cubierto.

## Archivos
Producción: ≤ 4 propuestos por la revisión (`WaterSaving.cs`, `WaterProcesses.cs` y, si hace falta exponer las celdas editadas, `TerrainGrid*.cs`). Recontar contra `main`; si salen más de 5, partir.

## Dependencias
Depende de: 007, 008, 015, 016, 029f (hechas). Registro: `hallazgos-abiertos.md` (r354). Bloquea: 047, 033b, 034b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
