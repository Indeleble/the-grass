# Historia 008: Las órdenes del jugador entran desde la vista y sus resultados se publican

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Hecha (2026-12-16)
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
**Exigido**: test xUnit escrito antes que la implementación. **Fallo inicial**: `aab80055`, no compila (CS1061, `GameSession` sin `PlayerInbox`) · **Verde final**: 6/6 de `PlayerOutcomePublisherTests`; rápidas 7759 + 1303; lentas de `Session` (14) y `Commands` (1); `dotnet format` limpio.

Además de los archivos previstos se tocan `CommandOutcomes.cs` y `CommandQueue.cs` (los resultados no tenían orden de aplicación): 5 archivos sin contar tests.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED · Archivos: PlayerOutcomePublisher, CommandOutcomes, CommandQueue, GameSession, SessionProcesses
1. Recorrer los resultados reservaba memoria en cada paso y el test del «día» corría seis — Consecuencia: basura por paso y test engañoso — Propuesta: arreglado en `67f57706`.

`SessionProcesses.Publishers` tiene 5 parámetros: es el montaje de la raíz, sin sitio mejor para agruparlos.

## Dependencias
- Depende de: nada pendiente (comandos 007 y la raíz de montaje 010a están en `main`). Si choca con 007 en `GameSession.cs`, van en serie.
- Desbloquea: 009.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 y a herramientas 017 y 018 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
