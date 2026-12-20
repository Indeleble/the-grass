# Revisión previa: sesion/r498-caminos-064 (historia 064)

Revisor: r499-previa-r498 (Opus, solo lectura) · 2026-12-20 · diff `main...sesion/r498-caminos-064` (11 commits, `40891ab9..aabb63b1`).
Filtro sin modelo: `comprobar-premisas.ps1 -Ruta src/Presentation/Tools` y `-Ruta src/Game/Valley`: sin hallazgos; `validar-docs.ps1`: 0 errores, 0 avisos. Sin compilar ni pasar tests (verde de la ficha: 2002 + 8858).

**Repaso 1** (2026-12-20): solo lo cambiado tras la revisión, `aabb63b1..eb2dbccf` (13 commits, sin contar la fusión de `main`). Filtro de nuevo: premisas sin hallazgos en las dos rutas; `validar-docs.ps1`: 1074 archivos, 0 errores, 0 avisos. Sin compilar (verde de la ficha: Simulation 8858, Presentation 2022). Cada `test(...)` va antes de su `fix`/`feat` y el Fallo inicial anota aserciones; el renombrado `Text`→`Detail` va en `refactor` aparte.

**Repaso 2** (2026-12-20): solo `3b885387` (test) y `fa65a962` (fix), hallazgo 8. Sin compilar (verde de la ficha: Presentation 2025, Simulation 8858). Test antes que el arreglo.

## Lo que está bien
- **Solo desarrollo**: `RoadScenarioRunner.cs` entero y los tres bloques de `ValleyView.cs` van bajo `#if TOOLS` (Godot.NET.Sdk solo lo define en Debug/editor; ExportDebug y ExportRelease no). Sin el argumento no se crea el nodo; el único cambio fuera de `#if` es sacar `ground` y `roadTool` a variables, sin efecto.
- **Atajo de la pausa (punto 7)**: no existe en la rama. El reloj solo se toca en `RoadScenarioRunner.cs:82` (`Clock.Pause()`), dentro del modo de escenarios: ni hash ni estado de una partida normal cambian.
- **Determinismo**: semilla comprobada contra la del archivo (sale 2), cámara reescrita cada fotograma con la `CameraProjection` del juego, esperas por fotogramas, sin reloj del sistema salvo el nombre por defecto de la carpeta. La ficha da dos ejecuciones idénticas byte a byte.
- **TDD**: cada `test(...)` va antes de su `feat(...)` y el Fallo inicial anota aserciones. 5 archivos de producción. Clases en el umbral (303 y 293 líneas), métodos ≤ 30. Los valores (tolerancia, fotogramas, cámaras) están en `tests/visual/escenarios.jsonc`, como pide CA-H064-2.
- **Ángulos**: comprobados, son interiores exactos (30, 60, 90, 120, 150; agudo 15 < `junction_min_angle_deg` 30).
- **Repaso, veredicto y salida**: `RoadScenarioReport` (`RoadScenarioSet.cs:141-202`) solo da 0 si todos los ids del conjunto se registraron y todos coinciden; `Failed` o sin jugar → 2; `Differs`, `TimedOut` o `NoReference` sin aprobar → 1. Con test de cada caso. En el ejecutor, la excepción de un escenario se registra como `Failed` y se sigue (`RoadScenarioRunner.cs:94-105`); `Finish` (`:317-339`) calcula la salida fuera del `try` (no lanza) y hace `Quit` en `finally`, así que un resumen que no se escribe sale 2. Leído el código: no veo un OK falso ni un cuelgue una vez armado el ejecutor. La sesión sí probó en Godot la referencia corrupta (error y salida 2) y el id desconocido (salida 2); lo único no ejecutado es el fallo al escribir el resumen, y por lectura es correcto.
- **Repaso, escenarios `complex_*`**: comprobados a mano zigzag (tramos de 11 m, interior 30° en el 2.º punto), ocho (se cruza en t≈0,71 y acaba en su inicio), rejilla (la T acaba en el 7.º nodo exacto del primer trazo; X y diagonal), ramas (acaba en el 8.º nodo exacto; arranca en el punto medio exacto del 4.º tramo), agudos (20° en el 3.er punto, 165° en el 2.º), lazo cerrado con dos cuerdas que se cortan dentro, caracol a 2,5 m. La cámara `game` coincide con `data/game/camera/camera.jsonc:27-29` (45°, 150 m, 0°). Cubren todo lo pedido; la S en ladera hereda el sitio sin confirmar (hallazgo 7).
- **Repaso, tamaño**: 351 líneas en el ejecutor por la segunda cámara y la recuperación; abrir un sexto archivo de producción para separar el informe rompería el presupuesto de 5. Aceptado, con su nota en la ficha. Etiquetas del resumen en inglés: aceptado (diagnóstico).

