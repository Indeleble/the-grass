# Historia 010b-3: Construir el plano (`roads.build`)

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-010b-3-construir-el-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: decisiones D72, D77 y D78.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 6
**Pruebas**: `pruebas.md` (en borrador), CA-64, CA-70; y CA-96 de `mundo/terraformacion/pruebas.md`
**Requisitos**: TR-cam-008, TR-trazado-010
**ADR**: ADR-0003 (aprobado), D6, D7; ADR-0016 (aprobado); ADR-0029 (la raíz la monta montaje 019)
**Resumen del ADR**: el plano viaja como comando con huella de confirmación; el manejador vuelve a evaluar.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; IDs en inglés.
- Prohibido: aplicar un plano con huella distinta.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] El comando `roads.build` crea nodos y tramos confirmados; un plano no construible o con huella vieja se rechaza con su motivo, sin cambiar nada.
- [x] Cada tramo que ajusta el terreno pide su encargo a terraformación por el puerto (grupo del camino, superficie objetivo, plataforma de la unión y celdas de nodo) y la red lo recuerda. No hay rechazo provisional de los trazados que ajustan el terreno (D3).
- [x] Un plano que corta en T o en X un tramo con la obra sin terminar (cualquier estado anterior a Construido) no es construible, con su motivo, también en la vista previa (D78).
- [x] CA-96 (terraformación): la plataforma de una unión en ladera de 10° es horizontal de lado y baja 10° en el sentido de la ladera.
- [x] CA-64 y CA-70: los caminos con terraplén o corte en el cauce y el que sigue el terreno por el lecho son construibles y sin aviso (los casos de pasarela son de la 010d).

## Notas de implementación
- `Stroke` es una clase: el comando no puede llevar `RoadPlan`; lleva los puntos y primitivas como valores.
- Ver TD-402 y TD-408 sobre comandos sin códec antes de registrar el comando.
- `[PREGUNTA: aplicada la recomendada]` Un tramo de relleno que no cubre la tierra de su propio camino (CA-50b) queda «esperando tierra» (regla 4 de terraformación), no rechazado.
- `BuildRoadCommands.cs` declara `roads.build` y su `Register`. `roads.cancel` es de la 010c. El registro real es de montaje 019; los tests registran el comando.
- El manejador evalúa con `RoadPlanLimits.Clamped` e `IsConfirmable`.
- El código del motivo de D78 va al glosario.
- Deuda con disparador aquí: revisión de terraformación 014a-3, punto 1 (test del radio `ancho_max_m` / 2 de las celdas de nodo).
- Los muros automáticos de un camino de rasante fija (CA-49b) quedan fuera.
- Son 6 archivos de `src/`, sin margen. Si el manejador necesita tocar `RoadNetwork`, se para y se consulta.

## Desviaciones y decisiones aplicadas
- `[PREGUNTA: aplicada la recomendada]` Al partir un tramo existente, o al construir una parte de un arco, se guardan las cuerdas del eje (rectas), no sub-arcos: el camino queda exactamente donde estaba. Un tramo que es todo el trazo dibujado conserva sus arcos.
- `[PREGUNTA: aplicada la recomendada]` Un plano que sale del mapa no es construible (`off_map`): sin ello el comando fallaría al aplicar (ADR-0003 D6).
- `[PREGUNTA: aplicada la recomendada]` Un plano que solo reutiliza caminos se acepta, no crea nada y devuelve 0.
- Cada plano crea un camino (`RoadId`), que es el grupo de sus encargos.
- El evaluador consulta a terraformación por cada parte entre dos nodos (la que será un tramo), con las celdas de los nodos existentes, y no por sección dibujada. Las celdas compartidas entre partes cuentan dos veces en el coste mostrado.
- Los tests de la 005 a la 010b-2 con caminos existentes los ponen en Construido (D78).

## Fuera de alcance
- Obra y cancelar (010c). Pasarelas (010d). Editar y levantar el rechazo de D78 (011). Montaje en la partida (montaje 019).

## Archivos
- src/Simulation/Roads/BuildRoadCommands.cs
- src/Simulation/Roads/BuildRoadCodecs.cs
- src/Simulation/Roads/BuildRoadHandler.cs
- src/Simulation/Roads/RoadTerraformingRequest.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlanReasons.cs
- tests/Simulation.Tests/Roads/BuildRoadTests.cs
- tests/Simulation.Tests/Roads/ (`RoadTestWorld`, `RoadPlanTopologyTests`, `RoadPlanJunctionsTests`, `RoadPlanSurfaceTests`, `RoadNetworkReaderTests`: adaptados)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit antes que la implementación; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story): commit 98c1f830, no compilaba (sin `BuildRoadCommand`, `BuildRoadHandler`, `BuildRoadCodecs`, `BuildRoadRejections` ni los motivos nuevos). El caso del plano que solo reutiliza, en rojo en 5d08dc98 (devolvía 2 en vez de 0).
**Verde final** (lo rellena /dev-story): rápidas 7581 (Simulation) y 1303 (Presentation); `dotnet format` sin cambios. Caminos no tiene pruebas lentas. Sin soak (aún sin línea base).

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: production/stories/caminos/historia-010b-1-el-plano-listo-para-confirmar.md e historia-010b-2-la-red-como-lectora.md; además production/stories/comandos/historia-012-huella-de-confirmacion.md y terraformación 014a-1 a 014a-3 y 014c (implementadas)
- Desbloquea: production/stories/caminos/historia-010c-obra-en-validacion-y-cancelar.md; historias 011, 016, 021 y 022 de esta épica

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `BuildRoad{Commands,Codecs,Handler}`, `RoadTerraformingRequest`, `RoadPlanEvaluator`, `RoadPlanReasons` (revisión de la propia sesión)
1. Un plano que solo reutilizaba caminos creaba un camino sin tramos — Consecuencia: estado huérfano — Propuesta: arreglado (test en 5d08dc98, corrección en 2b8af84d).
2. Los restos de un arco partido se guardan como cuerdas — Consecuencia: la edición no los verá como arcos (ADR-0016 D3 sigue cumplido: son primitivas) — Propuesta: deuda (disparador: caminos 011).
3. El coste mostrado cuenta dos veces las celdas que comparten dos partes (plataforma y talud) — Consecuencia: trabajo previsto algo mayor que el de los encargos — Propuesta: deuda (disparador: primera pantalla que muestre el coste).
4. `RoadPlanEvaluator.cs` pasa de 400 líneas y `RoadPlanChecks` queda repartida en dos archivos — Consecuencia: cuesta más de mantener — Propuesta: deuda (disparador: la próxima historia que lo amplíe).

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
