# Historia 042: Acceso público mínimo al agua para el solver de GPU

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada — espera a la 043 (la 040 está en curso y se da por hecha)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-042-acceso-publico-del-agua
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: ninguna nueva (`src/Simulation/Water/` ya existe).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: revisión previa de la equivalencia GPU (`production/informes/revisiones/gpu-equivalencia-2026-12-13.md`, B1 e I3)
**Requisitos**: TR-agua-002, TR-agua-003
**ADR**: ADR-0001 — Método del agua (aprobado), D4, D13; ADR-0004 — Cantidades exactas y números deterministas (aprobado); ADR-0012 — Guardado y carga (aprobado), «Determinismo»
**Resumen del ADR**: la gemela y la GPU usan la misma aritmética y el mismo estado; el estado se exporta y se carga sin cambios.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0004 2026-11-30; ADR-0012 2026-12-02
**Decisión**: D39 del 2026-12-12 (`production/informes/decisiones-2026-12-12.md`): superficie pública mínima en `Simulation`, en una historia previa a la 029. No se abren los internos a `TheGrass.WaterGpu`.
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-13)**: `WaterState.RemainderAt` y `SetRemainder` son `internal`; `FlowAt` y `SetFlow` pasan por `double`; `SurfaceFlux`, `WaterChunkSummarizer` y `WaterSources` son `internal`; las constantes del núcleo (`Gravity`, `UnitDepthMetres`, `DonorShare`, `RemainderScale`, `CubeRootLimit`, `UnitsPerElevationUnit`) son privadas o internas.

## Criterios de aceptación
- [ ] CA-HID042-1 (estado en bloque): `WaterState` copia a un búfer del llamante y carga desde él la lámina (`int`), los caudales por sus bits (`int` o `uint` de 32 bits, sin pasar por `double`) y los restos por cara (`int`). Copiar, cargar en otro `WaterState` y volver a copiar da los mismos bits; un caudal NaN o infinito se rechaza al cargar como en `SetFlow`, y un agua negativa como en `SetWater`. Un búfer de longitud distinta de la del mapa se rechaza.
- [ ] CA-HID042-2 (coeficientes): un tipo público, `WaterKernelCoefficients`, se construye desde `WaterSolverParameters` y el número de subpasos y da, ya calculados en `double`, el Δt del subpaso, el factor de fricción, θ, la profundidad por unidad, el lado de la celda, las unidades por m³, el reparto del donante, la escala del resto (2³⁰), el límite de la raíz cúbica, las unidades por unidad de cota y `lamina_minima` en unidades enteras (el mismo umbral de la 040). `SurfaceFlux` y `CpuWaterSolver` los leen de ahí: no queda ninguna copia de esas constantes en otra clase.
- [ ] CA-HID042-3 (sin cambio de resultado): con los coeficientes leídos del tipo nuevo, el hash por paso de los tests de la gemela (004, 006, 013, 040) no cambia.
- [ ] CA-HID042-4 (resumidor): una función pública resume un `WaterState` con su fondo y devuelve los `ChunkWater` de cada trozo (volumen, celdas mojadas, lámina máxima y superficie máxima). Es la misma que usa la gemela al cerrar el paso: aplicada a `ExportState()` tras un paso, da los mismos campos que el resumen de ese paso.
- [ ] CA-HID042-5 (peticiones del paso): una función pública da, para una `WaterStepInput`, las peticiones de extracción y traslado agrupadas por celda en el orden canónico de `WaterSources` (con su posición en la entrada y si son traslado), y las llegadas agrupadas por celda de destino en el orden de `Apply` (descargas de traslados, aportes, río). `WaterSources.Apply` usa esa misma función.
- [ ] CA-HID042-6: el test de arquitectura sigue en verde: `Simulation` no referencia Godot y no gana `InternalsVisibleTo` para `TheGrass.WaterGpu`.

## Notas de implementación
- La exención de `float` del manifiesto cubre `WaterState` por nombre; el acceso en bloque no añade ningún tipo exento: los caudales salen como bits enteros.
- Lo que hay que exponer es lo mínimo para que el adaptador no derive nada: si un coeficiente no lo usa el núcleo de la GPU, no se añade.
- Acceso en bloque sin comprobación por celda: una llamada por búfer (4 M de celdas y 8 M de caras a 4 km).
- La 043 (acarreo entero) va antes: cuando esta historia mueve las constantes al tipo nuevo, la fórmula del resto ya es la definitiva y el hash de CA-HID042-3 es el de después de la 043.

- **Constantes que leen otras clases (comprobado, 2026-12-13):** `WaterSubstepPlanner` usa `SurfaceFlux.Gravity` y `WaterSettlingStart` usa `CpuWaterSolver.UnitsPerElevationUnit`. El valor pasa a `WaterKernelCoefficients` y en `SurfaceFlux` y `CpuWaterSolver` queda un alias que lo referencia: no es una copia y esos dos archivos no se tocan.

## Fuera de alcance
- El proyecto `src/WaterGpu` y todo lo de GPU (029, 029d, 029b, 029c).
- Cambiar la aritmética del núcleo (043).

## Archivos
- src/Simulation/Water/WaterState.cs
- src/Simulation/Water/WaterKernelCoefficients.cs (nuevo)
- src/Simulation/Water/SurfaceFlux.cs
- src/Simulation/Water/CpuWaterSolver.cs
- src/Simulation/Water/WaterChunkSummarizer.cs
- src/Simulation/Water/WaterSources.cs
- tests/Simulation.Tests/Water/WaterPublicAccessTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 040 (en curso, 2026-12-13; se da por hecha) y 043 (pendiente), y 015 (implementada). Los tres tocan `SurfaceFlux.cs`, `WaterState.cs` o `CpuWaterSolver.cs`; no a la vez.
- Conflictos: 041 (`CpuWaterSolver.cs`, `WaterSources.cs`); no a la vez, en cualquier orden.
- Desbloquea: 029 (el adaptador lee y carga el estado y los coeficientes por aquí), 029d (peticiones agrupadas) y 029c (resumidor).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no debe cambiar: CA-HID042-3.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
