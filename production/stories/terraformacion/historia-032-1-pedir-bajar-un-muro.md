# Historia 032-1: Pedir bajar un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 030-1)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D82, D86, D95 y D96.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 (demoler) y 9b
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-107, CA-110 (bajar), CA-120 (bajar), CA-121
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-107: bajar un muro que contiene limo incluye el talud que corta, desde la nueva coronación, cada lado con terreno por encima de ella (uno o los dos); con un edificio en la franja, no es construible.
- [ ] CA-120 (bajar): todos los segmentos bajan la misma cantidad (D96); si el más corto llega a 0, `wall_too_low` sin cambiar el estado; una cantidad ≤ 0 se rechaza por forma.
- [ ] La bajada que deja sin apoyo a secciones que no cambian se rechaza con `wall_without_support` (D81).
- [ ] CA-110: con el encargo del muro sin terminar se rechaza con su motivo.
- [ ] CA-121: su huella incluye las celdas de sus secciones (solape con otra edición o demolición).

## Notas de implementación
- Reutiliza el talud de `WallDemolition` (simétrico tras la 028), partiendo de la nueva coronación.
- Motivo nuevo `wall_too_low` (glosario de identificadores; decidido por el usuario, 2026-12-14).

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
- Depende de: production/stories/terraformacion/historia-030-1-pedir-subir-un-muro.md (y la 028, por el talud simétrico). No va a la vez que la 030-2a, 030-2b ni la 033.
- Desbloquea: 032-2

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
