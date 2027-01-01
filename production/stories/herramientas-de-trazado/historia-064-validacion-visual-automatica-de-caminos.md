# Historia 064: Validación visual automática del trazado de caminos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación (Game, solo de desarrollo) + herramientas
> **Tipo**: Visual / herramienta
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-20

## Contexto
**Origen**: las capturas `caminosmal2`, `3` y `4` (usuario) mostraron que mirar el trazado a mano es lento y que se puede juzgar una compilación vieja (diagnóstico `production/informes/diagnosticos/diagnostico-caminosmal3-2026-12-20.md`). **Qué hace**: un modo de desarrollo del propio juego que, sin intervención y sin modelo, monta una serie fija de trazados, toma una captura de cada uno, vuelca el estado del plano en JSON, compara con una referencia aprobada y escribe un informe corto. Solo si algo difiere se mira la imagen.
**Diseño** (el MCP de Godot no sirve para esto: lo manejan las herramientas del asistente, no un script): el juego se lanza con `--road-scenarios` (como `ValleyFrameProbe`, `--` en la línea de órdenes), un ejecutor de escenarios inyecta `InputEvent` reales (clics sobre el terreno con la cámara fijada cenital y en perspectiva), espera fotogramas, guarda `viewport.get_texture().get_image()` y el JSON, compara con `tests/visual/referencias/` y sale con código distinto de 0 si hay diferencias. `tools/captura-caminos.ps1` lo lanza, comprueba antes que la compilación de Godot es posterior al último commit de `src/` (si no, compila), y resume el resultado en ≤ 15 líneas.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada); CA de las historias 018a, 039, 040, 057. **ADR**: ADR-0011 (Presentation en el hilo principal).

## Criterios de aceptación
- [x] CA-H064-1: `--road-scenarios` es solo de desarrollo (nada en la partida normal; ni referencias a Godot en Simulation); semilla, hora (06:00, en pausa) y cámara fijas por escenario; dos ejecuciones dan las mismas capturas dentro de la tolerancia.
- [ ] CA-H064-2 (pendiente: la ladera; ver Evidencias): los escenarios se definen en datos (`tests/visual/escenarios.jsonc`: nombre, cámara, lista de clics en coordenadas de mundo o de pantalla, esperas) y cubren: quiebros de 30° a 150°, un quiebro agudo rechazado, dos trazos que se cruzan (y en ladera), extremo sobre un nodo, trazos paralelos muy juntos, trazo demasiado corto, camino largo, cerca del río, deshacer y descartar.
- [ ] CA-H064-3 (pendiente: clase y motivos no se afirman hasta que la vista previa conteste en pausa, historia 018 de publicacion-a-la-vista): por escenario se escribe un JSON con el número de piezas, la clase de cada parte (`Unknown/Buildable/Adjusted/NotBuildable`), los motivos y si hay fallo de corte; las aserciones numéricas viven en `tests/visual/esperado/*.json` y se comparan sin imagen.
- [x] CA-H064-4: comparación de imagen con tolerancia (porcentaje de píxeles que difieren más de un umbral, ambos en datos); informe `production/informes/capturas/auto/<fecha>/resumen.md` (≤ 15 líneas: escenario, OK/difiere, % de diferencia) y las imágenes que difieren junto a su referencia.
- [ ] CA-H064-5 (pendiente: `tools/` es de la principal; ver Evidencias): `tools/captura-caminos.ps1` comprueba que la compilación de Godot es posterior al último commit que toca `src/` y, si no, compila; `-Aprobar <escenario>` promueve la captura a referencia.
- [ ] CA-H064-6 (el usuario): primera ejecución revisada por el usuario; las referencias se fijan solo con su visto bueno.

## Archivos
Producción (a recontar contra `main`; máximo 5): `src/Game/Valley/RoadScenarioRunner.cs` (nuevo, ejecutor), `src/Game/Valley/ValleyView.cs` (arranque del modo por argumento), `src/Presentation/Tools/PlanStateDump.cs` (nuevo, volcado a JSON del estado sin Godot, con test), y de herramientas: `tools/captura-caminos.ps1`, `tests/visual/escenarios.jsonc`, `tests/visual/README.md`.

