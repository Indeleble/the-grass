# Historia 042: Acceso público mínimo al agua para el solver de GPU

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-HID042-1 (estado en bloque): `WaterState` copia a un búfer del llamante y carga desde él la lámina (`int`), los caudales por sus bits (`int` o `uint` de 32 bits, sin pasar por `double`) y los restos por cara (`int`). Copiar, cargar en otro `WaterState` y volver a copiar da los mismos bits; un caudal NaN o infinito se rechaza al cargar como en `SetFlow`, y un agua negativa como en `SetWater`. Un búfer de longitud distinta de la del mapa se rechaza.
- [x] CA-HID042-2 (coeficientes): un tipo público, `WaterKernelCoefficients`, se construye desde `WaterSolverParameters` y el número de subpasos y da, ya calculados en `double`, el Δt del subpaso, el factor de fricción, θ, la profundidad por unidad, el lado de la celda, las unidades por m³, el reparto del donante, la escala del resto (2³⁰), el límite de la raíz cúbica, las unidades por unidad de cota y `lamina_minima` en unidades enteras (el mismo umbral de la 040). `SurfaceFlux` y `CpuWaterSolver` los leen de ahí: no queda ninguna copia de esas constantes en otra clase.
- [x] CA-HID042-3 (sin cambio de resultado): con los coeficientes leídos del tipo nuevo, el hash por paso de los tests de la gemela (004, 006, 013, 040) no cambia.
- [x] CA-HID042-4 (resumidor): una función pública resume un `WaterState` con su fondo y devuelve los `ChunkWater` de cada trozo (volumen, celdas mojadas, lámina máxima y superficie máxima). Es la misma que usa la gemela al cerrar el paso: aplicada a `ExportState()` tras un paso, da los mismos campos que el resumen de ese paso.
- [x] CA-HID042-5 (peticiones del paso): una función pública da, para una `WaterStepInput`, las peticiones de extracción y traslado agrupadas por celda en el orden canónico de `WaterSources` (con su posición en la entrada y si son traslado), y las llegadas agrupadas por celda de destino en el orden de `Apply` (descargas de traslados, aportes, río). `WaterSources.Apply` usa esa misma función.
- [x] CA-HID042-6: el test de arquitectura sigue en verde: `Simulation` no referencia Godot y no gana `InternalsVisibleTo` para `TheGrass.WaterGpu`.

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
**Comprobado contra main (2026-12-13, r96-agua)**: 040 integrada y 043 hecha en esta rama; `RemainderScale` ya no está en `SurfaceFlux` sino como `Scale` de `FaceCarry` (043), que ahora la lee de `WaterKernelCoefficients`. Sin más cambios de referencias ni de archivos.
**Fallo inicial** (e3f8dc32, con esqueletos que lanzan `NotImplementedException`): `--filter "FullyQualifiedName~WaterPublicAccessTests"` → 14 de 15 fallan por `NotImplementedException`; pasa solo la huella de CA-HID042-3, fijada a propósito con el código de antes de mover los coeficientes (14 496 041 918 398 448 261).
**Corrección del test** (0eed1a25): el orden esperado de las peticiones estaba mal (sistema antes que solicitante en el orden canónico); se corrigió en un commit de test aparte.
**Verde final** (1cd3af20): build sin warnings y formato limpio; rápidas `--filter "Category!=Slow"`: Simulation 7001/7001 y Presentation 1186/1186; lentas de Water (`Category=Slow&FullyQualifiedName~Water`): 17/17 en 7 min 51 s.
**Decisión de implementación**: el acceso en bloque usa arrays (`int[]`, `uint[]`, `int[]`) y `Buffer.BlockCopy` para los bits del caudal: `MemoryMarshal.Cast<float, uint>` sobre un `Span` lo rechaza el test de arquitectura (uso de `System.Single` fuera de almacenar). `[PREGUNTA: aplicada la recomendada: arrays en lugar de Span]`
**Hash (CA-HID042-3)**: la huella fijada y los tests de determinismo de la gemela (004, 006, 013, 040) siguen en verde; el hash no cambia.

## Dependencias
- Depende de: 040 (en curso, 2026-12-13; se da por hecha) y 043 (pendiente), y 015 (implementada). Los tres tocan `SurfaceFlux.cs`, `WaterState.cs` o `CpuWaterSolver.cs`; no a la vez.
- Conflictos: 041 (`CpuWaterSolver.cs`, `WaterSources.cs`); no a la vez, en cualquier orden.
- Desbloquea: 029 (el adaptador lee y carga el estado y los coeficientes por aquí), 029d (peticiones agrupadas) y 029c (resumidor).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (El hash no debe cambiar: CA-HID042-3.) Sin soak: el agua no está montada en `GameSession` (018 sin integrar), el hash de SimCli no depende de este código; desviación anotada.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WaterKernelCoefficients.cs, WaterState.cs, SurfaceFlux.cs, CpuWaterSolver.cs, WaterChunkSummarizer.cs, WaterSources.cs, WaterPublicAccessTests.cs
Comprobaciones: build 0 warnings, formato limpio, rápidas y lentas de Water en verde. ADR-0001, ADR-0004 y ADR-0012: COMPLIANT (los caudales cruzan como bits; nada nuevo exento de `float`; carga atómica con las mismas validaciones que `SetFlow` y `SetWater`). Arquitectura: CLEAN, sin `InternalsVisibleTo` nuevo. TDD: test (e3f8dc32) antes que la implementación (1cd3af20).
1. `WaterSubstepPlanner` calcula su propio lado de celda (`GridResolve.CellSizeMm × 0,001`) en vez de leer `WaterKernelCoefficients.CellSideMetres` — Consecuencia: si cambia el lado de celda, el planificador y el núcleo podrían divergir sin que falle nada — Propuesta: deuda (disparador: próxima historia que toque `WaterSubstepPlanner.cs`; esta no lo tocaba por su lista de archivos).
2. `WaterSources.Apply` reparte ahora por grupos (listas y un `SortedDictionary` por paso, no por subpaso) — Consecuencia: algo más de asignación por paso con muchas peticiones — Propuesta: medir con SimCli cuando el agua esté montada (018).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
