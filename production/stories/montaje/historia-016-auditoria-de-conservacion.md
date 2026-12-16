# Historia 016: Auditoría de conservación en la partida

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r22-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-12
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada), F3 y F4 (conservación)
**Requisitos**: [PREGUNTA: aplicada la recomendada: el TR de conservación de recursos del registro; la principal lo confirma al indexar]
**ADR**: ADR-0029 (aprobado), D3 puntos 5 y comprobaciones («si falta la auditoría de conservación … la raíz falla al montar»)
**Resumen del ADR**: la auditoría de conservación es parte del mundo montado, no instrumentación opcional; si falta, la raíz falla al montar.
**Versión del ADR**: ADR-0029 2026-12-12
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Resuelve**: M3
**Comprobado en el código (2026-12-12)**: `ResourceSites.Audit` es `IResourceAudit?` con el comentario «Test instrumentation, none in a game» (`ResourceSites.cs:55`); `ConservationAudit(IContentTable<ResourceDefinition>)` cuenta entradas y salidas desde el primer paso y `Check(ResourceSites)` devuelve violaciones; no es estado (ni hash ni guardado), así que tras cargar su saldo empezaría en cero.

## Criterios de aceptación
- [x] CA-MON016-1: `ResourceSites` no se puede construir sin auditoría (deja de ser nulable); los tests existentes pasan con una real o un doble explícito. (`Sites_WithoutAnAudit_CannotBeBuilt` y la batería)
- [x] CA-MON016-2: GIVEN entradas, salidas y transferencias aleatorias (semilla fija) THEN al final de cada paso `Check` no da violaciones. (`Check_AtTheEndOfEveryStepOfRandomMovements_RecordsNothing`)
- [x] CA-MON016-3: GIVEN una violación provocada (doble que pierde una unidad) THEN queda registrada con su paso, recurso y variante en un destino de violaciones que el resultado del paso y el informe de SimCli pueden leer; nada se corrige. (`Check_AUnitThatIsLost_…`; el destino es `ConservationCheck.Violations`, sin conectar hasta 010a/010b)
- [x] CA-MON016-4: tras cargar una partida, la auditoría arranca con el saldo igual a lo que hay en los sitios y no da violaciones falsas. (`Load_OfAGameWithAmounts_…`)
- [x] CA-MON016-5: la auditoría no entra en el hash: el hash con y sin violaciones registradas es el mismo. (`State_WithViolationsRecorded_IsTheSameAsWithout`, sobre los bytes de estado de recursos)

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: se comprueba al final de la fase de recursos de cada paso; si el coste por paso se nota en el soak, se pasa a cada cierre de día con deuda]`.
- `[PREGUNTA: aplicada la recomendada: tras cargar, el saldo se reconstruye desde los sitios (en la frontera F4 se cumple por invariante), en lugar de guardarlo]`.
- Actualizar el comentario «none in a game».

## Fuera de alcance
- Registro en la raíz (010a). Aviso al jugador (avisos, sin épica).

## Archivos
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/ConservationAudit.cs (incluye `ConservationCheck` y `RecordedViolation`)
- src/Simulation/Resources/IResourceAudit.cs
- src/Simulation/Resources/ResourceState.cs
- src/Simulation/Resources/ResourceCommands.cs
- src/Simulation/Resources/TransferHandlers.cs
- tests/Simulation.Tests/Resources/: ConservationAuditTests.cs y ResourceAuditDoubles.cs (nuevos), RandomResourceGame.cs, ConservationRandomTests.cs, RemovedStorageTests.cs, ResourceContinuityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-12, `dotnet test TheGrass.sln --filter "FullyQualifiedName~ConservationAuditTests"`, 5 de 5 fallan:
- `Sites_WithoutAnAudit_CannotBeBuilt`: `Assert.Throws() Failure: No exception was thrown`
- `Load_OfAGameWithAmounts_OpensTheAccountWithWhatTheSitesHold`: `Assert.Empty() Failure: Collection was not empty`
- `Check_AtTheEndOfEveryStep…`, `Check_AUnitThatIsLost…`, `State_WithViolationsRecorded…`: `System.NotImplementedException`
**Verde final** (lo rellena /dev-story): 2026-12-12, `dotnet build` sin warnings, `dotnet format --verify-no-changes` y `dotnet test TheGrass.sln`: 7857 pasan, 1 omitido, 0 fallan.
**Test corregido**: `Check_AUnitThatIsLost_…` daba por hecho que la primera entrada era en el paso 1 (es en el 2); compara con el paso en que se perdió la unidad (commit aparte).

## Decisiones y desviaciones
- `[PREGUNTA: aplicada la recomendada: cada violación se registra una vez por tipo, recurso y variante, con el paso en que se vio primero; registrarla en cada paso crecería sin fin]`.
- `[PREGUNTA: aplicada la recomendada: la comprobación es el proceso `resources.audit` (fase 1, cada paso, tras aplicar los comandos, que es cuando cambian las cantidades); lo registra 010a]`.
- `ResourceState` conserva un constructor sin auditoría que crea una real; `ResourceSites` sí la exige.
- El test de la historia 010 (CA-REC010-3, «sin instrumentación») pasa a comprobar que el estado no depende de qué auditoría mire: ADR-0029 hace obligatoria la auditoría.
- Sin soak (no hay línea base hasta 017).

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 012.
- En paralelo con: 001, 002, 003, 005, 006, 009.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `src/Simulation/Resources/` (autorrevisión, sin sesión aparte)
1. `ConservationCheck` asigna memoria en cada paso (`Check` copia todos los sitios) — Consecuencia: el coste crece con los sitios y los lotes — Propuesta: medir con SimCli; si se nota, comprobar al cierre del día (nota de implementación).
2. `resources.audit` es un proceso nuevo que no está en las notas de ADR-0002 ni en el glosario de identificadores — Consecuencia: la lista dorada de 010a no tiene fuente documental — Propuesta: deuda (disparador: 010a).
3. Nadie registra `ConservationCheck` ni lee `Violations` todavía — Consecuencia: en una partida la comprobación no corre hasta montar la raíz — Propuesta: deuda (disparador: 010a registra el proceso; 010b lo escribe en el informe de SimCli).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
