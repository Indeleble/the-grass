# Previa de `sesion/r752-fichas-errores-2` (r755, solo lectura)

Diff `main...sesion/r752-fichas-errores-2` en `5d9be774`: 16 fichas, sin código. Contrastado leyendo `src/` y `data/` en `b43e3ae9`; no se ha ejecutado nada. Filtro sin modelo: no aplica (solo fichas).

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
Deuda solucionable pendiente: 2 (las filas de `_roads`, hallazgo 3; el comentario de la huella, hallazgo 7)

## Hallazgos (rutas de `src/Simulation/` abreviadas)
1. **Serio: necesidades 019, número repetido.** `main` ya tiene `historia-019-el-agua-bebida-sale-del-valle.md` y la 020 (`599dce39`, posterior a la base de la rama), con fila en la épica y citas en `deuda-tecnica.md`. Al integrar habría dos 019 y dos juegos de `CA-H019-n`. Arreglo: pasar a la 021 (archivo, título, criterios y reclamo).
2. **Serio: terraformación 048, el diseño deja fuera el caso del nodo compartido.** Solo mira encargos «del mismo grupo», pero `OwnCells` quita celdas con `IsPlannedByRoad` e `IsOfEarlierSegment`, que usan `GoesWith`: mismo camino **o nodo compartido por dos caminos** (`WorkOrders.Roads.cs:105-139, 164-167, 241`).
   - Escenario: el camino B acaba en un nodo de A, en obra, y sus únicas celdas por mover son las del nodo. B nace `Finished` y hace su superficie antes de la tierra de A, también tras el arreglo.
   - «Sin terminar» debe excluir también `Cancelled` (como `IsEnded`); si no, cancelar A deja a B esperando siempre.
   - Arreglo: usar `GoesWith`, y añadir un criterio de dos caminos con nodo común y otro de encargo anterior cancelado. `_nodeCells` y `TieAt` son privados de `WorkOrders`: entra `WorkOrders.Roads.cs` (3 archivos).
3. **Medio: caminos 035, quedan filas muertas de camino.** `BuildRoadHandler` crea una fila con `AddRoad` por orden, y `WriteState` escribe `_roads` (`RoadNetwork.cs:73, 271`); nada la quita. Tras desmantelar un camino entero, la purga de tramos y nodos deja su `RoadId` en el hash y en el guardado, contra el título de la ficha. Arreglo: purgar también los caminos sin tramos, con su criterio. Mismo archivo.
4. **Medio: ciclo de vida 040, falta un emisor del desbordamiento.** `AgeTable.Interpolated` (`AgeTable.cs:28-34`) multiplica y suma con `RatioMath` antes de llegar a `DeathRisk` y, por `FertilityTable`, a `ConceptionChance`. Una tabla con 10 decimales y una edad con 6 da denominadores de unos 7·10^19 y lanza ahí, fuera de los 3 archivos. Es el caso del mod que cita la ficha. Arreglo: añadir `AgeTable.cs` (4 archivos) y un criterio con edad entre dos puntos de la tabla.
5. **Medio: ciclo de vida 041, no cabe en 5 archivos.** CA-H041-2 pide un solo máximo común divisor, pero los dos son privados (`RatioMath.cs:39`, `SettlerAge.cs:36`): abrir `RatioMath` es necesario, no opcional, y salen 6. La ficha está escrita para pararse. Arreglo: que la 040, que ya toca `RatioMath.cs`, deje accesible la reducción, o pasar TD-132 a la 040.
6. **Medio: puntos en espera sin destino seguro** (regla 2 de «Antes de integrar, todo lo solucionable»). No arreglarlos hoy es correcto, pero «la historia de obras», «la que monte la humedad» o «la malla de caminos» no nombran nada vivo. Falta escribir el destino, y la fila de épica como encargo para la principal:
   - TD-439: hidrología 033a (montaje del suelo).
   - TD-482: épica `muros-editables` o herramientas 088d, que ya la cita como fuera de alcance.
   - TD-486 y TD-517: fila en la épica `montaje`; TD-457: fila en `terraformacion`.
   - Geometría 026: fila de la malla en la épica `caminos`, porque hoy la bloquea una historia que no existe.
7. **Menor: terraformación 046, rutas y comentario.** Los lectores de captura están en `Preview/`, no en `World/Terraforming/Preview/`: con esas rutas el reclamo no los cubre. El comentario de `WorkOrderFingerprint.cs:47` («counts every cut as earth») pasará a ser falso y la ficha permite dejarlo así: corregirlo siempre, sin contarlo como archivo de lógica.

## Comprobado y correcto
- **Defectos y «hoy falla»**: existen los de caminos 033 y 035, ciclo 040, generación 036, herramientas 105 y 106, hidrología 054, montaje 038, necesidades 019, terraformación 046 a 048 y textos 028. Caminos 034 depende de código que solo está en `r691-079b`.
- **Archivos suficientes**: caminos 033 (con su salida si no cabe), generación 036, herramientas 105 y 106, hidrología 054, montaje 038, necesidades 019, terraformación 046 (5) y 047, y textos 028. En la 046, los cierres de `CancelWorkOrderHandler.cs:177` no son otro emisor: solo cuentan tierra (`ClosingBatters.cs:153`).
- **Puntos quitados que se sostienen**: TD-489, TD-503, TD-509 y TD-511. TD-420 choca con CA-12d y CA-04c: es decisión del usuario.
- **Dependencias**: r748 no toca los archivos de la 040; r747 sí toca `PlanMarkModel.cs` (106) y no los de la 105.
