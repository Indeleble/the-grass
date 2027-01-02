# Historia 016f: Trazar acequias en curva

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Hecha (2027-01-02)
> **Capa**: Presentación
> **Tipo**: Integración (con captura)
> **Estimación**: M
> **Rama**: sesion/r1290-016f
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01 (r1290: implementada; faltan capturas y revisión)

## Contexto
**Origen**: partición de la [016](historia-016-trazar-una-acequia-en-el-valle.md). El jugador traza la acequia «como un camino»: también en curva.
**Especificación**: `interfaz/herramientas-de-trazado/extension.md` (aprobada), reglas 28 (modos recto y curva, tangente o de tres puntos) y 32 (radio mínimo; la malla sigue la curva); base (aprobada), reglas 2b, 2c y 10.
**Pruebas**: CE-92 (los modos que ya existen), CE-94 y CE-97.
**Requisitos**: TR-trazado-009.
**ADR**: ADR-0016 (aprobado), D3; ADR-0020 (aprobado), D2.
**Ensamblados**: Presentation y Game · **APIs de Godot**: las de la 016a

### Qué hay hoy (leído en el código, `cbe7fc801`)
- El plano, el controlador y el evaluador ya admiten arcos (014, 015). `RoadToolInput` ofrece los modos si recibe los límites de curva.
- `ToolSelector.PlanModes` es uno solo y `RoadToolInput` se lo asigna al construirse: la de acequias se lo quitaría a la de caminos. Tiene que haber uno por herramienta.
- El perfil `ditches_ditch` ya tiene las teclas de dibujar (015b), y `ToolPanelModeButtons` enseña los modos de quien los dé.
- «Volver» suelta el gesto armado solo en caminos (`ValleyView`, `_roadTool.Back`).
- El radio mínimo está en `DitchType.MinCurveRadiusMm` (2 m).

## Criterios de aceptación
- [x] `DitchCurveTests.EachToolHasItsOwnModes`. Test antes (aserción que falla: con las dos herramientas montadas, los modos de caminos desaparecen): cada herramienta tiene los suyos, `PlanModes` da los de la abierta y elegir uno en acequias no cambia el de caminos.
- [x] `ATangentCurveOfADitchIsAnArc…`, `AThreePointsCurveOfADitch…`, `ACurveThatLeavesTheMap…`. Recto, curva tangente y curva de tres puntos funcionan en acequias con sus teclas y con los botones del panel, con el radio mínimo de la acequia y sin salirse del mapa.
- [x] `ATooTightArcIsAdjustedAndKeepsWhatWasDrawn` (la silueta y su texto, además, en captura). Un arco más cerrado de 2 m se abre hasta 2 m y se ve «ajustada», con la silueta original discontinua (CE-94).
- [x] `BackDropsOnlyTheArmedGesture`. Con el primer clic de una curva de tres puntos armado, Esc y el clic derecho sueltan solo ese gesto.
- [x] `TheGhostFollowsTheCurve`, `ThePartsUnderTheCursor…`. El fantasma sigue la curva que crearía el clic.
- [x] Rápidas en verde sin tocar sus tests. Caminos y pasarelas, sin cambios: sus tests, sin tocar.

### Capturas (las revisa el usuario)
1. Una acequia en S vista de cerca y a 40 m: la franja es lisa y no sigue las celdas.
2. Un arco demasiado cerrado, con su silueta discontinua y su texto.

## Archivos
Producción: 6 (≤ 6).
- src/Presentation/Tools/ToolSelector.cs (modos por herramienta; «volver» suelta el gesto armado)
- src/Presentation/Tools/RoadToolInput.cs (se apunta en la suya; `PartsTo`, lo que añadiría el clic)
- src/Presentation/Tools/DitchToolFeed.cs (fantasma curvo)
- src/Game/Tools/DitchToolNode.cs (teclas, curvas y texto del gesto)
- src/Game/Valley/ValleyDitchTool.cs (límites de curva de la acequia)
- src/Game/Valley/ValleyTools.cs (le pasa las teclas)

Riesgo: el punto de más de `DitchGhost.cs` (016c) tiene que admitir arcos desde el principio; si no, aquí sería el sexto archivo. La 016c lo deja preparado.

Tests: `tests/Presentation.Tests/Tools/ToolSelectorTests.cs` y los de `RoadToolInput`.

## Fuera de alcance
- Trazo libre, imán y guías (regla 30): después de lo jugable mínimo (014).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cinco.

## Qué cambia en el hash, la huella y el soak
Nada.

## Dependencias
- Depende de: 016c.
- Desbloquea: 016g.
- En serie con: las que toquen `ValleyView.cs` (017f, 017i, herramientas-de-trazado 020 y render 020b).

## Evidencias
**Tipo**: Integración · **Exigido**: tests en verde, con el test antes, y las dos capturas.
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DitchCurveTests"`, commit `2155bfcae`): 7 fallan, 4 pasan (curvas que la entrada ya sabía colocar).
- `EachToolHasItsOwnModes`: `Assert.Equal() Failure … Expected: Straight Actual: null` (los modos de caminos desaparecen).
- `BackDropsOnlyTheArmedGesture` (2): `Assert.Single() Failure: The collection was empty` («volver» deshacía el punto).
- `TheGhostFollowsTheCurve`: `Assert.True() Failure` (el fantasma iba recto).
- `ThePartsUnderTheCursor…` (3): `NotImplementedException`.

**Verde final**: `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 4069/4069, Simulation 12341 (1 omitido), 0 fallos; `dotnet build` sin avisos; `dotnet format --verify-no-changes` limpio.
**Capturas**: pendientes; las toma la principal. Mirar además: con el primer clic de tres puntos, el texto «Esperando el punto final de la curva» sustituye al tamaño junto al cursor, con la cruz.

## Desviaciones y decisiones propias
- La entrada de acequias no abre el radio (mínimo 0): lo abre el evaluador al radio del tipo y así da «ajustada» con la silueta de lo dibujado (CE-94) sin tocar `DitchSight` ni `DitchPlanController`.
- «Volver» se resuelve en `ToolSelector`, no en `ValleyView.cs`, que queda sin tocar.
- Una herramienta sin modos propios devuelve en `PlanModes` los de caminos, que fuera de dibujar caminos no dan modo (lo exigen dos tests de caminos).
- [PREGUNTA: aplicada la recomendada] Con el gesto armado, su texto sustituye al de tamaño y pendiente, para que no se pisen.
- `DitchToolFeed.cs` se reclamó en la sesión; `RoadToolInput.cs` ya pasaba de 300 líneas y crece unas 40.

## Revisión de código
Revisión de la principal (2027-01-01): `production/informes/revisiones/previa-r1290-016f.md`, aprobada. Probada en el juego; el arco cerrado y la S a 40 m se miran en la 016g.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Capturas vistas y aceptadas por el usuario (2027-01-02, todo bien), incluida la curva cerrada; la sombra dentada queda en obras 067
