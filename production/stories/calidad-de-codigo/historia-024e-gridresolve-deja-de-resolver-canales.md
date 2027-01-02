# Historia 024e: GridResolve deja de resolver canales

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
**Origen**: tras la 024d queda en `GridResolve` una línea de paso hacia `World/Terrain`.
**Qué hace**: los tres últimos usuarios llaman a `ChannelResolve`, la línea se borra, `PolylineOf` y `ShareOfLength` pasan a `GridResolve.cs` y `Geometry/ChannelResolve.cs` desaparece. `GridResolve` deja de ser parcial. Última parte de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0016 D5 y ADR-0020 D2, con la nota de P8 · **Ensamblado**: Simulation y Presentation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H024e-1: `GridResolve.ResolveChannel` y `Geometry/ChannelResolve.cs` no existen.
- [ ] CA-H024e-2: en `folder-cycles-baseline.txt`, `Geometry → World/Terrain` queda en 1 (`StrokeBand.cs`, 025); ningún cruce nuevo.
- [ ] CA-H024e-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks`, `Preview` y `World` en verde antes y después, sin tocar aserciones (solo `using` y el nombre de la clase, también en `tests/WaterGpu.Harness`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H024e-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción:
- src/Presentation/Tools/PlanStroke.cs
- src/Simulation/HydraulicWorks/BuildDitchHandler.cs
- src/Simulation/HydraulicWorks/Ditches.Saving.cs
- src/Simulation/Geometry/GridResolve.cs
- src/Simulation/Geometry/ChannelResolve.cs (se borra)

## Fuera de alcance
`StrokeBand` (025).

## Dependencias
Depende de: 024d.
Desbloquea: 025 (con 024a).

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, `Geometry -> World/Terrain` de 2 a 1. `Ditches` (322 líneas) no puede crecer.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (commit `9435ad51d`):

- Antes del cambio: la batería de la 024d (`03de8eea2`).
- Después: rápidas de `Geometry`, `HydraulicWorks`, `Preview` y `Architecture` en verde; lentas en Release de `Geometry`, `HydraulicWorks`, `Preview` y `World`: 53 pasan. La batería rápida entera se pasa al final de la cadena (ver 025).
- Build sin avisos y `dotnet format --verify-no-changes` limpio.
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- Además de `using` y nombres: `ArchitectureTests.ConfirmsADitchPlan` declara `World.Terrain.ChannelResolve` (función pura que `Presentation` llama ahora por ese nombre) y `folder-cycles-baseline.txt` baja de 2 a 1.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `9435ad51d`. No sustituye a la revisión independiente previa a la integración.
- `PolylineOf` y `ShareOfLength` se han movido sin cambios; los tres usuarios llaman a la misma función que antes a través de la línea de paso.
- Veredicto: sin defectos.
