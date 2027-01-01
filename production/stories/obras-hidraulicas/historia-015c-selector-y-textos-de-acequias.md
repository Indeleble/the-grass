# Historia 015c: La herramienta de acequias en el selector, y sus textos

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 28 y 31
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1218-015c
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1218: implementada)

## Contexto
**Origen**: partición de la 015 (r1215). `ToolSelector` solo sabe de dos herramientas.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27 (un plano por herramienta), 28 y 31; base (aprobada), reglas 1, 2b y 7.
**ADR**: ADR-0016 (aprobado), D3; ADR-0027 (aprobado), textos en `data/locale/`.
**Requisitos**: TR-trazado-009.
**Ensamblados**: Presentation y Game · **APIs de Godot**: ninguna nueva

### Qué hay hoy (leído en el código, `79e052857`)
- `ToolSelector` decide con `tool == ToolKind.Roads ? … : terreno` en tres sitios (`SubToolsOf`, `Options`, `PlanOf`) y exige al construirse un perfil por subherramienta.
- `ToolPanel.CreateSubToolButtons` recorre todos los `ToolKind`; una subherramienta sin entrada en `SubToolNames` lanza al arrancar.
- `ActivePanelSource` ya devuelve el panel vacío para una herramienta que no conoce.
- `DitchReasons` tiene 19 motivos; ninguno tiene texto.

## Criterios de aceptación
- [x] Test antes (aserción que falla, con `ToolKind.Ditches` y `SubTool.Ditch` declarados: `SubToolsOf(Ditches)` no devuelve `[Ditch]`). — `ToolSelectorTests.Ditches_HaveOneSubTool` (Fallo inicial)
- [x] `ToolKind.Ditches` con `SubTool.Ditch` como única subherramienta y el perfil `ditches_ditch`; sin ese perfil, el selector no se construye y lo nombra. Compuerta, pozo y shaduf no entran (sin historia en la épica). — `Ditches_HaveOneSubTool`, `ChoosingATool_…(Ditches)`, `AMissingProfile_IsRejected(ditches_ditch)`
- [x] Su plano y sus opciones son suyos: elegirla, volver a otra, Escape y salir no tocan los planos ni las opciones de caminos y terreno, y el suyo se conserva al salir. — `ChoosingAndLeavingDitches_…`, `TheDitchPlan_IsItsOwnAndStaysAfterLeaving`, `DitchOptions_AreTheirOwn…`
- [x] El plano de acequias es opcional en `ToolSelector` (sin él, un plano vacío) hasta la 016, para no tocar `ValleyTools`. — `WithoutADitchPlan_ThereIsNothingPendingNorToStepBackFrom`
- [x] Ninguna tecla abre la herramienta. — `ToolSelectorKeysTests.NoKeyOfTheData_OpensTheDitches`
- [x] `tools.sub.ditch` (botón) y una clave `tools.ditch_reason.<id>` por cada uno de los 19 motivos, con texto en inglés y español. El de `ditch_faces_mismatch` dice que mueva un poco el trazo. Test: cada constante de `DitchReasons` tiene su `msgid` en los dos idiomas. — `DitchReasonTextsTests`; el botón (`ToolPanel.SubToolNames`) es presentación, sin test

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/ToolKind.cs
- src/Presentation/Tools/ToolSelector.cs
- src/Game/Tools/ToolPanel.cs
- data/locale/en/tools.po
- data/locale/es/tools.po
Tests (`tests/Presentation.Tests/Tools/`): `ToolSelectorTests`, `ToolSelectorKeysTests`, `DitchReasonTextsTests` (nuevo) y la lista de perfiles de `RoadMagnetCursorTests`, `RoadToolInputMagnetTests`, `RoadToolInputTests` y `SiteInspectionTests`.

## Fuera de alcance
- Elegir los textos desde el código (`DitchRejectionTexts`, 015).
- El botón del selector (`ToolSelectorBar`) y montar el plano en el juego (016).

## Deuda
- A 2026-12-31, ninguna EXACTA abierta en los archivos de la historia.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 015b (perfil `ditches_ditch`).
- Desbloquea: 015d y 015.
- En serie con: las que toquen `ToolKind.cs`, `ToolSelector.cs`, `ToolPanel.cs` o `tools.po`.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con `ToolKind.Ditches`, `SubTool.Ditch` y el parámetro `ditches` declarados sin comportamiento): `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~Tools.ToolSelector|FullyQualifiedName~DitchReasonTexts"` → 57 con error, 49 superados.
- `ToolSelectorTests.Ditches_HaveOneSubTool`: `Expected: [Ditch] · Actual: [Level, Excavate, Fill, SlopedPlane, Terrace, ···]`.
- `ToolSelectorTests.ChoosingATool_…(Ditches)`: `Expected: Ditch · Actual: Excavate`.
- `DitchReasonTextsTests.EveryDitchReason_HasItsText`: `Assert.False() Failure` (el texto falta).
- `DitchReasonTextsTests.TheSubToolOfDitches_HasItsName`: `Expected: "Ditch" · Actual: null`.
**Verde final**:
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Simulation 12251 superados, 1 omitido, 0 con error.
- `dotnet test tests/Presentation.Tests -m:1 --filter "Category!=Slow"`: 3878 superados, 0 con error.
- `dotnet build` sin warnings; `dotnet format --verify-no-changes` sin cambios. Sin lentas ni hash con río (presentación fuera del hash).
- Nota: en una pasada sin filtro, `DitchFieldTimeTests` (mide tiempo, no toca este cambio) dio 3,72 ms de mediana frente a 2 ms; en la pasada de rápidas pasó.

**Captura**: pendiente del usuario; la herramienta no se puede abrir hasta la 016.

**Decisiones propias**:
- La clave es `tools.ditch_reason.` + el valor entero de la constante (`tools.ditch_reason.ditch_too_deep`), como hace `tools.reason.<código>`.
- Las 38 frases (19 motivos en dos idiomas), en `data/locale/<lang>/tools.po`; ninguna lleva parámetros (el sitio de la cara no se dice).
- `ditch_face_too_long` y `ditch_face_too_short` piden además mover el trazo.
- El plano vacío es la clase privada `ToolSelector.NoPlan`.

## Revisión de código
Autorrevisión de la propia sesión (commit del `feat` de 015c); la previa a integrar queda pendiente.
- Arquitectura y datos: solo Presentation, Game (una entrada de nombre) y textos; sin números de diseño, sin estado de simulación.
- TDD: commit `test(...)` antes del `feat(...)`.
- Un `ToolKind` sin caso en `SubToolsOf`, `Options` o `PlanOf` ahora lanza, en lugar de caer en el de terreno.
- Sin hallazgos que arreglar. Para la 015 y la 016: comprobar que cada frase es cierta en los casos en que la herramienta la muestre.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: la herramienta no se puede abrir hasta la 016.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
