# Historia 011: Hash del mundo y ejecutor en línea

> **Épica**: bucle-y-hash (`production/epics/bucle-y-hash.md`)
> **Estado**: En curso
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/cadena-hash
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-10

## Contexto
**Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (estado: aprobado), reglas 10 y 12
**Pruebas**: `docs/10-sistemas/partida/tiempo/pruebas.md`, CA-20 (puntos del hash), CA-15 (hash a k + 1.000)
**Requisitos**: TR-determinismo-006, TR-tiempo-001
**ADR**: ADR-0002 — Bucle, fases, orden y hash (estado: aprobado), D7, D11
**Resumen del ADR**: entra todo lo que influye en el futuro (estado, contador, cola, secuencias, restos, diferido pendiente, `DetMath.Version`); el hash se toma tras la fase 6 de los pasos que terminan a las 12:00 y las 24:00; SimCli y tests usan el ejecutor en línea.
**Versión del ADR**: 2026-12-01 (nota 2026-12-02: alcance del hash)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: entra todo lo que influye en el futuro; ejecutor en línea y en hilo dan el mismo hash.
- Prohibido: presentación en el hash; dejar fuera estado futuro.
- Límite: sin presupuesto propio.

## Criterios de aceptación
- [ ] CA-B011-1: GIVEN un mundo de sistemas falsos WHEN se avanzan dos días en línea THEN hay un hash tras la fase 6 de cada paso que termina a las 12:00 y a las 24:00, y a petición en cualquier paso.
- [ ] CA-B011-2: el hash del mundo incluye el contador de pasos, la cola y secuencias, el diferido pendiente y `DetMath.Version`; cambiar cualquiera lo cambia.
- [ ] CA-B011-3 (CA-15): dos ejecuciones con las mismas órdenes registradas dan hashes idénticos hasta k + 1.000.
- [ ] Rendimiento: coste del hash anotado; no corre fuera de los puntos fijados.

## Notas de implementación
- `ISimulationRunner` según las firmas de ADR-0002; el ejecutor en línea ejecuta los pasos autorizados al llamar.
- Los restos de acumulador, créditos y entradas del agua entran con sus sistemas.

## Fuera de alcance
- Historia 012: SimCli. Historia 013: hilo propio.

## Archivos
- src/Simulation/Loop/ISimulationRunner.cs
- src/Simulation/Loop/InlineSimulationRunner.cs
- src/Simulation/Loop/SimulationWorld.cs
- tests/Simulation.Tests/Loop/InlineRunnerHashTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit en `tests/Simulation.Tests/Loop/`, escrito antes que la implementación y en verde; /soak-test cuando exista SimCli.
**Fallo inicial** (lo rellena /dev-story): `dotnet test TheGrass.sln --filter InlineRunnerHashTests` con los esqueletos: `Con error: 12, Superado: 0, Total: 12`. Todos por `System.NotImplementedException` (en `InlineSimulationRunner.Authorize` o `SimulationWorld.ComputeHash`).
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/bucle-y-hash/historia-001-escritor-canonico-y-hash.md; historia-009-pasos-diarios-y-diferidos.md; historia-010-particiones-fijas.md; production/stories/comandos/historia-013-codecs-y-hash-de-la-cola.md; production/stories/numeros-exactos/historia-007-detmath-exp-log.md
- Desbloquea: historias 012, 013 y 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
