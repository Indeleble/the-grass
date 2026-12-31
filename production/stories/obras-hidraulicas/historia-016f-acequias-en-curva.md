# Historia 016f: Trazar acequias en curva

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`); extensión de trazado, reglas 28 y 32
> **Estado**: Bloqueada (016c)
> **Capa**: Presentación
> **Tipo**: Integración (con captura)
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1242: creada al partir la 016)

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
- [ ] Test antes (aserción que falla: con las dos herramientas montadas, los modos de caminos desaparecen): cada herramienta tiene los suyos, `PlanModes` da los de la abierta y elegir uno en acequias no cambia el de caminos.
- [ ] Recto, curva tangente y curva de tres puntos funcionan en acequias con sus teclas y con los botones del panel, con el radio mínimo de la acequia y sin salirse del mapa.
- [ ] Un arco más cerrado de 2 m se abre hasta 2 m y se ve «ajustada», con la silueta original discontinua (CE-94).
- [ ] Con el primer clic de una curva de tres puntos armado, Esc y el clic derecho sueltan solo ese gesto.
- [ ] El fantasma sigue la curva que crearía el clic.
- [ ] Caminos y pasarelas, sin cambios: sus tests, sin tocar.

### Capturas (las revisa el usuario)
1. Una acequia en S vista de cerca y a 40 m: la franja es lisa y no sigue las celdas.
2. Un arco demasiado cerrado, con su silueta discontinua y su texto.

## Archivos
Producción: 5 (≤ 5).
- src/Presentation/Tools/ToolSelector.cs (un modo por herramienta)
- src/Presentation/Tools/RoadToolInput.cs (se apunta en la suya)
- src/Game/Tools/DitchToolNode.cs (teclas, fantasma curvo y texto del gesto)
- src/Game/Valley/ValleyTools.cs (límites de curva de la acequia)
- src/Game/Valley/ValleyView.cs («volver» suelta el gesto de la herramienta abierta)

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
**Fallo inicial**:
**Verde final**:
**Capturas**:

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
