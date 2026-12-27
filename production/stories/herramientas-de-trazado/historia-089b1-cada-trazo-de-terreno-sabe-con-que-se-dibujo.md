# Historia 089b1: Cada trazo de terreno sabe con qué se dibujó, y la cota del relleno

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`), bloque «Herramienta de terreno (H3)»
> **Estado**: Hecha (2026-12-27)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r962-089b1
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27 (r962: implementada)

## Contexto
**Origen**: al rehacer la 089b salen más de 5 archivos y se parte. Zanja y relleno comparten un `ToolPlan`, y hoy el plano no sabe con qué subherramienta se dibujó cada trazo: de ahí salen M8 y M10 (`previa-r743-fichas-rejilla.md`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 6, 9, 18 y 19; casos límite (área menor que `area_min_m2`). **Pruebas**: CA-58, CA-19 (con el área).
**Requisitos**: TR-trazado-010. **ADR**: ADR-0016 (aprobado), D2, D6 y D7.
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (`5ef472044`)
- `ToolPlan` tiene una sola fuente de valor (`SizeStrokesWith`, `ToolPlan.cs:38`), que `TrenchOptions` pone en su constructor (`TrenchOptions.cs:39`): con Rellenar, un trazo nacería con el ancho y la profundidad de la zanja y se cortaría al cambiarlos (`ToolPlan.cs:198-208`).
- `PlanStroke.Size` (`PlanStroke.cs:64`) viaja con el trazo al terminar, reabrir, deshacer y volver de la cola; la subherramienta, no.
- `StrokeFinished` solo descarta trazos de un punto (`PlanHistory.cs:75-93`).
- `PlacePoint` ya devuelve el id del motivo cuando no coloca (`ToolPlan.cs:59`).
- `min_area_m2` (4) y `height_step_m` (0,25) están en `data/game/tools/drawing.jsonc:38,51` y en `DrawingToolBinding.cs:20,27`; el código aún no usa `MinAreaM2`.
- `height_step_up` es RePág y `height_step_down` AvPág (`data/game/controls/controls.jsonc:167-168`).

## Criterios de aceptación
Los nombres son orientativos. El plano recibe una regla por subherramienta (de dónde sale el valor, si un cambio de valor corta el trazo y qué superficie mínima exige) y quién dice cuál está activa.
- [x] CA-H089b1-1 (el trazo recuerda): cada trazo guarda la subherramienta de su primer punto; la conservan terminar, reabrir, invertir, deshacer, rehacer y `Return`. Test antes (la firma compila y devuelve nulo; falla la igualdad con `SubTool.Fill`). Cubierto por `FillOptionsTests.AStroke_KeepsTheSubToolOfItsFirstPoint_ThroughEverythingThatMovesIt`.
- [x] CA-H089b1-2 (una sola clase): el plano dice de qué subherramienta es; vacío, de ninguna. Con contenido de una, `PlacePoint` desde otra que también dibuja no coloca nada, no añade paso y devuelve un id de motivo propio, constante, que la [092](historia-092-mensaje-del-clic-ignorado-en-terreno.md) convertirá en texto. Cubierto por `APlanWithContent_TakesNoPointOfAnotherSubTool`.
- [x] CA-H089b1-3 (**M8, resuelto**): zanja deshecha hasta vaciar el plano; con Rellenar, el clic coloca su vértice (y lo rehacible se borra, regla 6). Si en vez del clic se rehace, vuelve la zanja como zanja, con su ancho y su profundidad. Cubierto por `ATrenchUndoneToNothing_…` y `ATrenchUndoneAndRedoneWithFillChosen_…`.
- [x] CA-H089b1-4 (CA-H089b-100): un trazo de relleno no lleva el ancho ni la profundidad de la zanja, y cambiar la cota no lo corta (M4). La zanja sigue igual: los tests de `ToolPlanTests.StrokeSizes.cs` y `TrenchOptionsTests.cs` pasan sin tocar sus aserciones. Cubierto por `AFillStroke_HasNoSize_AndItsLevelNeverCutsIt`, `ToolPlanTests.StrokeSizes` y `TrenchOptionsTests`.
- [x] CA-H089b1-5 (cota inicial): el primer vértice de un plano vacío pone la cota en la del suelo bajo él, redondeada al centímetro. Es parte de ese paso: deshacerlo la quita y rehacerlo la devuelve. Las áreas siguientes del mismo plano empiezan con la cota en vigor `[PREGUNTA: aplicada la recomendada: así varias áreas quedan a ras]`. Cubierto por `TheFirstVertex_PutsTheLevelOfTheGround_…`, `UndoingTheFirstVertex_…`, `SteppingBackAVertex…`, `TheNextArea_…`.
- [x] CA-H089b1-6 (CA-58): desde 120,00 m, subir 3 veces da 120,75 m y bajar 3 veces vuelve a 120,00; cada cambio es un paso del plano (`ToolPlan.ChangeLevel`) que se deshace. Sin tope: lo imposible lo dice el evaluador. Cubierto por `RaisingThreeTimesAndLoweringThree_…` y `TheLevel_HasNoLimit`.
- [x] CA-H089b1-7 (a qué se aplica): la cota vale para el área en curso y las siguientes; al terminar un área, la suya queda fija. `[PREGUNTA: aplicada la recomendada: igual que el ancho de la zanja, decisión del usuario del 2026-12-24]` Cubierto por `TheNextArea_…` y `AReopenedArea_KeepsItsLevel`.
- [x] CA-H089b1-8 (teclas de la otra clase): con una zanja pendiente, subir o bajar la cota del relleno no cambia nada ni añade paso; con un relleno pendiente, tampoco ancho ni profundidad. Sin vértices, la cota no existe y subir o bajar no hace nada. Cubierto por `WithATrenchPending_…`, `WithAFillPending_…`, `WithoutVertices_…`.
- [x] CA-H089b1-9 (área mínima): al terminar, por cualquier vía, un área de menos de tres vértices o de menos de `min_area_m2` se descarta sin preguntar y deshacer la recupera; con 4 m² justos se queda. La superficie es la de la 089b0: una pajarita de 200 m² se queda. El plano expone la misma pregunta («¿se conservaría?») para que la 089b2 no evalúe lo que se va a descartar. Cubierto por `AnArea_IsKeptFromTheMinimumArea`, `AnAreaOfTwoVertices_…`, `ABowTie_IsKept`.
- [x] CA-H089b1-10: un plano sin reglas (caminos) no cambia: sus tests pasan sin tocarlos. Cubierto por los tests de `ToolPlanTests` en verde, sin tocar aserciones.

## Archivos
Producción: 5 (≤ 5); los cinco de la lista, sin ninguno más.
- src/Presentation/Tools/ToolPlan.cs (regla por subherramienta, clase del plano, clic rechazado)
- src/Presentation/Tools/PlanStroke.cs (la subherramienta del trazo y la regla)
- src/Presentation/Tools/PlanHistory.cs (primer punto con su cota; terminar un área)
- src/Presentation/Tools/TrenchOptions.cs (se registra solo para Excavar; no actúa sobre un relleno)
- src/Presentation/Tools/FillOptions.cs (nuevo: la cota, sus pasos y el área mínima; recibe la altura del suelo como función y da el ancho con que la 089b3 dibuja el primer lado, `min_stroke_width_m`)

Tests: `FillOptionsTests.cs` (nuevo), `ToolPlanTests.cs`, `ToolPlanTests.StrokeSizes.cs` y `TrenchOptionsTests.cs`, en `tests/Presentation.Tests/Tools/`.

## Fuera de alcance
Evaluar y confirmar (089b2), dibujar (089b3), montarlo en el valle (089b) y el texto del clic rechazado (092). En el juego no cambia nada todavía.

## Deuda
`comprobar-deuda.ps1` (r952): ninguna EXACTA ni CARPETA en `src/Presentation/Tools/`.

## Qué cambia en el hash, la huella y el soak
Nada. Sin soak.

## Dependencias
- Depende de: 089b0 (superficie). 100 y 100b, Hechas.
- En serie con: [110](historia-110-el-plano-admite-trazos-de-pasarela.md), que también hace que el trazo recuerde su clase (`PlanStroke.cs`, `ToolPlan.cs`; quien vaya segunda reutiliza lo de la primera), y 051 y 080.
- Desbloquea: 089b2.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~FillOptionsTests|FullyQualifiedName~ToolPlanTests|FullyQualifiedName~TrenchOptionsTests"`, con firmas sin comportamiento. Fallan los de `FillOptionsTests` por aserción:
- `AStroke_KeepsTheSubToolOfItsFirstPoint_ThroughEverythingThatMovesIt`: `Expected: Fill, Actual: null`.
- `AFillStroke_HasNoSize_AndItsLevelNeverCutsIt`: `Expected: null, Actual: StrokeSize { WidthMm = 2000, Depth = 10000 }`.
- `AnArea_IsKeptFromTheMinimumArea(1,999)`: `Expected: False, Actual: True`.
- `WithAFillPending_TheTrenchKeysDoNothing`: `Expected: (2000, 10000, 4), Actual: (4000, 12500, 6)`.
- `RaisingThreeTimesAndLoweringThree_…`: `Expected: 1207500, Actual: null`.
**Verde final** (2026-12-27): `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 3031 y Simulation 10776 pasan, 1 omitido, 0 fallan. Lentas de `Tools` en Release: 4 de 4. `dotnet format --verify-no-changes` sin avisos.

**Arreglos de `previa-r962-089b1.md`** (2026-12-27): fallo inicial en `FillOptionsTests.History.cs`: `Expected: 1200000, Actual: 900000` (área que vuelve, y vértice quitado bajo ella) y `Expected: 1300000, Actual: 1200000` (deshacer la cota tras reabrir). Los dos tests del hallazgo 3 son de cobertura y nacieron en verde. Verde final: rápidas de `TheGrass.sln`, Presentation 3036 y Simulation 10776 pasan, 1 omitido; `Presentation.Tests` entera, 3049; `dotnet format --verify-no-changes` sin avisos.

**Arreglo del hallazgo 4** (2026-12-27): fallo inicial en `FillOptionsTests.History.cs`: `Expected: 1200000, Actual: 900000` (escenario a) y `Expected: 900000, Actual: 1200000` (escenario b). `FillOptionsCombinationsTests` recorre todas las secuencias de acciones (vértice, área, terminar, plano devuelto, subir, reabrir, «volver», deshacer y rehacer), falló con 112 y sacó otro caso: descartar el área en curso bajo una devuelta dejaba su cota. Otro más, quitar una zanja bajo un relleno devuelto (`Expected: 1200000, Actual: null`), tiene test propio. Verde final: rápidas de `TheGrass.sln`, Presentation 3042 y Simulation 10776 pasan, 1 omitido, 0 fallan; `dotnet format --verify-no-changes` sin avisos.

## Decisiones propias
- La cota en vigor no se guarda: `PlanHistory` la calcula siempre con los pasos que siguen hechos, así que no depende del orden en que se quitaron otros. Sustituye a `PlanOption` y a las acciones de `FillOptions`.
- Descartar por pequeña el área en curso deja la misma cota que quitarla con «volver».
- El id del clic rechazado es `plan_of_another_sub_tool` (`ToolPlan.OtherSubToolReason`).
- Quién dice la subherramienta activa lo recibe `FillOptions` en su constructor, así el montaje (089b) no puede olvidarlo. Sin ella, vale la primera registrada (Excavar), que es lo de hoy.
- `ToolPlan.SizeStrokesWith` se sustituye por `ToolPlan.Register(StrokeRule)`. En `ToolPlanTests.StrokeSizes.cs` solo cambia esa línea de preparación.
- Reabrir un área terminada pone en vigor su cota, para que no cambie sola (CA-7).
- Un plano que vuelve a uno vacío pone en vigor la cota de su última área. Un cambio de cota cuyo vértice o reapertura se quitó con «volver» no hace nada al deshacerlo ni al rehacerlo por sí solo.
- Quitar con «volver» el primer vértice y rehacerlo devuelve la cota que tenía, aunque se hubiera cambiado después.
- No hay comprobación aparte de «menos de tres vértices»: su superficie es cero y `min_area_m2` es como mínimo 1.
- Con un plano de zanja no hay cota (`FillOptions.Level` es nulo).

## Revisión de código
Repaso propio de la sesión que la escribió (2026-12-27), **no independiente**: sin hallazgos. Falta la revisión previa independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no se ve hasta la 089b)
- [ ] /revisar-codigo aprobado.

**Decidido por el usuario el 2026-12-27:** las siete recomendadas del relleno (confirmar desde cualquier subherramienta; el plano rechazado avisa al momento y vuelve al terminar o descartar el relleno; no cambia de subherramienta; cada área conserva su altura; la siguiente empieza a la de la anterior; línea fina hasta el cursor tras el primer clic; escribir la cota, cuentagotas, rectángulo y muro, para después). Las `[PREGUNTA: aplicada la recomendada]` sobre ellas quedan resueltas.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-e.md (commit 56c23eaf5), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: el usuario acepta las capturas de 085, 096, 097, 101, 101b, 149, 149b, 152 (con Terreno abriendose en Excavar) y 089b, y aprueba cerrar el lote de 20 (2026-12-27)
