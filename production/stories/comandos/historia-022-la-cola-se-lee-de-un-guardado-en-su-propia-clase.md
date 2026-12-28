# Historia 022: La cola se lee de un guardado en su propia clase

> **Épica**: comandos · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: deuda TD-315, revisión previa de `r1068-grabacion` (2026-12-28). **Paga**: TD-315.
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), reglas 8 y 10 · **ADR**: ADR-0003 D11, ADR-0012 (aprobados)
> **Hash**: no cambia. El formato del guardado, tampoco. Nada visible.

## Contexto
`CommandQueue` suma casi 600 líneas en `CommandQueue.cs` y `CommandQueueSaving.cs` (umbral, 300 por clase). Emitir y aplicar no comparte nada con leer y comprobar lo guardado (`ReadSaved`, `ReadCounters`, `ReadPending`, `ReadQueued`) salvo los tipos y los emisores.

## Criterios de aceptación
- [ ] CA-H022C-1: leer y comprobar un guardado vive en una clase interna propia, que devuelve lo leído sin tocar la cola; la cola solo lo restaura. En `CommandQueue`, entre todos sus archivos, no queda lectura ni comprobación de guardados, y la clase nueva no pasa de 300 líneas. La cola seguirá por encima de 300: bajarla más pide extraer otra cosa, que no es de esta historia.
- [ ] CA-H022C-2: los bytes de `ExportState` y `WriteState` son los de antes: test con un guardado con contadores, pendientes y órdenes en el buzón, comparado byte a byte con el valor grabado antes del cambio.
- [ ] CA-H022C-3: un guardado dañado o con un emisor ausente se rechaza con el mismo `InvalidDataException` y deja la cola como estaba (`CommandQueueSaveTests`, sin cambiar sus aserciones).

## Archivos (3)
`src/Simulation/Commands/CommandQueue.cs`, `CommandQueueSaving.cs`, `SavedCommandQueue.cs` (nuevo).

## Dependencias
Después de que se integre `r1068-grabacion`. Comparte `CommandQueue.cs` con comandos 020: no van a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
