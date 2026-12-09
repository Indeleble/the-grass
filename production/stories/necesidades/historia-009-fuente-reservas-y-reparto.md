# Historia 009: Elección de fuente, reservas y reparto

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/necesidades-009-fuente-reservas-y-reparto
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), reglas 12, 28.5 y 29, casos 1, 3 y 7
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-22, CA-23, CA-55, CA-69, CA-70, CA-71, CA-80 y CA-82
**Requisitos**: TR-nec-003
**ADR**: ADR-0014 — Rutas, conectividad y desplazamiento (estado: aprobado); ADR-0015 — Índices espaciales y reservas (estado: aprobado); ADR-0028 — Asignación con rutas (estado: aprobado)
**Resumen del ADR**: la fuente más cercana sale de un índice espacial por recurso; las reservas se fijan en el paso de decisión y se aplican en la fase 1 siguiente; cuando muchos piden lo mismo, el reparto es por nivel y después por identificador.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la reserva fija la cantidad en el paso de decisión; si no hay existencias, el colono espera sin comandos hasta que cambien las existencias o la franja.
- Prohibido: reintentos sin fin; reservar en almacenamientos sin camino.
- Límite: coste de elegir fuente acotado por el índice (no O(N × fuentes)).

## Criterios de aceptación
- [ ] CA-22 y CA-23: GIVEN dos colonos (comida 50 y 20) y 1,5 kg libres que piden a la vez WHEN se aplican las reservas THEN el de nivel más bajo reserva 1 kg y el otro 0,5 kg; con el mismo nivel y 1 kg libre gana el de menor identificador y el otro espera; entre dos almacenamientos a igual coste, el de menor identificador, y con coste distinto, el menor.
- [ ] CA-55: GIVEN dos celdas de agua visible, una Inundada y otra Con agua, a distinto coste, y una Seca WHEN elige beber THEN descarta la seca y toma la de menor coste.
- [ ] CA-69, CA-70 y CA-71: GIVEN un colono que decide comer en `t` con 3 kg libres WHEN corren `t` y `t + 1` THEN las libres no cambian en `t` y bajan 1 kg en la fase 1 de `t + 1`; si muere o aborta, la reserva se libera sin consumir; con 0 kg durante 100 pasos no hay comandos ni movimiento, y al entrar 1 kg el colono decide en ese paso y la reserva se aplica en el siguiente.
- [ ] CA-80 y CA-82: GIVEN un almacenamiento con límite 0 o en retirada WHEN un colono quema leña THEN reserva en ambos; y GIVEN la franja `mediodia` y un colono con puesto en una zona con edificio de trabajadores THEN va al edificio más cercano a su puesto, la comida sale de la fuente más cercana a ese edificio y vuelve; un colono sin puesto elige la fuente más cercana a él.
- [ ] Determinismo: el orden de emisión de reservas es por nivel y después por identificador.
- [ ] Rendimiento: la elección de fuente cumple el presupuesto de ADR-0014/0015 con 500 colonos.

## Notas de implementación
- Las reservas usan el mecanismo de recursos y almacenamiento de ADR-0015; hasta que existan sus épicas se usan dobles.
Todo valor nuevo va a `data/` (`needs.jsonc` → radio de búsqueda de fuente si lo hay).

## Fuera de alcance
- Historia 010: la extracción de agua. Historia 006: la cantidad del servicio.

## Archivos
- src/Simulation/Settlers/Needs/SourceSelection.cs
- src/Simulation/Settlers/Needs/ReservationPlanner.cs
- src/Simulation/Settlers/Needs/INeedSources.cs
- tests/Simulation.Tests/Settlers/Needs/SourceSelectionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 006, 007, 008; recursos-y-materiales y entidades (épicas)
- Desbloquea: 010, 013, 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
