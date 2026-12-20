# Revisión previa: sesion/r501-diagnostico-complex (2026-12-20)

Revisor: r502-previa-docs (Opus, solo lectura). Diff `main...sesion/r501-diagnostico-complex`: un archivo, `production/informes/diagnosticos/diagnostico-trazados-complejos-2026-12-20.md` (55 líneas). Se cruzan también las historias 065, 066 y 067 (ya en `main`).
Filtro sin modelo: `tools/validar-docs.ps1` → 1076 archivos, 0 errores, 0 avisos (no cubre `production/informes/`). Sin compilar.

## Afirmaciones verificadas en el código (`main`)
- `RoadPlanTopology.cs:131`: `_otherAxes` excluye el propio índice; `:264-281` `PlanCrossings` solo recorre `_otherAxes`. **Correcto.**
- `:146` `.DistinctBy(stop => stop.Stop.Identity)` es global: dos pasadas por el mismo `NewNode` se quedan en una. **Correcto.**
- `:418-419`: `Edges` excluye toda pieza con `Ring(...).Any()`; `:458-463` da `min_ring` 1 si `first == second`. **Correcto, pero incompleto** (ver M1).
- `RoadPlanPieces.cs:164-168`: `Partition` solo hace tiras de `set.Edges`, y `set` se construye con `graph.Edges` (`RoadPlanPieces.cs:119`, `RoadPlanEvaluator.cs:168`). **Correcto.**
- `RoadPlanPieces.cs:263-264`: `IsUnderOnePlatform` mira solo `_junctionOf`; `AddJunction` (`:219-222`) no añade nada con `Pieces == null`. **Correcto.**
- Especificación de caminos `:78` (anillo de al menos tres nodos): la decisión «el 8 sigue inconstruible pero se dibuja» (067) es coherente con ella y con la 065 («se dibuja todo; el plano ya es inconstruible»).

## Hallazgos
**M1 · medio · diagnóstico:15 y historia-067:12-13.** El diagnóstico y la 067 tratan como «pieza con anillo» solo la que va de un nodo a sí mismo, pero `Ring` también da `min_ring` 2 cuando dos piezas unen el mismo par, y `PairOf` (`RoadPlanTopology.cs:506-512`) normaliza el orden. Escenario: tras la 066, la pajarita cerrada da paradas `[S, X, X, S]`; las piezas S→X y X→S comparten el par (S, X) → `min_ring` 2 → fuera de `Edges`; X→X → `min_ring` 1. Siguen saliendo **cero piezas**, y la corrección (1)(b) («`BranchesAt` ya ignora `From == To`») no vale para S→X, que tiene `From ≠ To` y llega a la unión de X. CA-H067-3 no se puede cumplir con el arreglo descrito. Arreglo: que la 067 nombre los dos casos (`min_ring` 1 y 2) y diga cómo entran en las uniones las piezas de `min_ring` 2 (o que no entran), con la pajarita cerrada como entrada de CA-H067-1.
**M2 · medio · historia-066:14,23 y orden 058 → 066 → 065 → 067.** La 066 sola deja una regresión visible: la α abierta hoy sale como una pieza dibujada; con la 066 da `[S, X, X, E]` y el lazo X→X (`min_ring` 1) sale de `Edges` y **desaparece** del dibujo hasta la 067, con la 065 en medio. La 066 es «Lógica» sin captura ni criterio que lo diga. Arreglo: integrar la 066 solo junto con la 067 (misma cadena, 066 → 067 → 065, o las tres), o que la 066 diga en su ficha que la α pierde el lazo hasta la 067 y lo acepte la principal. Además, ningún CA de la 067 cubre la α abierta (solo el cuadrado, la pajarita cerrada y la rejilla).
**M3 · medio · historia-066:17-19.** Falta el CA-2 del diagnóstico (:41): un cruce de **dos trazos** justo en un vértice del eje sigue dando **una** parada. Es para eso para lo que existe el `DistinctBy` que la 066 cambia. CA-H066-3 solo comprueba que no se pierdan pasadas, no que no se dupliquen. Arreglo: añadirlo con su entrada en mm (p. ej. `(0,0)→(20000,0)→(20000,20000)` y `(10000,-10000)→(30000,10000)`, cruce en el vértice `(20000,0)`).
**M4 · medio · historia-067:19.** «El plano de la rejilla de `complex_grid` coincide con las piezas esperadas»: sin entrada en mm ni recuento esperado, no es comprobable. Arreglo: dar los trazos en mm y el número de tiras y uniones esperado, o quitarlo (CA-H067-2 y la captura CA-H067-5 ya cubren el cruce triple).
**m5 · menor · diagnóstico:48.** «Orden y dependencias: 058 → 065 → 066 → 067» contradice la frase siguiente («la 066… **antes** de la 065») y las historias (058 → 066 → 065 → 067). Arreglo en la rama: corregir el orden.
**m6 · menor · historia-066:18-19.** CA-H066-2 y CA-H066-3 no tienen entradas en mm, y CA-H066-2 ya pasa hoy (no se busca ningún cruce propio): no puede fallar por aserción antes de implementar. Arreglo: dar las entradas y marcarlo como guarda de regresión (el fallo inicial sale de CA-H066-1).
**m7 · menor · historia-066:13.** «Cruces… a más de un ancho» no es la regla del diagnóstico (cuerdas no contiguas, `j > i+1`, sin la pareja de `axis[0] == axis[^1]` en uno cerrado), y descartaría cruces reales en lazos más pequeños que el ancho. Arreglo: escribir la regla del diagnóstico.
**m8 · menor · historia-067:17.** «Al menos una pieza dibujable» es más débil que el CA-1 del diagnóstico (:45: las tiras cubren todo el eje, I9, `AssertNoEdgesMeet`): un arreglo a medias pasaría. Arreglo: copiar el criterio del diagnóstico.
**m9 · menor · historia-067:24.** Archivos no exactos: para dibujar piezas que no están en `Edges`, `Partition` tiene que recibirlas, y hoy solo recibe `PlanJunctionSet` (`RoadPlanJunctions.cs`), construido en `RoadPlanEvaluator.cs:168` y `RoadPlanPieces.cs:119`. Lo más probable es que haga falta uno de esos dos archivos además de los dos que cita (3-4 en total, siguen ≤ 5). Arreglo: recontarlos y nombrarlos.

Sin duplicados entre 065, 066 y 067: la 065 se queda lo que pasa cerca sin cortarse, la 066 el cruce real y la 067 lo que falta, y CA-H065-4 remite a CA-H067-2. No hay ciclos de dependencia. CA-H067-2 puede salir verde al empezar (no está verificado que `Pieces` sea nulo): la ficha ya lo prevé; el fallo inicial lo darían CA-H067-1 y 3.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 9
