# Historia 016a: Trazar una acequia recta en el valle y confirmarla

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27 y 31
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Integración (con captura)
> **Estimación**: M
> **Rama**: `sesion/r1264-016a`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1249: contrastada con el código; r1242: creada al partir la 016)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). Es lo mínimo para trazar una acequia jugando: el botón, los puntos y confirmar, con el tamaño por defecto (0,5 × 0,5 m, pendiente 0).
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27, 31 y 32; base (aprobada), reglas 1 a 8.
**Pruebas**: CE-05 (acequias) en el juego; CA-03d de la base.
**Requisitos**: TR-trazado-009 y TR-trazado-010.
**ADR**: ADR-0010, ADR-0011, ADR-0016 (D3 y D7), ADR-0017 y ADR-0029, aprobados.
**Ensamblados**: Presentation, Content y Game · **APIs de Godot**: `Node3D`, `_UnhandledInput`, lo que use `PlanDrawing`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `DitchPlanController` (015) evalúa y confirma, pero nadie lo crea. `ToolSelector` ya acepta el plano de acequias (cuarto parámetro) y `ToolPanel` ya tiene el nombre de la subherramienta.
- Las publicaciones bajan en cadena: `RoadToolFeed` → `TerrainToolFeed` → `RoadMagnetNetworkTap`. La de acequias entra entre la de terreno y el grifo de la red, y pasa hacia abajo el interés que recibe más su región, como hace `TerrainToolFeed`.
- `RoadToolInput` sirve tal cual con `new DrawingTarget(ToolKind.Ditches, [SubTool.Ditch])`. Sin límites de curva solo traza rectas y no toca los modos de caminos.
- `ActivePanelSource.Of` da un estado vacío con la herramienta de acequias: el nodo nuevo escribe el suyo en el panel, sin pasar por ahí. El nodo de terreno vacía el panel al perder el turno en el fotograma de `ValleyView`, que va antes que el `_Process` del nuevo.
- `Game` no puede nombrar `DitchType` ni `IContentTable`: `BaseGameContent` da la tabla y el tipo por defecto, y `ValleyTools` los usa con `var`. Las reglas de caminos que pide `DitchPlanEvaluator` salen de `Session.RoadPlanning.Rules`.

## Criterios de aceptación
- [x] Test antes (aserción que falla, con las firmas puestas: tras dos puntos y varios fotogramas con publicaciones, no hay resumen): `DitchToolFeed` entrega cada publicación al controlador, declara la región del plano junto con el interés de arriba y da el resumen y el estado del panel. — `DitchToolFeedTests.TwoPointsAndSomeFrames_…`, `Open_DeclaresTheRegion…`
- [x] Con la herramienta cerrada no pide región, no hay resumen y deshacer, rehacer, descartar y confirmar no hacen nada; las órdenes en cola se siguen leyendo. Con la de caminos o la de terreno abierta, su región no cambia. — `DitchToolFeedTests.Closed_…`, `WithAnotherToolOpen_…`, `Status_OfAReturnedOrder_…`
- [x] El estado del panel tras confirmar dice el motivo: una orden devuelta usa `DitchRejectionTexts`; lo demás, los textos comunes (`RoadRejectionTexts.StatusOf`). — `DitchToolFeedTests.Status_…` (dos)
- [x] `BaseGameContent` da los tipos de acequia y el que traza la herramienta (`earth`). Test con los datos del juego: límites de 0,2 a 1 m y 0,5 × 0,5 m por defecto. — `BaseGameContentTests.ToolDitch_RealData_…`
- [ ] **En el juego, con el MCP** (valle, semilla 1): el botón de acequias abre la herramienta; cada clic sobre el suelo pone un punto; el doble clic termina el trazo; Intro y «Confirmar» confirman. Deshacer, rehacer, descartar, Esc y clic derecho actúan sobre ese plano. Con el diálogo de descartar abierto, Intro lo acepta y no confirma.
- [ ] **Existe**: al confirmar, el plano se vacía. Trazar otra vez por el mismo sitio da un problema en el panel (la cara ya tiene canal).
- [ ] Un plano de caminos o de terreno pendiente sigue igual tras trazar y confirmar una acequia, y al revés (CA-03d). El panel muestra siempre el de la herramienta abierta.

### Capturas (las revisa el usuario)
1. La barra con los tres botones, a 1280×720, con la herramienta de acequias abierta y su panel.
2. Un trazo de tres puntos sin confirmar: una franja del ancho de la acequia (0,5 m) pegada al suelo, sin rejilla.
3. Tras confirmar y repetir el trazo encima: el panel con «1 problema».

La acequia construida **no se ve todavía** (017f), ni su agua (017i): no es un fallo de esta historia.

