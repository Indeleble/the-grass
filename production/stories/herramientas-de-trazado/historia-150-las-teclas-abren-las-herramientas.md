# Historia 150: Las teclas C y T abren las herramientas

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Rama**: sesion/r940-150 · **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: S
> **Origen**: informe r937-117 (2026-12-27): `tool_roads` (C) y `tool_terrain` (T) están en `data/game/controls/controls.jsonc` y ningún código las atiende
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada) · **Manifiesto de control**: 2026-12-12b

## Criterios de aceptación
- [x] CA-H150-1: la tecla asignada a `tool_roads` abre Caminos y la de `tool_terrain` abre Terreno, igual que su botón; con la herramienta ya abierta, hace lo que diga la especificación (léela antes). Tests: `TheKeyOfATool_OpensItLikeItsButton`, `TheKeyOfTheOpenTool_KeepsItAndItsSubTool`, `TheKeyOfTheOtherTool_ReleasesThePlanLeft`. La especificación (regla 2, «Elegir herramienta», y regla 7) no hace de la tecla un conmutador: con la herramienta abierta sigue abierta, como al pulsar su botón.
- [x] CA-H150-2: la acción se resuelve por los datos de controles (se puede reasignar), no por la tecla en el código. Test: `AReassignedKey_OpensTheToolAndTheOldOneNoLonger`.
- [x] CA-H150-3: no actúan con un diálogo abierto ni con un campo de texto con el teclado. Test: `WithTheKeyboardTaken_TheKeysDoNothing`; el diálogo, además, comprobado jugando. El juego no tiene hoy un campo de texto en el que probarlo.
- [x] CA-H150-4: comprobado jugando con el MCP, pulsando las dos teclas.

## Archivos (≤ 4)
- `src/Presentation/Tools/ToolSelector.cs`: `OpenByKey`.
- `src/Game/Valley/ValleyView.cs`: entrega cada pulsación al selector, con el diálogo y el campo de texto.
- `tests/Presentation.Tests/Tools/ToolSelectorKeysTests.cs` (test).

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ToolSelectorKeys"`, con `OpenByKey` sin comportamiento): 4 fallan, 6 pasan (las que piden que no pase nada).
```
TheKeyOfATool_OpensItLikeItsButton(KeyC, Roads)      Assert.True() Failure  Expected: True  Actual: False
TheKeyOfATool_OpensItLikeItsButton(KeyT, Terrain)    Assert.True() Failure  Expected: True  Actual: False
AReassignedKey_OpensTheToolAndTheOldOneNoLonger      Assert.True() Failure  Expected: True  Actual: False
TheKeyOfTheOtherTool_ReleasesThePlanLeft             Assert.Equal()         Expected: Terrain  Actual: null
```

**Verde final** (commit `d35148205`): `dotnet build TheGrass.sln` 0 avisos; `dotnet format --verify-no-changes` limpio; `dotnet test TheGrass.sln --filter "Category!=Slow"`: Presentation 2942 pasan, Simulation 10703 pasan y 1 omitido, 0 fallan. Sin cambios en `data/` ni en la simulación: sin lentas, hash ni soak.

**Jugando** (MCP, 2026-12-27): C abre Caminos y T abre Terreno; Esc sale; con un plano de camino pendiente, T y C cambian de herramienta y el plano se conserva; con el diálogo «Descartar plano» abierto, T y C no hacen nada.

**Deuda**: `comprobar-deuda.ps1 -Rama sesion/r940-150` sin deuda abierta en lo tocado.

## Revisión de código
Repaso de la propia sesión sobre `d35148205` (falta la revisión independiente): sin defectos. Presentation decide y Game solo entrega la pulsación; los ids `tool_roads` y `tool_terrain` son de comportamiento y la tecla sale de `data/`; sin estado de simulación.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (si hay lógica).
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
