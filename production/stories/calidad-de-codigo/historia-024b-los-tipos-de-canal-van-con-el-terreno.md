# Historia 024b: La cadena de caras y quien la recorre van con el terreno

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
**Origen**: `ChannelChain.cs` y `ChannelWalker.cs` están en `Geometry` y usan `FaceIndex`, del terreno.
**Qué hace**: los dos pasan a `World/Terrain`. La resolución (`GridResolve.ResolveChannel`) no se mueve aquí. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0015, ADR-0016 y ADR-0020 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H024b-1: en `folder-cycles-baseline.txt`, `Geometry → World/Terrain` baja de 4 a 2 (`ChannelResolve.cs` y `StrokeBand.cs`); las demás cifras que cambien quedan como las dé el test y solo porque un archivo cambia de carpeta o porque un tipo movido ya se usaba.
- [x] CA-H024b-2: ningún tipo cambia de nombre ni de firma; solo de carpeta y de `namespace`.
- [x] CA-H024b-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [x] CA-H024b-4: no queda ningún `using` sin uso; commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Simulation/`):
- World/Terrain/ChannelChain.cs (viene de `Geometry/`)
- World/Terrain/ChannelWalker.cs (viene de `Geometry/`; gana `using TheGrass.Simulation.Geometry`)
- HydraulicWorks/IDitchReader.cs (gana `using TheGrass.Simulation.World.Terrain`)
- HydraulicWorks/DitchBed.cs (no cambia: sigue usando `Exact`, de `Geometry`)
- HydraulicWorks/DitchFaceUse.cs (le sobra `using TheGrass.Simulation.Geometry`)

Los demás usuarios ya tienen el `using` de `World.Terrain`.

## Fuera de alcance
`ChannelResolve.cs` (024c a 024e), `NetworkChunkIndex` (024a) y `StrokeBand` (025).

## Dependencias
Depende de: 002 (Hecha). En serie con acequias 020 si cambia la resolución de canales.
Desbloquea: 024c.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, `Geometry -> World/Terrain` de 4 a 2; `HydraulicWorks -> Geometry` de 9 a 7; `HydraulicWorks -> World/Terrain` de 8 a 9; `World/Terrain -> Geometry` de 3 a 4.
- Pruebas lentas: las carpetas que cita la ficha para `HydraulicWorks`, `Preview` o `Commands` no existen o se llaman de otro modo (`Guardado`, sin lentas; `Publicacion`); se pasan las de esos nombres reales que toque el cambio.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (commit `36e68725e`; 4 archivos de producción, no 5):

- `dotnet test tests/Simulation.Tests -m:1`, rápidas de `Geometry`, `HydraulicWorks`, `Preview` y `Architecture`: 2096 pasan, 0 fallan.
- Lentas de `Geometry`, `HydraulicWorks` y `Preview` en Release: 44 pasan, 0 fallan. `World/Terrain` no tiene lentas. El «antes» es la batería de `production/informes/baterias/2027-01-02-bateria-b.md`.
- `dotnet format --verify-no-changes`: limpio. `using` sin uso en archivos de la rama: 0.
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- Líneas base: `Geometry -> World/Terrain` de 4 a 2, `HydraulicWorks -> Geometry` de 9 a 8 (la revisión de criterios preveía 7, pero `DitchBed` usa `Exact`), `HydraulicWorks -> World/Terrain` de 8 a 9, `World/Terrain -> Geometry` de 3 a 4.
- `[PREGUNTA: aplicada la recomendada]` Guarda de arquitectura: `ChannelChain`, `ResolvedFace`, `ChannelFault`, `FaceUse` e `IFaceReader` pasaban a la vista por el permiso de todo `Geometry`; en `World.Terrain` se nombran uno a uno en `ConfirmsADitchPlan` (`ArchitectureTests.cs`). La vista no lee ningún tipo nuevo. Es el único cambio de test que no es un `using`.
- Deuda: ninguna EXACTA; las CARPETA no cumplen disparador con este cambio.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `36e68725e`. No sustituye a la revisión independiente previa a la integración.
- `git mv` de dos archivos; solo cambian `namespace` y `using`. Ningún tipo cambia de nombre, firma ni cuerpo.
- La ampliación de `ConfirmsADitchPlan` no abre nada que la vista no leyera ya; el revisor debe confirmarlo, igual que el aviso de línea base de `comprobar-tests-aflojados.ps1` (cifras que acompañan a los archivos movidos).
- Veredicto: sin defectos.
