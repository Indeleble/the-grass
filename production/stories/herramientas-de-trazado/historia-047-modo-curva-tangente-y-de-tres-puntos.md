# Historia 047: Modo curva: tangente y de tres puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista (puede ir en paralelo con 040-046 salvo por `RoadToolInput.cs`, `PlanStroke.cs` y `RoadPlanAssembler.cs`, que comparte con 039 y 043: en serie)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: análisis `production/informes/revisiones/analisis-caminos-2026-12-19.md`: el usuario pide giros con curva. La geometría ya está hecha (`CurveModes.FromTangent` y `CurveModes.ThreePoints`, `src/Simulation/Geometry/CurveModes.cs:16` y `:39`, geometría 004 Hecha) y `PublishedRoadPlanMode`/`RoadPlanMode` ya tienen `Curve`; pero la herramienta solo arma rectas (`RoadPlanAssembler.Assemble` pone `RoadPlanMode.Straight` en todo, `RoadPlanAssembler.cs:30`) y `PlanStroke` solo guarda puntos.
**Especificación**: `logistica/caminos` (aprobada), regla 2 «Curva» («sale tangente al tramo anterior y termina donde el jugador hace clic … Con una tecla cambia a curva de tres puntos (inicio, punto de control y final), para la primera curva de un camino o para curvas libres») y «Radio mínimo»; `interfaz/herramientas-de-trazado` (aprobada), regla 2 (acciones «Modo en planta · Curva de tres puntos», Trazar 4), regla 2c («el segundo punto de una curva de tres puntos» es un gesto armado), regla 9 (opciones recordadas mientras dura la partida), regla 10 (opciones de Trazar); `pruebas.md` CU-03 y CU-05 (en curva tangente).
**ADR**: ADR-0016 (aprobado) D3 (curva tangente = un arco; tres puntos = uno o dos arcos tangentes; abrir al radio mínimo es la misma función y la parte queda ajustada).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H047-1: `ToolOptions` guarda el modo en planta de Trazar (recto o curva; en curva, tangente o de tres puntos), lo recuerda mientras dura la partida y empieza en recto. `[PREGUNTA: aplicada la recomendada: el modo libre queda fuera de esta historia; las acciones lo saltan hasta que tenga la suya]`
- [ ] CA-H047-2: en curva tangente, cada clic añade a `PlanStroke` el arco de `CurveModes.FromTangent` desde el último punto con la tangente de salida del tramo anterior; el primer tramo de un trazo, sin tangente previa, es una recta. `[PREGUNTA: aplicada la recomendada: la regla 2 manda usar la curva de tres puntos para la primera curva; el primer tramo en tangente sale recto]`
- [ ] CA-H047-3: en curva de tres puntos, el primer clic tras el último punto arma el gesto (punto de control) y el segundo pone el final con `CurveModes.ThreePoints` (uno o dos arcos); Esc o clic derecho cancela el gesto armado (regla 2b paso 1); un clic sin punto bajo el cursor no lo completa.
- [ ] CA-H047-4: un arco pedido más cerrado que `radio_curva_min_m` se abre al mínimo y la parte queda marcada ajustada (la misma marca de la 039 y la 041).
- [ ] CA-H047-5: `RoadPlanAssembler` manda los arcos como primitivas del `Stroke` (flecha en milímetros) y `RoadPlanMode.Curve` en esos tramos; la consulta y la confirmación llevan exactamente esos trazos (CU-03: una unión sobre una curva de radio 10 m y de 5,5 m es limpia).
- [ ] CA-H047-6: deshacer quita el arco entero (un paso por clic, regla 6).

## Archivos
Producción: 4, recontados contra `a79dbf7d`.
- src/Presentation/Tools/ToolOptions.cs (modo en planta)
- src/Presentation/Tools/RoadToolInput.cs (clic en curva y gesto armado de tres puntos)
- src/Presentation/Tools/PlanStroke.cs (primitivas: recta o arco)
- src/Presentation/Tools/RoadPlanAssembler.cs (arcos y modo `Curve`)

## Fuera de alcance
Teclas M y X, el modo en el panel y el fantasma del arco en el valle (048); el modo libre.

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

## Dependencias
- Depende de: geometría 003, 004 y 005 (Hechas). En serie con 039 y 043 por los archivos compartidos.
- Desbloquea: 048.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 048.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
