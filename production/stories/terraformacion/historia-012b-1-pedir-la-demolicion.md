# Historia 012b-1: Pedir la demolición de un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/terraformacion-012b-1-pedir-la-demolicion
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9 (demoler), F3 (`horas_demoler_muro_m2`) y F4
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-94b, CA-94c
**Requisitos**: TR-terra-002
**ADR**: ADR-0003 (estado: aprobado); ADR-0006 (estado: aprobado); ADR-0008 (estado: aprobado), D4; ADR-0029 — raíz de composición (**sin escribir**; no bloquea: el registro real es suyo)
**Resumen del ADR**: la demolición es un encargo pedido por comando; el muro es una entidad que deja de existir al terminar.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: comando con códec; motivos con ID estable en inglés.
- Prohibido: constantes de balance en el código.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-94b: la demolición de un muro que contiene limo incluye un talud que corta el lado alto (3,22 m ± una celda) y su tierra va al acopio.
- [ ] CA-94c: pedir demoler un muro cuyo encargo no ha terminado se rechaza con su motivo.

## Notas de implementación
- Parte de la 012b (D73 del usuario).
- `DemolishWall.cs` declara `terraforming.demolish_wall` (ID propuesto en el glosario), su `Register` y sus motivos; el códec va aparte.
- El comando nombra un muro y sus segmentos contiguos (o todos).
- `SegmentState.cs` añade el tipo de tramo de demolición. Su celda y su coronación identifican el segmento de muro.
- El encargo lleva primero los cortes del talud y después los tramos de demolición: el orden de servicio es el de los identificadores.
- La validación excluye del talud y del apoyo el muro que se demuele. `WorkOrderValidation.cs` debe ofrecer a `WallDemolition` sus comprobaciones y sus tramos de corte, sin duplicarlos.
- El trabajo de F3 sale de `SegmentQuantities.WallsDemolished`, que ya existe.
- El corte del talud ya se aplica y va al acopio con lo que hay. Los tramos de demolición no se ejecutan todavía (012b-2).
- [PREGUNTA: aplicada la recomendada] D74 («al demoler no se toca el terreno») se refiere a la zanja de la celda del muro y su lado bajo, que no se rellenan. El talud que corta el lado alto (CA-94b, regla 9) se mantiene.

## Fuera de alcance
- Ejecutar la demolición (012b-2).
- Retirar muros sin lados al cancelar (015).

## Archivos
- src/Simulation/World/Terraforming/WallDemolition.cs (nuevo)
- src/Simulation/World/Terraforming/DemolishWall.cs (nuevo)
- src/Simulation/World/Terraforming/DemolishWallCodec.cs (nuevo)
- src/Simulation/World/Terraforming/DemolishWallHandler.cs (nuevo)
- src/Simulation/World/Terraforming/SegmentState.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/WallDemolitionTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): `CS0246: WallDemolition` no existe (commit del test).
**Verde final** (lo rellena /dev-story): `WallDemolitionTests` 15/15; `World.Terraforming` y `Architecture` 888/888; build y formato sin avisos. Sin soak (cierre-sin-soak).

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: WallDemolition, DemolishWall*, SegmentState, WorkOrderValidation
1. `TryStep` repite el de `WallPlan` — Consecuencia: dos sitios que cambiar para el paso de una celda — Propuesta: unificar en la 012b-2 (toca `Walls.cs`)
2. [PREGUNTA: aplicada la recomendada] «El muro que se demuele» es el muro entero, también al demoler solo parte: los segmentos que quedan no cuentan para el apoyo ni para el talud. Si contaran, ninguna demolición parcial de un muro con desnivel sería construible — Consecuencia: junto al corte, un segmento que queda puede perder la tierra que sostenía — Propuesta: confirmar con el usuario

## Dependencias
- Depende de: production/stories/terraformacion/historia-012-1-muro-en-el-encargo.md, production/stories/terraformacion/historia-012-2-muro-terminado-y-talud.md y production/stories/terraformacion/historia-012-3-material-y-piedra-del-muro.md (las tres implementadas; ninguna dependencia sin hacer)
- No a la vez con la 019-1 (comparten `WorkOrderValidation.cs`)
- Desbloquea: historia 012b-2 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
