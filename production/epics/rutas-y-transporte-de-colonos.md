# Épica: Rutas y transporte de colonos
> **Capa**: Núcleo `[PREGUNTA: aplicada la recomendada: Núcleo, como necesidades y ciclo de vida, porque las rutas y la asignación corren en la simulación]` · **Estado**: Aplazada (el MVP va sin colonos, D129) · **Historias**: 0 (sin escribir)
> **Especificación**: `docs/10-sistemas/colonos/transporte/especificacion.md` y `docs/10-sistemas/logistica/transporte/especificacion.md` (aprobadas); `colonos/ocio` regla 10 para la elección del ocio · **Módulo**: `TheGrass.Simulation.Routing` (y la asignación de ADR-0028)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-20 (sesión r437, permiso del usuario del 2026-12-20) por el hueco H7 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: ADR-0014 y ADR-0028 dejan preguntas con el disparador «primera historia de rutas» y esa historia no tenía épica.

## Visión general
Rutas a escala para los colonos (500 vivos, margen ×2): búsqueda en pasillo de sectores con campos de destino compartido (que usan la conectividad ya hecha), salidas al pico, elección del ocio cerca de donde está el colono, asignación con coste de ruta y viajes de logística. Es correcto que no tenga historias todavía: el primer hito visible y el MVP van sin colonos (D129, `production/informes/decisiones-2026-12-12.md`, 2026-12-17); por eso se aplaza.

Lo que ya existe no se repite (auditoría, §1):

| Qué | Dónde | Estado |
|---|---|---|
| Primitivas del paso (vecindad de 8, diagonal de 2828 mm, muro como cara; ADR-0016 D10, confirmadas por SP-6) y su coste en ms (`Routing/StepCost.cs`) | [geometría compartida 016](../stories/geometria-compartida/historia-016-primitivas-del-paso-y-su-coste.md) | Hecha |
| Factor de velocidad F1 y rejilla de rutas derivada | [caminos 012](../stories/caminos/historia-012-factor-de-velocidad.md), [caminos 016](../stories/caminos/historia-016-rejilla-de-rutas.md) | Hechas (2026-12-16) |
| Conectividad incremental por sectores y zonas; «no hay ruta» sin buscar (ADR-0014 D5) | [caminos 019](../stories/caminos/historia-019-conectividad-por-sectores.md) | Hecha (2026-12-16) |

## Decisiones que la gobiernan
- **ADR-0014** (aprobado el 2026-12-07), con R1, R2, R3, R8, R9, R11 y R12 (ronda 11, `production/informes/decisiones-2026-12-07.md`) y sus notas posteriores: SP-6c con R25, R26 y R27, y SP-6d con R28 a R34.
- **ADR-0028** (aprobado el 2026-12-07): asignación con rutas.
- **ADR-0015** (aprobado el 2026-12-07): índices espaciales y reservas (D1, índice por trozo para la elección del ocio).
- **D129** (2026-12-17): MVP sin colonos.

