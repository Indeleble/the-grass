# Historia 051: Modo curva: opciones, curva tangente y gesto de tres puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí (usuario, 2026-12-24: «incluirlo»)
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1034-051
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
- [x] CA-H051-1: `ToolOptions` guarda el modo en planta de Trazar (recto o curva; en curva, tangente o tres puntos), lo recuerda mientras dura la partida y empieza en recto. `[PREGUNTA: aplicada la recomendada: el modo libre queda fuera; las acciones lo saltan]`
- [x] CA-H051-2: en curva tangente, cada clic añade con `ToolPlan.PlaceCurve` (el único camino para poner arcos; sustituye a `PlaceArc` de la 050 y conserva sus guardas) el arco de `CurveModes.FromTangent` desde el último punto con la tangente de salida del tramo anterior; sin tangente previa es una recta. `[PREGUNTA: aplicada la recomendada: la primera curva se hace con tres puntos]`
- [x] CA-H051-3: en tres puntos, el primer clic tras el último punto arma el gesto (control) y el segundo pone el final con `CurveModes.ThreePoints`; uno o dos arcos, y un solo paso de deshacer; `TryCancelGesture()` suelta el gesto y devuelve verdadero; un clic sin punto bajo el cursor no lo completa. Sin solución no se pone nada.
- [x] CA-H051-4: un arco más cerrado que el radio mínimo se guarda abierto al mínimo y marcado «ajustado».
- [x] CA-H051-5: `RoadPlanController.ChunksOf` declara también los trozos por los que pasa un arco, no solo su cuerda.
- [x] CA-H051-6: `RoadToolInput` recibe `CurveLimits` como parámetro opcional del constructor; sin ellos el modo curva no se ofrece y `RoadToolNode` compila sin cambios.

## Archivos (4)
`src/Presentation/Tools/ToolOptions.cs`, `RoadToolInput.cs`, `ToolPlan.cs`, `PlanHistory.cs`. `RoadPlanController.cs` no cambia: `ChunksOf` ya recorre el eje muestreado de los arcos (CA-H051-5, con test).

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

**Verde final**:
- `dotnet build`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3314 superados; Simulation 11037 superados, 1 omitido; 0 con error.
- `dotnet test tests/Presentation.Tests -c Release --filter "Category=Slow&FullyQualifiedName~Tools"`: 5 superados.
- Tests por criterio: `RoadToolInputCurveTests` (CA-1 a 4 y 6) y `RoadPlanControllerTests.Declare_HoldsTheChunksAnArcRunsThrough` (CA-5).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `RoadToolInput` ofrece `ToggleCurve()` y `ToggleThreePoints()` (para las teclas de la 048). Con puntos en el plano cada cambio es un paso de deshacer (regla 6); sin límites no actúan.
- [PREGUNTA: aplicada la recomendada] La forma de la curva (tangente o tres puntos) se recuerda al pasar a recto.
- [PREGUNTA: aplicada la recomendada] La separación mínima entre puntos se pide al final de la curva, no al punto donde se juntan sus dos arcos, que no lo pone ningún clic.
- [PREGUNTA: aplicada la recomendada] Sin solución, o con el final demasiado cerca, no se pone nada y el gesto sigue armado.
- [PREGUNTA: aplicada la recomendada] El punto de control no une nada: se toma aunque el imán pida acercar la vista, y con el gesto armado un clic en el último punto no confirma.
- [PREGUNTA: aplicada la recomendada] Intro y el doble clic sueltan el gesto; un plano que vuelve no lo suelta (regla 8).
- Un final que el radio mínimo ha movido pierde el anclaje del clic: ya no está sobre lo que se eligió.
- `CurveLimits.MaxReachMm` no se construye aquí: llega en los límites que da quien crea la herramienta (048).

## Revisión de código
Autorrevisión de la sesión (2026-12-27); falta la independiente previa a integrar.
- Arquitectura: solo `Presentation`; la geometría es la de `CurveModes`, sin copiarla. Sin números de diseño.
- Regresión: el modo recto pone los mismos puntos; el clic sin imán redondea con la misma función del plano.
- TDD: el commit de test va antes del de implementación. Los casos de doble clic, Intro, plano que vuelve y control desde lejos se añadieron después, en un commit de test propio, y pasaron a la primera.
- Pendiente con destino: el mensaje de la regla 2c por un clic sin punto (CA-H048-7, en la 048b).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
