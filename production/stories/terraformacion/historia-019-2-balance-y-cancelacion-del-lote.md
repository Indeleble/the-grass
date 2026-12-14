# Historia 019-2: Balance y cancelación conjunta del lote

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-019-2-balance-y-cancelacion-del-lote
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 4, 10 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-16, CA-22, CA-33 (balance)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado)
**Resumen del ADR**: los encargos de un lote se confirman juntos.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: balance compartido.
- Prohibido: guardar que algo fue una terraza.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-33: sin solape, muros antes y balance del lote.
- [ ] CA-22: cancelar uno cancela el lote.
- [ ] CA-16: terminado, no queda entidad ni identificador de lote.

## Notas de implementación
- Parte de la 019 (D73 del usuario). De CA-33, aquí se verifica el balance del lote; lo demás, en la 019-1.
- El lote comparte tierra y piedra como un grupo de camino: `SharingEarthWith` (`WorkOrders.Roads.cs`) y `GroupOf` (`CommittedEarth.cs`), con identificadores de compromiso que no choquen con los de encargo ni camino.
- `WorkOrders.cs` olvida el lote cuando terminan o se cancelan todos sus encargos.
- `CancelWorkOrderHandler.cs` cancela los encargos no terminados del lote; los terminados se quedan.

## Fuera de alcance
- Los taludes de cierre al cancelar (016).

## Archivos
- src/Simulation/World/Terraforming/WorkOrders.cs
- src/Simulation/World/Terraforming/WorkOrders.Roads.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderBatch.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderBatchTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-019-1-confirmar-el-lote.md (**sin hacer**)
- No a la vez con la 016 (**sin hacer**; las dos cambian la cancelación). CA-22 no la necesita: Cerrando ya existe, aunque todavía sin taludes de cierre.
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
