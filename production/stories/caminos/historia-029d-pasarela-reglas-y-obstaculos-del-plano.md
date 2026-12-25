# Historia 029d: Pasarela: reglas desde `data/` y obstáculos reales en el plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Partida (2026-12-25) en [029d-1](historia-029d-1-pasarela-el-tipo-de-camino-en-datos.md) (datos) y [029d-2](historia-029d-2-pasarela-obstaculos-del-plano.md) (obstáculos); no se ejecuta. Componer las reglas desde `data/` pasa a [montaje 031a](../montaje/historia-031a-las-reglas-de-la-pasarela-en-la-raiz.md)
> **Capa**: Funcionalidad
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/caminos-029d-reglas-y-obstaculos
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-16

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Origen**: revisión de la 024b, punto 4. Ningún código de producción construye `RoadFootbridgeRules` ni implementa `IRoadObstacleReader` (`RoadStateReaders.Obstacles` queda en `null`): en partida no habría pasarelas ni se aplicaría la regla de edificios y acopios.
**Por qué es de caminos y no una nota en montaje 019**: faltan piezas con comportamiento propio y sus tests. A la [montaje 019](../montaje/historia-019-caminos-en-la-raiz.md) le queda solo registrarlas en `GameSession`.
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-61, CA-62c, CA-62g, CA-62j
**Requisitos**: TR-cam-005, TR-trazado-010
**ADR**: ADR-0016 — Geometría compartida (aprobado), D7, D8 y D10; ADR-0007 — Datos (aprobado); ADR-0029 — Raíz de composición (aprobado)
**Resumen del ADR**: el evaluador es puro y lee el mundo por `IWorldReaders`; los parámetros salen de `data/` validados al cargar.
**Versión del ADR**: la vigente al empezar
**Ensamblado**: Simulation (y `Content` si la tabla tipada se compone allí)
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: valores de `data/logistics/roads/`; IDs de texto resueltos a enteros al cargar.
- Prohibido: que la vista previa escriba en el estado.
- Límite: la consulta de un obstáculo, proporcional a las celdas preguntadas.

## Criterios de aceptación
- [ ] Desde la carpeta `data/` real se compone un `RoadFootbridgeRules` con el tipo de camino de la pasarela, `max_pier_height_m`, `max_pier_spacing_m`, `min_clearance_height_m` y las tasas de trabajo y madera de `footbridge`; cambiar uno de esos valores en una copia de los datos cambia el campo correspondiente (un caso por campo).
- [ ] `RoadStateReaders` da un `IRoadObstacleReader` que responde `Stockpile` en la celda de un acopio existente de terraformación y nada en una celda libre.
- [ ] CA-62c con esos lectores y esas reglas, sin dobles de reglas ni de obstáculos: una pasarela sobre un acopio a 2,00 m y a 6,00 m no es construible (`deck_over_stockpile`); la misma pasarela sin el acopio, sí.
- [ ] CA-62c, edificios: mientras no exista el sistema de edificios, la fuente de edificios es un neutro con nombre (`Absent…`) y el lector compone ambas fuentes; con un doble de edificios, `deck_over_building`.
- [ ] La vista previa con esos lectores no cambia el hash de la red ni el de los acopios.

## Notas de implementación
- `RoadStateReaders` recibe las fuentes por constructor. Si la composición exige tocar `src/Simulation/Session/`, se para: eso es de montaje 019.
- Comprobar primero qué parte de `movement.jsonc` está ya tipada (caminos 002) y reutilizarla.

## Fuera de alcance
- La rejilla de rutas y `UnderDeckRule` (029e). El registro en `GameSession` (montaje 019). La madera al confirmar (010d). El sistema de edificios.

## Archivos
- src/Simulation/Roads/RoadStateReaders.cs
- src/Simulation/Roads/RoadObstacles.cs (nuevo)
- src/Simulation/Roads/FootbridgeRulesFactory.cs (nuevo; o su equivalente en `src/Content/`)
- tests/Simulation.Tests/Roads/FootbridgeWiringTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde; /soak-test cuando haya línea base.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: ninguna sin hacer. Implementadas: [002](historia-002-datos-de-desplazamiento-uso-y-pasarela.md), [024b](historia-024b-pasarela-sobre-y-bajo.md)
- Desbloquea: 010d; montaje 019 (registro)

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
