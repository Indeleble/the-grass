# Historia 142: Confirmar el borrado desde el panel, con su diálogo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **Estado**: Hecha (2026-12-27) · **Rama**: sesion/r936-142 · **Capa**: Presentación · **Tipo**: UI · **Estimación**: M
> **Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4, 6, 7, 15 y Requisitos de interfaz (diálogos) · **ADR**: ADR-0027 (aprobado)
> **Manifiesto de control**: 2026-12-12b · **Ensamblado**: Game, Presentation · **Visible**: sí.

## Criterios de aceptación
- [x] CA-H142-1: `RoadToolSession.RoadsState()` toma el estado del panel que compone `RoadToolFeed` (145), en vez de componerlo con el `StatusOf` de construir; con marcas, el panel muestra el resumen de la 145 (tramos, metros, uniones) y sus botones, en inglés y en español.
- [x] CA-H142-2: confirmar (botón o Intro) abre el diálogo que desglosa lo que se destruye (regla 15); aceptar envía, cancelar deja las marcas. Intro se conecta en esta historia, no antes. Con el diálogo abierto, Intro lo acepta y Esc lo cierra, sin llegar a nada de debajo (`DialogInputGuard`).
- [x] CA-H142-3: confirmado, el camino borrado deja de dibujarse en el valle. Quitar el ramal de una T sobre un camino recto deja el recto entero, sin marca de unión, y un clic sobre él lo selecciona como un solo tramo (143).
- [x] CA-H142-4: una orden rechazada dice su motivo en el panel, en inglés y en español.
- [x] CA-H142-5: Descartar con marcas pregunta antes (regla 7); aceptar las quita y conservar las deja. Con marcas, la pregunta tiene su propio texto (no «el plano que has dibujado»), en inglés y en español.
- [ ] CA-H142-6: capturas en los dos idiomas (panel, diálogo, antes y después) revisadas por el usuario, jugando el flujo entero.
- [x] CA-H142-7: si un tramo marcado pierde la marca, el panel lo avisa con cuántos (`PanelPlanState.LostMarks`, 145), en inglés y en español (CA-H133-11). El aviso no sigue sobre un plano nuevo de Trazar (como el motivo de rechazo, 145).
- [x] CA-H142-8: si cambia lo que se descarta mientras el diálogo de descartar está abierto (vuelve un plano o unas marcas), el diálogo se cierra sin descartar nada (previa r915-145, m1).

## Archivos (6)
`src/Game/Tools/RoadToolSession.cs`, `src/Game/Tools/ToolPanel.cs`, `data/locale/en/tools.po`, `data/locale/es/tools.po`, `src/Presentation/Tools/RoadToolFeed.cs` (`Discardable`: qué se descartaría ahora; y cuánto dura el aviso de marcas perdidas) y `src/Presentation/Tools/RoadEditController.cs` (`PlanVersionAtLoss`). El desglose cabe en la pregunta del diálogo que ya había: `ToolPanel.tscn` no cambia.
Tests: `tests/Presentation.Tests/Locale/ToolPanelTextsTests.cs`, `tests/Presentation.Tests/Tools/RoadToolFeedTests.Erase.cs`.

## Fuera de alcance
Cambios en el diálogo de descartar el plano de trazos; sonido.

## Dependencias
141 y 143.

## Rendimiento
Sin impacto esperado: el panel se redibuja solo cuando cambia su estado.

