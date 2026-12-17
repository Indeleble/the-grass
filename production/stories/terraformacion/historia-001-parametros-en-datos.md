# Historia 001: Parámetros de terraformación en datos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r44-terraformacion
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permiso del usuario para `data/world/terraforming/`, `src/Simulation/World/Terraforming/` y `tests/Simulation.Tests/World/Terraforming/` (los usan todas las historias de la épica).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), «Parámetros»
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-35
**Requisitos**: TR-terra-003
**ADR**: ADR-0004 (estado: aprobado); ADR-0026 (identificadores en inglés)
**Resumen del ADR**: los parámetros se validan al arrancar y se convierten a enteros exactos.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation y Content
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: esquema validado e IDs estables en inglés (glosario de identificadores; los que faltan se proponen en el informe).
- Prohibido: valores de balance en el código.
- Límite: la carga falla nombrando el parámetro.

## Criterios de aceptación
- [x] La tabla carga todos los parámetros propios de «Parámetros» de la especificación: `tamano_tramo_m` (`segment_size_m`), `espesor_capa_m`, `horas_excavar_m3`, `horas_rellenar_m3`, `factor_trabajo_roca`, `factor_trabajo_roca_macizo`, `incremento_trabajo_roca_por_m`, `horas_muro_m2` y `horas_demoler_muro_m2` (por material de muro), `ancho_talud_max_m` (`max_batter_width_m`), `altura_muro_max_m` (`max_wall_height_m`) y `material_muro_por_m2` (por material), `capacidad_acopio_m3`, `horas_preparar_acopio` (`stockpile_preparation_h`) e `histeresis_bajo_agua_m` (`underwater_hysteresis_m`). Falta uno: la carga falla nombrándolo. (`TerraformingDataTests`: `Load_BaseGame_HasTheProposedValues`, `…WallMaterials…`, `Load_AMissingParameter_…`, `Load_AMissingWallMaterialValue_…`)
- [x] `angulo_talud_max_grados` **no** está en esta tabla: se lee de `max_batter_angle_deg` de `data/world/substrates/substrates.jsonc` (decisión del usuario, 2026-12-10), por `SubstrateBinding`. (`Load_BaseGame_BatterAnglesComeFromTheSubstrates`, `Load_ABatterAngleInThisTable_IsRejected`)
- [x] CA-35: cada caso (un valor erróneo por test) falla con su motivo; los valores iniciales propuestos pasan. Los casos sobre el ángulo del talud fallan al cargar los sustratos (ya validados por `MapGenerationRules`); los que falten allí se anotan para la principal. (`Load_AWrongParameter_…`, `Load_ANegativeDemolitionWork_…`, `Load_AWrongBatterAngleOfASoil_…`, `Load_ARepeatedSubstrate_…`, `Rules_NoSoilSubstrate_…`)

## Notas de implementación
- Los valores por material de muro (madera, piedra) van aquí, indexados por el ID del recurso de material.
- `horas_retirar_planta` (`plant_removal_h`) es de terraformación desde montaje 033 (2026-12-17; antes se atribuía a recolección) y `dias_atasco_aviso` de obras (`stall_alert_days`): aquí no se definen, porque `ParameterOwnership` exige un dueño por parámetro. Quien los use los cita (`x-cites`) cuando exista su tabla, o los recibe como argumento hasta entonces.
- Registrar la tabla obliga a tocar los tres cargadores de `data/`: `tools/SimCli/Program.cs` (`LoadContent`), `DataFolderTests.LoadBaseGame` y la lista duplicada de `WorldTimeDataTests`. Cuando exista la raíz de composición de ADR-0029, el registro de SimCli irá allí.

## Fuera de alcance
- Fórmulas (002, 003).

## Archivos
- data/world/terraforming/terraforming.jsonc
- data/world/terraforming/terraforming.schema.json
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- src/Content/TerraformingBinding.cs
- src/Content/BaseGameContent.cs
- tests/Simulation.Tests/Content/TerraformingDataTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit sobre los datos reales y los erróneos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TerraformingDataTests"`: fallan los de la tabla nueva con `No data file at …data\world/terraforming/terraforming.jsonc` y `KeyNotFoundException : The given key 'terraforming' was not present in the dictionary`. Ya pasaban, con las validaciones de sustratos existentes, los casos del ángulo de un sustrato de tierra (5, 90, 20), el sustrato duplicado y los ángulos leídos de los sustratos.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln`: Presentation 1119 de 1119; Simulation 7014 de 7015 (1 omitido), 0 fallos. Build sin warnings y `dotnet format --verify-no-changes` limpio. Soak: no ejecutado (decisión del encargo; aún sin línea base).

## Decisiones y desviaciones
- El registro va en `src/Content/BaseGameContent.cs` (ADR-0029 D1, manifiesto 2026-12-12b), no en `tools/SimCli/Program.cs` ni en `DataFolderTests`, que ya lo usan: la nota de implementación sobre los tres cargadores quedó antigua.
- Identificadores nuevos, propuestos para el glosario: `top_layer_thickness_m`, `excavation_work_per_m3_h`, `fill_work_per_m3_h`, `outcrop_rock_work_factor`, `massive_rock_work_factor`, `rock_work_increase_per_m`, `wall_materials`, `wall_work_per_m2_h`, `wall_demolition_work_per_m2_h`, `wall_material_per_m2_m3`, `stockpile_capacity_m3`.
- `wall_materials` es un objeto con las claves `wood` y `stone`, ambas obligatorias (la especificación nombra esos dos).
- Las horas por m³ o m² se leen como tasas exactas (`x-flow: true`); `stockpile_preparation_h`, como duración.
- CA-35, «ningún sustrato de tierra»: no lo comprobaba la carga de sustratos; lo añade `TerraformingRules` (un relleno toma el menor ángulo de tierra, regla 8), sin tocar `MapGenerationRules`.
- El espesor de la capa para montaje 022 es `TerraformingParameters.TopLayerThicknessM`, tabla `terraforming` (`TerraformingBinding.Name`).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `TerraformingBinding.cs`, `BaseGameContent.cs`, `TerraformingDefinition.cs`, `data/world/terraforming/`
1. `TerraformingBinding.Reader` es la tercera variante de «leer una cantidad o anotar el error» (`MapGenerationBinding.Reader`, `RoadMovementBinding.Section`) — Consecuencia: un cambio en cómo se informan los errores de cantidad hay que repetirlo en cada binding — Propuesta: deuda (disparador: el siguiente binding de parámetros).

## Dependencias
- Depende de: production/stories/generacion-del-mapa/historia-002-parametros-y-rangos.md (`pendiente_natural_max_grados`; **hecha**) y production/stories/generacion-del-mapa/historia-001-catalogo-de-sustratos.md (ángulo del talud por sustrato; hecha)
- Desbloquea: historias 002, 003 y 004 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
