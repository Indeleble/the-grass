# Historia 038: Una sola tangente en grados

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`) · **Estado**: Lista · **Capa**: Núcleo · **Tipo**: Lógica (refactor) · **Estimación**: S
> **Origen**: tanda T30 de `triaje-cierre-2026-12-26.md` y B26 de `triaje-deuda-y-errores-2026-12-24.md`. **Paga**: TD-456
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), taludes · **ADR**: ADR-0002, ADR-0009 (aprobados)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: no debe cambiar ningún resultado.

## Defecto comprobado en el código (`42b37fe0`)
La división `DetMath.Sin / DetMath.Cos` de un ángulo en grados está en ocho sitios de `src/`:
- Cinco copias sueltas en `src/Simulation`: `World/Terraforming/Batter.cs:49-52`, `MapGeneration/WadiSection.cs:66-70`, `Outcrops.cs:67-71`, `ValleyProfile.cs:172-176` y `StartPond.cs:88-92`. Las quita esta historia.
- Una en `src/Content/MapGenerationRules.cs:211-215`. La quita la 038b (`Content` no ve los tipos ni los miembros `internal` de `Simulation`).
- Dos con un factor delante, `factor * Sin / Cos`: `MapGeneration/Drainage.cs:21` y `RockMarking.cs:36`. **Quedan fuera**: pasarlas a `factor * Tangent(...)` cambia el orden de las operaciones y puede cambiar el resultado (CA-H038-2 y 3).

Cambiar una copia y no otra cambia resultados.

## Criterios de aceptación
- [ ] CA-H038-1: en `src/Simulation` la fórmula suelta queda solo en `Batter.Tangent`. `WadiSection.Tangent` delega en ella (la usan además `ChunkRelief`, `DryStreams` y `SessionRoadRules`, que no cambian) y las otras tres copias desaparecen. Un test que lee las fuentes de `src/Simulation` exige una sola aparición; hoy falla con cinco. El test cuenta `DetMath.Sin(x) / DetMath.Cos(x)` **sin factor delante** (`(?<!\*\s*)DetMath\.Sin\((\w+)\)\s*/\s*DetMath\.Cos\(\1\)`), así que no cuenta `Drainage.cs` ni `RockMarking.cs`.
- [ ] CA-H038-2: las operaciones conservan su orden (`grados * Math.PI / 180`): los tests de generación y de taludes siguen en verde sin tocar sus valores.
- [ ] CA-H038-3: el hash del día 1 no cambia.

## Archivos (4)
`src/Simulation/MapGeneration/`: `WadiSection.cs`, `Outcrops.cs`, `ValleyProfile.cs`, `StartPond.cs`. `Batter.cs` ya tiene el método `internal` y no cambia.

## Fuera de alcance
Llevar la fórmula a `DetMath`: es `TheGrass.ModApi`, API pública con versión.

## Dependencias
En serie con generación 035 (toca `Outcrops.cs`) y con 031 (toca `StartPond.cs`). La 038b va detrás.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (aquí, el de fuentes).
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
