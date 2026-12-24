# Historia 020: La repetición del registro es fiel y el cierre diferido no se pierde al cargar

> **Épica**: comandos · **Estado**: Lista · **Capa**: Base · **Tipo**: Lógica · **Estimación**: M
> **Origen**: tanda A9 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-257, TD-258, TD-259, TD-444.
> **Especificación**: `docs/10-sistemas/partida/tiempo/especificacion.md` (aprobada), reglas 8 y 10 · **ADR**: ADR-0002, ADR-0003 D5 y D8 (aprobados)
> **Hash**: no cambia (el registro de órdenes no entra). Nada visible.

## Defectos comprobados en el código
- `CommandQueue.cs:149-165`: la orden se anota después de aplicarla; si el manejador lanza, no llega al registro.
- `OrderLogReplay.cs:39-51`: reenvía las órdenes y no compara lo obtenido con lo registrado.
- `PlayerCommandInbox.cs:58-60`: durante una repetición la presentación puede seguir dando órdenes, que desplazan las secuencias.
- `DeferredDayState.cs:52-58`: `DueStep` solo se exige ≥ 1; uno ya pasado carga y ese cierre no se ejecuta nunca (`TryRelease`, línea 71).

## Criterios de aceptación
- [ ] CA-H020-1: una orden del jugador cuyo manejador lanza queda en el registro (no aplicada) y la excepción sigue saliendo. Hoy falla: el registro está vacío.
- [ ] CA-H020-2: repetir un registro sobre otro estado inicial da error en el primer paso cuyo resultado o secuencia difiere, diciendo paso y secuencia. Cada paso se comprueba en el `FeedStep` siguiente; el último del registro, con un cierre explícito de la repetición (`OrderLogReplay`). Hoy falla: no hay error.
- [ ] CA-H020-3: con una repetición en curso, `Submit`, un lote y `TryWithdraw` de fuera se rechazan; al darse la última orden, vuelven a aceptarse. Empezar una repetición con órdenes en cola es un error. Hoy falla: se aceptan.
- [ ] CA-H020-4: cargar un cierre pendiente con `DueStep` ≤ `context.Header.Step` da `InvalidDataException`; con `Header.Step + 1` carga y se ejecuta en el paso siguiente. Hoy falla: carga sin error.

## Archivos (5, recontados)
`src/Simulation/Commands/CommandQueue.cs`, `OrderLog.cs`, `OrderLogReplay.cs`, `PlayerCommandInbox.cs`, `src/Simulation/Loop/DeferredDayState.cs`. Si CA-H020-3 obliga a tocar `PlayerCommandBatch.cs`, parar y avisar (el lote entra por `Accept`, en `PlayerCommandInbox.cs:90`: no debería).

## Dependencias
Ninguna. Van después las tandas B1 y B33.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
