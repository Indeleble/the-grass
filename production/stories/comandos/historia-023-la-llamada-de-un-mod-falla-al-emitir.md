# Historia 023: Una orden que nadie atiende falla dentro de la llamada del mod

> **Épica**: comandos · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: S
> **Origen**: deuda TD-186, revisión previa de `r1068-grabacion` (2026-12-28). **Paga**: TD-186.
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), regla 8 · **ADR**: ADR-0003 D10, ADR-0021 D8 (aprobados)
> **Hash**: no cambia. Nada visible.

## Contexto
`ModCommandScope.Hold` comprueba solo la forma: un tipo sin manejador falla en `Commit`, con las órdenes anteriores ya enviadas. En una partida montada ya no puede pasar (`CommandQueue.RequireHandlers`, TD-174, pagada en `r1068-grabacion`); queda en las colas que se montan sin la raíz, y `Open` sigue pidiendo un registro que la cola ya tiene. No se pagó en esa rama porque quitar el parámetro sale de la zona de la cola (`Mods/` y `Loop/`).

## Criterios de aceptación
- [ ] CA-H023C-1: emitir en una llamada abierta un tipo sin manejador lanza en `Emit`, no gasta número y no deja nada enviado al cerrar. Sustituye a `Commit_RefusedByAGameThatLacksAHandler_DoesNotReuseTheNumbersAlreadySent`. Basta con que `Hold` use `CommandQueue.CheckSendable`.
- [ ] CA-H023C-2: `ModCommandScope.Open` no recibe el registro de tipos, y `SubscriberPhase` y `ModHost` dejan de guardarlo si no lo usan para otra cosa.

## Archivos (3; 4 si `ModHostGame` pierde `Types`)
`src/Simulation/Commands/ModCommandScope.cs`, `src/Simulation/Loop/SubscriberPhase.cs`, `src/Simulation/Mods/ModHost.cs`; `src/Simulation/Session/GameSession.cs`.

## Dependencias
Después de que se integre `r1068-grabacion`.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
