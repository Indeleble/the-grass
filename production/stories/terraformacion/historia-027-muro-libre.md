# Historia 027: Muro libre y un solo muro por celda

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82, D87, D95 y D97.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9, 9a, 9b y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-100, CA-101, CA-102, CA-103, CA-105 (muro nuevo sobre otro), CA-124
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código
`WallPlan.Of` solo crea secciones donde hay desnivel: el muro nace ligado a él y su altura no se puede pedir. Un encargo nuevo puede poner un muro sobre las celdas de uno terminado, con la base en el suelo (`Surface` no cuenta la subida del obstáculo): quedarían dos muros superpuestos. `WallLine`, `PlannedWall` y `Wall` siguen llamando `HighSide` a la orientación de la cara.

## Criterios de aceptación
- [x] CA-100: un muro libre de piedra de 10 celdas ortogonales y 2 m en llano es construible; 10 secciones, 10 m³ y 80 h.
- [x] CA-101: 3,01 m de piedra y 1,51 m de madera dan `wall_too_high`; altura 0 se rechaza por forma; 3,00 y 1,50 m, sí.
- [x] CA-102 y CA-103: con el muro libre, el apoyo y los dos lados de la 028 (solo tests).
- [x] CA-105 (parte del muro nuevo): un encargo de muro sobre celdas con un muro terminado se rechaza con `cell_already_walled`.
- [x] CA-124: un muro libre al pie de tierra natural más alta que él es construible, mide la altura pedida y no lleva talud.
- [x] Un muro sin altura pedida se comporta como tras la 028 (CA-14, CA-15, CA-51, CA-72, CA-128).

## Notas de implementación
- Primero un commit de refactor: `HighSide` pasa a `Facing` en `WallLine`, `PlannedWall` y `Wall` (y en sus usos de `CommittedEarth` y `WallDemolition`), con el mismo valor. En `ConfirmWorkOrder` el mensaje deja de hablar de «side».
- `WallLine` admite una altura pedida opcional; con ella manda siempre la altura, haya o no desnivel (D97). `terraforming.confirm` pasa a la versión 3.
- El muro libre mide esa altura sobre la base de cada celda («sigue el terreno»); la coronación plana y la pipeta (D93, D99–D101) son de la [036](historia-036-coronacion-del-muro-libre.md).
- Las esquinas entre encargos (D98) son de la [037](historia-037-esquinas-entre-encargos.md): aquí `cell_already_walled` vale para cualquier celda compartida.

## Fuera de alcance
- Editar (030 a 033), apilar (034), esquinas (037).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- src/Simulation/World/Terraforming/CommittedEarth.cs (solo el renombre)
- src/Simulation/World/Terraforming/WallDemolition.cs (solo el renombre)
- src/Simulation/World/Terraforming/WallSupport.cs (solo el renombre; 7.º archivo autorizado por el usuario, 2026-12-14)
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story): los tests de `00569c18` no compilan contra el código anterior: `WallLine` sin `HeightUnits` ni cuarto parámetro (CS1061, CS1729) y `WorkOrderRejections` sin `WallTooHigh` ni `CellAlreadyWalled` (CS0117).
**Verde final** (lo rellena /dev-story): `feb68935`. Rápidas 7706 (Simulation) y 1303 (Presentation), lentas de Terraforming 12, build sin warnings y formato limpio.

## Desviaciones
- Sin soak (indicado al lanzar la sesión).
- CA-100: `pruebas.md` cuenta celdas de 1 m²; la celda real tiene 2 m de lado, así que el test da 20 m³ de piedra y 160 h para 10 celdas y 2 m.
- CA-102 y CA-103 están en `WallSupportTests.cs` y no en `WallTests.cs`: ahí está el ejecutor de obras.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: Walls.cs, ConfirmWorkOrder.cs, ConfirmWorkOrderCodec.cs, WorkOrderValidation.cs (renombre: además CommittedEarth.cs, WallDemolition.cs, WallSupport.cs)
1. `WorkOrderValidation.Evaluate` da por construible un muro con altura 0 o negativa (sin secciones); solo lo rechaza la forma del comando — Consecuencia: una vista previa que consulte sin enviar lo daría por bueno y el envío fallaría — Propuesta: deuda (disparador: historia de interfaz de muros que pida la altura).

## Dependencias
- Depende de: production/stories/terraformacion/historia-028-lado-que-sujeta-el-muro-libre.md, production/stories/terraformacion/historia-029-cancelar-deja-los-muros.md (quita el último uso de `HighSide` en `CancelWorkOrderHandler.cs`).
- Desbloquea: 030-1, 034, 036, 037
- Códec de `terraforming.confirm`: la 027, la 036 y la 034 suben su versión, una cada vez, respecto a la última integrada; no van a la vez.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
