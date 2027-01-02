# Historia 024: La geometría no conoce los canales ni los índices

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1e)
> **Estado**: Partida (2027-01-02) en [024a](historia-024a-el-indice-de-la-red-va-con-los-caminos.md), [024b](historia-024b-los-tipos-de-canal-van-con-el-terreno.md), [024c](historia-024c-la-celda-de-arranque-sale-de-gridresolve.md), [024d](historia-024d-la-resolucion-de-canales-va-con-el-terreno.md) y [024e](historia-024e-gridresolve-deja-de-resolver-canales.md); no se ejecuta. `ChannelResolve.cs` es parte de `GridResolve` y moverlo eran más de 5 archivos
> **Capa**: Base
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `Geometry` es la carpeta de más abajo, pero `ChannelChain`, `ChannelResolve` y `ChannelWalker` usan el terreno y `NetworkChunkIndex` usa `Indexing`.
**Qué hace**: los tres primeros pasan a `World/Terrain`. `NetworkChunkIndex` pasa a `Roads`, su único usuario.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0015, ADR-0016 y ADR-0020 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H024-1: el cruce `Geometry → Indexing` no existe y se borra de `folder-cycles-baseline.txt`; en `Geometry → World.Terrain` solo queda `StrokeBand.cs` (025).
- [ ] CA-H024-2: ningún tipo cambia de nombre ni de firma; solo de carpeta y de `namespace`.
- [ ] CA-H024-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry`, `Roads` y `HydraulicWorks` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H024-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- World/Terrain/ChannelChain.cs (viene de `Geometry/`)
- World/Terrain/ChannelResolve.cs (viene de `Geometry/`)
- World/Terrain/ChannelWalker.cs (viene de `Geometry/`)
- Roads/NetworkChunkIndex.cs (viene de `Geometry/`)
- Roads/RoadNetwork.cs (solo si le sobra un `using`)

Quien usa los canales ya tiene el `using` de `World.Terrain`.

## Fuera de alcance
`StrokeBand` (025).

## Dependencias
Depende de: 002 y de integrar `r1330-escalon` (reclama `Roads`). En serie con acequias 020 si cambia la resolución de canales.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
