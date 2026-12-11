# Historia 001: Parámetros de terraformación en datos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (pide permiso)
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: M
> **Rama**: historia/terraformacion-001-parametros-en-datos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-11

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
- Obligatorio: esquema validado e IDs estables en inglés (`segment_size_m`, `max_batter_angle_deg`, `max_batter_width_m`, `max_wall_height_m`, `stockpile_preparation_h`).
- Prohibido: valores de balance en el código.
- Límite: la carga falla nombrando el parámetro.

## Criterios de aceptación
- [ ] CA-35: cada caso (un valor erróneo por test) falla con su motivo; los valores iniciales propuestos pasan.

## Notas de implementación
- `angulo_talud_max_grados` y los valores por material de muro van aquí, indexados por ID de sustrato o material. `[PREGUNTA: aplicada la recomendada: no se añaden a data/world/substrates/, para no tocar un archivo de generación; alternativa: que sean propiedad del sustrato]`

## Fuera de alcance
- Fórmulas (002, 003).

## Archivos
- data/world/terraforming/terraforming.jsonc
- data/world/terraforming/terraforming.schema.json
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- src/Content/TerraformingBinding.cs
- tests/Simulation.Tests/Content/TerraformingDataTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit sobre los datos reales y los erróneos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/generacion-del-mapa/historia-002-parametros-y-rangos.md (`pendiente_natural_max_grados`)
- Desbloquea: historias 002, 003 y 004 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
