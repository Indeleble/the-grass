# Historia 100: Cambiar el ancho o la profundidad solo afecta a lo que se dibuja después (el plano)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-27)
> **Rama**: sesion/r922-100
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24 (r743, corregida: la versión anterior cambiaba el trazo en curso entero; previa r745: estado intermedio sin la 100b, corte solo lineal, fuente del valor y rehacer tras Esc)

## Decisión tomada (usuario, 2026-12-24)
Pregunta: «Si cambias el ancho o la profundidad a mitad de una zanja, ¿cambia toda la zanja o solo lo que dibujes a partir de ahí?» Respuesta: **«Solo lo nuevo»**. Cambiar la opción con un trazo en curso no toca los puntos ya puestos: ese trazo termina en su último punto y empieza otro desde ahí con los valores nuevos. No es `[PREGUNTA]`.

Parte 2 de 3: aquí, el plano guarda el valor de cada trazo y lo parte; la 099 es el puerto en la simulación y la **100b** lleva esos valores a la consulta, al comando y al dibujo.

**La 100 sola deja el juego en un estado intermedio incorrecto** (previa r745, M3): el corte cambia `Strokes`, y `PlanConfirmation.StrokesSeen` (`PlanConfirmation.cs:167-171`) alimenta ya la consulta, el comando y el dibujo. Con la 100 integrada y la 100b no, P1, P2, ensanchar, P3 da dos partes y dos marcas, las dos con el ancho vigente (también lo ya puesto); en ladera el segundo trazo mide su fondo desde P2 (`TerraformingPlanEvaluator.cs:210`) y se excava otra cosa; en un quiebro se pierde la cuña exterior. Por eso **la 100 y la 100b se integran juntas, o seguidas sin capturas ni partida entre medias**: lo recomendado es encadenarlas en la misma sesión y rama («Cadenas de historias»), y la principal no reparte ni cierra nada visual de terreno entre una y otra.

## Cómo se parte el trazo (decidido aquí)
- El trazo en curso tiene **su** ancho y profundidad (`Size`), fijados al poner su segundo punto (su primer tramo). Con un solo punto aún no tiene nada dibujado y no fija nada.
- Cambiar la opción es el paso de hoy (`OptionAdjusted`): no toca el contenido del plano. **El corte ocurre en el clic siguiente**: si el trazo en curso tiene dos o más puntos y su `Size` no es el vigente, ese clic termina el trazo en su último punto (queda entre los terminados con su `Size`) y empieza otro con ese mismo punto y el punto nuevo, con el valor vigente. Es un solo paso de deshacer.
- **Esta historia corta solo la zanja lineal** (lo decidido por el usuario: ancho y profundidad). El plano corta solo si la herramienta le da un valor (`Size`); sin valor no corta nunca.
- **De dónde sale el valor.** El plano lo recibe de una fuente que puede faltar (caminos): sin fuente no hay `Size` ni corte. La única fuente es `TrenchOptions`.
- **El paso guarda su valor.** El paso de punto que fija el `Size` o corta guarda, al crearse, el valor con que se creó; deshacerlo y rehacerlo vuelve a aplicar ese valor, no el vigente en ese momento.
- Por qué en el clic y no al cambiar la opción: así nunca existe un trazo de un solo punto creado por el cambio (ensanchar dos veces, ensanchar y volver, ensanchar y confirmar o salir no dejan nada), y cambiar y deshacer el cambio no parte nada. Lo que el jugador ve es lo mismo: lo ya puesto no cambia y el tramo hasta el cursor va con el valor nuevo.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2 (Esc deshace el último punto), 6 (pasos y «una opción se aplica a lo que se dibuja desde ese momento») y 9.
**Requisitos**: TR-trazado-008 (lógica de presentación probada sin Godot).
**ADR**: ADR-0016 (aprobado), D2 (trazos del plano).
**Ensamblados**: Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `9c472de5`)
- `PlanStroke` (`PlanStroke.cs:27-64`) guarda puntos, anclas y tramos; se compara por referencia. `PlanContent` (`:67-113`) lleva el trazo en curso y `Load`/`ClearCurrent`/`CurrentStroke()`.
- `ToolPlan.Place` (`ToolPlan.cs:178-187`) hace un `PointPlaced`; `Adjust` (`:132-144`) un `OptionAdjusted` si el plano tiene contenido.
- `PlanHistory.UndoLastPoint` (`PlanHistory.cs:103-104`) deshace el último `PointPlaced` o `StrokeReopened` aunque haya pasos detrás (Esc, regla 2). `StrokeFinished` (`:40-58`) no guarda un trazo de un solo punto.
- `TrenchOptions` (`TrenchOptions.cs`) guarda un ancho y una profundidad y llama a `ToolPlan.Adjust`.

