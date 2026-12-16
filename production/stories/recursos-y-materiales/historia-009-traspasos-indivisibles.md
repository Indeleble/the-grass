# Historia 009: Traspasos indivisibles entre almacenamiento, tránsito y obra

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r3-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), reglas 6d, 8, 9 y 14; Estados
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-11c, CA-17c, CA-17d, CA-17e, CA-17h, CA-18d, CA-18e
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado)
**Resumen del ADR**: cada traspaso, entrada o salida es una sola operación atómica de recursos, aplicada en la fase 1; si ya no es posible, se rechaza sin cambios.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: se aplica entero o nada; instante solo en tipos `ITimedCommand`.
- Prohibido: aplicar un comando en el paso en que se emite.
- Límite: —

## Criterios de aceptación
- [ ] CA-17d y CA-17e: recorrido reservada → tránsito → obra → consumida, y cancelación de obra, con las cuentas exactas.
- [ ] CA-17c y CA-17h: reservas y compromisos viajan; cancelados en viaje, llegan libres.
- [ ] CA-11c: lo recuperado entra en el almacenamiento declarado o como montón.
- [ ] CA-18d y CA-18e: lo nuevo nace en su sitio, en tránsito directo o hacia el almacenamiento declarado.
- [ ] CA-REC009-5: un traspaso imposible al aplicarse se rechaza sin cambios y el emisor lo sabe.
- [ ] Determinismo: orden total.
- [ ] Rendimiento: sin impacto sin traspasos.

## Notas de implementación
- Transporte y obras son emisores falsos en los tests.

## Fuera de alcance
- Celda libre (historia 013). Recorrido y coste del transporte: logística.

## Archivos
- src/Simulation/Resources/TransferCommands.cs
- src/Simulation/Resources/TransferHandlers.cs
- src/Simulation/Resources/ResourceState.cs
- tests/Simulation.Tests/Recursos/TransferTests.cs
- tests/Simulation.Tests/Recursos/NewResourceBirthTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~TransferTests"`: Con error 9, Superado 1 (los comandos de traspaso no tienen manejador; `Recovered_…` ya pasaba con `resources.enter`/`enter_loose`).
**Verde final** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Resources|FullyQualifiedName~CommandRules"`: 223 correctas, 0 errores; build sin warnings.

Criterios (`TransferTests`): CA-17d `Transfer_FromReservedToConsumed_…` y `Leave_FromAReservation_…` · CA-17e `PickUp_FromACancelledWork_…` · CA-17c `Emptying_AStorage_…` · CA-17h `Cancel_AndRelease_DuringTheTrip_…` · CA-11c `Recovered_…` · CA-18d/18e `EnterTransit_NewEarthForAFarHeap_…` y `PickUpAndDeliver_ThroughPiles_…` · CA-REC009-5 `Transfer_ThatCannotBeDone_…` · determinismo: orden de la cola (`PickUp`/`Deliver` por comando) y `ExportThenImport_…`. CA-18d (a), en un almacenamiento del sitio, es `resources.enter`. Soak aplazado (también el exigido por el tipo Integración).

Archivos reales (6): `TransferCommands.cs`, `TransferHandlers.cs`, `ResourceSites.cs`, `ResourceState.cs`, `ResourceCommands.cs`, `ReservationCommands.cs`. Los tests de nacimiento van en `TransferTests.cs`.

**Desviaciones y decisiones** (`[PREGUNTA: aplicada la recomendada]` todas):
- Un traspaso son dos operaciones indivisibles: `resources.pick_up` (almacenamiento, montón u obra → carga nueva) y `resources.deliver` (carga → almacenamiento, obra nueva o existente, o montón). `resources.enter_transit` hace nacer una carga.
- Una carga puede guardar reserva y compromiso; `cancel_reservation` y `release_commitment` valen también sobre ella.
- Al entregar parte de una carga, va primero lo reservado (antes lo que salió de libre), luego lo comprometido por grupo ascendente.
- `resources.leave` admite `Reservation` para el modo de validación (de reservada a consumida).
- Una carga que se queda vacía deja de existir; una obra vacía sigue hasta que su dueño decida.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los seis de arriba
1. Cualquier sistema o mod puede mover cantidades: los traspasos no comprueban dueño, como las reservas — Consecuencia: un mod podría vaciar una obra ajena — Propuesta: deuda (disparador: primer comando de recursos en `ModApi`).
2. Un `pick_up` crea una carga por comando; vaciar un almacenamiento son varios cargas — Consecuencia: ninguna — Propuesta: descartar.

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-006-entradas-y-salidas-con-dueno.md; production/stories/recursos-y-materiales/historia-008-reservas.md; production/stories/recursos-y-materiales/historia-012-montones-como-sitios.md
- Desbloquea: historia 010; logística

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
