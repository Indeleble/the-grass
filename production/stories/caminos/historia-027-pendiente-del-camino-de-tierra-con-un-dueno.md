# Historia 027: La pendiente del camino de tierra, con un solo dueño

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: main (sesión admin, sin rama de historia)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), Parámetros
**Requisitos**: TR-cam-009
**ADR**: ADR-0007 (aprobado), §8; ADR-0009 (aprobado), restricción V12
**Versión del ADR**: 2026-12-07
**Origen**: `production/informes/revisiones/codigo-caminos-001-002-2026-12-12.md`, hallazgo 2
**Ensamblado**: Content
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La pendiente máxima del camino de tierra solo está en el tipo `dirt_road`; `limits.jsonc` ya no tiene el bloque.
- [ ] La restricción V12 de la generación lee el tipo, también el compuesto con mods: un mod que baje la pendiente por debajo de la de la ribera queda fuera.

## Fuera de alcance
- El resto de restricciones de F4 y el generador.

## Archivos
- data/logistics/roads/limits.jsonc
- data/logistics/roads/limits.schema.json
- src/Content/MapGenerationRules.cs
- data/logistics/roads/types.jsonc (comentario)
- tests: MapGenerationRulesTests, MapGenerationDataTests, SpeciesDataTests, RoadTypesTests

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test que valida `data/` contra su esquema, en verde.
**Fallo inicial**:
`dotnet test TheGrass.sln --filter "FullyQualifiedName~MapGeneration|FullyQualifiedName~RoadTypes|FullyQualifiedName~SpeciesData"`: 3 en error, 616 pasan, 1 omitido.
```
Load_ModThatLowersTheSlopeOfTheDirtRoadBelowTheBanks_IsLeftOut
Load_OneStepPastTheBoundary_IsRejectedNamingRuleAndValues(rule: "V12"): Expected: ["V12"], Actual: []
BaseData_RoadLimits_DoNotRepeatTheSlopeOfTheDirtRoad
```
**Verde final**:

## Dependencias
- Depende de: historia 001
- Desbloquea: historia 005

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
