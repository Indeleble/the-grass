# Historia 052a: La red de caminos guarda las piezas de sus uniones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Base (estado derivado de la simulación)
> **Tipo**: Lógica
> **Estimación**: M (Opus: núcleo de caminos)
> **Versión del manifiesto**: 2026-12-12b
> **Rama**: sesion/r1001-052a
> **Última actualización**: 2026-12-27 (implementada por r1001 y arreglada tras la revisión previa; antes, partida de la 052 por r494; criterios concretados por r507)

## Contexto
Primera parte de la [052](historia-052-la-red-publicada-lleva-las-piezas.md) (origen, especificación, prototipo y ADR: ahí; ADR-0016 D3, D4 y D8, ADR-0017 D7, ADR-0010). Aquí solo el **estado**: `RoadNetwork` mantiene sus piezas como dato derivado y las da por trozo. Publicarlas es la [052b](historia-052b-publicar-las-piezas-por-trozo.md).
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
Se conserva la numeración de la 052 (texto de origen en su ficha); donde esta ficha concreta, manda esta. Unidades: metros salvo que se diga; caminos de 1,5 m (distancia de fusión U2 = 8 m, `min_junction_distance_by_width`, `data/logistics/roads/junctions.jsonc:28-31`); trozo de 64 m, como los tests actuales.
**Modelo de pieza (comprobado en `RoadPlanPieces.cs:12-50`)**: una pieza es `(Kind, Id, Index)` con `Kind` ∈ `Strip`, `Junction`, `Bend`, `Footbridge`. Un tramo puede dar varias tiras (`Index`) y quiebros de su trazo (`Bend` con el id del tramo, `Index` ≥ 1). Un nodo de 2 ramas da un `Bend` con el id del nodo, y uno de 3 o más una `Junction`. Un extremo libre no tiene pieza: la tira acaba en escuadra (`StripRing`, `RoadPlanPieces.cs`).
- [x] CA-H052-1: `RoadNetwork` guarda como dato derivado (fuera del hash y del guardado) las piezas de todos sus tramos no finales, calculadas con `RoadPlanPieces.OfNetwork` (`RoadPlanPieces.cs:126`).
  - Estados con pieza: `ConfirmedNotStarted`, `UnderConstruction`, `Blocked`, `Built`, `Cut`, `BeingReplaced` y `Dismantling`.
  - Estados sin pieza: los de `RoadSectionTransitions.IsFinal` (`RoadSectionTransitions.cs:12`).
  - Un nodo que se queda con 2 ramas con pieza pasa de `Junction` a `Bend`; con 1, a extremo libre (sin pieza).
  - Test por estado: un tramo (0;10)→(20;10) llevado a cada estado tiene exactamente una `Strip` con su id, o ninguna si el estado es final. Aserción que falla hoy: la red no tiene piezas.
  - Tests: `ASection_HasItsStripInEveryStateThatIsNotFinal`, `ANodeThatLosesBranches_GoesFromJunctionToBendToLooseEnd`, `RemoveSection_TakesItsPieces`.
  - Dos precisiones de lo que ya hace `OfNetwork`, que manda: un nodo que se queda con 2 ramas **alineadas** es un nodo de curva (historia 078) y no tiene pieza, ni `Bend`; y un tramo en `BeingReplaced` no da tira mientras las obras que lo sustituyen (mismo camino, mismos nodos) no acaban: se dibuja la de las obras (`RoadTerraformingRequest.BranchesAt`).
  - `[PREGUNTA: aplicada la recomendada: un tramo cancelado tras empezar no conserva pieza; lo que deja es obra o material, no camino]`
