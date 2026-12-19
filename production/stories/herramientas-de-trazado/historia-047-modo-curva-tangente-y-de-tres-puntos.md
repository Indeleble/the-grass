# Historia 047: Modo curva: tangente y de tres puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida el 2026-12-19 en [050](historia-050-el-plano-guarda-arcos-y-anclas.md) (el plano guarda arcos y anclas, y deshace por clic) y [051](historia-051-modo-curva-opciones-y-gesto.md) (modo curva: opciones y gesto) tras el recuento real de la revisión previa (`previa-r413-historias-caminos.md`, hallazgo 1: 6 archivos, no 4). Esta ficha queda como índice y como fuente del recuento.
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M (las dos partes juntas)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19 (recuento real y corte)

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide giros con curva. La geometría ya está hecha (`CurveModes.FromTangent` y `CurveModes.ThreePoints`, `src/Simulation/Geometry/CurveModes.cs:16` y `:39`, geometría 004 Hecha) y `PublishedRoadPlanMode`/`RoadPlanMode` ya tienen `Curve`; pero la herramienta solo arma rectas (`RoadPlanAssembler.Assemble` pone `RoadPlanMode.Straight` en todo, `RoadPlanAssembler.cs:30`) y `PlanStroke` solo guarda puntos.
**Especificación**: `logistica/caminos` (aprobada), regla 2 «Curva» y «Radio mínimo»; `interfaz/herramientas-de-trazado` (aprobada), reglas 2, 2c, 6, 9 y 10; `pruebas.md` CU-03 y CU-05 (en curva tangente).
**ADR**: ADR-0016 (aprobado) D3.

## Recuento real contra el código (2026-12-19, `0f66c30e`): 6 archivos, más de 5 → se parte
1. `src/Presentation/Tools/ToolOptions.cs`: el modo en planta.
2. `src/Presentation/Tools/RoadToolInput.cs`: el clic en curva y el gesto armado de tres puntos.
3. `src/Presentation/Tools/PlanStroke.cs`: `PlanStroke` y `PlanContent` (`PlanStroke.cs:8-19`) solo guardan `Mm2`; hacen falta las primitivas.
4. `src/Presentation/Tools/RoadPlanAssembler.cs`: hoy crea `new Primitive[n]` (rectas) y `RoadPlanMode.Straight` (`:30,36-38`).
5. `src/Presentation/Tools/ToolPlan.cs`: los puntos entran por `PlacePoint(double, double)` (`:52`), que guarda un `Mm2` en `PlanContent.Current`; guardar un arco necesita su propia entrada.
6. `src/Presentation/Tools/PlanHistory.cs`: deshacer revierte un `PointPlaced` (`:16-18`) y `UndoLastPoint` busca el último `PointPlaced` (`:35-38`); «deshacer quita el arco entero» necesita un paso propio.
7. Además, `src/Presentation/Tools/PlanConfirmation.cs:157-160` (`StrokesSeen`) arma el trazo en curso desde `ToolPlan.CurrentStroke`, que son solo puntos: sin tocarlo, el trazo en curso perdería sus arcos y sus anclas en la consulta.
8. Y `src/Presentation/Tools/RoadPlanController.cs:157-185` (`ChunksOf`) declara la región por las cuerdas entre puntos: un arco con flecha grande sale de los trozos declarados.

**Corte**:
- **[050](historia-050-el-plano-guarda-arcos-y-anclas.md) — el plano guarda arcos y anclas** (5 archivos: 3, 4, 5, 6 y 7). Base común de esta historia y del imán (043): cada punto con su ancla y cada tramo con su primitiva, un paso de deshacer por clic, y el ensamblador que los manda.
- **[051](historia-051-modo-curva-opciones-y-gesto.md) — modo curva: opciones y gesto** (3 archivos: 1, 2 y 8), tras la 050.

Los criterios CA-H047-1 a 6 se reparten así: 1 y 3 → 051; 2 → 051 (la entrada del arco es de la 050); 4 → 051 (la marca de ajuste); 5 → 050; 6 → 050.

## Dependencias
- 050 depende de geometría 003, 004 y 005 (Hechas); 051 depende de 050.
- Desbloquea (por sus partes): 043 (anclas, por la 050) y 048 (por la 051).
