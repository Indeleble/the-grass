# Historia 018b-2b-2: «En cola» y motivo del rechazo, en el panel

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-26)
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: S
> **Rama**: sesion/r638-2b
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
Parte 2 de 3 de la [018b-2b](historia-018b-2b-marca-en-cola-y-rechazo.md). El panel de la herramienta dice cuántos planos esperan en cola y, cuando uno vuelve, por qué.

**Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (estado: aprobado), regla 8 («Orden en cola rechazada al aplicarse», «Plano que vuelve»)
**Requisitos**: TR-trazado-007, TR-trazado-008
**ADR**: ADR-0027 (aprobado: textos en `data/locale/`, inglés de referencia); los de la 018b-2
**Versión del ADR**: ADR-0027 2026-12-08
**Ensamblado**: Game
**APIs de Godot**: `Label`

## Criterios de aceptación
- [x] CA-H018b2b2-1 (CA-H018b-2, texto): con una o más órdenes de caminos en cola y la herramienta abierta, el estado del panel dice «en cola» con su número (`tools.status.queued`, con `{count}`), también sin plano en la herramienta; al aplicarse la última, desaparece.
- [x] CA-H018b2b2-2 (CA-H018b-3): cuando una orden se rechaza al aplicarse, el plano vuelve a la herramienta y el estado del panel muestra su motivo (`tools.rejected.<código>` de la 2b-1) hasta que el jugador cambia el plano o confirma otra vez.
- [x] CA-H018b2b2-3: `data/locale/en/tools.po` y `data/locale/es/tools.po` tienen `tools.status.queued`, los cinco `tools.rejected.*` y `tools.mark.queued` («queued» / «en cola», el texto de la marca del mundo de la 2b-3, que así no toca los PO); el validador de textos de `Presentation` los acepta (test existente de los PO en verde, también con la clave `{count}`).
- [x] CA-H018b2b2-4: el panel se redibuja solo cuando cambia su `ToolPanelState` (como hoy); sin reservas por fotograma con una orden en cola.
- [ ] CA-H018b2b2-5: captura del panel con «en cola (1)» en pausa y con un motivo de rechazo, en inglés y en español, revisada por el usuario. Para provocar el rechazo: en pausa, confirmar dos planos que se pisan (el segundo pasa por donde construye el primero), de modo que al reanudar el segundo se rechace con `result_changed`. `[PREGUNTA: aplicada la recomendada: si no hay forma de provocar un rechazo en el valle, la captura del motivo se hace con un escenario de `tests/visual/escenarios.jsonc` (064) o queda pendiente en la ficha]`

## Notas de implementación
- `ToolPanelState` gana el número de órdenes en cola y la clave del motivo (o nada); `RoadToolSession` los toma de `RoadToolFeed` (2b-1).
- Textos propuestos (en / es): `tools.status.queued` «Queued: {count}» / «En cola: {count}»; `tools.rejected.not_buildable` «Turned down: something can no longer be built» / «Rechazado: algo ya no se puede construir»; `tools.rejected.unknown_type` «Turned down: unknown road type» / «Rechazado: tipo de camino desconocido»; `tools.rejected.result_changed` «Turned down: the plan no longer comes out as you saw it, because the ground or another work changed» / «Rechazado: el plano ya no sale como lo viste, porque cambió el terreno u otra obra» (cambiado por la [116](historia-116-el-rechazo-no-culpa-siempre-al-terreno.md)); `tools.rejected.withdrawn` «Withdrawn» / «Retirado»; `tools.rejected.other` «Turned down» / «Rechazado». `[PREGUNTA: aplicada la recomendada: textos cortos en el estado del panel; el aviso informativo que la especificación pide además es de `interfaz/avisos`]`

- `[PREGUNTA: aplicada la recomendada: sí]` (pregunta 4 de r623) Una confirmación que no envía nada porque la vista previa cambió (`Differs`) o no estaba lista (`NotSeen`) lo dice en el estado: `tools.status.plan_changed` «Not sent: the plan changed since it was shown, check it again» / «No enviado: el plano cambió desde que se mostró, revísalo» y `tools.status.not_ready` «Not sent: wait until the plan has been checked» / «No enviado: espera a que se compruebe el plano»; la revalidación que falla reutiliza `tools.status.query_failed` (una sola vez si la vista previa también falló). `Sent` y `Problems` (los recuentos ya lo dicen) no añaden nada.
- «En cola» se cuenta solo con la herramienta de caminos abierta: el panel de otra herramienta no cuenta las órdenes de caminos (la marca del mundo, 2b-3, sí se ve siempre).

## Fuera de alcance
- La marca en el mundo (2b-3). El aviso informativo y el contador de órdenes en cola de `interfaz/avisos`. Retirar una orden.

## Archivos
- src/Game/Tools/RoadToolSession.cs
- src/Game/Tools/ToolPanel.cs (`ToolPanelState` y el texto del estado)
- data/locale/en/tools.po
- data/locale/es/tools.po

- src/Presentation/Tools/RoadRejectionTexts.cs (`StatusOf`; añadido en la sesión)