- [x] CA-H052-2 (reconstruido = incremental). Secuencia:
  1. A (0;40)→(100;40);
  2. B (30;40)→(30;70), que parte A;
  3. C (70;10)→(70;70), una X sobre A;
  4. D (36;40)→(36;10), a 6 m (< 8 m) del nodo de B: unión compuesta U2;
  5. sustituir la parte de C al sur de A (ella `BeingReplaced`, su sustituto `Built`; al final ella queda `Replaced`);
  6. E (0;90)→(20;90), `Cancelled` desde `ConfirmedNotStarted`;
  7. B, `Dismantled` desde `Built`.

  Tras cada paso, las piezas mantenidas por edición son iguales a las de `OfNetwork` sobre todos los tramos vivos. «Iguales» quiere decir: el mismo conjunto de claves `(Kind, Id, Index)`; por clave, el mismo contorno en coordenadas `Mm2` (no en índices, porque la lista de vértices compartida puede numerarse distinto); y el mismo borde como pares de `Mm2`. Tras guardar y cargar (`ImportState` + `RebuildDerived`, `RoadNetwork.Saving.cs:48-89`), lo mismo.
  - Tests: `PiecesKeptByEdits_AreThoseOfTheWholeNetwork` (la secuencia) y `PiecesKeptByRandomEdits_AreThoseOfTheWholeNetwork` (ediciones al azar con semilla), `LoadingOverANetworkWithPieces_LeavesOnlyThoseOfTheSave` (cargar sobre una red ya leída).
- [x] CA-H052-3: una edición rehace solo las piezas que toca (la definición íntegra está en la 052). Test con un contador interno de piezas rehechas (`internal`, para el test):
  - (a) añadir F (0;90)→(100;90), lejos de todo, rehace 1 pieza: su tira (sus extremos son libres).
  - (b) el paso 4 de CA-H052-2, con F ya puesta, rehace exactamente 9 piezas: las 7 tiras de A (0–30), A (36–70), B, D, C norte, C sur y A (70–100), y las 2 plataformas de la U2 (30/36) y de la X (70). Quita la tira de A (30–70) y no toca la de F.
    - A (30–36) no tiene tira: une dos nodos de la misma U2 (6 m, menos que la distancia de fusión de `junctions.jsonc:29-30`) y queda bajo su plataforma (`IsUnderOnePlatform`, `RoadPlanPieces.cs:265`, `:317-319`). La versión anterior contaba 10 con esa tira (previa r508, M2).
  - Las cifras salen a mano de la definición. Si la sesión ve que la definición da otra cosa en este caso, para y lo dice. Sale 9.
  - Precisión a «cambia de estado» de la 052 (previa r1007, hallazgo 2): solo cuenta como edición el cambio que puede cambiar el dibujo, es decir, si el tramo pasa a ser final o deja de serlo, a `BeingReplaced` o deja de serlo, o a tener las obras sin acabar o deja de tenerlas (`RoadTerraformingRequest.AreDrawnTheSame`). Entre `ConfirmedNotStarted`, `UnderConstruction` y `Blocked`, y entre `Built`, `Cut` y `Dismantling`, no se rehace nada.
  - Coste (previa r1007, hallazgo 1): el paso 4 calcula las piezas una sola vez.
  - Tests: `AFarRoad_RemakesItsStripAlone`, `ATeeThatFusesWithAnother_RemakesBothJunctionsAndTheirStrips`, `ATeeThatFusesWithAnother_IsWorkedOutOnce`, `AStateThatIsDrawnTheSame_RemakesNothing`, `ASectionBeingReplaced_ThatIsDismantledInstead_IsDrawnAgain`.
- [x] CA-H052-5 (no regresión: hoy ya pasa, porque `WriteState`, `RoadNetwork.cs:268-294`, no escribe piezas): el hash del estado es el mismo con y sin piezas. El punto del día 1 12:00 (SimCli) no cambia: `b8dd4e089ab7259d` el 2026-12-20. El `f0111ffd7b28c296` que citaba esta ficha es el de la línea base de 30 días y está superado. Hoy es `1622e6deff71784a`. Test: `ReadingThePieces_DoesNotChangeTheHash`.
- [x] CA-H052-6: tres planos, uno tras otro: (a) la recta (0;10)→(20;10) sobre la red vacía; (b) una T de (10;10) a (10;30); (c) una X de (15;0) a (15;30). En cada uno, `RoadPieces.CanonicalHash(1, [piezas del plano de la 038])` (`RoadPlanPieces.cs:59`, con la tolerancia de `geometric_tolerance_m`) es igual al de todas las piezas de la red después de construirlo con `BuildRoadHandler`. Aserción que falla hoy: la red no tiene piezas. Test: `PiecesOfABuiltPlan_AreThoseOfThePlan`.
- [x] CA-H052a-7 (nuevo; lo pide CA-H052-4 de la 052b): `RoadNetwork` da las piezas de un trozo.
  - Piezas: las enteras cuya caja envolvente toca el trozo, con `RoadNetwork.ChunkRange` y bordes incluidos, igual que `SectionsNear`.
  - Borde: las aristas de `RoadPieces.Border` de la red entera que pertenecen a esas piezas; no se recalcula sobre el subconjunto.
  - Test: con una T en (50;10) y ramas hasta (20;10), (100;10) y (50;40), el trozo 1 (x ≥ 64) da solo la tira este, y su borde no incluye la arista que esa tira comparte con la plataforma.
  - Tests: `PiecesInChunk_AreThoseThatTouchIt_WithTheirBorderOfTheNetwork`, `PiecesInChunk_APieceThatEndsOnTheBorder_IsInBothChunks`, `PiecesInChunk_AfterARoadIsCancelled_AreGone`.
  - `[PREGUNTA: aplicada la recomendada: «toca» = la caja envolvente del contorno toca el trozo, como en el índice de ejes]`

