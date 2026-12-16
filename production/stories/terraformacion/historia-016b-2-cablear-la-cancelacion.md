# Historia 016b-2: Cablear la cancelación con los cierres

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r184-escalones (cadena 016b-1, 016b-2)
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
Parte de la historia 016b (ver [índice](historia-016b-cablear-los-cierres.md)): usa el cálculo (016a) y el estado del escalón (016b-1).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 12 y regla 14
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-21c, CA-93e, CA-52, CA-05d (el cierre termina), CA-93i
**Requisitos**: TR-terra-008, TR-terra-002
**ADR**: ADR-0008 (estado: aprobado); ADR-0006 (estado: aprobado)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: primero los cierres que cortan, después los que rellenan, por identificador de borde (lo da el plan de la 016a).
- Prohibido: un cierre que espere tierra.
- Límite: Cerrando siempre termina.

## Criterios de aceptación
- [x] CA-21c, CA-93e: al cancelar un encargo empezado pasa a Cerrando con sus tramos de cierre y solo pasa a Cancelado al terminar el último; sin cierres posibles (o sin empezar) pasa directo.
- [x] CA-52: durante Cerrando la huella es la de los tramos terminados más la de los cierres; lo cancelado queda libre.
- [x] CA-93i: con 69 mm se encarga el cierre; con 70 mm queda escalón abierto por agua, sin pasar por Bloqueado (`IStockpileWater`, mismo umbral que `UnderwaterProcess`).
- [x] Lo reservado se devuelve antes de calcular los cierres y un cierre que rellena y encuentra su tierra la reserva entera en ese paso.

## Notas de implementación
- `CancelWorkOrderHandler` conserva su constructor de 3 parámetros (sin cierres); el de cierres es `internal` porque `ClosingBatters` lo es.
- `ClosingSurroundings` es el adaptador de `IClosingSurroundings` (caminos, edificios, huellas ajenas, agua, acopios mojados).
- `EarthReservations.AvailableEarthCm3`: la tierra que un relleno puede reservar ya (acopios y lo que guardan los cortes del encargo).
- Un relleno de cierre que necesita la tierra de los cortes de su mismo cierre queda sin reserva: es la 016b-3 (D121).

## Fuera de alcance
- La reserva que cuenta la tierra de los cortes del mismo cierre aunque no estén terminados (D121, CA-74, CA-41b con corte) y el cierre en `ReserveEarthHandler`/`CommittedEarth`: 016b-3. Vaciado: 016c. Cancelar un encargo Bloqueado: 025.

## Archivos
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/ClosingSurroundings.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrders.cs (`SetFootprint`)
- src/Simulation/World/Terraforming/EarthReservations.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs (`Terrain`)
- tests/Simulation.Tests/World/Terraforming/CancelClosingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial**: `d85d8305`, 5 de 6 en `CancelClosingTests` fallan con `NotImplementedException`.
**Verde final**: `065171a4`, 6 de 6 y 612 rápidas de Terraforming en verde; `dotnet format` limpio.

## Revisión de código
Fecha: 2026-12-15 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: los de la lista.
1. `CancelWorkOrderHandler` tiene dos constructores y usa `!` sobre los colaboradores de cierre — Consecuencia: legibilidad — Propuesta: un único colaborador `ClosingWork` cuando la composición real exista (hoy solo los tests lo construyen).
2. `ClosingSurroundings` repite la fórmula del umbral de entrada de `UnderwaterProcess` — Consecuencia: dos sitios que cambiar a la vez — Propuesta: extraerla a `Stockpiles` en la 016b-3 o la 016c.
3. Las sugerencias de la revisión de la 016a (`Close`/`CauseOf` con 4 parámetros, `OwnersOf`) no se tocan: esta historia no cambia esos métodos.

## Dependencias
- Depende de: 016a, 016b-1.
- Desbloquea: 016b-3.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (La composición real no usa aún el cierre: solo cambia el hash por la 016b-1.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
