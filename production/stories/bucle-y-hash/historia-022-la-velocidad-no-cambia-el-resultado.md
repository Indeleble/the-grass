# Historia 022: La velocidad, las pausas y los hilos no cambian el resultado

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/bucle-y-hash-022-la-velocidad-no-cambia-el-resultado
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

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
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-012-simcli.md; historia-013-ejecutor-en-hilo-propio.md; historia-017-reloj-de-pasos-y-tope.md; historia-021-tramos-largos-e-interpolacion.md; production/stories/comandos/historia-008-registro-de-ordenes.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
