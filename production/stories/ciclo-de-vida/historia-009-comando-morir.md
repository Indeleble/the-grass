# Historia 009: Comando `die` y su aplicación

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/dev-ciclo-009
> **Versión del manifiesto**: 2026-12-07f
> **Última actualización**: 2026-12-08

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 2, 3, 8, 9 y 23, casos 1, 2, 3 y 9
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-14, CA-15, CA-16, CA-17, CA-35, CA-47
**Requisitos**: TR-ciclo-007, TR-ciclo-003
**ADR**: ADR-0003 — Comandos (estado: aprobado), D6; ADR-0006 (estado: aprobado)
**Resumen del ADR**: un comando = una operación atómica, aplicada en la fase 1 con origen y secuencia por identificador; el rechazo de un comando no cambia el estado y queda como error de su emisor.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0006 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: toda muerte es el comando `lifecycle.die(settler, cause)` aplicado en la fase 1; causas como IDs de texto en inglés (`risk`, `water_deprivation`, `food_deprivation`, `heat_deprivation`, y las de mods); a un Fallecido se rechaza sin cambiar nada ni dar aviso ni entrar en el registro de órdenes.
- Prohibido: borrar la ficha del fallecido; escribir el estado vital fuera de este sistema; azar en la muerte por privación.
- Límite: sin impacto de rendimiento.

## Criterios de aceptación
- [x] CA-14 y CA-16: GIVEN un colono Vivo WHEN se aplica `die(settler, water_deprivation)` en la fase 1 THEN pasa a Fallecido con la fecha del contador, la edad y la causa, con cualquier tirada; su ficha, padres y pareja se conservan; la privación de necesidades (paso 4.321) lo mata en el 4.322 sin otra causa. — `Die_OnALivingSettler_*`
- [x] CA-15: GIVEN un Fallecido WHEN se aplica otro `die` THEN se rechaza sin cambiar nada, queda como error del emisor y no da aviso ni entra en el registro de órdenes (caso 1: el primero aplicado manda). — `Die_OnADeceasedSettler_IsRejectedAndChangesNothing`, `Die_OnADeceasedSettler_CountsAsAnErrorOfItsEmitter` (`CommandQueue.Rejections`, comandos 004), `Die_TwiceInTheSameStep_TheFirstOneApplied`, `Declaration_IsSentBySystemsOnly`.
- [ ] CA-17 y CA-35: GIVEN un Fallecido THEN no tiene posición, no ocupa plaza, no cuenta como Vivo; si la gestante muere se pierde la gestación y la pareja queda viuda (el otro sigue con su estado; si muere el otro, la gestación sigue con dos padres conocidos). — Parcial: `Die_OfOneOfAPair_LeavesTheOtherAliveAndLinkedToTheDeceased`, `Die_OnALivingSettler_PublishesTheDeathOnceWithTheSheetAlreadyDeceased`; **aplazado** (decidido, 2026-12-08): la gestación (no existe aún) a la historia 016; la retirada de posición y plaza a quien reciba el evento de muerte (019 y las épicas de necesidades y trabajo).
- [x] CA-47: GIVEN el último colono Vivo WHEN se aplica su muerte THEN se publica Colonia extinta; si mueren los dos últimos el mismo día, se declara al aplicarse el segundo por id; sin otra condición de derrota. — `IsExtinct_*`

## Notas de implementación
- El evento de muerte lo reciben necesidades, trabajo y atributos; aquí solo se publica (puerto de eventos mínimo con doble). La retirada del difunto a transporte y el plantado salen en el mismo paso (019).
- La viudedad no guarda nada nuevo: se lee del enlace de pareja y de la fecha de muerte de la pareja; el plazo (`widowhood_wait_years`) y los sorteos son de 013.
- El comando se registra con `CommandTypeRegistry.Register` y su manejador con `CommandQueue.RegisterHandler`.

## Fuera de alcance
- Historia 010: el sorteo del riesgo. 011: `die` desde mods. 019: plantado. 022: aviso.

## Archivos
- src/Simulation/Settlers/Lifecycle/DieCommand.cs
- src/Simulation/Settlers/Lifecycle/DieHandler.cs
- src/Simulation/Settlers/Lifecycle/ExtinctionState.cs
- tests/Simulation.Tests/Settlers/Lifecycle/DieHandlerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit, escrito antes que la implementación y en verde; /soak-test si cambia la simulación (sin SimCli: desviación anotada).
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter "FullyQualifiedName~DieHandlerTests"`, con solo las firmas:
```
Die_OnALivingSettler_AppliesOnlyInPhaseOneOfTheNextStep [FAIL]
  System.NotImplementedException at DieCommand.get_Declaration()
