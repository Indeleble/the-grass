# Revisión previa: r797-herramientas-068

> Sesión r802 · 2026-12-25 · 5.ª ronda: `main...sesion/r797-herramientas-068` (`bd316d95`..`2a9ee766`), repasada entera · solo lectura, sin `dotnet`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Filtro sin modelo
`comprobar-historia -Rama` (4 historias) y `comprobar-premisas` (en el worktree de r797, limpio): sin problemas. `comprobar-deuda -Rama`: una EXACTA, TD-497 (`RoadPlanJunctions.cs`, solo un comentario), ya con historia (090); de las 12 CARPETA no se ve ninguna que obligue. `git merge-tree` con `main` (`d8a2b1d4`): sin conflictos.

## Hallazgo de la 4.ª ronda: cerrado
La ficha (`2a9ee766`) anota **Fallo inicial** (la aserción, 2 casos) y **Verde final** (rápidas sobre `87dfbadc`: Presentation 2409, Simulation 9530 y 1 omitido). Test `429f9671` antes del arreglo `6b47a6f2`. No anota las lentas de `Roads` ni `dotnet format` de ese arreglo: no lo cuento (cambio de 5 líneas; las lentas entran en la batería completa de la integración).

## Comprobado
- **Determinismo**: sin azar ni reloj; `HashSet` y `Dictionary` solo se cuentan o consultan; raíces con `DetMath`; los cortes son interiores, así que los bucles terminan. Las piezas no entran en el estado ni en el hash. `CutVertex` desempataría por orden de recorrido si el eje pasara dos veces por el mismo milímetro en dos vértices de corte: no he hallado entrada que llegue ahí (sin poder ejecutar), no lo cuento.
- **Coste del contorno**: `IsPartition` es cuadrática con descarte por caja, una vez por parte; en el peor caso (partir por la mitad) se suma un factor logarítmico. `CutVertex` ya no sale al primer par, pero en una parte limpia cuesta lo que `Find`. El presupuesto de 2 ms (ADR-0016 D6) lo supera el arco largo (p95 8,1 ms; `main` 7,5) y la calle de 18 cruces (6,4; `main` 5,1; en Debug 4,2 en ambos), según la ficha y con carga variable. Destino: 056, CA-H056-7, que incluye el arco que pasa junto a sí mismo.
- **Refactor** (`StripRings.cs`, `StripParts.cs`): commit propio; los cambios de comportamiento van en commits aparte con su test.
- **Más allá de la ficha**: se aceptan quitar los dos quiebros, aplicar la regla a los cortes de cruce, la cuerda suelta a escuadra y retirar la excepción del trazo 149.

## Para la principal
- La épica no tiene aún fila de la **068c** y la 051 no la cita en «Dependencias»: añadir las dos al integrar.
- Al recontar la **056**: `AddBend` ya no existe y las tiras están en `StripParts.cs` y `StripRings.cs`.
- Al integrar, pasar `dotnet format --verify-no-changes` junto a la batería completa.
