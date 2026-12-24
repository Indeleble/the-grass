# Historia 038: Los datos incoherentes de especies y del presupuesto del agua no se aceptan

> **Épica**: registro-de-contenido · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A13 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-394, TD-422 (la parte del presupuesto).
> **Especificación**: `docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md` y la de hidrología (aprobadas) · **ADR**: ADR-0007 (aprobado)
> **Hash**: los datos base cumplen y no cambia nada. Nada visible.

## Defectos comprobados en el código
- `StarterPlantRules.cs:38-52` (`EachSpecies`) no compara `min_water_distance_m` con `max_water_distance_m` ni las dos edades de colocación; el esquema tampoco puede. Una especie invertida no se coloca nunca, sin aviso.
- `WaterCoreBinding.cs:22-48` no cruza `gpu_budget_ms_per_frame` con `storm_gpu_budget_ms_per_frame`.

## Criterios de aceptación
- [ ] CA-H038-1: una especie con distancia mínima al agua mayor que la máxima da un error con su línea y su ID. Hoy falla: carga sin error.
- [ ] CA-H038-2: lo mismo con `min_placement_age_years` > `max_placement_age_years`. Hoy falla igual. Iguales se aceptan en los dos casos.
- [ ] CA-H038-3: `gpu_budget_ms_per_frame` > `storm_gpu_budget_ms_per_frame` da un error con su línea. Hoy falla: carga sin error.
- [ ] CA-H038-4: los datos base cargan con el mismo `data_hash`.

## Puntos de la tanda que NO se sostienen (se quitan)
- **TD-393**: ya está comprobado en `RoadTypeValidator.cs:43-46` (registrado en `BaseGameContent.cs:166`). Cerrar como obsoleta.
- **TD-395**: la especie y el mapa leen esos volúmenes con `TryVolume` (`SpeciesBinding.cs:53`), que rechaza lo que no sea múltiplo de 1 cm³ (`QuantityConverter.cs:218-222`): en una partida que carga, truncar no puede diferir. Cerrar como obsoleta.
- **TD-422, subpasos**: `activation_period_substeps` 8 > `min_substeps` 2 en los datos base y es legítimo; no hay invariante que exigir. Cerrar esa mitad.

## Archivos (2)
`src/Content/StarterPlantRules.cs`, `src/Content/WaterCoreBinding.cs`. `MapGenerationRules.cs` y `SpeciesBinding.cs` no hacen falta.

## Dependencias
Ninguna. La tanda B11 va después.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: solo validación)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
