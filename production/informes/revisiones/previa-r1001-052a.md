# Revisión previa: sesion/r1001-052a (historia herramientas 052a, la red guarda sus piezas)

> **Fecha**: 2026-12-27 · **Revisor**: sesión r1007-previa-r1001 (solo lectura, Opus) · **Diff**: `main...sesion/r1001-052a` (`282764a7b` test → `76e1cc410` test → `b7d02d530` feat → `44e7f414d` docs)
> **Repaso**: 2026-12-27, sesión r1011-repaso-r1001 (solo lectura, Opus), solo `8e4a3fd3a..a7b3b9f17` y el propio `8e4a3fd3a` (sus tests)

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos
Sin compilar ni medir: los tests, el hash y los tiempos son los de la ficha. Premisas, historia, `validar-docs.ps1` y `git diff --check`: limpios.

1. **Cálculo único: arreglado.** `Refresh` empieza con `WithTheirJunctions(edited ∪ NodesOf(dueños editados))`.
   - **Mira al menos los mismos nodos que antes.** La vuelta que se ahorra solo servía para llegar a ese conjunto, porque los dueños editados están siempre en `changed`. Lo que esa vuelta encontraba cambiado más allá se compara ahora en la primera, cuyo alcance contiene al anterior.
   - **El bucle sigue** si algo cambia más lejos, y los dueños que se rehacen siempre son los mismos (`isEdited` se calcula antes de ampliar).
   - **Uniones que cambian de nodo menor**: sus miembros de antes siguen en `looked`, así que las piezas del dueño antiguo se quitan.
2. **`Transition` sin edición: arreglado, sin piezas viejas.**
   - **Lo que las piezas leen del estado** es solo si el tramo es final (`HasLiveSection` y el índice por trozo) y lo que mira `BranchesAt`: `BeingReplaced` y obras sin acabar. `PlanJunctionSet` y `RoadPlanPieces` no leen nada más; tampoco `IsCut`, `HasStarted` ni `ReplacementOf`.
   - **Recorrida la tabla de transiciones**, solo se saltan las que van entre `ConfirmedNotStarted`, `UnderConstruction` y `Blocked`, y entre `Built`, `Cut` y `Dismantling`. Entrar o salir de `BeingReplaced`, acabar la obra y todo estado final siguen anotando la edición, también desde `EndReplacementsBy` y `Split`.
   - `Revision` sube siempre: el publicador sigue viendo el estado nuevo.
3. **Coste en la 052b: arreglado.** CA-H052b-2 mide los tres pasos contra los 0,3 ms y dice qué se hace si no caben.
4. **Carga sobre una red usada: arreglado.** El test compara la red entera y cada trozo. Cubre los cinco índices de piezas; los otros dos `Clear()` de `Restart` (ediciones sin leer) no los ejercita. No lo cuento como hallazgo: el código es correcto y una partida carga siempre sobre una red recién creada, sin nada pendiente.

Queda apuntado, porque no se puede solucionar aquí: TD-465 (filas muertas), en caminos 035, que ahora exige que las piezas olviden lo purgado (CA-H035-6); y el coste por paso, en la 052b, que es quien leerá las piezas.

# Primera revisión (r1007)
Veredicto de entonces: con defectos, 4 hallazgos, todos arreglados arriba.

No he encontrado ningún caso en que las piezas salgan mal. Los defectos son de coste (1 y 2), de destino (3) y de cobertura (4). Los cuatro se arreglan en la rama y son los mismos que cuentan como deuda solucionable.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Roads y Session de la rama), `comprobar-historia.ps1 -Rama` y `git diff --check`: sin hallazgos.
- `comprobar-deuda.ps1 -Rama`: una EXACTA, TD-465 (filas muertas en `RoadNetwork.cs`), que ya tiene destino: caminos 035. El resto son de carpeta.
- No he compilado ni medido nada. Las cifras de tiempo y de tests son las de la ficha; los hallazgos salen de leer el código.

## Hallazgos
Rutas en `src/Simulation/Roads/` de la rama.

1. **[MEDIO] Casi toda edición calcula las piezas dos veces y tira la primera.**
   - **Dónde**: `RoadNetworkPieces.cs:108-126` (`Refresh`).
   - **Qué pasa**: `changed` incluye siempre los tramos de los nodos editados (`:115-116`), y `NodesOf` da sus dos extremos (`:142-152`). Si uno de esos tramos acaba en un nodo que no está en `looked`, hay `further` y se repite la vuelta, aunque no haya cambiado nada allí. La primera vuelta ya ha pagado un `RoadPlanPieces.OfNetwork` entero.
   - **Escenario**: cualquier tramo nuevo que se una a un camino existente, o un cambio de estado en un tramo con vecinos. En el paso 4 de CA-H052-2, la X de (70;40) lleva a (100;40), (70;10) y (70;70), que no están editados. Solo se libra un tramo suelto.
   - **Consecuencia**: es parte de los 9-31 ms por edición en malla densa. Cuánto baja hay que medirlo.
   - **Arreglo**: empezar con `looked = WithTheirJunctions(edited ∪ NodesOf de los dueños editados)`. La primera vuelta actual llega siempre como mínimo a ese conjunto, así que el resultado no debería cambiar. Test antes: contador interno de cálculos, uno solo en el paso 4 de CA-H052-2. Deben seguir en verde las 9 piezas y las cuatro semillas. Volver a medir y anotarlo en la ficha.
