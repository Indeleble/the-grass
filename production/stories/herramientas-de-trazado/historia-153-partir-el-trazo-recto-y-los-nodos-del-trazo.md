# Historia 153: Partir el trazo recto y los nodos del trazo

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Borrador (falta `/story-readiness`; espera a que la 068b, la 068b-2 y la 068d estén integradas)
> **Capa**: Simulación
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-27

## Contexto
**Origen**: previa r991 de `sesion/r974-068b` («Apuntado, no bloquea»). Tras la 068d, `StraightStroke.cs` tiene 410 líneas y `StrokeNodes.cs` 315, por encima del umbral orientativo de 300. Partirlos en aquella rama pasaba de 6 archivos.
**Qué hace**: mueve código a clases propias. Sin cambiar comportamiento ni firmas de lo que se usa desde fuera.
**ADR**: ADR-0016 (aprobado), D3 · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H153-1: `StraightStroke` se queda con qué es cada vértice y cómo se unen dos primitivas (`Classify`, `IsToRound`, `AreTangent`, `GoOn`, `HidesACorner`, `TurnsAt`, `IsGentleTurn`). El redondeo de los quiebros (de `FilletsOf` a `Assembled`) pasa a `KinkRounding`, y `StraightStroke.Round` lo llama, para que nadie de fuera cambie.
- [ ] CA-H153-2: `StrokeNodes` se queda con dónde van los nodos; `Cut` y la clase `Sections` pasan a `StrokeSections`.
- [ ] CA-H153-3: los cuatro archivos quedan por debajo de 300 líneas.
- [ ] CA-H153-4: sin cambios de comportamiento: rápidas y lentas de `Geometry` y `Roads` en verde sin tocar ningún test; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H153-5: commits solo `refactor(...)`; build sin warnings y `dotnet format --verify-no-changes`.

## Archivos (4)
- `src/Simulation/Geometry/StraightStroke.cs`
- `src/Simulation/Geometry/KinkRounding.cs` (nuevo)
- `src/Simulation/Geometry/StrokeNodes.cs`
- `src/Simulation/Geometry/StrokeSections.cs` (nuevo)

## Fuera de alcance
`Biarc.cs` (342 líneas), que también pasa del umbral; cambiar firmas o acortar métodos.

## Dependencias
068b, 068b-2 y 068d integradas. En serie con la [068c](historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md), que toca `StraightStroke.cs`.

## Evidencias
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
