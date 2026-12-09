# Historia 016: Gestación y parto (emitir `give_birth`)

> **Épica**: ciclo-de-vida (`production/epics/ciclo-de-vida.md`)
> **Estado**: Hecha
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/cadena-ciclo
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-09

## Contexto
**Especificación**: `docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md` (estado: aprobado), reglas 15 (fin) y 16, estados «Gestación (por pareja)», casos 2 a 4
**Pruebas**: `docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md`, CA-31, CA-35, CA-80 (parte de parto)
**Requisitos**: TR-ciclo-007, TR-ciclo-002
**ADR**: ADR-0003 — Comandos (estado: aprobado); ADR-0004 (estado: aprobado)
**Resumen del ADR**: los comandos se emiten en un paso y se aplican en la fase 1 del siguiente, con origen y secuencia; los días naturales se miden con reloj exacto.
**Versión del ADR**: ADR-0003 2026-11-30 · ADR-0004 2026-11-30
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el parto cae en el primer cierre de día cuyo contador alcanza el fin de la gestación; un solo hijo; `give_birth(child, father, mother, contador)` con el `contador_nacimiento` del cierre que lo emite; la madre es la gestante y el padre, el hombre de la pareja al concebir; posparto de la gestante.
- Prohibido: mellizos; efecto sobre trabajo o necesidades durante la gestación; emitir `nacer` de una gestante sorteada para morir ese día.
- Límite: O(gestaciones) por paso diario.

## Criterios de aceptación
- [x] CA-31: GIVEN una concepción en el cierre del día D (contador c) WHEN pasan los días THEN no hay parto en el cierre de D + 45 (c + 273,9375) y se emite `give_birth` en el de D + 46 (c + 280,025), con un solo hijo, el padre y la madre y el `contador_nacimiento` de ese cierre.
- [x] CA-35: GIVEN una gestante que muere durante la gestación WHEN llega la fecha de parto THEN no nace nadie y la pareja queda viuda; si muere el otro miembro, la gestación sigue y nace el hijo con sus dos padres conocidos.
- [x] CA-80 (parte de parto): GIVEN una gestante sorteada para morir el día d y otra pareja con parto el mismo día THEN la primera no emite `give_birth` (la gestación se pierde) y la segunda sí.

## Notas de implementación
- La gestación es estado por pareja (fecha de parto y gestante), con sus campos en la tabla de fichas o una tabla hija (ADR-0006); se guarda en 024.
- El identificador del hijo no se asigna al emitir, sino al aplicar (017).

## Fuera de alcance
- Historia 017: la creación del hijo. Historia 024: guardar la gestación.

## Archivos
- src/Simulation/Settlers/Lifecycle/PregnancyTable.cs
- src/Simulation/Settlers/Lifecycle/BirthEmitter.cs
- src/Simulation/Settlers/Lifecycle/GiveBirthCommand.cs
- tests/Simulation.Tests/Settlers/Lifecycle/PregnancyTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Simulation.Tests/Settlers/Lifecycle/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter FullyQualifiedName~PregnancyTests`, con solo las firmas: `Con error: 20, Superado: 0, Total: 20`. Todos por `System.NotImplementedException` (`GiveBirthCommand.get_Declaration`, `CheckShape`, `PregnancyTable.Lose`).
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln` — Simulation 3954 pasan, Presentation 598, 0 fallan · `dotnet build` sin warnings · `dotnet format --verify-no-changes` OK. Soak aplazado: no existe SimCli.
Cobertura: CA-31 `Run_FromAConception_…`, `Run_SendsTheBirthOnceTheCounterReachesTheEnd`; CA-35 `Run_WithADeceasedMother_…`, `Run_WithADeceasedFather_…`; CA-80 `Run_WithAMotherDrawnToDie_…`, `…BeforeTheEnd_…`. La parte de gestación de CA-17 y CA-35 que la 009 dejó aplazada queda cubierta aquí.

## Decisiones propias y desviaciones
- Decidido (2026-12-09), campos del comando: `GiveBirthCommand(Father, Mother, BirthCounter)`, sin campo de hijo: su id lo da quien aplica (nota de implementación), aunque la especificación escriba `nacer(hijo, padre, madre, contador)`.
- Decidido (2026-12-09), cuándo se pierde la gestación: la borra el paso diario (gestante Fallecida o sorteada), no la muerte: `DieHandler` no cambia. Entre una muerte y el siguiente cierre la fila sigue en la tabla.
- El último parto se anota al emitir; una gestación perdida no abre posparto ni borra el anterior.
- Los partos salen por el menor id entre madre y padre de la concepción.
- Origen solo Sistema, fase General; padre o madre ausentes, o iguales, son error de forma.
- Sin propósitos de azar nuevos ni valores nuevos en `data/`.
- Dependencias 010 y 015 implementadas en la rama sin cerrar; versión del manifiesto puesta a 2026-12-08b. Sin `/story-readiness` previo.

