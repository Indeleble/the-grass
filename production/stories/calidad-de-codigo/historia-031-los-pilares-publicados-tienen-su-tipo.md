# Historia 031: Los pilares publicados tienen su propio tipo

> **Épica**: calidad-de-codigo (`production/epics/calidad-de-codigo.md`)
> **Arreglo de**: auditoria-calidad-2027-01-01 (Q-A1: A1h; Q-A10)
> **Estado**: Bloqueada (002)
> **Capa**: Base
> **Tipo**: Lógica (refactor)
> **Estimación**: S
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
**Origen**: `PublishedRoadNetwork` publica `FootbridgePier`, un tipo de `Roads`. La publicación es de la capa de abajo y no debe conocer los caminos.
**Qué hace**: `PublishedPier`, con valores simples, en `Publication`. `RoadNetworkPublisher` convierte al publicar y `CaptureRoadReader` al leer para la vista previa.
**Especificación**: N/A (sin comportamiento nuevo) · **ADR**: ADR-0010 y ADR-0016 D10 (aprobados) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna

## Criterios de aceptación
- [ ] CA-H031-1: el cruce `Publication → Roads` no existe y se borra de `folder-cycles-baseline.txt`.
- [ ] CA-H031-2: un test, escrito antes, comprueba que los pilares leídos de la captura son iguales que los de la red viva, campo a campo.
- [ ] CA-H031-3: `CaptureRoadReader.PiersOf` no reserva memoria en cada llamada: la conversión se hace una vez por publicación.
- [ ] CA-H031-4: sin cambio de comportamiento: batería rápida y lentas de `Roads`, `Preview` y `Publication` en verde antes y después, sin tocar aserciones; SimCli día 1 12:00 con el mismo hash que `main`.
- [ ] CA-H031-5 (Q-A10, de paso y en commit aparte): `MaxTries = 200` de `Preview/DitchMouths.cs:24` lleva un comentario con el motivo: cuántos intentos usa de verdad en los tests y qué pasa al agotarlos. Si resulta ser de diseño, se para y se pregunta.

## Archivos
Contados sobre el código (2027-01-01), 5 de producción (`src/Simulation/`):
- Publication/PublishedPier.cs (nuevo)
- Publication/PublishedRoadNetwork.cs
- Roads/RoadNetworkPublisher.cs
- Preview/CaptureRoadReader.cs
- Preview/DitchMouths.cs (solo el comentario)

Presentation y Game no usan `FootbridgePier` por su nombre; se comprueba al compilar.

## Fuera de alcance
Cambiar lo que se publica de un camino.

## Dependencias
Depende de: 002 y de integrar `r1330-escalon` (reclama `Roads`). En serie con herramientas 052b, que toca `PublishedRoadNetwork` y `RoadNetworkPublisher`.

## Evidencias
**Exigido**: el test de CA-H031-2, los existentes en verde y el hash.
**Fallo inicial** (lo rellena /dev-story, con aserción):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A.)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
