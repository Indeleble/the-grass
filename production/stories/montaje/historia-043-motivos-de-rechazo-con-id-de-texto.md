# Historia 043: Un mod lee por qué se rechazó su comando

> **Épica**: montaje · **Estado**: Bloqueada (tanda B5, que cambia el puente de mods; ids de texto por aprobar) · **Capa**: Base · **Tipo**: Integración · **Estimación**: M
> **Origen**: tanda B6 de `triaje-deuda-y-errores-2026-12-24.md` y previa de `r844-veg-030`. **Paga**: TD-437
> **ADR**: ADR-0021 D7, ADR-0029 D6, ADR-0026 (aprobados)
> **Hash**: no cambia.

## Comprobado en el código (2026-12-26)
`GameSession.StartMods` pasa a `ModHost` un `ReasonIds` vacío. `ModCommandBridge.ReasonIdOf` lanza `InvalidOperationException` ante un motivo que no conoce, y el anfitrión lo contaría como fallo del mod. No basta con llenar la tabla: se indexa por `ReasonCode`, y cada sistema numera los suyos desde el principio, así que dos motivos distintos comparten número.

## Criterios de aceptación
- [ ] CA-H043-1: un mod cuyo comando rechaza un sistema lee el id de texto de ese motivo y su llamada no falla. Hoy lanza `Rejection reason <n> has no text id.` El motivo de `ditches.build` lleva además el trazo dentro del número (historia obras 052): el id es el de la causa, que se separa con `DitchReasons.TryRead`. El error de una orden `terraforming.confirm` mal formada dice además qué parte del lote, muro o forma está mal (`ConfirmWorkOrder.cs`; hallazgo K4).
- [ ] CA-H043-2: dos sistemas que rechazan con el mismo número dan ids distintos.
- [ ] CA-H043-3: un test recorre los motivos de todos los comandos que un mod puede enviar y falla si uno no tiene id.

## Preguntas abiertas
- `[PREGUNTA]` Los ids de texto de los motivos son API pública de mods: la lista la aprueba el usuario al desbloquear.

## Archivos (por recontar al desbloquear)
`Session/GameSession.cs`, `Mods/ModHost.cs`, `Mods/ModCommandBridge.cs`.

## Dependencias
Tanda B5 (TD-114, 261, 262, 263 y 357). Va antes que la primera fachada de comandos de mod.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
