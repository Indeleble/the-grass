# Historia 012a: Subpasos con acequias en la GPU: `MaxChannelDepth` y el mismo N

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4 (GPU)
> **Estado**: Lista (tras 010, 011 y 012)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1137: hondos de 1 m y río poco hondo; r685: partida de la 012 por la revisión previa)

## Contexto
**Origen**: la 012 se pasaba de 5 archivos al contar `GpuWaterSolver.cs` y `GpuWaterSummary.cs`. Esto es la GPU de lo que la 010 hace en la gemela. Núcleo y sombreador: lo revisa `godot-shaders-specialist` antes de `Implementada`.
**Especificación**: `agua/obras-hidraulicas` (aprobada), caso límite 17.
**Pruebas**: CA-23 (en la GPU).
**ADR**: ADR-0020 (aprobado), D4 y nota del 2026-12-04; ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: `RenderingDevice`, GLSL de cálculo

## Criterios de aceptación
- [ ] `water_summary.glsl` da `MaxChannelDepth` igual que la gemela (entero de 0,1 mm). Test antes en el arnés (aserción que falla: un trozo con una celda de zanja con 0,2 m de agua da 0 en la GPU y 2.000 en la gemela).
- [ ] `GpuWaterSummary` lee el campo y el solver pasa al planificador de la 010 el largo de cara de canal más corto; el planificador recibe el mismo N con los dos solvers (test de paridad en el arnés).
- [ ] Frontera: con el río más hondo, N igual con los dos solvers e igual a N₁; y con el resumen de R pasos atrás que lee el solver de GPU tras cargar una partida, el mismo N que la gemela.
- [ ] **Acequia más honda que el río** (el caso normal del valle, con 2–10 cm de agua en el cauce): con una acequia de 1 m de hondo llena, N igual con los dos solvers y del orden de 157, frente a los 28–50 del río solo `[cálculo]`. Se mide el coste del agua en la GPU en el valle: ≤ 4 ms por fotograma (`gpu_budget_ms_per_frame`); si no cabe, se para y se dice, sin tocar el planificador.
- [ ] Sin acequias, N y el arnés de hoy no cambian.

## Archivos
Producción: 3 (≤ 5).
- src/WaterGpu/water_summary.glsl
- src/WaterGpu/GpuWaterSummary.cs
- src/WaterGpu/GpuWaterSolver.cs
Tests: `tests/WaterGpu.Harness/`.

## Fuera de alcance
- El paso (012) y la lámina (012b) en la GPU.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los tres.

## Qué cambia en el hash, la huella y el soak
Con acequias, el número de subpasos de la GPU. Sin ellas, nada.

## Dependencias
- Depende de: 010, 011, 012.
- Desbloquea: 016.
- En serie con: 012b (las dos tocan `GpuWaterSolver.cs`).

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde; el test antes que la implementación; revisión de `godot-shaders-specialist`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
