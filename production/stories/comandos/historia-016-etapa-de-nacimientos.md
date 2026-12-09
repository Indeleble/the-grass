# Historia 016: Etapa de nacimientos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: historia/comandos-016-etapa-de-nacimientos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

> **Origen (2026-12-09, decisión del usuario):** TD-272 y la pregunta abierta de ciclo-de-vida 017. Para que las muertes se apliquen antes que los nacimientos aunque las emita `needs` (que va detrás de `lifecycle` en el orden de emisores), se añade una tercera etapa de aplicación, `Births`, tras `General`. Nota posterior en ADR-0003 del mismo día.

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), regla 16 y caso límite C17; pruebas CA-36 y CA-80
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-36 y CA-80 (el orden entre muertes y nacimientos)
**Requisitos**: TR-ciclo-007
**ADR**: ADR-0003 — Comandos (estado: aprobado), D4 y su nota posterior del 2026-12-09
**Resumen del ADR**: la clave de orden es (paso, etapa, instante, origen, emisor, secuencia); la etapa decide antes que el origen; hay una lista fija de tipos por etapa fijada por un test.
**Versión del ADR**: ADR-0003 2026-11-30 (con notas hasta 2026-12-09)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la etapa va antes que el instante y el origen en la clave; la lista de tipos de cada etapa especial está fijada por un test.
- Prohibido: que un mod declare una etapa distinta de `General`; más etapas sin nueva decisión del usuario.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [ ] CA-C016-1: GIVEN un comando de la etapa `Births` emitido por un emisor anterior (`lifecycle`) y uno de la etapa `General` emitido por otro posterior (`needs`) en el mismo paso WHEN se aplica el paso THEN el de `General` se aplica antes, con independencia del orden de emisión y de llegada; `Terrain` sigue yendo antes que `General`.
- [ ] CA-C016-2: GIVEN la clave de orden WHEN dos claves difieren en la etapa THEN manda la etapa (`Terrain` < `General` < `Births`) aunque el instante, el origen o el emisor digan lo contrario.
- [ ] CA-C016-3: GIVEN el registro de tipos WHEN un tipo declara la etapa `Births` THEN solo se admite `lifecycle.give_birth`, y un tipo de un mod que la declare falla al registrarse; un test fija la lista de tipos de `Births` como la de `Terrain`.
- [ ] CA-C016-4: GIVEN el registro de órdenes del jugador (008) WHEN se repite una partida con comandos de las tres etapas THEN el orden de aplicación es el mismo.

## Notas de implementación
- `ApplyStage` gana `Births = 2` (`CommandOrigin.cs`); `GiveBirthCommand.cs` declara la etapa; el registro de tipos comprueba quién puede declararla.
- El códec de la cola (comandos 013) escribe la etapa como un byte: no cambia su forma, pero su test de la lista de etapas debe incluir el valor nuevo.
- Los tests existentes que enumeran etapas (`CommandKeyTests`, `CommandQueueTests`, `CommandTypeRegistryTests`) se amplían.
- Ciclo-de-vida 017 depende de esta historia: su handler de `give_birth` ya encuentra las muertes del paso aplicadas.

## Fuera de alcance
- Aplicar el nacimiento (ciclo-de-vida 017). Cualquier otra etapa.

## Archivos
- src/Simulation/Commands/CommandOrigin.cs
- src/Simulation/Commands/CommandTypeRegistry.cs
- src/Simulation/Settlers/Lifecycle/GiveBirthCommand.cs
- tests/Simulation.Tests/Commands/CommandKeyTests.cs
- tests/Simulation.Tests/Commands/CommandQueueTests.cs
- tests/Simulation.Tests/Commands/CommandTypeRegistryTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (commit `test(comandos-016)`): 4 tests en rojo de 100 en las cuatro clases tocadas: `Register_BirthsStageForAnotherType_FailsNamingTheId` (2 casos: «No exception was thrown»), `PregnancyTests.Declaration_IsSentBySystemsOnly` (esperaba `Births`, daba `General`) y `BirthsStage_IsDeclaredByGiveBirthAlone` (lista vacía en lugar de `lifecycle.give_birth`). Los tests de clave y de cola pasan con solo el valor del enum (la clave ya compara por byte).
**Verde final**: `dotnet test TheGrass.sln` 2026-12-09: Simulation.Tests 4016 y Presentation.Tests 605, 0 fallos; `dotnet format --verify-no-changes` limpio. Soak: desviación anotada (no existe SimCli).

## Revisión de código
Fecha: 2026-12-09 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión de la misma sesión que implementó, sin contexto limpio) · Archivos: CommandOrigin.cs, CommandTypeRegistry.cs, GiveBirthCommand.cs y sus tests
1. La lista fija de la etapa `Terrain` que cita el ADR no tiene test ni comprobación en el registro (solo existe la de `Births`) — Consecuencia: un tipo de mod podría declarar `Terrain` sin que nada falle — Propuesta: deuda (disparador: primera historia que declare un tipo `Terrain`)
2. El id `lifecycle.give_birth` está como constante en `CommandTypeRegistry` y como literal en `GiveBirthCommand` — Consecuencia: ninguna mientras el test de lista los cruce (lo hace) — Propuesta: descartar

## Dependencias
- Depende de: 002, 003, 009 (esta misma épica, hechas); ciclo-de-vida 016 (hecha, `GiveBirthCommand`)
- Desbloquea: ciclo-de-vida 017

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
