# Historia 079b: La unión de un cruce sigue la curva más allá del nodo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso
> **Rama**: sesion/r820-079b
> **Capa**: Núcleo (evaluación del plano)
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: CA-H079-7c. El bloqueo de r691 (2026-12-23) mostró que el problema es de la unión: la rama X→N acaba en el nodo de curva N y la plataforma no cabe (`overlap(0;0)`); la exención de contacto no lo arregla.
**Decisión del usuario (2026-12-24):** «que la unión siga la curva». Sustituye a la exención del 2026-12-22. El nodo de curva se mantiene.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 y fila de CU-05, ya cambiadas. **Requisitos**: TR-trazado-012
**ADR**: ADR-0016 (aprobado), D4, D8 y nota del 2026-12-21. No cambia: la tira que queda es la del tramo siguiente, con su identificador; el tramo cubierto no tiene tira, como bajo una unión compuesta.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna
**Absorbe**: caminos 034 (TD-533): la regla vale igual para tramos del plano y de la red.

## Regla
1. **Rama continuada.** La rama de una unión sigue por cada nodo de curva (`IsCurveNode`) y se le añaden tramos solo hasta que cabe el corte (079b-3); nunca pasa del primer nodo que no sea de curva. Lo que pide el corte lo da `CoreRadius`, que no depende de lo larga que sea la rama, más la separación entre los nodos de la unión si es compuesta. Dos casos llevan la cadena entera:
   - la unión del otro extremo es otra y queda, medida por la cadena y no en línea recta, a menos de la suma de lo que piden las dos: las dos uniones dan la misma cadena, recorrida en sentidos opuestos;
   - la rama va junto a otra paralela de la misma unión: cortada antes, la vecina se abriría a su ancho encima del camino que sigue.

   **Identidad.** Solo si las dos uniones son distintas y las dos llevan la cadena entera, se llama en ambas igual, con el `SegmentId` más bajo de sus tramos: así `JoinFarEnds` las empareja y cada una sabe dónde corta la otra. En cualquier otro caso cada rama lleva el de su primer tramo, también si solo un extremo lleva la cadena entera (la rama junto a otra paralela); aunque ese nombre coincida con el que usa la otra unión, `JoinFarEnds` no las empareja (hecho y probado en la 079b-3).
   `[PREGUNTA: aplicada la recomendada]` Este límite y esta identidad salen de la previa de r691. Vale para tramos del plano y construidos; los vecinos de la cadena entran en el `PlanJunctionSet`.

   **Cadena que vuelve a la misma unión** (un anillo en un cruce, o una vuelta larga entre dos nodos ya fundidos). Sus dos extremos son dos ramas distintas: cada una lleva solo los tramos que pide su corte y el nombre de su primer tramo. Como la cadena tiene al menos un nodo de curva, los dos nombres son distintos. Si los dos cortes suman más que la cadena, `overlap`; nunca una excepción. Con un solo nombre, `AxesOf` lanza en el mismo nodo y la vuelta entre nodos fundidos da `overlap`; con dos, se construye (probado en la 079b-3: `Merge_ChainBackToItsOwnCrossing_NeedsANameForEachEnd` y `Merge_LongWayRoundBetweenFusedNodesWithANameForEachEnd_IsBuilt`). Como qué nodos se funden sale de `Merge`, se decide con las uniones ya fundidas y, si cambia, se vuelve a fundir.
   `[PREGUNTA: aplicada la recomendada]` Sale de la 3.ª pasada de la previa de r691.

   **Sin fusión a través de una curva** (hecho y probado en la 079b-3). Dos uniones unidas por una cadena con nodos de curva no se funden, aunque estén más cerca que la distancia mínima: son dos si caben los dos cortes, y `overlap` en las dos si no. Si ya se funden por otro camino, vale la regla de la cadena que vuelve a la misma unión; la geometría da `overlap` si aun así recibe un solo nombre, porque la plataforma no la cubre.
   `[PREGUNTA: aplicada la recomendada]` ADR-0016 D4 funde por distancia sin distinguir si el camino que une las uniones gira.