## Archivos
Producción: 5 (≤ 5), más `src/Presentation/Tools/ToolSelector.cs` tras la revisión (solo un comentario). **El usuario aprobó el 2027-01-01 llegar a 8** para pagar la deuda de la revisión: se suman `src/Presentation/Tools/ToolPlanFeed.cs` (nuevo) y `src/Presentation/Tools/TerrainToolFeed.cs`.
- src/Presentation/Tools/DitchToolFeed.cs (nuevo: la cadena, el estado y la franja de cada trazo, con `StrokeBand.Outline` y color neutro)
- src/Content/BaseGameContent.cs (los tipos de acequia y el de la herramienta)
- src/Game/Tools/DitchToolNode.cs (nuevo, con su registro de montaje; copia el patrón de `TerrainToolNode`)
- src/Game/Tools/ToolSelectorBar.cs (el tercer botón)
- src/Game/Valley/ValleyTools.cs (plano, opciones, evaluador, cadena y nodo)

Tests: `tests/Presentation.Tests/Tools/DitchToolFeedTests.cs` (nuevo) y `tests/Simulation.Tests/Content/`.

**Cómo caben en 5:**
- El botón se saca en código, duplicando el de terreno en `_Ready`: así no se toca `ToolSelectorBar.tscn`.
- `ValleyTools.Mount` crea el nodo y lo cuelga junto al de terreno (`AddSibling`). El nodo hace su propio fotograma en `_Process`: así no se toca `ValleyView.cs`, que ya tiene 406 líneas.
- El botón usa el texto que ya existe, `tools.sub.ditch` («Acequia»). «Acequias» llega con la 016e.
- El nodo nuevo escribe en el panel solo mientras su herramienta está abierta, y lo vacía al cerrarse solo si no se ha abierto otra.

Si algo de esto no funciona, la sesión para y lo dice; no añade un sexto archivo.

## Notas de implementación (r1264)
- `Game` no puede nombrar `TheGrass.Simulation.Preview` ni `Presentation` `IContentTable` (tests de arquitectura): el evaluador se construye en `ToolDitchData.EvaluatorWith` (`BaseGameContent.cs`).
- El id `earth` es una constante de `BaseGameContent`: hay un solo tipo y el jugador no lo elige.
- `[PREGUNTA: aplicada la recomendada]` Con otra herramienta abierta, el plano de acequias se dibuja tenue, como el de terreno.
- El comentario de `ToolSelector.cs` sobre `ditches` se corrigió tras la revisión: es el sexto archivo de producción.
- `ValleyTools.cs` pasa de 274 a unas 320 líneas (umbral orientativo, 300).
- Deuda: TD-535 (EXACTA, M) no se dispara; las CARPETA de `src/Content` tampoco (no cambia ningún validador ni dato).

