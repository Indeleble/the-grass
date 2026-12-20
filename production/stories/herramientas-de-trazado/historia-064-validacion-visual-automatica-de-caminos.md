# Historia 064: Validación visual automática del trazado de caminos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Implementada (sesión r498, 2026-12-20; antes Lista por decisión del usuario 2026-12-20: carpeta `tests/visual/` autorizada; objetivo: automatizar lo máximo y que la principal gaste los mínimos tokens)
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
- [x] CA-H064-2: los escenarios se definen en datos (`tests/visual/escenarios.jsonc`: nombre, cámara, lista de clics en coordenadas de mundo o de pantalla, esperas) y cubren: quiebros de 30° a 150°, un quiebro agudo rechazado, dos trazos que se cruzan (y en ladera), extremo sobre un nodo, trazos paralelos muy juntos, trazo demasiado corto, camino largo, cerca del río, deshacer y descartar.
- [x] CA-H064-3: por escenario se escribe un JSON con el número de piezas, la clase de cada parte (`Unknown/Buildable/Adjusted/NotBuildable`), los motivos y si hay fallo de corte; las aserciones numéricas viven en `tests/visual/esperado/*.json` y se comparan sin imagen.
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

## Revisión de código
Autorrevisión (2026-12-20, sesión r498, tras el filtro sin modelo: premisas sin hallazgos y batería rápida verde). La revisión independiente previa a integrar la reparte la principal. **Un defecto encontrado y arreglado** (`b2508a0b`): el resumen tenía una línea por escenario y con 15 superaba las 15 líneas de CA-H064-4; ahora agrupa los OK y los sin referencia en una línea cada uno y solo lo que difiere ocupa línea propia.
- Arquitectura: el ejecutor solo inyecta entrada (`Input.ParseInputEvent`) y usa las mismas entradas que el panel (`RoadToolFeed.Undo/Discard`); no escribe estado. Todo bajo `#if TOOLS`: el juego exportado no lo lleva. `Presentation` sigue sin Godot.
- Cámara: se fija reescribiendo la transformación de la cámara del valle con la misma `CameraProjection` del juego, con `ProcessPriority` máximo para ir detrás de `CameraNode`; no toca `CameraNode` ni `CameraRig`.
- Menor 1: `Hold` reserva un poco por fotograma (`GetViewport`, `CameraProjection`); herramienta de desarrollo, fuera de la partida normal.
- Menor 2: `RoadScenarioRunner.cs` tiene 303 líneas, en el umbral de clase; si crece, separar el informe.
- Menor 3: las capturas dependen del tamaño de ventana; el README exige `--resolution` fija.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
