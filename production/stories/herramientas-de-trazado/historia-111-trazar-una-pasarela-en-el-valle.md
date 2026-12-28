# Historia 111: Trazar una pasarela en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1089-pasarela-trazar
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 y 11; caminos, regla 9 · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [ ] Con la subherramienta Pasarela, el clic y Enter dibujan y confirman un trazo de pasarela. Test antes.
- [ ] El imán engancha también con Pasarela. Test antes.
- [ ] `controls.jsonc`: el perfil `roads_footbridge` incluye el contexto `draw`.
- [ ] Un trazo de pasarela tiene dos puntos y es recto: el segundo clic lo termina y no admite curvas (interfaz, regla 11: «se marcan sus dos extremos con dos clics»). La 110 solo da altura a los dos extremos, así que un punto intermedio quedaría a ras del suelo. Test antes.
- [ ] Captura (la revisa el usuario), con semilla: el plano de una pasarela sobre un cauce, antes de confirmar.

## [PREGUNTA: aplicada la recomendada]
Sin guías de alineación en Pasarela (fila PA1 de la épica): quedan para cuando las haya en Trazar.

## Archivos (3)
`src/Presentation/Tools/RoadToolInput.cs`, `RoadMagnetCursor.cs`, `data/game/controls/controls.jsonc`.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
