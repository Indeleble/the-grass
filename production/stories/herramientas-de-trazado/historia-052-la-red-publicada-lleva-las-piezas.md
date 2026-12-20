# Historia 052: La red de caminos publicada lleva las piezas de sus uniones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida el 2026-12-20 en [052a](historia-052a-la-red-guarda-sus-piezas.md) (la red guarda sus piezas: CA-1, 2, 3, 5, 6) y [052b](historia-052b-publicar-las-piezas-por-trozo.md) (publicarlas por trozo: CA-4) tras el recuento de la sesión r494 contra `main` (6-7 archivos, más de 5). Esta ficha queda como índice y como fuente del recuento.
> **Capa**: Base (publicación de la simulación)
> **Tipo**: Lógica
> **Estimación**: M (Opus: núcleo de caminos)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20 (partida por r494; antes, repaso r427: C6-C9)

## Contexto
**Origen**: propuesta P-1 del análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` y hallazgo H2 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: la red no guarda ni publica las piezas de las uniones (`PublishedRoadSection`, `src/Simulation/Publication/PublishedRoadNetwork.cs:44-55`, solo lleva eje y ancho), así que render 022 calcula el campo sobre eje + ancho y los caminos construidos no tendrán la forma del plano (sin plataforma ni esquinas redondeadas). La 013a lo dejó escrito (`historia-013a-…md`, `[PREGUNTA: aplicada la recomendada]`: «los polígonos entran con la historia de caminos que los calcule»).
**Por qué en esta épica**: es la continuación de la 013a (la red publicada) y la épica `caminos` está congelada (recorte del 2026-12-16, `production/epics/caminos.md:2`).
**Especificación**: `logistica/caminos` (aprobada), regla 1 «Límites de las uniones» y Requisitos visuales «Continuidad»; `interfaz/herramientas-de-trazado` (aprobada), Requisitos visuales «Uniones, cruces e intersecciones» («la unión de la vista previa es la misma que se construye»).
**Prototipo**: `prototypes/geometria-uniones/README.md`, enfoque C (forma A en la simulación, campo de distancias para pintarla).
**ADR**: ADR-0016 (aprobado) D3 («la polilínea muestreada, los polígonos, las celdas que ocupa y el índice por trozo son **derivados**: se reconstruyen al cargar y se actualizan por edición (test "reconstruido = incremental")»), D4 (partición, forma canónica, identificador estable: la pieza de una unión es el id del nodo; la de un tramo, el id del tramo) y D8 (lo que un evaluador lee debe estar publicado: «red de caminos con piezas»); ADR-0017 (aprobado) D7 (el campo de distancias se calcula desde las piezas publicadas); ADR-0010 (aprobado): la red se publica como objeto inmutable por referencia.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H052-1: `RoadNetwork` guarda, como dato **derivado** (no entra en el hash ni en el guardado), las piezas de su red con la entrada sin plano de la 038 (`RoadPlanPieces.OfNetwork`, CA-H038-12: piezas de un conjunto de tramos y de las uniones de sus extremos, completas): una tira por tramo y una plataforma por unión (o unión compuesta), con su lista de vértices `Mm2` compartida y sus identificadores definitivos (ADR-0016 D4: id del nodo, id del tramo, el menor id de los nodos en una compuesta). **Estados con pieza**: los no finales (`ConfirmedNotStarted`, `UnderConstruction`, `Blocked`, `Built`, `Cut`, `BeingReplaced`, `Dismantling`); los finales de `RoadSectionTransitions.IsFinal` (`Cancelled`, `Split`, `Dismantled`, `Replaced`) no tienen pieza, y una unión que se queda con menos de 2 ramas con pieza desaparece (o pasa a extremo libre). `[PREGUNTA: aplicada la recomendada: un tramo cancelado tras empezar no conserva pieza; lo que deja es obra o material, no camino]`
- [ ] CA-H052-2 (reconstruido = incremental): tras una secuencia de ediciones (añadir un tramo que parte otro, añadir una T, una X, añadir una T a menos de `union_distancia_min_m` de una unión ya existente, de modo que las dos se fusionan en una unión compuesta (U2) y la vecina se rehace, sustituir un tramo, y llevar un tramo a cada estado final: `Cancelled` desde `ConfirmedNotStarted`, `Dismantled` desde `Built`, `Split` y `Replaced`), las piezas mantenidas por edición son idénticas (mismos ids, contornos y orden de vértices) a las reconstruidas desde cero sobre la red resultante; y tras guardar y cargar, las reconstruidas al cargar son las mismas. Test antes que la implementación (aserción que falla hoy: la red no tiene piezas).
- [ ] CA-H052-3: una edición solo rehace las piezas que toca, definidas así: los tramos que añade, quita o cambia de estado; las uniones de sus extremos (antes y después de la edición); y, de cada una de esas uniones, su unión compuesta entera (U2) con las tiras de todas sus ramas. Test con un contador de piezas rehechas: añadir un tramo lejano rehace solo el suyo y sus extremos; la T cercana de CA-H052-2 rehace también la unión vecina y sus tiras, y nada más.
- [ ] CA-H052-4: `PublishedRoadNetwork` expone las piezas de un trozo (las que lo tocan, en forma canónica; una pieza que cruza el borde entre dos trozos sale entera en los dos, con el mismo identificador) y sus aristas del borde, con los mismos resultados que pedirlas a la red del estado en ese paso; sin cambios en la red se reutiliza la misma referencia (como CA-H013a-4).
- [ ] CA-H052-5: el hash del estado es el mismo con y sin piezas (son derivadas) y el punto del día 1 12:00 (`f0111ffd7b28c296`) no cambia.
- [ ] CA-H052-6: las piezas de un camino ya construido coinciden con las que la 038 da para el mismo plano antes de confirmarlo: se comparan por el hash de I7 (topología y geometría canónicas sin identificadores, CA-H038-7), así que los provisionales no cuentan. Lo que se ve en el plano es lo que se construye. Las piezas no llevan altura (CA-H038-1, fila pendiente «Cota en las piezas»).

## Recuento r494 (2026-12-20, contra `main`)
El recuento anterior (4-5, contra `0f66c30e`) olvidaba tres cosas que el código actual exige:
- `RoadNetwork` **no tiene `IRoadRulesReader`**, y `RoadPlanPieces.OfNetwork` lo necesita (`RoadPlanPieces.cs:126`): hay que inyectarlo en `RoadNetwork.Create` (`SessionRoads.cs:40`) y en la carga (`RoadNetwork.Saving.cs:33`). Eso añade `SessionRoads.cs`.
- La carga **sí** pasa por un punto común (`RebuildDerived`, `RoadNetwork.Saving.cs:75`), pero está en `Saving.cs`: una línea allí, así que `Saving.cs` cuenta siempre.
- `PublishedRoadNetwork` (`Publication/`) ya referencia `Roads`, pero las piezas por trozo con su canónico y las aristas del borde piden un tipo publicado y un índice por trozo: un archivo nuevo (`PublishedRoadPieces.cs`).
Total: `RoadNetworkPieces.cs` (nuevo), `RoadNetwork.cs`, `RoadNetwork.Saving.cs`, `SessionRoads.cs`, `RoadNetworkPublisher.cs`, `PublishedRoadNetwork.cs`, `PublishedRoadPieces.cs` (nuevo) = **7**. Se parte: 052a (4) + 052b (3). Los CA conservan su numeración `CA-H052-n`.
Choques: `RoadNetwork.cs` también lo toca la 060 (`Split`): **060 antes que 052a**. Ninguna rama abierta (018b-1b, 058) toca `Simulation/Roads/RoadNetwork*` ni `Publication/`.

## Archivos (recuento anterior, superado por el de arriba)
Producción: 4 (5 si la carga no pasa ya por un punto común de reconstrucción), recontados contra `0f66c30e`.
- src/Simulation/Roads/RoadNetworkPieces.cs (nuevo: piezas derivadas de la red, reconstrucción y actualización por edición)
- src/Simulation/Roads/RoadNetwork.cs (las mantiene al añadir, transicionar y sustituir tramos)
- src/Simulation/Roads/RoadNetworkPublisher.cs (las copia en la publicación)
- src/Simulation/Publication/PublishedRoadNetwork.cs (piezas por trozo y aristas del borde)
- src/Simulation/Roads/RoadNetwork.Saving.cs (solo si la carga no reconstruye ya los derivados en un punto que la 052 pueda reutilizar)

## Fuera de alcance
Usar las piezas en el campo de distancias (render 023c, CA-H023c-7); la cota de los vértices (fila pendiente «Cota en las piezas»); el fantasma con lo construido (046, que lee la red de la captura); el remate redondo del extremo libre (D-1: recto).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción que falla (práctica 7) y **Verde final**.

## Dependencias
- Depende de: 038; 013a y 013b (Hechas). Antes de `Lista`: revisión de criterios de `qa-tester` (núcleo de caminos, regla «Revisión independiente y agentes especialistas» 2).
- Desbloquea: render 023c (campo desde las piezas) y la 046 con caminos construidos.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Derivado fuera del hash: punto del día 1 12:00; soak corto de 10 días si la partida del soak construye caminos, por el coste.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es render 023c.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
