# Historia 012a2: Una sola constante de lado de celda para los sombreadores del agua

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4 (GPU)
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1164-subpasos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-30 (r1164: arreglo del hallazgo 2 de la revisión r1165)

## Contexto
**Origen**: hallazgo 2 de `previa-r1164-subpasos.md`. `GpuWaterSummary` y `GpuWaterCore` tenían cada uno su `CellSideCm`, y las dos alimentan la misma función de `water_ditch.glsl`: si una cambiaba, el resumen y el núcleo discrepaban. No cabía en la 012a (séptimo archivo) y va en su rama por «Antes de integrar, todo lo solucionable», punto 3.
**Especificación**: `agua/obras-hidraulicas` (aprobada), caso límite 17.
**Pruebas**: CA-23 (en la GPU).
**ADR**: ADR-0020 (aprobado), D4; ADR-0001 (aprobado), D11 y D13.
**Ensamblados**: WaterGpu · **APIs de Godot**: ninguna nueva

## Criterios de aceptación
- [x] `src/WaterGpu` tiene una sola constante del lado de celda en centímetros para sus sombreadores, en `GpuCompute`; la usan el núcleo y el resumen.
- [x] El comportamiento no cambia: los casos del arnés del núcleo, del resumen y de las acequias siguen pasando.

## Archivos
Producción: 3.
- src/WaterGpu/GpuCompute.cs
- src/WaterGpu/GpuWaterCore.cs
- src/WaterGpu/GpuWaterSummary.cs

Tests: ninguno nuevo.

## Fuera de alcance
- Las conversiones parecidas que `main` ya tenía en `DitchLevel.cs`, `WorkOrderValidation.cs`, `GpuChannelRecords.cs` y `TerrainEditor.cs` (la revisión no las exige aquí).

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 012a (misma rama).
- Desbloquea: ninguna.

## Evidencias
**Tipo**: Integración · **Exigido**: arnés en verde.
**Fallo inicial**: no hay. Es un refactor sin cambio de comportamiento: el valor (200) es el mismo antes y después, y lo cubren los casos que ya existían.
**Verde final** (2026-12-30, RTX 4070 Laptop, `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <lista>`): pasan `channel-summary-depth`, `channel-substeps-deep-ditch`, `channel-substeps-deep-river`, `channel-substeps-loaded`, `summary-equals-twin`, `summary-films`, `summary-served`, `twin-004`, `twin-006`, `twin-013`, `channel-water-tank`, `channel-water-straight0`, `channel-water-straight45`, `channel-water-flooded`, `channel-water-river` y `channel-valley-cost`.

## Revisión de código
Repaso de la propia sesión, sin defectos abiertos. Falta el repaso independiente de la rama.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
