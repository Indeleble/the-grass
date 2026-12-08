# Historia 011: Uniones compuestas, identificadores estables y límites como causas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/dev-geometria-011
> **Versión del manifiesto**: 2026-12-08a
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (estado: aprobado), regla 1
**Pruebas**: `docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md`, CU-07, CU-08; criterios de ADR-0016 (validación 2)
**Requisitos**: TR-trazado-003
**ADR**: ADR-0016 — Geometría compartida (estado: aprobado), D4 y nota del 2026-12-03 (ids `long`)
**Resumen del ADR**: uniones a menos de `union_distancia_min_m` se funden (menor id, nodos conservados); la pieza se identifica por nodo o tramo; ángulo mínimo, ramas máximas y razón de anchos se comprueban en enteros y dan causas estables.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: límites de `data/` en enteros; ids `long`.
- Prohibido: decidir con ángulos de trascendentes.
- Límite: `union_ramas_max`.

## Criterios de aceptación
- [x] CU-07: dos T a 3 m en lados opuestos, ramas de 4 m, se fusionan en una compuesta de 4 ramas; a 10 m con ramas de 1,5 m quedan separadas; una T y una X a 2 m con todas las ramas a 90°, compuesta de 5 ramas (las dos calzadas que se pisan se absorben); dos nodos a menos de `separacion_nodos_min_m` sin enganche dan la causa `separacion_nodos`. — `Merge_TeeAndCrossTwoMetresApart_*`, `Merge_ParallelRoadsOnTopOfEachOther_*`, `Merge_AnyOverlappingParallelRoads_*`, `Merge_AnyRunOfRoadsOfMixedWidths_*`, `Merge_AnyConvergingRoads_StillSayOverlap`
- [x] CU-15: uniones X a 6 m con ramas de 1,5 m se fusionan y dan `union_ramas`; a 10 m y a 50 m quedan separadas. — `Merge_NarrowCrossroads*`, `Merge_FusesOnlyBelowTheMinimumJunctionDistance`, `MinDistance_FollowsTheCurveOfData`
- [x] CU-08: unión junto a una curva: se aplican los límites con la tangente en el nodo. — `CheckAngles_CurvedBranch_IsMeasuredAlongItsTangent`, `Build_RoadAtAnAngleOnATightCurve_PartitionsOrSaysOverlap`
- [x] CA-GEO011-3: reconstruir da los mismos identificadores de pieza; en un plano sin confirmar son provisionales por posición. — `Merge_Twice_GivesTheSamePieceIdentifiers`, `ProvisionalId_FollowsThePositionInThePlan_AfterAnyExistingIdentifier`
- [x] CA-GEO011-4: exactamente en el límite (ángulo, ramas) se admite; un paso más allá da su causa con parámetros enteros. — `CheckAngles_*`, `CheckBranchCount_*`
- [x] Determinismo: mismo resultado en cualquier orden de entrada. — `Merge_DoesNotDependOnTheOrderOfTheInput`, `Build_DoesNotDependOnTheOrderOfTheBranches`
- [x] Rendimiento: sin presupuesto propio.

## Notas de implementación
- Los códigos de causa son los de la especificación; no se inventan.

## Fuera de alcance
- `union_sobre_cruce` y pasarelas: evaluador de caminos.

## Archivos
- src/Simulation/Geometry/JunctionBuilder.cs
- src/Simulation/Geometry/CompoundJunction.cs
- src/Simulation/Geometry/JunctionLimits.cs
- tests/Simulation.Tests/Geometry/CompoundJunctionTests.cs
- tests/Simulation.Tests/Geometry/JunctionShapeTests.cs
- src/Content/RoadJunctionBinding.cs
- data/logistics/roads/junctions.jsonc
- data/logistics/roads/junctions.schema.json
- tests/Simulation.Tests/Content/DataFolderTests.cs (registro del enlace)
- tests/Simulation.Tests/Time/WorldTimeDataTests.cs (registro del enlace)

Seis archivos sin contar tests (el límite). El enlace de carga era obligado: un `.jsonc` de `data/` sin enlace hace fallar la carga.

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CompoundJunctionTests|FullyQualifiedName~JunctionShapeTests"`
- Tests de `CompoundJunction` y `JunctionLimits`: `System.NotImplementedException` (solo firmas).
- TD-210, `Build_RoadAtAnAngleOnATightCurve_PartitionsOrSaysOverlap`: `r=9989 curve=3000 side=4000 at 51, 10342: The edges ... cross.`
- TD-210, `Build_AnyCurvedJunction_NeverThrowsNorOverlaps`: `The edges ... cross.`
**Fallo inicial de la segunda vuelta** (2026-12-08):
- `90cbbab5`, 11 fallos: CU-07 daba `JunctionCause { Reason = overlap }`; CU-15 daba 2 y 3 uniones en vez de 1; con 9,999 m, 7,999 m y 8 m (3 m de ancho) daba 2 uniones en vez de 1.
- `0d13532e`, 9 fallos: `NotImplementedException` en las firmas de la curva y de su enlace.