## Fuera de alcance
- La clase de cada parte, los motivos sobre el terreno, el texto junto al cursor, la marca «en cola» y llevar la vista al problema (016b).
- El fantasma hasta el cursor (016c), los botones de tamaño (016d), «A nivel» (016e) y las curvas (016f).
- Una tecla para abrir la herramienta: la especificación la deja para después (015b).

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` **No espera a la 015g, 015h, 015i ni 015e**, que la 016 sí esperaba. Hasta que entren, el fondo depende del sentido en que se dibuja, como ya hace la 015 integrada. Se corrige solo al integrarlas, sin tocar esta historia. Alternativa: esperar a las cuatro.
- `[PREGUNTA: aplicada la recomendada]` **Sí espera a la 031 y la 032:** comprueban con agua lo primero que hará el jugador, unir una acequia a una zanja o a otra acequia, y ADR-0020 («Riesgos») pide medir las uniones antes de ofrecerlas.
- `[PREGUNTA: aplicada la recomendada: 2 m]` La distancia mínima entre puntos es la de la herramienta de terreno (`min_terrain_point_spacing_m`, 2 m); no hay dato propio. Consecuencia: un clic a menos de 2 m del punto anterior no pone punto, sin decir por qué, y no hay acequias rectas de menos de 2 m. Alternativa: un valor propio y menor en `data/game/tools/drawing.jsonc`.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco. A 2026-12-31, una EXACTA: TD-535 (`BaseGameContent.cs`, esfuerzo M, asignaciones de teclas de mods), que esta historia no dispara.

## Qué cambia en el hash, la huella y el soak
Nada: ni datos ni simulación.

## Dependencias
- Depende de: 031 y 032 (hechas en `sesion/r1238-031-032`, sin integrar; al integrarla, esta pasa a `Lista`). Esa rama encontró que una acequia ancha en pendiente se llena de más (054, espera decisión del usuario): no estorba aquí, porque se traza con pendiente 0. Ya integradas: 012a, 012b, 015 (con 015b, 015c, 015d y 015f), 041, 046, 052 y herramientas-de-trazado 088c.
- Desbloquea: 016b, 016d y 017f.
- En serie con: las que toquen `ValleyTools.cs` o `ToolSelectorBar.cs`.

## Evidencias
**Tipo**: Integración · **Exigido**: tests en verde, con el test antes, y las tres capturas.
**Fallo inicial**: con las firmas puestas (la franja, el estado y los botones no hacen nada).
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchToolFeedTests"`: fallan los 14. Ejemplos: `TwoPointsAndSomeFrames_GiveTheSummaryAndTheStateOfThePanel`, `Assert.Equal() Failure: Expected: Tuple (0, False) Actual: Tuple (null, null)`; `Open_DeclaresTheRegionOfThePlanWithTheInterestFromAbove`, `Expected: [0, 1, 2, 4, 5, ···] Actual: []`.
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~BaseGameContentTests.ToolDitch"`: `System.NotImplementedException`.
- Arreglos de la revisión (`35639ded3`), tres casos fallan: `WithNoToolOpen_ThePlanIsNotDrawn_…`, `Assert.Empty() Failure: Collection was not empty`; `OnNewGround_TheBandIsGivenAgainOnceAsAnotherSet` (dos casos), `Assert.NotNull() Failure: Value is null`.
**Verde final**:
- Tras juntar las líneas repetidas (`d1003e1a1`; antes, el test que faltaba de la herramienta de terreno cerrada, verde ya con el código viejo): build con 0 avisos y 0 errores, formato sin cambios y rápidas en verde: Presentation 3994, Simulation 12294 (1 omitido), 0 fallos.
- Tras los arreglos (`9763c7625`): build con 0 avisos y 0 errores, formato sin cambios y rápidas en verde: Presentation 3993, Simulation 12294 (1 omitido), 0 fallos.
- `dotnet build TheGrass.sln -m:1`: 0 avisos, 0 errores. `dotnet format --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3989, Simulation 12294 (1 omitido), 0 fallos. Después solo se quitaron dos `using` (build, formato y los 14 de `DitchToolFeedTests` en verde).
- Las lentas no se pasan: no cambian ni datos ni simulación, y en `src/Content` solo hay un método de lectura nuevo (hash igual).
- En `AFrameWithNothingNew_…` se corrigió el test tras el rojo: la primera `TakeDrawing` reservaba memoria dentro del bucle medido; ahora se toma antes.
**Capturas** (una sesión sin ventana que no pueda tomarlas lo dice aquí y no las da por hechas): **NO VERIFICADO, sin capturas y sin probar en el juego.** `run_project` del MCP pide una confirmación que la sesión sin ventana no puede dar («confirmation was cancelled»). Quedan sin marcar los tres últimos criterios. Qué mirar (valle, semilla 1):
1. A 1280×720: tres botones en la barra («Acequia» el tercero, a la derecha del de terreno); al pulsarlo se abre su panel.
2. Cada clic sobre el suelo pone un punto y el doble clic termina el trazo. Un solo punto no dibuja nada (el fantasma es la 016c). Con tres puntos: franja gris de 0,5 m pegada al suelo, sin rejilla.
3. Intro y «Confirmar» vacían el plano; repetir el trazo encima da «1 problema» en el panel.
4. Deshacer, rehacer, descartar, Esc y clic derecho actúan sobre el plano de acequias; con el diálogo de descartar abierto, Intro lo acepta y no confirma.
5. Al pasar entre caminos, terreno y acequias, el panel muestra el de la herramienta abierta y los otros planos siguen (dibujados tenues).
6. Con una acequia sin confirmar, abrir caminos (franja tenue) y salir con Esc: la franja desaparece; al abrir cualquier herramienta, vuelve.
7. Con una acequia sin confirmar, excavar o rellenar debajo con la herramienta de terreno: la franja sigue pegada al suelo.

**Prueba de la principal en el juego (2027-01-01, MCP enganchado, valle):** comprobado el botón y su panel; tres puntos dan el trazo sin confirmar; Intro confirma y vacía el plano («En cola: 1» en pausa); repetir el trazo encima da «1 problema»; Esc desde caminos quita la franja y vuelve al abrir Acequia. Capturas en `production/informes/evidencias/obras-hidraulicas-016a/`. Sin probar: excavar bajo el plano, doble clic, clic derecho, diálogo de descartar y los planos tenues. La franja se ve fina y a puntos; el usuario aceptó integrar así (2027-01-01) y el aspecto queda para la 016b.

## Revisión de código
Revisión independiente en `production/informes/revisiones/previa-r1264-016a.md` (repaso final: aprobada, 0 hallazgos). Primera pasada: 4 hallazgos. Arreglados el 1 y el 2 en `6b78b07ea` (test antes en `35639ded3`), y el 3 y el 4 en `9763c7625` y en «Preguntas abiertas»; falta el repaso del revisor. Las líneas repetidas entre `DitchToolFeed` y `TerrainToolFeed` están juntas en la clase base `ToolPlanFeed`, en un commit `refactor` aparte y sin cambiar comportamiento, con la aprobación del usuario (2027-01-01).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
