# Revisión previa: sesion/r774-herramientas-105-104 (9771ffd4, herramientas 105 y 104)

Sesión r777, 2026-12-25, solo lectura, sin subagentes ni `dotnet`. Primera pasada: `main...b508f070`. Repaso: `b508f070..9771ffd4` (9 commits).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 3
Deuda solucionable pendiente: 3

De los cuatro hallazgos de la primera pasada, 1, 3 y 4 están arreglados y 2 queda apuntado con destino. Los arreglos traen tres defectos menores nuevos (5, 6 y 7). Salen de leer el código; ninguno se ha reproducido.

## Hallazgos abiertos
5. **Menor. La región ya no cubre los taludes de la plataforma de un empalme** (`src/Presentation/Tools/RoadPlanController.cs:77`, `_reachMm`; lo introduce `3c7e3a44`).
   - Causa: el alcance es medio ancho del trazo + 50 m + una celda = 52,75 m desde el trazo **dibujado**. Los taludes también salen de las celdas de la plataforma (`RoadSectionSurface.Platforms`), que sobresale del trazo: 2,75 m a cada lado en una T de 90° con caminos de 1,5 m (medio ancho + 2 m de esquina), y más en ángulo agudo o con un camino de 4 m. Además, el extremo se mueve al eje del camino que toca. Hasta `b508f070` lo tapaba el margen sumado dos veces.
   - `ChunkBoxes.AddJoined` no lo cubre: declara el eje del camino existente con alcance 0, es decir, solo los 32 m del margen.
   - Escenario: T en una ladera donde el talud de la plataforma se acerca a los 50 m o no llega a tocar suelo, con el borde de un trozo justo tras los 52,75 m. La consulta falla con «does not hold chunk»: sale un error en vez de «el talud no llega al suelo», y un talud válido de casi 50 m no se puede confirmar.
   - Arreglo: sumar al alcance lo que puede sobresalir la plataforma y moverse el extremo, a partir de `rules` (`MaxRoadWidthMm`, `JunctionShape`, `JunctionLimits`), no de un número fijo. Test: T con taludes de 50 m cuya plataforma cruza el borde, con el evaluador real o comprobando los trozos declarados.
6. **Menor. El empalme se busca con distancias que solo valen con los datos de hoy** (`src/Presentation/Tools/ChunkBoxes.cs:52` y `RoadPlanController.cs:73`).
   - Las muestras del trazo distan hasta 16 m **por eje**, 22,6 m en diagonal: un cruce puede quedar a 11,3 m de la más cercana, no a 8 m como dice el comentario. Hoy se salva porque 8 + 3,5 m de margen = 11,5 m.
   - `_joinMarginMm` es ancho mínimo + separación entre nodos; el evaluador usa la mitad de la suma del ancho del trazo y el máximo (`RoadPlanTopology.Near`).
   - Escenario: `min_node_spacing_m` a 0,5 (permitido por el esquema, y el usuario quiere bajarlo). El margen baja a 2 m: un cruce en diagonal con un camino largo (10 m < 11,3 m) o un extremo que toca un camino de 4 m (2 m < 2,75 m) dejan de detectarse y vuelve el hallazgo 1.
   - Arreglo: medir la mitad de la parte en diagonal y usar el mismo margen que `Near`. Test con separación de 0,5 m.
7. **Menor. El test cambiado ya no comprueba el ancho de la banda** (`tests/Presentation.Tests/Tools/TerrainToolFeedTests.cs:60`).
   - El trazo va por z = 62 m, fila 1 de trozos, y el margen del arnés es 1: el trozo 8 (fila 2) entra siempre por el margen, aunque el alcance fuera 0. El cambio de 12 a 8 es correcto, porque 12 era la suma doble, pero el test pasa aunque se quite el ancho del cálculo, y ningún otro lo protege.
   - Arreglo: margen 0, como en `TheDeclaredRegion_OfALongDiagonal_FollowsTheTrench`, con una banda cuya mitad cruce el borde y el eje no. La celda extra del alcance también cruza en z = 62: hay que elegir una z donde solo cruce gracias al ancho.
   - De paso: en `TerrainPlanControllerTests.cs:36-39`, los comentarios de otros dos tests han quedado encima del test de la diagonal.

## Hallazgos de la primera pasada
1. **Arreglado** (empalme con un camino largo): la región lleva el eje entero de los tramos que siguen el terreno, y se recalcula al cambiar la red. El test usa el evaluador real y falló por la razón esperada. Quedan los bordes de 5 y 6.
2. **No se puede solucionar ahora; destino válido: historia 112** (preparación de acopios en los caminos).
   - Cumple el punto 2 de «Antes de integrar, todo lo solucionable»: falta una rama sin integrar. `RoadPlanEvaluator.cs` está reclamado por `r691-079b` y esa rama lo cambia de verdad. No se puede rodear: el total que comparan la vista y el dueño se forma ahí (`:51` y `EarthworksCostOf`).
   - La 112 recoge el caso en sus criterios (CA-H112-1 a 3), nombra qué la desbloquea y cabe en 4 archivos. Sus líneas (35-80) no chocan con las de la 079b (147 en adelante).
   - **La rama no empeora el caso**: no toca `src/Simulation` ni `PlanConfirmation`; los caminos comparan lo mismo que en `main`. Solo mejora la zanja.
3. **Arreglado** (coste de la región): medido y anotado, de 234 a 148 trozos. La primera captura de 1 km cuesta 0,55-0,76 ms, sobre los 0,5 ms de ADR-0016. Repartir las copias entre fotogramas es un diseño nuevo; lo recoge CA-H076-8, que obliga a escribir su historia si no cabe. Destino aceptado.
4. **Arreglado** (diagonal de la zanja): `ChunkBoxes.AddAlong` sirve a las dos herramientas, con test que falla sin el corte.

## Comprobado en el repaso
- **Sexto archivo de la 105, `CaptureBuilder.cs`: justificado.** Son dos miembros de solo lectura (`ReachBeyondMargin` y `Roads`) y el margen solo lo conoce esa clase. Cumple el tope de 6 de `CLAUDE.md` y pasa en uno el de 5 de las historias, por arreglos de esta revisión.
- Descontar el margen es exacto para el propio trazo: `Batters` lee como mucho 26 celdas desde la celda del borde y caben en 52,75 m.
- Arcos: `SpanCrosses.AxisOf` muestrea igual que el evaluador (`SampleAxis`).
- `RoadNetworkPublisher` solo cambia de objeto cuando cambia la red: la región no se recalcula en cada publicación.
- Cada cambio de código tiene antes su test. `comprobar-deuda` y `comprobar-historia`: sin hallazgos. Árbol de la r774 limpio y fusión con `main` sin conflictos. Verde tomado de la ficha (2421 y 9473, rápidas), no repetido.

## Para la principal
- `CaptureBuilder.cs` no figura en los reclamos de la r774: reclamarlo en su nombre antes de los arreglos y de integrar.
- Al integrar: añadir la 112 a la tabla de la épica (Bloqueada por `r691-079b`) y llevar el hallazgo 2 a `hallazgos-abiertos.md` con ese destino; cerrar la línea 308 solo para la zanja; en la 319, taludes y empalme quedan resueltos cuando se cierren 5 y 6; 104 y 105 pasan a `Implementada`.
- La 096 y la 106 siguen esperando a esta rama.
