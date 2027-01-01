# Revisión previa: `sesion/r1075-pasarela-obstaculos` (caminos 029d-2 y 029c-2)

Revisión independiente de solo lectura (r1076), 2026-12-28. Diff `main...sesion/r1075-pasarela-obstaculos`, `775b31ce1..c230eb6d6` (7 commits, 16 archivos, 10 de producción).
Leído, no ejecutado: esta sesión no ha compilado ni pasado pruebas; los resultados y el hash son los que anota la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

## Repaso de los arreglos (r1077, 2026-12-28)
Solo `d7591097d`..`d7e617f9d` (4 commits), leído sin compilar ni pasar pruebas. H1, H2 y H3 cerrados; sin hallazgos nuevos.
- **H1, cerrado** (`56d6beb53`): `MoveNodeHandler` y `RoadSectionsAgain` reciben la fuente opcional, que llega a `ReadersWithout`; la usan las dos ramas de `Preview`, y `Validate` pasa por `Preview`. El test cubre la vista previa y la orden, con el acopio debajo (`deck_over_stockpile`, rechazada) y fuera (aceptada); el tramo original no pisa el acopio, así que el motivo solo puede venir del movimiento.
- **`BuildRoadHandler.cs:134`** pasa también la fuente, sin test: hoy no cambia nada, porque ese camino solo saca trozos y los obstáculos se leen en `ReasonsOf`. Por lo mismo, `DeleteSegmentsHandler.cs:43`, que no la pasa, no es un hallazgo.
- **H2, cerrado** (`d7591097d`): el test llega a `NetworkWithout` por `ReadersWithout`. Sin la línea del reenvío daría vacío, que es el fallo inicial anotado.
- **H3, cerrado** (`56d6beb53`): línea quitada.
- **Orden y alcance:** test antes que arreglo; 029d-2 queda en 6 archivos de producción, anotado en «Desviaciones». `comprobar-historia.ps1`: sin problemas. Se fusiona con `main` (`c407a5a19`) sin conflictos.
- **Deuda:** además de las dos de abajo, sale EXACTA TD-465 (`EditRoadHandlers.cs`), ajena al cambio y con historia (caminos 035).
- **Hash:** sin cambio según la ficha (`d0dd847bbbbb5eac`); concuerda con el código, pues `SessionRoads` no pasa la fuente.

## Filtro sin modelo
- `comprobar-premisas.ps1` (Roads, Preview, Publication): sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores.
- `comprobar-deuda.ps1 -Rama`: EXACTA TD-495 y TD-502 (`BuildRoadHandler.cs`), las dos de esfuerzo M y ajenas al cambio. TD-502 tiene historia (010d-1 y 010d-2); el disparador de TD-495 (partir arcos) no se toca.
- Test antes que implementación en las dos historias. Árbol limpio. Se fusiona con `main` (`469660153`) sin conflictos (`git merge-tree`).

## Hallazgos de la primera revisión (r1076; todos cerrados)

### H1 (medio): mover un nodo no comprueba acopios ni edificios
`src/Simulation/Roads/RoadSectionsAgain.cs:70`, `src/Simulation/Roads/EditRoadHandlers.cs:17`
- `ReadersWithout` crea `RoadStateReaders` sin la fuente de obstáculos, y ni `RoadSectionsAgain` ni `MoveNodeHandler` tienen por dónde recibirla. Con `Obstacles` nulo, `ObstacleReasonsOf` no da ningún motivo.
- Escenario, con las reglas ya montadas (031a): pasarela sin empezar junto a un acopio; se arrastra su nodo y el tablero queda encima. `MoveNodeHandler.Preview` la da por construible y la orden se acepta. La misma pasarela, trazada con `roads.build`, se rechaza. Incumple la regla 9 («a ninguna altura»).
- Hoy no se alcanza: la partida no monta `Rules.Footbridge`.
- No tiene destino. 029c-3 admite mover una pasarela no terminada y solo habla de pilares; 031a comprueba el obstáculo al construir, no al mover. Además, 031a cuenta solo archivos de `Session`: se encontraría con que no puede pasar la fuente.

### H2 (menor): el reenvío de pilares de `NetworkWithout` no tiene test y sí se puede probar
`src/Simulation/Roads/RoadSectionsAgain.cs:296`
- La ficha 029c-2 lo justifica con que la clase es privada. Pero se llega a ella desde los tests por `RoadSectionsAgain.ReadersWithout(...).Roads`: `RoadSectionsAgain` es `internal`, igual que `NetworkAsBuilt`, que esta rama ya prueba directamente.
- Consecuencia: si se borra la línea, el valor por defecto de `IRoadNetworkReader` devuelve vacío y ningún test falla. Es justo el fallo silencioso que la rama quería evitar.
- Arreglo: un caso en `FootbridgePierPublicationTests`: dos tramos, uno con pilares; sin el otro, los lectores dan los mismos pilares. Comprobar que falla al quitar la línea. `IRoadWorkOrders` ya trae `InPlaceOf` por defecto, así que sirve un doble como `NoOrders`.

