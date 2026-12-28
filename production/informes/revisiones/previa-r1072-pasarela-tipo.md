# Revisión previa: `sesion/r1072-pasarela-tipo` (caminos 029d-1 y 029c-1)

Revisión independiente de solo lectura (r1073), 2026-12-28. Diff `main...sesion/r1072-pasarela-tipo`, `93eba7576..1896b85b5` (6 commits, 16 archivos).
Leído, no ejecutado: esta sesión no ha compilado ni pasado pruebas; los resultados de pruebas y de SimCli son los que anota la rama.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Primera pasada (r1073): CON DEFECTOS, 2 hallazgos menores. Repaso (r1074): los dos cerrados.

## Repaso de los arreglos (r1074, 2026-12-28)
Solo `1896b85b5..6191befc6` (5 commits, 9 archivos). Leído, no ejecutado: las pruebas y el hash son los que anota la ficha 029d-1.
- **H1, cerrado** (`46244b18f`). `BuildRoadHandler.CanBeJudged` rechaza con `UnknownType` un tipo marcado si `rules.Footbridge` es nulo, antes de evaluar el plano; la marca llega por `RoadTypeLimits.IsFootbridge`. `roads.build` es la única orden que trae un tipo de fuera: editar, partir y unir copian el del tramo. El test usa la partida real y un plano que antes se aceptaba (fallo inicial: razón 0 en vez de 2), y compara el hash de todos los sistemas salvo `commands`, que cuenta la orden rechazada.
- **H2, cerrado** (`2106c2bc2`). `RememberPiers` rechaza la distancia negativa antes de cambiar nada, con su caso en el test, que ahora se llama `RememberPiers_ThatWouldNotLoad_IsRejectedAndChangesNothing`.
- **Test antes** (`cb659985f`), con la firma mínima para que el fallo sea de aserción. El `using` quitado (`6191befc6`) no se usaba y va en un commit aparte.
- **Sin efectos nuevos:** el valor por defecto `false` deja igual a quien construye `RoadTypeLimits`; el hash del día 1 12:00 sigue en `d0dd847bbbbb5eac`. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. Árbol limpio y fusión con `main` (`f9adf2aad`) sin conflictos.
- **Para la principal:** la 029d-1 suma ocho archivos de producción, sobre el tope de 6, por el arreglo que propuso esta revisión; está escrito en su ficha. Su nota «Hasta montaje 031a `BuildRoadHandler` admitiría el tipo 1» es la previa a la historia (fechada en r796) y la corrige «Desviaciones»: no se cuenta como hallazgo.

## Filtro sin modelo
- `comprobar-premisas.ps1`: sin hallazgos. `comprobar-historia.ps1 -Rama`: 2 historias, sin problemas. `validar-docs.ps1`: 0 errores.
- `comprobar-deuda.ps1 -Rama`: EXACTA solo TD-465 (`RoadNetwork.cs`), con historia (caminos 035). TD-502 sale como CARPETA; ver H1.
- Test antes que implementación en las dos historias. Árbol limpio. Se fusiona con `main` (`dea201c54`) sin conflictos (`git merge-tree`).

## Hallazgos

### H1 (menor, cerrado): `roads.build` acepta ya el tipo pasarela y lo construye como camino de tierra
`src/Simulation/Roads/BuildRoadHandler.cs:31`, `src/Simulation/Session/SessionRoadRules.cs:31`
- Hasta ahora la partida tenía un solo tipo y una orden con `TypeId` 1 se rechazaba con `UnknownType`. Con dos tipos pasa ese filtro.
- `Rules.Footbridge` sigue nulo hasta montaje 031a, así que `FootbridgePlan.Normalised` no la marca como tablero: se evalúa como camino, pide terraformación y se guarda como `footbridge`, sin pilares.
- Escenario: una orden que no venga de la herramienta (un test, una grabación editada) con `TypeId` 1. Si esa partida se guarda y se carga después de 031a, el tramo pasa a ser un tablero sin pilares y con el suelo ya movido.
- Desde el juego no se alcanza: la subherramienta está en `NotMadeYet` (`ToolSelector.cs:49`) y las herramientas dibujan el tipo 0 (`RoadPlanController.cs:188`, `PlanGhost.cs:252`). Por eso es menor.
- La ficha 029d-1 lo conoce y lo deja a 029c-3 y 010d-1, pero esas recogen los pilares y la rasante, no el rechazo mientras falten las reglas.
- Arreglo propuesto (3 archivos): llevar la marca a las reglas (`RoadTypeLimits` o equivalente, en `RoadPlan.cs`), rellenarla en `SessionRoadRules.cs` y rechazar en `Validate` con `UnknownType` un tipo marcado cuando `rules.Footbridge` es nulo. Test antes, sobre la partida: orden con tipo 1, `UnknownType` y hash igual. 031a lo abre sola al dar las reglas.

