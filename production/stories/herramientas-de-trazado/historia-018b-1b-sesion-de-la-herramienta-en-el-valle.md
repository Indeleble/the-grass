# Historia 018b-1b: La sesión de la herramienta en el valle (consulta en vivo)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (2026-12-20, sesión r489; pendiente CA-H018b1-4, captura del usuario)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 4 · **ADR**: ADR-0011, ADR-0016 D7 (aprobados)
> **Origen**: segunda mitad de la 018b-1 (recuento real, 2026-12-19, sesión r342). Los criterios CA-H018b-1, CA-H018b1-2 a CA-H018b1-5 de la ficha 018b-1 son los de esta historia.

## Criterios de aceptación
- [x] CA-H018b-1: cada cambio del plano pide una consulta a `RoadPlanController` (025) y su resultado llega al dibujo (`RoadToolNode.ShowResult`, 018a-2) y al resumen (017b, ya convertido en la 018b-1a).
- [x] CA-H018b1-2: con la herramienta cerrada, la región declarada queda vacía y el valle sigue dibujando sin errores. (La parte «sin errores» en pantalla entra en la captura de CA-H018b1-4.)
- [x] CA-H018b1-3: cada fotograma recoge la consulta sin reservar memoria por fotograma.
- [ ] CA-H018b1-4: captura revisada por el usuario: un plano trazado en la partida real con su clase y su coste, y otro con una parte no construible, y las 4 capturas con datos del panel que dejó pendientes la 017b.
- [x] CA-H018b1-6 (diagnóstico de `caminosmal3`, 2026-12-20; `production/informes/diagnosticos/diagnostico-caminosmal3-2026-12-20.md`): la sesión entrega al panel, cada fotograma en que cambia la versión del plano, un `ToolPanelState` con `HasPlan = ToolPlan.HasContent`, `CanUndo` y `CanRedo`, y conecta `UndoPressed`, `RedoPressed` y `DiscardConfirmed` con `ToolPlan.Undo`, `Redo` y `TryDiscard(true)`; hoy `ToolPanel.SetPlanState` no se llama en ningún sitio y esos eventos no tienen suscriptor. Test en la parte sin Godot de Presentation. Con CA-H018b1-1 (el resultado de la consulta llega al dibujo), cierra que todo salga «Desconocida» y que el panel diga «No hay nada que deshacer» con un plano en pantalla.
- [x] CA-H018b1-5: la réplica de región recibe la publicación con la `FullSnapshot` antes de abrir la herramienta; con la réplica creada después de la instantánea, `Build` no falla con «have not arrived» (test con un doble de `ISimulationView` que entrega la `FullSnapshot` en la primera publicación).

## Archivos
Producción: 4 (recontados el 2026-12-19, sesión r342).
- src/Game/Tools/RoadToolSession.cs (nuevo: une controlador, nodo y panel por fotograma)
- src/Game/Valley/ValleyView.cs (crea la sesión en `Start` y le pasa la partida, la vista y los dos enteros de datos)
- src/Presentation/Tools/RoadToolFeed.cs (nuevo: envuelve `ISimulationView`, declara la región manteniendo `NeedsFullSnapshot`)
- src/Content/BaseGameContent.cs (accesor de `ColumnFillsDepthMax` y `ToolRegionMarginChunks`, como `TerrainView`)

## Fuera de alcance
Confirmar, «en cola» y rechazos (018b-2); la lógica del controlador (025).

## Evidencias
**Exigido**: captura con godot-mcp-runtime revisada por el usuario; si el cableado pide lógica nueva, TDD en `Presentation`.

Lo que no es Godot está en `RoadToolFeed` (Presentation): envuelve `ISimulationView` (el valle lee las publicaciones a través de él, así la réplica de la herramienta recibe la `FullSnapshot` desde el principio), declara la región sobre el interés del valle (conserva `NeedsFullSnapshot`), llama al controlador y da `Result`, `Summary`, `IsCalculating`, `HasPlan`, `CanUndo`, `CanRedo`, `Undo`, `Redo` y `Discard`. `RoadToolSession` (Game) solo copia eso al nodo y al panel cuando `Frame` dice que cambió. La consulta usa el ejecutor por defecto del controlador (`ThreadPreviewExecutor` sobre `PreviewWorker.Shared`); la parada del hilo es de la 063.

**Fallo inicial** (2026-12-20; commit de tests `e7154ae0` con las firmas de `RoadToolFeed`, que pasan las publicaciones sin aplicarlas y no declaran nada, y `BaseGameContent.ToolRegion` que devuelve `(0, 0)`):
- `TheFullSnapshotTheValleyTakesBeforeTheToolOpens_ReachesTheReplicaOfTheTool` (CA-H018b1-5): `Assert.Null() Failure: Value is not null`, `Actual: "The road network or the earthworks have not been p…"` (la réplica no recibió nada).
- `TheDeclaredRegion_KeepsTheInterestOfTheValley`: `Assert.Equal() Failure: Collections differ`, `Expected: [0, 1, 2, 4, 5, ···]`, `Actual: []`.
- `WithTheToolClosed_TheDeclaredRegionIsEmpty` (CA-H018b1-2): `Assert.NotEmpty() Failure: Collection was empty` (la herramienta abierta no declaraba región).
- `AChangeOfThePlan_IsAsked_AndItsAnswerIsTheResultAndTheSummary` (CA-H018b-1): `Assert.True() Failure` (el fotograma no daba cambio).
- `WhileThePlanIsAskedAgain_…` y `AFrameWithNothingNew_ChangesNothing_AndAllocatesNothing` (CA-H018b1-3): `Assert.NotNull() Failure: Value is null` (sin respuesta).
- `ThePanelFacts_…`, `Discard_EmptiesThePlan`, `WithTheToolClosed_ThePanelShowsNoPlan_…` (CA-H018b1-6): `Assert.True() Failure`; `UndoAndRedo_ActOnThePlan`: `Expected: Tuple (0, True)`, `Actual: Tuple (1, False)`.
- `ToolRegion_OfTheBaseGame_…` (Simulation.Tests/Content): `Expected: ToolRegionData { MarginChunks = 1, ColumnFillDepths = 8 }`, `Actual: … = 0, … = 0`.
- Corrección del test en `56921d1f` (antes de la implementación): la primera consulta se pide antes de que llegue la región y falla; el test la responde antes de la buena.
- Autorrevisión, `7814ac47`: `AfterDiscard_TheSummaryOfTheDiscardedPlanIsGone`: `Assert.Null() Failure: Value is not null`; arreglo en `1614c608`.

