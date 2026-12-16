# Historia 026: Vaciar lo pisado: acopios y almacenamientos

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-026-vaciar-lo-pisado
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 5 (acopio dentro de una huella; vaciado); `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (aprobado), regla 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94d, CA-94e, CA-94f, CA-94i, CA-94j
**Requisitos**: TR-terra-002
**ADR**: ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), ocupación
**Resumen del ADR**: el vaciado es un tramo más del encargo, antes de los que tocan esas celdas.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro (el almacenamiento, por su puerto).
- Prohibido: perder contenido.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-94d: un encargo cuya huella pisa un acopio con contenido (con parte reservada para otro) es construible; lleva un tramo de vaciado antes de los que tocan el acopio, el contenido va al siguiente por cercanía y la reserva ajena le sigue.
- [ ] CA-94e: con 70 mm de agua sobre el acopio pisado, el vaciado queda Bajo agua y los tramos que lo tocan no empiezan; al bajar el agua, sigue.
- [ ] CA-94f: un acopio que el jugador coloca sobre celdas de un camino construido se acepta y esas celdas dejan de poder pisarse.
- [ ] CA-94i y CA-94j: lo mismo con un almacenamiento pisado: vaciado al otro almacenamiento con hueco, con sus reservas; con agua, espera.

## Notas de implementación
- El almacenamiento llega por un puerto con un doble (su épica no existe todavía). El agua, por la interfaz de la 010b-1.
- CA-92 de caminos (un camino que pisa un almacenamiento) usa el mismo vaciado; lo encarga caminos por el puerto de la 014a.

## Fuera de alcance
- Plantas y montones pisados (024).

## Archivos
- src/Simulation/World/Terraforming/ClearingOfStores.cs
- src/Simulation/World/Terraforming/IStoragePort.cs
- src/Simulation/World/Terraforming/SegmentPlan.cs
- tests/Simulation.Tests/World/Terraforming/ClearingOfStoresTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (commit 29ba5657): los 9 tests de `ClearingOfStoresTests` fallan con `NotImplementedException` (firmas sin cuerpo).
**Verde final** (commit 0f314153): los 9 en verde; `Category!=Slow` de la solución en verde salvo 2 tests de arquitectura (el editor de terreno y `IStorageSites` solo se dan a manejadores), corregidos dando el almacenamiento por llamada y devolviendo las ediciones de terreno; esos tests, los de Terraforming (567 rápidas, 12 lentas) y el formato, en verde. Sin soak (decisión de la sesión).

## Decisiones de diseño
- El vaciado de un acopio es atómico (`IStorageSites.Move`); el coste del transporte lo lleva el trabajo del tramo. Lo reservado o comprometido viaja con su reserva por `IReservationCarrier` (su dueño la reasigna).
- Un almacenamiento de logística lo vacía su dueño por `IStoragePort.Empty`; terraformación solo decide cuándo (agua) y el orden.
- Si los demás acopios no tienen sitio, no se mueve nada (`NoRoom`): no se pierde contenido. [PREGUNTA: aplicada la recomendada — el desbordamiento a un acopio automático nuevo queda sin hacer: pendiente de decidir con quien cablee el tramo]
- CA-94f: ya se cumplía con el cierre por contenido de `Stockpiles.OccupancyOf`; el test lo fija.

## Pendiente de cablear (fuera de los 4 archivos)
`SegmentOrder` (pone los vaciados antes de los cortes), `WorkOrderValidation.SegmentsOf`/`Definition` (crea los tramos `SegmentTask.Emptying` desde `plan.Clearings`) y el manejador que llama a `ClearingOfStores.Clear` y aplica las ediciones, con `UnderwaterProcess` para el estado Bajo agua del tramo.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: ClearingOfStores.cs, IStoragePort.cs, SegmentPlan.cs
1. `RoomsOutside` hace `footprint.Contains` sobre una colección que puede ser un array: coste lineal por celda con huellas grandes — Consecuencia: lentitud solo con huellas muy grandes — Propuesta: medir con SimCli al cablear el tramo.
2. El tramo de vaciado aún no está en `SegmentOrder` ni en la validación — Consecuencia: ningún encargo real lo ejecuta hasta cablearlo — Propuesta: historia 016 o una de cableado (disparador: CA-94h).

## Dependencias
- Depende de: production/stories/terraformacion/historia-010b-2a-sobrante-y-acopio-automatico.md y production/stories/terraformacion/historia-008-aplicar-tramo-en-validacion.md
- Desbloquea: historia 016 de esta épica (CA-94h)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
