# Historia 024d: La resolución de un trazo a caras va con el terreno

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Lista (024c)
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar (encadenada con la 024e)
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-02

## Contexto
**Origen**: `GridResolve.ResolveChannel` lee las caras del terreno desde `Geometry`.
**Qué hace**: su cuerpo, con sus auxiliares (`ShareLength`, `Faulty`, `IsInsideMap`, `LengthOf`), pasa a `World/Terrain.ChannelResolve`. `GridResolve.ResolveChannel` queda como una sola línea que lo llama, hasta la 024e, y los usuarios de `Preview` ya llaman a la clase nueva. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D5 y ADR-0020 D2, con la nota de P8 · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H024d-1: la resolución está escrita una sola vez, en `ChannelResolve`, con la misma firma; `GridResolve.ResolveChannel` solo la llama.
- [ ] CA-H024d-2: `Preview` no llama a `GridResolve.ResolveChannel`; ningún cruce nuevo entre carpetas.
- [ ] CA-H024d-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H024d-4: commits solo `refactor(...)`.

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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
