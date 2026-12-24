# Historia 022: El estado de recursos conoce los emisores

> **Épica**: recursos-y-materiales · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A8 de `triaje-deuda-y-errores-2026-12-24.md`, preparación de la 020. **Paga**: TD-379 (con la 020 y la 021).
> **Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (aprobada), regla 8 · **ADR**: ADR-0003 D4 y ADR-0012 (aprobados)
> **Hash**: no cambia. Nada visible.

## Por qué hace falta
El titular de una reserva se guarda con el ID de texto del emisor, no con su número: `EmitterTable.cs:50-54` numera por orden de ID y el número cambia con los mods (`CommandQueueSaving.cs:11`). `ResourceState` no recibe la tabla (`SessionStates.cs:79`), la tabla se crea dentro de `SessionCommands.Mount` (`SessionCommands.cs:43`) y no traduce de número a ID.

## Criterios de aceptación
- [ ] CA-H022-1: `EmitterTable` devuelve el ID de texto de un emisor de sistema o de mod, y lanza con un número que no lista. Primero la firma.
- [ ] CA-H022-2: el `ResourceState` de una partida montada tiene la misma tabla que su cola de comandos.
- [ ] CA-H022-3: el punto del día 1 12:00 no cambia.

## Archivos (5)
`src/Simulation/Commands/EmitterTable.cs`, `src/Simulation/Session/SessionCommands.cs`, `GameSession.cs`, `SessionStates.cs`, `src/Simulation/Resources/ResourceState.cs`. En `ResourceState` la tabla es opcional: los tests que lo construyen compilan sin cambios.

## Dependencias
Ninguna. `SessionStates.cs` está hoy reclamado por la sesión r748: esperar a que se integre.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones (mismo hash).
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
