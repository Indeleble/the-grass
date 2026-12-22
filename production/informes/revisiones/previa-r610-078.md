# Revisión previa: sesion/r610-078 (historia 078, nodos de curva)

> Revisor: r612-previa-078 (solo lectura, Opus) · Fecha: 2026-12-22 · Diff: `main...sesion/r610-078` (`ff3fb262..b6cc1084`, 4 commits)

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre los 5 archivos de producción de la rama: sin hallazgos.
- `comprobar-deuda.ps1 -Rama sesion/r610-078`: EXACTAS TD-528 (disparador `Biarc.cs`, no se cumple) y **TD-529 (disparador cumplido)**; las CARPETA no se cumplen por esta rama. No se ejecutó `dotnet` (revisión de solo lectura): la batería y el hash del día 1 (`b8dd4e089ab7259d`) se toman del «Verde final» de la ficha.

## Lo comprobado (sin defecto)
- **TDD**: `test(...)` en rojo antes de `feat(...)`; fallo inicial por aserción (`through.Count == 2`: pieza `Bend` en el nodo de 30°) y segundo rojo (`Assert.Null(thrown)`, `IndexOutOfRangeException`) antes del arreglo de `RoadPlanEndJoins`.
- **Determinismo**: la decisión «nodo de curva» es entera (`StraightStroke.IsGentleTurn`, `Int128`); el inglete (`RoadPlanJunctions.cs:280-291`) es geometría con `DetMath.Sqrt`/`GeoRound`; `_curveCuts` solo se consulta. El hash de la partida no cambia (SimCli no construye caminos); CA-7 conserva `15157007471281978338` y ningún vector existente se regeneró.
- **Inglete**: derecha/izquierda vistas desde el nodo y cambiadas para la segunda rama (`:254-255`), coherente con `StripRing` y comprobado por la arista compartida en los dos sentidos. Ramas de sentido casi opuesto (el riesgo que señala la autorrevisión) son el caso normal y van bien; el caso degenerado (dos rumbos iguales) lo descarta antes `IsGentleTurn`. Merma de ancho por usar `w/2` en vez de `w/2·sec(θ/2)`: ≤ 0,7 mm por lado a 4 m, bajo la tolerancia.
- **Red y plano iguales**: `OfNetwork` usa el mismo `PlanJunctionSet`, así que una red reconstruida y una incremental dan los mismos cortes (CA-6 lo fija con vectores dorados).
- **Arreglo del IndexOutOfRange** (`RoadPlanEndJoins.cs:35-51`): un extremo libre ya no se une, a menos de `s` del nodo, al tramo con el que comparte su otro extremo. Test propio (`CurveNodeCrossTests.Network.cs:100-122`, el plano 195 de CA-3, rojo antes del arreglo). Correcto y acotado.
- **Cada CA con su test**: CA-1, 2, 3 (lento, 508 comparados), 4, 6, 7, 8 (a los dos lados del radio), 9 y 10. Tangente frente a cuerda (CA-5) discrimina de verdad: medido contra la cuerda faltaría `junction_angle` y el test fallaría.

## Hallazgos
1. **Medio** · `src/Simulation/Roads/RoadPlanEvaluator.cs:369-371` y `:380-397` · coste de `PlanOverlaps` con nodos de curva. Para **cada par** de piezas de una fila unida por nodos de curva, `RunBetween` vuelve a montar el eje entre las dos y `AxisSelfOverlap.Find` lo recorre en O(L²) (`AxisSelfOverlap.cs:21-35`). Escenario: un trazo recto de 10 clics con quiebros de 90° (la 079 lo partirá así siempre) da ≈ 21 piezas y ≈ 330 vértices (≈ 31 cuerdas por arco, δ = 2,95° medido en el test); ≈ 440 pares × (≈ 110)² ≈ 5·10⁶ comprobaciones por evaluación del fantasma, frente a ≈ 10⁵ del mismo trazo sin partir (un `SelfOverlap`); con 20 clics, ≈ 8·10⁷. Crece como N²·L² y nadie lo ha medido. **Arreglo**: hacer el `Find` una sola vez por fila (o solo entre los vértices de una pieza y las cuerdas de la otra) y añadir un test de una cadena larga que fije que el resultado no cambia; si se opta por medir y dejarlo, anotar la medida en la ficha.
2. **Menor** · `tests/Simulation.Tests/Roads/CurveNodeCrossTests.cs:241-246` · la prueba del lazo **sí se debilita**: el último punto de CA-H078-2 («la superficie cubierta difiere de la del plano sin partir en menos de t × perímetro») deja de comprobarse en CU-11. El motivo es cierto (sin partir, el cruce X sale como `Bend`, no como `Junction`) y queda escrito en «Desviaciones», pero lo que lo sustituye (partición y área del borde) es casi tautológico para la cobertura: el borde sale de las propias piezas. Solo `AssertOneSharedCut` vigila los huecos junto a los nodos. **Arreglo barato (solo test)**: comparar con la referencia que sí tiene la unión real en X, es decir, el lazo entero **construido** en una red vacía (como hace CA-3) frente al partido construido, con la misma cota.

