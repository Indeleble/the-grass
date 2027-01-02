# Historia 024b: La cadena de caras y quien la recorre van con el terreno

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
**Origen**: `ChannelChain.cs` y `ChannelWalker.cs` están en `Geometry` y usan `FaceIndex`, del terreno.
**Qué hace**: los dos pasan a `World/Terrain`. La resolución (`GridResolve.ResolveChannel`) no se mueve aquí. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0015, ADR-0016 y ADR-0020 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H024b-1: en `folder-cycles-baseline.txt`, `Geometry → World/Terrain` baja de 4 a 2 (`ChannelResolve.cs` y `StrokeBand.cs`); las demás cifras que cambien quedan como las dé el test y solo porque un archivo cambia de carpeta o porque un tipo movido ya se usaba.
- [ ] CA-H024b-2: ningún tipo cambia de nombre ni de firma; solo de carpeta y de `namespace`.
- [ ] CA-H024b-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `HydraulicWorks` y `Preview` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H024b-4: no queda ningún `using` sin uso; commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Simulation/`):
- World/Terrain/ChannelChain.cs (viene de `Geometry/`)
- World/Terrain/ChannelWalker.cs (viene de `Geometry/`; gana `using TheGrass.Simulation.Geometry`)
- HydraulicWorks/IDitchReader.cs (gana `using TheGrass.Simulation.World.Terrain`)
- HydraulicWorks/DitchBed.cs (le sobra `using TheGrass.Simulation.Geometry`)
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
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
