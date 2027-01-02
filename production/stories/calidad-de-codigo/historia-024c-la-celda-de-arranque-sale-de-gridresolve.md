# Historia 024c: La celda de arranque de un trazo sale de GridResolve

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Lista
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `ChannelResolve.cs` es una parte de `GridResolve`, en `Geometry`, y usa tipos del terreno. Una clase parcial no puede repartirse entre dos `namespace`.
**Qué hace**: `StartCellOf` (con `LeadingCell`) pasa a una clase nueva, `ChannelResolve`, en `World/Terrain`. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D5 y ADR-0020 D2 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

**[PREGUNTA]** ADR-0016 D5 y el manifiesto dicen «formas a celdas o caras solo con `GridResolve`». Esta historia y las 024d y 024e lo sacan a `World/Terrain.ChannelResolve`, así que necesitan antes una nota a esos ADR. Recomendada: la nota dice que la resolución de un trazo a caras de acequia vive en `ChannelResolve`, sigue siendo el único camino y `GridResolve` se queda con las formas que no dependen del terreno. La otra opción es dejar el cruce en la línea base.

## Criterios de aceptación
- [ ] CA-H024c-1: `StartCellOf` está escrito una sola vez, en `ChannelResolve`; cuerpo y firma iguales.
- [ ] CA-H024c-2: no aparece ningún cruce nuevo entre carpetas en `folder-cycles-baseline.txt`.
- [ ] CA-H024c-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones (solo `using` y el nombre de la clase); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H024c-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Simulation/`):
- World/Terrain/ChannelResolve.cs (nuevo)
- Geometry/ChannelResolve.cs (pierde `StartCellOf` y `LeadingCell`)
- HydraulicWorks/BuildDitchHandler.cs
- HydraulicWorks/DitchPublisher.cs
- Preview/DitchMouths.cs

## Fuera de alcance
`ResolveChannel` (024d y 024e). `PolylineOf` y `ShareOfLength` son geometría pura y se quedan en `GridResolve`.

## Dependencias
Depende de: 024b y la nota a los ADR (P8).
Desbloquea: 024d.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, `World/Terrain -> Geometry` de 4 a 5.
- La nota de P8 ya está en ADR-0016 y ADR-0020: la pregunta queda cerrada. En serie con la 033 (`DitchPublisher.cs`). Recibe de la 031 el comentario de `MaxTries`.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
