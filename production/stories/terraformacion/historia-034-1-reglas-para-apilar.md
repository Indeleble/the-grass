# Historia 034-1: Reglas para apilar un muro sobre otro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: decisiones D82 a D84. Partida de la [034](historia-034-apilar-muros.md).
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9c
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-112, CA-113, CA-114
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-112 (construible): un muro de madera pedido sobre uno de piedra es construible.
- [ ] El de arriba se apoya en un solo muro, el de abajo pedido, y mide la altura pedida sobre su coronación en cada celda (decidido por el usuario, 2026-12-14).
- [ ] CA-113: límite de la pila por celda (total con el de la piedra, partes de madera con el de la madera), `wall_too_high`.
- [ ] CA-114: una línea que se sale del muro de abajo no es construible.
- [ ] La base de cada segmento apilado es la coronación de debajo.

## Notas de implementación
- El apilado se pide de forma explícita en `WallLine` (`Wall.cs`); sin ello sigue el `cell_already_walled` de la 027. Un encargo no admite dos muros en una celda (M5, aplicada la recomendada).
- El límite se calcula con los valores de `data/`, sin constantes nuevas.

## Fuera de alcance
- `stone_over_wood` (034-2), el comando y la construcción (034-3), el bloqueo y apoyo de la pila (035).

## Archivos
- src/Simulation/World/Terraforming/Wall.cs
- src/Simulation/World/Terraforming/WallPlan.cs
- src/Simulation/World/Terraforming/WallPile.cs (nuevo)
- src/Simulation/World/Terraforming/WorkOrderValidation.cs
- tests/Simulation.Tests/World/Terraforming/WallPileTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-027-muro-libre.md
- No va a la vez que la 027 ni la 036 (`WallLine`), ni que otras que cambian `Wall.cs` o `WorkOrderValidation.cs` (037, 038-1, 038-2).
- Desbloquea: 034-2

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