**Archivos reales** (decisión de la principal, 2026-12-20: 5 de producción, el máximo): `src/Game/Valley/RoadScenarioRunner.cs` (nuevo), `src/Game/Valley/ValleyView.cs`, `src/Presentation/Tools/PlanStateDump.cs` (nuevo), `src/Presentation/Tools/RoadScenarioSet.cs` (nuevo, lee y valida los escenarios), `src/Presentation/Tools/ImageDifference.cs` (nuevo, % de píxeles sobre bytes RGBA). Datos y documentación: `tests/visual/escenarios.jsonc`, `tests/visual/esperado/{discard,too_short}.json`, `tests/visual/README.md`. Tests: `tests/Presentation.Tests/Visual/`. **No hecho**: `tools/captura-caminos.ps1` (reservado a la principal).

## Fuera de alcance
Tomar capturas desde un worktree con el MCP (no se enlaza); capturas de otras herramientas (Terreno); soak.

## Dependencias
- Depende de: nada para la geometría; la clase por parte y el panel llegan con la 018b-1b (los escenarios la vuelcan como `Unknown` hasta entonces). En serie con la 018b-1b y la 063 por `ValleyView.cs`.

## Evidencias
**Exigido**: TDD en lo que no usa Godot (`ImageDifference`, `RoadScenarioSet`, `PlanStateDump`); el ejecutor (`RoadScenarioRunner`, Godot) se verifica ejecutándolo.

**Fallo inicial** (firmas que compilan y aserción que falla):
- `40891ab9` `ImageDifferenceTests`: 5 de 8 fallan, p. ej. `OnePixelOfFourAboveTheThreshold_IsAQuarterOfTheImage`: `Assert.Equal() Failure: Expected: 25, Actual: 0`.
- `b4268691` `RoadScenarioSetTests`: fallan todos los de lectura, p. ej. `AValidFile_GivesTheSeed…`: `Assert.Equal() Failure: Strings differ, Expected: "development", Actual: ""`; los de reglas: `Assert.Throws() Failure: No exception was thrown`.
- `2208746e` `PlanStateDumpTests`: 9 de 12 fallan, p. ej. `TheSnapshot_CountsThePieces…`: `Expected: [Adjusted, Unknown], Actual: []`.
- `f21a98fe` (tope de espera): `Expected: 600, Actual: 0` y `max_wait_frames must be positive` sin excepción.

**Verde final** (2026-12-20): rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation.Tests 2002 y Simulation.Tests 8858 correctas, 0 errores; `--filter Visual`: 55 correctas; `tools/comprobar-premisas.ps1`: sin hallazgos; `dotnet format --verify-no-changes` limpio; build sin warnings. No hay lentas en lo tocado ni cambios en `data/`.

**Ejecución real** (Godot 4.7.2 consola, `--path src/Game --resolution 1280x720 -- --road-scenarios --seed development --road-scenarios-out <tmp>`):
- 15 escenarios jugados, salida 0, reloj «día 1 06:00, en pausa». `resumen.md` de 2 líneas («OK, no reference yet (15): …»).
- **CA-H064-1**: dos ejecuciones dan las 15 capturas idénticas byte a byte, y los JSON y el resumen también.
- **CA-H064-4**: con dos referencias temporales (no versionadas, borradas después): la buena da «0 % of pixels differ»; la equivocada, «bend_060: differs, 4.826 %», salida 1 y `bend_060.reference.png` copiada junto a la captura.
- Capturas revisadas por la sesión: quiebro de 90° redondeado; el de 15° queda en punta; `near_river` cruza el cauce.

**Hallazgo para la principal**: con el reloj en pausa la vista previa no contesta nunca (el panel muestra «Calculando…»), así que las partes salen `Unknown` y la clase y los motivos de CA-H064-3 no se pueden afirmar todavía; por eso `max_wait_frames` limita la espera. `[PREGUNTA: aplicada la recomendada — se capturan en pausa (como pide CA-H064-1) y la clase espera a que la consulta conteste en pausa (018b-1b)]`. `esperado/` solo afirma lo seguro (`discard` y `too_short`: 0 piezas, sin partes, sin fallo de corte).

**Pendiente**:
- CA-H064-5: `tools/captura-caminos.ps1` (compilar si la DLL es anterior al último commit de `src/`, lanzar con resolución fija, resumir, `-Aprobar <escenario>` copia `<id>.png` a `tests/visual/referencias/`). Lo escribe la principal (`tools/` es suyo).
- CA-H064-6: el usuario revisa la primera ejecución y aprueba las referencias; hasta entonces no hay ninguna.
- `[PREGUNTA]` de `escenarios.jsonc`: los ángulos se leen como interiores (agudo = 15°); el sitio de ladera (`crossing_on_slope`, 3200,800) y el del río (2000,2000) se eligieron sin mirar el mapa; el del río cruza el cauce en la primera ejecución, el de ladera está por confirmar.

