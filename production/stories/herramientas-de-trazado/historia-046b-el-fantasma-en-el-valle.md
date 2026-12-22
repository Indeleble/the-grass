# Historia 046b: El camino fantasma en el valle

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: En curso (decisión del usuario del 2026-12-22: sale ya con el exceso de coste anotado; lo arregla la 076)
> **Rama**: sesion/r587-046b
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-22

## Contexto
**Origen**: partición de la 046 (recuento del 2026-12-21: 7 archivos). La lógica está en la 046a (integrada). Especificación `interfaz/herramientas-de-trazado`, regla 11 «Camino fantasma» y Requisitos visuales; ADR-0016 D6/D8 y ADR-0017 D9 (aprobados).

## Criterios de aceptación
Los de la sección «Partición» de la ficha 046, con sus mismos números:
- [ ] CA-H046b-1: `RoadToolNode` entrega el punto resuelto al modelo cada fotograma; fuera de `Roads`/`Draw` llama `Follow(null, red)`, con test.
- [ ] CA-H046b-2: `PlanDrawing` dibuja `Ghost.Pieces` mientras hay fantasma, con borde más tenue; las piezas `ChangesExisting` como «existente que cambia» (ADR-0017 D9); `GhostFailure` se avisa una vez.
- [ ] CA-H046b-3: la malla del fantasma se mide en el valle (≤ 1 ms por fotograma); se anotan los números.
- [ ] CA-H046b-4 (captura, la revisa el usuario): con un camino construido, el cursor cruzándolo, acabando en él y pasando cerca de un nodo; semilla anotada.
- [ ] CA-H046b-5: el anuncio lee la rama sobre el trazo ajustado del fantasma (`RoadPlanAssembler`, `AxisBranch.StopsOf`) y la rama nueva con la primitiva real hasta el cursor; test con el quiebro redondeado y la rama a ±0,5° de `union_angulo_min_grados` (cierra P3 de la previa r570).

## Archivos
Producción: 4 (5 si «existente que cambia» va como clase en `PlanMarkClass.cs`): `src/Presentation/Tools/RoadMagnetCursor.cs`, `src/Presentation/Tools/MagnetAnnouncement.cs`, `src/Game/Tools/RoadToolNode.cs`, `src/Game/Tools/PlanDrawing.cs`.

## Dependencias
- Depende de: 046a y 045 (integradas); de la 076 salvo que el usuario acepte el exceso de coste.

## Evidencias
**Fallo inicial** (firmas sin comportamiento: `Resolved` nunca se asigna, el cursor no llama a `Follow`, `Of` ignora el plano con el clic, `ChangingPieces` y `PlanMeshPairCache` lanzan `NotImplementedException`):
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ChangingPiecesTests|FullyQualifiedName~RoadMagnetCursorTests|FullyQualifiedName~MagnetAnnouncementTests" -m:1`
```
Con error Split_TakesApartThePiecesThatChangeABuiltRoadWithNoClass — System.NotImplementedException
Con error Split_APieceThatChangesABuiltRoadWithAClass_StaysWithTheOthers — System.NotImplementedException
Con error Split_WithNothingThatChanges_GivesTheSameSet — System.NotImplementedException
Con error MeshPair_HasTheTrianglesOfEachSet_AndItsBorder — System.NotImplementedException
Con error Frame_NothingInReach_StillGivesTheResolvedPoint — Assert.IsType() Failure: Value is null
Con error Frame_WithAStrokeInProgress_TheGhostGoesToTheResolvedPoint — Assert.Equal() Failure: Expected [<50. 50>, <80. 80>]; Actual null
Con error Frame_NothingMoved_WithTheGhost_CutsNothingAndReservesNoMemory — Assert.Equal() Failure: Expected 1, Actual 0
Con error Frame_OnTheLineNextToARoundedBend_AnnouncesWithThePlanOfTheGhost — Assert.Equal() Failure: Expected PlanSpan, Actual null
Con error OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine(29,5, CannotJoin) — Expected CannotJoin, Actual TJunction
Con error OnTheLineOfAStrokeOfThePlanNextToARoundedBend_TheAngleIsToTheFittedLine(-30,5, TJunction) — Expected TJunction, Actual CannotJoin
Con error: 10, Superado: 65 (los de antes; OnTheLine…(30,5) y (-29,5) dan lo mismo con el trazo dibujado; Frame_OutOfDrawing_LeavesNoGhost es guarda y pasa con el esbozo)
```
El arco ajustado por el quiebro dibujado sale del pie girado hacia el sur: en el lado sur la rama se lee más estrecha y en el norte más ancha de lo que lee el evaluador (P3 de la previa r570).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
