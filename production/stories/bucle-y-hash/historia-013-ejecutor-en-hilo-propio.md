# Historia 013: Ejecutor en hilo propio

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r1-bucle
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: 2026-12-11

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 9 y 11
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-16 (el ejecutor para), CA-24, CA-24b
**Requisitos**: TR-tiempo-006, TR-tiempo-010
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D8
**Resumen del ADR**: hilo propio que ejecuta los pasos autorizados; se pueden retirar los no empezados; para tras un paso con aviso crítico nuevo; una excepción detiene el ejecutor y se muestra.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna en `Simulation`; hilo .NET con Godot mono al cerrar o recargar: sin verificar
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entre hilos solo colas o intercambios seguros; mismo hash que en línea; para tras aviso crítico nuevo.
- Prohibido: llamar a Godot o al solver de GPU desde el hilo de simulación; tragar excepciones.
- Límite: coste de la simulación en el hilo principal ≤ 0,5 ms (se mide con Game).

## Criterios de aceptación
- [ ] CA-B013-1: las mismas órdenes en los mismos pasos, en línea y en hilo propio, dan los mismos hashes (criterio 3 de ADR-0002).
- [ ] CA-B013-2: autorizar hasta k y retirar deja sin ejecutar solo los no empezados; el paso en curso termina; un resultado por paso ejecutado, en orden.
- [ ] CA-B013-3: con un aviso crítico falso en el paso k no se ejecuta k + 1 aunque esté autorizado; una excepción en un proceso detiene el ejecutor y llega al anfitrión.
- [ ] Tipo de valor: autorizar hacia atrás no hace nada; usar el ejecutor tras cerrarlo → `ObjectDisposedException`; `default(StepResult)` no se devuelve (`TryTakeResult` falso). (confirmado por el usuario, 2026-12-05)

## Notas de implementación
- El hash y el guardado se piden desde el anfitrión y se atienden entre dos pasos. La cola del agua es de la épica del agua.
- La interpolación (TR-tiempo-016) es de la historia 021 y de publicación.

## Fuera de alcance
- Planificador de velocidades (historias 016 a 021).

## Archivos
- src/Simulation/Loop/ThreadedSimulationRunner.cs
- src/Simulation/Loop/ISimulationRunner.cs
- tests/Simulation.Tests/Loop/ThreadedRunnerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde, sin dependencias de tiempo real; /soak-test.
**Fallo inicial** (2026-12-11): `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ThreadedRunnerTests"` — 13 con error, 0 superados, todos `System.NotImplementedException : The method or operation is not implemented.`
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-011-hash-del-mundo-y-ejecutor-en-linea.md
- Desbloquea: historias 017 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