**Arreglos de la previa** (`previa-r498-caminos-064.md`, 7 hallazgos) **y ampliación 8 del usuario** (2026-12-20, sesión r498 retomada):
- Fallo inicial: `eb60385c` `ImageDifferenceTests` (2x1 frente a 1x2): `Expected: 100, Actual: 0`; `850698e7` `RoadScenarioReportTests`: 8 de 9 fallan, p. ej. `AScenarioThatWasNotPlayed_ExitsTwoAndIsNamed`: `Expected: 2, Actual: 0`; `ba6370ec` argumentos, `Only` y `second_camera`: 5 de 7, p. ej. `Expected: RoadScenarioOptions { Requested = True, Only = bend_90 … }, Actual: { Requested = False, Only = , … }`; `89c11bfd` familia compleja: `0 complex scenarios`.
- (1) Una excepción marca el escenario `error`, se sigue con el siguiente y la salida es 2; `Finish` escribe el resumen en `try` y hace `Quit` en `finally` (si no puede escribir, sale 2). Escenarios sin jugar: `NOT PLAYED`, salida 2. (2) Agotar `max_wait_frames` es `TIMEOUT` (salida 1). (3) Sin referencia es `NO REFERENCE` (salida 1) salvo con `--road-scenarios-approve`, que la fija como referencia. La lógica vive en `RoadScenarioReport` (sin Godot, con test). (4) `ImageDifference` compara ancho y alto (`RgbaImage`). (5) `--road-scenario=<id>` (`RoadScenarioOptions`, con test); id desconocido: salida 2. (6) README al día. (7) Abajo.
- `esperado/`: solo lo cierto. Se añaden `bend_090` y `undo` (1 pieza, sin fallo de corte): el corte sí contesta en pausa; la clase no (`tools.status.calculating`).
- **Ladera (CA-H064-2)**: no confirmada. Sin mapa de alturas fuera del juego y las capturas de (3200, 800) no muestran pendiente visible; queda `[ ]` hasta mover el sitio a una ladera conocida. **`bend_030`**: es el caso frontera; la regla es inclusiva (`JunctionLimits.IsWideEnough`, `>= 0`), se espera aceptado como quiebro (sale 1 pieza), anotado en el propio escenario.
- **Ampliación 8**: familia `complex_*` de 8 escenarios en `escenarios.jsonc` (a zigzag 12 puntos de 30° a 150°, b ocho de 13, c caracol cuadrado de 12 con 2,5 m entre vueltas, d rejilla de 5 trazos de 9-10 con X, T y diagonal, e S de 11 en el sitio de ladera con un cruce de 9, f lazo de 14 cerrado con dos cuerdas de 9, g trazo de 12 + uno de 10 que acaba en su 8.º nodo + uno de 9 desde la mitad de su 4.º tramo, h 12 puntos con agudos de 15°-25° y suaves). Cámara cenital `top_complex` y segunda captura `game` (pose inicial del juego: 150 m, 45°). Todos `NO REFERENCE` hasta que el usuario apruebe.

**Verde final de los arreglos** (2026-12-20): `--filter Visual`: 75 correctas; rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: Simulation.Tests 8858 correctas; Presentation.Tests 2021 de 2022 (CA-23 tomaba el campo `Text` de una tupla por texto visible), renombrado en `refactor` aparte y Presentation.Tests de nuevo: 2022 correctas, 0 errores. `dotnet format --verify-no-changes` limpio; build sin warnings; premisas sin hallazgos; `comprobar-deuda`: solo TD-527 (CARPETA, ya `Lista` en la 058).

**Ejecución real de los arreglos** (Godot 4.7.2 consola, 1280x720, `--seed development`): 23 escenarios, 31 capturas (8 con segunda cámara), **96-99 s** por ejecución, sin colgarse. Dos ejecuciones: capturas y JSON idénticos byte a byte. Salida 1: `TIMEOUT (21)` (todos los que dibujan: la vista previa no contesta en pausa) y `NO REFERENCE (2)` (`too_short`, `discard`). Comprobado además: `--road-scenario=too_short --road-scenarios-approve` sale 0 y crea la referencia; repetido sin aprobar, `OK … 0 %`; con la referencia corrupta, `too_short: error, … is not an image` y salida 2; `--road-scenario=nope`, salida 2 (referencia temporal borrada después).