## Hallazgos

1. **Medio — CORREGIDO (`850698e7`, `368ed73d`).** Excepción = `error` y se sigue; no jugados = `NOT PLAYED`; ambos salida 2; `Finish` con `try/finally`. Lógica en `RoadScenarioReport` con test.
2. **Medio — CORREGIDO (`368ed73d`).** Tope agotado = `TIMEOUT`, salida 1, y línea propia en el resumen. No va al JSON del plano, pero el veredicto ya falla: suficiente.
3. **Medio — CORREGIDO (`368ed73d`, `ac62e4ca`, `eb2dbccf`).** Sin referencia = `NO REFERENCE`, salida 1; `esperado/` de `bend_090` y `undo`; CA-H064-3 a `[ ]` con motivo. Hoy la ejecución real sale 1 (21 TIMEOUT, 2 NO REFERENCE): honesto, se vuelve verde con la 018.
4. **Menor — CORREGIDO (`eb60385c`, `0af39eb0`).** `RgbaImage` con ancho y alto; otra forma = 100 %; bytes que no cuadran = `ArgumentException` (cae en `Failed`).
5. **Menor — CORREGIDO (`ba6370ec`, `2ab3f86f`).** `--road-scenario=<id>` filtra; id desconocido = `FormatException` en `_Ready` → salida 2. Las salidas 0/1/2 coinciden ya con el comentario de la línea 10 de `tools/captura-caminos.ps1`, que no hace falta tocar.
6. **Menor — CORREGIDO (`065501a7`).** README al día (salidas, argumentos, resumen real, script).
7. **Menor — CORREGIDO (`7905b65b`, `eb2dbccf`) por la segunda vía del arreglo.** CA-H064-2 `[ ]` con la ladera sin confirmar; `bend_030` anotado como caso frontera (regla inclusiva).
8. **Menor — CORREGIDO (`3b885387` test, `fa65a962` fix).** `RoadScenarioSet.TryLoad` (`RoadScenarioSet.cs:107-120`) captura cualquier `Exception` (`CA1031` justificado) y devuelve su mensaje; `_Ready` (`RoadScenarioRunner.cs:64-69`) lo pasa a `Fail` (`PushError` + `_finished` + `Quit(2)`); `Attach` (`:73-91`) en `try/catch (Exception)` con `Fail` y la excepción entera en el error. El test `TryLoad_WhateverTheReadThrows_…` fallaba en `3b885387` por `Assert.Null(thrown)` con `UnauthorizedAccessException` (la firma capturaba solo `FormatException`/`IOException`): falla por la aserción que dice. Nada se traga: el mensaje sale en el error de Godot y la salida es 2. Lo que queda antes de `TryLoad` en `_Ready` (`:59-62`: `GlobalizePath`, `Options.Parse`, `Path.Combine`, `Time`) no lanza con entradas reales (`Parse` solo indexa con límites comprobados); y si el valle no llega a llamar a `Attach`, lo corta el tope de `captura-caminos.ps1` (`ee24c016`). Prueba real en Godot anotada en la ficha (salida 2).

## Observaciones (no son hallazgos)
- Una excepción dentro de los manejadores de entrada de la herramienta (los eventos de `ParseInputEvent` se despachan fuera del `try` del ejecutor) no se marca `error`; el escenario sigue y lo atrapa la imagen o `esperado/`. Sin referencia aprobada no puede dar OK, así que no hay OK falso.
- La segunda captura no vuelve a mirar `IsWorking`; el tope ya se juzgó tras la primera. Sin efecto hoy.

## Para la principal
- `tools/captura-caminos.ps1`: (a) `-Aprobar <id>` copia solo `<id>.png`, no `<id>.game.png` de la segunda cámara (`-AprobarTodo` sí); (b) `Start-Process -Wait` sin tope: un `WaitForExit(<s>)` y salida 2 al agotarlo cubre lo que el ejecutor no puede (valle que nunca termina de construirse, `Attach` que no llega).
- Defectos candidatos del juego que la ejecución encontró (ficha, «Defectos candidatos»): trazo cerrado sobre su inicio que desaparece (`complex_figure_eight` 0 piezas, lazo de `complex_loop_chords`) y hueco sin relleno en el cruce triple de `complex_grid` (como la 065). Necesitan ficha o un criterio en la 065 tras la revisión del usuario.
- Al llegar la 018 (vista previa en pausa): llenar `esperado/` con clases y motivos y volver a marcar CA-H064-3.

Veredicto: APROBADA
Hallazgos abiertos: 0