**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3724 (Simulation) y 598 (Presentation) pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

**Causa de TD-210** (sondeo con semilla 210, 9000 T sobre curva de 5,5–10 m, lateral de 8–20 m; antes del cambio): 4134 daban piezas solapadas y 38 ninguna pieza. Ninguna de las 4712 en las que las dos calzadas se separan antes de 6 m fallaba: no es el cálculo de la esquina, sino que la calle lateral vuelve a pisar la curva (o el entorno de su otro extremo) más lejos. Ahora esas uniones no dan piezas y dicen `overlap`. No se ha añadido otro algoritmo de esquina.

## Desviaciones
- Soak aplazado: no existe SimCli.
- Sin `/story-readiness` previo.
- TD-213 y TD-214 tenían como disparador tocar `JunctionBuilder.cs` y no se han hecho (piden un archivo no reclamado o quedan fuera de la historia).
- Reclamos de más: además de `data/`, la sesión reclamó `src/Content/RoadJunctionBinding.cs`, `tests/Simulation.Tests/Content/DataFolderTests.cs` y `tests/Simulation.Tests/Time/WorldTimeDataTests.cs` (sin el enlace, un `.jsonc` nuevo hace fallar la carga de `data/`). La historia queda con 6 archivos de código sin contar tests, en el límite.
- La especificación de caminos (regla 1 y tabla de parámetros) aún dice que `union_distancia_min_m` es calculada; ahora es un dato de `data/`. Pendiente de `/propagate-design-change` en la principal.

## Pendiente
- Revisión del systems-designer de los valores nuevos de `data/logistics/roads/junctions.jsonc` (8 m, 10 m y su interpolación), como pide `.claude/rules/data.md`. No está hecha (TD-248).
- Glosario (`min_junction_distance_by_width`, `road_junctions`): lo escribe la principal.

## Decisiones del usuario (2026-12-08)
1. CU-07 se cumple tal como está escrito: las dos calzadas paralelas que se pisan se absorben en una más ancha.
2. CU-15 se cumple: la distancia de fusión sale de `data/`.
3. Solo se fusionan uniones unidas directamente por un tramo.
4. `overlap` cuando la esquina no cabe o la lateral vuelve a pisar la curva (TD-210).
5. Identificadores provisionales desde 2^62.

**Absorción:** dos ramas rectas, paralelas (con la holgura del redondeo), de nodos distintos, cuyas calzadas se tocan o se pisan y que sobresalen cada una por su lado. El borde común va por el centro de la franja compartida; cada tramo conserva su tira; si una rama es más corta, la otra recupera su ancho donde aquella termina.

**Distancia de fusión:** `min_junction_distance_by_width`: puntos (1,5 m → 8 m) y (4 m → 10 m), lineal entre ellos y plana fuera. Se toma el ancho mayor de cada unión y, si difieren, la media de las dos distancias. Con 3 m: 8 + (3 − 1,5) × 2 / 2,5 = 9,2 m (CA-95: 8 m fusiona, 12 m no). La distancia final es la mayor entre esta, la suma de los núcleos dibujados (ángulos agudos) y `separacion_nodos_min_m`.

