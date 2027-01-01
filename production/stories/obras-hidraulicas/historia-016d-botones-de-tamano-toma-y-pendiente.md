# Historia 016d: Botones de ancho, hondo, toma y pendiente

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28, 31 y 32
> **Estado**: En curso
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada al partir la 016)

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
- [ ] Cuatro filas: ancho, hondo, toma y pendiente, cada una con su nombre, un botón de bajar, el valor y uno de subir. Solo se ven con la herramienta de acequias abierta.
- [ ] Los valores son los de `DitchOptions`: 0,2 a 1 m en pasos de 0,1; toma de 0,05 a 1,5 m en pasos de 0,05; pendiente de 0 a 5 % en pasos de 0,1 %. Con coma o punto según el idioma. En el límite, el botón se ve desactivado.
- [ ] La toma acompaña al hondo mientras no se toca; tocada, se queda, y solo sus propios botones la vuelven a igualar (pregunta de la 015d: se prueba aquí).
- [ ] Cambiar un valor con un trazo en curso hace lo de la regla 32: ancho y hondo parten el trazo desde el último punto; toma y pendiente valen para todo él. Deshacer devuelve el valor en pantalla.
- [ ] Los botones no toman el foco: tras pulsar uno, Intro confirma el plano.
- [ ] Los textos salen de `data/locale/` en los dos idiomas y cambian al cambiar de idioma.

### Capturas (las revisa el usuario)
1. El panel con las cuatro filas, a 1280×720, en español y en inglés: cabe sin tapar el centro.
2. Un trazo con dos anchos, 0,2 y 1 m, tras cambiar el ancho a mitad.

## Archivos
Producción: 5 (≤ 5).
- src/Game/Tools/ToolPanelDitchOptions.cs (nuevo)
- src/Game/Tools/ToolPanel.cs
- src/Game/Valley/ValleyTools.cs (da las opciones al panel)
- data/locale/en/tools.po
- data/locale/es/tools.po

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
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
