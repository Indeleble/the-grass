# Revisión previa: r797-herramientas-068

> Sesión r802 · 2026-12-25 · 3.ª ronda: `main...sesion/r797-herramientas-068` (`bd316d95`..`0b5d53f7`) · solo lectura, sin `dotnet`

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

## Filtro sin modelo
`comprobar-historia -Rama` y `comprobar-premisas` (en el worktree de r797): sin hallazgos. `comprobar-deuda -Rama`: una EXACTA, TD-497 (`RoadPlanJunctions.cs`), ya con historia (090); la rama solo cambia ahí un comentario. La fusión con `main` no da conflictos. Batería: la de la ficha, sin repetir.

## Hallazgos abiertos (líneas de la rama)
1. **Menor. Contornos válidos se dan por no simples** (`StripRings.cs:64-69`, del arreglo `97b7f4c1`). El `HashSet` mira el anillo **antes** de `SharedVertexList.Contour`, que ya funde los vértices repetidos seguidos. Un borde interior con dos puntos que redondean al mismo milímetro se rechaza aunque su contorno sea simple, y la tira se parte. Contradice la ficha («si su contorno es simple y antihorario, no cambia nada»). Calculado aparte, copiando la fórmula de `Beside`, el muestreo y la comprobación, no con el código real:
   - Eje `(100000,100000) (110000,100000) (110001,100000) (120001,100010)`, ancho 4 m: el contorno es simple, pero hay repetido. Saldrían 2 tiras contiguas en vez de 1. Pasa con desvíos de 6 a 15 mm en esos 10 m (1,5 m de ancho: de 14 a 40 mm).
   - Arco de 45° y radio 2 000 mm, ancho 4 m: `main` da una sola tira en cuña; la rama la partiría hasta rectángulos por cuerda, que se pisan por dentro y dejan huecos por fuera. No es construible (radio mínimo, 3 m): solo afecta al fantasma.

   Arreglo: mirar los repetidos en `contour`, después de `Contour` (`contour.Distinct().Count() < contour.Length`). Tests: los dos ejes de arriba dan 1 tira; los dos de `StripPinchedAtAVertex` siguen pasando.
2. **Menor. La 068c deja abierta una pregunta que ya tiene respuesta, y choca con la 051b.** Pregunta si el jugador puede dibujar un arco sin tangencia. La 051b (línea 15) dice que sí, al pasar de recta a tres puntos (CA-H051-3), y da por hecho que «lo rechaza el evaluador con `min_radius`». Es falso: `KinkReasonsOf` (`RoadPlanLimits.cs:68`) se salta esos vértices. Si la 051 entra antes, el jugador podrá construir tiras que se pisan. Arreglo en la 068c: quitar la pregunta y citar 051 y 051b; dejar en CA-H068c-1 un solo resultado (hoy admite «no construible o piezas sin solape»); decir qué pasa con la cuerda de 1 mm; contar archivos; ponerla antes de la 051.

La deuda solucionable son estos mismos 2.

## Los 4 de la 2.ª ronda: cerrados
1 (tira de 1 mm): `IsSimple` va antes que `Meet`, con test previo. 2 (290 no simples): era la tira que se toca en un vértice; el nuevo barrido de la ficha da 0, y el arreglo deja el hallazgo 1. 3 (coste del arco): CA-H056-7. 4 («Archivos»): al día, 5 de producción.

## Comprobado
- **Determinismo**: sin azar, reloj ni recorrido de colecciones sin orden (el `HashSet` nuevo solo se cuenta). Los cortes son siempre interiores, así que terminan. Las piezas no entran en el estado ni en el hash.
- **Presupuesto de la vista previa** (2 ms, ADR-0016 D6): lo superan el arco largo (p95 8,1 ms) y la calle de 18 cruces (6,4 ms). `main` ya lo superaba (7,5 y 5,1 ms); medidas de la ficha, con carga variable. Destino: 056. El `HashSet` es lineal y no cambia el orden del coste.
- **Refactor**: `StripRings.cs` y `StripParts.cs` en commits propios, sin cambio de comportamiento al leerlos.
- **Más allá de la ficha**: se aceptan quitar los dos quiebros, aplicar la regla a los cortes de cruce y retirar la excepción del trazo 149.
- **Queda apuntado**: los solapes de un quiebro junto a un arco (1 030 planos, también en `main`) van a la 068c; piden tocar `RoadPlanLimits.cs`, sería el sexto archivo.

## Para la principal
Fila de la 068c en la épica, por delante de la 051, y corregir la frase de la 051b (línea 15).