## Archivos
Producción: 5: los 4 previstos y `RoadTerraformingRequest.cs`, por el hallazgo 2 de la previa.
- src/Simulation/Roads/RoadNetworkPieces.cs (nuevo: piezas derivadas, índice por trozo, reconstrucción, actualización por edición y las lecturas `Pieces()`, `PiecesInChunk(chunk)` y `HasPieces` de `RoadNetwork`)
- src/Simulation/Roads/RoadNetwork.cs (avisa de la edición en `Insert`, `Transition` y `RemoveSection`; `Split` pasa por los dos primeros; `SetWaterCut`, `Replace` y `HandOverReplacements` no cambian la geometría)
- src/Simulation/Roads/RoadNetwork.Saving.cs (`Create` recibe las reglas; `RebuildDerived` empieza las piezas de nuevo)
- src/Simulation/Roads/RoadTerraformingRequest.cs (`AreDrawnTheSame`, junto a `BranchesAt`, que es quien lee el estado)
- src/Simulation/Session/SessionRoads.cs (pasa `Rules` a `RoadNetwork.Create`)
- Tests: `RoadNetworkPiecesTests.cs` (nuevo); `CurveNodeCrossTests.Game.cs`, `RoadNetworkPublisherTests.cs` y `RoadNetworkSavingTests.cs` pasan las reglas a `Create`; el primero añade `LoadInto`

**Constructor sin reglas** `[PREGUNTA: aplicada la recomendada]`: el constructor público `RoadNetwork(chunksX, chunksZ, side)` (`RoadNetwork.cs:40`) lo usan unos 15 archivos de test. Se conserva, y una red creada así no guarda piezas: lo dice una propiedad (nombre provisional `HasPieces`), y pedírselas lanza `InvalidOperationException`, igual que `WriteState` sin tipos (`RoadNetwork.Saving.cs:41-42`). Así esos tests no se tocan. Un test lo fija: una red sin reglas no tiene piezas y pedirlas lanza (`ANetworkWithoutRules_HasNoPieces`).

## Fuera de alcance
Publicarlas por trozo (052b); usarlas en el campo de distancias (023c); la cota; el fantasma (046); el remate redondo (D-1).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final**.

**Fallo inicial** (2026-12-27, con firmas vacías): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadNetworkPiecesTests" -m:1` → 24 con error, 5 superados. Fallan por aserción: `PiecesKeptByRandomEdits… seed 1, edit 2: missing Strip 1/0 …`, `PiecesInChunk… Assert.Single() Failure: The collection was empty`. Los 5 que ya pasan son los estados finales de CA-H052-1, que piden cero piezas.

**Verde final** (2026-12-27):
- Historia: 29 superados. Rápidas de la solución: 14.112 superados, 0 fallan, 1 omitido. Lentas en Release de Roads, Session y SimCli: 87 superados, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base.
- Barrido temporal (no queda en la rama): 900 secuencias de 90 ediciones, incremental = entero en todas. Sin mirar más allá de las uniones editadas falla el 17 % (108 de 632); las cuatro semillas fijas del test salen de esas.
- Coste en Release, malla densa de calles de 12 m (caso malo, una sola medida, con otra sesión abierta): red entera de 200 tramos 20 ms y de 800, 172 ms; una edición, 9-31 ms con las dos, así que no crece con la red. Hoy nadie lee las piezas en una partida y no se paga. Lo mide la 052b (CA-H052b-2), porque el publicador las leerá en el paso.
- Soak corto: no se pasa. Las piezas no entran en el hash y ninguna partida las lee todavía.