## CA-H078-5 `a + 1°` omitido
- **¿Es correcto omitirlo?** Sí. Medido con el corte desactivado, ya fallaba antes de la 078, y el arreglo está en `JunctionBuilder.cs`, fuera de los archivos de la ficha. Por la regla 3 de «Revisión antes de integrar» es una decisión del usuario, no un defecto de la rama. El test queda escrito con `Skip` y su motivo, y la ficha deja el criterio sin marcar.
- **Matiz**: la explicación («la esquina no cabe en un arco de 4,7 m») cuadra a 4 m, donde el alcance es ≈ 7,2 m a 31°. A 1,5 m no explica por sí sola un mismo umbral de 50°: la historia nueva debe empezar midiendo el umbral para cada ancho.
- **¿Historia o limitación?** Merece **historia**. La 079 pone nodos de curva en cada quiebro y el imán (042→050→043…) hará que el jugador enganche a ellos a menudo, así que el rechazo dejará de ser raro. Mientras tanto se acepta como limitación conocida.
- **Pregunta llana para el usuario**: «Si un camino se une a otro justo donde empieza una curva cerrada y llega muy de lado (entre unos 30° y 50°), ¿quieres que el juego lo permita, alargando la esquina del cruce hasta dentro de la curva, o te vale que lo rechace y haya que unirlo un poco antes, un poco después o más de frente?»

## Decisiones aplicadas con la recomendada
- **CA-5 por el lado exterior**: correcta. Por el interior, a θ < 45° el trazo corta el arco a 2R·sen θ: es un cruce, no una unión.
- **Radio mínimo más grande de todos los tipos**: aceptable hoy (todos 3 m). Si un tipo tuviera más radio, los nodos de otros tipos caerían en el `Bend` de antes: peor, pero no roto. Conviene que la principal anote una deuda en `RoadPlanJunctions.cs:240-241`, con disparador «un tipo con `min_curve_radius_m` distinto».
- **Rumbo tomado de la primitiva y no del eje muestreado**: correcta y necesaria (sin ella, 64 mrad y `Bend` a 7,5°).
- **CA-9 sin capa de tablero**: guarda razonable sobre lo que existe.
- **5 archivos de producción** frente al «máximo 4» de la ficha: lo autorizó el prompt; uno de ellos solo cambia la visibilidad de `IsGentleTurn`.

## Repaso de los arreglos (2026-12-22, `fbd0374b..c1f7d28f`, solo lo cambiado; sin `dotnet`)
- **M1, cerrado.** TDD en orden: `test` `fbd0374b` (rojo por aserción, `RowScans` = 240) antes del `fix` `018ee942`. `RowScan` (`AxisSelfOverlap.cs:150-181`) busca el eje de la fila una vez por (fila, anchura) (`RoadPlanEvaluator.cs:427-437`). **Equivalencia con `Find` por tramo comprobada a mano**: `AreApartAndWithin(v, c)` solo mira las cuerdas `v-1`, `v`, `c-1`, `c+1`; dentro de un tramo `[s..e]` que contiene `[Low..High]` todas existen salvo, como mucho, la cuerda `Low-1` (falta si `s = Low`) y la `High` (falta si `e = High`). `PairOf` evalúa justo esos cuatro casos con recortes de `Span` (índices desplazados bien) e `IsIn` (`:143-145`) escoge el que toca. El filtro `IsWithin` es la misma primera condición, invariante al recorte. `RowFirsts` agrupa las filas igual que el bucle anterior (filas contiguas). Guarda de regresión con dos solapes anotados contra `b6cc1084` (`[0, 7]`). El diccionario solo se consulta, así que es determinista. El coste baja a O(L²) por fila más O(pares) por consulta.
- **m2, cerrado.** `Loop_BuiltSplit_CoversWhatTheLoopCutOnItsLinesCovers` (`CurveNodeCrossTests.Network.cs:153-182`) compara con una referencia construida con su X como `Junction` (lo afirma `Assert.Single`). El lazo entero de un tramo no se puede construir (`min_ring`), así que cortarlo solo en mitad de dos rectas, sin arco cerca, es un sustituto válido: los cortes rectos no cambian la cobertura salvo en la tolerancia. La holgura medida es de 8 596 mm² frente a una cota de 181 229 mm².
- **CA-H078-5 `a + 1°`**: el `Skip` cita la decisión del usuario y la historia 083, y la ficha también. Correcto.
- **Archivos**: 6 de producción, en el tope de `CLAUDE.md` sin pasarlo (`AxisSelfOverlap.cs` es el sexto, anotado en la ficha).
- Sin hallazgos nuevos. Observación sin defecto: `RowScans` es un contador `internal` que solo usa el test. Es barato y documenta el coste.

## Para la principal
- TD-529: disparador cumplido y no cabe en la rama (falta `RoadPlanLimits.cs`). Pasarla a `Lista` con historia propia (regla 3 de «Deuda técnica»).
- Al integrar: anotar la deuda del radio más estricto (`RoadPlanJunctions.cs:240-241`). CA-5 `a + 1°` ya tiene la historia 083.

Veredicto: APROBADA
Hallazgos abiertos: 0