2. **Hasta donde llega la plataforma.** El corte se mide sobre la cadena. Un tramo entero por debajo del corte no tiene tira; el siguiente empieza en lo que resta. Un nodo cubierto no tiene corte de curva. Las rampas reciben esos cortes repartidos por tramo.
3. **Solape.** Un tramo cubierto en parte se compara con los demás caminos **de esa unión** solo desde el corte. Contra cualquier otro camino se compara entero.
4. `node_spacing` no cambia.

`[PREGUNTA: aplicada la recomendada]` Si la plataforma pasa de dos nodos de curva seguidos (inicio y fin del redondeo), la rama sigue por los dos: la especificación dice «hasta donde llegue la plataforma». A 35° con 1,5 m hace falta.

## Criterios de aceptación
Planos escritos a mano, un tramo por par de nodos (no depende de la 079). Anchos y `s` leídos de `data/`. Planos de partida: `CurveNodeBesideACrossingTests` de `0b34d9a9`. Salvo donde se dice, el redondeo se aleja de B.
- [ ] CA-H079b-1: a 35° con 1,5 m, N a 2 m y a 2,6 m de X, y la T que nace en B en X → Construible. Hoy: `overlap`.
- [ ] CA-H079b-1b: dos ramas de 4 m a 90°, cada una con su nodo a 2,5 m de X → Construible. Hoy: `overlap`. A 35° con 1,5 m y N, N′ a 2 m → sin `overlap` (puede haber `node_spacing` entre N y N′).
- [ ] CA-H079b-2: a 90°, N a `s` → Construible (hoy `overlap(0;0)`); a `s − 1` mm → `node_spacing` y sin `overlap`.
- [ ] CA-H079b-3: CA-1 sobre un camino construido R → Construible; al construirlo, N está en la red y X tiene 4 ramas. Hoy: `overlap`.
- [ ] CA-H079b-4 (caminos 034): junto a un camino **construido** y redondeado junto a X, la configuración de CA-1b → sin `overlap`. Hoy: `overlap`.
- [ ] CA-H079b-5: piezas de CA-1, del plano y luego de la red: ninguna tira para X→N; la de N→M empieza en el corte y comparte sus vértices con la plataforma; sin huecos ni solapes.
- [ ] CA-H079b-6 (en contra): `overlap` si (a) la curva vuelve hacia B fuera de la unión, (b) un camino que no es de la unión toca la rama, dentro o fuera de ella, (c) N es una esquina y no un nodo de curva.
- [ ] CA-H079b-7 (en contra): dos cruces unidos por una cadena con nodos de curva cuyos dos cortes suman más que la cadena → `overlap`. Si caben, la tira es la misma vista desde las dos uniones, también con un camino paralelo que comparte borde con ella en un extremo o en los dos. La geometría está probada en la 079b-3; aquí, con planos. Caso añadido: dos cruces a menos de la distancia mínima unidos por una cadena larga en U, cuyas plataformas se pisarían → `overlap` o `node_spacing`.
- [ ] CA-H079b-8: en ladera, los niveles de la superficie por debajo del corte están en el plano de la plataforma, también pasado N.
- [ ] CA-H079b-9 (guarda): un plano hoy construible con nodos de curva fuera del alcance de una unión da la misma clase, motivos y piezas.
- [ ] CA-H079b-10: el orden de las secciones no cambia la clase ni los motivos.
- [ ] CA-H079b-11 (guarda; la geometría la arregla y la prueba la 079b-3): en una unión compuesta, dos caminos paralelos que se tocan, uno con la rama continuada por un arco → piezas sin huecos ni solapes, o `overlap`; nunca un borde compartido por la prolongación de la recta.
- [ ] CA-H079b-12 (coste): un camino de 200 nodos de curva entre dos cruces lejanos da a cada unión solo los tramos que pide su corte: el número de aristas de sus piezas es el mismo que con 5 nodos de curva.
- [ ] CA-H079b-13: un camino en anillo con las esquinas redondeadas que empieza y acaba en el mismo cruce, largo → Construible, sin excepción, con dos ramas de nombre distinto.
- [ ] CA-H079b-14 (en contra): el mismo anillo, más corto que sus dos cortes → `overlap`, sin excepción.
- [ ] CA-H079b-15 (guarda): dos T ya fundidas por un tramo corto y una vuelta de 100 m con nodos de curva entre ellas → Construible, como hoy.
- [ ] CA-H079b-16: junto a una rama paralela en un solo extremo, la cadena entera lleva el nombre de su primer tramo, y el otro extremo el del suyo → la misma clase con los tramos numerados en los dos sentidos.

