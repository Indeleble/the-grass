# Historia 019-3: Taludes y muros entre las partes de un lote

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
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
- [x] CA-H019-3a: el corte de una parte que quitaría el apoyo de un muro planeado por otra parte del lote rechaza todo el lote con `WallWithoutSupport`, igual que si el muro estuviera ya construido.
- [x] CA-H019-3b: los muros planeados por las demás partes cuentan como muros en pie al calcular los taludes de cada parte (un muro sujeta ambos lados, D95), igual que los propios y los construidos.
- [x] CA-H019-3c: el resultado no depende del orden de las partes en el lote.
- [x] CA-H019-3d: un lote de una sola parte, o de partes sin muros, da exactamente lo de hoy (mismo resultado y mismo hash).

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
**Fallo inicial** (lo rellena /dev-story): commit e666a1d3: el corte bajo el muro de otra parte se rechazaba con `OverlapsWorkOrder` (id 4) en vez de `WallWithoutSupport` (id 8), en los dos órdenes; el relleno junto al muro ajeno daba lo mismo que solo. CA-H019-3c y 3d ya pasaban (protegen contra regresión).
**Verde final** (lo rellena /dev-story): commit 7d65092d; rápidas `Category!=Slow`: 7819 en verde; lentas de Terraforming: 12 en verde; `dotnet format --verify-no-changes` limpio. Sin soak (decisión de la tarea).
**Decisiones**: una sola segunda pasada, sin repetir: el plan de un muro depende solo de su propia área, así que la segunda pasada no cambia lo que planean las demás. Si alguna parte no se puede construir sola se devuelve la primera pasada. Sin muros ajenos no se reevalúa (mismo resultado y hash).
**Revisión** (/revisar-codigo, propia): sin hallazgos; `ConfirmWorkOrderHandler` solo delega en `WorkOrderBatch.EvaluateAll`. Duplicado evitado compartiendo `WorkOrderValidation.Sections`.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED · Archivos: `WorkOrderBatch.cs`, `WorkOrderValidation.cs`, `WorkOrderBatchTests.cs` · nueva pasada tras arreglar el defecto de la revisión retroactiva (filtro previo: premisas y batería rápida).

1. Se rechazaba un lote cuya parte solo es construible gracias al muro que planea otra — Consecuencia: incumplía CA-H019-3b — Propuesta: arreglado en b29c9e30 (test 26f76635, en los dos órdenes; fallo inicial: `BatterDoesNotLand`). Los muros de todas las partes se planean antes de juzgar ninguna; sustituye a lo dicho en Evidencias sobre devolver la primera pasada.

## Dependencias
- Depende de: production/stories/terraformacion/historia-019-1-confirmar-el-lote.md y production/stories/terraformacion/historia-019-2-balance-y-cancelacion-del-lote.md (implementadas)
- Desbloquea: historia 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defectos de la revision arreglados por r205 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16; pendientes menores anotados en las fichas
