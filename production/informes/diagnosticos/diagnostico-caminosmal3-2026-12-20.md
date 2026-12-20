# Diagnóstico: defectos del trazado de caminos en `caminosmal3.png` (2026-12-20)

Sesión r487-diagnostico-caminos · solo lectura de código, sin compilar ni pasar tests · `main` en `33a217d8`.
Imágenes: `caminosmal3.png` (2026-12-20 17:39) y `Downloads\caminomal2.png` (2026-12-19 21:25).

## Causa raíz: la captura no ejecuta el código de `main`

Godot ejecuta los ensamblados de `C:\GameDev\The Grass\src\Game\.godot\mono\temp\bin\Debug\`:
`TheGrass.Game.dll`, `TheGrass.Presentation.dll` y `TheGrass.Simulation.dll`, todos del **2026-12-19 11:13**,
un minuto después de integrar la 018a-1 (`a44928ea`, 11:12:36). Son anteriores a la 018a-2, a la 039 (`614f5f28`,
2026-12-20 10:57), a la 040 (`45a3979f`, 14:18) y a la 059. Godot solo recompila C# al pulsar Play en el editor o
con un build explícito; lanzarlo con `--path` reutiliza la última DLL.

Lo que se ve encaja **exactamente** con la `PlanDrawing` de la 018a-1 (`git show a44928ea:src/Game/Tools/PlanDrawing.cs`),
y no con la actual:
- Color `StripColour = (0.85, 0.8, 0.55, 0.85)`, el amarillo pálido de las dos capturas (`:20` de aquella versión). La
  versión actual no tiene ese color: `UnknownColour` es gris `(0.8, 0.8, 0.8)` con trama de puntos (`PlanDrawing.cs:37,58`).
- Un `TriangleStrip` por trazo sobre los puntos crudos del `ToolPlan`, con el lado calculado como la media de los vecinos
  (`SideOf`); no pasa por `RoadPlanAssembler`, ni por `StraightStroke.Round`, ni por las piezas.
- Ni bordes, ni etiquetas `Label3D` (la 018a-1 no tenía), ni tramas.

**Conclusión:** los defectos 1, 2, 3, 5 y 6 son del dibujo de la 018a-1, ya sustituido en `main`. La captura no sirve
para juzgar la 039 ni la 040. La 040 sigue con **CA-H040-5 y CA-H040-6 abiertos**: nadie ha visto todavía las piezas en
pantalla. **No verificado** que el `main` recompilado los cumpla.

## Defecto por defecto

| # | Causa probable (archivo:línea) | Tipo | En `main` recompilado |
|---|---|---|---|
| 1 Quiebros en esquina viva | DLL antigua: la franja de la 018a-1 une los puntos tal como se clicaron. En `main`: `RoadPlanAssembler.cs:49` → `StraightStroke.Round` (`StraightStroke.cs:46-59`) y `PlanMarkModel.cs:249` cortan las piezas sobre los trazos redondeados. | Build obsoleto | Debería redondear los quiebros abiertos con R = 3 m (`types.jsonc:12`; ancho 1,5 m). Los agudos (`TooSharp`, `StraightStroke.cs:74-76`) se quedan en punta **a propósito** y el evaluador los rechaza; sin consulta (defecto 7) no salen en rojo. Comprobar con CA-H040-5/6. No verificado. |
| 2 El ancho se pierde en los quiebros (punta fuera, cuña dentro) | 018a-1 `SideOf`: la normal es la media de los vecinos, sin inglete ni pieza de curva, y el ancho real se estrecha en el vértice. | Build obsoleto | En `main`, cada quiebro que gira es una pieza `Bend` de `JunctionBuilder` (`RoadPlanPieces.cs:277-336`) y las franjas se cortan en ella. No verificado. |
| 3 Cruces superpuestos, sin unión | 018a-1: cada trazo es una franja independiente. | Build obsoleto | `RoadPlanTopology.cs:141,264` (`PlanCrossings`) pone un nodo en cada cruce entre trazos, y `PiecePartition.AddJunction` dibuja la plataforma (`RoadPlanPieces.cs:217-235`). Es lo que pide CA-H040-5. Las uniones con lo **construido** son de la 046 (falta de función). No verificado. |
| 5 Muescas o dientes entre piezas | 018a-1: `TriangleStrip` con normales promediadas. En un quiebro cerrado, la normal de la muestra siguiente se cruza (cinta retorcida); la parte doble se ve más oscura y la retorcida deja una muesca. | Build obsoleto | En `main` la partición comparte vértices y la triangulación por orejas no solapa (CA-H040-2/3, en verde). No verificado en pantalla. |
| 6 Rombo suelto | Probablemente un trazo de 2 puntos muy cercanos (doble clic o el trazo en curso, `PlanMarkModel.cs:127`): una franja de una sola muestra, que en perspectiva se ve como rombo. | Build obsoleto (probable) | En `main` sería una pieza de franja corta con borde, y la regla de separación de nodos la rechazaría si hubiera consulta. No verificado. |
| 7 Todo del mismo color, sin clase, trama ni motivo | (a) La DLL antigua no tiene clases. (b) **Y en `main` también fallaría:** nadie crea `RoadPlanController` en el juego (solo existe en tests; `ValleyView.cs:112-135` monta `PlanMarkModel` sin controlador), y nadie llama a `RoadToolNode.ShowResult` salvo `ShowSample` (`RoadToolNode.cs:72,108`). Así `_result` siempre es null → `CurrentEvaluation()` null (`PlanMarkModel.cs:132`) → `MarkOf` devuelve `Unknown` con «Calculando…» (`:154-157`), y cada pieza sale `Unknown` (`:182-185`). | **Falta de función**: 018b-1b (`CA-H018b-1`), hoy «Bloqueada» aunque su dependencia 018b-1a está Hecha. No es un fallo de 018a-2 ni de 040: sus CA se cumplen dado un `PreviewResult`. | Gris punteado con «Calculando…» en cada parte, para siempre. |
| 8 Panel con «No hay nada que deshacer / plano que descartar» y, a la vez, «Plano pendiente» | `ToolPanel.SetPlanState` (`ToolPanel.cs:148`) **no se llama en ningún sitio**: el panel se queda en `ToolPanelState.Empty` (`:20,88`) y desactiva Deshacer, Rehacer y Descartar (`:211-213`). «Plano pendiente» lee directamente `ToolPlan.HasContent` (`ToolSelector.cs:76`, `ToolSelectorBar.cs:82`). Además, `UndoPressed`, `RedoPressed`, `DiscardConfirmed` y `ConfirmPressed` no tienen suscriptor: aunque se activaran, no harían nada. | **Falta de función y hueco de planificación.** El resumen y Confirmar son de 018b-1b y 018b-2. **Ninguna historia** dice que el panel lea `ToolPlan.CanUndo/CanRedo/HasContent` (`ToolPlan.cs:41-45`) ni que conecte deshacer, rehacer y descartar con `ToolPlan.Undo/Redo/TryDiscard` (`:82-100`). La 018b-2 (CA-H018b-7) ya lo nota: «"Descartar" sigue desactivado». | Igual que en la captura. |
| 9 Codos suaves donde cambia la cota | La franja apoya sus vértices en el relieve cada `stepM` = lado de celda (018a-1 `Sample`; en `main` `maxEdgeMm`, `PlanDrawing.cs:79,148`). Una recta en planta sobre una ladera que cambia de pendiente se ve quebrada en perspectiva. | Comportamiento esperado (seguir el relieve, 018a-1/040). No es un fallo. | Igual. Para confirmarlo, ver el mismo trazo con la cámara cenital. No verificado. |

**¿Tienen 7 y 8 la misma causa?** Sí, en el fondo: la sesión de la herramienta (`RoadToolSession`, 018b-1b) no está
montada en el valle, así que ni el resultado de la consulta llega al dibujo (7) ni el estado del plano llega al panel
(8). La clase sale «Desconocida» porque `_result` nunca deja de ser null (`PlanMarkModel.cs:69-73`, `:132-133`, `:154-156`).
El 8 tiene además una parte sin historia: deshacer, rehacer y descartar.

## Correcciones propuestas (agrupadas, ≤ 5 archivos de producción)

**0 (inmediato, 0 archivos, antes de juzgar nada):** recompilar en `C:\GameDev\The Grass`, con `dotnet build` del
proyecto Game o Build/Play en el editor, y repetir la captura de CA-H040-6 (zigzag de 30° a 150° y dos trazos que se
cruzan, cerca y lejos). Es la única forma de saber si 1, 2, 3, 5 y 6 siguen en `main`. Si siguen, se abre una historia
de arreglo de la 040 con la captura nueva como fallo inicial.

**A (la más urgente; 7 y 8): desbloquear y ampliar la 018b-1b.** Su disparador se ha cumplido (018b-1a Hecha), así que
debe pasar a `Lista`. Propuesta de criterio nuevo, CA-H018b1-6: «`RoadToolSession` entrega al panel cada fotograma en
que cambia la versión del plano un `ToolPanelState` con `HasPlan = ToolPlan.HasContent`, `CanUndo` y `CanRedo`, y conecta
`UndoPressed`/`RedoPressed`/`DiscardConfirmed` con `ToolPlan.Undo/Redo/TryDiscard(true)`; test en Presentation sobre la
parte sin Godot». Archivos: siguen los 4 de su ficha (`RoadToolSession.cs`, nuevo; `ValleyView.cs`; `RoadToolFeed.cs`,
nuevo; `BaseGameContent.cs`). Lo nuevo cabe en `RoadToolSession.cs`. **Total: 4.**
`[PREGUNTA: aplicada la recomendada: deshacer, rehacer y descartar van en la 018b-1b, que ya une controlador, nodo y panel, y no en una historia aparte]`
Alternativa, si la principal prefiere no ampliarla: una historia propia, «El panel actúa sobre el plano», con
`RoadToolSession.cs` (o `ValleyView.cs` si la 018b-1b no está integrada) y un traductor sin Godot
`ToolPanelStateOf(ToolPlan, PreviewResult?)` en Presentation: 2 archivos.

**B (1, 2, 3, 5 y 6): solo si la captura del paso 0 los reproduce.** Sin la captura no se puede acotar: los candidatos
son `RoadPlanPieces.cs`, `PlanMarkModel.cs` (el corte falla → `Failure` y ninguna pieza: el plano no se dibujaría,
`PlanMarkModel.cs:231-245`) y `PlanDrawing.cs`. Hay que mirar en la salida de Godot si aparece «The plan could not be cut
into pieces» (`RoadToolNode.cs:99`).

**Sin historia nueva:** 4 (imán, 042-046), 9 (esperado) y la clase roja de los quiebros agudos, que llega con A.

## Para la principal
- **Proceso (propuesta para `tools/`, solo la principal):** las capturas del usuario o del MCP deben partir de una DLL
  igual a `HEAD`. Por ejemplo, un `tools/comprobar-build-godot.ps1` que compare la fecha de
  `src/Game/.godot/mono/temp/bin/Debug/TheGrass.Game.dll` con la del último commit que toca `src/` y avise; o que el
  lanzador de Godot compile antes.
- Capturas aceptadas desde el 2026-12-19 11:13 en `C:\GameDev\The Grass` (y no en un worktree): comprobar con qué DLL
  se tomaron. Las de 017b, 027b y 028b-2 (`3a77f75b`) pueden ser de una build anterior a su código. No verificado.
- 018b-1b: pasar de «Bloqueada» a «Lista» (disparador cumplido) y añadir CA-H018b1-6 (opción A).
