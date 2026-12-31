# Historia 026: La acequia sigue pasando al levantar o demoler el muro

> **Épica**: acequias-que-riegan (`production/epics/acequias-que-riegan.md`), fila AR4
> **Estado**: Bloqueada (022 y 025)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1243: creada)

## Contexto
**Origen**: al levantar el muro sube la cota de su celda y, con ella, el fondo de la acequia: hay que evitarlo.
**Especificación**: `agua/obras-hidraulicas` (aprobada), regla 13 y caso 25.
**Pruebas**: CA-66 y CA-43 (demoler el muro).
**Requisitos**: TR-ohid-001, TR-agua-019.
**ADR**: ADR-0020 (D5), ADR-0008; aprobados.
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cbe7fc801`)
- `ApplySegmentHandler.RaiseWalls` sube la celda con `TerrainEdit.ObstacleRise`. La fila de la cara guarda el fondo **por debajo de la cota de la cara**: si la cota sube, el fondo sube con ella.

## Criterios de aceptación
Cada uno con su test antes, que falla por su aserción.
- [ ] CA-66: con el muro terminado, la solera es la misma cota que antes, a la unidad, y el agua sigue pasando: por un conducto si el borde queda bajo la coronación, o por el hueco abierto si llega a ella.
- [ ] Demoler el muro devuelve el canal abierto con la misma solera (CA-43).
- [ ] Levantar y demoler deja la rejilla y el hash como al principio.
- [ ] El cambio del muro y el de las caras llegan juntos al agua, en el mismo paso.
- [ ] Balance exacto con agua dentro en las dos operaciones.

## Archivos
Producción: 4 (≤ 5).
- `src/Simulation/World/Terraforming/ApplySegmentHandler.cs`
- `src/Simulation/HydraulicWorks/DitchesUnderWalls.cs` (nuevo)
- `src/Simulation/Session/SessionDitches.cs`
- `src/Simulation/Session/SessionTerraforming.cs`
Tests: `tests/Simulation.Tests/HydraulicWorks/DitchesUnderWallsTests.cs`.

## Fuera de alcance
- Una compuerta a media que queda bajo el muro: criterio de la [027](historia-027-cruces-de-compuertas-muros-y-acequias.md).

## Preguntas abiertas
Ninguna.

## Deuda
Al empezar: `tools/comprobar-deuda.ps1 -Archivos` con los de arriba. El 2026-12-31 no había ninguna deuda EXACTA en los archivos principales de la épica.

## Qué cambia en el hash, la huella y el soak
Nada sin muros sobre acequias.

## Dependencias
- **Depende de**: 022 y 025.
- **Desbloquea**: 027.
- **En serie con**: historias de terraformación que toquen `ApplySegmentHandler.cs`.

## Evidencias
- **Tipo**: Lógica · **Exigido**: tests en verde, con el test antes que la implementación.
- **Fallo inicial**: pendiente (la aserción que falla, no «no compila»).
- **Verde final**: pendiente.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