## Criterios de aceptación
Notación: P1, P2… son clics; 2 m y 4 m, anchos; la profundidad sigue las mismas reglas (un test por cada una donde se indica).
- [x] CA-H100-1 (`ToolPlanTests`, el corte): P1, P2 con 2 m; ensanchar a 4 m; P3. Queda un trazo terminado (P1, P2) con `Size` de 2 m y el trazo en curso (P2, P3) con `Size` de 4 m. Antes de P3, tras ensanchar: ningún trazo terminado y el trazo en curso sigue siendo (P1, P2) con 2 m. Lo mismo ahondando. Test antes que el cambio (firmas que compilen primero; aserción que falla: hay un trazo terminado con 2 m).
- [x] CA-H100-2 (sin corte): con el mismo valor, P3 se añade al trazo en curso (ningún trazo terminado). Ensanchar a 4 m y estrechar a 2 m antes de P3: tampoco hay corte, y quedan los dos pasos de opción.
- [x] CA-H100-3 (un solo punto): P1 con 2 m; ensanchar a 4 m; P2. Queda un trazo en curso (P1, P2) con 4 m y ningún trazo terminado. Ninguna secuencia de cambios de opción, sola o seguida de `FinishStroke`, añade un trazo de menos de dos puntos a `Strokes`.
- [x] CA-H100-4 (terminar): `FinishStroke` deja el trazo con el `Size` que tenía en curso, no con el vigente: P1, P2 con 2 m; ensanchar; terminar → el trazo terminado tiene 2 m. Ensanchar o ahondar después no cambia el `Size` de ningún trazo terminado.
- [x] CA-H100-5 (deshacer, regla 6): tras CA-H100-1 hay cuatro pasos (P1, P2, opción, P3). Deshacer una vez: ningún trazo terminado, en curso (P1, P2) con 2 m, opción en 4 m. Otra: opción en 2 m. Rehacer dos veces: el estado de CA-H100-1, con los mismos puntos y valores. Un paso nuevo tras deshacer borra lo rehacible, como hoy.
- [x] CA-H100-6 (Esc, regla 2): tras CA-H100-1, `TryStepBack(true)` deshace el corte entero: vuelve (P1, P2) con 2 m en curso, sin trazos terminados y con la opción en 4 m; otro Esc quita P2. Con un plano devuelto (`Return`) después de P3, Esc sigue deshaciendo el corte y no toca los trazos devueltos.
- [x] CA-H100-7 (deshacer «terminar trazo»): el trazo vuelve a estar en curso con su `Size`, no con el vigente; si la opción es otra, el clic siguiente corta como en CA-H100-1. Rehacer lo devuelve terminado con su valor.
- [x] CA-H100-8: `PlanStroke.Reversed()` conserva `Size`. `ToolPlan.Return` devuelve los trazos con el `Size` que traen.
- [x] CA-H100-9 (caminos): un `ToolPlan` al que ninguna herramienta da valores no corta nunca y sus trazos llevan `Size` nulo; `ToolPlanTests`, `PlanArcsAndAnchorsTests` y los de `Reopen` siguen en verde sin tocar aserciones. `PlaceArc` no cambia.
- [x] CA-H100-10 (`TrenchOptionsTests`): `TrenchOptions` da al plano el valor vigente (se registra como fuente en su constructor); en el límite no hay paso ni corte (como hoy).
- [x] CA-H100-11 (rehacer tras Esc; el paso guarda su valor): tras CA-H100-6 completo (Esc, Esc: queda P1 en curso, la opción en 4 m y, por delante de lo rehacible, P2 y el corte), (a) rehacer, rehacer devuelve el estado de CA-H100-1: (P1, P2) terminado con **2 m**, no con el vigente, y (P2, P3) en curso con 4 m; (b) en vez de rehacer, un P2 nuevo: el trazo en curso (P1, P2) nace con 4 m, sin trazos terminados, y lo rehacible se borra. Dos tests.

## Archivos
Producción: 4 (≤ 5), contados contra `9c472de5`.
- src/Presentation/Tools/PlanStroke.cs (`Size` opcional en `PlanStroke`, que conserva `Reversed`; el del trazo en curso en `PlanContent`: `Load`, `ClearCurrent`, `CurrentStroke`)
- src/Presentation/Tools/PlanHistory.cs (el paso de punto que fija el valor o corta, con su vuelta atrás; `UndoLastPoint` lo reconoce)
- src/Presentation/Tools/ToolPlan.cs (`Place` decide entre añadir y cortar con el valor que le da la herramienta)
- src/Presentation/Tools/TrenchOptions.cs (da el valor vigente al plano; sin tocar `ValleyView.cs`)
Si hiciera falta `ValleyView.cs` o `TerrainPlanController.cs`: parar y consultar (el controlador es de la 100b).
Tests: `ToolPlanTests.cs`, `TrenchOptionsTests.cs` (y `PlanHistory`, si tiene los suyos).

