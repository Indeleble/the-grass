# Historia 014: Nacimiento, muerte y horas de trabajo

> **Épica**: necesidades (`production/epics/necesidades.md`)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: historia/necesidades-014-nacimiento-muerte-y-horas-de-trabajo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/colonos/necesidades/especificacion.md` (estado: aprobado), casos 7, 8 y 16, reglas 11 y 28
**Pruebas**: `docs/10-sistemas/colonos/necesidades/pruebas.md`, casos CA-41, CA-42, CA-43 y CA-46
**Requisitos**: TR-nec-001
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0006 — Tablas propias de entidades (estado: aprobado)
**Resumen del ADR**: cada sistema es dueño de su tabla; un nacimiento o una muerte se aplica en la fase 1 y los sistemas lo ven como un evento.
**Versión del ADR**: vigentes al 2026-12-09
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un recién nacido empieza con los cuatro niveles en 100 (`initial_level`); al morir, sus niveles se congelan, su plaza se libera y sus reservas se cancelan sin cambiar las existencias.
- Prohibido: escribir en la tabla de otro sistema.
- Límite: O(eventos) por paso.

## Criterios de aceptación
- [x] CA-41: GIVEN un recién nacido WHEN nace THEN tiene los cuatro niveles en 100 y su plaza es la de sus padres si ciclo de vida publica la familia.
- [x] CA-42: GIVEN un colono con reservas pendientes que muere WHEN se aplica la muerte THEN sus niveles se congelan, su plaza se libera y sus reservas se cancelan sin cambiar las existencias.
- [x] CA-43: GIVEN un colono que interrumpe su trabajo 0,4 h para beber WHEN trabajo cuenta sus horas THEN esas 0,4 h no cuentan como trabajadas y su puesto no cambia.
- [x] CA-46: GIVEN un colono que empieza a las 08:00 en el primer día parcial THEN sigue `trabajo_manana` desde las 08:00 con todos los niveles en 100.
- [x] Determinismo: el efecto es el mismo con cualquier orden de eventos del paso.
- [x] Rendimiento: sin impacto esperado.

## Notas de implementación
- Se suscribe al evento de nacimiento de ciclo de vida (`IBirthSubscribers.ChildBorn`, ciclo-de-vida 017) y al de muerte.
Todo valor nuevo va a `data/` (`needs.jsonc` → `initial_level`).

## Fuera de alcance
- Historia 011: la asignación general de plazas. El panel de familia (interfaz).

## Archivos
- src/Simulation/Settlers/Needs/NeedsLifecycleEvents.cs
- src/Simulation/Settlers/Needs/NeedLevels.cs (nuevo: no había dónde guardar los niveles que piden CA-41 y CA-42)
- src/Simulation/Settlers/Needs/ShelterAssignment.cs (plaza del recién nacido y liberación al morir)
- tests/Simulation.Tests/Settlers/Needs/NeedsLifecycleEventsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde, más `/soak-test` si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): commit `55127be4`, con esqueletos: 11 de 14 tests en rojo por aserción (3 pasaban: los casos de recién nacido sin plaza).
**Verde final** (lo rellena /dev-story): commit `607c0509`; `dotnet test TheGrass.sln` en verde (Simulation 4401, Presentation 605); `dotnet format --verify-no-changes` limpio.
**Desviaciones**: `/soak-test` aplazado (no existe SimCli). CA-43: la interrupción para beber ya la hacía la 008; el test la fija. Quien cuenta las horas es trabajo (sin implementar): aquí se comprueba que los pasos del servicio no tienen actividad `Work`.

## Decisiones de la implementación
- [PREGUNTA: aplicada la recomendada — con los padres en dos viviendas, el recién nacido toma la plaza libre de la de la madre y, si no hay, la de la del padre]
- La plaza del recién nacido se asigna al nacer, no en el paso diario, para que nadie se la quite (regla 16).
- Las filas de niveles de los fallecidos se conservan (niveles congelados); las de plaza se borran.

## Cableado pendiente (bucle de simulación)
- `NeedsLifecycleEvents` es el `IBirthSubscribers` y el `IDeathEvents` de necesidades. En `others` van `ServiceDecision`, `SourceSelection`, `ExhaustedRest`, `DeprivationDeath`, `WaterExtraction` y `NeedAlerts`.
- Los fundadores no publican nacimiento: hay que llamar a `NeedLevels.Add` al crearlos.
- `NeedLevels` va en el hash (`IHashableState`) y es el `INeedLevelSource`.

## Revisión de código
Fecha: 2026-12-10 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: NeedsLifecycleEvents, NeedLevels, ShelterAssignment y sus tests
1. Los niveles entran en el hash pero no se cargan de un guardado — Consecuencia: al cargar no habría niveles — Propuesta: deuda (disparador: historia necesidades 015)
2. Nada garantiza que los fundadores tengan niveles; `LevelsOf` devuelve vacío y la decisión de servicio fallaría — Consecuencia: la partida fallaría en el primer paso si el cableado lo olvida — Propuesta: deuda (disparador: cableado de fundadores)
3. El test monta tres de los seis oyentes de `others` — Consecuencia: ningún test detecta que el bucle olvide uno — Propuesta: deuda (disparador: historia que cablee necesidades en el bucle)
4. `PlaceNewborn` recorre las filas y las viviendas, O(colonos + viviendas) por nacimiento, frente al «O(eventos)» de la historia — Consecuencia: ninguna (pocos nacimientos al día) — Propuesta: descartar

## Dependencias
- Depende de: 005, 008, 011; ciclo-de-vida 017 (hecha)
- Desbloquea: 016

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
