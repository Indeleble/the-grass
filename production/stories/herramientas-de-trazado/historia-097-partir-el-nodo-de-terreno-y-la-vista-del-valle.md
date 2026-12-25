# Historia 097: Partir `TerrainToolNode.cs` y `ValleyView.cs`

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (antes de la 089b y la 088d; 4 archivos de producción, recontados contra `main` `f39cc591` con r747 ya integrada, r769 2026-12-25). En serie con 096 y 088e2 (`TerrainToolNode.cs`) y con render 023b-2, 023c y 041 (`ValleyView.cs`)
> **Capa**: Presentación
> **Tipo**: Visual (refactor puro)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25 (r769, recuento contra `f39cc591`)

## Contexto
**Origen**: previa r740 de la 088c, menor 1. Medido en `61e283c5`: `TerrainToolNode.cs` tiene 359 líneas y `ValleyView.cs` 333; el umbral orientativo es 300, y la 089b y la 088d añaden al nodo. Con r747 integrada (`f39cc591`) miden 311 y 338: siguen sobre el umbral los dos. El rayo bajo el cursor ya está en `src/Game/Tools/CursorGround.cs`, que usan los dos nodos.
**Qué hace**: mueve responsabilidades a dos archivos nuevos. Sin cambiar comportamiento, orden de montaje ni textos.
**ADR**: ADR-0029 (aprobado), raíz de composición · **Ensamblado**: Game · **APIs de Godot**: las de hoy (`Label`, `CanvasLayer`, `Label3D`, `Node3D`)

## Criterios de aceptación
- [ ] CA-H097-1: el montaje de las herramientas (`CaptureBuilderOf`, `RoadToolFeedOf`, `ToolSelectorOf`, `TrenchOptionsOf`, `TerrainToolFeedOf`, `TerrainToolSetupOf`, `RoadMagnetSetupOf`, `RoadToolSetupOf` y `PlanViewOf`; el bloque que va de `CaptureBuilderOf` a `RoadToolSetupOf`, `ValleyView.cs:220-309`) pasa a `ValleyTools.cs`, que recibe lo que hoy leen de la instancia y devuelve el `PlanMarkModel` que `_ExitTree` cierra. `ValleyView.cs` queda en 300 líneas o menos.
- [ ] CA-H097-2: lo que el nodo de terreno pone en pantalla aparte del plano (etiqueta junto al cursor, avisos y fantasma) pasa a un nodo `TrenchOverlay`, hijo suyo. `TrenchOverlay` recibe del nodo el texto de la etiqueta y si debe verse (como los avisos y el fantasma que ha de dibujar); no conoce la subherramienta, el selector ni `TrenchSight.SizeText`, para que la 089b y la 088d cambien la etiqueta sin tocarlo. El nodo conserva entrada, teclas, panel y dibujo del plano, y queda en 300 líneas o menos. `ValleyTools.cs` y `TrenchOverlay.cs`, también.
- [ ] CA-H097-3: sin cambio de comportamiento: batería rápida en verde sin tocar ningún test; `ValleyView._Ready`, `_Process` y `Start` mantienen el orden de creación de nodos, montaje y llamadas por fotograma; nada nuevo reserva memoria por fotograma.
- [ ] CA-H097-4: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.
- [ ] Captura (la revisa el usuario): con la zanja sin confirmar, se ven como antes la banda, el fantasma, la etiqueta junto al cursor y el aviso de «tramo sin excavar»; con un plano de caminos, su dibujo y el panel.

## Archivos
Producción: 4 (≤ 5).
- src/Game/Valley/ValleyView.cs
- src/Game/Valley/ValleyTools.cs (nuevo)
- src/Game/Tools/TerrainToolNode.cs
- src/Game/Tools/TrenchOverlay.cs (nuevo)
Tests: ninguno nuevo (`tests/` no tiene `Game.Tests`).

## Fuera de alcance
Los dos envoltorios `GroundUnder` sobre `CursorGround.Under` (`TerrainToolNode.cs:299`, `RoadToolNode.cs:253`), que se quedan; la duplicación entre el nodo y `RoadToolSession` (`PanelPlanState` a `ToolPanelState`): quitarla toca más archivos y los dos quedan bajo el umbral sin ella. Cualquier cambio de comportamiento.

## Dependencias
Depende de: 088c (integrada). En serie con cualquier historia que toque estos dos archivos (096, 088e2, 089b, 088d; render 023b-2, 023c y 041 en `ValleyView.cs`). Si va después de alguna, se recuentan las líneas al empezar.

## Deuda
`comprobar-deuda.ps1` al empezar. TD-534 nombra `ValleyView.cs` (faldón del mapa: `BuildSkirt` se queda en ese archivo) y no se paga aquí (tiene la render 041). TD-519 la pagó la 107.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Visual (refactor) · **Exigido**: tests existentes en verde antes y después, y captura.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
