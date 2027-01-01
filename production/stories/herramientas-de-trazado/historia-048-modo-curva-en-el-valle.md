# Historia 048: El modo curva en el valle: teclas, límites y «volver»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí (usuario, 2026-12-24: «incluirlo»)
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1039-048
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: análisis `analisis-caminos-2026-12-19.md` (giros con curva). **Partida el 2026-12-25** (con el panel y la marca junto al cursor eran 7 archivos): lo que se ve es la [048b](historia-048b-el-modo-curva-en-el-panel-y-el-cursor.md). El arco hasta el cursor es la [051c](historia-051c-el-fantasma-dibuja-el-arco.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2b y 2c; `interfaz/camara-y-controles` (aprobada), regla 19 («M: modo en planta · X: curva de tres puntos») · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [x] CA-H048-1: `controls.jsonc` añade al contexto `draw` las acciones del modo en planta (M) y de la curva de tres puntos (X). M alterna recto y curva; X, en curva, alterna tangente y tres puntos. Tests: `TheKeyMAlternatesStraightAndCurve`, `TheKeyXAlternatesTheTwoCurvesOnlyInCurveMode`, `TheKeysOfTheCurveActOnlyWhileDrawingRoads` (con los datos reales).
- [x] CA-H048-5: `RoadToolInput` recibe los límites de curva (`CurveLimits` con radio mínimo, tolerancia y alcance máximo, de las reglas de la partida); sin ellos el modo curva no se ofrece. Tests: `TheLimitsAreThoseOfTheRoadAndTheReachThatOfTheMap`, `WithoutCurvesTheKeyOfTheModeDoesNothing`.
- [x] CA-H048-6 (previa r1025 de la geometría 025): una curva que se sale de los límites del mapa no se ofrece ni se confirma. El alcance máximo solo acota el punto de partición y el arco puede alejarse hasta 1,41 veces ese valor. Tests: `ACurveThatLeavesTheMapPlacesNothing`, `ACurveThatTouchesTheEdgeIsPlaced`, `AnArcOpenedOffTheMapPlacesNothing`, `ARefusedEndKeepsTheGestureArmed`. El fantasma aún no dibuja arcos (051c).
- [x] CA-H048-3 (tecla): Esc o clic derecho llaman primero a `RoadToolInput.TryCancelGesture()` y solo sin gesto siguen la cadena de «volver». Test: `BackDropsTheGestureBeforeAnythingElse`. El cableado en `ValleyView` no se ha probado en el juego.

## Archivos (5)
`data/game/controls/controls.jsonc`, `src/Game/Tools/RoadToolNode.cs`, `src/Game/Valley/ValleyView.cs`, `src/Presentation/Tools/RoadToolInput.cs`, `src/Presentation/Tools/RoadCurves.cs` (nuevo). `DialogInputGuard.cs` no cambia: el orden de «volver» se compone en `ValleyView`. `ValleyTools.cs` no se toca (lo tiene otra sesión): las curvas llegan a `RoadToolNode` por una propiedad que pone `ValleyView`.

## Dependencias
051. En serie por `ValleyView.cs` con 038.

## Evidencias
**Exigido**: captura (cableado en `Game`); si el orden de «volver» se resuelve en `Presentation`, su test antes.
**Fallo inicial** (firmas vacías; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadCurveValleyTests" -m:1`: 11 con error, 3 superados, que son los controles de «no pasa nada»):
- `ACurveThatLeavesTheMapPlacesNothing` (4 casos) y `AnArcOpenedOffTheMapPlacesNothing`: `Assert.Equal()`, esperado 2, real 3.
- `TheLimitsAreThoseOfTheRoadAndTheReachThatOfTheMap`: esperado `MinRadiusMm = 3000, ToleranceMm = 1, MaxReachMm = 56569`, real `0, 0, (nulo)`.
- `TheKeyMAlternatesStraightAndCurve` y `TheKeyXAlternatesTheTwoCurvesOnlyInCurveMode`: `Assert.True()`, real `False`.
- `BackDropsTheGestureBeforeAnythingElse` (Esc y clic derecho): `Assert.Single()`, la colección está vacía.

**Verde final**:
- `dotnet build TheGrass.sln`: 0 advertencias, 0 errores. `dotnet format TheGrass.sln --verify-no-changes`: sin cambios.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 3330 superados; Simulation 11037 superados, 1 omitido; 0 con error.
- `RoadCurveValleyTests`: 14 superados (repetidos tras quitar dos `using`).
- Sin lentas: el único dato cambiado es `data/game/controls`, de presentación.
- `comprobar-deuda.ps1 -Rama`: sin deuda en lo tocado.
- **Captura: NO VERIFICADA.** `run_project` de godot-mcp-runtime pide confirmación y sin usuario se cancela; el juego no se ha arrancado.

**Qué debe mirar el usuario** (con la 048b y la 051c no hay todavía panel ni arco en el fantasma): en Trazar, M y luego clics ponen arcos; M vuelve a recto; X cambia a tres puntos; Esc y clic derecho sueltan primero el punto de control; una curva contra el borde del mapa no se pone.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El alcance máximo es la diagonal del mapa (sale de las medidas del mapa, de `data/`; no hay valor de diseño nuevo): ningún punto de partición dentro del mapa queda más lejos de su origen.
- [PREGUNTA: aplicada la recomendada] «Fuera del mapa» se mira en los vértices muestreados de los arcos, con los bordes dentro, como `RoadPlanEvaluator`.
- [PREGUNTA: aplicada la recomendada] Una curva fuera del mapa no pone nada y deja el gesto armado, como la que no tiene solución; sin mensaje.
- [PREGUNTA: aplicada la recomendada] Ids de las acciones: `plan_mode_toggle` y `curve_three_points_toggle`.
- Los límites son los del tipo de camino 0, el único que traza la herramienta.

## Revisión de código
Autorrevisión de la sesión (2026-12-27, commits `f3b363f21`..`1630dd5d9`); falta la independiente previa a integrar.
- Arquitectura: la lógica en `Presentation` (`RoadToolInput`, `RoadCurves`); `Game` solo reenvía. Sin números de diseño.
- Sin estado sin salida: M apaga la curva, Esc o clic derecho sueltan el gesto, y cambiar de sub-herramienta o salir también.
- TDD: test antes (fallo por aserción), después la implementación.
- Pendiente con destino: hasta la [048b](historia-048b-el-modo-curva-en-el-panel-y-el-cursor.md) no se ve qué modo está activo; hasta la [051c](historia-051c-el-fantasma-dibuja-el-arco.md) el fantasma y el aviso del imán son los de la recta aunque el clic ponga un arco. La 051c debe usar `CurveArea.Holds` para no ofrecer un arco fuera del mapa (CA-H048-6).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
