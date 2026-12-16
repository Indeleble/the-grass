# Historia 017: Pasarela: validación del plano

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/caminos-017-pasarela-plano
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9
**Pruebas**: `pruebas.md` (en borrador), CA-35, CA-40, CA-40c, CA-40d, CA-40g, CA-40i, CA-52, CA-69, CA-69c, CA-69g, CA-71, CA-75; CA-68 y CA-84 (rangos de `altura_libre_min_m` y `altura_pilar_max_m`) ya los cumple el esquema de la 002
**Requisitos**: TR-cam-005
**ADR**: ADR-0016 (aprobado), D10 (pilares)
**Resumen del ADR**: pilares y tablero con la geometría compartida.
**Versión del ADR**: 2026-12-02
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: validar orografía, no el agua del momento.
- Prohibido: avisos predictivos.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-40: sin largo máximo; altura de pilares 0–8 m; tablero inclinado de 1,91°.
- [x] CA-40g y CA-40i: 15,00° sí y 15,01° no; el límite del jugador ajusta la cota; pilar de 8,01 m no.
- [x] CA-40c y CA-40d: no se une un camino sobre el tablero.
- [x] CA-35 y CA-52: construibles sin avisos.
- [x] CA-69: la pasarela perpendicular de 7 m sobre un cauce de 3 m y la de 15 m sobre una rambla de 11 m son construibles (garantía de cruce).
- [x] CA-69c, CA-69g y CA-71: con agua en un extremo, o con el tablero bajo el agua actual, o con un extremo en cada forma del mapa estático, la consulta da la misma clase, los mismos códigos y el mismo coste que en seco; la profundidad actual es solo un dato del plano.
- [x] CA-75: sobre llano, cauce o zanja, ningún código de motivo habla de cauce, hondonada ni zanja.

## Notas de implementación
- La madera y las horas salen de la historia 009.
- La geometría del tablero y de los pilares (tablero que no corta el terreno, posición de los pilares, altura libre) es de la historia 024.
- Los rangos de CA-68 y CA-84 están en `data/logistics/roads/movement.schema.json` (historia 002, hecha): aquí no se repiten. La 002 no los cita: lo anota el informe para la principal.

## Fuera de alcance
- 018: el estado de la pasarela.

## Archivos
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Roads/RoadPlan.cs
- src/Simulation/Roads/FixedGradeProfile.cs
- src/Simulation/Preview/IWorldReaders.cs
- tests/Simulation.Tests/Roads/FootbridgePlanTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): compilación, `IRoadWaterReader` y `RoadFootbridgeRules` no existen (commit del test).
**Verde final** (lo rellena /dev-story): pruebas rápidas, 7605 de Simulation y 1303 de Presentation; `dotnet format` sin cambios. Soak no pasado (sesión sin soak).

Confirmado por el usuario (D109): la pasarela es un tipo de camino (`RoadFootbridgeRules.TypeId`): la orden, el códec y la red no cambian. Quien componga las reglas tiene que darle a ese tipo la pendiente, el ancho y el radio del camino de tierra.

## Revisión de código
Fecha: 2026-12-14 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: FootbridgePlan, RoadPlanEvaluator, RoadPlan, FixedGradeProfile, IWorldReaders
1. La altura de los pilares se comprueba en todo el largo, no solo donde hay pilar — Consecuencia: un hoyo estrecho entre dos pilares impide una pasarela que la regla 9 admite — Propuesta: deuda (disparador: 024, al fijar las posiciones).
2. `BuildRoadHandler` todavía pediría terraformación y no reservaría madera para un tramo del tipo pasarela, y guardaría el modo en alzado pedido — Consecuencia: si se componen las reglas antes de la 010d, se excava bajo el tablero — Propuesta: deuda (disparador: 010d).
3. Una pasarela que cruza un camino existente se rechaza (`junction_on_crossing`) — Consecuencia: no se puede pasar sobre un camino (CA-62c) — Propuesta: deuda (disparador: 024).

## Dependencias
- Depende de: production/stories/caminos/historia-007-rasante-fija-y-ajustes-de-altura.md; historia-009-trabajo-madera-y-plantas.md
- Desbloquea: historias 018 y 024 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
