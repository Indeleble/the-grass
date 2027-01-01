# Revisión previa: `sesion/r951-097` (historia 097)

Revisor: r955, solo lectura, 2026-12-27. Diff `main...sesion/r951-097`, punta `8f962cd04`. Sin compilar ni pasar tests: build, formato y batería rápida son los que declara la ficha.

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso de la principal (2026-12-27): leído `411ba1b74`, refactor mecánico que cierra los cuatro; «Editar» e idioma probados jugando según la sesión; rápidas en verde. Aprobada. El «Calculando…» con un solo punto va a la historia 151.

No hay ningún defecto de comportamiento: los cuatro son menores.

## Hallazgos
1. **Menor. `TrenchOverlay` recibe y guarda el `TerrainToolSetup` entero** (`src/Game/Tools/TrenchOverlay.cs:18` y `:33-38`), que lleva dentro `Selector`, `Sight`, `Plan`, `Feed` y `Panel`. CA-H097-2 pide que no conozca el selector ni `TrenchSight.SizeText`. Hoy no los usa, pero nada impide que la 089b o la 088d lean `_world.Selector` ahí. Solo necesita el suelo, `TextLook` y lo del dibujo. Arreglo: `Attach(PlanDrawingSetup drawing, TrenchViewParameters textLook)`; el suelo ya va en `PlanDrawingSetup.Ground`, y el nodo puede pasar el mismo `PlanDrawingSetup` que da a `_drawing`.
2. **Menor. `MountedTools` expone de más** (`src/Game/Valley/ValleyTools.cs:17`): devuelve el `RoadToolSetup` completo y `ValleyView.Start` solo usa `mounted.Road.Marks` (dos veces). CA-H097-1 pide devolver el `PlanMarkModel`. Arreglo: `MountedTools(RoadToolSession Session, PlanMarkModel Marks)` y ajustar los dos comentarios (`<summary>` del registro y de `Mount`).
3. **Menor. Dos comentarios quedan atrasados por el reparto**: `src/Presentation/Tools/PlanGhost.cs:129` («the plan of the tool is made with (ValleyView)») y `tests/Presentation.Tests/Hosting/PausedRoadToolFeedTests.cs:29` («Composed as ValleyView composes it»). Esa composición está ahora en `ValleyTools`. Cambiar solo el comentario del test no contradice el «sin tocar ningún test» de CA-H097-3. Con `PlanGhost.cs` son 5 archivos de producción, dentro del tope.
4. **Menor. Código movido sin ejercitar**: la ficha declara sin probar «Editar» de caminos (`RoadEditSetupOf`, movido) y el cambio de idioma (`TrenchOverlay.Retext`, movido). No hay `Game.Tests`, y el único defecto real de la rama solo se vio jugando. Al leerlos son equivalentes a los originales, pero se pueden probar con el MCP: marcar y quitar un punto o tramo con «Editar», y cambiar de idioma con la etiqueta de la zanja a la vista. «Cancelar el último encargo» no se ha movido: no hace falta.

## Comprobado
- **Encadenado de fuentes**: `networkTap` → `TerrainToolFeed` → `RoadToolFeed` → `ValleyTerrainFeed`, como en `main`. El arreglo `83d00d930` es correcto y su comentario explica el porqué. Los dos controladores comparten la misma `CaptureBuilder`.
- **Orden de `Start`**: planos, tap, controles, edición, selector, zanja, captura y fuentes en el mismo orden; el montaje también (imán, caminos, edición, sesión, terreno, guardas de diálogo). `_Ready` y `_Process` de `ValleyView`, sin cambios.
- **Por fotograma**: `FollowCursor` y `DrawPlan` hacen las mismas llamadas; la etiqueta conserva la comparación por referencia. Ninguna reserva nueva.
- **Árbol de nodos**: avisos, fantasma y etiqueta cuelgan de un `Node3D` en el origen; las posiciones son globales y la capa de la etiqueta sigue por debajo de la interfaz.
- **Cierre**: `_planMarks` se asigna ahora tras montar los nodos, no antes. Solo se notaría si un `Attach` lanzara una excepción al arrancar, y `_previewWorker` se libera igual. Descartado.
- **Tamaños**: 282, 206, 292 y 99 líneas, todas bajo 300. Llevarse también `RoadEditSetupOf` y la apertura por tecla está justificado en la ficha.
- **Commits**: el código, solo en `refactor(...)`; la ficha y las capturas, en `docs(...)`. `comprobar-deuda.ps1`: ninguna deuda abierta en los archivos de la rama.
- **Capturas**: se ven banda, fantasma, etiqueta, «Tramo sin excavar», «En cola», plano de caminos y panel.

## Pendiente que no es hallazgo
- `comprobar-historia.ps1` falla solo porque falta `## Revisión de código` en la ficha: la escribe la sesión de arreglo con el resultado de esta revisión.
- El visto bueno del usuario a las tres capturas. La historia sigue `Implementada`.
