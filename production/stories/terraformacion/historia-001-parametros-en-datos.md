# Historia 001: Parámetros de terraformación en datos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: En curso
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: sesion/r44-terraformacion
> **Versión del manifiesto**: 2026-12-08b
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
- [ ] La tabla carga todos los parámetros propios de «Parámetros» de la especificación: `tamano_tramo_m` (`segment_size_m`), `espesor_capa_m`, `horas_excavar_m3`, `horas_rellenar_m3`, `factor_trabajo_roca`, `factor_trabajo_roca_macizo`, `incremento_trabajo_roca_por_m`, `horas_muro_m2` y `horas_demoler_muro_m2` (por material de muro), `ancho_talud_max_m` (`max_batter_width_m`), `altura_muro_max_m` (`max_wall_height_m`) y `material_muro_por_m2` (por material), `capacidad_acopio_m3`, `horas_preparar_acopio` (`stockpile_preparation_h`) e `histeresis_bajo_agua_m` (`underwater_hysteresis_m`). Falta uno: la carga falla nombrándolo.
- [ ] `angulo_talud_max_grados` **no** está en esta tabla: se lee de `max_batter_angle_deg` de `data/world/substrates/substrates.jsonc` (decisión del usuario, 2026-12-10), por `SubstrateBinding`.
- [ ] CA-35: cada caso (un valor erróneo por test) falla con su motivo; los valores iniciales propuestos pasan. Los casos sobre el ángulo del talud fallan al cargar los sustratos (ya validados por `MapGenerationRules`); los que falten allí se anotan para la principal.

## Notas de implementación
- Los valores por material de muro (madera, piedra) van aquí, indexados por el ID del recurso de material.
- `horas_retirar_planta` es de recolección (`plant_removal_h`) y `dias_atasco_aviso` de obras (`stall_alert_days`): aquí no se definen, porque `ParameterOwnership` exige un dueño por parámetro. Quien los use los cita (`x-cites`) cuando exista su tabla, o los recibe como argumento hasta entonces.
- Registrar la tabla obliga a tocar los tres cargadores de `data/`: `tools/SimCli/Program.cs` (`LoadContent`), `DataFolderTests.LoadBaseGame` y la lista duplicada de `WorldTimeDataTests`. Cuando exista la raíz de composición de ADR-0029, el registro de SimCli irá allí.

## Fuera de alcance
- Fórmulas (002, 003).

## Archivos
- data/world/terraforming/terraforming.jsonc
- data/world/terraforming/terraforming.schema.json
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- src/Content/TerraformingBinding.cs
- tools/SimCli/Program.cs
- tests/Simulation.Tests/Content/TerraformingDataTests.cs
- tests/Simulation.Tests/Content/DataFolderTests.cs
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit sobre los datos reales y los erróneos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~TerraformingDataTests"`: fallan los de la tabla nueva con `No data file at …data\world/terraforming/terraforming.jsonc` y `KeyNotFoundException : The given key 'terraforming' was not present in the dictionary`. Ya pasaban, con las validaciones de sustratos existentes, los casos del ángulo de un sustrato de tierra (5, 90, 20), el sustrato duplicado y los ángulos leídos de los sustratos.
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/generacion-del-mapa/historia-002-parametros-y-rangos.md (`pendiente_natural_max_grados`; **hecha**) y production/stories/generacion-del-mapa/historia-001-catalogo-de-sustratos.md (ángulo del talud por sustrato; hecha)
- Desbloquea: historias 002, 003 y 004 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
