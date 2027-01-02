# Historia 058: La vegetación no conoce los caminos

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1f)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Lógica (refactor puro)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2027-01-01
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: decisión del usuario (2027-01-01, opción B): los caminos van por encima de la terraformación, en Funcionalidad (`docs/20-arquitectura/capas.md`, «Capas lógicas de la simulación»). La vegetación está en Núcleo, por debajo, y para saber qué celdas ocupa un camino usa `IRoadSurfaceReader`, que está en `Roads`.
**Qué hace**: la interfaz pasa, tal cual, a `World/Terrain`, que las dos carpetas ya conocen. `RoadSurfaceCells` la sigue implementando en `Roads`, y la raíz la sigue entregando a la vegetación. No va en `Vegetation` porque crearía un cruce nuevo, de caminos a vegetación, dentro del círculo que se quiere deshacer.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0008 y ADR-0029 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H058-1: ningún archivo de `src/Simulation/Vegetation` usa un tipo de `Roads`; el cruce `Vegetation → Roads` se borra de `folder-cycles-baseline.txt` y no aparece ninguno nuevo.
- [ ] CA-H058-2: `IRoadSurfaceReader` conserva el nombre, los miembros y los comentarios; `World/Terrain` no usa ningún tipo de `Roads`.
- [ ] CA-H058-3: sin cambio de comportamiento: batería rápida y lentas de `Vegetation` y `Roads` en verde antes y después, sin tocar aserciones (solo `using`); SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H058-4: commits solo `refactor(...)`.

## Archivos
Contados sobre el código (2027-01-01), 3 de producción (`src/Simulation/`):
- World/Terrain/IRoadSurfaceReader.cs (nuevo; sale de `Roads/RoadSurfaceCells.cs`)
- Roads/RoadSurfaceCells.cs
- Vegetation/FreeCells.cs

`Session/SessionVegetation.cs` no cambia: ya usa las dos carpetas. De test, solo el `using` de `Vegetation/HerbaceousDayStepTests.cs`, si sobra.

## Fuera de alcance
- `IRoadDecks`: solo lo usan caminos, obras hidráulicas y la raíz, que pueden conocer los caminos.
- `IRoadObstacleReader` y `DeckObstacle`, que la vegetación toma de `Preview`: historia 036 y fila P1 de la épica.
- `Publication → Roads`: historia 031.
- Lo que la vegetación usa de la terraformación (`WorkOrders`, `Stockpiles`): también va hacia arriba, pero es anterior a esta decisión y no depende de ella.

## Dependencias
Depende de: 002 y de integrar `r1355-escalon-visible`, que reclama `src/Simulation/Roads`.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa la ficha y manda donde difiera.
- Líneas base (a confirmar con el test): en `folder-cycles-baseline.txt`, se borra `Vegetation -> Roads`.
- Las esperas a `r1330-escalon` y `r1355` ya no valen.

## Evidencias
**Exigido**: los tests existentes en verde, el hash y la línea base más corta.
**Fallo inicial**: N/A (refactor puro, sin comportamiento nuevo)
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación. (Refactor: sin test nuevo.)
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
