# Historia 018b-1b: La sesión de la herramienta en el valle (consulta en vivo)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (018b-1a Hecha; 2026-12-20 ampliada con CA-H018b1-6 por el diagnóstico de `caminosmal3`; reclamar `src/Content/BaseGameContent.cs`)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 3 y 4 · **ADR**: ADR-0011, ADR-0016 D7 (aprobados)
> **Origen**: segunda mitad de la 018b-1 (recuento real, 2026-12-19, sesión r342). Los criterios CA-H018b-1, CA-H018b1-2 a CA-H018b1-5 de la ficha 018b-1 son los de esta historia.

## Criterios de aceptación
- [ ] CA-H018b-1: cada cambio del plano pide una consulta a `RoadPlanController` (025) y su resultado llega al dibujo (`RoadToolNode.ShowResult`, 018a-2) y al resumen (017b, ya convertido en la 018b-1a).
- [ ] CA-H018b1-2: con la herramienta cerrada, la región declarada queda vacía y el valle sigue dibujando sin errores.
- [ ] CA-H018b1-3: cada fotograma recoge la consulta sin reservar memoria por fotograma.
- [ ] CA-H018b1-4: captura revisada por el usuario: un plano trazado en la partida real con su clase y su coste, y otro con una parte no construible, y las 4 capturas con datos del panel que dejó pendientes la 017b.
- [ ] CA-H018b1-6 (diagnóstico de `caminosmal3`, 2026-12-20; `production/informes/diagnosticos/diagnostico-caminosmal3-2026-12-20.md`): la sesión entrega al panel, cada fotograma en que cambia la versión del plano, un `ToolPanelState` con `HasPlan = ToolPlan.HasContent`, `CanUndo` y `CanRedo`, y conecta `UndoPressed`, `RedoPressed` y `DiscardConfirmed` con `ToolPlan.Undo`, `Redo` y `TryDiscard(true)`; hoy `ToolPanel.SetPlanState` no se llama en ningún sitio y esos eventos no tienen suscriptor. Test en la parte sin Godot de Presentation. Con CA-H018b1-1 (el resultado de la consulta llega al dibujo), cierra que todo salga «Desconocida» y que el panel diga «No hay nada que deshacer» con un plano en pantalla.
- [ ] CA-H018b1-5: la réplica de región recibe la publicación con la `FullSnapshot` antes de abrir la herramienta; con la réplica creada después de la instantánea, `Build` no falla con «have not arrived» (test con un doble de `ISimulationView` que entrega la `FullSnapshot` en la primera publicación).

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

## Dependencias
- Depende de: 018b-1a, 013b, 018a-2, 024, 025, render 029. Desbloquea: 018b-2.
- En serie por `ValleyView.cs` con 017a, 018a-1 y las de render que lo tocan.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
