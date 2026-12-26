# Historia 038b: La tangente en grados de Content

> **Épica**: generacion-del-mapa (`production/epics/generacion-del-mapa.md`) · **Estado**: Lista (detrás de la 038) · **Capa**: Núcleo · **Tipo**: Lógica (refactor) · **Estimación**: XS
> **Origen**: previa r858 de `r856-fichas`, hallazgo 1; parte de la 038. **Paga**: TD-456 (lo que la 038 deja en `src/Content`)
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada), taludes · **ADR**: ADR-0002, ADR-0009 (aprobados)
> **Versión del manifiesto**: 2026-12-12b
> **Cambia la simulación**: no debe cambiar ningún resultado.

## Defecto comprobado en el código (`42b37fe0`)
`src/Content/MapGenerationRules.cs:211-215` repite la fórmula de `Batter.Tangent`. `Batter` es público pero `Tangent` es `internal`, y `WadiSection` es `internal`.

## Criterios de aceptación
- [ ] CA-H038b-1: `Batter.Tangent` pasa a `public` y `MapGenerationRules` la llama; su `Tan` propio desaparece. El test de fuentes de la 038 pasa a leer todo `src/` y exige una sola aparición; hoy (tras la 038) falla con dos. `Drainage.cs` y `RockMarking.cs` siguen fuera por tener factor delante.
- [ ] CA-H038b-2: los tests de contenido y de taludes siguen en verde sin tocar sus valores.
- [ ] CA-H038b-3: el hash del día 1 no cambia.

## Archivos (2)
`src/Simulation/World/Terraforming/Batter.cs`, `src/Content/MapGenerationRules.cs`.

## Fuera de alcance
Llevar la fórmula a `DetMath`: es `TheGrass.ModApi`, API pública con versión.

## Dependencias
Generación 038.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación (aquí, el de fuentes).
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
