# Historia 008: Las órdenes del jugador entran desde la vista y sus resultados se publican

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: D114 (envío de órdenes desde `Game`).
**Especificación**: `interfaz/herramientas-de-trazado` (aprobada), reglas 4 y 8; `partida/tiempo` (aprobada), reglas 8 y 10
**Requisitos**: TR-tiempo-003, TR-trazado-006
**ADR**: ADR-0003 (aprobado) D5 («Jugador: el resultado entra en el registro de órdenes y en la publicación») y D8 (buzón seguro entre hilos); ADR-0010 (aprobado): la vista solo lee publicaciones; ADR-0029 (aprobado): la raíz registra los publicadores.
**Ensamblado**: Simulation · **APIs de Godot**: Ninguna

**Comprobado en el código (main, 2026-12-14)**: el buzón existe (`IPlayerCommandInbox`, comandos 007) pero `GameSession.Commands` es interno: desde fuera no se puede dar una orden. Los resultados quedan en `CommandQueue.Outcomes`, que no es seguro entre hilos y no se publica: ninguna publicación lleva `CommandOutcome`. `StepPublication.Events<T>()` ya admite eventos por paso.

## Criterios de aceptación
- [ ] CA-H008-1: `GameSession.PlayerInbox` da el buzón del jugador; una orden dada por él desde otro hilo se sella y se aplica como las de los tests de comandos 007.
- [ ] CA-H008-2: GIVEN dos órdenes del jugador aplicadas en el paso k, una aceptada y otra rechazada THEN la publicación del paso k trae dos `CommandOutcome` con su tique, aplicada o no, su motivo y su valor, en orden de aplicación.
- [ ] CA-H008-3: una orden retirada antes de sellarse no aparece en ninguna publicación; las órdenes de sistemas y de mods no se publican por esta vía.
- [ ] CA-H008-4: el hash de un día es el mismo con y sin este publicador (como publicación 009).
- [ ] CA-H008-5: en pausa no hay paso y no se publica ningún resultado; la orden sigue en cola (`QueuedCount`).

## Archivos
- src/Simulation/Session/GameSession.cs (`PlayerInbox`)
- src/Simulation/Commands/PlayerOutcomePublisher.cs (nuevo)
- src/Simulation/Session/SessionProcesses.cs (registra el publicador en la raíz)
- tests/Simulation.Tests/Commands/PlayerOutcomePublisherTests.cs (nuevo)

## Fuera de alcance
El seguimiento en la vista (009) y el aviso agrupado de órdenes rechazadas (`interfaz/avisos`).

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: — · **Verde final**: —

## Dependencias
- Depende de: nada pendiente (comandos 007 y la raíz de montaje 010a están en `main`). Si choca con 007 en `GameSession.cs`, van en serie.
- Desbloquea: 009.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