Con error! - Con error: 20, Superado: 0, Omitido: 0, Total: 20
```
**Verde final** (lo rellena /dev-story): `dotnet test TheGrass.sln` — Simulation 3445 y Presentation 491 pasan, 0 fallan (20 de `DieHandlerTests`); build sin warnings; `dotnet format --verify-no-changes` sin cambios.

## Desviaciones
- **Dependencias sin `Hecha` al implementar**: ciclo-de-vida 007, comandos 004 y comandos 005. Decidido (2026-12-08): seguir. 007 y 004 ya están integradas en `main` y los tests pasan con ellas; 005 sigue sin hacer y no afecta (`die` tiene un solo dueño).
- **Soak aplazado**: no existe SimCli.
- La nota de implementación citaba `RegisterCommandOwner`, que no existe (corregida). `StockFlowOwners` no aplica (la muerte no mueve recursos).
- El test de «error del emisor» (CA-15) se añadió al cerrar, tras integrar comandos 004: pasó a la primera, sin fallo inicial, porque el recuento ya lo hace la cola.

## Decisiones fuera del diseño
- Decidido (2026-12-08), viudedad derivada: no se guarda nada nuevo: las dos fichas conservan el enlace de pareja y el viudo lo es desde el contador de muerte de su pareja. La historia 013 aplica `widowhood_wait_years` sobre esos datos (`DieHandler.cs`).
- Decidido (2026-12-08), extinción derivada: `ExtinctionState` lee las fichas (hay colonos y ninguno vivo); sin estado propio que guardar.
- Decidido (2026-12-08), causas con código fijo: `risk` 1, `water_deprivation` 2, `food_deprivation` 3, `heat_deprivation` 4; no dependen de lo cargado. Las causas de mods son de la 011, que debe guardarlas por ID de texto (mismo problema que TD-158) (`DieCommand.cs`).
- Una causa desconocida o un colono `default` es error de forma al emitir (`ArgumentException`); un colono inexistente o ya Fallecido es rechazo con motivo (`DieRejections` 1 y 2).
- Decidido (2026-12-08), origen solo Sistema (TR-ciclo-007). La 011 tendrá que añadir `Mod` en `DieCommand.cs`, que no está en su lista de archivos.
- La fecha de muerte es `NaturalDays.At(calendar, paso de aplicación)`.
- El orden «por identificador» de CA-47 lo da quien emite (secuencia en orden de id, historia 010): la cola ordena por emisor y secuencia.
- El dueño del comando (`ICommand<TOwner>`) es `SettlerTable`.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: DieCommand.cs, DieHandler.cs, ExtinctionState.cs, DieHandlerTests.cs
1. `IDeathEvents` se llama dentro de `Apply` y nada dice que quien escuche solo puede escribir su propio estado o emitir comandos (ADR-0003 D6) — Consecuencia: un oyente podría escribir estado ajeno o hacer fallar un `Apply` que no puede fallar — Propuesta: deuda (disparador: primer oyente real, historia 019 o la de necesidades).
2. `DieRejections` numera sus motivos 1 y 2 sin espacio propio; otros comandos con el mismo dueño (007) pueden repetirlos — Consecuencia: si la presentación busca el texto solo por número, mostraría el motivo equivocado — Propuesta: deuda (disparador: integración de 007 o primer texto de rechazo).
3. Las causas base y sus códigos están en el código; la 011 prevé un catálogo de causas en datos (`DieCauseCatalogue.cs`) — Consecuencia: dos fuentes de causas si la 011 no absorbe `DeathCauses`; los códigos 1 a 4 deben conservarse — Propuesta: deuda (disparador: historia 011).
4. `DieCommand` no tiene códec (ADR-0003 D11; no existe aún `ICommandCodec`) — Consecuencia: la cola pendiente con un `die` no se podrá guardar — Propuesta: deuda (disparador: comandos 013).
5. `lifecycle.die` y las cuatro causas no están en el glosario de identificadores (fuera de los reclamos) — Consecuencia: otra sesión podría nombrarlos distinto — Propuesta: arreglar al integrar (principal).

Deuda anotada al cerrar: sugerencia 1 → TD-193, 2 → TD-194, 3 → TD-195, 4 → TD-196; la 5 (glosario) la hace la sesión principal al integrar.

## Dependencias
- Depende de: 004, 007; `production/stories/comandos/` (001 a 005, 010)
- Desbloquea: 010, 011, 013, 016, 019, 022

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: nada visible.)
- [x] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-08 · COMPLETE WITH NOTES · **Criterios**: CA-14, CA-15, CA-16 y CA-47 cubiertos; CA-17 y CA-35 parciales (aplazado: gestación → ciclo-de-vida 016; posición y plaza → quien reciba el evento de muerte) · **Desviaciones**: soak aplazado y dependencias sin cerrar al implementar (arriba) · **Evidencias**: `DieHandlerTests`; con `main` fusionado, 3479 tests de Simulation y 491 de Presentation en verde, build sin warnings y formato sin cambios
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS · **Captura revisada por**: N/A
