# Historia 016: Auditoría de conservación en la partida

> **Épica**: montaje (`production/epics/montaje.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r22-montaje
> **Sesión**: normal
> **Versión del manifiesto**: 2026-12-08b (no incluye ADR-0029: regenerar antes de empezar)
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
- [ ] CA-MON016-1: `ResourceSites` no se puede construir sin auditoría (deja de ser nulable); los tests existentes pasan con una real o un doble explícito.
- [ ] CA-MON016-2: GIVEN entradas, salidas y transferencias aleatorias (semilla fija) THEN al final de cada paso `Check` no da violaciones.
- [ ] CA-MON016-3: GIVEN una violación provocada (doble que pierde una unidad) THEN queda registrada con su paso, recurso y variante en un destino de violaciones que el resultado del paso y el informe de SimCli pueden leer; nada se corrige.
- [ ] CA-MON016-4: tras cargar una partida, la auditoría arranca con el saldo igual a lo que hay en los sitios y no da violaciones falsas.
- [ ] CA-MON016-5: la auditoría no entra en el hash: el hash con y sin violaciones registradas es el mismo.

## Notas de implementación
- `[PREGUNTA: aplicada la recomendada: se comprueba al final de la fase de recursos de cada paso; si el coste por paso se nota en el soak, se pasa a cada cierre de día con deuda]`.
- `[PREGUNTA: aplicada la recomendada: tras cargar, el saldo se reconstruye desde los sitios (en la frontera F4 se cumple por invariante), en lugar de guardarlo]`.
- Actualizar el comentario «none in a game».

## Fuera de alcance
- Registro en la raíz (010a). Aviso al jugador (avisos, sin épica).

## Archivos
- src/Simulation/Resources/ResourceSites.cs
- src/Simulation/Resources/ConservationAudit.cs
- src/Simulation/Resources/IResourceAudit.cs
- tests/Simulation.Tests/Resources/RandomResourceGame.cs y los tests que construyen `ResourceSites`
- tests/Simulation.Tests/Resources/ConservationAuditTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): 2026-12-12, `dotnet test TheGrass.sln --filter "FullyQualifiedName~ConservationAuditTests"`, 5 de 5 fallan:
- `Sites_WithoutAnAudit_CannotBeBuilt`: `Assert.Throws() Failure: No exception was thrown`
- `Load_OfAGameWithAmounts_OpensTheAccountWithWhatTheSitesHold`: `Assert.Empty() Failure: Collection was not empty`
- `Check_AtTheEndOfEveryStep…`, `Check_AUnitThatIsLost…`, `State_WithViolationsRecorded…`: `System.NotImplementedException`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna.
- Desbloquea: 010a, 012.
- En paralelo con: 001, 002, 003, 005, 006, 009.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Sin línea base hasta 017: anotar como desviación.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
