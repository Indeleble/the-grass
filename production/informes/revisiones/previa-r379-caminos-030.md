# Revisión previa: sesion/r379-caminos-030

> **Fecha**: 2026-12-19 · **Revisor**: r381-previa-r379 (Opus, solo lectura); repaso r385-repaso-r379 (Opus, solo lectura) · **Rama**: `sesion/r379-caminos-030` (77671e0b..14f6aafa)
> **Historia**: `production/stories/caminos/historia-030-union-sobre-un-tramo-en-reemplazo.md` · **Origen**: M1 de `2026-12-19-caminos-revision-independiente.md`

## Filtro sin modelo
- `comprobar-premisas.ps1` sobre `src/Simulation/Roads/RoadPlanEvaluator.cs` y `tests/Simulation.Tests/Roads/BuildRoadTests.cs`: sin hallazgos.
- Batería: último registro `2026-12-19-bateria-b.md` (main cc04f63f, PASS). En el repaso no se compila (por encargo). La ficha anota `BuildRoadTests` 33/33, rápidas en verde (Simulation 8713, Presentation 1872), lentas `Roads` y `Content` en verde.

## Primera pasada: lo comprobado y correcto
- `BeingReplaced` cuenta como corte de un tramo no estable: la T y la X sobre A–B se rechazan; vista previa y `roads.build` usan el mismo evaluador; el rechazo deja el hash igual.
- Estados vecinos (Replaced, Split, Cancelled, Dismantled fuera de la rejilla; Dismantling/Cut solo en pasarelas, que la regla 9 ya cubre) y CA-H030-3 como guarda real.

## Repaso de los arreglos (5a20cb4a test, 48e3c617 fix, 14f6aafa ficha)
- **M1 cerrado.** `JoinsOfReplacedRoads` (`RoadPlanEvaluator.cs:254-272`) rechaza con `road_being_replaced` (a) el corte de un tramo En reemplazo y (b) la parada `ExistingNode` cuyos tramos vivos son todos En reemplazo (`OnlyReplacedAt`); el reaprovechamiento de un tramo En reemplazo pasa a NotBuildable (`:295-297`). Cubre las cuatro formas: acabar en B y pasar junto a B (paradas `ExistingNode`), T a menos del espaciado (la regla 1 la convierte en `ExistingNode` B) y reaprovechar A–B (rama `reused`; si el trazo sigue A–B y sale de él, la salida es `OnSection` sobre A–B o `ExistingNode` B, también cubiertas).
- **Falsos positivos, ninguno.** Un nodo con otro tramo vivo (terminado, en obra o el sustituto) no se rechaza (`All`); A y B' siguen admitiendo uniones (guarda `Build_JoiningTheNodesOfAReplacement_StaysBuildable`, real: una regla «nodo con algún tramo En reemplazo» rechazaría A). Nodo sin tramos vivos: `All` de vacío devuelve lista vacía, sin razón. Con `MoveNodeHandler` (lector `NetworkWithout`, que oculta los tramos que se replanifican y los que estos iban a sustituir) no aparece un nodo retenido con solo tramos En reemplazo visibles: mover un nodo reemplaza todos sus tramos, así que ese nodo ya no admite nada nuevo.
- **`SectionsNear` con caja de ±1 mm** cumple el contrato «nunca menos» de `IRoadNetworkReader.cs:20-24` y solo indexa tramos no finales (`RoadNetwork.Reader.cs:12`); el filtro por `Start/End == nodo` deja solo los tramos del nodo. Correcto. El lector no tiene adyacencia por nodo, así que es la vía razonable.
- **Tests.** Los cuatro casos de `Build_JoiningTheNodeOfASectionBeingReplaced_IsNotBuildable` caen con el código anterior: el plan quedaba Adjusted (`joined_node`/`reused_road`) y el test exige NotBuildable con el código y el id de A–B; comprueban también el rechazo de `roads.build` y el hash igual. El commit `test(...)` deja la constante para que compile y va antes del `fix(...)`.
- **Parámetro y texto.** El parámetro es el id del tramo En reemplazo, también cuando la unión es por el nodo (`RoadPlanReasons.cs:57-59` lo documenta). Las plantillas en/es no usan parámetros, igual que `unfinished_road`, y `PlanMarkModel` solo asigna código → clave (`PlanMarkModel.cs:51`), así que es coherente. Locale en los dos idiomas: `en/tools.po` «The road it joins is going to be replaced», `es/tools.po` «El camino al que se une va a ser sustituido». Sin texto de jugador en el código. Comentario de `UnfinishedRoad` corregido.
- **Arquitectura y alcance.** `PlanMarkModel.cs` es Presentation en C# puro (sin Godot): una entrada en el diccionario, imprescindible para no mostrar `tools.reason.unknown`. 5 archivos de producción (evaluador, razones, 2 `.po`, `PlanMarkModel`), ≤ 5 y declarados en la ficha.
- **Hash.** Solo cambian las razones de los planos que tocan un tramo En reemplazo o un nodo que solo tiene tramos así; un rechazo no cambia el estado. Los demás planos producen las mismas razones y huella: sin efecto en el hash del día 1.
- **Defectos nuevos:** ninguno. `cuts` se enumera dos veces (dos lecturas de `Section` por parada): coste despreciable, sin efecto.

## Hallazgos
- **M1 (medio)**: unir al nodo B. **Cerrado** en 48e3c617 (ver repaso).
- **m1 (menor)**: el texto de `unfinished_road` no servía. **Cerrado**: código propio `road_being_replaced` con texto en en/es. El glosario lo añade la principal.

## Descartados (con motivo)
- **CA-H030-2 a nivel de red con `Network.Replace`**: el comando de mover llama exactamente a `network.Replace` (`EditRoadHandlers.cs:182-185`); no es un hueco.
- **Prefijo `feat` en vez de `fix`** (57f28deb): convención, sin consecuencia.
- **Evidencia de la ficha, algo imprecisa**: en el segundo **Fallo inicial**, el caso CA-H030-1 con el código nuevo no cae con «Actual: Adjusted», sino en `Assert.Equal` del código (`road_being_replaced` frente a `unfinished_road`). Es un fallo de aserción real y el resto de la evidencia es exacta, así que no afecta al código ni a la regla 7. La principal puede afinar la frase al cerrar.

## Veredicto
Veredicto: APROBADA
Hallazgos abiertos: 0