## Fuera de alcance
- Que la consulta, el comando, el plano devuelto, la región y el dibujo usen el valor de cada trazo: **100b**.
- Seleccionar un trazo de terreno y cambiarle el ancho o la profundidad (regla 15): sin historia aún; lo propone la principal en la épica.
- Reabrir un trazo de terreno (`ToolPlan.Reopen` solo lo usa caminos; conserva `Size` por CA-H100-8).

## Dependencias
No depende de la 099 (`Size` es un tipo de Presentation): puede ir en paralelo con ella. En serie con cualquier historia de caminos que toque `PlanHistory.cs` o `PlanStroke.cs` (comprobarlo al repartir). No toca `TerrainPlanController.cs`, `TrenchSight.cs`, `TrenchMarks.cs` ni `TerrainToolNode.cs`.
Desbloquea: 100b, que se integra junto a esta o justo después (ver arriba).
En serie con la 108 (`ToolPlan.cs`): si la 108 va antes, `TryStepBack(true)` de CA-H100-6 es `TryStepBack()`.
Repaso r788 contra `af97825f` (leído, sin ejecutar): los cuatro archivos están libres. Como la 100 sola deja el juego a medias, **no lanzarla mientras la 100b no pueda ir detrás** (su `TerrainPlanController.cs` lo reclama `r774-herramientas-105-104`).

## Deuda
Pasar `tools/comprobar-deuda.ps1` al empezar.

## Qué cambia en el hash, la huella y el soak
Hash y soak: nada (solo presentación; el soak no dibuja planos). El comando que envía el jugador sí cambia con la 100 sola (dos trazos donde había uno, con el ancho vigente en ambos): es el estado intermedio de arriba, que la 100b corrige.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests antes que el cambio.
**Fallo inicial** (con firmas que compilan y sin comportamiento): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolPlanTests|FullyQualifiedName~TrenchOptionsTests"` → 20 con error, 33 correctos. Por aserción, p. ej.:
- `ToolPlanTests.APointWithTheSameSize_GoesOnTheStroke`: `Expected: StrokeSize { WidthMm = 2000, Depth = 10000 }  Actual: null`.
- `TrenchOptionsTests.TheValuesInForce_SizeWhatIsDrawn`: `Assert.Single() Failure: The collection was empty` (no hay corte).
**Verde final** (`da9054fb8`): `dotnet build` 0 avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"` → Presentation 2794/2794, Simulation 10694 (1 omitida que ya lo estaba), 0 con error; lentas de `tests/Presentation.Tests` en `Tools`, en Release → 4/4. Deuda: `comprobar-deuda` sin deuda abierta en los archivos.

Criterios cubiertos (`ToolPlanTests.StrokeSizes.cs`, salvo CA-10): CA-1 `APointAfterANewSize_…`; CA-2 `APointWithTheSameSize_…`, `ANewSizeTakenBack…`; CA-3 `ANewSizeWithOnePoint_…`, `ChangingTheSizeAndFinishing_…`; CA-4 `AFinishedStroke_KeepsItsSize`; CA-5 `UndoAndRedo_WalkTheCut…`, `ANewStepAfterUndoingTheCut_…`; CA-6 `Escape_UndoesTheWholeCut_…`, `Escape_AfterAPlanCameBack_UndoesTheCut…`, `Escape_WithAPointAfterTheCut_…`; CA-7 `UndoingTheEndOfAStroke_…`; CA-8 `AStrokeReversedOrReturned_…`, `AReopenedStroke_…`; CA-9 `APlanWithoutSizes_NeverCuts` y las suites anteriores sin tocar aserciones; CA-10 `TrenchOptionsTests.TheValuesInForce_…`, `AChangeAtALimit_DoesNotCut`; CA-11 `RedoingAfterTwoEscapes_…`, `ANewPointAfterTwoEscapes_…`.

**Decisiones propias:** la fuente se registra con `ToolPlan.SizeStrokesWith`; el valor es `StrokeSize(WidthMm, Depth)` en `PlanStroke.Size`. Un arco (`PlaceArc`) en un plano con fuente cortaría igual que un punto (hoy el terreno no dibuja arcos).

**Deja a la 100b:** cada `PlanStroke` de `PlanConfirmation.StrokesSeen` y de `Queued` lleva ya su `Size` (nulo solo en un trazo de un punto, o sin fuente); consulta, comando, región y dibujo siguen usando el valor vigente.

## Revisión de código
Autorrevisión de la sesión sobre `da9054fb8` (no sustituye a la independiente, `previa-r922-100.md`). Sin defectos encontrados en esta historia: solo Presentation, sin números de diseño, test antes que el cambio, 4 archivos de producción. El estado intermedio de la consulta, el comando y el dibujo es el previsto y lo cierra la 100b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Cambia lo visible, pero en un estado intermedio que no se captura: la captura es la de la 100b, con las dos integradas. Esta historia no pasa a `Hecha` antes que la 100b.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
