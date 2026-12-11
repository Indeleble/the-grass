# Historia 008: Reservas y compromisos

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r1-recursos
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), regla 8 y Estados
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-15, CA-16, CA-17, CA-17b, CA-17f, CA-17g
**Requisitos**: TR-recur-001
**ADR**: ADR-0003 — Comandos (D6, aprobado)
**Resumen del ADR**: un comando es una operación atómica aplicada por su dueño en el orden total de la cola.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: referencias como IDs; cantidades `long`; interfaces de escritura solo en manejadores.
- Prohibido: resolver por el orden de un contenedor.
- Límite: índices a escala, ADR-0015.

## Criterios de aceptación
- [x] CA-15: todo o nada pide 8 de 7 y recibe 0; parcial recibe 7; la respuesta dice lo concedido. — `Reserve_MoreThanThereIs_GrantsByTheModeAndSaysHowMuch`
- [x] CA-16: dos peticiones en el mismo paso se resuelven por el orden de la cola, igual en dos ejecuciones. — `Reserve_TwoInTheSameStep_AreServedInTheOrderOfTheQueue`
- [x] CA-17 y CA-17b: cancelar devuelve a libre o comprometido en el mismo sitio; el comprometido pasa a reservado sin pasar por libre. — `Cancel_AReservation_…`, `Cancel_AReservationTakenFromACommitment_…`, `Reserve_OfItsOwnCommitment_NeverPassesThroughFree`, `Reserve_ForAGroup_TakesItsCommitmentFirst_…`
- [x] CA-17f: liberar compromiso. CA-17g: no disponible deja reservable 0 sin tocar reservas. — `ReleaseCommitment_MakesItFree_AndTheStockDoesNotChange`, `SetStorageAvailability_Unavailable_…`
- [x] Determinismo: orden total de comandos. — la teoría de CA-16 compara los bytes del estado de dos ejecuciones
- [x] Rendimiento: sin impacto sin reservas. — sin reservas no hay ningún `Hold` ni proceso por paso

## Notas de implementación
- Quién va primero y de qué almacenamiento se toma lo decide el consumidor.
- La reserva entra en hash y guardado.

## Fuera de alcance
- Viajes de lo reservado: historia 009.

## Archivos
- src/Simulation/Resources/Reservations.cs
- src/Simulation/Resources/ReservationCommands.cs
- src/Simulation/Resources/ResourceState.cs
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/Stock.cs
- tests/Simulation.Tests/Resources/ReservationTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Recursos/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Tests.Resources.ReservationTests"` con solo las firmas: 16 de 16 fallan con `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story): build sin warnings, `dotnet format --verify-no-changes` limpio, `dotnet test TheGrass.sln`: 627 (Presentation) + 5381 (Simulation) superados, 0 fallos. Soak aplazado (no existe SimCli).

Commits: test `180b81ef` → feat `c7d5b702`.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] Una reserva no tiene identidad propia: cada almacenamiento guarda lo reservado por variante y, de ello, lo que salió de cada compromiso. Se cancela por sitio, variante, grupo y cantidad. Se descartó identificarla por el ticket del comando porque el índice del emisor cambia al cambiar los mods cargados.
- [PREGUNTA: aplicada la recomendada] Al cancelar con grupo vuelve primero a su compromiso y el resto a libre; no se comprueba que quien cancela sea quien reservó.
- [PREGUNTA: aplicada la recomendada] Un grupo reserva primero su comprometido y después lo libre.
- Reservar sin nada que conceder se aplica con resultado 0; se rechaza si el sitio no es un almacenamiento o no está disponible.
- Solo sistemas y mods envían estos comandos (el jugador no mueve recursos a mano, regla 13). `resources.reserve`, `resources.cancel_reservation`, `resources.release_commitment`, `resources.set_storage_availability`.
- Comprometer sigue siendo una escritura interna: el compromiso nace con las entradas, que son de la historia 006.

## Revisión de código
Fecha: 2026-12-11 · Autorrevisión (misma sesión) · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `Reservations.cs`, `ReservationCommands.cs`, `ResourceSites.cs`, `Stock.cs`, `ResourceState.cs`
1. Los cuatro comandos de recursos no tienen `ICommandCodec` (como los de `settlers`) — Consecuencia: `CommandQueueState` lanza en el hash y el guardado de una partida que los registre — Propuesta: deuda (disparador: la raíz de composición que registre estos comandos, o la historia 006). `LotVariant` guarda enteros de carga: el codec tiene que escribir los ids de texto.
2. Cancelar no comprueba quién reservó — Consecuencia: un consumidor con un error puede cancelar lo reservado por otro — Propuesta: deuda (disparador: historia 006, dueños por tipo de cambio).
3. `ResourceSites.cs` tiene 324 líneas, sobre el umbral orientativo de 300 — Consecuencia: ninguna hoy — Propuesta: deuda (disparador: historia 009; sacar la clase `Site` a su archivo).

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-007-existencias-f3.md; épica comandos
- Desbloquea: historia 009

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-11 · **Criterios**: 6 de 6 · **Desviaciones**: soak aplazado (no existe SimCli) · **Evidencias**: `ReservationTests`; test `180b81ef` antes que feat `c7d5b702`; al cerrar, build completo sin warnings y `dotnet format --verify-no-changes` limpio; batería no repetida (última pasada tras integrar la ronda 1: 5687 de Simulation y 641 de Presentation en verde)
**Revisión**: autorrevisión de la sesión que implementó (sin contexto limpio), APPROVED WITH SUGGESTIONS (la sugerencia 3, sin consecuencia hoy, no se anota como deuda) · **Captura revisada por**: N/A
**Veredicto**: COMPLETE WITH NOTES · **Deuda**: TD-378, TD-379

## Decisiones fuera del diseño
- Las de «Decisiones propias», con su marca `[PREGUNTA: aplicada la recomendada]`: pendientes de que el usuario las confirme; no bloquean.
