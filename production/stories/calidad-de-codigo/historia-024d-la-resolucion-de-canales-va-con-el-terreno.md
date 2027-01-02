# Historia 024d: La resolución de un trazo a caras va con el terreno

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Implementada
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: sesion/r1402-calidad-024de025
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `GridResolve.ResolveChannel` lee las caras del terreno desde `Geometry`.
**Qué hace**: su cuerpo, con sus auxiliares (`ShareLength`, `Faulty`, `IsInsideMap`, `LengthOf`), pasa a `World/Terrain.ChannelResolve`. `GridResolve.ResolveChannel` queda como una sola línea que lo llama, hasta la 024e, y los usuarios de `Preview` ya llaman a la clase nueva. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D5 y ADR-0020 D2, con la nota de P8 · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H024d-1: la resolución está escrita una sola vez, en `ChannelResolve`, con la misma firma; `GridResolve.ResolveChannel` solo la llama.
- [x] CA-H024d-2: `Preview` no llama a `GridResolve.ResolveChannel`; ningún cruce nuevo entre carpetas.
- [x] CA-H024d-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [x] CA-H024d-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-02), 4 de producción (`src/Simulation/`):
- World/Terrain/ChannelResolve.cs
- Geometry/ChannelResolve.cs
- Preview/DitchHoles.cs
- Preview/DitchMouths.cs

`ShareOfLength` sigue en `GridResolve` (lo usa también `Walls.cs`).

## Fuera de alcance
Los demás usuarios y borrar la línea de paso (024e).

## Dependencias
Depende de: 024c.
Desbloquea: 024e.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base: no cambian.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde y el hash.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (commit `03de8eea2`):

- Antes del cambio: `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: `Simulation.Tests` 12881 pasan, 1 omitido, 0 fallan; lentas en Release de `Geometry`, `HydraulicWorks`, `Preview`, `World` y `Roads`: 314 pasan.
- Después: rápidas de `Geometry`, `HydraulicWorks`, `Preview` y `Architecture`: 2070 pasan; lentas en Release de `Geometry`, `HydraulicWorks` y `Preview`: 44 pasan; ningún fallo. Sin aserciones tocadas.
- Build sin avisos y `dotnet format --verify-no-changes` limpio.
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- `ChannelResolve` pasa de `internal` a `public` porque la 024e la llama desde `Presentation`; `StartCellOf` sigue `internal`.
- Dependencia 024c: estaba `Implementada`, no `Hecha`; se sigue por la cadena.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `03de8eea2`. No sustituye a la revisión independiente previa a la integración.
- El cuerpo y los auxiliares se han movido sin cambios; `GridResolve.ResolveChannel` solo llama. `Preview` ya no la usa.
- Veredicto: sin defectos.
