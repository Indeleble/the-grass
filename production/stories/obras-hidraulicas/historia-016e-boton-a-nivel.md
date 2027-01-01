# Historia 016e: Botón «A nivel» en el panel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/r1297-016e
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1297-016e)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). La lógica es de la 015h; aquí, el botón.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 28 y 32 («A nivel»).
**Pruebas**: CE-103 en pantalla y CE-92 (no hay «invertir sentido»).
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0011 y ADR-0027, aprobados.
**Ensamblados**: Presentation y Game · **APIs de Godot**: `Button`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- La 015h pone la elección en `DitchOptions` y dice en `DitchTracePreview` si la acequia quedó a nivel. El botón enseña lo que dice la vista previa, no solo lo elegido: el dato pasa por `DitchToolFeed`.

## Criterios de aceptación
- [x] Test antes (aserción que falla: con un trazo del río al campo sin tocar el botón, el estado que lee el panel dice que no está a nivel): el estado viene del trazo en curso, o del último si no hay ninguno. — `ATraceFromTheRiverToAField_…`, `WithNoStrokeInProgress_…`
- [x] El botón «A nivel» / «Level» se ve puesto cuando la acequia sale a nivel por sí sola; pulsarlo lo cambia, y deshacer lo devuelve (CE-103). — `ATraceFromTheRiverToAField_…`, `Pressed_ItChanges_…` (pantalla: captura pendiente)
- [x] Sin trazo en curso está desactivado y dice por qué (regla 28: hace falta un trazo). — `WithNothingDrawn_…`, `Disabled_PressingItDoesNothing` (texto emergente: a la vista de la principal)
- [x] Mientras la vista previa calcula, conserva lo último que enseñaba, sin parpadear. — `WhileANewAnswerIsCalculated_…`, `WhileTheFirstAnswerIsNotHere_…`
- [x] Con «A nivel» puesto, las filas de toma y pendiente siguen visibles; tocarlas lo quita (015h). — `IntakeAndSlopeRows_…`
- [x] En un trazo partido por una zanja con una acequia a nivel y otra no, se ve quitado `[PREGUNTA: aplicada la recomendada]`. — `AStrokePartedInALevelDitchAndAnother_ShowsOff`
- [x] No hay flecha de sentido ni «invertir sentido». — no se ha añadido ninguna; se confirma en las capturas
- [x] El botón de la barra pasa a decir «Acequias» / «Ditches», con clave propia (`tools.selector.ditches`). — presentación pura, a la captura

### Capturas (las revisa el usuario)
1. Un trazo del río a un campo más alto, con el botón puesto.
2. El mismo trazo tras quitarlo.

## Archivos
Producción: 6 (la historia preveía 5; `DitchSight.cs` se suma: es quien dice al panel qué enseñar).
- src/Presentation/Tools/DitchToolFeed.cs (si el trazo en curso está a nivel)
- src/Presentation/Tools/DitchSight.cs (el botón: nombre, puesto, activo, motivo y pulsación)
- src/Game/Tools/ToolPanelDitchOptions.cs
- src/Game/Tools/ToolSelectorBar.cs (el nombre)
- data/locale/en/tools.po
- data/locale/es/tools.po

El dato llega a `ToolPanelDitchOptions` por el mismo enganche que las opciones de la 016d, que se deja preparado para recibirlo; si hace falta tocar `ValleyTools.cs`, son 6: se para y se saca el nombre de la barra.

Tests: `tests/Presentation.Tests/Tools/DitchLevelButtonTests.cs` (archivo propio, no `DitchToolFeedTests.cs`).

## Fuera de alcance
- «A nivel» con pared ([041 de acequias-que-riegan](../acequias-que-riegan/historia-041-boton-de-pared-en-el-panel.md)).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada (de `data/` solo cambian textos).

## Dependencias
- Depende de: 015h y 016d.
- Desbloquea: 016g.
- En serie con: las que toquen `DitchToolFeed.cs`, `ToolSelectorBar.cs` o `tools.po`.

## Evidencias
**Tipo**: UI · **Exigido**: el test del estado, antes, y las dos capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchLevelButton" -m:1`, con el botón en firmas vacías: 10 fallan, 1 pasa. La aserción pedida: `ATraceFromTheRiverToAField_UntouchedButton_ShowsOn` — `Expected: Tuple (True, True)` / `Actual: Tuple (False, False)`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` — Presentation 4098 pasan; Simulation 12380 pasan, 1 omitida; 0 fallan. Build sin warnings y `dotnet format --verify-no-changes` limpio. `DitchFieldTimeTests` (medida de tiempo, ajena) falló una vez con la máquina cargada (mediana 4,02 ms) y pasó en las tandas siguientes.
**Capturas**: pendientes, las toma la principal. Mirar: el botón «A nivel» bajo las filas, puesto en el trazo 1 y quitado en el 2; desactivado con texto emergente sin trazo en curso; la barra dice «Acequias».

## Revisión de código
Revisión de la principal (2027-01-01): `production/informes/revisiones/previa-r1297-016e.md`, aprobada. Probada en el juego.

## Decisiones propias
- «Sin trazo en curso» desactivado, pero enseña lo que es el último trazo terminado (concilia los criterios 1 y 3).
- Mientras llega la primera respuesta, sin nada que conservar: desactivado con «Calculando».
- Motivo de desactivado: «Traza primero una acequia» / «Trace a ditch first» (`tools.disabled.level_needs_stroke`), como texto emergente.
- El botón va bajo las cuatro filas de opciones; sin atajo de teclado.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