**Defectos candidatos del juego** (no arreglados aquí; capturas en la salida de la ejecución, a revisar por el usuario):
- `complex_figure_eight`: un trazo cerrado de 13 puntos que se cruza a sí mismo da 0 piezas, sin fallo de corte ni motivo; en la captura apenas queda una marca en el centro.
- `complex_loop_chords`: el lazo de 14 puntos que termina sobre su propio inicio desaparece; solo quedan las dos cuerdas (5 piezas, las del cruce de las cuerdas). Mismo síntoma que el anterior: trazo cerrado sobre su inicio.
- `complex_grid`: donde se cruzan casi en un punto los trazos 1, 3 y la diagonal (≈ 975, 980) queda un hueco sin relleno y las calzadas se cortan; mismo tipo de fallo que el triángulo de `caminosmal4.png` (historia 065).
- `complex_snail`: las vueltas a 2,5 m se dibujan sin solaparse en la cenital; no reproduce el triángulo a simple vista: lo juzga el usuario.

**Hallazgo de la previa r499 (`_Ready` solo capturaba `FormatException` e `IOException`; con otra excepción, o si `Attach` lanzaba, el juego no salía nunca)** (2026-12-20):
- Fallo inicial (`3b885387`, `RoadScenarioSetTests.TryLoad_WhateverTheReadThrows_TellsTheProblemInsteadOfThrowing`): `Assert.Null() Failure: Value is not null … System.UnauthorizedAccessException: access denied` (la firma `RoadScenarioSet.TryLoad` ya existía y solo capturaba esas dos).
- Arreglo: `TryLoad` captura cualquier `Exception` y devuelve el problema; `_Ready` lo usa y llama a `Fail` (salida 2); `Attach` va en `try/catch` y también llama a `Fail`. `CA1031` justificado en ambos.
- Verde final: `RoadScenario*`: 40 correctas; solución rápida (`Category!=Slow`): Presentation.Tests 2025 y Simulation.Tests 8858 correctas, 0 errores; build sin warnings.
- Ejecución real en Godot con el caso forzado (`tests/visual/escenarios.jsonc` sustituido por una carpeta, lo que da `UnauthorizedAccessException`): `ERROR: road scenarios: cannot read tests/visual/escenarios.jsonc: Access to the path … is denied`, salida **2**, el juego se cierra (antes se quedaba abierto). Archivo restaurado después. Nota: el proyecto de Godot es `src/Game`, no la raíz del worktree.
- Pendiente de la principal: `tools/captura-caminos.ps1` pasa `--path $proyecto` en un `ArgumentList` de matriz sin comillas; con la ruta con espacios (`C:\GameDev\The Grass\…`) Godot sale con «Invalid project path specified: "C:\GameDev\The»; hay que entrecomillar el argumento.

## Revisión de código
Autorrevisión (2026-12-20, sesión r498, tras el filtro sin modelo: premisas sin hallazgos y batería rápida verde). La revisión independiente previa a integrar la reparte la principal. **Un defecto encontrado y arreglado** (`b2508a0b`): el resumen tenía una línea por escenario y con 15 superaba las 15 líneas de CA-H064-4; ahora agrupa los OK y los sin referencia en una línea cada uno y solo lo que difiere ocupa línea propia.
- Arquitectura: el ejecutor solo inyecta entrada (`Input.ParseInputEvent`) y usa las mismas entradas que el panel (`RoadToolFeed.Undo/Discard`); no escribe estado. Todo bajo `#if TOOLS`: el juego exportado no lo lleva. `Presentation` sigue sin Godot.
- Cámara: se fija reescribiendo la transformación de la cámara del valle con la misma `CameraProjection` del juego, con `ProcessPriority` máximo para ir detrás de `CameraNode`; no toca `CameraNode` ni `CameraRig`.
- Menor 1: `Hold` reserva un poco por fotograma (`GetViewport`, `CameraProjection`); herramienta de desarrollo, fuera de la partida normal.
- Menor 2: `RoadScenarioRunner.cs` tiene 303 líneas, en el umbral de clase; si crece, separar el informe.
- Menor 3: las capturas dependen del tamaño de ventana; el README exige `--resolution` fija.
- Tras los arreglos de la previa (autorrevisión, tras premisas y batería): `RoadScenarioRunner.cs` tiene 351 líneas y `RoadScenarioSet.cs` 430 en cinco tipos (el mayor, `RoadScenarioReader`, ~215); el umbral de clase se pasa en el ejecutor por la segunda cámara y la recuperación por escenario. Se justifica por no abrir un sexto archivo de producción (presupuesto de 5 y reclamos); si crece, separar el informe a su archivo. `catch (Exception)` en `_Process` y `Finish` con `CA1031` justificado: es la última guarda de una herramienta que debe salir siempre.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
