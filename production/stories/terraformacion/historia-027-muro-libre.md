# Historia 027: Muro libre y un solo muro por celda

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82 y D87.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9, 9a, 9b y F5
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-100, CA-101, CA-105 (muro nuevo sobre otro)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Situación del código
`WallPlan.Of` solo crea secciones donde hay desnivel: el muro nace ligado a él y su altura no se puede pedir. Un encargo nuevo puede poner un muro sobre las celdas de uno terminado, con la base en el suelo (`Surface` no cuenta la subida del obstáculo): quedarían dos muros superpuestos.

## Criterios de aceptación
- [ ] CA-100: un muro libre de piedra de 10 celdas y 2 m en llano es construible; 10 secciones, 10 m³ y 80 h.
- [ ] CA-101: 3,01 m de piedra y 1,51 m de madera dan `wall_too_high`; altura 0 se rechaza por forma; 3,00 y 1,50 m, sí.
- [ ] CA-105 (parte del muro nuevo): un encargo de muro sobre celdas con un muro terminado se rechaza con `cell_already_walled`.
- [ ] Un muro sin altura pedida y con desnivel se comporta como hasta ahora (CA-14, CA-15, CA-51, CA-72).

## Notas de implementación
- `WallLine` admite una altura pedida opcional; sin ella manda el desnivel. `terraforming.confirm` pasa a la versión 3.
- El muro libre mide esa altura sobre la base de cada celda («sigue el terreno»); la coronación plana (D93) es de la [036](historia-036-coronacion-del-muro-libre.md).
- El lado alto del muro libre lo trata la 028; aquí la dirección de `WallLine` sirve para la longitud de la cara.

## Fuera de alcance
- Editar (030 a 033) y apilar (034).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer (012-1, 012-2 y 012-3 implementadas).
- Desbloquea: 028, 030-1, 034, 036

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
