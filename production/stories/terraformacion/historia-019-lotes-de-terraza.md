# Historia 019: Lotes de terraza

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-019-lotes-de-terraza
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 10 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-16, CA-22, CA-33
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado)
**Resumen del ADR**: un lote es un solo comando; sus encargos se confirman juntos.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin solape entre sus encargos; balance compartido.
- Prohibido: guardar que algo fue una terraza.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-33: sin solape, muros antes y balance del lote.
- [ ] CA-22: cancelar uno cancela el lote.
- [ ] CA-16: terminado, no queda entidad ni identificador de lote.

## Notas de implementación
- El lote viaja en el mismo comando de confirmar (`terraforming.confirm`, con la lista de encargos del lote): se amplían su declaración y su códec de la 007, sin comando nuevo.

## Fuera de alcance
- La herramienta que genera los encargos (interfaz).

## Archivos
- src/Simulation/World/Terraforming/WorkOrderBatch.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/CancelWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderBatchTests.cs

## Comprobación de 2026-12-14 (no implementada)
No se empezó: en la cadena iba detrás de 012b, que está bloqueada. Estimación por lectura parcial del código: los 5 archivos listados no bastan.
- El lote debe guardarse para cancelar junto (`WorkOrders.cs`).
- El balance compartido pasa por `SharingEarthWith`, hoy solo por camino (`WorkOrders.Roads.cs`).
- Probablemente también `WorkOrderValidation.cs`.

Serían 7 u 8 archivos. Partición posible: **019-1** confirmar el lote; **019-2** balance compartido y cancelación conjunta.

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md, production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md y production/stories/terraformacion/historia-015-cancelar.md
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
