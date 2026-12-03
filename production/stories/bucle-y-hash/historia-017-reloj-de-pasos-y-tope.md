# Historia 017: Reloj de pasos: lote, tope y atraso

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/bucle-y-hash-017-reloj-de-pasos-y-tope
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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-016-estados-pausa-y-velocidades.md; historia-013-ejecutor-en-hilo-propio.md
- Desbloquea: historias 018, 020, 021 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
