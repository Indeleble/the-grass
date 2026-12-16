# Historia 026: Retirar la lista de factores y ajustes de los datos de desplazamiento

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Datos
> **Estimación**: S
> **Rama**: main (sesión admin, sin rama de historia)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), Parámetros, F1 y F4
**Requisitos**: TR-cam-009
**ADR**: ADR-0007 (aprobado)
**Versión del ADR**: 2026-12-07
**Origen**: `production/informes/revisiones/codigo-caminos-001-002-2026-12-12.md`, hallazgos 1, 3, 4 y 5
**Ensamblado**: Content
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [x] `movement.jsonc`, su esquema y su registro tipado ya no tienen factores por sustrato: su dueño es `road_surfaces` (025).
- [x] `mud_drying_days_world` es entero (F1: días de juego seguidos): 2,5 se rechaza. `schema_version` sigue en 1: no hay datos publicados.
- [x] El registro tipado dice que `use_decay_per_day` no se escala por `factor_calendario`, y la historia 015 lo exige como criterio.
- [x] El primer criterio de la historia 002 queda marcado.

## Fuera de alcance
- La marca de reloj de «tasa por día de juego sin k» en ADR-0007 (decisión del usuario).
- El hallazgo 6 (raíz de composición).

## Archivos
- data/logistics/roads/movement.jsonc
- data/logistics/roads/movement.schema.json
- src/Content/RoadMovementBinding.cs
- src/Content/RoadMovementValidator.cs
- production/stories/caminos/historia-002-*.md, historia-015-*.md
- tests: RoadMovementDataTests

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Datos · **Exigido**: test que valida `data/` contra su esquema, en verde.
**Fallo inicial**:
`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadMovementDataTests"`: 14 tests, 2 en error.
```
BaseData_SubstrateSurfaceFactors_AreNotRepeated: Assert.DoesNotContain() Failure: Sub-string found
Load_MudDryingDays_MustBeWhole(days: "2.5"): Expected: True, Actual: False
Con error: 2, Superado: 12, Total: 14
```
**Verde final**: `dotnet build` sin warnings, `dotnet format --verify-no-changes` en verde y `dotnet test TheGrass.sln` al cerrar las tres historias: 7.666 pasan, 0 fallan, 1 omitido. SimCli `--seed 1 --days 1`: `total=0c0c57747ca2133c`, igual que antes; cambia el `data_hash`.

## Dependencias
- Depende de: historia 025
- Desbloquea: historias 012 y 015

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Desviaciones
- Implementada en `main`, sin rama de historia, por encargo de la sesión principal.
- Sin /soak-test: no cambia el estado de la simulación (mismo hash de estado); la batería completa se pasó una vez para las tres historias.
- El esquema de `movement.jsonc` cambia (sin la lista; secado entero) sin migración ni subir `schema_version`: no hay datos publicados (`.claude/rules/data.md` pide migración).

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED · Archivos: RoadMovementBinding, RoadMovementValidator, movement.jsonc y esquema, RoadMovementDataTests

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
