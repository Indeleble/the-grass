# Historia 052: Las obras tienen su propio mínimo de agua

> **Épica**: terraformacion (congelada: solo defectos con test) · **Estado**: Hecha (2027-01-01) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Rama**: `sesion/r1219-caudal`
> **Origen**: decisión del usuario (2026-12-31) sobre `production/informes/revisiones/caudal-r1219.md` §4
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), reglas 5 y 14 · **ADR**: ADR-0016 (aprobado)

## Problema
Con el río a 0,06 m³/s, el verano lleva 3,5 cm y no llega a los 5 cm de `visible_min_depth_m`: las reglas dejan de ver el río. Bajarlo a 0,02 lo arregla, pero las obras usan ese mismo valor y lo encargado en el cauce en primavera no se acabaría en verano.

## Criterios de aceptación
- [x] CA-H052-1: una obra se para con 70 mm (0,05 + 0,02 de `underwater_hysteresis_m`) y no con 69, aunque el agua se vea desde 20 mm. — `AStockpile_GoesUnderWaterAtTheDepthOfTheWorks`
- [x] CA-H052-2: un corte y un montón puestos en el río con 140 mm siguen parados con 50 y se reanudan con 49 y con 35. — `ACutAndAStockpileOfSpring_WaitUntilTheRiverFallsBelowTheDepthOfTheWorks`
- [x] CA-H052-3: `underwater_min_depth_m` vale 0,05, es obligatorio y admite de 0,01 a 0,2. — `TerraformingDataTests`
- [x] CA-H052-4: `visible_min_depth_m` vale 0,02. — `HydrologyParametersTests`

## Quién usa cada mínimo
- **De las obras** (0,05): cortes, vaciados, montones ya puestos y taludes de cierre de una cancelación. Todos lo leen de `Stockpiles`.
- **Visible** (0,02): dónde nace un montón automático (regla 5; lo corrige la [054](historia-054-el-monton-automatico-no-nace-en-agua-visible.md)), celda «Con agua», orilla verde, barro y corte del cauce, asentamiento inicial. Los caminos (frenar al vadear, desgaste) también, pero no están montados. Beber y regar a mano no están programados; sus especificaciones citan el visible.

## Archivos
Producción: 6 en toda la rama (con el caudal, que solo toca `hydrology.jsonc`).
- `data/water/hydrology/hydrology.jsonc`
- `data/world/terraforming/terraforming.jsonc` y `terraforming.schema.json`
- `src/Simulation/World/Terraforming/TerraformingDefinition.cs`
- `src/Content/TerraformingBinding.cs`
- `src/Simulation/Session/SessionTerraforming.cs`

**No cabe:** quitar el nombre «visible» de lo que ahora es el mínimo de las obras (4 archivos más). Va en la [053](historia-053-el-minimo-de-las-obras-con-su-nombre.md); no cambia el comportamiento.

## Evidencias
**Fallo inicial** (con `visible_min_depth_m` ya a 0,02 y sin el dato nuevo; 6 fallan de 286):
```
AStockpile_GoesUnderWaterAtTheDepthOfTheWorks(depthMm: 69): Assert.Equal() Failure. Expected: False, Actual: True
ACutAndAStockpileOfSpring_…(summerMm: 35) y (49): Assert.Equal() Failure. Expected: 97000, Actual: 100000
Load_AMissingParameter_FailsNamingIt("underwater_min_depth_m"): Assert.True() Failure
Load_AValueOnTheBoundary_IsAccepted("underwater_min_depth_m", 0.01 y 0.2): key not allowed
```

**Verde final**: sobre `dbbf88a9c`. Rápidas de la solución: 3.826 de presentación y 12.260 de simulación pasan, 0 fallan, 1 omitido. Lentas en Release de `Terraforming`, `Content`, `Session`, `SimCli`, `Water` y `Vegetation`: 585 pasan, 5 omitidas y 2 fallan por tiempo con la máquina cargada (`HerbaceousPublisherCostTests`, 19,6 ms de 10; `HerbaceousDayStepCostTests`, 15,3 de 15); repetidas solas pasan las dos (7,2 y 12,3 ms). SimCli con río, `--seed 1`: 12:00 `5a0b7be9894687bc`, 24:00 `be5d36707f9f0b0f`, sin violaciones de conservación.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Las líneas base caducan: renovarlas necesita el sí del usuario.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia el dibujo del agua.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Decisiones propias
- El nombre `underwater_min_depth_m`, junto a `underwater_hysteresis_m`, y su rango, el mismo que el del visible.
- Sin regla que obligue a que el mínimo de las obras sea mayor que el visible: los dos son válidos en cualquier orden.

## Revisión de código
Autorrevisión: el único constructor de `Stockpiles` en `src/` es el de `SessionTerraforming`; `UnderwaterProcess` y `ClosingSurroundings` lo leen de ahí. `StockpileSurplus` también lo leía, por error: hallazgo M2 de la revisión independiente (r1246), cerrado en la 054. El dato entra en el hash del contenido. Revisión independiente: `previa-r1219-caudal.md`.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: solo logica; el usuario acepta cerrarlas.
