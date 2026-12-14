# Historia 034: Apilar un muro sobre otro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82 a D84.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9c
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-112, CA-113, CA-114
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-112: madera sobre piedra es construible y son dos muros; piedra sobre madera, `stone_over_wood`, también con muros entre medias.
- [ ] CA-113: límite de la pila por celda (total con el de la piedra, partes de madera con el de la madera), `wall_too_high`.
- [ ] CA-114: una línea que se sale del muro de abajo no es construible.
- [ ] La base de cada segmento apilado es la coronación de debajo; el muro nuevo se construye y la subida de la celda es la de arriba.

## Notas de implementación
- El apilado se pide de forma explícita en `WallLine`; sin ello sigue el `cell_already_walled` de la 027. Un encargo no admite dos muros en una celda (M5, aplicada la recomendada).
- El límite se calcula con los valores de `data/`, sin constantes nuevas.

## Fuera de alcance
- Bloqueo de lo de abajo y apoyo de la pila (035).

## Archivos
- src/Simulation/World/Terraforming/WallPile.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrder.cs
- src/Simulation/World/Terraforming/ConfirmWorkOrderCodec.cs
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/WallPileTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-027-muro-libre.md. No va a la vez que la 028 (`Walls.cs`).
- Desbloquea: 035

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
