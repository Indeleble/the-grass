# Historia 024a: Pasarela: tablero y pilares en el plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-024a-tablero-y-pilares
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14 (partida de la 024, D110)

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (pasarela suelta, el tablero no corta el terreno, altura y posición de los pilares) y F5 (hueco real)
**Pruebas**: `pruebas.md` (en borrador), CA-36c, CA-61, CA-61b, CA-61c, CA-62g, CA-62i
**Requisitos**: TR-cam-005
**ADR**: ADR-0016 — Geometría compartida (aprobado), D10 (pilares); ADR-0004 (aprobado)
**Resumen del ADR**: pilares y tablero con la geometría compartida, en milímetros enteros.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cotas en 0,1 mm; desempate por menor índice de celda.
- Prohibido: validar con el agua del momento.
- Límite: proporcional al largo de la pasarela.

## Criterios de aceptación
- [x] CA-61 y CA-61b: el tablero no corta el terreno en todo su largo y su ancho (a 0,00 m sobre la loma, no; a 0,25 m y 0,50 m, sí; sin holgura mínima).
- [x] CA-61c: `A_pilares` es el hueco real bajo el tablero, no la altura elegida por el largo.
- [x] CA-62g y CA-62i: pilares a 0, 3, 6 y 9 m con 9,00 m; cinco a 2,2525 m con 9,01 m; centrados en el ancho; un pilar en el borde entre dos celdas ocupa la de menor índice.
- [x] CA-36c: un camino trazado hasta el extremo de una pasarela suelta se une al extremo y toma la cota del tablero en ese nodo.

## Notas de implementación
- La validación del plano (pendiente, alturas, uniones sobre el tablero) es de la 017; aquí, su geometría.
- Revisión de la 017, sugerencia 1: la altura de los pilares se comprueba hoy en todo el largo; al fijar las posiciones, solo donde hay pilar.
- La terraformación del acceso de CA-36c la pide la 010 (puerto de terraformación 014a); aquí solo la unión y la cota.

## Fuera de alcance
- Sobre y bajo caminos, edificios y acopios (024b); el paso (024c); el estado Cortado (018) y el desmantelamiento con obra.

## Archivos
- src/Simulation/Roads/FootbridgeGeometry.cs
- src/Simulation/Roads/FootbridgePiers.cs
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/TerrainFollowingProfile.cs (refactor: dos auxiliares del terreno pasan a públicos)
- tests/Simulation.Tests/Roads/FootbridgeGeometryTests.cs
- tests/Simulation.Tests/Roads/FootbridgePlanTests.cs (parámetro nuevo de las reglas)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): compilación (`FootbridgePier`, `PiersOf` y `MaxPierSpacingMm` no existen); con la API puesta y sin la regla, fallan las pruebas del tablero que corta el terreno y la del hoyo entre dos pilares. CA-61c y CA-36c ya los cumplía la 017.
**Verde final** (lo rellena /dev-story): pruebas rápidas, 7696 de Simulation y 1303 de Presentation; lentas de `Roads`, 3; `dotnet format` sin cambios. Soak no pasado (sesión sin soak).

Quien componga las reglas tiene que dar a `RoadFootbridgeRules.MaxPierSpacingMm` el valor de `max_pier_spacing_m` (`movement.jsonc`). La vista toma los pilares de `RoadPlanEvaluator.PiersOf`. El motivo nuevo `deck_cuts_terrain` (mm que sobresale el terreno) todavía no tiene texto para el jugador.

[PREGUNTA: aplicada la recomendada] La altura de un pilar se mide hasta el terreno del punto donde está (interpolado, como lo dibuja la vista), no hasta la cota del centro de su celda.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: FootbridgeGeometry, FootbridgePiers, FootbridgePlan, RoadPlanEvaluator, TerrainFollowingProfile y sus tests
1. En una pasarela en diagonal o curva, el corte del terreno se comprueba en puntos separados como mucho un cuarto de la separación de nodos, no de forma exacta — Consecuencia: un corte de muy pocos milímetros en un borde podría pasar — Propuesta: deuda (disparador: un caso visto en la vista).
2. `FootbridgePier.DistanceTenthMm` publica una distancia en 0,1 mm, y ADR-0016 pide geometría pública en milímetros — Consecuencia: quien la lea debe saber la unidad — Propuesta: se mantiene, porque CA-62g pide 2,2525 m.

La sugerencia 1 de la revisión de la 017 (altura comprobada en todo el largo) queda arreglada.

## Dependencias
- Depende de: production/stories/caminos/historia-013-transitabilidad-del-paso.md; historia-017-pasarela-validacion.md (implementadas)
- Desbloquea: historias 024b, 024c, 018 y 010d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
