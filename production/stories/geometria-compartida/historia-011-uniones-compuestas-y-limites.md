# Historia 011: Uniones compuestas, identificadores estables y límites como causas

> **Épica**: geometria-compartida (`production/epics/geometria-compartida.md`)
> **Estado**: En curso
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
- [ ] CU-07: dos T a 3 m en lados opuestos, ramas de 4 m, se fusionan en una compuesta de 4 ramas; a 10 m con ramas de 1,5 m quedan separadas; una T y una X a 2 m, compuesta de 5 ramas; dos nodos a menos de `separacion_nodos_min_m` sin enganche dan la causa `separacion_nodos`. **Parcial:** la T y la X a 2 m solo se cumplen si la rama de la T se aparta (probado a 135°); con las tres ramas a 90° dos calzadas de 4 m paralelas a 2 m se pisan y se da `overlap` (ver Preguntas). El resto, en `CompoundJunctionTests`.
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

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Geometry/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CompoundJunctionTests|FullyQualifiedName~JunctionShapeTests"`
- Tests de `CompoundJunction` y `JunctionLimits`: `System.NotImplementedException` (solo firmas).
- TD-210, `Build_RoadAtAnAngleOnATightCurve_PartitionsOrSaysOverlap`: `r=9989 curve=3000 side=4000 at 51, 10342: The edges ... cross.`
- TD-210, `Build_AnyCurvedJunction_NeverThrowsNorOverlaps`: `The edges ... cross.`
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — 3702 (Simulation) y 598 (Presentation) pasan, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` sin cambios.

**Causa de TD-210** (sondeo con semilla 210, 9000 T sobre curva de 5,5–10 m, lateral de 8–20 m; antes del cambio): 4134 daban piezas solapadas y 38 ninguna pieza. Ninguna de las 4712 en las que las dos calzadas se separan antes de 6 m fallaba: no es el cálculo de la esquina, sino que la calle lateral vuelve a pisar la curva (o el entorno de su otro extremo) más lejos. Ahora esas uniones no dan piezas y dicen `overlap`. No se ha añadido otro algoritmo de esquina.

## Desviaciones
- Soak aplazado: no existe SimCli.
- Sin `/story-readiness` previo.
- TD-213 y TD-214 tenían como disparador tocar `JunctionBuilder.cs` y no se han hecho (piden un archivo no reclamado o quedan fuera de la historia).

## Preguntas (aplicada la recomendada)
1. [PREGUNTA: aplicada la recomendada `overlap` para la T y la X a 2 m con todas las ramas de 4 m a 90°] CU-07 dice «Limpia», pero dos calzadas paralelas de 4 m a 2 m se pisan (CU-06 llama a eso solape). Alternativa: que la plataforma compuesta las absorba como una calzada más ancha (algoritmo nuevo).
2. [PREGUNTA: aplicada la recomendada `union_distancia_min_m` calculada de la forma (distancia del nodo al punto más lejano del núcleo)] Da 8,9 m con ramas de 4 m y 5,7 m con 1,5 m, no los ≈10 y 8 m citados. Con eso, CU-15 «separados 6 m, ramas de 1,5 m» no se fusiona, contra lo que espera. Alternativa: tabla o factor en `data/`.
3. [PREGUNTA: aplicada la recomendada fusionar solo uniones unidas directamente por un tramo] Dos uniones sin tramo entre ellas, o separadas por un nodo de 2 ramas, no se fusionan.
4. [PREGUNTA: aplicada la recomendada `overlap` cuando una esquina no cabe en una rama o la calle lateral vuelve a pisar la curva] CU-08 dice «Limpia si cumple los límites de la regla 1»; esto añade el solape. Alternativa: otro código.
5. [PREGUNTA: aplicada la recomendada identificadores provisionales desde 2^62] Así el nodo existente conserva el nombre de la unión compuesta.

## Dependencias
- Depende de: production/stories/geometria-compartida/historia-010-union-de-un-nodo.md
- Desbloquea: evaluador de caminos

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: JunctionBuilder.cs, CompoundJunction.cs, JunctionLimits.cs (misma sesión que implementó, sin revisor aparte)
1. En una unión compuesta solo se comprueba que la plataforma cubre los nodos, no toda la calzada que los une — Consecuencia: con un tramo interior curvo o en quiebro, parte de ese tramo puede quedar fuera del polígono y de las celdas por centro — Propuesta: deuda (disparador: evaluador de caminos).
2. `Merge` no comprueba `node_spacing`; hay que llamar a `CheckNodeSpacing` aparte — Consecuencia: el evaluador que lo olvide admite nodos a menos de 2 m — Propuesta: deuda (disparador: evaluador de caminos).
3. `JunctionOverlap` compara todas las aristas entre sí en cada unión, y `Merge` muestrea los arcos de cada nodo tres veces (amplía TD-214) — Consecuencia: coste sin medir en el fantasma (2 ms) — Propuesta: deuda (disparador: medición del fantasma).
4. `JunctionBuilder.cs` (unas 540 líneas) y `CompoundJunction.cs` (unas 320) pasan de 300; `JunctionOverlap` merece archivo propio; `Between` pasa de 30 líneas y `Draw` y `FromRing` de 4 parámetros (amplía TD-213) — Consecuencia: cuesta más leerlo — Propuesta: deuda (disparador: próxima historia que toque estos archivos).
5. Las preguntas 1 y 2 chocan con filas de `pruebas.md` (CU-07, CU-15) — Consecuencia: el evaluador de caminos no podrá cumplirlas tal como están — Propuesta: decidir antes de crear sus historias.
