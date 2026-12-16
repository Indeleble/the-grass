# Historia 006: Alzado «seguir el terreno»

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r107-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 3 y F2
**Pruebas**: `pruebas.md` (en borrador), CA-11, CA-12, CA-13a, CA-13b, CA-36b
**Requisitos**: TR-cam-008
**ADR**: ADR-0016 (aprobado); ADR-0008 (aprobado), D2; ADR-0004
**Resumen del ADR**: alturas en 0,1 mm; muestreo del eje con la geometría compartida; derivados en `double` solo con operaciones exactas.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: `ITerrainReader`.
- Prohibido: trascendentes en decisiones (la pendiente se compara con una tangente dorada o con `DetMath`).
- Límite: coste proporcional al largo.

## Criterios de aceptación
- [x] El perfil se muestrea cada separación mínima / 4 y se suaviza sobre `longitud_suavizado_m`.
- [x] CA-12 y CA-36b: a 15,00° construible, a 15,01° no.
- [x] CA-11 y CA-13a: el ajuste lateral y longitudinal no pasa de `ajuste_terreno_max_m` (2,74 m sí, 2,76 m no).
- [x] CA-13b: un nodo impuesto a +0,50 m es construible y a +0,75 m no.
- [x] (Traspasado de la 005) La plataforma de una unión en ladera no supera la pendiente máxima del tipo, con el lector del terreno en `IWorldReaders`; la diferencia con el terreno se mide contra ese plano.

## Comprobado contra main (2026-12-13, 552ad265)
- Dependencias hechas: caminos 004 y 005, geometría compartida 012 (`JunctionElevation`), muestreo de arcos, `ITerrainReader`.
- El criterio de la plataforma cabe en los archivos de la historia (5 de 6 sin tests): se recoge.
- El plano no llevaba tipo de camino: `RoadPlanSection` gana `TypeId`.
- `IRoadRulesReader` sigue sin cargador desde `data/`, y `smoothing_length_m` no está en `data/`: los monta la historia del manejador.
- Los dobles de `IWorldReaders` de `Geometry/PlanEvaluationTests.cs` y `Architecture/ReadOnlyReadersTests.cs` ganan `Terrain` (reclamados).

## Notas de implementación
- La parte no construible se marca por partes del tramo, con motivo.

## Fuera de alcance
- 007: rasante fija. Los encargos de terraformación.

## Archivos
6 sin tests (el máximo):
- src/Simulation/Roads/TerrainFollowingProfile.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanJunctions.cs
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- src/Simulation/Preview/IWorldReaders.cs
- tests: Roads/TerrainFollowingProfileTests.cs, Roads/TestTerrain.cs, Architecture/ReadOnlyReadersTests.cs y los dobles de `IWorldReaders`

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (2026-12-13): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Roads.TerrainFollowingProfileTests"` → 14 fallan, 9 pasan (los casos que ya daban «construible» sin comprobar nada):
- `Profile_IsSampled…`, `Section_IsBuildableOnlyWithinTheAdjustment` (7 casos) — `System.NotImplementedException`.
- `LinearRamp_…(15,01)`, `TheMaximumSlope_…`, `Bank_…(16)`, `ContourLine_…(2760)`, `ImposedNodeHeight_…(7500)`, `PlatformOnASlope_…(0)` — `Expected: NotBuildable · Actual: Buildable`.
**Verde final** (2026-12-13): `dotnet test TheGrass.sln --filter "Category!=Slow"` → 1231 + 7170 en verde; build sin avisos y `dotnet format --verify-no-changes` limpio. No hay pruebas lentas en `Roads`. Sin soak (orden de la sesión).

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS (hecha por la misma sesión) · Archivos: los 6 de arriba y sus tests
1. La plataforma solo se comparaba con el terreno en los vértices del contorno — Consecuencia: un hoyo dentro pasaba como construible — Propuesta: arreglado en a7932729 (test 1b20016d)
2. La pendiente de la plataforma ignoraba el tipo de los caminos ya construidos — Consecuencia: una pista empinada relajaba el límite del camino al que se une — Propuesta: arreglado en el commit siguiente a su test
3. La regla de los lectores trataba `ITerrainReader.CopyChunk` (copia a un búfer del llamador) como escritura; ahora un método `void` con un `Span<T>` no cuenta — Consecuencia: un escritor que además recibiera un `Span<T>` no se detectaría — Propuesta: que la principal lo confirme
4. `RoadStop.HeightTenthMm` de un nodo sobre un tramo que sigue el terreno sigue interpolando entre sus extremos (`RoadPlanTopology.HeightAt`, con su `[PREGUNTA]` ya antigua) — Consecuencia: el manejador que cree ese nodo con esa altura lo pondría fuera del perfil — Propuesta: la historia del manejador usa `RoadPlanElevation.HeightOf`
5. `PointAt` busca el segmento en orden y cada `HeightOf` recalcula el perfil del tramo — Consecuencia: en trazos largos y curvos el coste puede crecer más que el largo (límite del manifiesto) — Propuesta: medir con SimCli cuando haya manejador

## Dependencias
- Depende de: production/stories/caminos/historia-004-evaluador-nodos-cruces-y-solapes.md; production/stories/geometria-compartida/historia-005-muestreo-de-arcos.md; production/stories/rejilla-del-terreno/historia-003-capas-densas-y-lectura.md
- Desbloquea: historia 010 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
