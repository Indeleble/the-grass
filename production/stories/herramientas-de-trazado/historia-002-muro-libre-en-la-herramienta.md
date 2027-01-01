# Historia 002: Muro libre en la herramienta, «sigue el terreno» o «plana»

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (solo queda «sigue el terreno»; ver «Cubierto por la 088d2»)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: L (probable partición al desbloquear)
> **Rama**: sesion/dev-herramientas-002
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Cubierto por la 088d2 (comprobado leyendo el código, 2027-01-01, sin ejecutar tests)
Cubierta **en parte**. No está `Hecha`.
| Criterio | Cubierto | Prueba |
|---|---|---|
| CA-100 (muro libre, sin cotas de lados, un encargo) | Sí | [088d2](historia-088d2-muro-libre-en-la-herramienta.md), CA-H088d2-1: `TerrainPlanControllerWallTests.TheClicks_AreAnOpenLine_AndThePlanIsAFreeWall` |
| «Plana por arriba» sobre el suelo del primer punto | Sí | `TerraformingPlanEvaluator.FaultOfFreeWall`; `TerraformingPlanEvaluatorTests.CommandOf_TwoStrokes_ShareTheCrownOfTheFirstPointOfTheFirst`; `WallProfileTests.TheCrown_IsOverTheGroundOfTheCellOfTheFirstPoint` |
| Sin lado alto; forma libre; textos | Sí | 088d2 y 088d3 |
| CA-101 (cambiar entre «sigue el terreno» y «plana») | **No** | `TerraformingPlan` no lleva modo de coronación y `OfFreeWall` usa una sola cota; `WallOptions` solo tiene altura |
| Ajustar `CrownHeightField` y retirar `HighestBase` | **No** | `CrownHeightField` (modo inicial `FollowsTerrain`) solo lo usan sus tests; `WorkOrderValidation.HighestBase` sigue |

Lo que queda pide cambiar la simulación (modo de coronación en el plano y el comando) y el panel: sin historia. Los bloqueos de abajo ya no valen.

## Bloqueada por
- El plano común de las herramientas (trazo, confirmar, descartar, deshacer): [011](historia-011-plano-de-una-herramienta.md) y [016](historia-016-confirmar-un-plano-de-caminos.md) (escritas el 2026-12-14, D114).
- Paneles y campos de herramienta en `Game` y envío de comandos desde `Game`: [017a](historia-017a-selector-de-herramientas.md) y [017b](historia-017b-panel-de-la-herramienta.md), [007](historia-007-avanzar-la-partida-sin-bloquear-el-hilo-principal.md), [008](historia-008-ordenes-del-jugador-y-sus-resultados-a-la-vista.md) y [009](historia-009-seguimiento-de-las-ordenes-en-cola.md).
- La herramienta de terreno (plano de terreno y su evaluador en la vista previa, ADR-0016 D9): **sin historia**.
- Render 016, 018 y 019 (terreno, entrada de Godot y escena del valle): sin hacer.
- Terraformación 027 (muro libre) y 036 (coronación en el encargo): sin hacer.

## Contexto
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 18 y 23; `mundo/terraformacion`, regla 9a
**ADR**: ADR-0003, ADR-0010, ADR-0027 (aprobados)
**Versión del ADR**: ADR-0003 2026-11-30; ADR-0010 2026-12-01; ADR-0027 2026-12-08
**Ensamblados**: Presentation, Game · **APIs de Godot**: `Control` (a concretar)

## Criterios de aceptación
- [ ] CA-100: tipo «libre», línea en llano y 2 m: no pide cotas de los lados; un solo encargo con el muro, con su material y trabajo.
- [ ] CA-101: cambiar entre «sigue el terreno» y «plana» cambia vista previa y coste; al abrir por primera vez, «plana por arriba» (decisión del usuario, 2026-12-24). Con captura.
- [ ] La altura de la plana se cuenta sobre el suelo del primer punto, no sobre la base más alta: `CrownHeightField` (hoy `HighestBaseUnits` y modo inicial `FollowsTerrain`) se ajusta a la decisión, y la consulta `WorkOrderValidation.HighestBase` se retira si queda sin uso.
- [ ] Sin lado alto que elegir ni mostrar (D95). El tipo «con desnivel» sigue como hoy en la especificación (CA-72).
- [ ] La forma se ve libre, sin casillas (D37). Textos en `data/locale/en/` y `es/`.

## Archivos (orientativos; se fijan al desbloquear)
- src/Presentation/Tools/WallToolState.cs
- src/Presentation/Tools/WallPlan.cs
- src/Game/Tools/WallToolPanel.cs
- data/locale/en/ y data/locale/es/

## Casos de prueba
CA-100 y CA-101 de `pruebas.md` de herramientas de trazado.

## Evidencias
Test xUnit de la lógica y captura con godot-mcp-runtime revisada por el usuario.

## Dependencias
- Depende de: [001](historia-001-altura-y-cota-de-coronacion.md) y lo de «Bloqueada por».

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