**Arreglos de la previa** (r1007, 2026-12-27; los cuatro hallazgos):
- Fallo inicial: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~RoadNetworkPiecesTests" -m:1` → 9 con error, 31 superados. `ATeeThatFusesWithAnother_IsWorkedOutOnce`: `Expected: 1, Actual: 2`; los 8 casos de `AStateThatIsDrawnTheSame_RemakesNothing`: `Expected: 8, Actual: 16`. El de la carga sobre red usada es cobertura y pasa a la primera; comprobado que falla si se quita cualquiera de los cinco `Clear()` de `Restart`.
- Verde final: historia, 40 superados. Rápidas de la solución: 14.123 superados, 0 fallan, 1 omitido. Lentas de Roads en Release: 30 superados, 0 fallan.
- SimCli Release, semilla 1, día 1: 12:00 `1622e6deff71784a`, 24:00 `1ba03d3a9faf04ae`, los de la línea base.
- Barrido temporal repetido (no queda en la rama), con todos los cambios de estado al azar: 900 secuencias de 90 ediciones, incremental = entero en todas.
- Coste en Release, malla de calles de 12 m, 40 ediciones, antes y después con el mismo test temporal (una medida de cada, con otras sesiones abiertas; vale la comparación, no la cifra):

| Edición y lectura, mediana (máx.) | 220 tramos | 840 tramos |
|---|---|---|
| Añadir un tramo, antes | 13,9 ms (87) | 9,7 ms (17,6) |
| Añadir un tramo, después | 7,8 ms (9,5) | 6,7 ms (12,1) |
| Empezar su obra, antes | 14,0 ms (109) | 9,7 ms (17,1) |
| Empezar su obra, después | 0,17 ms (0,7) | 0,13 ms (0,7) |

  Lo de «después» al empezar la obra es solo leer el trozo. Los cálculos de las 40 vueltas (añadir, empezar, cancelar) pasan de 240 a 80. La red entera cuesta lo mismo que antes (viene de la 038).

**Decisiones propias**:
- `[PREGUNTA: aplicada la recomendada]` Una edición solo anota lo que toca; las piezas se rehacen al leerlas, una vez para todas las ediciones de la orden. Sin eso, partir A y añadir D rehace más de las 9 de CA-H052-3 (b).
- `[PREGUNTA: aplicada la recomendada]` Lo que queda más allá de las uniones editadas (la unión del otro extremo, o la que sigue tras nodos de curva) se calcula y solo se sustituye, y se cuenta, si ha cambiado. La definición de la 052 no lo nombraba y sin ello las piezas se quedan viejas.
- Un cambio de estado que se dibuja igual no cuenta como edición (previa r1007, hallazgo 2; sustituye a la decisión de contarlos todos).

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la revisión independiente previa a integrar) · Archivos: los 4 de producción y `RoadNetworkPiecesTests.cs`
- Arquitectura y determinismo: sin Godot, sin azar ni reloj; los diccionarios solo se consultan y lo que se recorre está ordenado. Nada nuevo en `WriteState`.
- `RoadNetwork.Create` queda con 5 parámetros (umbral orientativo: 4): el quinto es obligatorio para que ninguna partida se quede sin piezas por olvido.
- `RoadNetwork.cs` ya pasaba de 300 líneas; aquí crece 3.
- Sin sugerencias pendientes.
- Tras la previa r1007 (CON DEFECTOS, 4 hallazgos): los cuatro arreglados en la rama; falta el repaso del revisor.

## Dependencias
- Depende de: 038 (Implementada, en `main`); 013a y 013b (Hechas). No espera a ninguna otra historia (la 060 está descartada). Criterios de núcleo revisados como `qa-tester` (r507).
- Sin choque por archivo con la cadena 066 → 067 → 065a → 065b (la 065b solo toca presentación; las otras tocan `RoadPlanPieces.cs`, `RoadPlanTopology.cs`, que esta no toca). Sí cambian lo que da `OfNetwork` en trazos con anillo o que pasan junto a sí mismos; los casos de esta ficha son rectos y no les afectan.
- Desbloquea: 052b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Derivado fuera del hash: punto del día 1 12:00; soak corto de 10 días si la partida del soak construye caminos, por el coste.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
