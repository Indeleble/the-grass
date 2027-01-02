# Historia 024c: La celda de arranque de un trazo sale de GridResolve

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: sesion/r1395-calidad-024abc
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `ChannelResolve.cs` es una parte de `GridResolve`, en `Geometry`, y usa tipos del terreno. Una clase parcial no puede repartirse entre dos `namespace`.
**Qué hace**: `StartCellOf` (con `LeadingCell`) pasa a una clase nueva, `ChannelResolve`, en `World/Terrain`. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D5 y ADR-0020 D2 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

**[PREGUNTA cerrada: ver «Revisión de criterios»]** ADR-0016 D5 y el manifiesto dicen «formas a celdas o caras solo con `GridResolve`». Esta historia y las 024d y 024e lo sacan a `World/Terrain.ChannelResolve`, así que necesitan antes una nota a esos ADR. Recomendada: la nota dice que la resolución de un trazo a caras de acequia vive en `ChannelResolve`, sigue siendo el único camino y `GridResolve` se queda con las formas que no dependen del terreno. La otra opción es dejar el cruce en la línea base.

## Criterios de aceptación
- [x] CA-H024c-1: `StartCellOf` está escrito una sola vez, en `ChannelResolve`; cuerpo y firma iguales.
- [x] CA-H024c-2: no aparece ningún cruce nuevo entre carpetas en `folder-cycles-baseline.txt`.
- [x] CA-H024c-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones (solo `using` y el nombre de la clase); SimCli día 1 12:00 con el mismo hash que `main`.
- [x] CA-H024c-4: commits solo `refactor(...)`.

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
**Verde final** (commits `4b6f66051` y `fe1ea03e5`):

- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` sobre la rama entera (024a, 024b y 024c): `Presentation.Tests` 4292 pasan; `Simulation.Tests` 12881 pasan, 1 omitido, 0 fallan. Sin avisos de compilación.
- Lentas de `Geometry`, `HydraulicWorks` y `Preview` en Release: 44 pasan, 0 fallan.
- `dotnet format --verify-no-changes`: limpio.
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- Líneas base: `World/Terrain -> Geometry` de 4 a 5; ningún cruce nuevo. En tests, solo el nombre de la clase en `DitchMouthsTests.cs`.
- `MaxTries` (Q-A10, llegado de la 031), medido sobre `Preview.Ditch` con una instrumentación temporal, no incluida: 9545 búsquedas con corte, 7535 al primer intento y 99 como máximo; 400 sin corte, de ellas 3 cortadas por el tope (las demás agotan antes sus candidatos). Es un límite de tiempo de búsqueda, no un valor de diseño: se queda en el código con su porqué.
- Deuda: TD-418 (EXACTA, `Geometry/ChannelResolve.cs`, esfuerzo M) trata de medir la generación del mapa; este cambio no la toca ni la cumple, y su archivo parece mal apuntado. Las CARPETA no cumplen disparador.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `fe1ea03e5`. No sustituye a la revisión independiente previa a la integración.
- `StartCellOf` está escrito una sola vez, con el mismo cuerpo y firma; la clase es `internal`, como lo era el método (la 024d la abrirá si mueve `ResolveChannel`).
- `Geometry/ChannelResolve.cs` conserva su nombre de archivo con el resto de `GridResolve` hasta la 024e.
- Veredicto: sin defectos.
