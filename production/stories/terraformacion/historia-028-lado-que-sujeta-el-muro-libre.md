# Historia 028: El muro libre sujeta por el lado que se rellene

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 027)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisión D88.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 y 9a
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-102, CA-103
**Requisitos**: TR-terra-002
**ADR**: ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-102: sin lado alto, cortar junto a cualquier lado sin bajar de la base es construible; tras rellenar A, cortar en A bajo la coronación da `wall_without_support` y en B hasta la base, no.
- [ ] CA-103: con los dos lados a la misma altura no hay lado alto; con A más alto, A lo es.
- [ ] Los muros que nacieron con desnivel se comportan como hasta ahora.

## Notas de implementación
- El lado alto se deduce del terreno de los dos lados; el primero que queda por encima de la base lo es mientras lo esté (M3, aplicada la recomendada). Como "el primero" es historia, si hay que guardarlo entra en el hash.
- El talud de relleno no va contra la cara por ningún lado mientras no pase de la coronación.

## Fuera de alcance
- Pilas (035).

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- src/Simulation/World/Terraforming/Batters.cs
- tests/Simulation.Tests/World/Terraforming/WallSupportTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-027-muro-libre.md
- Desbloquea: 030-1

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
