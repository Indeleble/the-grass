# Historia 024: Pasarela: geometría del tablero y de los pilares

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Bloqueada (espera a la 016)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/caminos-024-pasarela-geometria
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (pasarela suelta, el tablero no corta el terreno, altura de los pilares, bajo el tablero, sobre caminos, edificios y acopios, posición de los pilares) y F5 (hueco real)
**Pruebas**: `pruebas.md` (en borrador), CA-36c, CA-60, CA-60b, CA-61, CA-61b, CA-61c, CA-62, CA-62b, CA-62c, CA-62f, CA-62g, CA-62h, CA-62i, CA-62j, CA-62k
**Requisitos**: TR-cam-005
**ADR**: ADR-0016 — Geometría compartida (aprobado), D10 (pilares); ADR-0014 — Rutas (aprobado), D4 (nodos de tablero); ADR-0004 (aprobado)
**Resumen del ADR**: pilares y tablero con la geometría compartida, en milímetros enteros; el tablero solo conecta con el suelo en sus extremos.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; desempate por menor índice de celda.
- Prohibido: validar con el agua del momento.
- Límite: proporcional al largo de la pasarela.

## Partición propuesta (2026-12-14, sin aprobar)
La 016 no está implementada (`RouteGrid.cs` no existe). Además, la historia entera pasa de 6 archivos: faltan en su lista `RoadPlanTopology.cs` (cruzar un camino sin unirse), `RoadPlanEvaluator.cs` e `IWorldReaders.cs` (edificios y acopios).

| Parte | Criterios | Archivos | Depende de |
|---|---|---|---|
| 024a, tablero y pilares en el plano | CA-61, 61b, 61c, 62g, 62i, 36c | FootbridgeGeometry, FootbridgePiers, FootbridgePlan, RoadPlanEvaluator | 017 (hecha) |
| 024b, sobre y bajo caminos | CA-62c, 62f, 62h, 62j, 62k | RoadPlanTopology, FootbridgePiers, FootbridgePlan, RoadPlanEvaluator, IWorldReaders | 024a |
| 024c, el paso | CA-60, 60b, 62, 62b | StepPassability, RouteGrid | 024a, 016 |

## Criterios de aceptación
- [ ] CA-61 y CA-61b: el tablero no corta el terreno en todo su largo y su ancho (a 0,00 m sobre la loma, no; a 0,25 m y 0,50 m, sí; sin holgura mínima).
- [ ] CA-61c: `A_pilares` es el hueco real bajo el tablero, no la altura elegida por el largo.
- [ ] CA-62g y CA-62i: pilares a 0, 3, 6 y 9 m con 9,00 m; cinco a 2,2525 m con 9,01 m; centrados en el ancho; un pilar en el borde entre dos celdas ocupa la de menor índice.
- [ ] CA-62f, CA-62h y CA-62j: sobre un camino, ningún pilar cae en su franja (salvo el del extremo que es su acceso) y el vano sobre él no pasa de `separacion_pilares_m`.
- [ ] CA-62c y CA-62k: sobre un camino hace falta `altura_libre_min_m`; sobre un edificio o un acopio no es construible; un camino nuevo bajo un tablero necesita esa altura libre y no puede cruzar la celda de un pilar.
- [ ] CA-62 y CA-62b: bajo el tablero, una celda con 2,00 m libres se recorre y una con 1,75 m es una pared; del lecho al tablero no hay paso.
- [ ] CA-60 y CA-60b: del terreno al primer sitio de una pasarela suelta se pasa a 0,50 m (26,57°) y no a 0,75 m (36,87°); con un acceso terminado, sí.
- [ ] CA-36c: un camino trazado hasta el extremo de una pasarela suelta se une al extremo y toma la cota del tablero en ese nodo.

## Notas de implementación
- La validación del plano de la pasarela (pendiente, alturas, uniones sobre el tablero) es de la 017; aquí, su geometría y lo que cambia en el paso.
- Los criterios de paso (CA-60, 62, 62b) se prueban con la transitabilidad de la 013 y la rejilla de la 016, con un doble del terreno.
- La terraformación del acceso de CA-36c la pide la 010 (puerto de terraformación 014a); aquí solo la unión y la cota.

## Fuera de alcance
- El estado Cortado (018) y el desmantelamiento con obra.
- Obras ajenas bajo el tablero (CA-62d, 62e; fuera de la épica).

## Archivos
- src/Simulation/Roads/FootbridgeGeometry.cs
- src/Simulation/Roads/FootbridgePiers.cs
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/StepPassability.cs
- src/Simulation/Roads/RouteGrid.cs
- tests/Simulation.Tests/Roads/FootbridgeGeometryTests.cs
- tests/Simulation.Tests/Roads/FootbridgePassabilityTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/caminos/historia-013-transitabilidad-del-paso.md; historia-016-rejilla-de-rutas.md; historia-017-pasarela-validacion.md
- Desbloquea: historia 018 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
