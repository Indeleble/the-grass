# Historia 051c: El fantasma dibuja el arco que pondrá el clic

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1044-051c
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S-M
> **Origen**: la 048 suponía que la 046 ya daba el arco hasta el cursor; no: `PlanGhostCutter.CutWith` (`PlanGhost.cs`) añade siempre un tramo recto (`default(PlanSpan)`).
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 11 · **ADR**: ADR-0016 D6 (aprobado)

## Criterios de aceptación
- [ ] En curva tangente, el fantasma es el mismo arco, o dos, que pondrá el clic en ese punto.
- [ ] En tres puntos, sin control es una recta; con el gesto armado, los arcos hasta el cursor.
- [ ] Sin solución (justo detrás) no hay fantasma.
- [ ] El fantasma y el clic usan la misma función; en recto no cambia nada.
- [ ] Armar o soltar el gesto y cambiar de modo, con el cursor quieto, rehacen el fantasma: `ArmedControl` y el modo entran en `GhostInputs` (no cambian `ToolPlan.Version`; previa r1038 de la 051).
- [ ] Una curva que se sale del mapa no tiene fantasma, con el mismo `RoadCurves` (límites y `CurveArea.Holds`) que el clic (CA-H048-6, previa r1042 de la 048).

## Archivos (6)
`src/Presentation/Tools/RoadToolInput.cs`, `RoadMagnetCursor.cs`, `PlanMarkModel.cs`, `PlanGhost.cs`, `MagnetAnnouncement.cs` (añadido al arreglar la previa), `src/Game/Valley/ValleyTools.cs` (donde nace el fantasma; hoy `RoadCurves` solo llega a `RoadToolNode`).

## Dependencias
051. En serie por `PlanMarkModel.cs` con 041, y por `RoadToolInput.cs` con 111 y 048b.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~PlanGhostCurveTests"`): 11 de 11 fallan por aserción, con el fantasma siempre recto.
```
InTangentCurve_…(60000,50000): Assert.Equal sobre Stroke.Points: el fantasma es (…40000,30000)-(60000,50000), el clic pone arcos
InThreePoints_ArmingWithTheCursorStill_…: Assert.Equal() Failure: Expected: 2, Actual: 1
ACurveThatLeavesTheMap_HasNoGhost: Assert.Null() Failure: Value is not null
TheGhostIsThere_…(40500,31000): Assert.Equal() Failure: Expected: True, Actual: False
Con error: 11, Superado: 0
```
**Verde final** (2026-12-27): `PlanGhost*` 23 de 23 (11 de `PlanGhostCurveTests`); rápidas de `TheGrass.sln` en verde (Presentation 3341, Simulation 11037 y 1 omitida); build de la solución con 0 advertencias. La prueba de «tres puntos sin control» se corrigió en un commit de test posterior: el ensamblador redondea la esquina de un plano recto, así que se compara con el plano y no con sagita 0.

Matiz del fallo inicial (previa r1044): el caso «tres puntos sin control», con la prueba ya corregida, pasaría sin implementar nada; de los 11 fallos, 10 valen como prueba.

**Arreglos de la previa** (`previa-r1044-051c.md`): fallo inicial de `PlanGhostCurveTests` y `RoadMagnetCursorTests`, 10 de 52 por aserción (3 fantasmas sobre el último punto: `Assert.Null() Failure: Value is not null`; 7 anuncios: `Actual: MagnetAnnouncement { Join = Extend … }`). Los casos del final movido y del ancla conservada o perdida son de cobertura (hallazgo 3) y ya pasaban. Verde: `PlanGhost*`, `*Magnet*` y `RoadToolInput*`, 234 de 234; rápidas de `TheGrass.sln` en verde (Presentation 3352, Simulation 11037 y 1 omitida).
1. Sobre el último punto, sin gesto armado, no hay fantasma (tampoco en recto).
2. El anuncio solo sale si el clic puede unir: no en el último punto, no cuando el clic arma el control y, en curva, solo si los arcos acaban en el punto del imán. El cruce se busca sobre el eje de lo que se añade.
3. Comparados con el clic el final movido y el ancla; los dos casos cercanos exigen que no haya fantasma.
4. El eje del arco sale de `SpanCrosses.AxisOf` sobre el tramo añadido.

## Revisión de código
Autorrevisión de la sesión (2026-12-27); falta la independiente previa a integrar.
- Arquitectura: `Presentation` y el cableado de `ValleyTools`; el clic y el fantasma piden los arcos a la misma `CurveDrawing.FitTo`. Sin números de diseño.
- Regresión: en recto el fantasma añade el mismo tramo de siempre; los tests de `PlanGhostTests` no cambian.
- CA-5: armar o soltar entra en las entradas del cursor y del fantasma (`ArmedControl`); el cambio de modo sube además `ToolPlan.Version` a través de `ToolPlan.Adjust`.
- TDD: test antes que implementación.
- 6 archivos de producción; `RoadCurves` no se unifica en `RoadToolSetup` (la previa lo da por aceptable).
- Independiente previa (r1045): 4 hallazgos, arreglados en la rama; falta su repaso.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura y revisión por el usuario. (N/A: es la 048b)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041
