# Historia 004: Orquestador de la creación: pasos en orden fijo y entrega en pausa

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r58-partida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-12

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 4 y 9
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-04, CA-07, CA-09; ADR-0024 «Criterios de validación» 1, 2, 4 y 5
**Requisitos**: TR-partida-002
**ADR**: ADR-0024 — Secuencia de creación de la partida (estado: aprobado), D1, D2, D5, D6; ADR-0002 y ADR-0003 (estado: aprobado)
**Resumen del ADR**: `CreationOrchestrator` construye un mundo nuevo con pasos `ICreationStep` inyectados en orden fijo; los actos se escriben con comandos que se aplican sin dar un paso; cualquier rechazo es fallo.
**Versión del ADR**: ADR-0024 2026-12-03
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: determinista, sin reloj ni azar externo; la partida se crea solo por el orquestador.
- Prohibido: aplicar comandos fuera de la fase 1 salvo en la creación; entregar un mundo a medio crear.
- Límite: —

## Criterios de aceptación
- [ ] CA-07: GIVEN pasos falsos WHEN la creación termina THEN el orden es validación, generación, asentamiento (tiempo Detenido), campamento, fundadores y entrega En pausa; velocidad 1x. (Parcial: orden, paso 0 y entrega cubiertos por `Create_RunsTheStepsInOrderAtStepZeroAndDeliversOnce`; «En pausa a 1x» no lo comprueba ningún test, ver Desviaciones 1.)
- [ ] CA-09: la fecha es año 1, primavera, día 1, `hora_inicio_h`, contador 0, En pausa y la cola vacía. (Parcial: fecha, contador y cola en `Create_ARealWorld_HasTheStartingDateNoStepAndAnEmptyQueue`; «En pausa», Desviaciones 1.)
- [x] CA-EST004-1: una lista de pasos incompleta, repetida o desordenada se rechaza antes de empezar.
- [x] CA-EST004-2 (comandos aplicados sin avanzar el contador): GIVEN un paso que emite comandos WHEN pide aplicar lo pendiente THEN se aplican en orden de `CommandKey` con el paso 0, sin correr ninguna otra fase ni avanzar contador, fecha ni tiempo, y el paso lee sus resultados; puede pedirlo varias veces.
- [x] CA-EST004-3: GIVEN un manejador que emite otro comando THEN se aplica en una ronda posterior antes de entregar; GIVEN un bucle THEN la creación falla al llegar al máximo de rondas.
- [x] CA-EST004-4: misma semilla, tamaño y datos dan la misma secuencia de comandos y el mismo hash.
- [x] CA-EST004-5: un comando rechazado hace que aplicar lo pendiente devuelva falso y no haya entrega.
- [x] CA-EST004-6 (añadido el 2026-12-08): GIVEN una creación con varias rondas de comandos, todas en el paso 0, y un rechazo en una ronda que no es la última WHEN se aplica lo pendiente THEN el rechazo se detecta tras esa ronda, la creación falla y no hay entrega; los resultados de cada ronda se pueden leer antes de la siguiente. Motivo: cada `ApplyPending` borra los resultados anteriores (`CommandQueue.Outcomes`, comandos 004).
- [x] CA-EST004-7 (añadido el 2026-12-12; D15 y montaje 023): GIVEN una función de montaje del mundo inyectada WHEN termina `generacion` THEN el orquestador la llama una sola vez, con el terreno generado, y los pasos siguientes aplican sus comandos sobre ese mundo. `[PREGUNTA: aplicada la recomendada: el orquestador recibe la función; no construye él el mundo]`
- [x] CA-04: test de arquitectura: la creación no usa `DateTime` ni `Random`, y el punto de aplicación solo lo usa la creación. (`CreationApplyPointTests`; reloj y azar, `ForbiddenNumericApiTests` sobre todo `Simulation`.)
- [x] Determinismo: es objeto de la historia. (`Create_Twice_GivesTheSameSequenceOfCommandsAndTheSameHash`)
- [ ] Rendimiento: a fijar con los pasos reales.

## Notas de implementación
- Cada paso es una interfaz inyectada; los reales llegan con sus épicas. Interfaces internas: ADR-0024 «Interfaces».
- El máximo de rondas es una constante técnica con comentario.
- (2026-12-08) Los resultados (`CommandQueue.Outcomes`) se miran **después de cada ronda**, nunca al final: cada `ApplyPending` los borra al empezar.
- (2026-12-08) Esta historia es el orquestador: le tocan «un rechazo hace fallar la creación entera» (aplazado desde ciclo-de-vida 007) y la lectura de los resultados de un paso. El id de un fundador se lee con `Outcomes.TryGet(ticket)` (`ResultValue`) tras el `ApplyPending` de su ronda; el paso real de fundadores llega con su épica. ciclo-de-vida 007 los atribuye a «estado-de-la-partida 008», que es el resumen del final: la referencia correcta es esta historia.
- El hilo de fondo (D3) lo pone `Game`; aquí corre en línea, con el mismo resultado.
- (r53, 2026-12-12) Con CA-EST004-7 el mundo, y con él su cola, solo existe tras `generacion`. Por eso los pasos de campamento y fundadores no pueden recibir el `ICommandSink` por constructor al montar la lista, como dice ADR-0024 («Interfaces», nombres no definitivos). `[PREGUNTA: aplicada la recomendada: el contexto expone el mundo montado (o su sink) a los pasos posteriores a `generacion`; antes de montarlo, emitir o aplicar comandos hace fallar la creación]`. Alternativa: una fábrica de pasos que recibe el mundo montado. No cambia el orden de D1 ni D2.

