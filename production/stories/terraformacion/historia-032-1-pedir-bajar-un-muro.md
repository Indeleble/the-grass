# Historia 032-1: Pedir bajar un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 030-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82 y D86.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 (demoler) y 9b
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-107, CA-110 (bajar)
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-107: bajar un muro que contiene un desnivel incluye el talud que corta el lado alto desde la nueva coronación; con un edificio en la franja, no es construible.
- [ ] Bajar a 0 o no bajar se rechaza por forma (M4, aplicada la recomendada).
- [ ] La bajada que deja sin apoyo a secciones que no cambian se rechaza con `wall_without_support` (D81).
- [ ] CA-110: con el encargo del muro sin terminar se rechaza con su motivo.

## Notas de implementación
- Reutiliza el talud de `WallDemolition`, partiendo de la nueva coronación en vez del lado bajo.

## Archivos
- src/Simulation/World/Terraforming/WallEditing.cs
- src/Simulation/World/Terraforming/WallDemolition.cs
- src/Simulation/World/Terraforming/EditWall.cs
- src/Simulation/World/Terraforming/EditWallCodec.cs
- src/Simulation/World/Terraforming/EditWallHandler.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-030-1-pedir-subir-un-muro.md. No va a la vez que la 030-2 ni la 033.
- Desbloquea: 032-2

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
