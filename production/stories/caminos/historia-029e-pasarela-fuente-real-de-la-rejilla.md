# Historia 029e: Pasarela: fuente real de la rejilla, con tableros y altura libre

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 029a y la 029b)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-029e-fuente-de-la-rejilla
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024c, puntos 2 y 3. Ningún código de producción construye `UnderDeckRule` ni implementa `IRouteCellSource`: hoy `RouteGrid` y `Passability` solo se crean en tests.
**Por qué es de caminos y no una nota en montaje 019**: la fuente lee terreno, red y agua con reglas propias. A la [montaje 019](../montaje/historia-019-caminos-en-la-raiz.md) le queda registrarla y declarar en `AbsentSystems` lo que falte.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), reglas 8 y 9
**Pruebas**: `pruebas.md` (en borrador), CA-36, CA-60, CA-60b, CA-62, CA-62b
**Requisitos**: TR-cam-005, TR-cam-007
**ADR**: [ADR-0014 — Rutas](../../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md) (aprobado), D2, D3 y D4; ADR-0008, ADR-0029 (aprobados)
**Resumen del ADR**: la rejilla se deriva de la rejilla del terreno, la red de caminos, las entidades y las bandas de agua.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; parámetros de `data/`.
- Prohibido: que la cota de suelo de una celda cuente un tablero; contar un tramo sin terminar.
- Límite: leer una celda no recorre la red entera.

## Criterios de aceptación
- [ ] La fuente da como cota de suelo de una celda la del camino terminado o la del terreno, también bajo una pasarela terminada a 6 m; un tramo en obra no la cambia.
- [ ] Los tableros que entrega son los de los tramos de pasarela terminados, por id de tramo y en orden de avance, con la cota del tablero en cada celda; una pasarela en obra no da ninguno.
- [ ] `UnderDeckRule` se construye con esos tableros y `min_clearance_height_m` de `movement.jsonc`: CA-62 (2,00 m se recorre, 1,75 m es pared) pasa sobre terreno, red y datos reales, sin doble de superficie.
- [ ] De punta a punta, sin dobles de caminos: con dos orillas separadas por agua profunda (doble del puerto de agua), confirmar y terminar una pasarela con sus accesos deja las dos orillas en la misma zona de `Passability` y existe una cadena de pasos `CanStep` de una a otra que pasa por los nodos de tablero.
- [ ] Ese mismo mundo sin la pasarela deja las orillas en zonas distintas.
- [ ] Rejilla y zonas reconstruidas desde cero sobre ese mundo son iguales a las actualizadas por `roads.route_grid`.

## Notas de implementación
- Vegetación, entidades con huella o agua sin sistema montado llegan por puerto con neutro.
- La red no guarda hoy la franja de cada tramo (nota de la 010c): las celdas de un camino salen de su trazo y su ancho, con la misma regla que usa el evaluador. Si hace falta ampliar `RoadNetwork`, se para y se consulta.
- Si no cabe en 6 archivos, se parte en suelo (terreno, red, agua) y tableros.

## Fuera de alcance
- El registro en `GameSession` (montaje 019). Cortado (018). El colono andando (rutas y transporte).

## Archivos
- src/Simulation/Roads/RouteCellSource.cs (nuevo)
- src/Simulation/Roads/BuiltDecks.cs (nuevo)
- src/Simulation/Roads/RouteGridFactory.cs (nuevo)
- src/Simulation/Roads/RouteGridProcess.cs
- tests/Simulation.Tests/Roads/FootbridgeCrossingIntegrationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: [029a](historia-029a-pasarela-nodos-de-tablero-en-la-rejilla.md) y [029b](historia-029b-pasarela-tablero-en-zonas.md) (sin hacer). Implementadas: [002](historia-002-datos-de-desplazamiento-uso-y-pasarela.md), [016](historia-016-rejilla-de-rutas.md), [023](historia-023-agua-de-un-sitio.md)
- Desbloquea: 010d; montaje 019 (registro)

## Criterio añadido por la revisión r357 (2026-12-19, m4)
- [ ] CA-H029e-R1: `SiteWaterState.ChangedThisStep` (`SiteWaterState.cs:242-244`, `SiteWaterProcess.cs:347-358`) dice «ascending» pero junta las celdas reabiertas (en orden) y las bloqueadas (en el orden del puerto): `[50, 10]` es posible. Cuando esta historia le dé un consumidor, la lista sale en orden ascendente real, con test.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
