# Historia 108: Una sola lista de subherramientas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Rama**: sesion/r799-herramientas-108
> **Capa**: Presentación
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b

## Contexto
**Origen**: sugerencias de la revisión de la 017b.
- El orden de las subherramientas está escrito dos veces: `ToolPanel.cs:59-72` (`SubToolButtons`) y `ToolSelector.cs:36-39` (`RoadSubTools`, `TerrainSubTools`). El panel numera los botones por su propio orden y el selector elige por el suyo: si difieren, un botón elige otra subherramienta.
- `IToolPlanSlot.TryStepBack(bool undoesPoints)` recibe siempre `true` (`ToolSelector.cs:123`, su único llamante).

**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 2b. **ADR**: ADR-0011 (aprobado).

## Criterios de aceptación
- [x] CA-H108-1: `ToolSelector` publica la lista ordenada de subherramientas de cada herramienta; test: para cada herramienta y cada posición n, `SelectSubTool(n)` activa la n-ésima de la lista. (`ChoosingNumberN_ActivatesTheNthSubToolOfThePublishedList`, `EverySubTool_IsPublishedByExactlyOneTool`)
- [x] CA-H108-2: `ToolPanel` crea sus botones recorriendo esa lista; en `Game` solo queda la correspondencia subherramienta → clave de texto, sin orden ni herramienta. Ningún `SubTool` queda sin clave (se comprueba al crear los botones, con excepción que lo nombra). (Sin test: `Game`; código y humo sin ventana.)
- [x] CA-H108-3: `TryStepBack()` no tiene parámetro; Esc y clic derecho se comportan como antes (los tests de `ToolSelectorTests` y `ToolPlanTests` siguen en verde; se quita solo el caso de `undoesPoints: false`, `ToolPlanTests.cs:147`).
- [ ] CA-H108-4: los textos y el orden en pantalla son los de antes. (Mismas listas y claves que antes; sin captura: se mira con la de la 017b.)

## Archivos
Producción: **3** (contados contra `main` `82291af3`): `src/Presentation/Tools/ToolSelector.cs`, `src/Presentation/Tools/ToolPlan.cs` (`:150-155`), `src/Game/Tools/ToolPanel.cs`. Tests (no cuentan): los dobles de `IToolPlanSlot` en `ToolSelectorTests.cs`, `ToolSelectorDataTests.cs` y `SiteInspectionTests.cs`; y las llamadas `TryStepBack(undoesPoints: true)`, que dejan de compilar al quitar el parámetro, en `ToolPlanTests.cs:135`, `:157`, `:214` y `PlanArcsAndAnchorsTests.cs:120`, `:315`.

## Fuera de alcance
Cambiar el orden, los textos o los perfiles de entrada.

## Dependencias
Ninguna. En serie con la 100 (`ToolPlan.cs`): si la 108 va antes, los `TryStepBack(true)` de la 100 se escriben sin parámetro.
Repaso r788 contra `af97825f` (leído, sin ejecutar): la lista doble (`ToolPanel.cs:60-71`, `ToolSelector.cs:36-39`) y el parámetro (`ToolSelector.cs:123`) siguen ahí; ninguna sesión sin integrar reclama sus archivos.

## Evidencias
Fallo inicial de CA-H108-1: firma que compile y devuelva una lista vacía. El paso de quitar el parámetro va en su commit `refactor` aparte.

**Fallo inicial** — `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelectorTests" -m:1` (con `SubToolsOf` devolviendo `[]`): 2 fallan, 21 pasan.
```
EverySubTool_IsPublishedByExactlyOneTool: Assert.Equal() Failure: Collections differ
  Expected: [Draw, Edit, Path, Footbridge, Level, ···]  Actual: []
ChoosingNumberN_ActivatesTheNthSubToolOfThePublishedList: Assert.NotEmpty() Failure: Collection was empty
```

**Verde final** (tras `b8638e95`): `dotnet build TheGrass.sln` 0 advertencias · `dotnet format --verify-no-changes` sin cambios · `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2410 y Simulation 9503 pasan (1 omitido, ajeno) · `dotnet test tests/Presentation.Tests --filter "Category=Slow"`: 13 pasan. `comprobar-deuda` y `comprobar-premisas` sin hallazgos.

**Humo sin ventana** (`Game` no tiene tests): Godot `--headless` sobre `Valley.tscn` (cuyo `_Ready` crea el panel y sus botones): sesión creada, registro sin excepciones ni errores.

**Desviaciones**: 4 archivos de producción, no 3: `ToolKind.cs` solo cambia su comentario, que daba el orden del `enum` como el que numera.

## Revisión de código
Fecha: 2026-12-25 · Veredicto: APPROVED (repaso propio de la sesión; falta la revisión independiente previa a integrar) · Archivos: `ToolSelector.cs`, `ToolPanel.cs`, `ToolPlan.cs`, `ToolKind.cs`
1. Comentarios desfasados de `BackTrigger` («el clic derecho no deshace puntos», falso desde la 081b) y de `SubTool` (orden) — Consecuencia: quien los lea cambia el sitio equivocado — Propuesta: arreglado en `b8638e95`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (No cambia: CA-H108-4; se mira con la de la 017b.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Sin parte visible; decisiones propias aceptadas por el usuario el 2026-12-26; bateria 2026-12-26-bateria-b (PASS).
