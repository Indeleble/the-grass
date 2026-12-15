# Historia 019-3: Taludes y muros entre las partes de un lote

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-019-3-taludes-y-muros-entre-partes
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-15

## Contexto
**Condición previa**: permisos de la historia 001. Decidida por el usuario el 2026-12-15: el lote recalcula los taludes de cada parte contando los muros de las demás.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 y 10
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-33 («cada uno cuenta con los niveles y los muros de los demás»)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado)
**Resumen del ADR**: un lote es un solo comando; sus encargos se confirman juntos.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin solape entre sus encargos; el lote se valida entero antes de crear ninguno.
- Prohibido: guardar que algo fue una terraza.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-H019-3a: el corte de una parte que quitaría el apoyo de un muro planeado por otra parte del lote rechaza todo el lote con `WallWithoutSupport`, igual que si el muro estuviera ya construido.
- [ ] CA-H019-3b: los muros planeados por las demás partes cuentan como muros en pie al calcular los taludes de cada parte (un muro sujeta ambos lados, D95), igual que los propios y los construidos.
- [ ] CA-H019-3c: el resultado no depende del orden de las partes en el lote.
- [ ] CA-H019-3d: un lote de una sola parte, o de partes sin muros, da exactamente lo de hoy (mismo resultado y mismo hash).

## Notas de implementación
- Dos pasadas en `WorkOrderBatch`: la primera evalúa cada parte sola y saca sus muros planeados (`EvaluateAll` ya lo hace); la segunda vuelve a evaluar cada parte con los muros planeados de las demás como muros en pie. Las huellas no se solapan, así que los niveles de las demás no cambian el suelo que ve una parte; solo los muros importan. Si la segunda pasada cambia un muro planeado, repetir hasta que se estabilice o fijar un máximo técnico justificado.
- `WorkOrderValidation` gana una sobrecarga interna que recibe esos muros ajenos: entran en `standing` (taludes) y en la comprobación de `LosesSupport`, sin el permiso `GoesWith` de los propios.
- La razón del rechazo es la misma que ya existe; no hay código nuevo ni comando nuevo ni versión nueva del comando.
- Quitar de la ficha 019-1 el «límite conocido» y la nota «sin recalcular taludes» al terminar.

## Fuera de alcance
- La herramienta que genera los encargos (interfaz).
- Cambiar el balance o la cancelación del lote (019-2).

## Archivos
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrderBatch.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderBatchTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-019-1-confirmar-el-lote.md y production/stories/terraformacion/historia-019-2-balance-y-cancelacion-del-lote.md (implementadas)
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
