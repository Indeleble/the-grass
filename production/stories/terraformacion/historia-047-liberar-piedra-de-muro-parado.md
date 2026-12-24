# Historia 047: La piedra de un muro parado se libera

> **Épica**: terraformacion · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: S
> **Origen**: tanda A2 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-505, TD-510
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), regla 4 · **ADR**: ADR-0016 (aprobado), D8
> **Cambia la simulación**: solo al emitir el comando, que hoy nadie emite (latente).

## Defecto comprobado en el código
`CommittedEarth.cs:~414-452`, `ReleaseStalledEarthHandler.Validate` exige `IsAwaitingEarth`: un muro parado se rechaza con `SegmentRejections.NotPending`, y `Apply` solo libera tierra. La regla 4 dice que la piedra se compromete y se libera «de la misma forma».

## Criterios de aceptación
- [ ] CA-H047-1: con todos los muros del grupo parados `dias_atasco_aviso` y ningún corte pendiente, `release_stalled_earth` sobre un muro libera su piedra reservada. Hoy falla: se rechaza `NotPending` (`CommittedEarth.cs:~414-452`).
- [ ] CA-H047-2: con un corte pendiente o algún muro del grupo sin parar, la piedra no se libera. Debe quedar en verde.
- [ ] CA-H047-3: el comportamiento con rellenos no cambia (tests de hoy en verde).

## Puntos de la tanda que NO se sostienen (se quitan)
- **TD-511**: la regla 5 dice que «vaciar» del jugador solo acarrea lo libre (`StockpileCommands.cs:201-225`); el tramo de vaciado de un acopio pisado ya lo mueve todo.
- **TD-509**: `CancelWorkOrderHandler.cs:82` ya llama a `CommittedEarth.ReleaseIfUnwanted` (la cancelación de caminos pasa por ahí); la tierra solo se queda si otros rellenos la esperan, como pide la especificación. Obsoleta.

## Archivos (2)
1. `World/Terraforming/ReleaseStalledEarth.cs` (nuevo): primero, en un commit `refactor(...)`, se mueven comando, codec y manejador (TD-510).
2. `World/Terraforming/CommittedEarth.cs`.

El registro de `Session/SessionTerraforming.cs:114,126,141` no cambia.

## Dependencias
Ninguna.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