5 archivos de producción. Tests: `tests/Presentation.Tests/Tools/RoadRejectionTextsTests.cs`.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: UI · **Exigido**: captura revisada por el usuario; los PO, con el test de validación de textos.
**Fallo inicial** (commit `b5854112`, `StatusOf` con firma que compila y devuelve vacío; PO sin las claves nuevas): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadRejectionTextsTests" -m:1`
```
RoadRejectionTextsTests.TheStatusOfAPlanThatCameBack_IsItsReason
   Expected: "tools.rejected.result_changed"  Actual: ""
RoadRejectionTextsTests.TheStatusOfAConfirmation_SaysWhyNothingWasSent (5 casos)
   Expected: "tools.status.plan_changed" (…) / null  Actual: ""
RoadRejectionTextsTests.EveryTextOfTheQueueAndTheRejection_IsInEachLanguage (9 claves)
   'tools.status.queued' has no text in 'en'. (…)
Con error: 15, Superado: 6, Total: 21
```
**Verde final** (commit `4c1a99d4`): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Tools|FullyQualifiedName~Text|FullyQualifiedName~Architecture" -m:1` → Con error: 0, Superado: 1273. Incluye los tests existentes de los PO (validador de `Presentation`, también con `{count, number}`) y `NoLiteralsInCodeTests` (por él `RoadRejectionTexts` devuelve `TextKey` y no cadenas: la prueba comprueba así que cada clave existe en inglés). Lentas de `Content` (381), `Session` (30) y `SimCli` (27) en verde; batería rápida de la solución, ver la 2b-1 (un fallo de arquitectura de la 2b-1, arreglado en `9ba62554`). SimCli `--seed 1 --days 1`: día 1 12:00 `b8dd4e089ab7259d` (sin cambios). `dotnet build src/Game/TheGrass.Game.csproj`: 0 advertencias.

**Captura pendiente (CA-H018b2b2-5)**, sesión sin ventana. Pasos para el usuario, en inglés y en español (cambiar el idioma en el menú):
1. Abrir el valle, pausar y abrir Caminos. Dibujar un tramo sin problemas y «Confirmar»: el estado del panel dice «Queued: 1» / «En cola: 1», también sin plano. Captura.
2. Aún en pausa, dibujar un segundo tramo que pase por donde va el primero y «Confirmar» (sale «En cola: 2»).
3. Reanudar: el primero se aplica; el segundo, si su resultado cambió, se rechaza y vuelve a la herramienta con «Turned down: the plan no longer comes out as you saw it, because the ground or another work changed» / «Rechazado: el plano ya no sale como lo viste, porque cambió el terreno u otra obra» (textos de la [116](historia-116-el-rechazo-no-culpa-siempre-al-terreno.md)). Captura, que vale también para CA-H116-4: el texto se ve entero, sin una columna demasiado estrecha y sin sacar los botones de la pantalla. Si el segundo no se rechaza (la red lo acepta), la captura del motivo queda con un escenario de `tests/visual/escenarios.jsonc` (recomendada aplicada de CA-5).
4. Comprobar que, al mover un punto del plano devuelto o confirmar otra vez, el motivo desaparece.

## Revisión de código
Autorrevisión (`/revisar-codigo`, sin subagente) tras el filtro sin modelo (`comprobar-premisas.ps1 -Rama sesion/r638-2b`: sin hallazgos; tests filtrados en verde). **Aprobada**; la revisión independiente previa a integrar la reparte la principal.
- Arquitectura: `Game` solo muestra; la regla (qué resultado dice qué) está en `Presentation`, con test. Textos solo en `data/locale` (ADR-0027); las claves son `TextKey` estáticas, comprobadas por `NoLiteralsInCodeTests`.
- Sin reservas por fotograma: `RoadToolSession` construye `ToolPanelState` solo cuando `RoadToolFeed.Frame` dice que cambió (ahora también con la cola o el resultado), y el panel redibuja solo al cambiar la instancia (CA-4). `StatusText` reserva una lista pequeña, solo al redibujar.
- `ToolPanelState` gana `Queued` y `Outcome` como propiedades `init` con valor por defecto: `Empty` y quien no las use no cambian.
- Menor (decidido, sin arreglo): el estado se separa en líneas (cola, estado del plano, resultado) en el mismo `Label`; si el diseño visual pide otra disposición, es de la captura.
- El cambio de `string` a `TextKey` en `RoadRejectionTexts.Of` (de la 2b-1) va en el commit funcional de la 2b-2 porque lo exige la prueba de literales al usar la clave en `Game`; los tests de la 2b-1 solo pasan a comparar `.Value`.

## Dependencias
- Depende de: [018b-2b-1](historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md).
- Desbloquea: [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md) (mismo `RoadToolSession.cs`: en serie).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2026-12-26 (cierre en lote) · **Evidencias**: 2026-12-26-bateria-b.md (commit 0d7a4b5f), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Aprobada por el usuario el 2026-12-26 sin revisar cada captura ni criterio visual uno a uno (decision suya); lo que falle en sus pruebas manuales saldra como historia nueva. Bateria 2026-12-26-bateria-b (PASS).
