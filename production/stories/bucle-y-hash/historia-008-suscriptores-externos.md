# Historia 008: Suscriptores externos de la fase 4

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/cadena-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (fase 4)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23b, CA-23e
**Requisitos**: TR-tiempo-012, TR-tiempo-013
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D2, D4; ADR-0003 D10
**Resumen del ADR**: los suscriptores externos solo leen y emiten, ordenados por identificador ordinal, nunca por carga, y entregados anuncio por anuncio.
**Versión del ADR**: ADR-0002 2026-12-01; ADR-0003 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: fase 4 solo lee y emite; orden por ID.
- Prohibido: orden de carga.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [x] CA-23e (a, f): suscriptores «b» y «a», y «Z» y «a», corren en orden ordinal de identificador.
- [x] CA-23e (b, e1, e2): corren después de los pasos diarios, anuncio por anuncio, y sus comandos se aplican en ese orden en k + 1. **(e2) resuelto por corrección de `pruebas.md` (decidido el 2026-12-10, la hace la sesión principal):** los comandos se aplican en k + 1 por emisor y, dentro de cada uno, por orden de entrega (ADR-0003 D4). — `Run_Subscribers_ReadWhatTheDailyStepLeft`, `Run_YearClose_DeliversAnnouncementByAnnouncement`, `Run_CommandsOfEveryDelivery_ApplyInTheNextStepByEmitterAndDelivery`
- [x] CA-23e (g) y CA-23b: un suscriptor que no es mod emite con origen sistema; ninguno se aplica en k.
- [x] CA-23e (c1, c2): un suscriptor falso que lanza una excepción queda registrado con su emisor, sus comandos se descartan y el estado no cambia.

## Notas de implementación
- Con suscriptores falsos; los de mod llegan por `ModApi` (ADR-0021, aprobado; historia 023).
- Usa el ámbito de retención de comandos (comandos 011).

## Fuera de alcance
- Historia 023: mods reales.

## Archivos
- src/Simulation/Loop/IStepSubscriber.cs
- src/Simulation/Loop/SubscriberPhase.cs
- tests/Simulation.Tests/Loop/SubscriberPhaseTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): con el esqueleto (`SubscriberPhase.Run` vacío y sin validar), 11 de 12 casos de `SubscriberPhaseTests` en rojo (`Actual: []` o «No exception was thrown»). El que pasaba es el negativo «un paso que no cierra el día no entrega nada».
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` 4325 (Simulation) + 605 (Presentation), sin fallos (pruebas de rendimiento omitidas); build sin avisos y `dotnet format --verify-no-changes` limpio.
**Desviaciones**: /soak-test aplazado (no existe SimCli). Se trabaja con el manifiesto vigente, no con el 2026-12-03c de la cabecera. CA-23e (e2) y ADR-0003 D4 se contradicen: el criterio pide los comandos en el orden de entrega (a-día, b-día, a-estación…), y la clave aprobada (origen, emisor, secuencia) los agrupa por emisor (a-día, a-estación, a-año, b-día…). Decidido (2026-12-10): se sigue el ADR (el test fija ese orden) y se corrige CA-23e (e2) en `pruebas.md`.
**Decisiones de implementación**:
- `SubscriberPhase` es un `IStepProcess` de la fase 4 (`loop.subscribers`): no cambia `SimulationStep`. Todo suscriptor recibe todos los anuncios y filtra; no declara a cuáles se suscribe.
- Cada entrega a un mod es una llamada con retención (comandos 011): si lanza, se descarta solo lo de esa entrega, y el mod sigue recibiendo las siguientes (ADR-0021 D8: sin suspensión).
- Decidido (2026-12-10): solo se contienen las excepciones de los mods. Un suscriptor de origen sistema que lanza es un defecto del juego y la excepción se propaga, como en un proceso.
- El sumidero de errores es `ISubscriberErrorSink` (identificador y excepción); es diagnóstico, no estado.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-007-anuncios-y-fase-del-reloj.md; production/stories/comandos/historia-011-retencion-por-llamada-de-mod.md
- Desbloquea: historia 023 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [ ] /revisar-codigo aprobado. (No ejecutada: autorrevisión.)

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión, sin subagentes) · Archivos: IStepSubscriber.cs, SubscriberPhase.cs, SubscriberPhaseTests.cs
1. CA-23e (e2) contradice la clave de orden de ADR-0003 D4 — Consecuencia: el criterio no se puede marcar y un mod no puede contar con el orden entre emisores — Propuesta: corregir `pruebas.md` con `/propagate-design-change` (o revisar ADR-0003 si se quiere el orden de entrega).
2. Un mod que emite un tipo registrado pero sin manejador pasa la retención y lanza en `ModCommandScope.Commit`, fuera de la contención — Consecuencia: un mod con ese error tira la partida — Propuesta: deuda (disparador: historia 023, al exponer tipos en `ModApi`). Anotada como TD-310.

## Notas de cierre
**Cerrada**: 2026-12-10 · **Criterios**: 4 de 4 (CA-23e (e2) resuelto por la corrección pendiente de `pruebas.md`) · **Desviaciones**: soak aplazado (no existe SimCli, aceptada por el usuario); sin `/revisar-codigo`, solo autorrevisión sin contexto limpio (aceptada); manifiesto de la cabecera (2026-12-03c) anterior al vigente · **Evidencias**: `tests/Simulation.Tests/Loop/SubscriberPhaseTests.cs`; al cerrar, build sin avisos, format limpio y 4492 (Simulation) + 605 (Presentation) tests en verde
**Revisión**: APPROVED WITH SUGGESTIONS (autorrevisión) · **Captura revisada por**: N/A

## Decisiones fuera del diseño
- Los comandos de los suscriptores se agrupan por emisor, según ADR-0003 D4 (`SubscriberPhase.cs`) · se queda, 2026-12-10
- Todo suscriptor recibe todos los anuncios y filtra (`IStepSubscriber.cs`) · se queda, 2026-12-10
- Cada entrega a un mod se retiene por separado y el mod no se suspende si lanza (`SubscriberPhase.cs`) · se queda, 2026-12-10
- Solo se contienen las excepciones de los mods; las de un suscriptor del sistema se propagan (`SubscriberPhase.cs`) · se queda, 2026-12-10
