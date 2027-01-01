# Historia 115: La vista previa cuenta los caminos en cola

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: Partida (2027-01-01) en [115a](historia-115a-los-lectores-cuentan-los-caminos-en-cola.md) y [115b](historia-115b-la-herramienta-cuenta-los-caminos-en-cola.md): salían más de 5 archivos. No se ejecuta; los criterios de abajo mandan en las dos
> **Capa**: Presentación (con lectores en Simulación) · **Tipo**: Lógica · **Estimación**: M · **Modelo**: Opus
> **Origen**: hallazgo J2 de `production/informes/revisiones/hallazgos-abiertos.md` (flujo F3 de `tests/visual/flujos-mcp.md`); parte 2 de 2
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 4 y 8 y casos límite; `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 8 · **ADR**: ADR-0003 (aprobado) D7, ADR-0016 (aprobado) D7 y D8
> **Cambia la simulación**: no (solo lo que lee la consulta)
> **Última actualización**: 2026-12-25

## Contexto
En pausa, el jugador confirma A y después B, que lo cruza. La consulta de B se hace sobre la última publicación (`RoadPlanController.CaptureOf`, `src/Presentation/Tools/RoadPlanController.cs:211-217`), donde A no está: la vista no enseña el cruce ni su coste, y la orden de B lleva la huella de un mundo sin A. Al reanudar se aplica A y B se rechaza con `ResultChanged` (`src/Simulation/Roads/BuildRoadHandler.cs:36-38`).

**Qué dice la especificación.** Las órdenes en cola se aplican en el orden en que se dieron (tiempo, regla 8; `herramientas-de-trazado/pruebas.md`, CA-27), y se rechaza la que deja de ser válida porque falta otra de la que dependía, por ejemplo «un nodo que una orden anterior no llegó a crear» (tiempo, regla 8; `herramientas-de-trazado/pruebas.md`, CA-25g). Da por hecho, pues, que B puede apoyarse en A. No dice de forma expresa que la vista previa de B tenga que contar con A.

`[PREGUNTA: aplicada la recomendada: la vista previa y la revalidación de un camino cuentan los caminos en cola como ya aplicados, en su orden. Así el jugador ve el cruce y el coste reales, y la huella coincide al aplicar. Se descarta que el dueño ignore la huella, porque va contra ADR-0003 D7]`

## Criterios de aceptación
Tests antes que la implementación.
- [ ] CA-H115-1 (F3): en pausa, A y B que se cruzan, confirmados en ese orden; al reanudar se aplican los dos en el mismo paso, A y después B. (Aserción que falla hoy: B vuelve con `ResultChanged`.)
- [ ] CA-H115-2: con A en cola, la evaluación de B da la misma huella que con A ya aplicado en el estado: cruce en X, unión en T, unión a un extremo de A y tres planos encadenados.
- [ ] CA-H115-3: con A en cola, un B que se solapa con A sin nodo sale no construible antes de confirmar, con su motivo.
- [ ] CA-H115-4: si se retira A con B en cola, B conserva su sitio en la cola y, al reanudar, se rechaza sin cambiar el estado y su plano vuelve a la herramienta. Si B no toca A, se aplica.
- [ ] CA-H115-5: el plano en curso se vuelve a consultar cuando cambia `QueuedVersion`, aunque no cambien ni el plano ni la publicación.
- [ ] CA-H115-6: con la cola vacía, la consulta usa los mismos lectores que hoy y no reserva nada más. El trabajo añadido va en el hilo de la consulta, no en el principal.
- [ ] CA-H115-7: F3 de `tests/visual/flujos-mcp.md` jugado con el MCP: los dos caminos se construyen. Captura para el usuario. Necesita la render 023c: sin ella los caminos construidos no se ven (J1).
- [ ] CA-H115-8: con S construido, A en cola que lo cruza y B anclado a S en otro punto, la consulta de B da la misma huella que con A ya aplicado, y los dos se aplican. Los lectores dejan S legible como `Split`, para que valga la resolución de la 119. Se prueba también en terreno ondulado y con el coste real de la obra (encargos reales, no un doble de coste fijo): en llano no se ve el límite de la 119.

## Notas de implementación
- `RoadsAfterOrders` (nuevo) envuelve los `IWorldReaders` de la captura con el resultado de cada plano en cola: nodos y tramos con identificadores provisionales, tramos cortados partidos y encargos previstos. La huella no incluye identificadores (`PlanEvaluation.WriteParts` solo escribe clase y códigos), así que no tienen que coincidir con los del estado.
- Las piezas salen de `RoadPlanChecks.PiecesOf`, la misma función que usa el manejador. No se duplica ninguna regla.
- Los trozos de los planos en cola entran en la región que declara la herramienta; si no, la consulta fallaría por falta de datos.
- Al cargar una partida guardada con órdenes en cola, la herramienta no las conoce (observación de la historia 009): ese caso sigue acabando en rechazo y se dice en el informe.

## Fuera de alcance
- Los cruces entre un camino y una zanja en cola: son herramientas distintas. Hoy el segundo se rechaza y vuelve, como prevé la regla 8. `[PREGUNTA: aplicada la recomendada: se decide después de ver esta en el juego]`
- El texto del rechazo: [116](historia-116-el-rechazo-no-culpa-siempre-al-terreno.md). La marca en el mundo: [018b-2b-3](historia-018b-2b-3-marca-en-cola-en-el-mundo.md).

## Archivos (5 de producción, previsión del 2026-12-25; recontar con la 114 integrada)
- src/Simulation/Preview/RoadsAfterOrders.cs (nuevo)
- src/Simulation/Preview/CaptureReaders.cs
- src/Simulation/Preview/CaptureWorkOrderSites.cs
- src/Presentation/Tools/RoadPlanController.cs
- src/Presentation/Tools/PlanConfirmation.cs

Si el recuento pasa de 5, se parte en lectores (Simulación) y herramienta (Presentación).

## Dependencias
- [114](historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md): sin ella, B saldría no construible por `unfinished_road` en la propia vista previa.
- [119](historia-119-un-ancla-a-un-tramo-partido-vale-para-su-parte.md): sin ella, CA-H115-8 no pasa.
- Render 023c (`render-del-terreno-y-camara`): solo para la captura de CA-H115-7.
- **No se integra sin la captura de CA-H116-4** ([116](historia-116-el-rechazo-no-culpa-siempre-al-terreno.md)): esta historia quita la forma de provocar ese rechazo (F3), y después la captura se quedaría sin escenario.

## Evidencias
**Exigido**: test xUnit antes que la implementación, con la aserción que falla; captura de F3.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: no cambia el estado)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
