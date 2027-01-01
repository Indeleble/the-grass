# Revisión previa de `sesion/r940-150` (herramientas 150: las teclas C y T abren las herramientas)

Fecha: 2026-12-27 · Sesión: r941-previa-r940 (solo lectura) · Alcance: `git diff main...sesion/r940-150`, `8a5968545`..`ba8a4d572`

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Repaso corto de la principal (vía corta, 2026-12-27): `bec3293bd` comparte `Unconditioned` y cierra el hallazgo y la deuda; 115 tests de lo tocado según la sesión. Aprobada.

El comportamiento es correcto y cumple los cuatro criterios. Queda un menor de limpieza, que es también la deuda pendiente. Cabe en la vía corta.

## Filtro sin modelo
- `comprobar-historia.ps1 -Rama`: 1 historia, sin problemas. `comprobar-deuda.ps1 -Rama`: nada abierto. `comprobar-premisas.ps1 -Ruta src/Presentation/Tools`: sin hallazgos.
- `git merge-tree` con `main` (`1795dddf2`): sin conflictos.
- No se ha compilado, probado ni jugado (lo pide el encargo): el fallo inicial, el verde final y la partida son los que anota la ficha.

## Hallazgos

### m1 · menor · `ToolSelector` se declara `IActionConditions` y contesta que sí a todo · ABIERTO
- **Dónde.** `src/Presentation/Tools/ToolSelector.cs:30` y `:179` (`IsMet(string action) => true`); se pasa a sí mismo en `OpenByKey`.
- **Qué pasa.** `IActionConditions` responde «¿puede actuar ahora esta acción?», y el selector sí conoce condiciones reales: `HasSubTool` es la de «elegir subherramienta n» (regla 2). Quien conecte esas teclas podrá pasar el selector como condiciones: compila, y una subherramienta que no existe se queda la tecla en vez de dejarla al nivel inferior. Es lo que prueba `AnActionOfAMissingSubTool_PassesItsInputToTheLevelBelow`, que hoy necesita su propio `SubToolCondition`. Ahora mismo no falla nada en el juego.
- **Además** es otra copia de «siempre se cumple»: ya está en `RoadMagnetCursor.cs:260` (misma carpeta), `CameraActions.cs:129`, `CameraNode.cs:232`, `RoadEditNode.cs:231` y `TerrainToolNode.cs:310`.
- **Arreglo.** Sacar `Unconditioned` de `RoadMagnetCursor` a `src/Presentation/Input/Unconditioned.cs`, usarlo en los dos sitios y quitar la interfaz de `ToolSelector`. Son 3 archivos, sin cambio de comportamiento: commit `refactor(...)`, y bastan los tests de `ToolSelector*`, `RoadMagnet*`. Las cuatro copias de `src/Game` no están en archivos de esta rama y no se exigen aquí.

## Comprobado y sin hallazgo
- **CA-1.** La tecla llama al mismo `Select` que el botón (`ToolSelectorBar.cs:33-34`). Con la herramienta abierta sigue abierta: la especificación no describe un conmutador. Al cambiar de herramienta se suelta la selección y el plano se conserva (regla 7).
- **CA-2.** La tecla sale de `controls.jsonc` por `ActionResolver`, con el perfil activo; todos los perfiles incluyen `global`. En el código solo están los ids de acción. Ctrl+C no abre nada, y hay test.
- **CA-3.** Se consulta `TextFieldHasFocus` y `dialogGuard.Blocks`, como hacen los demás nodos. El único `IModalDialog` es `ToolPanel`. En `src/` no hay ningún campo de texto, así que es cierto que esa mitad no se puede probar jugando.
- **Orden de los avisos.** Si Esc cierra el diálogo en la misma pulsación, después se resuelve como `back`, que `OpenByKey` ignora: no abre ninguna herramienta.
- **Repetición y vida.** El adaptador descarta el eco de la tecla mantenida. `Start` corre una vez y el adaptador es hijo del valle: no darse de baja es seguro, como dice el comentario.
- **TDD.** `8a5968545` (tests y firma sin comportamiento) va antes de `d35148205`; el fallo inicial es de aserción.
- **Arquitectura.** La decisión está en `Presentation`; `ValleyView` solo conecta. 2 archivos de producción. Sin cambios en `data/` ni en la simulación: lentas, hash y soak no aplican.

## Descartado, con motivo
- **Una tecla reasignada podría abrir y actuar a la vez** (`tool_terrain` en AvPág: abre Excavar y, en la misma pulsación, ajusta la profundidad, porque `TerrainToolNode` escucha después). Exige cambiar los datos a una tecla que ya usa la herramienta, y hoy no hay pantalla de reasignación. Conviene tenerlo en cuenta cuando se haga.

## Para la principal
- Fila 150 de `production/epics/herramientas-de-trazado.md:254`: sigue `Lista`; pasarla a `Implementada` al integrar.
- El worktree de r940 tiene sin seguimiento los `.uid`, un `.svg.import` y `src/Game/.gitignore` que dejan Godot y el MCP. No están en los commits; hay que limpiarlos antes de integrar.
