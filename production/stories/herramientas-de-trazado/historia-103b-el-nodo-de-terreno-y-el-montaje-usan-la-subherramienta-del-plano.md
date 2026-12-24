# Historia 103b: El nodo de terreno y el montaje usan la subherramienta del plano

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Lista (tras 103 y 097; antes de 088d y 089b)
> **Capa**: Presentación
> **Tipo**: Visual (cableado; sin cambio visible para la zanja)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743: segunda parte del hallazgo M7 de la previa r745; con la 103 serían 6 archivos)

## Contexto
**Origen**: hallazgo M7 de `production/informes/revisiones/previa-r743-fichas-rejilla.md`, que también pide contar quién construye `WallOptions` y `FillOptions`. La 103 deja en `TerrainTool` la subherramienta dueña del plano; aquí el nodo y el montaje dejan de estar fijos a Excavar y a `TrenchOptions`, para que la 088d y la 089b solo añadan sus teclas al nodo y no toquen el montaje.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 7 y 18.
**Requisitos**: TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D6; ADR-0029 (aprobado), raíz de composición.
**Ensamblados**: Game · **APIs de Godot**: las de hoy

### Qué hay hoy (leído en el código, `9c472de5`)
- `TerrainToolSetup` (`TerrainToolNode.cs:29-43`) lleva `Plan` y `Trench` sueltos; el montaje se los da con `tool.Plan, tool.Trench` (`ValleyView.cs:272`, en `TerrainToolSetupOf`, que la 097 mueve a `ValleyTools.cs`).
- El nodo solo admite clics con Excavar (`DrawingTarget(ToolKind.Terrain, [SubTool.Excavate])`, `TerrainToolNode.cs:114`) y `Excavates` (`:202`) decide las teclas (`:246`), la etiqueta y el fantasma (`:317`).
- `new TerrainTool(terrainPlan, trench, …)` está en `ValleyView.cs:156`, dentro de `Start`: la 097 no lo mueve (solo mueve `:218-304`).
- Los valores de `data/` están en `BaseGameContent.DrawingTool(game.Content)` (`HeightStepM`, `MinAreaM2`, `DefaultWallMaterial` como id de texto, `DrawingToolBinding.cs:19-27`); los materiales de muro, en `TerraformingParameters.WallMaterials`, en orden ordinal de sus ids (`TerraformingDefinition.cs:14-37`), que es el índice que lleva `TerraformingPlan.WallMaterial`.

## Criterios de aceptación
- [ ] CA-H103b-1: `TerrainToolSetup` lleva el `TerrainTool` entero en vez de `Plan` y `Trench`; el nodo saca de él el plano y las opciones de la zanja.
- [ ] CA-H103b-2: el clic, el fantasma y la etiqueta dependen de `TerrainTool.CanDraw` (103), no de «es Excavar»: el `DrawingTarget` admite las subherramientas de terreno que tienen entrada en la tabla y el clic se ignora si `CanDraw` es falso (otra dueña). Las teclas de ancho y profundidad siguen valiendo solo con Excavar. Hoy solo Excavar tiene entrada, así que nada cambia en pantalla.
- [ ] CA-H103b-3: el montaje rellena `TerrainToolValues` (103) desde `data/`: `height_step_m`, `min_area_m2` y el índice de `default_wall_material` en `TerraformingParameters.WallMaterials`. Ningún valor escrito en el código. Si los materiales de muro no se alcanzan desde `src/Game` sin tocar otro archivo (hoy `ValleyView` lee de `game.Content` y de `game.Session.RoadPlanning`): parar y consultar.
- [ ] CA-H103b-4: sin cambio de comportamiento: batería rápida en verde sin tocar ningún test; nada nuevo reserva memoria por fotograma; el nodo y `ValleyTools.cs` siguen en 300 líneas o menos.
- [ ] Captura (la revisa el usuario): una zanja sin confirmar se traza y se ve como antes (banda, fantasma, etiqueta y aviso); con Muro o Rellenar el clic sigue sin hacer nada.

## Archivos
Producción: 3 (≤ 5), contados contra `9c472de5` y contra la lista de la 097.
- src/Game/Tools/TerrainToolNode.cs (`TerrainToolSetup`, el `DrawingTarget`, `Excavates`)
- src/Game/Valley/ValleyTools.cs (`TerrainToolSetupOf` pasa el `TerrainTool`; una función que arma `TerrainToolValues`)
- src/Game/Valley/ValleyView.cs (`:156`: `TerrainTool` con sus valores)
`TrenchOverlay.cs` (097) no se toca: recibe del nodo el texto y si se ve. Si `TerrainTool.cs` necesitara algo más que lo de la 103: parar y consultar.
Tests: ninguno nuevo (`tests/` no tiene `Game.Tests`); los de la 103 cubren la lógica.

## Fuera de alcance
Las teclas, las opciones y el plano del muro y del relleno (088d, 089b). El mensaje del clic ignorado (092).

## Dependencias
- Depende de: 103 y 097 (`ValleyTools.cs` existe desde la 097).
- En serie con: 094, 091 y 098 (`ValleyView.cs`), 096 y 088e2 (`TerrainToolNode.cs`), render 041 si toca `ValleyView.cs`.
- Desbloquea: 088d y 089b.

## Deuda
Pasar `tools/comprobar-deuda.ps1 -Archivos src/Game/Tools/TerrainToolNode.cs,src/Game/Valley/ValleyView.cs` al empezar. TD-534 nombra `ValleyView.cs` y no se paga aquí; TD-519 (`src/Game/Tools/`): no se añaden valores.

## Qué cambia en el hash, la huella y el soak
Nada: solo presentación.

## Evidencias
**Tipo**: Visual (cableado) · **Exigido**: tests existentes en verde antes y después, y captura.
**Fallo inicial**: N/A (cableado sin comportamiento nuevo; la lógica y su test son de la 103)
**Verde final** (lo rellena /dev-story):
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Cableado: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
