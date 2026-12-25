# Revisión previa: sesion/r774-herramientas-105-104 (7edc244d, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Primera pasada: `main...b508f070`. Segunda: hasta `9771ffd4`. Tercera: hasta `8e6e3198`. Cuarta: hasta `0d3c473e`. Quinta: `0d3c473e..7edc244d` (2 commits, arreglo del 10).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los hallazgos 1 y 3 a 10 están arreglados; el 2 queda apuntado con destino válido. Queda un menor, el 11, en el arreglo del 10. Con los datos del juego no se da: solo con un mod de datos. Sale de leer el código; no se ha reproducido.

## Hallazgos abiertos
11. **Menor, solo con mods de datos. La caja de los empalmes no contiene toda la plataforma fundida** (`src/Presentation/Tools/ChunkBoxes.cs:80-97`, `AddSpan`; `src/Simulation/Geometry/JunctionBuilder.cs:242-250`, `Between`).
   - Causa: la esquina entre dos ramas de nodos distintos está donde se cortan sus bordes, y el evaluador la admite detrás de un nodo hasta la distancia entre los dos nodos más la tangente máxima. `AddSpan` solo ensancha la caja en `JunctionMm` (unos 87 m con el margen, talud incluido). El comentario «the box of every place where a junction may be holds it» no es cierto.
   - Escenario: un mod pone 300 m. A (0, 0) y B (250, 0) están unidos; de A sale un camino recto de 400 m hacia (283, -283) y otro hacia el lado contrario; de B sale uno hacia +Z y el trazo nuevo añade otro a 45° de ese, hacia el lado de A. La esquina cae en (250, -250), a 250 m de la caja: la consulta puede fallar con «does not hold chunk». No se confirma nada distinto de lo visto.
   - Con los datos del juego no pasa: los empalmes de 4 m se funden a unos 21 m como mucho y la esquina queda dentro de los 87 m.
   - Arreglo: con `SpansPlaces`, ensanchar la caja también en su propia diagonal más la tangente máxima. Sigue sin cubrir dos ramas curvas que salen convergiendo, cuya esquina puede quedar más lejos: declarar el mapa entero en ese caso lo cierra del todo, a cambio de coste solo en esos mods. Test: el escenario de arriba, a escala del mapa de prueba.
   - En la misma pasada: el comentario del test dice que las distancias pasan del máximo de los esquemas; 1000 m es el máximo de la curva, solo lo pasa la separación (10 m).

## Hallazgos cerrados
1. **Arreglado** (empalme con un camino largo): la región lleva el eje entero de los tramos que siguen el terreno.
2. **No se puede solucionar ahora; destino válido: historia 112** (preparación de acopios en los caminos).
   - Cumple el punto 2 de «Antes de integrar, todo lo solucionable»: falta una rama sin integrar. `RoadPlanEvaluator.cs` sigue reclamado por `r691-079b`, que lo cambia de verdad. No se puede rodear: el total que comparan la vista y el dueño se forma ahí (`:51` y `EarthworksCostOf`).
   - La 112 recoge el caso en sus criterios (CA-H112-1 a 3), nombra qué la desbloquea y cabe en 4 archivos.
   - **La rama no empeora el caso respecto a `main`**: no toca `src/Simulation` ni `PlanConfirmation`; los caminos comparan lo mismo. Solo mejora la zanja.
3. **Arreglado** (coste de la región en un camino suelto): de 234 a 148 trozos, medido. Los 0,55-0,76 ms que quedan van a CA-H076-8.
4. **Arreglado** (diagonal de la zanja): `ChunkBoxes.AddAlong` sirve a las dos herramientas.
5. **Arreglado** (taludes de la plataforma de un empalme simple): el alcance sale de las reglas (ángulos mínimos, ancho y tangente máximos). La cuenta cubre la esquina más aguda construible, y a lo que no se puede construir no se le pide movimiento de tierras (`RoadPlanEvaluator.cs`, `Evaluate`). El caso fundido era el 8.
6. **Arreglado** (detección del empalme): 3/4 de parte son 12 m, más que los 11,3 de la media diagonal, y el margen es el mismo de `RoadPlanTopology.Near`. Es cierto que el extremo que toca un camino de 4 m ya se detectaba: esa parte del hallazgo sobraba.
7. **Arreglado** (ancho de la banda): con margen 0 y z = 58, el trozo 9 solo entra por el ancho (70 m; sin él, 60 m, y el borde está en 64). Los comentarios han vuelto a sus tests.
8. **Arreglado** (empalmes que se funden): `AddFusable` y `AddFused` declaran el entorno de los empalmes existentes de tres o más ramas, en cadena por tramos, como hace `FusedNeighbours` en el evaluador. La cadena termina: cada nodo entra una vez. El test recorre los tres empalmes: desde el segundo (60 m) la región no llega al trozo 7. Queda la distancia de los datos (10).
9. **Arreglado** (coste sin medir): CA-H076-8 mide también el camino paralelo de 1 km y el trazo que entra en una calle con empalmes cada 34 m, con el mismo límite de 0,5 ms.
10. **Arreglado** (distancia de fusión de los datos): `FusingMm` es la mayor de los núcleos, la separación mínima y todos los puntos de la curva; la interpolación y la media de `Between` nunca la superan. El test usa la curva y la separación por separado, con el máximo en el punto del medio. La extensión de la plataforma entre empalmes lejanos es el 11.

## Comprobado
- **Sexto archivo de la 105, `CaptureBuilder.cs`: justificado.** Son dos miembros de solo lectura (`ReachBeyondMargin` y `Roads`), y el margen solo lo conoce esa clase. Cumple el tope de 6 de `CLAUDE.md`; pasa en uno el de 5 por arreglos de esta revisión. Ya está en los reclamos de la r774. Las tandas tercera a quinta no añaden archivos de producción.
- **Test cambiado**: pasar de 12 a 8 era correcto (12 era el margen sumado dos veces), y la versión nueva, en `TerrainPlanControllerTests`, sí protege el ancho.
- Los tres tests nuevos de caminos fallan sin el arreglo según las cuentas (94,75 m frente al borde de 96; 11,3 m frente a una búsqueda de 10). Los commits de test van antes que el de código, también en la quinta tanda.
- `TheDistancesOfTheRules_AreAllKnownToTheRegion` avisa de una distancia nueva en las reglas; sus límites están escritos en la ficha.
- Con los datos del juego, `SpansPlaces` es falso y la región no cambia con la quinta tanda.
- `Cotangent` termina siempre: el esquema limita los ángulos a 15-60°.
- `comprobar-deuda`: sin hallazgos. Árbol de la r774 limpio y fusión con `main` (`cf5888df`) sin conflictos. Verde tomado de la ficha (2428 y 9473, rápidas), no repetido.

## Para la principal
- El 11 se arregla en `ChunkBoxes.cs` (y `RoadPlanController.cs` si hace falta la tangente), ya reclamados por la r774, con su test. Otra salida, que decide el usuario: bajar en el esquema el máximo de `distance_m` (1000 m) a uno que los núcleos ya cubran; entonces sobran `SpansPlaces` y `AddSpan`.
- Al integrar: añadir la 112 a la tabla de la épica (Bloqueada por `r691-079b`) y llevar el hallazgo 2 a `hallazgos-abiertos.md` con ese destino; cerrar la línea 308 solo para la zanja; en la 319, taludes y empalme quedan resueltos al cerrar el 11; 104 y 105 pasan a `Implementada`.
- La 096 y la 106 siguen esperando a esta rama.