## Pendiente
Ninguna ficha de SP-6 a SP-6d tiene todavía `## Destino` (`.claude/rules/spikes.md`); cuando la tengan, sus filas de rutas a escala apuntarán aquí con «epica aplazada: rutas-y-transporte-de-colonos».

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| RT1 | Búsqueda: A* entero en pasillo de sectores + campos; ruta casi óptima con máximo ≤ 25 % y mediana ≤ 5 % (R2, R12), sin HPA* por sentido; 2 hilos de fondo para campos y `flow_field_delay_steps` = 270 (R8) | `docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md` D6, D11; «Preguntas resueltas» 1 y 2 | SP-6 `spike-rutas`, SP-6b `spike-rutas-b` (sin `## Destino`) | Primera historia de rutas |
| RT2 | `[PREGUNTA]` Criterio 4 con R1 aplicado y reparto de los 4 ms (provisional por R11; reabierto por R26; tras SP-6d, «tope propio provisional», no cumplido en sentido estricto) | ADR-0014 «Preguntas abiertas» (`:537`) y nota SP-6d, punto 5 | SP-6b, SP-6c `spike-rutas-c`, SP-6d `spike-rutas-d` (sin `## Destino`) | Primera historia de rutas; si el criterio 4 falla, se reabre el reparto |
| RT3 | `[PREGUNTA]` Franjas de servicio de comida sin cubrir por R1: todos salen a comer en el mismo paso | ADR-0014 «Preguntas abiertas» (`:538`) | SP-6b `spike-rutas-b` (sin `## Destino`) | La medida del criterio 4 |
| RT4 | `[PREGUNTA]` Modelo de arista estimado con dilatación 2 (23,2 % frente al 25 %, casi el doble de coste por búsqueda larga) | ADR-0014 «Preguntas abiertas» (`:539`), «Preguntas resueltas» 2b | SP-6b `spike-rutas-b` (sin `## Destino`) | Primera historia de rutas (criterios 4 y 5) |
| RT5 | Forma del campo local de la casa (pregunta 9c): **sin efecto**. Motivo: R25 (2026-12-07) quita los campos de casa tras SP-6c; la lista de «Preguntas abiertas» (`:540`) no se actualizó | ADR-0014 nota «SP-6c y R25, R26 y R27», punto 2 | SP-6c `spike-rutas-c` (negativo; sin `## Destino`) | Ninguno (descartada) |
| RT6 | `[PREGUNTA]` Cierre del día con barro: hasta 65 ms medidos frente al tope de 50 ms de ADR-0002 | ADR-0014 «Preguntas abiertas» (`:541`) | SP-6b `spike-rutas-b` (sin `## Destino`) | Historia de `roads.daily` (medir antes de repartir el barro o subir el tope) |
| RT7 | `[PREGUNTA]` Equipo de referencia definitivo (pregunta 23; ADR-0002 P9); hoy, el portátil (R3, provisional) | ADR-0014 «Preguntas abiertas» (`:542`) | SP-6 a SP-6d (sin `## Destino`) | Cuando haya un segundo equipo en el que medir |
| RT8 | Ocio elegido cerca de donde está el colono: los 4 puntos de paseo más cercanos al empezar el paseo, radio solo como tope (R25, R28, R29, R32); se retira `leisure_stagger_steps` y se mantiene `shift_stagger_steps` (R33) | ADR-0014 notas «SP-6c…» y «SP-6d…» puntos 2 y 3; ADR-0015 D1 | SP-6d `spike-rutas-d` (sin `## Destino`) | Historia del ocio con rutas |
| RT9 | Topes provisionales de los pasos de frontera en `data/` (`route_boundary_step_budget_ms`: comedor con crecida 200 ms, tráfico en crecida 60, camino terminado 80, porteadores 20; R31, R34); se comprueban al medir, no cortan búsquedas | ADR-0014 nota «SP-6d…», punto 4 | SP-6d `spike-rutas-d` (sin `## Destino`) | Primera historia de rutas |
| RT10 | `[PREGUNTA]` Los cuatro casos fuera o por encima de los topes (paso 780, 220 ms; comedor con 500 colonos, 213 ms; porteadores de 12–22 ms; vuelta al trabajo con crecida, 79–121 ms): ¿tope propio o mayor? | ADR-0014 nota «SP-6d…», punto 5 | SP-6d `spike-rutas-d` (sin `## Destino`) | La medida del criterio 4 |
| RT11 | Cambio diario con búferes reutilizados y copia de las ventanas repartida en varios pasos, determinista, con el tope de 25 ms (R27, R9); el reparto de las copias no está medido | ADR-0014 nota «SP-6c…», punto 3 | SP-6c `spike-rutas-c` (sin `## Destino`) | Historia del cambio diario de rutas |
| RT12 | `[PREGUNTA]` Espera de una demanda: SP-6b midió 100 pasos sin separar la cola de la falta de porteadores; ¿medir separado antes de tocar los valores de ronda o bajar `path_cost_rounds_max`? | `docs/40-decisiones/adr-0028-asignacion-con-rutas.md` «Preguntas abiertas» | SP-6b `spike-rutas-b` (sin `## Destino`) | Primera historia de `logistics.trips` (criterio 6) |
| RT13 | `[PREGUNTA]` Los valores de ronda de necesidades (D5) no tienen identificador y `path_cost_requests_per_step_max` (D3) no tiene valor | ADR-0028 nota M6 | — | Primera historia de `needs.step` que elija fuente y primera de `logistics.trips` |
| RT14 | `[PREGUNTA]` Tiempo observable (opción C): la carga por viaje × k no tiene límite físico (el fardo de C es de unos 3,6 m³, ~2 t de madera); cómo se representa (carretilla, varios viajes que se ven como uno…) | `prototypes/vida-de-un-colono/INFORME.md`, «Lo que no prueba» 3; `docs/10-sistemas/partida/tiempo/propuesta-tiempo-observable.md:22` | `vida-de-un-colono` (`## Destino`, fila V6) | Primera historia de transporte de carga por colonos |

## Disparador que la reactiva
`[PREGUNTA: aplicada la recomendada: cuando el usuario decida meter colonos en el juego (tras el MVP de D129); la primera historia es la «primera historia de rutas» que citan ADR-0014 y ADR-0028, con la medida del criterio 4]` Antes: `## Destino` en las fichas de SP-6 a SP-6d que apunte a estas filas.

## Preguntas abiertas
- `[PREGUNTA]` RT2, RT3, RT4, RT6, RT7, RT10, RT12, RT13 y RT14 (cada una con su disparador en la tabla).
- `[PREGUNTA: aplicada la recomendada]` Capa de la épica: Núcleo.
- `[PREGUNTA: aplicada la recomendada]` Disparador: cuando entren los colonos.
