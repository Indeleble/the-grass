# Historia 048: El modo curva en el valle: teclas, límites y «volver»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí (usuario, 2026-12-24: «incluirlo»)
> **Estado**: En curso (2026-12-27)
> **Rama**: sesion/r1039-048
> **Capa**: Presentación
> **Tipo**: Integración
> **Estimación**: S
> **Última actualización**: 2026-12-25

## Contexto
**Origen**: análisis `analisis-caminos-2026-12-19.md` (giros con curva). **Partida el 2026-12-25** (con el panel y la marca junto al cursor eran 7 archivos): lo que se ve es la [048b](historia-048b-el-modo-curva-en-el-panel-y-el-cursor.md). El arco hasta el cursor es la [051c](historia-051c-el-fantasma-dibuja-el-arco.md).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2b y 2c; `interfaz/camara-y-controles` (aprobada), regla 19 («M: modo en planta · X: curva de tres puntos») · **ADR**: ADR-0011 (aprobado)

## Criterios de aceptación
- [ ] CA-H048-1: `controls.jsonc` añade al contexto `draw` las acciones del modo en planta (M) y de la curva de tres puntos (X). M alterna recto y curva; X, en curva, alterna tangente y tres puntos.
- [ ] CA-H048-5: `RoadToolInput` recibe los límites de curva (`CurveLimits` con radio mínimo, tolerancia y alcance máximo, de las reglas de la partida); sin ellos el modo curva no se ofrece.
- [ ] CA-H048-6 (previa r1025 de la geometría 025): una curva que se sale de los límites del mapa no se ofrece ni se confirma. El alcance máximo solo acota el punto de partición y el arco puede alejarse hasta 1,41 veces ese valor.
- [ ] CA-H048-3 (tecla): Esc o clic derecho llaman primero a `RoadToolInput.TryCancelGesture()` y solo sin gesto siguen la cadena de «volver».

## Archivos (3; 4 con `DialogInputGuard.cs`)
`data/game/controls/controls.jsonc`, `src/Game/Tools/RoadToolNode.cs`, `src/Game/Valley/ValleyView.cs` (hoy pasa `selector.Back` al guardián del diálogo, `:194`).

## Dependencias
051. En serie por `ValleyView.cs` con 038.

## Evidencias
**Exigido**: captura (cableado en `Game`); si el orden de «volver» se resuelve en `Presentation`, su test antes.
**Fallo inicial** (firmas vacías; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadCurveValleyTests" -m:1`: 11 con error, 3 superados, que son los controles de «no pasa nada»):
- `ACurveThatLeavesTheMapPlacesNothing` (4 casos) y `AnArcOpenedOffTheMapPlacesNothing`: `Assert.Equal()`, esperado 2, real 3.
- `TheLimitsAreThoseOfTheRoadAndTheReachThatOfTheMap`: esperado `MinRadiusMm = 3000, ToleranceMm = 1, MaxReachMm = 56569`, real `0, 0, (nulo)`.
- `TheKeyMAlternatesStraightAndCurve` y `TheKeyXAlternatesTheTwoCurvesOnlyInCurveMode`: `Assert.True()`, real `False`.
- `BackDropsTheGestureBeforeAnythingElse` (Esc y clic derecho): `Assert.Single()`, la colección está vacía.

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