## Preguntas de la segunda vuelta (resueltas)
1. Decidido (2026-12-08): la distancia de fusión es una curva por ancho en `data/`. Alternativa descartada: un margen único sobre el núcleo dibujado, que no da a la vez los 10 m y los 8 m.
2. Decidido (2026-12-08): también se absorben las calzadas que solo se tocan. Alternativa descartada: `overlap` como en CU-06.
3. Decidido (2026-12-08): si la calzada estrecha queda entera dentro de la ancha, da `overlap`. Alternativa descartada: absorberla dejando su tira sin parte propia.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-010-union-de-un-nodo.md
- Desbloquea: evaluador de caminos

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. — Aplazado: no existe SimCli.
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. — N/A: no cambia lo visible.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: JunctionBuilder.cs, CompoundJunction.cs, JunctionLimits.cs (misma sesión que implementó, sin revisor aparte)
1. En una unión compuesta solo se comprueba que la plataforma cubre los nodos, no toda la calzada que los une — Consecuencia: con un tramo interior curvo o en quiebro, parte de ese tramo puede quedar fuera del polígono y de las celdas por centro — Propuesta: deuda (disparador: evaluador de caminos).
2. `Merge` no comprueba `node_spacing`; hay que llamar a `CheckNodeSpacing` aparte — Consecuencia: el evaluador que lo olvide admite nodos a menos de 2 m — Propuesta: deuda (disparador: evaluador de caminos).
3. `JunctionOverlap` compara todas las aristas entre sí en cada unión, y `Merge` muestrea los arcos de cada nodo tres veces (amplía TD-214) — Consecuencia: coste sin medir en el fantasma (2 ms) — Propuesta: deuda (disparador: medición del fantasma).
4. `JunctionBuilder.cs` (unas 540 líneas) y `CompoundJunction.cs` (unas 320) pasan de 300; `JunctionOverlap` merece archivo propio; `Between` pasa de 30 líneas y `Draw` y `FromRing` de 4 parámetros (amplía TD-213) — Consecuencia: cuesta más leerlo — Propuesta: deuda (disparador: próxima historia que toque estos archivos).
5. ~~Las preguntas 1 y 2 chocan con CU-07 y CU-15~~ — Resuelta en la segunda vuelta.

Fecha: 2026-12-08 (segunda vuelta) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: JunctionBuilder.cs, CompoundJunction.cs, JunctionLimits.cs, RoadJunctionBinding.cs, junctions.jsonc y su esquema (misma sesión que implementó, sin revisor aparte)
6. La tira absorbida llega estrechada al final del tramo, y la unión de su otro extremo la dibuja con el ancho entero — Consecuencia: las dos uniones no casan en ese tramo (malla, huella y celdas) — Propuesta: deuda (disparador: evaluador de caminos o malla de caminos).
7. Se absorbe sin límite de longitud; la regla «Junto a un camino» da solape a dos superficies que se tocan fuera de una unión — Consecuencia: el evaluador puede admitir desde una unión compuesta lo que rechaza sin ella — Propuesta: deuda (disparador: evaluador de caminos).
8. `CompoundJunction.cs` (unas 480 líneas, con `SideBySideRoads` dentro) y `JunctionBuilder.cs` (unas 620) pasan de 300; `Absorb` y `FromRing` tienen 5 parámetros (amplía la 4) — Consecuencia: cuesta más leerlo — Propuesta: deuda (disparador: próxima historia que toque estos archivos; `SideBySideRoads` a su archivo).
9. `min_junction_distance_by_width` no está en el glosario y la especificación sigue diciendo «calculado» — Consecuencia: especificación y datos dicen cosas distintas — Propuesta: arreglar en la principal (glosario y `/propagate-design-change`, con revisión del systems-designer como pide `data.md`).

## Notas de cierre
**Cerrada**: 2026-12-08 · **Criterios**: 7 de 7 (aplazados: ninguno) · **Desviaciones**: soak aplazado (no existe SimCli), sin `/story-readiness`, reclamos de más, especificación de caminos sin propagar y revisión del systems-designer pendiente · **Evidencias**: `CompoundJunctionTests` y `JunctionShapeTests`; tras `git merge main`, `dotnet test TheGrass.sln` da 3820 (Simulation) y 598 (Presentation) en verde, sin omitidos, en tres pasadas; build sin warnings y format sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS (misma sesión que implementó) · **Captura revisada por**: N/A
**Deuda**: cerradas TD-210, TD-211 y TD-212; ampliadas TD-213 y TD-214; nuevas TD-242 a TD-248

## Decisiones fuera del diseño
- Solo se fusionan uniones unidas directamente por un tramo (`CompoundJunction.cs`) · se queda, 2026-12-08
- `overlap` cuando la esquina no cabe o la lateral vuelve a pisar la curva, aunque CU-08 solo cita los límites de la regla 1 (`JunctionBuilder.cs`) · se queda, 2026-12-08
- Identificadores provisionales desde 2^62 (`CompoundJunction.cs`) · se queda, 2026-12-08
- La distancia de fusión es una curva por ancho (`data/logistics/roads/junctions.jsonc`) · se queda, 2026-12-08
- También se absorben las calzadas que solo se tocan (`CompoundJunction.cs`) · se queda, 2026-12-08
- La calzada estrecha entera dentro de la ancha da `overlap` (`CompoundJunction.cs`) · se queda, 2026-12-08