## Evidencias
**Fallo inicial** (solo firmas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadToolFeedTests|FullyQualifiedName~ToolPanelTexts" -m:1` — 21 fallan y 125 pasan, por aserción:
- `TheLostMarks_WithNoneLeft_AreForgottenWhenThePlanChanges`: `Assert.Equal() Failure: Values differ` (el aviso seguía sobre el plano nuevo).
- `WhatIsDiscarded_ChangesWithThePlan` y otras dos: `Assert.NotEqual() Failure: Values are equal`.
- Textos nuevos: sin texto en `en` ni `es`; `Assert.Contains() Failure: Sub-string not found`.

**Verde final** (`eb39119fa`, con la 142b): `dotnet build` sin avisos y `dotnet format --verify-no-changes` sin cambios. `dotnet test TheGrass.sln --filter "Category!=Slow"`: `Presentation.Tests` 2920 pasan; `Simulation.Tests` 10703 pasan y 1 omitida; 0 fallan. Lentas de `Presentation.Tests` en `Tools`, en Release: 4 pasan. Lentas de simulación y hash con río: no se pasan, porque de `data/` solo cambian los textos.

El panel y el diálogo son presentación pura: se han comprobado jugando con el MCP de Godot en este worktree. Capturas en `production/informes/evidencias/herramientas-de-trazado-142/` (de la 01 a la 06 en español y de la 07 a la 12 en inglés):

| Captura | Qué debe mirar el usuario |
|---|---|
| `01`, `07` panel con marcas | CA-1: tramos, metros y unión del ramal marcado (es el «antes») |
| `02`, `08` diálogo de borrar | CA-2: el desglose y sus dos botones |
| `03`, `09` después | CA-3: el ramal ya no está y el recto entero queda seleccionado |
| `04`, `10` diálogo de descartar marcas | CA-5: texto propio, no el del plano |
| `05`, `11` marca perdida | CA-7: un cruce en cola parte el tramo marcado |
| `06`, `12` borrado rechazado | CA-4: el motivo en el panel |

- **CA-2**: Intro abre el diálogo y lo acepta aunque un botón del panel tenga el foco; Esc y «Cancelar» lo cierran y las marcas siguen; con él abierto, Tab no lleva el foco a nada de debajo.
- **CA-3**: tras quitar el ramal de 25,6 m, el recto se marca como un solo tramo de 26,9 m, sin unión.
- **CA-7**: el aviso se va al poner el primer punto de un plano nuevo en Trazar.
- **CA-8**: con el diálogo de descartar abierto, el paso que parte el tramo marcado lo cierra sin descartar. Que vuelva un plano de caminos con el diálogo abierto no se ha jugado: lo cubre `WhatIsDiscarded_ChangesWhenAPlanComesBackOverTheMarks`.
- Las capturas en inglés necesitaron un parche temporal, sin commit y ya retirado, porque el juego toma el idioma del sistema. La `01`, la `02` y la `03` son anteriores al cambio de dos textos que no salen en ellas.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Textos: «Se borrará 1 tramo», «Longitud: 25.6 m» y «Desaparecerá 1 unión», iguales en el panel y en el diálogo. Sin uniones, esa línea no sale. Botones «Borrar» y «Cancelar».
- `[PREGUNTA: aplicada la recomendada]` Descartar marcas: título «Quitar las marcas de borrar» y botones «Descartar» y «Conservar marcas».
- `[PREGUNTA: aplicada la recomendada]` El aviso de marcas perdidas dura como el motivo de rechazo: con marcas, hasta actuar sobre ellas; sin ninguna, hasta que cambia el plano. Dice que el tramo «ha cambiado», porque un tramo partido por un cruce se sigue viendo.
- Al abrir un diálogo se suelta el foco del teclado: un botón de debajo que lo conservara recibiría el Intro.
- El diálogo de descartar no se cierra si vuelve un plano mientras lo que se descarta son las marcas: ese plano no se toca.

## Revisión de código
Fecha: 2026-12-27 · Veredicto: APPROVED (autorrevisión; falta la independiente) · Commit: `eb39119fa`
- Arquitectura: `Game` reenvía y escribe; qué se descarta y cuánto dura el aviso lo decide `Presentation`. No se envía ningún borrado sin aceptar el diálogo.
- TDD: `33917f669` (test) antes de `eab0efd52` (implementación).
- Encontrado al jugar y arreglado: dos textos que no siempre eran ciertos («no existe», «no se borrará ningún camino»).
- `ToolPanel.cs` llegó a 441 líneas: el diálogo pasa a su clase en la 142b (358; antes de la historia, 344).
- Previa r938: m1 (un plano de caminos que volvía cerraba el diálogo de Terreno; no jugado), m2 (motivo del rechazo, capturas `06` y `12` rehechas) y m3 (líneas largas) arreglados. Después: build sin avisos y `Presentation.Tests` de `Locale` y `Tools` sin las lentas, 1147 pasan.
- Terreno tiene el mismo hueco que CA-8 cierra en Caminos: historia 142c, porque `TerrainToolNode.cs` lo tiene reclamado la sesión de la 117.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Presentación pura: captura.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

**Capturas aceptadas por el usuario el 2026-12-27** (`02`, `03`, `04` y `05`).

## Notas de cierre
**Cerrada**: 2026-12-27 (cierre en lote) · **Evidencias**: 2026-12-27-bateria-b.md (commit ece60cb83), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: El usuario acepta el 2026-12-27 el cierre de las 20 y las tres decisiones aplicadas (borrado: solo se unen tramos en los puntos tocados; profundidad en ladera desde el terreno del punto de unión; la cuña exterior entre dos anchos queda sin rellenar). Capturas aceptadas: 141, 088e2, 100b y 142.
