# Revisión previa: sesion/r498-caminos-064 (historia 064)

Revisor: r499-previa-r498 (Opus, solo lectura) · 2026-12-20 · diff `main...sesion/r498-caminos-064` (11 commits, `40891ab9..aabb63b1`).
Filtro sin modelo: `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` y `-Ruta src/Game/Valley`: sin hallazgos; `validar-docs.ps1`: 0 errores, 0 avisos. Sin compilar ni pasar tests (verde de la ficha: 2002 + 8858).

## Lo que está bien
- **Solo desarrollo**: `RoadScenarioRunner.cs` entero y los tres bloques de `ValleyView.cs` van bajo `#if TOOLS` (Godot.NET.Sdk solo lo define en Debug/editor; ExportDebug y ExportRelease no). Sin el argumento no se crea el nodo; el único cambio fuera de `#if` es sacar `ground` y `roadTool` a variables, sin efecto.
- **Atajo de la pausa (punto 7)**: no existe en la rama. El reloj solo se toca en `RoadScenarioRunner.cs:82` (`Clock.Pause()`), dentro del modo de escenarios: ni hash ni estado de una partida normal cambian.
- **Determinismo**: semilla comprobada contra la del archivo (sale 2), cámara reescrita cada fotograma con la `CameraProjection` del juego, esperas por fotogramas, sin reloj del sistema salvo el nombre por defecto de la carpeta. La ficha da dos ejecuciones idénticas byte a byte.
- **TDD**: cada `test(...)` va antes de su `feat(...)` y el Fallo inicial anota aserciones. 5 archivos de producción. Clases en el umbral (303 y 293 líneas), métodos ≤ 30. Los valores (tolerancia, fotogramas, cámaras) están en `tests/visual/escenarios.jsonc`, como pide CA-H064-2.
- **Ángulos**: comprobados, son interiores exactos (30, 60, 90, 120, 150; agudo 15 < `junction_min_angle_deg` 30).

## Hallazgos

1. **Medio — una excepción a mitad de ejecución da un falso OK, o deja el juego colgado.** `RoadScenarioRunner.cs:97-100`. `Play` es un iterador: si `Record` lanza (referencia PNG corrupta, `Image.LoadFromFile` en `:252` devuelve null y `Convert` da NRE; `esperado/x.json` con `"pieces": "0"` → `FormatException`; error de E/S al escribir), Godot registra la excepción del `_Process` y sigue; el siguiente `MoveNext()` devuelve false y `Finish()` escribe «OK» y sale 0 si lo ya jugado coincidía. Los escenarios restantes no se juegan y nada lo dice. Si es `Finish` quien lanza, no hay `Quit` y `captura-caminos.ps1` (`Start-Process -Wait`) espera para siempre. **Arreglo**: capturar en `_Process` y salir con 2; además, en `Finish`, salir con 1 o 2 si los escenarios registrados no son todos los del conjunto. Test: no se puede sin Godot; basta una función pura «veredicto final» (registrados, total, difiere) con test, o ejecutarlo con un `esperado/` roto y anotar la salida en la ficha.

2. **Medio — agotar `max_wait_frames` no se marca.** `RoadScenarioRunner.cs:138`. Si la vista previa o el corte siguen trabajando al llegar al tope, se registra lo que haya y el escenario puede salir OK. Hoy pasa en los 15 (en pausa la vista previa no contesta); cuando la 018b-1b la haga contestar, una vista previa lenta o colgada seguirá dando verde con partes `Unknown` en todo escenario cuyo `esperado/` no nombre `parts`. **Arreglo**: volcar `timed_out` en el JSON (`PlanStateDump`) y en el resumen, y que `esperado/` pueda afirmarlo (`"timed_out": false`); mientras la clase no conteste en pausa, el resumen lo dice en una línea propia.

3. **Medio — 13 de 15 escenarios no comprueban nada y el resumen dice «OK».** `RoadScenarioRunner.cs:271-274`. Sin referencias (CA-H064-6) y con `esperado/` solo en `discard` y `too_short`, `bend_*`, `crossing*`, `end_on_node`, `parallel_close`, `long_road`, `near_river` y `undo` salen en «OK, no reference yet» y la cabecera dice «OK» con salida 0. La ficha lo explica (honesto en la ficha), pero el resumen, que es lo único que leerá la principal, no; y CA-H064-3 está marcado `[x]` cuando clase y motivos no se afirman en ningún escenario. **Arreglo**: el grupo se llama «sin comprobar (n): …» y la cabecera «OK (n sin comprobar)»; añadir en `esperado/` lo que ya es seguro sin la vista previa (p. ej. `pieces` y `cut_failed` de `undo`, `crossing`, `bend_090` si el corte contesta en pausa: comprobarlo en la ejecución real); CA-H064-3 a `[ ]` con «clase y motivos pendientes de 018b-1b».

4. **Menor — `ImageDifference` compara imágenes de distinto tamaño con el mismo número de bytes.** `ImageDifference.cs:22`. 1280×720 frente a 720×1280 (o cualquier par con el mismo área) se compara píxel a píxel como si cuadrara. **Arreglo**: en `ImageVerdict` comprobar `GetWidth/GetHeight` de captura y referencia y dar 100 % si difieren, o pasar las dimensiones a `PercentDiffering` con test.

5. **Menor — `tools/captura-caminos.ps1 -Escenario` no hace nada.** El script (main, línea 64) pasa `--road-scenario=<id>` y el ejecutor no lo lee: juega los 15. Además el script dice (línea 10) que sale 1 «si falta referencia» y el ejecutor sale 0 (README de la rama, CA-H064-6). **Arreglo en la rama**: que el ejecutor filtre por `--road-scenario=<id>` (salida 2 si el id no existe). **Para la principal**: corregir el comentario de la línea 10 del script.

6. **Menor — README desfasado.** `tests/visual/README.md`: «una línea por escenario» ya no es cierto tras `b2508a0b` (agrupa), y dice que `captura-caminos.ps1` está pendiente cuando ya está en main.

7. **Menor — CA-H064-2 marcado `[x]` con la ladera sin confirmar.** `escenarios.jsonc:100-114`: el propio archivo dice que (3200,800) se eligió sin mirar el mapa y la ficha que «está por confirmar». Hasta verlo en la captura el caso «cruce en ladera» no está cubierto. **Arreglo**: confirmar con la captura de la ejecución real (la sesión ya la tiene) o dejar el criterio `[ ]` con el pendiente. Nota: `bend_030` cae justo en el límite (30 = `junction_min_angle_deg`); conviene decir en el archivo que es el caso frontera y qué se espera.

## Para la principal
- Comentario de la línea 10 de `tools/captura-caminos.ps1` (hallazgo 5).
- Los hallazgos 2 y 3 cambian de forma cuando conteste la vista previa en pausa (018b-1b): dejar anotado allí que hay que llenar `esperado/` con clases y motivos.

Veredicto: CON DEFECTOS
Hallazgos abiertos: 7