## Para la historia 017
- **Muertes antes que nacimientos no está garantizado.** La cola ordena por emisor (orden ordinal) y secuencia. Las muertes del sorteo salen del mismo emisor antes que los partos, pero las de privación salen de necesidades, y `needs` va después de `lifecycle`: un `give_birth` se aplicaría antes que la muerte de la madre (CA-36, CA-80, C17). Hay que decidirlo en la 017.
- Decidido por el usuario (2026-12-09): «pareja disuelta» (caso 4) NO significa «padre Fallecido»: el caso 2 y CA-35 exigen que ese hijo nazca. El nacimiento se rechaza solo si la madre no está Viva o falta la ficha de algún padre; no se mira la pareja actual.
- El hijo toma `BirthCounter` del comando, no del paso de aplicación; los ids siguen el orden de llegada, que ya es el de las parejas.
- `GiveBirthCommand` tiene que registrarse (`CommandTypeRegistry.Register`) y su manejador en la cola.
- Orden del paso diario para quien lo monte: muertes → parejas → concepción → `BirthEmitter.Run`, con los mismos `completedSteps`, la lista de sorteados y el sumidero de ciclo de vida.

## Revisión de código
Fecha: 2026-12-08 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `PregnancyTable.cs`, `BirthEmitter.cs`, `GiveBirthCommand.cs`, `PregnancyTests.cs`
Comprobaciones: build sin warnings, format y tests en verde · ADR-0003, 0004 y 0006: COMPLIANT salvo el códec (sugerencia 3) · arquitectura: CLEAN · TDD: OK · Godot: N/A. Revisada por la misma sesión que implementó (sin subagentes).
1. Una muerte por privación se aplica después del `give_birth` por el orden de emisores — Consecuencia: nacería un hijo de una madre que muere en ese paso, contra C17 — Propuesta: deuda (disparador: historia 017).
2. Nadie llama todavía a `BirthEmitter.Run` — Consecuencia: en el juego no nace nadie — Propuesta: deuda junto a TD-232 (disparador: historia bucle-y-hash 009).
3. `GiveBirthCommand` no tiene códec (ADR-0003 D11) — Consecuencia: la cola pendiente con un parto no se podrá guardar — Propuesta: deuda, ampliar TD-196 (disparador: comandos 013).
4. La gestación de una Fallecida sigue en la tabla hasta el cierre — Consecuencia: quien publique «Embarazada» podría mostrarlo en una muerta — Propuesta: deuda (disparador: historia 023).
5. `PregnancyTests` repite dobles y preparación de `ConceptionRollTests` — Consecuencia: un cambio en `LifecycleDefinition` hay que hacerlo dos veces — Propuesta: deuda (disparador: historia 017).
6. `lifecycle.give_birth` no está en el glosario de identificadores — Consecuencia: otra sesión podría nombrarlo distinto — Propuesta: arreglar al integrar (principal). Ya hecho en main.

Deuda: sugerencias 1 a 5 → TD-272, TD-273, TD-196 (ampliada), TD-274 y TD-275. La 6 no genera deuda.

## Dependencias
- Depende de: 009, 010, 015
- Desbloquea: 017

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Aplazado: no existe SimCli.)
- [x] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A: no cambia lo visible.)
- [x] /revisar-codigo aprobado. (APPROVED WITH SUGGESTIONS.)

## Notas de cierre
**Cerrada**: 2026-12-09 · **Criterios**: 3 de 3 · **Desviaciones**: soak aplazado (sin SimCli); implementada dentro de una cadena; 3 archivos de código y 1 de test (máximo 6) · **Evidencias**: `dotnet test TheGrass.sln` (2026-12-09): Simulation 4011, 0 fallos; build sin warnings; format sin cambios; test (`5027b8b0`) antes que implementación (`c97145b6`).
**Revisión**: /revisar-codigo APPROVED WITH SUGGESTIONS, autorrevisión de la misma sesión sin contexto limpio · **Captura revisada por**: N/A
## Decisiones fuera del diseño
- `GiveBirthCommand` sin campo de hijo (`GiveBirthCommand.cs`) · se queda, 2026-12-09
- La gestación perdida la borra el paso diario, no la muerte (`BirthEmitter.cs`) · se queda, 2026-12-09
- Último parto anotado al emitir; partos por el menor id entre madre y padre (`BirthEmitter.cs`) · se queda, 2026-12-09
