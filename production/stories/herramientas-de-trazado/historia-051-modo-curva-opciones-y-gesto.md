# Historia 051: Modo curva: opciones, curva tangente y gesto de tres puntos

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Bloqueada (espera a 050)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: S-M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-19

## Contexto
**Origen**: segunda parte de la [047](historia-047-modo-curva-tangente-y-de-tres-puntos.md) (recuento real: 6 archivos; revisión previa `previa-r413-historias-caminos.md`, hallazgo 1). La 050 deja el plano capaz de guardar arcos; aquí se eligen y se piden. La geometría ya está hecha: `CurveModes.FromTangent` y `CurveModes.ThreePoints` (`src/Simulation/Geometry/CurveModes.cs:16,39`, geometría 004 Hecha), que ya abren al radio mínimo un arco más cerrado.
**Especificación**: `logistica/caminos` (aprobada), regla 2 «Curva» («sale tangente al tramo anterior y termina donde el jugador hace clic … Con una tecla cambia a curva de tres puntos (inicio, punto de control y final), para la primera curva de un camino o para curvas libres») y «Radio mínimo»; `interfaz/herramientas-de-trazado` (aprobada), regla 2 (acciones «Modo en planta · Curva de tres puntos», Trazar 4), regla 2b (volver), regla 2c («el segundo punto de una curva de tres puntos» es un gesto armado), regla 9 (opciones recordadas mientras dura la partida), regla 10 (opciones de Trazar); `pruebas.md` CU-03 y CU-05 (en curva tangente).
**ADR**: ADR-0016 (aprobado) D3 (curva tangente = un arco; tres puntos = uno o dos arcos tangentes; abrir al radio mínimo es la misma función y la parte queda ajustada).
**Ensamblado**: Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H051-1 (CA-H047-1): `ToolOptions` guarda el modo en planta de Trazar (recto o curva; en curva, tangente o de tres puntos), lo recuerda mientras dura la partida y empieza en recto. `[PREGUNTA: aplicada la recomendada: el modo libre queda fuera de esta historia; las acciones lo saltan hasta que tenga la suya]`
- [ ] CA-H051-2 (CA-H047-2): en curva tangente, cada clic añade con `ToolPlan.PlaceArc` (050) el arco de `CurveModes.FromTangent` desde el último punto con la tangente de salida del tramo anterior; el primer tramo de un trazo, sin tangente previa, es una recta. `[PREGUNTA: aplicada la recomendada: la regla 2 manda usar la curva de tres puntos para la primera curva; el primer tramo en tangente sale recto]`
- [ ] CA-H051-3 (CA-H047-3): en curva de tres puntos, el primer clic tras el último punto arma el gesto (punto de control) y el segundo pone el final con `CurveModes.ThreePoints` (uno o dos arcos, un solo paso de deshacer); `RoadToolInput.TryCancelGesture()` suelta el gesto armado y devuelve verdadero (el primer escalón de «volver», regla 2b; la tecla la conecta la 048); un clic sin punto bajo el cursor no lo completa.
- [ ] CA-H051-4 (CA-H047-4): un arco pedido más cerrado que `radio_curva_min_m` se guarda abierto al mínimo (lo que devuelve `CurveModes`) y con la marca «ajustado» de la 050, la misma que leen la 039 y la 041.
- [ ] CA-H051-5: `RoadPlanController.ChunksOf` declara también los trozos por los que pasa un arco (no solo su cuerda): un arco de flecha mayor que medio trozo entre dos puntos del mismo trozo declara el trozo de su punto medio. Test antes que la implementación.
- [ ] CA-H051-7 (previa r551 de la 050): el modo curva no deja quiebros sin redondear (I6, `pruebas.md:293`: todo quiebro se redondea con el radio mínimo). La 050 manda tal cual los quiebros rectos de un trazo con arcos (decisión propia 2), correcto mientras nadie llama a `PlaceArc`; al empezar a llamarlo, esta historia los redondea.
- [ ] CA-H051-6: `RoadToolInput` recibe los límites de curva (`CurveLimits`: radio mínimo del tipo y `tolerancia_geometrica_m`) como parámetro opcional del constructor; sin ellos el modo curva no se ofrece, así que `RoadToolNode.cs:64` compila sin cambios (los pasa la 048).

## Archivos
Producción: 3, recontados contra `0f66c30e`.
- src/Presentation/Tools/ToolOptions.cs (modo en planta)
- src/Presentation/Tools/RoadToolInput.cs (clic en curva, gesto armado y límites de curva)
- src/Presentation/Tools/RoadPlanController.cs (`ChunksOf`, `:157-185`: la región sigue el arco)

## Fuera de alcance
Teclas M y X, el modo en el panel, «volver» conectado a la tecla y el arco en el valle (048); el modo libre; guardar arcos en el plano (050).

## Evidencias
**Exigido**: test xUnit antes que la implementación; **Fallo inicial** con la aserción y **Verde final**.

## Dependencias
- Depende de: 050. En serie por `RoadToolInput.cs` con 043 y 049, y por `RoadPlanController.cs` con 039.
- Desbloquea: 048.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: lo visible es la 048.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
