# Revisión previa: r797-herramientas-068

> Sesión r802 · 2026-12-25 · `main...sesion/r797-herramientas-068` (`bd316d95`..`79d17155`) · solo lectura, sin `dotnet`: todo sale de leer el código, nada se ha ejecutado

Veredicto: CON DEFECTOS
Hallazgos abiertos: 6
Deuda solucionable pendiente: 4

## Filtro sin modelo
`comprobar-premisas` y `comprobar-historia`: sin hallazgos. `comprobar-deuda -Rama`: ninguna EXACTA. La fusión con `main` no da conflictos. Batería: la de la ficha, sin repetir.

## Hallazgos (líneas de la rama; `RPP` = `src/Simulation/Roads/RoadPlanPieces.cs`)
1. **Medio. Dos cortes que encajan justo pierden sus quiebros** (`RPP:315-327`, `StripRings.cs:47-53`). Si los cortes suman exactamente el lado, el contorno queda en 2 vértices y área 0, `IsPartition` da falso, se quitan los dos quiebros y sale un rectángulo. Pero sí caben (CA-H068-1): en `main` se dibujan los dos, pegados, más una tira vacía que `EarCutting` ignora. Escenario: U `100000,100000 → 120000,100000 → 120000,108000 → 100000,108000`, ancho 4 m (corte a 90° = 2 + 2 m, lado de 8 m); con 1,5 m, lado de 5,5 m. El mismo caso entre dos cortes de cruce acaba en `Square` y tapa las plataformas. Arreglo: si los dos cortes coinciden, no hay tira que añadir y los quiebros se conservan. Test con esa U: 2 quiebros, 2 tiras, contornos simples.
2. **Medio. La comprobación cuadrática se hace dos veces y no se ha medido** (`RPP:277` y `:321`). Cada parte se construye y comprueba en `DropBendsThatDoNotFit` y otra vez, igual, en `AddStrips`; si falla, dos anillos cada vez. El fantasma llama a `RoadPlanPieces.Of` con el plano entero, síncrono en el fotograma (`PlanGhost.cs:151`), con 2 ms de presupuesto (ADR-0016 D6).
   - Arcos (no parten la tira): un semicírculo de 200 m de radio son 256 cuerdas y 514 vértices: unos 132 000 pares por pasada, 264 000 en total. Estimación sin medir: del orden de 1 a 3 ms, que puede agotar el presupuesto sola. `AxisSelfOverlap.Find` ya era cuadrática en el eje: no cambia el orden, pero suma.
   - Zigzag y calle de D6: anillos de 4 vértices, coste pequeño; ya estaban en 2,2 y 4,5 ms y los recoge la 056.
   - Arreglo: guardar el anillo de la primera pasada y recalcular solo las partes cuyos extremos cambian; añadir un arco largo a `RoadPlanPiecesCostTests` y anotar el p95 de `main` y de la rama. Si aun así pasa de 2 ms, decirlo en la ficha y llevarlo a la 056.
3. **Menor. Se quitan quiebros que sí caben** (`RPP:315-327`). Basta que la parte no sea simple por cualquier causa. Escenario: tramo largo con un arco de radio menor que medio ancho en el centro y un quiebro a 50 m por cada lado: desaparecen ambos y `AddStrips` parte igualmente la tira. Hoy ese plano se rechaza por `min_radius`; con la 068b (CA-H068b-6) habrá arcos así construibles. Arreglo: quitarlos solo si la parte pasa a ser simple con los extremos a escuadra, o si es de una sola cuerda. Test con ese trazo.
4. **Menor, misma clase que `f043739f`. Quedan dos cortes que dependen del sentido**: la mitad de un anillo (`RPP:359`, `axis.Length / 2`: con número par de vértices, al revés sale otro) y `CutWhereItPassesBesideItself` (`RPP:379-381`: primera pareja en orden de recorrido y `AxisSelfOverlap.Between` redondeado hacia abajo). El mismo trazo al revés da otras piezas; solo si se cierra o se pisa. Arreglo: `MiddleOf` en el anillo; en el otro, elección simétrica de pareja y vértice, y test al revés de ambos.
5. **Menor. Comentario caducado por el refactor**: `RoadPlanJunctions.cs:281` cita `PiecePartition.Beside`, que ahora es `StripRings.Beside`.
6. **Menor. Umbrales de `codigo.md`**: `PiecePartition` sigue en 318 líneas (la ficha da por corregido el exceso de 300) y `PartOf` tiene 5 parámetros (`RPP:301`). Agrupar eje, cortes y quiebros en un tipo propio resuelve ambos y facilita el arreglo 2.

Deuda solucionable = hallazgos 2, 4, 5 y 6 (ya contados arriba; no son otros).

## Comprobado
- **Determinismo**: sin azar, reloj ni recorrido de colecciones sin orden; `IsPast` en enteros y con el signo correcto en ambos extremos; `MiddleOf` siempre interior, así que la partición termina. Las piezas no entran en el estado: solo las usa `Presentation`, y el hash del día 1 no puede cambiar por ellas.
- **CA-H068-3**: si el contorno ya era simple, el anillo es el mismo de antes (`marginMm: 0`); solo cambian los no simples y el caso del hallazgo 1.
- **`StripRings.cs`**: traslado sin cambio de comportamiento, en commit aparte. Test antes que implementación en los dos pares.
- **CA-H068-2**: las dos rutas de ambos generadores exigen contornos simples. Quitar la excepción del trazo 149 es correcto: el test ahora pide cero fallos.
- **Más allá de la ficha**: aplicar la regla al corte de un cruce y a vértices junto a un corte es la misma clase de defecto y se acepta; quitar los dos quiebros y no uno, también (simétrico), con el límite del hallazgo 3.

## Para la principal
`StripRings.cs`, `StraightStrokeTests.cs` y `PlanLoopsDrawnWholeTests.cs` no están en los reclamos de r797; los arreglos 5 y 4 (`RoadPlanJunctions.cs`, `AxisSelfOverlap.cs`) piden ampliarlos. En total, 4 archivos de producción.