**Verde final** (2026-12-20): `dotnet build` 0 avisos; `dotnet format TheGrass.sln --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` 1945 (Presentation) + 8858 (Simulation) en verde, y tras el arreglo `1614c608` (solo Presentation) `tests/Presentation.Tests` rápidas 1946 en verde; lentas de `Content` 381 en verde; `comprobar-premisas.ps1` sin hallazgos en los 4 archivos; `ArchitectureTests` (con `DrawsThePieces`) en verde. Sin SimCli ni soak: no cambia la simulación ni la raíz de composición de la partida (hash igual). Commits: `e7154ae0`, `56921d1f` (test), `e28305a9` (feat), `47735263` (feat, Game), `7814ac47` (test), `1614c608` (fix).

**Pendiente para el usuario (CA-H018b1-4, captura; no se puede tomar desde un worktree).** Recompilar antes (`dotnet build` del proyecto Game o Play en el editor: el diagnóstico de `caminosmal3` vio una DLL antigua). Qué debe mirar:
1. Herramienta de caminos abierta, trazar un plano de dos o tres tramos: tras «Calculando…», cada parte sale con su clase (no «Desconocida») y el panel muestra el coste (trabajo en h, madera en m³).
2. Un plano con una parte no construible (por ejemplo un quiebro agudo): esa parte en rojo con su motivo y el panel con «N no construibles».
3. Deshacer y Rehacer activos y funcionando; «No hay nada que deshacer» solo sin pasos; Descartar abre el diálogo y vacía el plano.
4. Cerrar la herramienta (o pasar a Terreno): el valle sigue dibujando sin errores en la salida de Godot y el plano queda pendiente.
5. Las 4 capturas con datos del panel que dejó pendientes la 017b.

## Revisión de código
Autorrevisión (2026-12-20, sesión r489; falta la revisión independiente previa a integrar). Filtro sin modelo: premisas sin hallazgos, batería rápida en verde, formato limpio.
- **Arquitectura:** `RoadToolFeed` sin tipos de Godot y con tests; `RoadToolSession` solo copia valores. Game solo nombra de la simulación la vista y el buzón de órdenes (`PlayerInbox`, seguro desde cualquier hilo). `ToolRegionData` evita que Game nombre `TerraformingParameters`.
- **Datos:** el margen y la profundidad de la réplica salen de `terraforming.jsonc` por `BaseGameContent.ToolRegion`, los mismos que lee el publicador. Sin números de diseño nuevos ni textos nuevos (no hacía falta tocar `data/locale`).
- **Fotograma:** sin nada nuevo, `Frame` no reserva (test de 100 fotogramas); el interés solo se reenvía si cambia la referencia, y se declara sobre el último enviado para que el constructor de la captura devuelva el mismo.
- **Arreglado en la rama:** el resumen de un plano descartado quedaba como «respuesta anterior» del siguiente (`7814ac47`, `1614c608`).
- **Desviación del prompt:** el traductor no es `ToolPanelStateOf(ToolPlan, PreviewResult?)`: `ToolPanelState` vive en `ToolPanel.cs` (Game, con Godot) y los tests de Presentation no pueden nombrarlo sin tocar el `.csproj` o `ToolPanel.cs` (no reclamados). Lo calculado (resumen, calculando, plano, deshacer, rehacer) está en `RoadToolFeed` y se prueba allí; la sesión lo copia campo a campo.
- **Menores, anotados:** (a) `IsCalculating` es «hay plano y no hay respuesta para su versión»: con un trazo de un solo punto (no hay tramo que preguntar) o sin reglas, el panel dice «Calculando…», igual que el dibujo hoy (`PlanMarkModel` sin respuesta). `[PREGUNTA: aplicada la recomendada: igual que el dibujo; si molesta, el controlador expondría si hay consulta en vuelo (025)]`. (b) Con la herramienta cerrada el controlador no avanza (`Frame` no se llama): para la 018b-2, una confirmación en vuelo debe seguir sondeándose aunque se cierre la herramienta. (c) Con Terreno activo el panel muestra «sin plano», como antes (`ToolPanelState.Empty`); el plano de Terreno no tiene sesión.

## Dependencias
- Depende de: 018b-1a, 013b, 018a-2, 024, 025, render 029. Desbloquea: 018b-2.
- En serie por `ValleyView.cs` con 017a, 018a-1 y las de render que lo tocan.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
