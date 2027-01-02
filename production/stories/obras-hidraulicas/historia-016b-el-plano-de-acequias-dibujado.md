# Historia 016b: El plano de acequias dice qué se puede excavar y por qué no

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 27, 29 y 32
> **Estado**: Hecha (2027-01-02)
> **Capa**: Presentación
> **Tipo**: Visual (con lógica en Presentation)
> **Estimación**: M
> **Rama**: sesion/r1278-016b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1278: implementada; capturas pendientes)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). La 016a dibuja una franja neutra; aquí lleva su clase y sus motivos.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 27, 29 y 32; base (aprobada), reglas 3, 4, 7 y 8 y «Requisitos visuales y sonoros» (sin rejilla, D37).
**Pruebas**: CE-07 (la vista va a la diferencia), CE-09 y CE-97 (la banda, no la escalera).
**Requisitos**: TR-trazado-009 y TR-trazado-010.
**ADR**: ADR-0016, ADR-0017 y ADR-0027, aprobados.
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de `PlanDrawing`, `TrenchOverlay` y `QueuedPlanMarks`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `TrenchSight` y `TrenchMarks` son el modelo, pero están atados a los tipos y textos del terreno.
- `DitchPlanController.Detail` da una entrada por acequia, no por trazo: `Stroke` ya viene recortado en la orilla y con los arcos abiertos, y `Source` dice de qué trazo dibujado sale.
- `ProblemView` y `QueuedPlanMarks` sirven sin cambios. `ProblemView` se puede llamar desde el nodo: no hace falta `ValleyView`.

## Criterios de aceptación
- [x] Test antes (aserción que falla: la marca de un trazo no construible sale sin clase): una marca por acequia de la respuesta, con su clase y el texto de cada motivo (`DitchRejectionTexts`). Un trazo que cruza una zanja da dos marcas con un hueco entre ellas. — `DitchSightTests.EachDitch_HasAMark…`, `AStrokeAcrossATrench…`, `APlanThatDigsNothing…`
- [x] Mientras se calcula, se ven los trazos dibujados sin clase y con «calculando»; una respuesta de otra versión no se usa. Sin cambios no se vuelve a pedir la malla. — `DitchSightTests.WhileItCalculates…`, `AnAnswerOfAnotherVersion…`, `AFrameWithNothingNew…`
- [x] La franja tiene el ancho de cada acequia y va por el trazo, no por las celdas. — `DitchSightTests.TheBand_IsAsWideAsEachDitch`, `TheBandOfAnArc…`, `AnAdjustedDitch…`
- [x] Junto al cursor, ancho, hondo y pendiente («0,5 × 0,5 m · 0 %»), y la toma solo si no es igual al hondo; con coma o punto según el idioma. — `DitchSightTests.NextToTheCursor…`, `WithTheToolClosed…`; verlo en pantalla, con las capturas
- [x] Al confirmar con un problema, la vista vuela a él (CE-07). El plano confirmado en pausa se ve «en cola» hasta aplicarse, también con otra herramienta abierta. — `DitchSightTests.AConfirmedPlan_GivesTheAxis…` y los de `ProblemView`; el vuelo y la marca en el mundo están montados en `DitchToolNode`, sin probar en el juego
- [x] Con otra herramienta abierta, el plano se ve tenue y sin textos de motivo; sin ninguna, no se ve (base, regla 7). — `DitchSightTests.WithAnotherToolOpen…`, `WithNoToolOpen…`
- [x] Ni el plano ni el panel dicen si el agua va a entrar o a salir (regla 29). — por lectura: solo se escriben los motivos de `DitchRejectionTexts`, «calculando», «pendiente», «en cola» y las medidas

### Capturas (las revisa el usuario)
1. Un trazo construible y otro que pisa un camino, con su motivo escrito.
2. Un trazo que cruza una zanja: dos franjas con el hueco en medio.
3. Una acequia de 0,2 m vista a 40 m: la franja se distingue. Hasta la 016d, el ancho se pone desde el MCP.
4. En pausa, un plano confirmado con su marca «en cola».
5. Un plano que cae entero dentro de una zanja: el texto «El plano no excava ninguna acequia nueva» se entiende (pregunta de la 015).

