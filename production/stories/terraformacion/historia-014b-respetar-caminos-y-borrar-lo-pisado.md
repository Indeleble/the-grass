# Historia 014b: Respetar caminos y borrar lo pisado

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Bloqueada (2026-12-14: con CA-50c, 50e y 50f pasa de 6 archivos; ver «Comprobación previa»)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: L
> **Rama**: historia/terraformacion-014b-respetar-caminos
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Condición previa**: permisos de la historia 001. No toca `src/Simulation/Roads/`.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 8, 11 (pasarela) y 12; `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 9 y 12
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-17c, CA-17d, CA-32, CA-50c, CA-50d, CA-50e, CA-50f, CA-50g, CA-87a, CA-87b, CA-88a, CA-88b, CA-88c, CA-88d
**Requisitos**: TR-terra-006
**ADR**: ADR-0016 (estado: aprobado); ADR-0003 (estado: aprobado); ADR-0029 — raíz de composición (**sin escribir**)
**Resumen del ADR**: la obra nunca escribe el estado de caminos: le avisa por un puerto de lo que pisa y caminos parte o borra.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: un sistema no escribe el estado de otro.
- Prohibido: borrar un camino pedido por el propio camino.
- Límite: ninguno.

## Criterios de aceptación
- [ ] CA-17c y CA-32: con «respetar caminos», la franja no cambia y el talud queda dentro del área, se descuenta de lo nivelado y la huella no se amplía.
- [ ] CA-50c, CA-50e y CA-50f: el talud contra un camino sin empezar o en obra se calcula con su rasante prevista; un encargo ajeno sin «respetar caminos» que comparte celdas fuera de la franja no solapa y esas celdas toman su altura; lo mismo con la obra nueva de un tramo En reemplazo.
- [ ] CA-17d: sin ella, al terminar el tramo solo se borra lo pisado: terraformación lo comunica por el puerto de caminos (doble) con las celdas pisadas, en orden de celda.
- [ ] CA-87a y CA-87b: un relleno bajo una pasarela que queda por debajo del tablero es construible sin aviso; uno que lo supera, o un corte bajo un pilar, es construible con el aviso de que se pierde la pasarela.
- [ ] CA-50d y CA-50g: el borde vertical que cubre el encargo nuevo de un tramo editado, o de un resto partido, no recibe cierre ni queda como escalón abierto.
- [ ] CA-88a a CA-88d: al partir un tramo En reemplazo, los encargos nuevos de los restos no solapan con el ajeno; el encargo sin empezar pasa a Cancelado sin Cerrando; el de un resto que no es construible por otra causa queda Bloqueado (la transición la implementa la 025; aquí se comprueba que se pide).

## Notas de implementación
- Parte de la antigua historia 014 (ver 014a-1). CA-50c, CA-50e y CA-50f vienen de la antigua 014a (decisión D67).
- El lado de caminos (Partido, restos, Desmantelando por obra ajena) es de una historia de caminos sin escribir (épica de caminos, «obras ajenas sobre caminos»): aquí se prueba contra un doble del puerto.

## Comprobación previa (2026-12-14)
- **Más de 6 archivos.** «Respetar caminos» no existe aún en `ConfirmWorkOrderCommand`: además de los 5 de «Archivos» hacen falta `ConfirmWorkOrder.cs`, `ConfirmWorkOrderCodec.cs`, `ConfirmWorkOrderHandler.cs` y `Batters.cs`.
- CA-50e pide revalidar el encargo del camino al terminar el ajeno; la transición es de la 025, que depende de esta: aquí solo puede comprobarse que se pide, como en CA-88d.
- `[PREGUNTA]` Partir propuesta, sin comprobar contra el código archivo a archivo: 014b-1 «respetar caminos» y taludes contra un camino (CA-17c, CA-32, CA-50c, CA-50e, CA-50f; tras 014a-1, sin esperar a caminos 011); 014b-2 borrar lo pisado, pasarela y restos partidos (CA-17d, CA-87, CA-88, CA-50d, CA-50g; tras caminos 011, 018 y 024).

## Fuera de alcance
- La madera recuperada de la pasarela borrada (recursos y caminos).

## Archivos
- src/Simulation/World/Terraforming/RoadConstraints.cs
- src/Simulation/World/Terraforming/IRoadOverrunPort.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/TargetSurface.cs
- src/Simulation/World/Terraforming/ClosingBatters.cs
- tests/Simulation.Tests/World/Terraforming/RoadConstraintsTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit con rejilla real y doble de caminos, escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-014a-1-puerto-lector-y-grupo-del-camino.md, production/stories/terraformacion/historia-016-cierres-y-escalon-abierto.md, production/stories/caminos/historia-011-editar-y-desmantelar.md y, para la pasarela, production/stories/caminos/historia-018-pasarela-tablero-y-paso-cortado.md y historia-024-pasarela-geometria-del-tablero-y-pilares.md
- Desbloquea: historia 025 de esta épica (CA-88d); las historias de caminos de obras ajenas

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
