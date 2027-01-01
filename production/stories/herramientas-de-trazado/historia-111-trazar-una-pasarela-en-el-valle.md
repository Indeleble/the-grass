# Historia 111: Trazar una pasarela en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 11; caminos, regla 9 · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [x] Con la subherramienta Pasarela, el clic y Enter dibujan y confirman un trazo de pasarela. Test antes. (`TwoClicks_…`, `Enter_…`, `ToolSelectorTests`)
- [x] El imán engancha también con Pasarela. Test antes. (`TheMagnet_…`)
- [x] `controls.jsonc`: el perfil `roads_footbridge` incluye el contexto `draw`. (`BaseData_TheFootbridgeProfile_…`)
- [x] Un trazo de pasarela tiene dos puntos y es recto: el segundo clic lo termina y no admite curvas (interfaz, regla 11: «se marcan sus dos extremos con dos clics»). La 110 solo da altura a los dos extremos, así que un punto intermedio quedaría a ras del suelo. Test antes. (`AThirdClick_…`, `AClickOnTheEnd…`, `WithCurvesChosenInDraw_…`, `TheFootbridge_OffersNoModeInPlan_…`)
- [ ] Captura (la revisa el usuario), con semilla: el plano de una pasarela sobre un cauce, antes de confirmar.

## [PREGUNTA: aplicada la recomendada]
Sin guías de alineación en Pasarela (fila PA1 de la épica): quedan para cuando las haya en Trazar.

## Decisiones propias
- Pasarela deja de estar deshabilitada en `ToolSelector` (la ficha no lo listaba; sin ello no se puede elegir).
- En Pasarela no hay modos en planta: el panel no los muestra y M y X no hacen nada. El modo curvo elegido en Trazar se conserva y no afecta.
- Con Pasarela, el clic en el extremo de un camino del plano empieza una pasarela ahí en vez de reabrir el camino. El extremo de una pasarela del plano no se reabre desde ninguna subherramienta.
- Tras el segundo clic la pasarela queda terminada: clic derecho o Esc no le quitan el extremo (regla 2b: solo el trazo en curso). Para rehacerla, Descartar.

## Archivos (4)
`src/Presentation/Tools/RoadToolInput.cs`, `RoadMagnetCursor.cs`, `ToolSelector.cs`, `data/game/controls/controls.jsonc`.

## Dependencias
110 y [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md) (sin ella la partida no tiene reglas de pasarela, el trazo no se ensambla y la captura es imposible). En serie por `RoadToolInput.cs` con 051 y 051c.

## Evidencias
**Exigido**: test xUnit antes que la implementación; captura.
**Fallo inicial**: `dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~FootbridgeDrawInputTests|FullyQualifiedName~ToolSelectorTests"`.
- Antes de tocar nada: 17 fallan, 33 pasan; `SelectSubTool(4)` da falso (`Assert.True() Failure … Actual: False`), la pasarela no se podía elegir.
- Con solo la fila de `ToolSelector` abierta (para ver los criterios, sin commit): 15 fallan, 35 pasan:
  - `TwoClicks_…`, `AClickOnTheEndOfAFootbridge_…`, `AThirdClick_…`, `WithCurvesChosenInDraw_AFootbridgeIsStillStraight`: el clic no hace nada con Pasarela.
  - `TheMagnet_EngagesWithTheFootbridge`: `Expected: typeof(MagnetMark) Actual: null`.
  - `WithTheFootbridge_AClickOnTheEndOfARoad_…`: `Expected: 2 Actual: 1` trazos.
  - `BaseData_TheFootbridgeProfile_HasTheKeysOfTheMagnet`: `Not found: "draw"` en `["global", "camera"]`.
**Verde final** (2026-12-28):
- `dotnet test TheGrass.sln -m:1 --filter "Category!=Slow"`: Presentation 3543 y Simulation 11237 pasan, 1 omitida, 0 fallan.
- `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"`: 5 pasan.
- `dotnet build TheGrass.sln` sin advertencias y `dotnet format --verify-no-changes` limpio.
- Sin lentas de simulación ni hash: solo cambian presentación y `data/game/controls` (fuera del hash).

**Captura: PENDIENTE (no probado en el juego).** Semilla 1, herramienta Caminos (C), subherramienta Pasarela. Qué mirar:
1. El botón Pasarela está activo y, con él, no salen los botones de recta o curva.
2. Tras el primer clic, el fantasma es una pasarela recta hasta el cursor, sobre un cauce, con los extremos levantados sobre el suelo.
3. Tras el segundo clic queda terminada antes de confirmar, sin fantasma desde el segundo extremo; Intro la confirma y se construye.
4. El imán engancha en el extremo de un camino construido (anillo y aviso) y I y Alt funcionan.
5. Confirmar pasarela y camino unido a su extremo en el mismo plano: que la unión salga construible.
6. Sobre terreno llano sin cauce también se puede colocar.

## Revisión de código
Autorrevisión de la sesión que la escribió (commits `7bd5cf864`..`c5d78c01a`); **falta la revisión independiente** previa a integrar.
- Arquitectura: solo presentación y datos de controles; sin reglas de simulación ni valores nuevos.
- TDD: test `7bd5cf864` antes que `469b2d93c`.
- Sin defectos encontrados. Observación: el aviso del imán sobre el extremo de un trazo del plano dice «prolongar» aunque en Pasarela el clic empieza otro trazo unido ahí.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
