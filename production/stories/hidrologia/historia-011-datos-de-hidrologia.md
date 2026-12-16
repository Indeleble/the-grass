# Historia 011: Datos de hidrología y validación

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r57-hidrologia
> **Versión del manifiesto**: 2026-12-12b (implementada con 2026-12-08b)
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** para crear `data/water/hydrology/` (y `src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), sección Parámetros
**Pruebas**: `pruebas.md` (en borrador), CA-24, CA-33
**Requisitos**: TR-agua-010
**ADR**: ADR-0007 — Datos y esquema (aprobado); ADR-0013 (aprobado), D2, D5
**Resumen del ADR**: JSONC con JSON Schema, validado al arrancar y convertido a estructuras tipadas.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Content, Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: unidad en el nombre; `x-flow` en las tasas y duraciones.
- Prohibido: parámetros de `mundo/clima` duplicados aquí; hidráulica por sustrato (historia 017).
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] `hydrology.jsonc` carga los parámetros de la tabla de la especificación (menos los de sustrato, vegetación y clima), con su valor y su rango; fuera de rango se rechaza nombrando el parámetro y en el límite se acepta (CA-24). — `BaseData_Parameters_…`, `Load_ParameterAtTheEdgeOfItsRange_…`, `Load_ParameterOutOfItsRange_…`, `Load_WithoutAParameter_…`
- [x] Incluye los de ADR-0013: `moisture_substeps_per_natural_day` (4) y `moisture_lead_steps` (20). — `BaseData_Parameters_…`
- [x] Restricciones: `factor_anio_seco` < 1 < `factor_anio_humedo`; algún caudal > 0; `dias_estables` < `dias_max`; `histeresis_inundacion` < `margen_inundacion`; `dias_pico_crecida` ≤ `dias_por_estacion` − 1 (CA-33). — las dos primeras por rango; el resto, `Load_AllInflowsAtZero_…`, `Load_StableDays_…`, `Load_FloodHysteresis_…`, `Load_FloodPeakDays_…`
- [x] Los nombres en inglés se listan en el informe para el glosario. — abajo, «Nombres nuevos»

## Notas de implementación
- Las restricciones que necesitan `tormentas_por_estacion` o la pendiente mínima del cauce quedan anotadas como pendientes: sus datos son de clima (sin implementar) y de generación. `[PREGUNTA: aplicada la recomendada]`
- Añadir un parámetro suelto sigue el mecanismo de `WaterCoreBinding`.
- La tabla se registra en la lista única `src/Content/BaseGameContent.cs` (ADR-0029 D1; la crea montaje 004), que usan SimCli y `Game`. `WorldTimeDataTests` tiene además su propia lista de enlaces: se añade allí.
- Decisión D7 (2026-12-12): los datos con reloj «por día de juego, sin `factor_calendario`» (`dias_estables_asentamiento`, `dias_max_asentamiento`, los dos umbrales de asentamiento) llevan una marca propia. La nota de ADR-0007 y la marca del cargador aún no existen: comprobarlo al empezar y, si siguen sin existir, parar y consultar. `[PREGUNTA: aplicada la recomendada: no inventar la marca en esta historia]`

## Fuera de alcance
- El uso de los valores (012 en adelante).

## Archivos
- data/water/hydrology/hydrology.jsonc
- data/water/hydrology/hydrology.schema.json
- src/Content/HydrologyBinding.cs
- src/Content/HydrologyValidator.cs
- src/Simulation/Water/HydrologyParameters.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Content/HydrologyParametersTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: el test que valida `data/` contra su esquema, en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~HydrologyParametersTests|FullyQualifiedName~WorldTimeDataTests.Binding_Names"`, solo con las firmas:
```
System.NotImplementedException : The method or operation is not implemented.   (HydrologyBinding.Parameters)
System.IO.DirectoryNotFoundException : ... data\water\hydrology\hydrology.schema.json   (7 tests del esquema)
Con error: 144, Superado: 1 (Binding_Names_AreTheEnglishOnes, solo constantes), Total: 145
```
**Verde final** (lo rellena /dev-story): `dotnet build` sin warnings, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln`: Presentation 1119/1119; Simulation 7280/7281. El que falló, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (presupuesto de tiempo, ajeno a la historia), pasa repetido aislado (29/29 de su clase). SimCli `--seed 1 --days 1` arranca: `data_hash=68fccc8e…`, hash final `69c15d51d6e7140a`. Sin soak (orden de la sesión).

**Nombres nuevos para el glosario** (tabla `hydrology`, `data/water/hydrology/hydrology.jsonc`): `spring_inflow_m3_per_s`, `summer_inflow_m3_per_s`, `autumn_inflow_m3_per_s`, `winter_inflow_m3_per_s`, `dry_year_factor`, `wet_year_factor`, `flood_peak_inflow_factor`, `flood_peak_days`, `flood_margin_m`, `flood_hysteresis_m`, `bank_tolerance_m`, `mud_strip_days`, `visible_min_depth_m`, `dry_max_moisture_pct`, `min_cut_length_m`, `bank_radius_m`, `max_transpiration_frac`, `lateral_moisture_reach_m`, `aquifer_zone_length_m`, `aquifer_capacity_m3_per_ha`, `aquifer_discharge_per_day`, `initial_aquifer_level_frac`, `settlement_manning_n`, `initial_soil_moisture_pct`, `settlement_threshold_frac_per_day`, `settlement_min_threshold_m3_per_day`, `stable_settlement_days`, `max_settlement_days`, `moisture_substeps_per_natural_day`, `moisture_lead_steps`.

## Desviaciones y decisiones
- Rangos de `moisture_substeps_per_natural_day` (1–24) y `moisture_lead_steps` (1–64): ningún documento los da. `[PREGUNTA: aplicada la recomendada]`
- Llevan `"x-clock": "game_day"` seis datos, no solo los cuatro de la nota: también `flood_peak_days` y `mud_strip_days`, que la especificación da «en días de juego, sin escalar» (nota de ADR-0007 del 2026-12-12).
- `settlement_min_threshold_m3_per_day`: el umbral mínimo se nombra como tasa por día para admitir la marca de reloj.
- `factor_anio_seco` < 1 < `factor_anio_humedo` lo garantizan los rangos; no hay regla cruzada.
- Pendientes, como dice la historia: las restricciones con `tormentas_por_estacion` y con la pendiente mínima del cauce. `retencion × espesor ≥ 5 mm` es por sustrato (historia 017).
- Aparte de la historia, por orden de la sesión: máximo de `activation_period_substeps` de 64 a 16 (`data/water/core/core.schema.json`, `WaterCoreDataTests`). Es el séptimo archivo que no es de test en la rama.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `HydrologyBinding.cs`, `HydrologyValidator.cs`, `HydrologyParameters.cs`, `BaseGameContent.cs`, `data/water/hydrology/*`, `core.schema.json`. Revisión de la propia sesión que implementó. TDD: test antes que implementación en las dos tareas; sin cambios obligatorios.
1. `HydrologyBinding.Fields` repite los lectores de `RoadMovementBinding.Section` — Consecuencia: un cambio en cómo se leen los campos hay que hacerlo en dos sitios — Propuesta: deuda (disparador: el siguiente binding de parámetros que necesite esos lectores).
2. `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` falla en la batería completa y pasa aislado — Consecuencia: la batería puede dar rojos que no son del cambio — Propuesta: deuda (disparador: si vuelve a fallar).

## Dependencias
- Depende de: production/stories/montaje/historia-004-lista-unica-del-juego-base.md
- Desbloquea: historias 009, 010, 012, 017, 022, 023, 025 y 027 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
