# Revisión previa: sesion/r774-herramientas-105-104 (8e6e3198, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Primera pasada: `main...b508f070`. Segunda: hasta `9771ffd4`. Tercera: `9771ffd4..8e6e3198` (4 commits, arreglos de 5, 6 y 7).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 2
Deuda solucionable pendiente: 2

Los hallazgos 1 y 3 a 7 están arreglados; el 2 queda apuntado con destino válido. Quedan dos menores, 8 y 9, los dos en lo añadido para cerrar el 5. Salen de leer el código y hacer las cuentas; no se han reproducido. Ninguno puede confirmar algo distinto de lo visto: el 8 da un error de consulta y el 9 es de coste.

## Hallazgos abiertos
8. **Menor, muy raro. La región cuenta una sola plataforma, pero el evaluador funde varios empalmes en una** (`src/Presentation/Tools/ChunkBoxes.cs:71`, `PlatformReach`; `src/Simulation/Geometry/CompoundJunction.cs:242`, `Groups`).
   - Causa: un empalme nuevo se funde con los existentes cercanos (`PlanJunctionSet`, `FusedNeighbours`), y el movimiento de tierras se pide para la plataforma entera. `PlatformReach` solo mide desde un nodo.
   - Con los datos de hoy, alrededor de una T nueva se declaran 31,75 m (14,75 de búsqueda y 17 de plataforma) más el alcance del talud. Dos nodos fundidos caben: unos 22 m. Tres T en cadena con ramas a 20° y caminos de 1,5 m llegan a 36,4 m. El tope de 5 ramas permite esas tres.
   - Escenario: T nueva a menos de 14,6 m de otra T oblicua, que está a menos de 14,6 m de una tercera, con un talud de más de unos 45 m (máximo 50) en el extremo lejano y el borde de un trozo en esa franja. La consulta falla con «does not hold chunk». Con caminos de 4 m, que la herramienta aún no dibuja, la cadena llega a unos 50 m y bastaría un talud de unos 32 m.
   - Arreglo: declarar también el entorno de los empalmes existentes que se pueden fundir (los unidos por un tramo a menos de dos `PlatformReach`, en cadena), mejor que ampliar la caja de todos los empalmes, que encarecería el 9. Test: tres T en cadena, con margen 0. Si se descarta, que el comentario de `PlatformReach` diga que no cuenta las fusiones.
9. **Menor. El coste nuevo de la región no tiene quien lo mida** (`production/stories/herramientas-de-trazado/historia-076-*.md:44`).
   - La ficha 105 dice que el coste de los empalmes «entra en CA-H076-8», pero ese criterio solo mide un camino **recto** de 1 km, con 148 trozos. Ese caso no pasa por el código nuevo, así que puede salir verde sin haberlo medido.
   - Un trazo a menos de 14,75 m de un camino ensancha la región en todo ese tramo: la caja pasa de 20,75 a unos 52,5 m por lado. Estimado para 1 km paralelo: cerca de la mitad más de trozos, casi los 234 que costaban 1,3-1,6 ms antes de cerrar el hallazgo 3 (límite: 0,5 ms).
   - Arreglo: añadir a CA-H076-8 el camino de 1 km junto a otro existente, o medirlo ahora con el mismo test desechable y anotarlo.

## Hallazgos cerrados
1. **Arreglado** (empalme con un camino largo): la región lleva el eje entero de los tramos que siguen el terreno.
2. **No se puede solucionar ahora; destino válido: historia 112** (preparación de acopios en los caminos).
   - Cumple el punto 2 de «Antes de integrar, todo lo solucionable»: falta una rama sin integrar. `RoadPlanEvaluator.cs` sigue reclamado por `r691-079b`, que lo cambia de verdad. No se puede rodear: el total que comparan la vista y el dueño se forma ahí (`:51` y `EarthworksCostOf`).
   - La 112 recoge el caso en sus criterios (CA-H112-1 a 3), nombra qué la desbloquea y cabe en 4 archivos.
   - **La rama no empeora el caso respecto a `main`**: no toca `src/Simulation` ni `PlanConfirmation`; los caminos comparan lo mismo. Solo mejora la zanja.
3. **Arreglado** (coste de la región en un camino suelto): de 234 a 148 trozos, medido. Los 0,55-0,76 ms que quedan van a CA-H076-8.
4. **Arreglado** (diagonal de la zanja): `ChunkBoxes.AddAlong` sirve a las dos herramientas.
5. **Arreglado** (taludes de la plataforma de un empalme simple): el alcance sale de las reglas (ángulos mínimos, ancho y tangente máximos). La cuenta cubre la esquina más aguda construible, y a lo que no se puede construir no se le pide movimiento de tierras (`RoadPlanEvaluator.cs`, `Evaluate`). Queda el caso fundido (8).
6. **Arreglado** (detección del empalme): 3/4 de parte son 12 m, más que los 11,3 de la media diagonal, y el margen es el mismo de `RoadPlanTopology.Near`. Es cierto que el extremo que toca un camino de 4 m ya se detectaba: esa parte del hallazgo sobraba.
7. **Arreglado** (ancho de la banda): con margen 0 y z = 58, el trozo 9 solo entra por el ancho (70 m; sin él, 60 m, y el borde está en 64). Los comentarios han vuelto a sus tests.

## Comprobado
- **Sexto archivo de la 105, `CaptureBuilder.cs`: justificado.** Son dos miembros de solo lectura (`ReachBeyondMargin` y `Roads`), y el margen solo lo conoce esa clase. Cumple el tope de 6 de `CLAUDE.md`; pasa en uno el de 5 por arreglos de esta revisión. Ya está en los reclamos de la r774. La tercera tanda no añade archivos de producción.
- **Test cambiado**: pasar de 12 a 8 era correcto (12 era el margen sumado dos veces), y la versión nueva, en `TerrainPlanControllerTests`, sí protege el ancho.
- Los tres tests nuevos de caminos fallan sin el arreglo según las cuentas (94,75 m frente al borde de 96; 11,3 m frente a una búsqueda de 10). Los commits de test van antes que el de código.
- `Cotangent` termina siempre: el esquema limita los ángulos a 15-60°.
- `comprobar-deuda`: sin hallazgos. Árbol de la r774 limpio y fusión con `main` (`cf5888df`) sin conflictos. Verde tomado de la ficha (2424 y 9473, rápidas), no repetido.

## Para la principal
- El 9 es una línea en la 076; el 8, un arreglo pequeño en `ChunkBoxes.cs` con su test. Las dos rutas están ya reclamadas por la r774.
- Al integrar: añadir la 112 a la tabla de la épica (Bloqueada por `r691-079b`) y llevar el hallazgo 2 a `hallazgos-abiertos.md` con ese destino; cerrar la línea 308 solo para la zanja; en la 319, taludes y empalme quedan resueltos al cerrar el 8; 104 y 105 pasan a `Implementada`.
- La 096 y la 106 siguen esperando a esta rama.
