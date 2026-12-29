# Historia 048: Las caras cortas cuentan como el mínimo

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH4
> **Estado**: Bloqueada (047)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (decisión del usuario sobre el hallazgo 1 de la revisión r1140)

## Contexto
**Especificación**: `agua/obras-hidraulicas` (aprobada), casos límite 17 y 18.
**Pruebas**: CA-23.
**ADR**: ADR-0020 (aprobado), nota del 2026-12-29 «largo mínimo de cara».
**Ensamblados**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] `ChannelQuantisation.Of` da a una cara más corta que el mínimo el largo mínimo; las demás no cambian. Test antes (aserción que falla: una cara de 10 cm da 10 y se esperan 100).
- [ ] La fila de la rejilla, el guardado y el trazo aceptado no cambian.
- [ ] Con una cara de 1 cm y una zanja de 1,2 m llena junto a un río de 1 m, los subpasos son los de una cara de 1 m (243 antes del factor del canal; el test fija el número con el factor).
- [ ] Medida, sobre una acequia con un tramo de 10 cm y otro de 1 cm: Courant ≤ 1 en cada subpaso, balance de masa exacto y diferencia de caudal a la salida frente a la misma acequia sin recorte y con los subpasos que pida. Se anota; si pasa del 5 %, se dice antes de dar el valor por bueno.
- [ ] El área de la zanja de una celda (`DitchCells`) usa el largo recortado: se anota cuánto crece en una cara de 1 cm y el balance sigue exacto.

## Archivos
Contar antes de empezar (práctica 1 de épica).
- src/Simulation/Water/ChannelQuantisation.cs
- src/Simulation/Water/WaterProcesses.cs
- src/Simulation/Water/WaterSolverParameters.cs
- src/Simulation/Session/SessionWater.cs
Tests: `ChannelQuantisationTests.cs`, `ChannelSubstepTests.cs`.

## Fuera de alcance
- Cambiar qué trazos se aceptan.

## Qué cambia en el hash, la huella y el soak
Sin acequias, nada. Con caras cortas, el agua de esas acequias.

## Dependencias
- Depende de: 047.
- Desbloquea: 012a, 016.

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.
