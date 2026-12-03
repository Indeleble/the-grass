# Historia 007: Paso a Terminada al publicarse «Colonia extinta»

> **Épica**: estado-de-la-partida (`production/epics/estado-de-la-partida.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/estado-de-la-partida-007-fin-por-extincion
> **Versión del manifiesto**: 2026-12-03c
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/partida/inicio-y-fin/especificacion.md` (estado: aprobado), reglas 10 y 11; casos 8 a 11
**Pruebas**: `docs/10-sistemas/partida/inicio-y-fin/pruebas.md`, CA-24, CA-25, CA-27, CA-28 (parte de dominio)
**Requisitos**: TR-partida-001, TR-partida-004
**ADR**: ADR-0002 — Bucle y fases (aprobado); ADR-0003 (aprobado); ADR-0010 (D11)
**Resumen del ADR**: el hecho «Colonia extinta» llega de su dueño; este sistema cambia su estado por comando y pide la pausa; no escribe estado ajeno.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el ejecutor para tras un paso que lo exige; cambios por comando.
- Prohibido: aplicar un comando en el paso en que se emite; otra condición de fin.
- Límite: —

## Criterios de aceptación
- [ ] CA-24: GIVEN el hecho Colonia extinta (productor falso) THEN la partida pasa a Terminada con causa `extincion` y pide tiempo En pausa.
- [ ] CA-25: sin ese hecho, aunque mueran colonos, sigue En curso.
- [ ] CA-27 (dominio): a 50x la pausa se pide en ese paso, sin enfriamiento.
- [ ] CA-28 (dominio): en Terminada, tras «seguir observando» y reanudar, el tiempo corre, el estado y el resumen no cambian y se rechazan los comandos que modifican el mundo.
- [ ] Determinismo: mismo paso y hash en dos ejecuciones.
- [ ] Rendimiento: sin trabajo por paso.

## Notas de implementación
- Un solo paso a Terminada aunque el hecho se repita. Cómo pide la pausa y cómo se rechazan órdenes usa los mecanismos de bucle y comandos; si no existen, se para y se consulta.

## Fuera de alcance
- Contenido del resumen (historia 008).

## Archivos
- src/Simulation/GameStatus/ExtinctionHandler.cs
- src/Simulation/GameStatus/GameStateCommands.cs
- src/Simulation/GameStatus/GameStateMachine.cs
- tests/Simulation.Tests/Partida/ExtinctionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; `/soak-test`.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/estado-de-la-partida/historia-006-guardado-del-estado-y-resumen.md; épicas bucle-y-hash y comandos
- Desbloquea: historia 008

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
