# Historia 027: La pendiente del camino de tierra, con un solo dueño

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] La pendiente máxima del camino de tierra solo está en el tipo `dirt_road`; `limits.jsonc` ya no tiene el bloque.
- [x] La restricción V12 de la generación lee el tipo, también el compuesto con mods: un mod que baje la pendiente por debajo de la de la ribera queda fuera.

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
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` en verde y `dotnet test TheGrass.sln` al cerrar las tres historias: 7.666 pasan, 0 fallan, 1 omitido. SimCli `--seed 1 --days 1`: `total=0c0c57747ca2133c`, igual que antes; cambia el `data_hash`.

## Dependencias
- Depende de: historia 001
- Desbloquea: historia 005

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones
- Implementada en `main`, sin rama de historia, por encargo de la sesión principal.
- Sin /soak-test: no cambia el estado de la simulación (mismo hash de estado); la batería completa se pasó una vez para las tres historias.
- El esquema de `limits.jsonc` pierde el bloque `dirt_road` sin migración ni subir `schema_version`, por lo mismo que en la 026.
- El caso del mod del commit de test partía de una ribera de 5°, igual al mínimo del tipo, y no podía rechazarse; se corrigió en un commit de test aparte (ribera 10°, mod 9°), antes de la implementación.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: MapGenerationRules, limits.jsonc y esquema, types.jsonc, tests de generación
1. V12 busca la entrada `dirt_road` con `Single`: si el juego base la quitara o renombrara, la carga lanza una excepción en lugar de un error de contenido. — Consecuencia: diagnóstico sin archivo ni clave para quien edite `types.jsonc`; un mod no puede provocarlo. — Propuesta: deuda (disparador: segundo tipo de camino que cruce cauces o renombrado de tipos).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