Las cifras de CA-1b no se han medido con la rama continuada. Si tras implementar queda `overlap` más allá del corte, se para y se informa; no se amplía la exención.

## Archivos (4, recontados sobre `main` 2026-12-25, con la 033 y la 068 integradas)
- `src/Simulation/Roads/RoadPlanJunctions.cs` (`BranchesAt` `:343`, vecinos `:115-128`, `:182` y `:305`, `MergeNodes` `:216`, `LayPlatform` `:459`)
- `src/Simulation/Roads/CurveBranches.cs` (nuevo: la cadena de una rama y lo que cubre cada corte; `RoadPlanJunctions.cs` ya pasa de 550 líneas)
- `src/Simulation/Roads/RoadPlanPieces.cs` (`AddStrip` `:251-270`, `CutAt` `:383-406`)
- `src/Simulation/Roads/RoadPlanEvaluator.cs` (`Overlaps` y `PlanOverlaps` `:356-389`)

`RoadPlanRamps.cs` no cambia (recibe más cortes). Tampoco `StripParts.cs` ni `StripRings.cs`, que salieron de `RoadPlanPieces.cs` con la 068: reciben los extremos ya cortados. Si hiciera falta un sexto archivo de producción, se para.

Tests: `tests/Simulation.Tests/Roads/CurveNodeBesideACrossingTests.cs` (reescrito).

## Qué cambia en el hash, la huella y el soak
Cambia la clase y las piezas de planos que hoy salen `overlap`. Guardado sin cambios de formato. Punto del día 1 12:00 sin cambios (`85950f9b58720786` a 2026-12-25; SimCli no construye caminos).

## Fuera de alcance
Quitar o mover el nodo; fundir uniones a través de nodos de curva (U2); trazos sin partir en los que el cruce cae junto a un arco sin nodo.
El aviso antes del clic (`src/Presentation/Tools/MagnetAnnouncement.cs`) no cambia ni necesita historia: solo comprueba el número de ramas y el ángulo (`CheckBranchCount`, `CheckAngles`), que salen de la dirección en el nodo, igual con o sin continuación. Nunca calcula si la plataforma cabe, así que no puede anunciar un `overlap` que el evaluador no da.

## Dependencias
- Depende de: 079b-3. La caminos 033 y la herramientas 068 (mismos archivos) ya están integradas.
- Desbloquea: 079 (CA-H079-7c), 090 (partir `RoadPlanJunctions.cs`, después) y cierra la caminos 034.
- Núcleo: la principal decide si los criterios pasan por `qa-tester` antes de repartirla.

## Evidencias
**Antecedente** (r691, 2026-12-23, exención descartada, `120ea32a`): 847 tests de `Roads` pasan y 6 fallan. La unión en X con 1,5 m cabe desde N a 2,8 m (90°) y 6 m (35°); con 4 m a 90° y N a 2,5 m no cabe. La rama de hoy acaba en el primer punto del trazo (`AxisBranch.StopsOf`).
**Fallo inicial** (2026-12-25): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~CurveNodeBesideACrossingTests"`: fallan los de los criterios 1 a 8, 12 y 13. Pasan los de guarda (9, 10, 14, 15) y los de rechazo que ya se rechazaban. Líneas:
- `NodeOfACurveBesideACrossing_JustOutOfTouch_IsBuildable` y `NodeOfACurve_AtTheSpacing_IsBuildable`: `NotBuildable: overlap(0;0)`.
- `OnTheJunctions_*_Fit(s)`: `Assert.Null() Failure … Actual: JunctionCause { Reason = overlap, First = 0, Second = 0 }`.
- `CrossingBesideTheNodeOfABuiltRoad_IsBuilt`: `NotBuildable: overlap(2) overlap(0;0)`.
- `LongRoadOfCurveNodes_…`: `Assert.True() … JunctionCause { Reason = overlap … }`.
- `PiecesPastTheNode_StartAtTheCut`: `edges … and … meet`.
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Se ve el cruce junto a una curva: captura.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
