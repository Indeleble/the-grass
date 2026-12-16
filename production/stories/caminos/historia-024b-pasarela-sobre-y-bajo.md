# Historia 024b: Pasarela: pasar sobre y bajo caminos, edificios y acopios

> **Épica**: caminos (`production/epics/caminos.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: sesion/r195-pasarela
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14 (partida de la 024, D110)

## Contexto
**Condición previa: permiso del usuario** (`src/Simulation/Roads/`).
**Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobado), regla 9 (bajo el tablero; sobre caminos, edificios y acopios)
**Pruebas**: `pruebas.md` (en borrador), CA-62c, CA-62f, CA-62h, CA-62j, CA-62k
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
- [x] CA-62f, CA-62h y CA-62j: sobre un camino, ningún pilar cae en su franja (salvo el del extremo que es su acceso) y el vano sobre él no pasa de `separacion_pilares_m`. — `Deck_OverARoad_*`, `PillarOfAnEnd_*`, `SpanOverARoad_*` (que el camino de debajo siga transitable es de la 024c)
- [x] CA-62c y CA-62k: sobre un camino hace falta `altura_libre_min_m`; sobre un edificio o un acopio no es construible; un camino nuevo bajo un tablero necesita esa altura libre y no puede cruzar la celda de un pilar. — `Deck_OverARoad_LeavesItTheClearance`, `Deck_OverABuildingOrAStockpile_IsNotBuildable`, `Road_UnderABuiltDeck_*`

## Notas de implementación
- Revisión de la 017, sugerencia 3: hoy una pasarela que cruza un camino existente se rechaza (`junction_on_crossing`); cruzar sin unirse está en `RoadPlanTopology`.
- Edificios y acopios se leen por `IWorldReaders`; los tests usan lectores de prueba.

## Fuera de alcance
- El paso bajo el tablero (024c). Obras ajenas bajo el tablero (CA-62d, 62e; fuera de la épica).

## Archivos
- src/Simulation/Roads/RoadPlanTopology.cs
- src/Simulation/Roads/FootbridgePiers.cs
- src/Simulation/Roads/FootbridgePlan.cs
- src/Simulation/Roads/RoadPlanEvaluator.cs
- src/Simulation/Preview/IWorldReaders.cs
- tests/Simulation.Tests/Roads/FootbridgeCrossingTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeCrossingTests"`: 15 fallan, 3 pasan (guardas: acceso, edificio al lado, pasarela sobre pasarela).
```
Road_UnderABuiltDeck(...crosses_pier)     Collection: ["junction_on_crossing"]  Not found: "crosses_pier"
Road_UnderABuiltDeck(...deck_clearance)   Collection: ["junction_on_crossing"]  Not found: "deck_clearance"
SpanOverARoad(64000, 4000, False)         Collection: ["junction_on_crossing", "slope_too_steep", "slope_too_steep"]  Not found: "span_over_road"
PillarOfAnEnd_OnARoadThatIsNoAccess       Collection: ["overlap"]  Not found: "pier_on_road"
Deck_OverARoad_TracedTheOtherWay          Expected: Buildable  Actual: NotBuildable
```
**Verde final** (lo rellena /dev-story):

**Verde final** (tras los arreglos de la revisión): `dotnet test TheGrass.sln --filter "Category!=Slow"`: 9436 pasan, 0 fallan; `dotnet test tests/Simulation.Tests --filter "Category=Slow&FullyQualifiedName~Roads"`: 3 pasan; build sin warnings; `dotnet format --verify-no-changes` OK. Sin cambios en `data/`. /soak-test completo: lo pasa la principal.

**Decisiones propias**:
- [PREGUNTA: aplicada la recomendada] «Celda del camino» es la de `RoadPlanSurface.Strip` (centro bajo el ancho o celda que cruza el eje), y la misma cuenta para lo que cubre el tablero sobre edificios y acopios (`FootbridgePlan.cs`).
- [PREGUNTA: aplicada la recomendada] La superficie de un camino existente es el terreno, o la rampa entre sus nodos si es de rasante fija y queda por encima (`ExistingSurfaceOf`).
- [PREGUNTA: aplicada la recomendada] Los pilares de una pasarela ya trazada se recalculan con los caminos de `RoadId` menor que el suyo (no se guardan) (`RoadsBefore`).
- Motivos nuevos: `deck_clearance`, `span_over_road`, `pier_on_road`, `crosses_pier`, `deck_over_building`, `deck_over_stockpile` (sin texto en `data/locale/` todavía).

## Revisión de código
Fecha: 2026-12-16 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: FootbridgePlan, FootbridgePiers, RoadPlanTopology, RoadPlanEvaluator, IWorldReaders
1. Una pasarela que cruzaba un camino por el nodo entre dos de sus tramos se unía a él y se rechazaba — Consecuencia: CA-62c fallaba con un camino de varios tramos — Propuesta: arreglado (commit `fix(caminos-024b)`, con su test antes).
2. Los pilares de una pasarela hecha se recalculaban por id de tramo y partir el camino de debajo los movía — Consecuencia: CA-62k aceptaba un camino por la celda de un pilar — Propuesta: arreglado (mismo commit).
3. Los pilares no se guardan: borrar o desmantelar un camino anterior a la pasarela los mueve — Consecuencia: la validación de abajo y la vista usarían pilares que no son los construidos — Propuesta: deuda (disparador: 018 o 010d, guardar los pilares en el tramo al confirmar).
4. `IWorldReaders.Obstacles` no lo da ningún lector de producción (`RoadStateReaders`), y `RoadFootbridgeRules` tampoco se construye desde `data/` fuera de los tests — Consecuencia: en partida, la regla de edificios y acopios no se aplicaría — Propuesta: deuda (disparador: la historia que conecte la pasarela a la partida).
5. `FootbridgePiers.SpansOver` avanza de 0,1 mm en 0,1 mm por cada celda de un tramo largo sobre camino — Consecuencia: previa lenta si se traza una pasarela larga a lo largo de un camino — Propuesta: medir con SimCli.

## Dependencias
- Depende de: production/stories/caminos/historia-024a-pasarela-tablero-y-pilares.md
- Desbloquea: historias 018 y 010d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
