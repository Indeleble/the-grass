# Historia 016c: El fantasma de la acequia, ya recortado en la orilla

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, regla 32
> **Estado**: Hecha (2027-01-01)
> **Capa**: Presentación
> **Tipo**: Visual (con lógica en Presentation)
> **Estimación**: M
> **Rama**: sesion/r1287-016c
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1287-016c: implementada; faltan las capturas y la medida en el valle)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md).
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), regla 32 («Boca»: el fantasma ya lo muestra recortado, y partido en dos si cruza el hueco); base (aprobada), regla 11 (la forma que crearía el clic).
**Pruebas**: CE-97 (fantasma y simulación, las mismas caras).
**Requisitos**: TR-trazado-009 y TR-trazado-010.
**ADR**: ADR-0016 (aprobado), D7.
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de `PlanDrawing`

### Qué hay hoy (leído en el código, `cbe7fc801`)
- El fantasma del terreno (`TrenchSight.TakeGhost`) es solo geometría. El de acequias depende del terreno: dónde se corta lo sabe el evaluador, así que hay que preguntarle por el plano con el punto del cursor añadido.
- `DitchPlanController` tiene dos consultas (la vista y la confirmación), cada una con su ejecutor. Esta necesita la suya.

## Criterios de aceptación
- [x] Test antes (aserción que falla: el fantasma hacia una zanja llega hasta el cursor y no se para en la orilla): con un punto en tierra y el cursor dentro de una zanja, el fantasma acaba en la orilla; con el cursor al otro lado, son dos franjas. — `WithTheCursorInATrench_TheGhostStopsAtTheShore`, `WithTheCursorBeyondATrench_TheGhostIsTwoBands`
- [x] El fantasma y el clic en ese mismo sitio dan las mismas acequias, con sus clases. — `TheGhost_AndTheClickThere_GiveTheSameDitchesWithTheirClasses`, `AfterTheSizeChanged_TheGhostIsCutAsTheClickWouldCutIt`
- [x] Una sola consulta en vuelo: al mover el cursor se queda la última posición. Mientras llega la respuesta se ve la franja sin recortar y sin clase. La región del cursor se declara antes de preguntar. — `OnlyOneQueryIsInFlight_…`, `WhileTheAnswerIsNotHere_…`, `TheRegionOfTheCursor_IsDeclaredBeforeAsking`, `GroundDugWhileAQueryRuns_…`
- [x] Lo que se añade al plano es una lista de partes, rectas o arcos, no solo un punto recto: la 016f pasará curvas sin tocar `DitchGhost.cs`. — `TheGhost_TakesAListOfParts_LinesOrArcs`
- [x] Mover el cursor no cambia el plano ni su versión, ni añade pasos de deshacer. — `MovingTheCursor_ChangesNeitherThePlanNorItsSteps`
- [x] Sin trazo en curso, con el cursor fuera del suelo o sobre la interfaz, no hay fantasma ni consultas. — `WithoutAStrokeOrACursorOrTheTool_…`, `WhenTheCursorLeaves_TheGhostGoes`; la interfaz, en `DitchToolNode.PointerOverGround` (sin test, presentación)
- [ ] Medido en el valle con un plano de 10 trazos: el hilo principal no gasta más de 1 ms por fotograma en el fantasma `[PREGUNTA: aplicada la recomendada: 1 ms, sin presupuesto aprobado propio]`.

### Capturas (las revisa el usuario)
1. El cursor dentro del río: el fantasma parado en la orilla.
2. El cursor al otro lado de una zanja: el fantasma partido en dos.

## Archivos
Producción: 6 (≤ 6).
- src/Presentation/Tools/DitchGhost.cs (nuevo: el plano con el punto del cursor, su consulta y su respuesta)
- src/Presentation/Tools/DitchPlanController.cs (armar un plano con un punto de más y declarar su región)
- src/Presentation/Tools/DitchToolFeed.cs
- src/Presentation/Tools/DitchSight.cs
- src/Game/Tools/DitchToolNode.cs
- src/Presentation/Tools/ToolPlan.cs (`StrokesAfter`: lo que dejaría el clic, con sus rechazos y su corte, sin tocar el plano; no estaba previsto: es el mismo código del clic y duplicarlo fuera las separaría)

Tests: `tests/Presentation.Tests/Tools/DitchGhostTests.cs` (nuevo) y `DitchPlanControllerHarness.cs` y `DitchSightTests.cs` (solo visibilidad de dos ayudas).

## Fuera de alcance
- El fantasma de una curva (016f), el imán y las guías (regla 30).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 016b.
- Desbloquea: 016f y 016g.
- En serie con: 015e y 015h (`DitchPlanController.cs`) y 016d a 016f.

## Evidencias
**Tipo**: Visual · **Exigido**: tests de lo que vive en Presentation, con el test antes, la medida y las dos capturas.
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchGhostTests"`, con un fantasma solo geométrico: 13 de 17 fallan. El del criterio:
```
DitchGhostTests.WithTheCursorInATrench_TheGhostStopsAtTheShore
Assert.Equal() Failure: Values differ
Expected: 50000
Actual:   51000
```
**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Presentation 4058 pasan, Simulation 12341 pasan y 1 omitido, 0 fallan; build sin warnings; `dotnet format --verify-no-changes` limpio. No se toca `Simulation`, `data/` ni el hash: sin lentas ni SimCli.
**Medida**: en el mapa de pruebas de Presentation (64×64 celdas), en Release, con 10 trazos: lo que hace el hilo principal al mover el cursor (trazos, región, plano y captura) cuesta 0,14 ms de mediana y 0,17 ms p95 (máximo 1,7 ms en 400 movimientos, sin descartar el calentamiento). **No se ha medido en el valle** ni incluye la subida de la malla: pendiente de la principal, junto con las capturas.

**Revisión de la principal** (2027-01-01): `production/informes/revisiones/previa-r1287-016c.md`, aprobada; el usuario acepta `ToolPlan.cs` como sexto archivo. La medida en el valle y el parpadeo se miran en la 016g.
**Capturas**: pendientes, las toma la principal (1: cursor dentro del río; 2: cursor al otro lado de una zanja). Mirar además: si al mover el cursor parpadea la franja sin recortar antes de la recortada (es lo que pide el criterio), y que la franja del trazo en curso no se vea doble.

### Decisiones propias
- Mientras hay fantasma, la franja del trazo en curso la dibuja él (no dos veces); sus marcas siguen.
- El fantasma es el trazo en curso entero como lo dejaría el clic, no solo la parte nueva: las clases y la toma son del trazo entero.
- Un cambio de terreno mientras hay respuesta en vista la mantiene hasta que llega la nueva.
- La boca se recorta con 1 mm de redondeo (el del evaluador).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Revisión de código
Pendiente de la principal.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas. Panel en ingles solo probado por tests.
