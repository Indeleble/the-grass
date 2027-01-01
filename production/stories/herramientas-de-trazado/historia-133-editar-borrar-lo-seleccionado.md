# Historia 133: En Editar, borrar lo seleccionado (la lógica: marcas, confirmar y deshacer)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Origen**: r417 H4; decisión del usuario, 2026-12-26: borrar un camino construido entra en el MVP
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4, 6, 8 («Plano que vuelve») y 15; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 11 y «Estados y transiciones» · **ADR**: ADR-0016 (aprobado); ADR-0003 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Presentation · **APIs de Godot**: ninguna
> **Cambia la simulación**: no.

## Diseño
Una marca es un paso que añade **tramos** a los rayados. Lo rayado es la unión de todos los pasos, y confirmar manda esa unión en un solo comando (137). Lo que se ve, lo que cuenta el diálogo y lo que se borra son el mismo conjunto, en cualquier orden de marcado.

## Criterios de aceptación
Entrada: la selección de la 131 y la red publicada. Nada se envía hasta confirmar.

- [x] CA-H133-1 (tramo): borrar con un tramo seleccionado (recto, o curva que es un tramo propio) raya ese tramo.
- [x] CA-H133-2 (nodo): borrar con un nodo de extremo o de unión raya todos los tramos vivos que llegan a él en la red publicada, estén ya rayados o no.
- [x] CA-H133-3: con un nodo de dos ramas no raya nada y devuelve el motivo: el jugador lo lee junto al cursor y, si quiere quitar camino, selecciona un tramo y lo borra.
- [x] CA-H133-4 (camino): con un camino entero seleccionado no raya nada y devuelve el motivo: se borra por tramos (decisión del usuario, 2026-12-26).
- [x] CA-H133-5 (en reemplazo): un tramo en reemplazo y su obra nueva (144) cuentan como una sola rama del nodo y se rayan juntos. Tests: extremo con un tramo en reemplazo (se raya, no es «de dos ramas»); nodo de dos ramas con una en reemplazo (CA-3, no es una unión).
- [x] CA-H133-6 (lo que no se puede): si entre los tramos hay uno `Dismantling` o una pasarela terminada (`Built`, `Cut` o `BeingReplaced`), no se raya ninguno y devuelve el motivo. Una pasarela sin terminar y un tramo en reemplazo que no es pasarela sí se rayan (`RoadEliminations.CanEnd`). Si la orden de un tramo no se puede soltar lo decide la simulación al aplicar (CA-9).
- [x] CA-H133-7 (el orden no cuenta): el comando es el mismo en los dos órdenes en: (a) una unión de tres ramas y una de ellas; (b) dos uniones vecinas; (c) los ramales de dos T del mismo camino. Test además con la simulación: misma red final.
- [x] CA-H133-8 (pasos): cada marca que añade algo es un paso de deshacer y rehacer; la que no añade nada, no. Descartar las quita todas.
- [x] CA-H133-9 (confirmar): envía un `DeleteSegmentsCommand` con lo rayado, por id ascendente, y deja el plano sin marcas. Si se rechaza, vuelven como un paso las que siguen vivas y aún se pueden borrar (CA-6), y se da el motivo, también si no queda ninguna.
- [x] CA-H133-10 (en cola): mientras la orden está en cola, sus tramos se dan como «en cola» y marcarlos otra vez no añade nada.
- [x] CA-H133-11 (la red cambia): un tramo marcado que en una publicación nueva ya no está vivo, o ya no se puede borrar (CA-6), pierde la marca y se da un aviso; nunca en silencio. Un tramo y su obra nueva cuentan como una sola marca perdida, y la obra que se cancela o pasa a otra mientras el tramo sigue marcado no cuenta. Un tramo nuevo en un nodo marcado no se raya solo; la obra en cola (CA-10) tampoco vuelve a rayarse.
- [x] CA-H133-12: con trazos sin confirmar no se marca y se da el motivo.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` En este primer corte el plano no mezcla borrados y trazos: «confirma o descarta antes el trazado». Mezclarlos exige evaluar el trazado contra una red sin lo borrado.
- `[PREGUNTA: aplicada la recomendada]` Las marcas viven en `Presentation`, junto al plano, sin ADR nuevo: son listas de ids.
- `[PREGUNTA: aplicada la recomendada]` Si un tramo marcado entra después en reemplazo, su obra nueva se marca también: borrarlo la cancela, y lo que se ve tiene que ser lo que se borra.
- `[PREGUNTA: aplicada la recomendada]` Una obra que reemplaza a varios tramos: marcar uno viejo raya ese y la obra; marcar la obra, todos (lo mismo que propone CA-H138b-5).
- `[PREGUNTA: aplicada la recomendada]` Un camino cerrado sobre un nodo cuenta allí como dos ramas.
- `[PREGUNTA: aplicada la recomendada]` El motivo del rechazo y el número de marcas perdidas se dan hasta la siguiente acción del jugador sobre las marcas; que «Supr» se rechace no los quita.
- Decidido (usuario, 2026-12-26): por ahora no se borra el camino entero, solo por tramos y nodos (CA-H133-4).

## Límite conocido
Una curva de **un solo nodo** comparte cada mitad con el recto de su lado: hasta la 080 (y que la vista sepa cuál es ese nodo), borrar ese tramo quita el recto y la media curva juntos.

## Archivos (3)
`src/Presentation/Tools/`: `RoadEditMarks.cs` (nuevo), `RoadEditController.cs` (nuevo, con su propio `OrderTracker`), `RoadToolFeed.cs` (le pasa las publicaciones; el controlador entra como parámetro opcional, así `ValleyView` no cambia hasta la 141).
Tests: `tests/Presentation.Tests/Tools/RoadEditMarksTests.cs`, `RoadEditControllerTests.cs`, `RoadEditNetwork.cs` (montaje común) y `tests/Simulation.Tests/Roads/RoadEditMarksOverTheNetworkTests.cs` (nuevos); `RoadToolFeedTests.cs`.
Además, con la 147 ya integrada: `tests/Simulation.Tests/Architecture/ArchitectureTests.cs` (`DeleteSegmentsCommand` en `ConfirmsARoadsPlan`).

## Fuera de alcance
El clic, el resaltado y el rayado (140, 141); los botones y el diálogo (145, 142); añadir y mover nodos, nodos del plano y planos en cola (épica `edicion-de-caminos`).

## Dependencias
131, 137 y 144. La 079 integrada (un tramo por cada par de nodos).

## Evidencias
**Fallo inicial** (2026-12-27, con firmas que compilan y no hacen nada):
- `dotnet test tests/Presentation.Tests --filter "…RoadEditMarks|…RoadEditController|…ReachesTheMarksOfEdit"`: 54 casos, 52 fallan. CA-1 `Expected: [2] · Actual: []`; CA-2 `Expected: [1, 2, 3] · Actual: []`; CA-3 `Expected: TwoBranchNode · Actual: None`; CA-9 `Expected: ReasonCode { Id = 1 } · Actual: null`; CA-11 `Expected: 1 · Actual: 0`; CA-12 `Expected: PendingStrokes · Actual: None`. Los 2 que pasan son guardas de «no hace nada» (deshacer sin pasos, confirmar sin marcas).
- `dotnet test tests/Simulation.Tests --filter "…RoadEditMarksOverTheNetwork"`: 3 fallan. CA-7 `Expected: 3 · Actual: 0` (tramos marcados antes de enviar).
**Verde final** (2026-12-27, con `main` fusionada):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2.711 pasan; Simulation 10.604 pasan y 1 omitido; ningún fallo. `ArchitectureTests`: 54 pasan.
- Lentas en Release de lo tocado (`Tools` y `PausedRoadToolFeed` de Presentation): 5 pasan. Las de simulación no hacen falta: no cambian `src/Simulation` ni `data/`.
- Build sin avisos; `dotnet format --verify-no-changes` limpio en los archivos de la historia.
- Criterios, en `RoadEditMarksTests` salvo que se diga: CA-1 `ASection_…`; CA-2 `AnEndNode_…`, `AJunction_…`; CA-3 `ANodeOfTwoBranches_…`; CA-4 `AWholeRoad_…`; CA-5 `AnEndWithASectionBeingReplaced_…`, `ANodeOfTwoBranchesWithOneBeingReplaced_…`, `ASectionBeingReplacedAndItsWorks_…`; CA-6 `ASectionThatCannotEnd_…`, `AFootbridgeNotFinished_…`; CA-7 `RoadEditControllerTests.TheCommand_…` y `RoadEditMarksOverTheNetworkTests`; CA-8 `EachMarkThatAddsSomething_…`, `AMarkThatAddsNothing_…`, `Clear_…`; CA-9 `RoadEditControllerTests.Confirm_…`, `AnOrderTurnedDown_…`; CA-10 `WhatIsInTheQueue_…`, `RoadEditControllerTests.WhileTheOrderIsQueued_…`; CA-11 `AMarkedSectionThatIsOver_…`, `ANewSectionAtAMarkedNode_…`; CA-12 `RoadEditControllerTests.WithStrokesNotConfirmed_…`.
- Deuda: ninguna abierta en los archivos tocados (`comprobar-deuda.ps1`).
**Arreglos de la revisión previa** (2026-12-27, `previa-r908-133.md`: M1, m1 y m2):
- Fallo inicial (`47a5b9cfc`), 9 de 62 en `RoadEditMarksTests` y `RoadEditControllerTests`: M1 `Expected: 1 · Actual: 0` y `Expected: [1, 2, 3] · Actual: [1, 2, 3, 4]`; m1 `Expected: [2] · Actual: [2, 3]`; m2 `Expected: 1 · Actual: 2` y `Expected: 0 · Actual: 1`.
- Verde final: `Tools` de Presentation (rápidas), 816 pasan; rápidas de la solución: Presentation 2.720 y Simulation 10.604 (1 omitido), ningún fallo. `dotnet format --verify-no-changes` limpio en los archivos tocados.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: autorrevisión sin defectos abiertos; falta la independiente · Archivos: los tres de producción y los de test
1. `RoadEditMarks.CanEnd` repite en lo publicado la parte de `RoadEliminations.CanEnd` que no depende de las órdenes: la vista no puede leer el estado de la simulación. Si las dos se separan, la simulación rechaza la orden y las marcas vuelven con su motivo.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
