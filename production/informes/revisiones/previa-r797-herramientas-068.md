# Revisión previa: r797-herramientas-068

> Sesión r802 · 2026-12-25 · 2.ª ronda: `main...sesion/r797-herramientas-068` (`bd316d95`..`e8f31f0f`) · solo lectura, sin `dotnet`: todo sale de leer el código, nada se ha ejecutado

Veredicto: CON DEFECTOS
Hallazgos abiertos: 4
Deuda solucionable pendiente: 4

## Filtro sin modelo
`comprobar-historia -Rama`: sin problemas. `comprobar-deuda -Rama`: una EXACTA, TD-497 (`RoadPlanJunctions.cs`), ya con historia (090); la rama solo cambia ahí un comentario. La fusión con `main` no da conflictos. Batería: la de la ficha, sin repetir. `comprobar-premisas`: sin hallazgos en la 1.ª ronda; los archivos nuevos, a ojo.

## Hallazgos abiertos (líneas de la rama)
1. **Menor. Una tira válida de 1 mm deja de dibujarse** (`StripRings.cs:35-43`). `Meet` acepta esquinas a ≤ 1 mm y se mira **antes** que `IsSimple`: si entre los dos cortes queda 1 mm, la tira es simple y `main` la dibuja, pero la rama devuelve `[]`. Queda una rendija de 1 mm y, como los quiebros ya no comparten vértices, sus dos aristas pasan a `Border` y se pintan como líneas que cruzan el camino. Contradice CA-H068-3 y la ficha («si su contorno es simple y antihorario, no cambia nada»). Escenario: la U del encaje justo con lado de 8 001 mm y ancho 4 m. Vale igual entre dos cortes de cruce o de nodo de curva. Arreglo: mirar `IsSimple(ring)` primero y `Meet` solo si falla. Test: esa U da 2 quiebros y 3 tiras; la de 8 000 mm sigue con 2 y 2.
2. **Medio. Quedan 290 dibujos no simples sin explicar** (ficha, «Barrido temporal»: «los no simples, de 1 460 a 290»). CA-H068-1 pide contornos simples y, leyendo el código, no debería quedar ninguno: `Rings` solo entrega anillos comprobados o el rectángulo de una cuerda, y las plataformas pasan por `IsPartition` en `JunctionBuilder.Assemble`. O el barrido cuenta otra cosa (piezas que se pisan entre sí, por ejemplo) o hay un caso que esta lectura no ve. Arreglo: decir en la ficha qué son, con un trazo de ejemplo. Si son contornos no simples, arreglarlos con su test; si no, corregir la frase.
3. **Menor. El coste del arco largo no tiene destino** (ficha, «Queda para la 056»). La 056 no lo recoge: CA-H056-1 y 5c miden la calle de 18 uniones y el zigzag. Su caché por tramo tampoco ayuda si el arco es el tramo que se mueve. Arreglo: criterio nuevo en la 056 que mida `PiecesOfALongArc_AreMeasured` moviendo un extremo (p95 ≤ 2 ms o parar con los números), y también un arco que se pisa: `CutVertex` recorre ya todas las parejas en cada corte, cuando `Find` paraba en la primera, y ese caso no está medido.
4. **Menor. «Archivos» de la ficha caducado**: dice 1 archivo de producción y son 5 (`AxisSelfOverlap`, `RoadPlanJunctions`, `RoadPlanPieces`, `StripParts`, `StripRings`), justo el tope. Cita además `SplitsOf`, que ya no existe. Arreglo: poner la lista real.

La deuda solucionable son estos mismos 4, no otros.

## Los 6 de la 1.ª ronda: arreglados
1 (encaje justo), con el resto del hallazgo 1 de arriba. 2: el anillo se guarda por parte y el coste está medido. 3: los quiebros solo se quitan si la parte es simple a escuadra. 4: `MiddleOf` en el anillo y `CutVertex` simétrico. 5: comentario al día. 6: `StripParts` deja `PiecePartition` y `PartOf` dentro de los umbrales. Con sus tests antes (`4588090b` → `7d48ac8f`).

## Comprobado
- **Determinismo**: sin azar, reloj ni recorrido de colecciones sin orden. `Between` da el mismo vértice en los dos sentidos y siempre interior, así que los cortes terminan. Las piezas no entran en el estado ni en el hash.
- **Presupuesto de la vista previa** (2 ms, ADR-0016 D6): lo superan el arco (p95 8,1 ms) y la calle de 18 cruces (6,4 ms), en Release. `main` ya lo superaba (7,5 y 5,1 ms). Las medidas se tomaron con carga variable: no prueban que la rama no empeore, solo que no se distingue del ruido. En una parte que falla, la comprobación cuadrática se repite (con margen, a escuadra y tras quitar quiebros).
- **Refactors**: `StripRings.cs` y `StripParts.cs` van en commits propios, sin cambio de comportamiento visible al leerlos.
- **Más allá de la ficha**: se aceptan quitar los dos quiebros, aplicar la regla a los cortes de cruce y retirar la excepción del trazo 149.

## Para la principal
El hallazgo 3 toca la ficha de la 056: la escribe la principal, o amplía el reclamo de r797. Los demás caben en los archivos que la rama ya toca.
