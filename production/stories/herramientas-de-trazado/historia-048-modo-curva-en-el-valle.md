# Historia 048: El modo curva en el valle: teclas, panel y arco a la vista

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 051, 040 y 041; el arco hasta el cursor, a 046)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md` (giros con curva). La 047 (partida en 050 y 051) deja el modo curva en la lógica; aquí se elige y se ve.
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), regla 2 (acciones «Modo en planta · Curva de tres puntos», Trazar 4), regla 2c (el cursor indica el gesto armado con forma y texto), regla 10 (opciones de Trazar en el panel); `interfaz/camara-y-controles` (aprobada), regla 19, fila Trazar (4): «M: modo en planta · X: curva de tres puntos».
**ADR**: ADR-0011 (aprobado): acciones con nombre en `data/`; ADR-0027 (aprobado): textos en `data/locale`; ADR-0017 (aprobado) D9.
**Ensamblado**: Game · **APIs de Godot**: `Control` del panel

## Criterios de aceptación
- [ ] CA-H048-1: `controls.jsonc` añade en el contexto de Trazar las acciones del modo en planta (M) y de la curva de tres puntos (X); si la 045 aún no ha creado el contexto, lo crea esta. M alterna recto y curva; X, en curva, alterna tangente y tres puntos.
- [ ] CA-H048-2: el panel de la herramienta muestra el modo activo con icono y texto (sin depender del color) y deja cambiarlo con el ratón; `tools.mode.straight`, `tools.mode.curve_tangent`, `tools.mode.curve_three_points` y `tools.gesture.curve_control_point` en `data/locale/en/tools.po` y `data/locale/es/tools.po`.
- [ ] CA-H048-3: con el gesto de tres puntos armado, junto al cursor se ve que espera el punto final (regla 2c); Esc o clic derecho llaman primero a `RoadToolInput.TryCancelGesture()` (051) y solo si no había gesto siguen la cadena de «volver» (regla 2b).
- [ ] CA-H048-5: `RoadToolNode` pasa a `RoadToolInput` los límites de curva del tipo (radio mínimo y `tolerancia_geometrica_m`, de las reglas que la 040 lleva en `RoadToolSetup`); sin ellos el modo curva no se ofrece (CA-H051-6).
- [ ] CA-H048-4 (captura, la revisa el usuario): una curva tangente tras un tramo recto, una de tres puntos y una pedida más cerrada que el radio mínimo (abierta y marcada ajustada); semilla anotada.

**Qué debe mirar el usuario en la captura**: que las curvas se ven suaves, sin quiebro donde empiezan; que la que pidió demasiado cerrada se ve abierta con la silueta de lo que dibujó; y que el panel dice en qué modo está sin necesidad de color.

## Archivos
Producción: 5, recontados contra `a79dbf7d`.
- data/game/controls/controls.jsonc
- src/Game/Tools/RoadToolNode.cs (acciones M y X hacia `ToolOptions`, límites de curva a `RoadToolInput` y Esc al gesto armado)
- src/Game/Tools/ToolPanel.cs (modo en planta en el panel)
- data/locale/en/tools.po
- data/locale/es/tools.po

## Dependencias
- Depende de: 051 (y por ella 050), 040 y 041 (la silueta de la curva abierta al mínimo de CA-H048-4); para ver el arco hasta el cursor antes del clic, 046. En serie por `RoadToolNode.cs`, `controls.jsonc` y `tools.po` con 041, 044, 045 y 046; por `ToolPanel.cs` con 017b.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura; la lógica es de la 050 y la 051.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
