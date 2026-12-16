# Historia 019-1: Confirmar un lote de terraza

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-019-1-confirmar-el-lote
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-33 (solape y muros antes)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado)
**Resumen del ADR**: un lote es un solo comando; sus encargos se confirman juntos.
**Versión del ADR**: ver cabecera del ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sin solape entre sus encargos.
- Prohibido: guardar que algo fue una terraza.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-33: sin solape, muros antes y balance del lote.

## Notas de implementación
- Parte de la 019 (D73 del usuario). De CA-33, aquí se verifican «sin solape» y «muros antes»; el balance del lote, en la 019-2.
- El lote viaja en el mismo comando de confirmar (`terraforming.confirm`, con la lista de encargos del lote): se amplían su declaración y su códec (versión 3), sin comando nuevo.
- `WorkOrderBatch.cs` valida todos los encargos antes de crear ninguno: cada uno cuenta con los niveles y los muros de los demás.
- `WorkOrders.cs` guarda el lote al que pertenece cada encargo sin terminar (también en el hash) y sirve primero los muros del lote: hoy el orden es por encargo y tramo, y los muros del segundo encargo irían tras los cortes del primero.

## Fuera de alcance
- La herramienta que genera los encargos (interfaz).
- Balance compartido, cancelación conjunta y fin del lote (019-2).

## Archivos
- src/Simulation/World/Terraforming/WorkOrderBatch.cs (nuevo)
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderHandler.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/WorkOrders.cs
- tests/Simulation.Tests/World/Terraforming/WorkOrderBatchTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): commit 76e0e45a, con la API vacía (`WorkOrderPart`, `Batch`, `BatchOf`): 8 de 12 fallan por comportamiento (versión 5 esperada y 4 real; lote de 3 partes crea 1 orden; solape y edificio aceptados; muros de la parte posterior no van primero; códec sin lote; formas vacías aceptadas).
**Verde final** (lo rellena /dev-story): commit 3631fabe; `dotnet test --filter "Category!=Slow&(Terraforming|Architecture|Commands)"`: 1078 en verde.
**Decisiones**: el comando pasa a la versión 5 con `Batch` (las demás partes; la primera es `Area`/`Walls`). Se valida cada parte por separado y luego que no compartan celdas (conflicto entre partes: se rechaza). El lote se guarda como columna `_batches` (id de la primera orden, 0 si ninguno) y entra en el hash.
**Revisión** (/revisar-codigo, propia): sin hallazgos bloqueantes; `WorkOrderValidation.cs` no necesitó cambios.

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED · Archivos: `WorkOrders.cs`, `WorkOrderBatchTests.cs` · nueva pasada tras arreglar el defecto de la revisión retroactiva (filtro previo: premisas y batería rápida).

1. Con un vaciado delante, las secciones de los muros se ligaban a segmentos equivocados (desde b4820a7d, la 016c-1) — Consecuencia: material, orden y «muro terminado» leídos de otro tramo — Propuesta: arreglado en cafd1a15 (test 53129c6d; fallo inicial: se esperaban los segmentos 2 y 3 y quedaban el 1 y el 2). Se emparejan con los segmentos de tarea `Wall`.

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md, production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md y production/stories/terraformacion/historia-015-cancelar.md (las cuatro implementadas; ninguna dependencia sin hacer)
- No a la vez con la 012b-1 (comparten `WorkOrderValidation.cs`)
- Desbloquea: historia 019-2 y, con ella, la 022 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: defectos de la revision arreglados por r205 con su test antes; decisiones aceptadas en bloque por el usuario el 2026-12-16; pendientes menores anotados en las fichas