2. **[MENOR] Un cambio de estado que no puede cambiar el dibujo rehace las piezas.**
   - **Dónde**: `RoadNetwork.cs:189`. Es la tercera `[PREGUNTA]` de «Decisiones propias».
   - **Qué pasa**: de la condición de un tramo, las piezas solo dependen de tres cosas: si es final, si es `BeingReplaced` y si sus obras no han acabado (`RoadTerraformingRequest.cs:113-120`, `:149-150`). `ConfirmedNotStarted` ↔ `UnderConstruction` ↔ `Blocked`, `Built` ↔ `Cut` y pasar a `Dismantling` desde esos dos no cambian ninguna.
   - **Escenario**: al empezar la obra de un camino (`RoadWorkProgress.cs:40`), cada tramo que arranca obliga a rehacer su entorno para dar lo mismo. Hoy no se paga; con la 052b, que leerá al cambiar `Revision`, sí, dentro del paso.
   - **Arreglo**: llamar a `Edit` en `Transition` solo si cambia una de esas tres cosas. `UnderConstruction` → `Built` sigue contando. Test antes: `PiecesRemade` no sube con `UnderConstruction`, `Blocked` ni `Cut`, y las piezas siguen siendo las de la red entera. Anotar en la ficha la precisión a CA-H052-3, cuya definición (en la 052) dice «cambia de estado».
3. **[MENOR] «La 052b debe medirlo» no está en la 052b.**
   - **Dónde**: ficha de la 052a, «Evidencias», coste; `historia-052b-publicar-las-piezas-por-trozo.md` no tiene ningún criterio de coste.
   - **Qué pasa**: el manifiesto fija la publicación por paso en ≤ 0,3 ms p99 (línea 339). Una edición cuesta 9-31 ms y la primera lectura tras cargar 800 tramos, unos 172 ms. Además, `PiecesInChunk` monta la partición en cada llamada (`RoadNetworkPieces.cs:287`), y publicar todos los trozos lo multiplica.
   - **Arreglo**: añadir a la 052b un criterio que mida el paso de la edición, el primero tras cargar y uno sin cambios, y diga qué se hace si no cabe. Si la sesión no tiene reclamada esa ficha, lo escribe la principal antes de integrar.
4. **[MENOR] Ningún test comprueba que `Restart` olvide lo anterior.**
   - **Dónde**: `RoadNetworkPieces.cs:68-76`; `RoadNetworkPiecesTests.cs`, final de `PiecesKeptByEdits_…`.
   - **Qué pasa**: la carga se prueba siempre sobre una red recién creada (`SavedAndLoaded`), que no tiene piezas. Si se quitan los `Clear()`, los tests siguen pasando.
   - **Escenario**: cargar sobre una red con piezas ya leídas dejaría las de los tramos que no están en el guardado.
   - **Arreglo**: un test que lea las piezas de una red con caminos, le importe el estado de otra distinta, llame a `RebuildDerived` y compare con `OfNetwork`. Es cobertura: pasará a la primera.

## Criterios contra tests
| Criterio | Resultado |
|---|---|
| CA-H052-1 | Cumple: los 7 estados con pieza y los 4 finales; unión → quiebro o nada → extremo libre. |
| CA-H052-2 | Cumple: los 7 pasos, la carga y las ediciones al azar, con claves, contornos y borde en `Mm2`. Carga sobre red usada, hallazgo 4. |
| CA-H052-3 | Cumple: 1 y 9 piezas. El contador mide lo sustituido, no lo calculado: por eso no ve el hallazgo 1. |
| CA-H052-5 | Cumple: `WriteState` no toca las piezas; el punto del día 1 es el de la línea base, según la ficha. |
| CA-H052-6 | Cumple: los tres planos, con `BuildRoadHandler`. |
| CA-H052a-7 | Cumple: caja con bordes incluidos, borde de la red entera y piezas quitadas al cancelar. |

El test va antes que la implementación, y el fallo inicial es de aserción.

## Lo que se pidió mirar
- **Invalidación perezosa**: el resultado no depende de cuándo se lea; las ediciones solo anotan ids y todo se recalcula desde el estado. La lectura cambia cachés, pero ni `Revision` ni el estado. `Pieces()` y `PiecesInChunk()` no están en `IRoadNetworkReader`, y nadie las llama en `src`. No valen para leer desde otro hilo: la 052b debe leerlas en el paso, como prevé.
- **Determinismo**: las piezas salen de un `SortedDictionary` y los trozos de `SortedSet`. El único `HashSet` que se recorre (`isEdited`) solo decide el orden de sustituir, que no cambia el resultado.
- **Hash y guardado**: nada nuevo se escribe; `RebuildDerived` marca toda la red como editada.
- **Uniones vecinas**: se miran las de antes y las de después. Solo se fusionan nodos unidos por un tramo, así que una unión que cambia de miembros tiene siempre un nodo editado. El borde se calcula al leer y no se queda viejo.
- **Memoria**: `_pieces`, `_byOwner` y `_edges` se vacían al borrar. `_fused` y lo pendiente de leer tienen como tope los nodos y tramos creados, que la red ya conserva (TD-465); `_byChunk`, los trozos del mapa.
- **Las tres `[PREGUNTA]` de «Decisiones propias»**: rehacer al leer, bien; mirar más allá de las uniones editadas, bien y necesario; contar todo cambio de estado, no: hallazgo 2.
- **Coste de `OfNetwork`** (172 ms con 800 tramos): viene de la 038, no de esta rama. Lo que añade esta rama son los hallazgos 1 y 2.
