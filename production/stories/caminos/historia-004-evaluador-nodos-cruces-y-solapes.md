# Historia 004: Evaluador: nodos, cruces y solapes

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: sesion/r78-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 1 y 5
**Pruebas**: `pruebas.md` (en borrador), CA-01, CA-02, CA-05, CA-05b, CA-05c, CA-05d, CA-18
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0016 — Geometría compartida (aprobado), D7, D8
**Resumen del ADR**: `IPlanEvaluator` puro con interfaces de lectura; motivos estables y huella.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: solo lectura; mismo resultado en vista previa y manejador.
- Prohibido: leer el agua del momento.
- Límite: coste proporcional a los trozos tocados.

## Criterios de aceptación
- [x] CA-01 y CA-02: cruce en X y unión en T crean un nodo compartido. — `RoadPlanTopologyTests.Plan_CrossingASection_SharesAnXNodeWithIt`, `Plan_EndingOnASection_SharesATNodeWithTheHeightOfTheSectionThere`
- [x] CA-05 y CA-05b: separación mínima entre nodos y desvío al nodo cercano, marcado como ajustado. — `RoadPlanTopologyTests.NewNode_NearAnExistingOneWithoutJoiningIt_IsBuildableOnlyFromTheMinimumSpacing` (1,999 y 2,000 m), `Stroke_PassingNearANode_IsMovedOntoItAndJoinsIt`, `JunctionOnASection_NearOneOfItsNodes_IsMadeAtThatNode`
- [x] CA-05c y CA-18: reutiliza un paralelo cercano; un solape es no construible con su motivo. — `RoadPlanTopologyTests.Stroke_AlongARoadWithItsAxisCloserThanTheSpacing_ReusesIt`, `Stroke_AlongARoadFurtherAway_OverlapsItWhileTheirSurfacesTouch` (3,000 y 3,001 m), `Section_OverlappingAnotherWithoutCommonNodes_IsNotBuildable`
- [x] CA-05d: anillo de dos nodos no, de tres sí. — `RoadPlanTopologyTests.Ring_OfTwoNodes_IsNotBuildable`, `Ring_OfTwoNodesWithAnExistingSection_IsNotBuildable`, `Ring_OfThreeNodes_IsBuildable`
- [x] El evaluador no puede escribir en la red (TD-204): `IRoadNetworkReader` solo tiene consultas y entra en `IWorldReaders`; el test de arquitectura `tests/Simulation.Tests/Architecture/ReadOnlyReadersTests.cs` (nuevo) falla si una interfaz de lectura de `Preview` tiene métodos que devuelven `void` o propiedades con `set`, o si un evaluador convierte `world` a una clase concreta. — `ReadOnlyReadersTests` (7 tests, con fixtures que deben dar aviso y que no)
- [x] Manifiesto, mismo resultado en vista previa y manejador: `RoadPlanTopologyTests.Evaluate_OnTwoReadersOfTheSameNetwork_GivesTheSameFingerprint`

## Notas de implementación
- Los motivos son IDs en inglés (ADR-0026); la lista se documenta en el informe.
- Usa `AxisQueries` y `Predicates`; el enganche sin imán es de este evaluador.
- `IWorldReaders` es hoy una interfaz marcador vacía: esta historia le añade el lector de la red (`IRoadNetworkReader Roads { get; }`), que implementan el estado y la captura (`geometria-compartida/historia-015`, bloqueada; los tests usan un lector de prueba).

## Fuera de alcance
- 005: forma y límites de las uniones. 006–007: alturas.

