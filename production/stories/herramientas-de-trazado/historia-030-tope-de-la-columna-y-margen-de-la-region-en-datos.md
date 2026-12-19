# Historia 030: Tope de rellenos de la columna y margen de la región, en `data/`

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-19)
> **Capa**: Base
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: sesion/r303-herramientas-030
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-18

## Contexto
**Origen**: hallazgo 2 de la revisión independiente (r294): `CaptureBuilder` recibe `marginChunks` y `fillDepths` por constructor y ninguna fuente de `data/` los da; la profundidad de columna que publica `ColumnChunkSet` no tiene tope.
**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobado), regla 5; `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobado)
**Requisitos**: TR-trazado-010
**ADR**: ADR-0016 (aprobado) D7; ADR-0010 (aprobado) D4; ADR-0007 (aprobado)
**Versión del ADR**: ADR-0016 2026-12-02; ADR-0010 2026-12-01; ADR-0007 sin cambio
**Ensamblado**: Content y Simulation · **APIs de Godot**: Ninguna
**Comprobado en el código (2026-12-18, `main` en ba1dad43)**: ninguna clave de estos dos valores en `data/` ni en `src/` (grep de `MaxFill`, `FillLimit`, `margin`); `data/world/terraforming/terraforming.jsonc` + `terraforming.schema.json` + `src/Content/TerraformingBinding.cs` + `TerraformingParameters` (`src/Simulation/World/Terraforming/TerraformingDefinition.cs`) son el patrón de 032–035 de montaje.

## Criterios de aceptación
- [ ] CA-H030-1: `terraforming.jsonc` tiene `column_fills_depth_max` y `tool_region_margin_chunks`, obligatorias en el esquema con enteros mínimos 1 (rellenos: máximo 64; margen: máximo 8). `[PREGUNTA: aplicada la recomendada — valores iniciales provisionales 8 rellenos y 1 trozo de margen; el rango y el valor los confirma el usuario o la calibración]`
- [ ] CA-H030-2: un test lee ambos valores de `TerraformingParameters` sobre el contenido del juego base.
- [ ] CA-H030-3: un archivo sin la clave, o con 0 o con un valor por encima del máximo, no pasa la carga y el error nombra la clave.
- [ ] CA-H030-4: ambos entran en `WriteCanonical`: dos tablas iguales salvo uno dan `data_hash` distintos.
- [ ] CA-H030-5: el hash de estado del día 1 12:00 sigue siendo `b8dd4e089ab7259d` (nadie lee los valores hasta 031 y 018b-1).

## Hash montado
Cambia `data_hash`; no cambia el hash de estado. Referencia, día 1 12:00 en `main`: `b8dd4e089ab7259d`. Soak: solo se compara.

## Notas de implementación
- **Sin subir `schema_version` ni migración**: claves obligatorias nuevas, mismo patrón que las historias 032–035 de montaje (confirmado por el usuario el 2026-12-17).
- **Permiso**: las fichas vecinas no citan un permiso P-V/P-F para estos cambios de `data/` (no hay ocurrencias en `production/` ni en `.claude/`); se aplica el patrón ya confirmado. `[PREGUNTA: aplicada la recomendada — sin permiso nuevo; si el usuario exige uno para tocar data/world/terraforming, la principal lo pide antes de repartir]`
- `[PREGUNTA: aplicada la recomendada — las dos claves van en terraforming.jsonc (el tope es una propiedad de la columna del mundo, compartida por el publicador y la réplica, y el margen es de la región que publica ese mismo sistema); no se crea carpeta ni sistema nuevo]`
- En serie con cualquier otra historia de datos de `terraforming.jsonc`.

## Fuera de alcance
Usar los valores: el publicador y la réplica (031) y el montaje del valle (018b-1, que construye `CaptureBuilder` con ellos).

## Archivos (4 de producción)
- data/world/terraforming/terraforming.jsonc
- data/world/terraforming/terraforming.schema.json
- src/Content/TerraformingBinding.cs
- src/Simulation/World/Terraforming/TerraformingDefinition.cs
- tests/Simulation.Tests/Content/ToolRegionDataTests.cs (nuevo; no cuenta)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test xUnit que carga los valores, escrito antes que el cambio.
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ToolRegionDataTests"` (commit 95631223, con firmas que compilan):
- `BaseData_ColumnFillsDepthMax_HasTheProvisionalValue` — `Assert.Equal() Failure: Values differ / Expected: 8 / Actual: 0`
- `BaseData_ToolRegionMarginChunks_HasTheProvisionalValue` — `Expected: 1 / Actual: 0`
- `WriteCanonical_EachValueChangesTheHash` — `Assert.NotEqual() Failure: Strings are equal`
- `Load_AMissingKey_FailsNamingIt(tool_region_margin_chunks)` — `Assert.True() Failure`
- `Load_AValueOnTheBoundary_IsAccepted(...)` — `Assert.Empty() Failure: Collection was not empty`

**Verde final** (commit d64a66f9): `ToolRegionDataTests` + `TerraformingDataTests` 55 pasan; rápidas (`Category!=Slow`) 8593 + 1705 pasan; lentas `Content` 381 pasan; build sin warnings; `dotnet format --verify-no-changes` OK; `comprobar-premisas.ps1` sin hallazgos. SimCli `--seed 1 --days 1` (Release): día 1 12:00 `b8dd4e089ab7259d` (sin cambio); `data_hash` nuevo `9c7211c4f116c42d4edeab622a446849f3de953d29582d074f5b095e3c135fa2`.

## Criterios
- [x] CA-H030-1 — `BaseData_*_HasTheProvisionalValue`, `Load_AValueOnTheBoundary_IsAccepted` (valores 8 y 1 confirmados por el usuario el 2026-12-18 como provisionales)
- [x] CA-H030-2 — `BaseData_*_HasTheProvisionalValue`
- [x] CA-H030-3 — `Load_AMissingKey_FailsNamingIt`, `Load_AValueOutOfRange_FailsNamingTheKey`
- [x] CA-H030-4 — `WriteCanonical_EachValueChangesTheHash`
- [x] CA-H030-5 — SimCli día 1 12:00 `b8dd4e089ab7259d`

## Desviaciones y decisiones propias
- `ColumnFillsDepthMax` y `ToolRegionMarginChunks` NO son `required` en `TerraformingParameters`: otros tres archivos de test (`TerraformingSamples.cs`, `CaptureBuilderTests.cs`, `RoadPlanControllerTests.cs`) construyen el registro y no están reclamados. La obligatoriedad real la da el esquema. Propuesta: pasarlos a `required` en 031, ajustando esos tres tests.

## Revisión de código
Una pasada (autorrevisión, tras el filtro sin modelo: premisas sin hallazgos y batería rápida en verde). Sin defectos. Sugerencia pendiente: el valor por defecto 0 de las dos propiedades solo es alcanzable desde tests; pasar a `required` en 031 (ver arriba).

## Dependencias
- Depende de: nada pendiente.
- Desbloquea: 031 y 018b-1 (que lee `column_fills_depth_max` y `tool_region_margin_chunks` para construir `CaptureBuilder`).
- Tests lentos tras tocar `data/`: `Content`, `Session` y `SimCli`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Solo se compara el hash del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-19 (cierre en lote) · **Evidencias**: 2026-12-19-bateria.md (commit c0f6c8e2), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2026-12-19, aprobado por el usuario: bateria completa PASS (22,9 min, 2026-12-19-bateria.md); 017a y 027b quedan Implementada (sin capturas / rueda no probada).
