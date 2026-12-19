# Historia 052: La red de caminos publicada lleva las piezas de sus uniones

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 038, la función de las piezas)
> **Capa**: Base (publicación de la simulación)
> **Tipo**: Lógica
> **Estimación**: M (Opus: núcleo de caminos)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: propuesta P-1 del análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` y hallazgo H2 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: la red no guarda ni publica las piezas de las uniones (`PublishedRoadSection`, `src/Simulation/Publication/PublishedRoadNetwork.cs:44-55`, solo lleva eje y ancho), así que render 022 calcula el campo sobre eje + ancho y los caminos construidos no tendrán la forma del plano (sin plataforma ni esquinas redondeadas). La 013a lo dejó escrito (`historia-013a-…md`, `[PREGUNTA: aplicada la recomendada]`: «los polígonos entran con la historia de caminos que los calcule»).
**Por qué en esta épica**: es la continuación de la 013a (la red publicada) y la épica `caminos` está congelada (recorte del 2026-12-16, `production/epics/caminos.md:2`).
**Especificación**: `logistica/caminos` (aprobada), regla 1 «Límites de las uniones» y Requisitos visuales «Continuidad»; `interfaz/herramientas-de-trazado` (aprobada), Requisitos visuales «Uniones, cruces e intersecciones» («la unión de la vista previa es la misma que se construye»).
**Prototipo**: `prototypes/geometria-uniones/README.md`, enfoque C (forma A en la simulación, campo de distancias para pintarla).
**ADR**: ADR-0016 (aprobado) D3 («la polilínea muestreada, los polígonos, las celdas que ocupa y el índice por trozo son **derivados**: se reconstruyen al cargar y se actualizan por edición (test "reconstruido = incremental")»), D4 (partición, forma canónica, identificador estable: la pieza de una unión es el id del nodo; la de un tramo, el id del tramo) y D8 (lo que un evaluador lee debe estar publicado: «red de caminos con piezas»); ADR-0017 (aprobado) D7 (el campo de distancias se calcula desde las piezas publicadas); ADR-0010 (aprobado): la red se publica como objeto inmutable por referencia.
**Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H052-1: `RoadNetwork` guarda, como dato **derivado** (no entra en el hash ni en el guardado), las piezas de su red con la función de la 038: una tira por tramo y una plataforma por unión (o unión compuesta), con su lista de vértices `Mm2` compartida y sus identificadores definitivos (ADR-0016 D4: id del nodo, id del tramo, el menor id de los nodos en una compuesta).
- [ ] CA-H052-2 (reconstruido = incremental): tras una secuencia de ediciones (añadir un tramo que parte otro, añadir una T, una X, cambiar el estado de un tramo, sustituir un tramo), las piezas mantenidas por edición son idénticas (mismos ids, contornos y orden de vértices) a las reconstruidas desde cero sobre la red resultante; y tras guardar y cargar, las reconstruidas al cargar son las mismas. Test antes que la implementación (aserción que falla hoy: la red no tiene piezas).
- [ ] CA-H052-3: una edición solo rehace las piezas de los tramos y uniones que toca (test con un contador de piezas rehechas): añadir un tramo lejano no cambia las demás.
- [ ] CA-H052-4: `PublishedRoadNetwork` expone las piezas de un trozo (las que lo tocan, en forma canónica) y sus aristas del borde, con los mismos resultados que pedirlas a la red del estado en ese paso; sin cambios en la red se reutiliza la misma referencia (como CA-H013a-4).
- [ ] CA-H052-5: el hash del estado es el mismo con y sin piezas (son derivadas) y el punto del día 1 12:00 (`f0111ffd7b28c296`) no cambia.
- [ ] CA-H052-6: las piezas de un camino ya construido coinciden con las que la 038 da para el mismo plano antes de confirmarlo (salvo los identificadores provisionales): lo que se ve en el plano es lo que se construye.

## Archivos
Producción: 4 (5 si la carga no pasa ya por un punto común de reconstrucción), recontados contra `0f66c30e`.
- src/Simulation/Roads/RoadNetworkPieces.cs (nuevo: piezas derivadas de la red, reconstrucción y actualización por edición)
- src/Simulation/Roads/RoadNetwork.cs (las mantiene al añadir, transicionar y sustituir tramos)
- src/Simulation/Roads/RoadNetworkPublisher.cs (las copia en la publicación)
- src/Simulation/Publication/PublishedRoadNetwork.cs (piezas por trozo y aristas del borde)
- src/Simulation/Roads/RoadNetwork.Saving.cs (solo si la carga no reconstruye ya los derivados en un punto que la 052 pueda reutilizar)

## Fuera de alcance
Usar las piezas en el campo de distancias (render 023c, criterio que añade la principal: «CA-H023c-7» del análisis); el fantasma con lo construido (046, que lee la red de la captura); el remate redondo del extremo libre (D-1: recto).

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
