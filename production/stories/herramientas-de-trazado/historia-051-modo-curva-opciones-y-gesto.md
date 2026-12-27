# Historia 051: Modo curva: opciones, curva tangente y gesto de tres puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí (usuario, 2026-12-24: «incluirlo»)
> **Estado**: En curso (2026-12-27: geometría 025 integrada; la 050 está Hecha)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: segunda parte de la [047](historia-047-modo-curva-tangente-y-de-tres-puntos.md). La geometría está hecha (`CurveModes.FromTangent` y `ThreePoints`, `src/Simulation/Geometry/CurveModes.cs`); esta es su primera llamada desde la herramienta, por eso va detrás de [geometría 025](../geometria-compartida/historia-025-curvas-imposibles-y-limites-sin-validar.md).
**Recontada el 2026-12-25**: «un solo paso de deshacer» para dos arcos pide tocar `ToolPlan` y `PlanHistory` (`PointPlaced` es un punto por paso). El redondeo de quiebros (CA-H051-7) pasa a la [051b](historia-051b-los-quiebros-de-un-trazo-con-arcos.md).
**Especificación**: caminos (aprobada), regla 2 «Curva» y «Radio mínimo»; herramientas-de-trazado (aprobada), reglas 2, 2b, 2c, 9 y 10; `pruebas.md` CU-03 y CU-05 · **ADR**: ADR-0016 D3 (aprobado)

## Criterios de aceptación
- [ ] CA-H051-1: `ToolOptions` guarda el modo en planta de Trazar (recto o curva; en curva, tangente o tres puntos), lo recuerda mientras dura la partida y empieza en recto. `[PREGUNTA: aplicada la recomendada: el modo libre queda fuera; las acciones lo saltan]`
- [ ] CA-H051-2: en curva tangente, cada clic añade con `ToolPlan.PlaceArc` el arco de `CurveModes.FromTangent` desde el último punto con la tangente de salida del tramo anterior; sin tangente previa es una recta. `[PREGUNTA: aplicada la recomendada: la primera curva se hace con tres puntos]`
- [ ] CA-H051-3: en tres puntos, el primer clic tras el último punto arma el gesto (control) y el segundo pone el final con `CurveModes.ThreePoints`; uno o dos arcos, y un solo paso de deshacer; `TryCancelGesture()` suelta el gesto y devuelve verdadero; un clic sin punto bajo el cursor no lo completa. Sin solución no se pone nada.
- [ ] CA-H051-4: un arco más cerrado que el radio mínimo se guarda abierto al mínimo y marcado «ajustado».
- [ ] CA-H051-5: `RoadPlanController.ChunksOf` declara también los trozos por los que pasa un arco, no solo su cuerda.
- [ ] CA-H051-6: `RoadToolInput` recibe `CurveLimits` como parámetro opcional del constructor; sin ellos el modo curva no se ofrece y `RoadToolNode` compila sin cambios.

## Archivos (5)
`src/Presentation/Tools/ToolOptions.cs`, `RoadToolInput.cs`, `ToolPlan.cs`, `PlanHistory.cs`, `RoadPlanController.cs`.

## Fuera de alcance
Teclas y «volver» (048), panel (048b), quiebros rectos (051b), fantasma con arco (051c), modo libre.

## Dependencias
Geometría 025. Antes, la 068c (un quiebro junto a un arco). En serie por `ToolPlan.cs` con 110 y por `RoadToolInput.cs` con 111 y 051c.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (firmas vacías; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolInputCurveTests|FullyQualifiedName~Declare_HoldsTheChunksAnArcRunsThrough"`: 18 con error, 7 superados):
- `TheTangentCurveContinuesThePreviousPart`: `Assert.Equal()`, esperado `SagittaMm = 2928, IsArc = True`, real `SagittaMm = 0, IsArc = False`.
- `InThreePointsTheFirstClickArmsAndTheSecondEnds`: esperado `(30000,0), 1`, real `(null, 2)`.
- `TogglingTheCurveAlternatesStraightAndCurve`: `Assert.True()` falla.
- `Declare_HoldsTheChunksAnArcRunsThrough` (CA-H051-5) ya pasaba: `ChunksOf` muestrea el arco (`SpanCrosses.AxisOf`). Comprobado que detecta el fallo: con `stroke.Points` en vez del eje, `Assert.Contains()` no encuentra el trozo 13 (`[8, 9, 10]`); la mutación se deshizo.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
