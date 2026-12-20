# Revisión previa: sesion/r459-caminos-057 (historia 057)

> Revisor: r481-previa-r459 (Opus, solo lectura) · Fecha: 2026-12-20 · Diff: `main...sesion/r459-caminos-057`, 11 commits (`e0aacd13..0d7dc70f`), 3 archivos de producción.

## Filtro sin modelo
- `tools/comprobar-premisas.ps1 -Ruta src/Simulation/Roads`: sin hallazgos. `tools/validar-docs.ps1`: 1065 archivos, 0 errores, 0 avisos.
- Batería: no se repite. Vale el verde de la ficha (Simulation 8855, Presentation 1914, lentas de Roads 3/3); el código no ha cambiado desde `6ceb7dba`.

## Comprobado sin hallazgo
- **`AxisWalk`** (`RoadPlanJunctions.cs:17-58`). `LengthsOf` suma las cuerdas igual que `AxisQueries.ClosestOn` (`AxisQueries.cs:68-84`: `travelled + ChordLength`, `GeoRound.ToInt32`), así que un vértice por el que el eje pasa una sola vez cae en el mismo largo que con `AlongOf`.
  - El filtro estricto `> fromMm && < toMm` no deja dos puntos seguidos iguales en ningún caso: si un vértice k coincide con `to`, `ClosestOn(to)` es ≤ L_k; si coincide con `from` y está más adelante, hay al menos otro vértice en medio.
  - Lo he comprobado a mano con C→A→B→A→D cortado en A, con C→A→B→E→D cortado en E y con vértices colineales hacia atrás. Con el corte en E sale `[E, B, E, D]`: la parte pasa por su propio nodo inicial, que es lo que da la regla de la primera pasada. No es un defecto.
- **Primera pasada, en todos los usos.** `BuildRoadHandler.Split:151`, `PlanJunctionSet.AddSplitRoad:225`, `RoadPlanJunctions.NodesAlong:316` y `SplitSectionHandler.Apply:261` sitúan el punto con la misma función. Los desempates son distintos (id de nodo frente a X,Z), pero solo cuentan con dos paradas en el mismo largo y en sitios distintos, que la separación mínima ya funde. La altura en un tramo que sigue el terreno (`TerrainFollowingProfile.cs:457`) usa también la primera pasada, así que es coherente.
- **Largo recorrido en rasante fija** (`EditRoadHandlers.cs:294`). Bien arreglado. El test de `04ffc206` falla por aserción (2012500 frente a 2002500) y el número cuadra: 25 m de 50 frente a 25 m de 10.
- **`BuiltStops`** (`RoadPlanJunctions.cs:145-151`). Es coherente con la construcción: `BuildRoadHandler.AddNodes:112-131` solo hace nodos en los extremos de `PiecesOf`, que son los `NonReusedPieces` de `RoadPlanGraph`. `graph.Edges` quita además los anillos, pero esos los rechaza `min_ring` y no llegan a construirse. `OfNetwork` (`RoadPlanPieces.cs:140`) solo pasa nodos existentes, así que el filtro no le afecta. Una parada filtrada sigue en `_nodes`, pero no tiene ramas: `MergeNodes:198` la descarta.
- **Test de propiedad** (`BuildRoadTests`, `Random(457)`). Sí genera trazos que vuelven sobre sí mismos, colineales e invertidos:
  - rejilla de 5 × 5, 3 a 6 puntos, cada trazo también al revés;
  - la recta del plano cae entre columnas, así que corta donde el trazo pasa dos veces por el mismo punto;
  - las dos aserciones pueden fallar, y la ficha da el contraejemplo sobre el código anterior;
  - `compared ∈ [30, 300]` impide que la comprobación quede vacía.
