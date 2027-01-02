# Historia 033: La acequia publicada lleva números de celda

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PublishedDitch.Cells` es una lista de `CellIndex`, del terreno. Es lo único que une `Publication` con `World.Terrain`, y todos los que la leen piden enseguida `.Value`.
**Qué hace**: `Cells` pasa a lista de `int`.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 y ADR-0020 (aprobados) · **Ensamblado**: Simulation, Presentation y Game · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H033-1: el cruce `Publication → World.Terrain` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H033-2: el comentario de `Cells` dice qué es cada número (índice de celda del mapa).
- [ ] CA-H033-3: sin cambio de comportamiento: batería rápida y lentas de `HydraulicWorks`, `Publication` y `Preview` en verde antes y después; en los tests solo cambia cómo se escribe la celda; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H033-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción:
- src/Simulation/Publication/PublishedDitches.cs
- src/Simulation/HydraulicWorks/DitchPublisher.cs
- src/Simulation/Preview/WorldCapture.cs (`:213`)
- src/Presentation/View/DitchWaterRibbon.cs (`:85`)
- src/Game/Terrain/Trial/DitchWaterTrial.cs (`:418-478`)

## Fuera de alcance
Otros tipos publicados.

## Dependencias
Depende de: 002. En serie con acequias 012 y 024, que amplían lo que se publica de una acequia.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- CA-1 precisado: el cruce `Publication -> World/Terrain` baja de 2 a 1; queda `PublishedEarthworks.cs` (034 y 035).
- En `size-baseline.txt`, `DitchWaterTrial` de 468 a 467 si se quita el comentario que deja de ser cierto.
- En serie con la 024c.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