### H2 (menor, cerrado): se puede anotar un pilar que luego impide cargar la partida
`src/Simulation/Roads/RoadNetwork.cs:127` frente a `RoadNetwork.Saving.cs:170`
- `RememberPiers` comprueba el punto y la celda, pero no la distancia. `ReadPiers` exige `distance >= 0`.
- Escenario: quien llame con una distancia negativa no recibe error; entra en el hash, se guarda, y al cargar falla la red entera. Hoy nadie llama en producción y `FootbridgePiers.Along` da siempre 0 o más.
- Arreglo: rechazar la distancia negativa en `RememberPiers`, con un caso más en `RememberPiers_OutsideTheMap_IsRejectedAndChangesNothing`.

## Lo que se pidió mirar
- **Guardado versión 2: correcto.** La versión 1 se sigue leyendo (`oldestReadable: 1`) y deja los tramos sin pilares, también si la red de destino los tenía. La versión 3 se rechaza. Los pilares se leen y validan antes de restaurar, así que una carga que falla no cambia nada. El recuento se acota con los bytes que quedan. Los tipos se guardan por su id de texto: añadir `footbridge` no altera los guardados con `dirt_road`.
- **Partir:** `Split` crea las partes sin pilares y no lo avisa. No es defecto hoy, porque nada anota pilares en producción. Con las reglas montadas, `roads.split` rechaza un tablero (`EditRoadHandlers.cs:174`) y un plano que lo toca no es construible (`junction_on_crossing`).
- **Unir:** `NodeMerge.cs:72` excluye las pasarelas, también con las reglas montadas.
- **Mover un nodo:** crea un tramo nuevo sin pilares; lo recoge 029c-3 con criterio propio.
- **Borrar:** `RemoveSection` compacta la columna junto a las demás (`PiersOf_FollowTheirSectionWhenAnEarlierOneIsRemoved`). Un tramo cancelado o partido conserva sus pilares en el hash, como el resto de su fila: es TD-465.
- **Hash:** distancia, punto, celda y recuento entran, con un test por campo. Los cuatro valores dorados de `CurveNodeCrossTests` cambian por el recuento de cada tramo, y los de las piezas no cambian. Sin tramos no se añade ningún byte, lo que concuerda con el `d0dd847bbbbb5eac` que anota la rama. La marca del tipo entra en el hash del contenido.
- **Tipo nuevo en otros sitios:** `dirt_road` sigue siendo el 0. La generación lo busca por nombre y el ancho máximo no cambia. Dos tipos marcados fallan al cargar.

## Altura propia en cada extremo (decisión del usuario)
Nada de la rama lo impide.
- El pilar guarda distancia, punto y celda, no altura: no hay que cambiar el guardado por ella. Dónde se apoyan los pilares no depende de la altura.
- Cada extremo es un nodo con su cota, el trazo admite una cota por punto (`HeightTenthMm`) y el tablero ya se calcula como rampa entre los dos.
- El tipo hereda los 15° del camino de tierra: esa es la inclinación máxima entre extremos, la de la regla 9.
- Para la principal: la pregunta 2 de `pasarela-plan-2026-12-28.md` recomendaba dejar para después la elección de altura. Hay que ajustar el plan y herramientas 110 y 111 a la decisión.

## Deuda
- Solucionable, 0: H1, la parte de TD-502 que abría esta rama, está arreglada. Al integrar, la principal actualiza la nota de TD-502, que aún da por único motivo que solo se dibuja el tipo 0.
- No solucionable ahora, con destino: el resto de TD-502 (rasante fija en 010d-1; reserva de madera en 010d-2, falta el sistema de recursos), los pilares al construir y mover (029c-3) y TD-465 (caminos 035).
