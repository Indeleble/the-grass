# Historia 053: El mínimo de agua de las obras, con su nombre en el código

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: XS
> **Origen**: historia 052, que no lo hace por el tope de 6 archivos de la rama
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 14 · **ADR**: ADR-0016 (aprobado)

## Problema
Desde la 052 las obras tienen su mínimo, `UnderwaterMinDepthM`, pero el código lo sigue llamando «visible». `Stockpiles` y `CellExtractionQuery` lo reciben aparte de los parámetros que ya lo llevan: quien monte la extracción puede pasarle por error el de hidrología (0,02).

## Criterios de aceptación
- [ ] CA-H053-1: `Stockpiles` y `CellExtractionQuery` toman el mínimo de `TerraformingParameters`, sin el parámetro `visibleMinDepthM`. Fallo inicial: un test de `CellExtractionQuery` con `UnderwaterMinDepthM` cambiado.
- [ ] CA-H053-2: ni los nombres ni los comentarios de `World/Terraforming` llaman «visible» o «seen as water» a ese mínimo (`VisibleDepthMm`, `EntersWaterAtMm`).
- [ ] CA-H053-3: el hash de SimCli no cambia.

## Archivos
Producción: 5.
- `src/Simulation/World/Terraforming/Stockpiles.cs`
- `src/Simulation/World/Terraforming/CellExtractionQuery.cs`
- `src/Simulation/World/Terraforming/StockpileSurplus.cs`
- `src/Simulation/World/Terraforming/UnderwaterProcess.cs`
- `src/Simulation/Session/SessionTerraforming.cs`

## Dependencias
Tras la 052. Va antes de que minería monte la extracción de celdas. Comparte `StockpileSurplus.cs` con la 051: no van a la vez.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
