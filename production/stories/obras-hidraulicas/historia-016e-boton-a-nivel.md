# Historia 016e: Botón «A nivel» en el panel

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: En curso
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
- [ ] Test antes (aserción que falla: con un trazo del río al campo sin tocar el botón, el estado que lee el panel dice que no está a nivel): el estado viene del trazo en curso, o del último si no hay ninguno.
- [ ] El botón «A nivel» / «Level» se ve puesto cuando la acequia sale a nivel por sí sola; pulsarlo lo cambia, y deshacer lo devuelve (CE-103).
- [ ] Sin trazo en curso está desactivado y dice por qué (regla 28: hace falta un trazo).
- [ ] Mientras la vista previa calcula, conserva lo último que enseñaba, sin parpadear.
- [ ] Con «A nivel» puesto, las filas de toma y pendiente siguen visibles; tocarlas lo quita (015h).
- [ ] En un trazo partido por una zanja con una acequia a nivel y otra no, se ve quitado `[PREGUNTA: aplicada la recomendada]`.
- [ ] No hay flecha de sentido ni «invertir sentido».
- [ ] El botón de la barra pasa a decir «Acequias» / «Ditches», con clave propia (`tools.selector.ditches`).

### Capturas (las revisa el usuario)
1. Un trazo del río a un campo más alto, con el botón puesto.
2. El mismo trazo tras quitarlo.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/DitchToolFeed.cs (si el trazo en curso está a nivel)
- src/Game/Tools/ToolPanelDitchOptions.cs
- src/Game/Tools/ToolSelectorBar.cs (el nombre)
- data/locale/en/tools.po
- data/locale/es/tools.po

El dato llega a `ToolPanelDitchOptions` por el mismo enganche que las opciones de la 016d, que se deja preparado para recibirlo; si hace falta tocar `ValleyTools.cs`, son 6: se para y se saca el nombre de la barra.

Tests: `tests/Presentation.Tests/Tools/DitchToolFeedTests.cs`.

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
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