- **TDD.** Cada `fix` va después de su `test`: `e0aacd13→52cb7196`, `980aec87→dd176747`, `04ffc206→222a63e6`, `2a3a1377→7a605da7`. El refactor `a7dffc79` va en un commit aparte y no cambia el comportamiento.
- **Determinismo.** Todo es entero o `DetMath`. `ends` y `nodes` solo se consultan, y el orden sale de listas y de `OrderBy`. No hay `GetHashCode` ni `Random` en `src`.
- **Tamaños.** `PlanJunctionSet` ≈ 200 líneas, `RoadPlanJunctions` ≈ 170 y los métodos nuevos tienen menos de 30.
- **Deuda.**
  - TD-477: pagada. `SectionsSplittingRoadsAt` está en `RoadPlanJunctions.cs:410` y el test `RoadPlanReadyTests.cs:75` existe. La principal puede cerrarla.
  - TD-496: disparador cumplido. La 011 está Hecha y `RoadNetwork.Split:230-252` sigue sin copiar `_workOrders` a las partes. Debe pasar a `Lista (historia X)`.
  - TD-478: disparador plausible, porque la 040 dibuja las plataformas con las piezas. Lo confirma la principal.

## Hallazgos de la rama

**M1 · medio · `src/Simulation/Roads/RoadPlanTopology.cs:204` (lo vuelve incoherente esta rama, `222a63e6`).**
`SectionResolver.HeightAt` sigue midiendo el largo del tramo con `ClosestOn(axis, axis[^1])`. Antes de esta rama, la edición y el plano usaban el mismo largo equivocado. Ahora la edición usa el largo recorrido y el plano no, así que el mismo punto recibe dos alturas distintas.
- Escenario: el tramo del test de `04ffc206` (C(80;100)→A(100;100)→B(110;100)→F(90;100), en rasante fija, con Ground y Ground+5000 en los extremos).
  - Si se parte con `SplitSectionCommand` en (105;100), el nodo queda a Ground+2500.
  - Si un plano une un camino nuevo en ese mismo punto, la parada `OnSection` queda a Ground+12500: 25/10 de la subida, por encima del extremo más alto.
- Arreglo: `AxisWalk.LengthOf(near.Axis.Span)`, con un test de plano que une en (105;100) y espera Ground+2500. Cabe en la rama: serían 4 archivos de producción.

**m1 · menor · `src/Simulation/Roads/RoadPlanJunctions.cs:102` (`7a605da7`).**
Lo que ve el evaluador cambia y no hay ningún test dirigido a ese cambio. Solo lo cubre la propiedad, que compara lo que lee el plano con la red construida, no la validez ni las piezas.
- Escenario: un plano que empieza con imán en P, sobre un camino existente S, sigue S hasta Q (los dos son paradas `OnSection`) y luego se separa.
  - Antes: las uniones partían S en P y había una unión de dos ramas en P, que podía fundirse con la de Q y cambiar la plataforma o el motivo de rechazo.
  - Ahora: no hay unión en P, y `RoadPlanPieces.Of` ya no corta S allí.
- Arreglo: un test que fije este caso, sin plataforma ni corte de S en P y con la misma validez que la construcción. Debería fallar con `e0aacd13`.

## Descartados (con motivo)
- `AxisWalk.Between` tiene 5 parámetros, más de los 4 orientativos. Hereda la firma de `SubAxis`, y los dos pares (punto, largo) son la unidad natural: pasarlo a tuplas no lo aclara.
- El test de compatibilidad (`RoadNetworkSavingTests`) reconstruye el estado antiguo a mano en lugar de usar un archivo guardado. El formato no cambia y la carga no recalcula los ejes, así que la ida y vuelta, con hash y ejes byte a byte, prueba lo que pide CA-H057-4.
- El refactor `a7dffc79` se hizo con el test de CA-1 en rojo. No cambia el comportamiento, y reescribir el historial está prohibido.