### H3 (menor): línea en blanco sobrante tras la llave
`src/Simulation/Roads/RoadStateReaders.cs:11`
- La añade esta rama. `dotnet format` no la avisa. Se quita con el arreglo de H1.

## Las dos decisiones de la sesión
1. **`NoRoadBuildings` en vez de `Absent…`: correcta.** `AbsentPortsTests` exige que todo tipo `Absent*` esté en `Session` y en una lista cerrada, y `Preview` no debe depender de la raíz. El comentario del tipo lo explica y la ficha lo deja como `[PREGUNTA]` para el usuario. La ausencia de edificios ya se ve en `SessionPorts.AbsentSystems` (`buildings`).
2. **Cambio de `RoadSectionsAgain` sin test: el cambio es necesario; la falta de test, no.** Es H2. 029c-3 tiene un criterio que lo cubre por comportamiento (`crosses_pier` al mover un camino), pero eso no quita que se pueda probar ya.

## Destino de la fuente de obstáculos en `SessionRoads`
**Tiene criterio, no es hallazgo.** `SessionRoads.cs:89` crea `BuildRoadHandler` sin la fuente, y montaje 031a lo recoge:
- CA-MON031-1: lector de obstáculos real en la partida; sobre un acopio a 2,00 m, `deck_over_stockpile`, y sin él, construible.
- «La vista previa (`RoadPlanning.ReadersOf`) da la misma huella que `roads.build`»: detecta la diferencia de hoy, en la que la vista previa ya ve los acopios y la orden no.
- `SessionRoads.cs` está en su lista de archivos.
Lo que 031a no cubre es mover un nodo (H1).

## Comprobado sin defecto
- **Lectores de acopios:** los dos preguntan por las mismas celdas, sin distinguir acopios preparados, mojados o vacíos. El edificio va antes que el acopio en una misma celda. Solo leen.
- **Huella:** el test pasa la huella de la captura y espera `NotBuildable`; como `Validate` mira antes la huella, una diferencia daría `ResultChanged`. Prueba lo que dice.
- **Pilares publicados:** copia por tramo, en el orden de los ids. `RememberPiers` cambia la revisión de la red, así que se republica; sin cambios se comparte el mismo objeto.
- **Implementaciones de `IRoadNetworkReader` en producción:** cinco. Las cuatro que tienen o envuelven una red dan los pilares; `NoRoadsAround` queda vacía, como pide la ficha.
- **Hash:** nada de la rama entra en él; concuerda con el `d0dd847bbbbb5eac` anotado.
- **Pruebas anotadas:** la batería de rápidas tuvo un fallo (`AbsentPortsTests`), arreglado y repasado solo con sus 26 pruebas. La cubre la batería completa de la principal.

## Deuda
- Solucionable: ninguna (H1 y H2, pagados en la rama).
- No solucionable ahora, con destino: la fuente en `SessionRoads` (031a, que espera a 029c-3 y 010d-1) y los pilares de los tramos que añade una construcción, vacíos en `NetworkAsBuilt.cs:69` (029c-3 los fija; su lista de archivos no incluye `NetworkAsBuilt.cs`).

## Para la principal (fuera de esta rama)
- **029c-3:** contar `NetworkAsBuilt.cs` entre sus archivos o explicar por qué no hace falta.
- **031a:** añadir el caso de mover un nodo sobre un acopio en la partida (P2 en `hallazgos-abiertos.md`): `SessionRoads.cs:91` también debe pasar la fuente a `MoveNodeHandler`.
- **Edificios, dos fuentes:** `SessionVegetation.BuildingsOnCells` ya convierte el puerto `StockpileObstacles` en `IRoadObstacleReader`. Con el neutro que pide 031a, una partida con ese puerto real tendría edificios para la hierba y no para la pasarela. Conviene que 031a decida si usa ese puerto; la captura no publica edificios y habría que resolverlo también en la vista previa.
- **El caso inverso:** ningún código de producción responde `StockpileObstacle.Footbridge`, y no he encontrado una historia que lo recoja: se podría colocar un acopio bajo un tablero ya hecho, contra la regla 5 de terraformación. Hace falta antes de dar la pasarela por jugable.