## Archivos
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanTopology.cs
- src/Simulation/Roads/IRoadNetworkReader.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- src/Simulation/Preview/IWorldReaders.cs
- src/Simulation/Roads/RoadPlan.cs (nuevo: el plano, sus tramos y `IRoadRulesReader`; 6 de 6 sin contar tests)
- tests/Simulation.Tests/Roads/RoadPlanTopologyTests.cs
- tests/Simulation.Tests/Architecture/ReadOnlyReadersTests.cs
- tests/Simulation.Tests/Geometry/PlanEvaluationTests.cs (sus lectores de prueba implementan `IWorldReaders.Roads`)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test TheGrass.sln --filter "FullyQualifiedName~RoadPlanTopologyTests|FullyQualifiedName~ReadOnlyReadersTests"` — 14 de 14 tests de `RoadPlanTopologyTests` y `WorldReaders_ExposeTheRoadNetworkReader` fallan:
```
Con error ...RoadPlanTopologyTests.Plan_CrossingASection_SharesAnXNodeWithIt — System.NotImplementedException : The method or operation is not implemented.
Con error ...RoadPlanTopologyTests.Ring_OfTwoNodes_IsNotBuildable — System.NotImplementedException : TheGrass.Simulation.Roads.RoadPlanRules
Con error ...ReadOnlyReadersTests.WorldReaders_ExposeTheRoadNetworkReader — Assert.NotNull() Failure: Value is null
```
Las reglas de lectura (interfaces que escriben, conversión del mundo a una clase) pasan ya con sus fixtures: comprueban el propio test.
**Verde final** (lo rellena /dev-story):
`dotnet build` sin warnings · `dotnet format --verify-no-changes` OK · `dotnet test TheGrass.sln`: Simulation 7629 de 7629 (35 min); Presentation 1128 de 1129 en la batería: `PatternValidatorTests.ExamplePattern_ValidatesInUnder50MicrosecondsOnAverage` (tiempo, fuera de esta historia) falló por carga en paralelo; solo y con Presentation entera aparte, 1129 de 1129.

## Decisiones propias
Motivos (ADR-0026): `node_spacing` (distancia en mm), `min_ring` (nodos del anillo), `overlap` (id del otro tramo) del glosario; nuevos, sin nombre en el glosario: `joined_node` (id del nodo) y `reused_road` (id del tramo). `[PREGUNTA: aplicada la recomendada]` para todo lo que sigue:
1. Los dos motivos nuevos, `joined_node` y `reused_road`; la principal los añade al glosario.
2. Una parte de la evaluación por tramo del plano; su clase es la peor de sus motivos. Reutilizar un camino es «ajustado».
3. Un extremo se une a un tramo (T) si el ancla lo dice o si cae exactamente sobre su eje; si cae dentro de su superficie sin unirse, es solape (CA-18).
4. La altura de un nodo T o X es la interpolada a lo largo del eje entre las alturas de los nodos del tramo (exacta en rasante fija); el perfil de un tramo que sigue el terreno es de 006-007.
5. Un nodo que el trazo pasa a menos de la separación se trata como desvío si su punto más cercano del trazo no es un extremo; si lo es, es un nodo nuevo demasiado cerca (CA-05).
6. La reutilización se decide por trozo entre nodos (todos sus vértices y puntos medios a menos de la separación del eje de un mismo tramo); un trozo que solo en parte va junto a un camino queda como solape.
7. La separación y el ancho máximo llegan al evaluador por `IRoadRulesReader` (el test de geometría 013 solo admite interfaces de lectura en el constructor); el cargador que los lee de `data/` (`min_node_spacing_m` de `limits.jsonc` y el mayor `max_width_m` de `types.jsonc`) es de la historia que monte el manejador.

## Desviaciones
- Las dependencias 001 y 003 están `Implementada`, no `Hecha`; la principal las dio por buenas en el prompt.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Roads/RoadPlan*.cs`, `IRoadNetworkReader.cs`, `Preview/IWorldReaders.cs`, tests
1. La reutilización es por trozo entero entre nodos: un trazo que solo en parte va junto a un camino queda como solape — Consecuencia: el jugador no puede trazar a lo largo de un camino y separarse de él sin un nodo; el plano lo rechaza en vez de reutilizar esa parte — Propuesta: deuda (disparador: historia 010 o primera prueba con la herramienta de trazado).
2. No se buscan solapes ni cruces entre tramos del mismo plano (solo contra la red) — Consecuencia: un plano que se cruza a sí mismo sin nodo se daría por construible — Propuesta: deuda (disparador: historia 005, que junta las uniones del plano).
3. La deuda de geometría 018 (calzada que atraviesa una unión sin unirse) queda cubierta por el solape cuando su superficie toca otro tramo sin nodo común; el caso de la plataforma de la unión es de 005 — Propuesta: deuda cerrada para la parte de tramos; la de plataformas, a 005.
4. `RoadPlanChecks` consulta la red varias veces por tramo y por nodo (`SectionsNear`) — Consecuencia: coste mayor del necesario en planos largos — Propuesta: medir con SimCli o en el presupuesto de la vista previa (criterio 4 de ADR-0016).

### Corrección tras la revisión independiente (2026-12-13, sesión r89-caminos)
Hallazgos 1 y 2 de `production/informes/revisiones/codigo-2026-12-13.md`. Tests antes que la corrección (commit 0c0b0960); fallo inicial: los tres casos del anillo salían `Buildable` y la T daba `[NewNode, OnSection, OnSection]`.
1. CA-05d: `JoinedByTheNetwork` solo veía dos nodos existentes. Ahora ordena a lo largo de cada tramo cercano sus dos nodos y los nodos `OnSection` que el plano le añade, y da por unidos a los consecutivos. Cubre el doble cruce, dos extremos anclados al mismo tramo y nodo del tramo con T sobre él (`Ring_OfTwoNodesOnASectionThePlanSplits_IsNotBuildable`). De paso, la posición de un nodo existente para buscar tramos cercanos se toma de la red (el par normalizado la tenía a cero).
2. T en tramo diagonal: se reprodujo (trazo que acaba 1 mm más allá del eje de un tramo a 45°). Un cruce con el mismo tramo de un extremo `OnSection`, a menos de la separación, es ese extremo y no crea otra parada (`Plan_EndingJustPastADiagonalSection_SharesASingleTNode`).

## Dependencias
- Depende de: production/stories/caminos/historia-001-tipos-de-camino-en-datos.md; historia-003-la-red-como-estado.md; production/stories/geometria-compartida/historia-009-punto-del-eje-mas-cercano.md; production/stories/geometria-compartida/historia-013-evaluador-evaluacion-y-huella.md
- Desbloquea: historias 005 a 010 y 017 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
