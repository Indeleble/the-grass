# Revisión previa: sesion/r774-herramientas-105-104 (8e17974f, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Primera pasada: `main...b508f070`. Segunda: hasta `9771ffd4`. Tercera: hasta `8e6e3198`. Cuarta: hasta `0d3c473e`. Quinta: hasta `7edc244d`. Sexta: `7edc244d..8e17974f` (2 commits, arreglo del 11).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 1
Deuda solucionable pendiente: 1

Los hallazgos 1 y 3 a 11 están arreglados; el 2 queda apuntado con destino válido. En el código no queda ningún defecto abierto. Falta solo un registro en la ficha (12).

## Hallazgos abiertos
12. **Menor, sin cambio de código. La ficha 105 no recoge el arreglo del 11** (`production/stories/herramientas-de-trazado/historia-105-confirmar-solo-lo-visto.md`, acaba en «Tercer repaso», hallazgo 10).
   - Escenario: `a837eba5` y `8e17974f` no tienen anotado ni el fallo inicial ni el verde. El último verde escrito (2428 y 9473) es anterior a los dos tests nuevos, así que nada acredita que la punta de la rama pase. En esta revisión no se ha podido ejecutar.
   - Arreglo: pasar las rápidas sobre `8e17974f` y añadir un «Cuarto repaso» con las dos cosas. Si sale verde, basta mirar la ficha para aprobar.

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
11. **Arreglado** (esquinas lejos de los empalmes fundidos): `AddSpan` ensancha la caja, además de `JunctionMm`, en la mayor de la distancia de fusión y el ancho más el fondo de la caja. Eso cubre la separación entre dos nodos cualesquiera de la cadena, y la tangente ya va en `JunctionMm`. El tope es el lado del mapa, que lo cubre entero, y evita desbordar.
   - **Corrección a la quinta pasada**: dije que quedarían fuera dos ramas curvas que salen convergiendo. No es así: si convergen, el giro es de más de media vuelta y `Between` da una esquina en los propios nodos (`JunctionBuilder.cs`, `turn < 0`). No hace falta declarar el mapa entero.
   - Los dos tests piden trozos que, según las cuentas, no salen sin el arreglo: con la región de antes se llega a 59,5 m, y en la cadena a 91,5 m sumando solo una distancia de fusión; el trozo pedido empieza en 96 m. El comentario sobre los máximos de los esquemas está corregido.

## Comprobado
- **Sexto archivo de la 105, `CaptureBuilder.cs`: justificado.** Son dos miembros de solo lectura (`ReachBeyondMargin` y `Roads`), y el margen solo lo conoce esa clase. Cumple el tope de 6 de `CLAUDE.md`; pasa en uno el de 5 por arreglos de esta revisión. Ya está en los reclamos de la r774. Las tandas tercera a sexta no añaden archivos de producción.
- **Test cambiado**: pasar de 12 a 8 era correcto (12 era el margen sumado dos veces), y la versión nueva, en `TerrainPlanControllerTests`, sí protege el ancho.
- Los tres tests nuevos de caminos fallan sin el arreglo según las cuentas (94,75 m frente al borde de 96; 11,3 m frente a una búsqueda de 10). Los commits de test van antes que el de código, también en la quinta y la sexta tandas.
- `TheDistancesOfTheRules_AreAllKnownToTheRegion` avisa de una distancia nueva en las reglas; sus límites están escritos en la ficha.
- Con los datos del juego, `SpansPlaces` es falso y la región no cambia con la quinta ni la sexta tanda.
- `Cotangent` termina siempre: el esquema limita los ángulos a 15-60°.
- `comprobar-deuda`: sin hallazgos. Árbol de la r774 limpio y fusión con `main` (`63ec7d7e`) sin conflictos. El verde de la ficha (2428 y 9473, rápidas) es de la quinta tanda; el de la sexta falta (12).

## Para la principal
- El 12 lo cierra la r774 con una pasada de las rápidas y unas líneas en la ficha.
- Al integrar: añadir la 112 a la tabla de la épica (Bloqueada por `r691-079b`) y llevar el hallazgo 2 a `hallazgos-abiertos.md` con ese destino; cerrar la línea 308 solo para la zanja; en la 319, taludes y empalme quedan resueltos; 104 y 105 pasan a `Implementada`.
- La 096 y la 106 siguen esperando a esta rama.
