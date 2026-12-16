# Historia 006: El test de arquitectura vigila los comandos

> **Épica**: comandos (`production/epics/comandos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r2-mods
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 12 (cada proceso escribe solo su estado); criterios de ADR-0003 («Criterios de validación», 1)
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-23e2
**Requisitos**: TR-trazado-006, TR-mods-002 (parcial)
**ADR**: ADR-0003 — Comandos (estado: aprobado), D1, D6
**Resumen del ADR**: ningún tipo fuera de un manejador recibe una interfaz de escritura de otro dueño; ningún comando tiene campos mutables, `float` ni referencias.
**Versión del ADR**: 2026-11-30
**Ensamblado**: Simulation (solo tests)
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: test de arquitectura: interfaces de escritura solo en manejadores; comandos sin mutables, `float` ni referencias.
- Prohibido: `float`, referencias a objetos, tiradas ni reloj real dentro de un comando.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] (parcial: cuatro excepciones fijadas, ver Decisiones) CA-C006-1: GIVEN comandos de ejemplo con un campo mutable, un `float`, un `double` en una cantidad, una referencia a clase o un método de negocio THEN el comprobador los señala por nombre; GIVEN `Simulation` THEN ningún comando falla. `ImmutableArray<T>` de structs válidos y `string` no se admiten salvo el primero. (confirmado por el usuario, 2026-12-05: sin `string` en comandos (referencias por ID entero) y `double` permitido solo si no es una cantidad, con lista nominal vacía)
- [x] CA-C006-2: GIVEN un tipo de ejemplo que no es manejador y recibe por constructor una interfaz marcada de escritura THEN el test falla nombrándolo; GIVEN `Simulation` THEN pasa.
- [x] CA-C006-3: GIVEN los tipos registrados en la etapa `Terrain` THEN coinciden con la lista fija del test (hoy vacía; los sistemas la amplían).
- [x] Rendimiento: sin impacto esperado — solo tests.

## Notas de implementación
- De la revisión de la 001 (2026-12-05): `CommandTypeRegistry` no permite recorrer los tipos registrados; CA-C006-3 lo necesita, así que habrá que añadirlo aquí (un archivo más) o la comprobación no verá lo registrado.
- Se amplía la infraestructura de `tests/Simulation.Tests/Arquitectura/` (épica numeros-exactos, historias 005 y 006); no se duplica el escáner.

- Saltada en la sesión r1-bucle (2026-12-11), sin empezar: CA-C006-3 exige poder recorrer `CommandTypeRegistry` (`src/Simulation/Commands/CommandTypeRegistry.cs`), fuera de lo reclamado por la sesión. Además, el reclamo de los tests apuntaba a `tests/Simulation.Tests/Arquitectura/CommandRules*`, y la carpeta que existe es `tests/Simulation.Tests/Architecture/`. Al repartirla de nuevo hay que reclamar `src/Simulation/Commands/CommandTypeRegistry.cs` y `tests/Simulation.Tests/Architecture/CommandRules*`.

## Fuera de alcance
- `ITerrainEditor` y evaluadores: épicas de rejilla y geometría.

## Archivos
- tests/Simulation.Tests/Architecture/CommandRulesScanner.cs
- tests/Simulation.Tests/Architecture/CommandRulesFixtures.cs
- tests/Simulation.Tests/Architecture/CommandRulesTests.cs
- src/Simulation/Commands/CommandTypeRegistry.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Arquitectura/`, escrito antes que el comprobador y en verde.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~CommandRulesTests"` → `Con error: 21, Superado: 0, Total: 21`. Todos por `System.NotImplementedException`: en las firmas vacías de `CommandRulesScanner` y en `CommandTypeRegistry.get_Registrations`.
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` → Presentation 641 de 641; Simulation 5707 superados y 1 fallo, `KeyedRandomStatisticsTests.Run_WholeBattery_FitsTheTimeBudget` (mide tiempo real: 42 s con el equipo cargado por las sesiones en paralelo; no toca nada cambiado). Repetido solo con `CommandRulesTests`: 50 de 50. `dotnet format TheGrass.sln --verify-no-changes` sin cambios; build sin warnings.
**Soak**: aplazado (no existe SimCli).

## Decisiones de implementación
- `[PREGUNTA: aplicada la recomendada]` Cuatro comandos ya incumplen CA-C006-1: `ReserveCommand.Variant`, `CancelReservationCommand.Variant` y `ReleaseCommitmentCommand.Variant` (`LotVariant` es una clase) y `DieCommand.CauseId` (`string`). No se cambian aquí (fuera de la historia; `Resources/` es de otra sesión): el test los fija por nombre en `KnownViolations`. Uno nuevo falla, y arreglar uno obliga a quitarlo de la lista.
- Todo `double` en un comando se señala (la lista nominal de excepciones está vacía). Se miran también los campos de los structs anidados y los elementos de `ImmutableArray<T>`.
- «Método de negocio»: cualquier método declarado en el comando que no escriba el compilador, salvo `CheckShape` y el getter de `Declaration`.
- `CommandTypeRegistry.Registrations`: lectura nueva, en orden de registro.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: CommandRulesScanner.cs, CommandRulesFixtures.cs, CommandRulesTests.cs, CommandTypeRegistry.cs (autorrevisión de la sesión que implementó, sin contexto limpio)
1. Cuatro comandos incumplen «sin referencias ni `string`» (ver Decisiones). — Consecuencia: CA-C006-1 no se cumple en `Simulation`; el guardado de la cola y los códecs de esos comandos tendrán que tratar texto y objetos — Propuesta: deuda (disparador: primer códec de un comando de recursos, o ciclo-de-vida 011 para `CauseId`)
2. La lista de la etapa `Terrain` se comprueba sobre un registro que el test llena con todos los comandos de `Simulation`, no sobre el del juego, que aún no existe. — Consecuencia: un registro del juego que cambiara la declaración no se vería — Propuesta: deuda (disparador: la raíz de composición que registre todos los comandos)
3. No se miran los campos estáticos de un comando. — Consecuencia: un estático mutable pasaría el test — Propuesta: deuda (disparador: el próximo cambio del comprobador)

## Dependencias
- Depende de: production/stories/comandos/historia-005-atomicidad-entre-duenos.md; production/stories/numeros-exactos/historia-006-test-arquitectura-azar-y-referencias.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Intento de cierre (2026-12-11): BLOCKED
- CA-C006-1 no se cumple: pide que ningún comando de `Simulation` falle y fallan seis. `CommandRulesTests.KnownViolations` fija ocho campos (`Variant` de `ReserveCommand`, `CancelReservationCommand`, `ReleaseCommitmentCommand` y `LeaveResourceCommand`; `Lot` de `EnterResourceCommand`; `Flow.TextId` de `EnterResourceCommand` y `LeaveResourceCommand`; `DieCommand.CauseId`). Las cuatro de «Decisiones de implementación» pasaron a estas al integrar la ronda 2 (`2ade3276`).
- Un criterio de Lógica sin cumplir bloquea (`/story-done`, fase 3) y aceptar la desviación es del usuario. Salidas: aceptar las excepciones y cerrar con deuda, o cambiar los seis comandos en una historia propia.
- Lo demás está en regla: CA-C006-2 y 3 cumplidos, test `a87401ce` antes que feat `a772f8c0`, build sin warnings y formato limpio.

## Bloqueo resuelto (2026-12-11)
- Las historias 017, 018 y 019 corrigen los seis comandos: `CommandRulesTests.KnownViolations` está vacía y `Simulation_Commands_BreakNoRuleBeyondTheKnownOnes` en verde, así que CA-C006-1 se cumple. El estado no se cambia: falta repetir `/story-done`.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
