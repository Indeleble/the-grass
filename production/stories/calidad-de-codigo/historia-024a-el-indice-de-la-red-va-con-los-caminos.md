# Historia 024a: El índice por trozo de la red va con los caminos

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
**Origen**: `Geometry` es la carpeta de más abajo, pero `NetworkChunkIndex` usa `Indexing`, y con ello cierra un círculo.
**Qué hace**: `NetworkChunkIndex` pasa a `Roads`, su único usuario. Partida de la 024.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0015 y ADR-0016 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [x] CA-H024a-1: los cruces `Geometry → Indexing` e `Indexing → Geometry` se borran de `folder-cycles-baseline.txt`; la cifra de `Roads → Geometry` queda como la dé el test (el archivo solo cambia de carpeta).
- [x] CA-H024a-2: el tipo no cambia de nombre ni de firma; solo de carpeta y de `namespace`.
- [x] CA-H024a-3: sin cambio de comportamiento: batería rápida y lentas de `Geometry` y `Roads` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [x] CA-H024a-4: commits solo `refactor(...)`, con `git mv`.

## Archivos
Contados sobre el código (2027-01-02), 1 de producción (`src/Simulation/`):
- Roads/NetworkChunkIndex.cs (viene de `Geometry/`; gana `using TheGrass.Simulation.Geometry`)

`Roads/RoadNetwork.cs`, su único usuario, ya está en `Roads` y sigue usando `Geometry`: no cambia.

## Fuera de alcance
Los tipos de canal (024b) y `StrokeBand` (025).

## Dependencias
Depende de: 002 (Hecha).
Desbloquea: 025 (con 024e).

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, `Geometry -> Indexing 1` pasa a `Roads -> Indexing 1`; `Roads -> Geometry` de 56 a 57.
- CA-1 precisado: `Indexing -> Geometry` se queda hasta la 025, porque `NearestSearch.cs` usa `Mm2`. El usuario acepta hacer la 024a ya (2027-01-02).

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (commit `013a1cf4c`):

- `dotnet test tests/Simulation.Tests -m:1`, rápidas de `Geometry`, `Roads` y `Architecture`: 3626 pasan, 1 omitido (ya lo estaba), 0 fallan.
- Lentas de `Geometry` y `Roads` en Release: 311 pasan, 0 fallan. El «antes» es la batería completa en verde de `production/informes/baterias/2027-01-02-bateria-b.md`; no se repitió en esta sesión.
- `dotnet format --verify-no-changes`: limpio.
- SimCli `--seed 1 --days 1` en Release, 8 hilos: día 1 12:00 `535b9d6f9013378b`, el de `main`.
- Líneas base: sale `Geometry -> Indexing 1`, entra `Roads -> Indexing 1`, `Roads -> Geometry` de 56 a 57; `Indexing -> Geometry` sigue (ver «Revisión de criterios»). En tests, solo un `using`.
- Deuda: TD-165 a TD-168 (EXACTA, `NetworkChunkIndex.cs`) tienen el disparador cumplido (la red de caminos y su evaluador ya existen). No se pagan aquí: cambian comportamiento o piden medida, y esta historia es un refactor puro. Queda para la principal pasarlas a historia.

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [x] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Revisión de código
Autorrevisión de la sesión (2027-01-02) sobre `013a1cf4c`. No sustituye a la revisión independiente previa a la integración.
- `git mv` con dos líneas cambiadas (`namespace` y `using`); nombre y firmas iguales.
- El único usuario de producción, `RoadNetwork`, ya estaba en `Roads`. Sin `using` nuevo que sobre.
- Veredicto: sin defectos.