## Fuera de alcance
- Fallo, progreso, aborto y descarte de la partida anterior (historia 005). Campamento, existencias y fundadores (reglas 5 a 9). Semilla propuesta (`src/Game`, D7).

## Archivos
- src/Simulation/GameStatus/ICreationStep.cs (fases, paso y contexto)
- src/Simulation/GameStatus/CreationOrchestrator.cs
- src/Simulation/GameStatus/CreationContext.cs
- src/Simulation/Commands/PendingCommandApplier.cs
- src/Simulation/Commands/CommandQueue.cs (`HasPending`)
- src/Simulation/Session/GameSession.cs (implementa `ICreationWorld`)
- tests/Simulation.Tests/Partida/CreationOrderTests.cs
- tests/Simulation.Tests/Architecture/CreationApplyPointTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests/Simulation.Tests.csproj --filter "FullyQualifiedName~CreationOrderTests|FullyQualifiedName~CreationApplyPointTests"` con solo las firmas: `Con error: 23, Superado: 0`.
```
System.NotImplementedException : The method or operation is not implemented.
  at TheGrass.Simulation.Session.CreationOrchestrator`1.Create(CreationRequest request)
CreationApplyPointTests (member: "CommandQueue.ApplyPending"): Expected "PendingCommandApplier SimulationStep", Actual "SimulationStep"
CreationApplyPointTests (member: "PendingCommandApplier.Apply" y "CreationContext..ctor"): Actual ""
```
**Verde final** (lo rellena /dev-story):
`dotnet test TheGrass.sln`: Simulation 7137 y Presentation 1119, 0 fallos. Build sin warnings; `dotnet format --verify-no-changes` sin cambios. Sin soak (indicado para esta historia).

### Desviaciones
1. «En pausa a 1x» (CA-07, CA-09, ADR-0024 D5): el orquestador entrega el mundo en el paso 0 sin autorizar ningún paso; el estado de control del tiempo y la velocidad viven en `Presentation` (`StepPlanner`), que `Simulation` no ve. Lo tiene que poner y probar el anfitrión (montaje 011/013). `[PREGUNTA: aplicada la recomendada]`
2. `ICreationContext` no tiene todavía `Abort` ni `ReportProgress` (ADR-0024 «Interfaces»): historia 005. Tampoco se captura la excepción de un paso ni se publica el motivo del fallo (005).
3. El test de arquitectura está en `tests/Simulation.Tests/Architecture/` (carpeta existente, en inglés), no en `Arquitectura/`.
4. Sin `/story-readiness` previo; la versión del manifiesto se ha subido a 2026-12-12b.

### Decisiones propias
- La función de montaje devuelve un `ICreationWorld` (cola, estado de la partida, paso y entrega), que `GameSession` implementa; los tests usan uno falso.
- `CreationStepResult(Succeeded, Terrain)`: la generación entrega así el terreno.
- El contexto es el emisor (`game.creation`) y guarda los resultados de los tiques que emiten los pasos a través de todas las rondas; los de comandos que emite un manejador no los lee el paso.
- Máximo de rondas: 64.
- Estado de la partida: `Creating` al montar el mundo e `InProgress` antes de la entrega.
- Antes de montar el mundo, emitir o aplicar hace fallar la creación (opción r53 recomendada).
- `Create` devuelve el mundo o `null` hasta que la historia 005 defina el resultado.

## Revisión de código
Fecha: 2026-12-12 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: `GameStatus/Creation*.cs`, `ICreationStep.cs`, `PendingCommandApplier.cs`, `CommandQueue.cs`, `GameSession.cs`. Revisada por la misma sesión que implementó.
1. «En pausa a 1x» no lo pone ni lo prueba nadie todavía — Consecuencia: un anfitrión podría entregar la partida corriendo o a otra velocidad — Propuesta: deuda (disparador: montaje 011/013).
2. No hay test de un rechazo detectado en el vaciado final (un paso que emite y no aplica), ni del límite exacto de 64/65 rondas — Consecuencia: una regresión ahí pasaría en verde — Propuesta: deuda (disparador: historia 005, que toca el fallo de la creación).

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-002-entradas-de-la-creacion.md; production/stories/comandos/historia-004-resultados-y-rechazos.md; production/stories/bucle-y-hash/historia-006-fases-del-paso.md; historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historia 005; montaje 023
- Nota (r53): la «Versión del manifiesto» (2026-12-03c) es anterior a ADR-0029; pasar `/story-readiness` antes de empezar para subirla a la vigente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
