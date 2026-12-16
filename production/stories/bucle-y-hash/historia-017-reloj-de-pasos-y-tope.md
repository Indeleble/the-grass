# Historia 017: Reloj de pasos: lote, tope y atraso

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), regla 11 y «Cuándo termina un paso»
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-16b, CA-16c, CA-22, CA-22b, CA-24
**Requisitos**: TR-tiempo-006, TR-tiempo-010
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8
**Resumen del ADR**: «ejecutar el paso k» es autorizarlo; pasos autorizados sin terminar ≤ máx(1, ⌈2 × pasos_por_s / 60⌉); lo que el tope no autoriza se pierde como tiempo real.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: tope T; pausar retira los no empezados; nunca se saltan pasos.
- Prohibido: `Stopwatch` y `DateTime`.
- Límite: tope T (4 a 50x).

## Criterios de aceptación
- [ ] CA-16b: a 50x y 60 fps con reloj inyectado, 300 ± 1 pasos por segundo, publicando primero los terminados y procesando después la acción.
- [ ] CA-16c: sin ráfaga tras pausar; las acciones con atraso descartan los pendientes sin huecos de numeración.
- [ ] CA-22 y CA-22b (tope de D8): el atraso que supera el tope se pierde; nunca más pasos que el tope; sin huecos.
- [ ] CA-24 (con ejecutor en línea): la pausa pedida durante el último paso del día deja [cambio de día, En pausa] a las 00:00.

## Notas de implementación
- El tope de ADR-0002 es de pasos autorizados sin terminar; CA-22 usa un tope de prueba inyectado.
- Estimación L: si pasa de 6 archivos, dividir y consultar.

## Fuera de alcance
- Historia 020: velocidad real publicada.

## Archivos
- src/Presentation/Time/StepClock.cs
- src/Presentation/Time/StepPlanner.cs
- src/Presentation/Time/IRealTimeSource.cs
- tests/Presentation.Tests/Time/StepClockTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Presentation.Tests/Time/`, escrito antes que la implementación y en verde; /soak-test no cambia (no toca la simulación).
**Fallo inicial** (lo rellena /dev-story): `--filter "FullyQualifiedName~StepClockTests"` → 10 de 10 con error (`NotImplementedException` en `StepClock`).
**Verde final** (lo rellena /dev-story): `--filter "FullyQualifiedName~Presentation.Tests.Time"` → 185 correctas.
**Pendiente antes de integrar** (batería completa, 2026-12-11): falla `ArchitectureTests.Presentation_ReadsNoWorkingStateOfTheSimulation` (`tests/Simulation.Tests/ArchitectureTests.cs`). El reloj de pasos nombra `Loop.ISimulationRunner`, `Loop.StepResult`, `Time.Calendar` y `Time.WorldDate`, y el test solo admite `Publication`, `Commands` y los ids (ADR-0010, criterio 9; ADR-0011). ADR-0002 (D7 y D8) pone el planificador en presentación, sobre `ISimulationRunner`. El test está fuera de lo reclamado por esta sesión y no se ha tocado. `[PREGUNTA: recomendada, no aplicada: que el test admita esos cuatro tipos, nombrados uno a uno]`

Criterios: CA-16b, CA-16c, CA-22, CA-22b (parte del tope; la cámara es de interfaz) y CA-24 con `StepClockTests`. El «ejecutor en línea» de CA-24 es un doble que se comporta como él.

Tras ver el rojo se corrigieron tres tests por artefactos del doble (varios pasos por fotograma a 50x y trabajo hecho antes de procesar la tecla).

Decisiones propias:
- `StepClock` es una clase aparte que usa el `StepPlanner` de la 016.
- CA-16b y CA-22 usan un día de 240 s (300 pasos/s, como el criterio); CA-24 se hace a 5x para que un paso dure dos fotogramas.
- Un paso se da por atrasado cuando no tiene resultado y su tramo ya terminó; solo entonces Pausar o Elegir velocidad hacen efecto en el fotograma.
- Un paso ya empezado que se intentó retirar se publica en cuanto llega su resultado.

## Revisión de código
Fecha: 2026-12-11 · Veredicto: APPROVED WITH SUGGESTIONS (autorrevisión) · Archivos: `src/Presentation/Time/{StepClock,IRealTimeSource,StepPlanner}.cs`
1. Tras un parón largo, el atraso se recorre tramo a tramo. — Consecuencia: minutos de suspensión a 50x cuestan decenas de miles de iteraciones en un fotograma. — Propuesta: deuda (disparador: al medir el bucle en `Game`).

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-016-estados-pausa-y-velocidades.md; historia-013-ejecutor-en-hilo-propio.md
- Desbloquea: historias 018, 020, 021 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