## Archivos
Producción: 5 (≤ 5, con el del `refactor` que pidió la revisión de la 016a).
- src/Presentation/Tools/DitchSight.cs (nuevo: marcas, piezas y texto del cursor; se lleva la franja neutra de la 016a)
- src/Presentation/Tools/DitchToolFeed.cs (da el detalle, el resultado de confirmar y los ejes en cola)
- src/Game/Tools/DitchToolNode.cs
- src/Game/Valley/ValleyTools.cs
- src/Game/Valley/ValleyDitchTool.cs (nuevo: el montaje de acequias; formato de cantidades y vuelo de la cámara)

Tests: `tests/Presentation.Tests/Tools/DitchSightTests.cs` (nuevo) y `DitchToolFeedTests.cs`.

## Fuera de alcance
- El fantasma (016c) y el perfil dibujado (CA-28 y regla 36; fuera de lo jugable mínimo, ver la 014).
- La nota `tramo_bajo_agua` y retirar una orden en cola durante la pausa (CE-91): sin historia; las decide la principal.

## Preguntas abiertas
- `[PREGUNTA: aplicada la recomendada]` (de la 015) Si al revalidar han cambiado las caras de una acequia, aunque la clase sea la misma, no se envía y el panel dice que el plano ha cambiado. Aquí se ve por primera vez: si molesta al jugar, historia de arreglo.

- `[PREGUNTA: aplicada la recomendada]` La toma junto al cursor se escribe «↓ 0,55 m»: sin texto propio, porque la clave en `data/locale/en` y `es` daba 7 archivos de producción. Alternativa: la clave «toma {hondo}» con los botones de la toma (016d).
- `[PREGUNTA: aplicada la recomendada]` Si la consulta falla, se dice «consulta fallida» como en el terreno; no tiene test propio.
- **Franja «fina y a puntos» de la 016a.** A puntos: era el patrón de la clase sin evaluar (`PlanMaterials`), porque la 016a no ponía clase; con clase, una acequia construible sale lisa. Fina: es su ancho real (0,5 m). El contorno grueso a lo lejos (base, «Patrones a escala de pantalla») no lo tiene ninguna herramienta (`PlanDrawing` traza el borde a 1 px) y no es de esta historia. Decidir al ver la captura 3.

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 016a.
- Desbloquea: 016c, 016g y la compuerta (AR1 de [acequias-que-riegan](../../epics/acequias-que-riegan.md)).
- En serie con: 016c a 016f (comparten `DitchToolNode.cs` o `ValleyTools.cs`).

## Evidencias
**Tipo**: Visual · **Exigido**: tests de lo que vive en Presentation, con el test antes, y las cinco capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchSight|FullyQualifiedName~DitchToolFeed" -m:1`, con `DitchSight` en firmas (dibuja la franja neutra de la 016a): 11 fallan y 20 pasan. Entre ellas:
- `DitchSightTests.EachDitch_HasAMarkWithItsClassAndTheTextOfEachReason`: `Expected [Buildable, NotBuildable] · Actual []`.
- `AStrokeAcrossATrench_GivesTwoMarksWithAGapBetweenThem`: `Expected 2 · Actual 0`.
- `NextToTheCursor_…`: `Expected "0.5 × 0.5 m · 0 %" · Actual null`.
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4009 y Simulation 12321 en verde (1 omitida). `dotnet build` sin avisos y `dotnet format --verify-no-changes` limpio. Ni datos ni simulación cambian: sin lentas ni hash. `comprobar-deuda.ps1 -Rama`: nada.
**Commits**: refactor `f5dbf37ae`, test `2909d4612`, feat `2ddc05c84`; `refactor` `dc844b5c6` (solo tres `using` sin uso; build y los 31 tests de acequias repetidos en verde).
**Capturas**: pendientes, las toma la principal (las cinco). No se ha probado en el juego.

## Revisión de código
Revisión de la principal en `production/informes/revisiones/previa-r1278-016b.md` (solo dibujo): aprobada, 0 hallazgos. Probado en el juego (2027-01-01): línea lisa al poder construirse, medidas junto al cursor y motivo en rojo al repetir el trazo; sin probar el plano ajustado, el atenuado ni el cambio de idioma.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Capturas vistas y aceptadas por el usuario (2027-01-02, todo bien), incluida la curva cerrada; la sombra dentada queda en obras 067
