# Historia 016d: Botones de ancho, hondo, toma y pendiente

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28, 31 y 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/r1284-016d
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1284: implementada; capturas pendientes)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). La lógica está en `DitchOptions` (015d); faltan los botones.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 28, 31 y 32 («Ancho y hondo», «Toma», «Pendiente»).
**Pruebas**: CE-15 en pantalla.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0011 y ADR-0027, aprobados.
**Ensamblados**: Game · **APIs de Godot**: `Button`, `Label`, contenedores

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ToolPanelModeButtons` es el modelo: una clase aparte que cuelga sus botones del panel y no toma el foco, para que Intro siga confirmando.
- `DitchOptions` tiene un método por botón y se para en los límites; el panel no la conoce. `ValleyTools` la crea y llega al panel por `_toolBar.Panel`.

## Criterios de aceptación
- [ ] Cuatro filas: ancho, hondo, toma y pendiente, cada una con su nombre, un botón de bajar, el valor y uno de subir. Solo se ven con la herramienta de acequias abierta. Filas, nombres y orden: `DitchSightTests.TheOptionRows_HaveTheirNameAndValueInTheLanguage`; pintado y visibilidad: pendiente de captura.
- [ ] Los valores son los de `DitchOptions`: 0,2 a 1 m en pasos de 0,1; toma de 0,05 a 1,5 m en pasos de 0,05; pendiente de 0 a 5 % en pasos de 0,1 %. Con coma o punto según el idioma. En el límite, el botón se ve desactivado. `DitchOptionsButtonsTests`, `TheOptionRows_*`; el aspecto desactivado, pendiente de captura.
- [x] La toma acompaña al hondo mientras no se toca; tocada, se queda, y solo sus propios botones la vuelven a igualar (pregunta de la 015d: se prueba aquí). `DitchOptionsTests` (015d) y `DitchOptionsButtonsTests`.
- [x] Cambiar un valor con un trazo en curso hace lo de la regla 32: ancho y hondo parten el trazo desde el último punto; toma y pendiente valen para todo él. Deshacer devuelve el valor en pantalla. `DitchOptionsTests` (015d), `DitchSightTests.AfterUndo_TheRowGivesTheValueBack`.
- [ ] Los botones no toman el foco: tras pulsar uno, Intro confirma el plano. `FocusMode.None` en `ToolPanelDitchOptions`; sin probar en el juego.
- [ ] Los textos salen de `data/locale/` en los dos idiomas y cambian al cambiar de idioma. Textos: `TheOptionRows_*` y `NextToTheCursor_*`; el cambio en vivo del panel, pendiente de probar en el juego.

### Capturas (las revisa el usuario)
1. El panel con las cuatro filas, a 1280×720, en español y en inglés: cabe sin tapar el centro.
2. Un trazo con dos anchos, 0,2 y 1 m, tras cambiar el ancho a mitad.

## Archivos
Producción: 5 (≤ 5) y 2 de idioma.
- src/Game/Tools/ToolPanelDitchOptions.cs (nuevo)
- src/Game/Tools/ToolPanel.cs
- src/Game/Valley/ValleyDitchTool.cs (da las opciones al panel)
- src/Presentation/Tools/DitchOptions.cs (botones por valor y sus límites)
- src/Presentation/Tools/DitchSight.cs (filas y «toma» junto al cursor)
- data/locale/en/tools.po
- data/locale/es/tools.po

Son 5 de producción más los 2 de idioma. `ValleyTools.cs` no se ha tocado.

Tests: los de textos (`NoLiteralsInCodeTests` y los de `data/locale`); la lógica ya está probada en la 015d.

## Fuera de alcance
- «A nivel» (016e) y escribir los valores con el teclado (CE-14; sin historia, la decide la principal).
- Elegir el tipo de acequia: con un solo tipo no se ofrece (llega con la de piedra, AR7).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco. `ToolPanel.cs` tiene 393 líneas: solo se le añade el enganche.

## Qué cambia en el hash, la huella y el soak
Nada (de `data/` solo cambian textos).

## Dependencias
- Depende de: 016a. Integradas: 015a, 015b y 015d.
- Desbloquea: 016e y 016g.
- En serie con: las que toquen `ToolPanel.cs`, `ValleyTools.cs` o `tools.po` (herramientas-de-trazado 020).

## Evidencias
**Tipo**: UI · **Exigido**: las dos capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchSightTests|FullyQualifiedName~DitchOptionsButtons" -m:1`: 13 fallan, 18 pasan.
- `DitchSightTests.NextToTheCursor_…`: `Expected: "0.5 × 0.5 m · 0.1 % · intake 0.55 m"` / `Actual: "0.5 × 0.5 m · 0.1 % · ↓ 0.55 m"`.
- `DitchSightTests.TheOptionRows_*` y `AfterUndo_TheRowGivesTheValueBack`, y los 8 casos de `DitchOptionsButtonsTests`: `System.NotImplementedException` (firmas sin comportamiento).
**Verde final**: `dotnet build` 0 warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: 4040 (Presentation) y 12341 (Simulation, 1 omitida), 0 fallan. Aparte, `dotnet test tests/Presentation.Tests` entero dio 4057 de 4058: falló la medida de tiempo `DitchFieldTimeTests` (mediana 4,23 ms, límite 2 ms), de código que esta rama no toca, con otra sesión compilando.
**Capturas**: pendientes (las toma la principal); tampoco se ha jugado el flujo.
**Decisiones propias**: las filas van bajo las subherramientas; «toma {depth}» junto al cursor (`intake` en inglés); los signos «−» y «+» iguales en los dos idiomas; el botón en el límite no lleva motivo escrito; la pendiente sin decimales si es entera.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Revisión de la principal en `production/informes/revisiones/previa-r1284-016d.md`: aprobada, 0 hallazgos. Probado en el juego (2027-01-01). Las capturas de esa prueba se perdieron al retirar la sesión: se repiten con las de la 016g.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
