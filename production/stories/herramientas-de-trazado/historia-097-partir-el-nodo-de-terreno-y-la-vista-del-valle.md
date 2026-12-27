# Historia 097: Partir `TerrainToolNode.cs` y `ValleyView.cs`

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Visual (refactor puro)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r951, implementada)

## Contexto
**Origen**: previa r740 de la 088c, menor 1. Medido en `61e283c5`: `TerrainToolNode.cs` tiene 359 líneas y `ValleyView.cs` 333; el umbral orientativo es 300, y la 089b y la 088d añaden al nodo. Con r747 integrada (`f39cc591`) miden 311 y 338: siguen sobre el umbral los dos. El rayo bajo el cursor ya está en `src/Game/Tools/CursorGround.cs`, que usan los dos nodos.
**Qué hace**: mueve responsabilidades a dos archivos nuevos. Sin cambiar comportamiento, orden de montaje ni textos.
**ADR**: ADR-0029 (aprobado), raíz de composición · **Ensamblado**: Game · **APIs de Godot**: las de hoy (`Label`, `CanvasLayer`, `Label3D`, `Node3D`)

## Criterios de aceptación
- [x] CA-H097-1: el montaje de las herramientas (`CaptureBuilderOf`, `RoadToolFeedOf`, `ToolSelectorOf`, `TrenchOptionsOf`, `TerrainToolFeedOf`, `TerrainToolSetupOf`, `RoadMagnetSetupOf`, `RoadToolSetupOf` y `PlanViewOf`; el bloque que va de `CaptureBuilderOf` a `RoadToolSetupOf`, `ValleyView.cs:220-309`) pasa a `ValleyTools.cs`, que recibe lo que hoy leen de la instancia y devuelve el `PlanMarkModel` que `_ExitTree` cierra. `ValleyView.cs` queda en 300 líneas o menos.
- [x] CA-H097-2: lo que el nodo de terreno pone en pantalla aparte del plano (etiqueta junto al cursor, avisos y fantasma) pasa a un nodo `TrenchOverlay`, hijo suyo. `TrenchOverlay` recibe del nodo el texto de la etiqueta y si debe verse (como los avisos y el fantasma que ha de dibujar); no conoce la subherramienta, el selector ni `TrenchSight.SizeText`, para que la 089b y la 088d cambien la etiqueta sin tocarlo. El nodo conserva entrada, teclas, panel y dibujo del plano, y queda en 300 líneas o menos. `ValleyTools.cs` y `TrenchOverlay.cs`, también.
- [x] CA-H097-3: sin cambio de comportamiento: batería rápida en verde sin tocar ningún test; `ValleyView._Ready`, `_Process` y `Start` mantienen el orden de creación de nodos, montaje y llamadas por fotograma; nada nuevo reserva memoria por fotograma.
- [x] CA-H097-4: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.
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
**Verde final** (r951, 2026-12-27): `dotnet build` 0 avisos y 0 errores; `dotnet format --verify-no-changes` sin cambios; `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1 --blame-hang-timeout 30m`: Presentation 2986 correctas, Simulation 10725 correctas y 1 omitida. Sin lentas: no cambia `data/` ni nada que entre en ellas. Ningún test tocado.

**Líneas** (recuento al empezar: `ValleyView.cs` 431, `TerrainToolNode.cs` 341): quedan 282 y 292; `ValleyTools.cs` 206 y `TrenchOverlay.cs` 99. Los `using` que dejó sin uso el reparto, quitados después (build y formato limpios).

**Jugado con el MCP** (capturas en `production/informes/evidencias/herramientas-de-trazado-097/`): zanja sin confirmar con banda, fantasma, etiqueta y coste; ancho y profundidad con las teclas; deshacer, rehacer y Enter; marca «En cola»; aviso de «tramo sin excavar»; descartar con su diálogo; plano de caminos y panel. La zanja y el plano de caminos se compararon con los mismos pasos sobre los dos nodos originales (`5ef472044`): se ven igual.

**Defecto visto al jugar y arreglado en la rama**: el primer commit hacía que la herramienta de caminos leyera las publicaciones del `networkTap` y no de `TerrainToolFeed`, y la de terreno se quedaba en «Calculando…». Ni la compilación ni las pruebas lo detectan (no hay `Game.Tests`).

**Jugado tras la revisión** (2026-12-27): camino confirmado y construido; «Editar» elige el camino y luego el tramo, Supr lo marca (1 tramo, 60 m) y «Deshacer» quita la marca. Cambio de idioma a inglés y vuelta con la etiqueta de la zanja a la vista: cambian selector, panel y reloj; la etiqueta, que solo lleva cifras, se sigue viendo igual. No hay pantalla de idioma: se usó una tecla temporal que no está en ningún commit.

**No ejercitado**: cancelar el último encargo (no se ha movido) y el cambio de idioma con un aviso de la zanja a la vista.

**Decisiones propias**:
- `ValleyTools` es una clase que se construye (planos, selector y fuentes) y luego monta (`Mount`, con los tres nodos): el orden de `Start` no cambia. También se lleva `RoadEditSetupOf` y la apertura por tecla, que la ficha no nombraba; sin ellas `ValleyView.cs` no bajaba de 300.
- `TrenchOverlay` se añade donde iba el fantasma; los avisos y la etiqueta cuelgan de él.

## Revisión de código
**Revisión independiente** r955 (2026-12-27, `production/informes/revisiones/previa-r951-097.md`, punta `8f962cd04`): CON DEFECTOS, 4 hallazgos menores, ninguno de comportamiento. Arreglados en `411ba1b74`, pendientes del repaso del revisor:
1. `TrenchOverlay` recibe `PlanDrawingSetup` y `TrenchViewParameters`, no el `TerrainToolSetup`.
2. `MountedTools` devuelve el `PlanMarkModel`.
3. Los dos comentarios nombran `ValleyTools`.
4. «Editar» de caminos y el cambio de idioma, jugados (ver «Evidencias»).

Tras el arreglo: build sin avisos, `dotnet format --verify-no-changes` sin cambios y batería rápida en verde (Presentation 2986; Simulation 10725 y 1 omitida).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

**Captura aceptada por el usuario el 2026-12-27** (`tramo-sin-excavar-y-en-cola`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
