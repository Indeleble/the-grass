# Historia 048b: El modo curva en el panel y junto al cursor

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso (2026-12-28)
> **Rama**: sesion/r1048-048b
> **Capa**: Presentación · **Tipo**: UI · **Estimación**: S
> **Origen**: CA-H048-2 y 3 (la marca del gesto) de la [048](historia-048-modo-curva-en-el-valle.md), partida el 2026-12-25.
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 2c y 10 · **ADR**: ADR-0027 (aprobado)

## Criterios de aceptación
- [ ] CA-H048-2: el panel muestra el modo activo con icono y texto y deja cambiarlo con el ratón; `tools.mode.straight`, `tools.mode.curve_tangent`, `tools.mode.curve_three_points` en inglés y español.
- [ ] CA-H048-3: con el gesto de tres puntos armado, junto al cursor se ve que espera el punto final (`tools.gesture.curve_control_point`).
- [ ] CA-H048-7 (de la [051](historia-051-modo-curva-opciones-y-gesto.md), regla 2c): un clic sin punto bajo el cursor con el gesto armado no lo completa y un mensaje lo dice, en inglés y español. Hoy el gesto sigue armado sin mensaje; pide avisar desde `RoadToolInput.Click` (`Refused`), con su test antes.
- [ ] CA-H048-4 (captura, la revisa el usuario): curva tangente tras una recta, una de tres puntos y una pedida más cerrada que el mínimo; semilla anotada.

**Qué debe mirar el usuario**: curvas sin quiebro donde empiezan; la demasiado cerrada se ve abierta con la silueta de lo pedido; el panel dice el modo sin color.

## Archivos (5)
`src/Game/Tools/ToolPanel.cs`, `MagnetMarker.cs`, `src/Presentation/Tools/RoadToolInput.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`.

## Dependencias
048.

## Evidencias
**Exigido**: captura (presentación pura).
**Fallo inicial** (firmas vacías; `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolInputCurvePanelTests|FullyQualifiedName~ToolPanelTextsTests" -m:1`: 23 con error, 78 superados):
- `TheRoadsInputWithCurvesOffersItsModesToTheSelector`: `Assert.Same()`, esperado el `RoadToolInput`, real `null`.
- El resto de `RoadToolInputCurvePanelTests`: `Assert.IsAssignableFrom()`, esperado `IPlanModes`, real `null`.
- `EveryKeyOfThePanel_HasANonEmptyTextInEachLanguage` (5 claves nuevas): `'tools.mode.straight' has no text in 'en'.`

**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