## Fuera de la rama (para `hallazgos-abiertos.md` y la historia de arreglo)
- **menor · `RoadPlanRamps.cs:54-55`.** Si el extremo de una pieza está donde el eje de su tramo ya había pasado, `To` es el largo de la primera pasada y puede quedar por debajo de `From`. Esa rampa no se aplica nunca.
  - Escenario: un tramo del plano C(80;100)→A(120;100)→B(120;120)→E(100;100), que acaba sobre su propio cuerpo. Para la última pieza, `To` = 20 m y `From` > 40 m, así que no hay rampa hacia la unión en E.
  - Es latente: solo ocurre con un trazo que acaba sobre sí mismo, y no he comprobado que el evaluador lo deje confirmar. Arreglarlo exige pasar los largos de cada pieza; no basta con cambiar `ClosestOn`.
- **menor · `RoadPlanEvaluator.cs:~296-304` (separación entre nodos).** Sigue contando las paradas que `BuiltStops` ya no construye, así que puede rechazar por separación un nodo que nunca existirá. Esto ya pasaba antes de la rama.
- **No son defectos:** `RoadPlanSurface.cs:56` y `TerrainFollowingProfile.cs:457`. Donde dos pasadas coinciden, el sitio es el mismo; usar la primera es coherente con la decisión aplicada y con `AlongOf`.

Veredicto (previa): CON DEFECTOS (2 abiertos)

## Repaso
> Revisor: r484-repaso-r459 (Opus, solo lectura) · 2026-12-20 · Solo `9a5f76c1`, `a5a7aa8a`, `a6e40f57` y `20e24ba1`. Sin compilar: vale el verde de la ficha (Simulation 8857, Presentation 1914, lentas de Roads 3/3).

- **M1: cerrado.** `SectionResolver.HeightAt` (`RoadPlanTopology.cs:201-208`) usa ahora `AxisWalk.LengthOf` y la misma fórmula que la partición (`EditRoadHandlers.cs:277-278, 294`).
  - Todas las paradas `OnSection` del plano pasan por ahí: extremo con imán (`:169`), extremo exacto sin imán (`:177`) y cruce (`:256`).
  - En el eje que pasa dos veces, el largo recorrido coincide con el de la partición. Así, (105;100) sobre C→A→B→F, por donde pasa a los 25 m y a los 35 m, queda a 5000 · 25/50 = 2500 en los dos casos.
  - En las dos, el punto se sitúa por la primera pasada. Donde dos pasadas coinciden, la distancia empata y `ClosestOn` se queda con la primera tanto para `command.At` como para su proyección. No hay discrepancia.
  - El test falla por aserción (12500 frente a 2500), como anota la ficha.
- **Otros usos en `RoadPlanTopology.cs`:** `:175`, `:285` y `:528` solo miden distancias; `:334-341` interpola dentro de una cuerda. Ninguno mide el largo recorrido por el punto más cercano.
- **Resto de la rama:** quedan `RoadPlanRamps.cs:54-55`, `RoadPlanSurface.cs:56` y `TerrainFollowingProfile.cs:457`. Ya están clasificados arriba, en «Fuera de la rama» y «No son defectos». No hay usos nuevos.
- **m1: cerrado.** `BuildRoadTests.Build_OfAPlanThatFollowsARoadFromItsMagnetAndLeavesIt_SplitsItOnlyWhereItLeaves` aísla el cambio.
  - Exige un plano confirmable, 2 partes construidas y que la lectura sea igual a la red.
  - Con la línea 102 en la forma anterior, falla en el índice 0 por el corte en P. Eso es lo que pedía la previa.
  - No cubre un plano que se separa y vuelve. No lo cuento como hallazgo: `BuiltStops` no distingue los dos casos (se queda con los extremos de los trozos que no reutilizan), y la propiedad `Random(457)` genera trazos así y compara lectura y red.
- **Ficha:** 4 archivos de producción, igual que `git diff --stat main...` en `src` (`RoadPlanTopology.cs` reclamado por la principal). Evidencias con fallo inicial por aserción de M1 y m1, implementación después de cada test y verde tras la previa.

Veredicto: APROBADA
Hallazgos abiertos: 0
