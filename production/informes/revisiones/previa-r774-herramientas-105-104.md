# Revisión previa: sesion/r774-herramientas-105-104 (0d3c473e, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Primera pasada: `main...b508f070`. Segunda: hasta `9771ffd4`. Tercera: hasta `8e6e3198`. Cuarta: `8e6e3198..0d3c473e` (4 commits, arreglos de 8 y 9).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los hallazgos 1 y 3 a 9 están arreglados; el 2 queda apuntado con destino válido. Queda un menor, el 10, en el arreglo del 8. Con los datos del juego no se da: solo con un mod de datos. Sale de leer el código; no se ha reproducido.

## Hallazgos abiertos
10. **Menor, solo con mods de datos. La distancia de fusión de la región no mira la de los datos** (`src/Presentation/Tools/RoadPlanController.cs:80-81`, `2 * platformMm`; `src/Simulation/Geometry/CompoundJunction.cs:290-294`, `FusingDistance`).
   - Causa: el evaluador funde dos empalmes a menos del mayor de tres valores: la suma de los dos núcleos, la separación mínima de nodos y `min_junction_distance_by_width`. La región solo cubre el primero.
   - Hoy basta: 34 m frente a 10 m de los datos. Pero el esquema admite hasta 1000 m y el cargador no lo limita.
   - Escenario: un mod pone 100 m y se traza una T nueva a 90 m de otra existente. El evaluador las funde y lee el suelo de toda la plataforma; la región no declara el entorno de la lejana y la consulta puede fallar con «does not hold chunk». No se confirma nada distinto de lo visto.
   - Arreglo: `FusingMm` = el mayor de `2 * platformMm`, `JunctionLimits.MinNodeSpacingMm` y la mayor distancia de `JunctionLimits.MinDistance.Points`. Test: el de la cadena, con una distancia de datos mayor que dos `PlatformReach` y los empalmes separados entre ambas.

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

## Comprobado
- **Sexto archivo de la 105, `CaptureBuilder.cs`: justificado.** Son dos miembros de solo lectura (`ReachBeyondMargin` y `Roads`), y el margen solo lo conoce esa clase. Cumple el tope de 6 de `CLAUDE.md`; pasa en uno el de 5 por arreglos de esta revisión. Ya está en los reclamos de la r774. Las tandas tercera y cuarta no añaden archivos de producción.
- **Test cambiado**: pasar de 12 a 8 era correcto (12 era el margen sumado dos veces), y la versión nueva, en `TerrainPlanControllerTests`, sí protege el ancho.
- Los tres tests nuevos de caminos fallan sin el arreglo según las cuentas (94,75 m frente al borde de 96; 11,3 m frente a una búsqueda de 10). Los commits de test van antes que el de código.
- `Cotangent` termina siempre: el esquema limita los ángulos a 15-60°.
- `comprobar-deuda`: sin hallazgos. Árbol de la r774 limpio y fusión con `main` (`cf5888df`) sin conflictos. Verde tomado de la ficha (2425 y 9473, rápidas), no repetido.

## Para la principal
- El 10 es un arreglo de una línea en `RoadPlanController.cs`, ya reclamado por la r774, con su test.
- Al integrar: añadir la 112 a la tabla de la épica (Bloqueada por `r691-079b`) y llevar el hallazgo 2 a `hallazgos-abiertos.md` con ese destino; cerrar la línea 308 solo para la zanja; en la 319, taludes y empalme quedan resueltos al cerrar el 10; 104 y 105 pasan a `Implementada`.
- La 096 y la 106 siguen esperando a esta rama.
