# Historia 022: La velocidad, las pausas y los hilos no cambian el resultado

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r3-tiempo
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 8, 10 y 11
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-13, CA-15b, CA-20, CA-21
**Requisitos**: TR-tiempo-001, TR-determinismo-005, TR-determinismo-006
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D8, D9, D11
**Resumen del ADR**: el resultado depende de semilla, datos, mods y registro de órdenes; no de velocidad, pausas, fps, hilos ni ejecutor.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Presentation (tests), Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (tests)**:
- Obligatorio: doble ejecución, 1 frente a N hilos, en línea frente a hilo propio y varias velocidades y pausas: mismo hash.
- Prohibido: dependencias de tiempo real.
- Límite: soak sin deriva de coste, hash ni memoria.

## Criterios de aceptación
- [ ] CA-13: 60 s en pausa no cambian hash, fecha ni azar.
- [ ] CA-20: con planificador y reloj inyectado, el mismo registro a 1x con franjas, 5x, 50x, 0,1x, modo adaptativo, con pausas y con coste inflado da los mismos hashes a mitad y fin de cada día (con sistemas falsos que usan azar y comandos).
- [ ] CA-15b y CA-21: repetir desde el registro y el coste inflado dan el mismo hash, sin pasos saltados.
- [ ] CA-B022-1: 1 frente a N hilos y en línea frente a hilo propio, mismo hash.

## Notas de implementación
- La pasada larga (2 años) va al /soak-test; el test usa menos días. Se repite con cada sistema real en su épica.

## Fuera de alcance
- Hash entre equipos distintos y juego exportado (sin segundo equipo).

## Archivos
- tests/Presentation.Tests/Time/DeterminismAcrossSpeedsTests.cs
- tests/Presentation.Tests/Time/DeterminismFakeWorld.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes de los cambios que exija y /soak-test con semilla fija. Si todo pasa a la primera, se anota y se comprueba que el test detecta una divergencia forzada.
**Fallo inicial** (2026-12-11): ninguno. Los 15 casos pasan a la primera: la historia no exige cambios en `src/`. La detección se comprueba con `AnAlteredStep_ChangesTheHashesFromThereOn`: alterar el paso 1.500 cambia los hashes de los pasos 1.800 en adelante y deja iguales los de 360 y 1.080.
**Verde final** (2026-12-11): `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DeterminismAcrossSpeedsTests"` → 15/15.

**Alcance**:
- Tres días de juego por ejecución (4.000 pasos, seis hashes); los 2 años de CA-20 son del /soak-test.
- Doce formas de jugar contra la referencia (1x, 60 fps, en línea, 1 hilo): 5x, 50x, 0,1x, adaptativo, franjas planas, día de 240 s, pausas y cambios al azar, coste inflado, hilo propio (solo e interrumpido) y 8 hilos de partición (en línea y en hilo propio). CA-20 pide además `duracion_dia_real_s` = 600, que ya es la referencia.
- CA-15b se repite desde el estado inicial, no desde un guardado.
- Sin /soak-test: aplazado por falta de línea base.

## Revisión de código
Autorrevisión según `.claude/skills/revisar-codigo/SKILL.md` (2026-12-11). Veredicto: **APROBADA CON SUGERENCIAS**.
- Determinismo: el azar del mundo falso es `KeyedRandom` con semilla fija; las interrupciones usan `Random(7)`, solo en el test. Ninguna aserción depende del tiempo real; la ejecución en hilo propio solo se consulta.
- Datos: los valores de los tests son los propuestos por la especificación (`TimeFixtures`).
- Sugerencia: el mundo falso no tiene guardado ni mods reales. Disparador: cada épica con un sistema real añade su caso, como dicen las notas de la historia.

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-012-simcli.md; historia-013-ejecutor-en-hilo-propio.md; historia-017-reloj-de-pasos-y-tope.md; historia-021-tramos-largos-e-interpolacion.md; production/stories/comandos/historia-008-registro-de-ordenes.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
