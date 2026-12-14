# Historia 036: Coronación del muro libre

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D93.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9a
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-117, CA-118
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0004, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-117: con coronación plana todas las coronaciones quedan a la base más alta más la altura pedida; siguiendo el terreno, cada segmento mide la altura pedida.
- [ ] CA-118: un muro plano cuyo segmento más bajo pasa del máximo del material da `wall_too_high`.

## Notas de implementación
- La elección va en `WallLine` junto a la altura pedida y se conserva en el muro terminado (la usan la 033 y la 022).
- Campo nuevo en el códec de `terraforming.confirm`; la versión sube respecto a la de la 027 si esta ya está integrada.
- M7 (altura sobre la base más alta), aplicada la recomendada.

## Fuera de alcance
- Subir y ampliar un muro plano (030-2 y 033; CA-119 se comprueba en la 033).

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
- Depende de: historia-027-muro-libre.md. No va a la vez que la 028 ni la 034 (`Walls.cs`).
- Desbloquea: 033

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
