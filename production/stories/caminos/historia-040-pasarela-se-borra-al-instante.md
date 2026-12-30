# Historia 040: Una pasarela puesta se borra al instante

> **Épica**: caminos (`production/epics/caminos.md`); la lanza [pasarelas](../../epics/pasarelas.md) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: sesion/r1090-pasarela-borrar · **Última actualización**: 2026-12-28
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: S-M
> **Origen**: pregunta 3 del plan de la pasarela; el usuario elige A el 2026-12-28.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9: desmantelar es una obra. En el MVP, sin colonos, es instantánea, como la construcción · **ADR**: ADR-0016 D2, ADR-0029 D3 (aprobados)

## Criterios de aceptación
- [x] Con la herramienta de borrar, marcar una pasarela terminada o cortada y confirmar la quita entera en el paso siguiente: tablero y pilares. (`RoadEditMarksTests.AFinishedFootbridge_IsMarked`, `SessionFootbridgeRemovalTests.Delete_AFootbridge_RemovesItAndItsMeshInThatStep`)
- [x] Tras borrarla crece la hierba como en terreno libre, se puede poner un acopio debajo y trazar otra en el mismo sitio. (`SessionFootbridgeRemovalTests.AfterDeleting_*`)
- [x] La malla desaparece de la vista (sale de la red publicada). (`Delete_AFootbridge_RemovesItAndItsMeshInThatStep`; captura pendiente)
- [x] La vista previa de borrar la marca como borrable; el texto, si lo hay, está en inglés y en español. (`RoadEditMarksTests.AFinishedFootbridge_IsMarked`, `AMarkedFootbridgeThatIsFinished_KeepsItsMark`; `tools.edit.not_erasable` corregido en `en` y `es`)
- [x] Guardar, cargar y continuar da el mismo hash. (`ADeletedFootbridge_SavedLoadedAndContinued_GivesTheSameHash`)
- [x] Desmantelar un camino que no es pasarela se comporta como antes. (`EditRoadTests`, `DeleteSegmentsTests`, `RoadEditMarksTests` anteriores, en verde)

## Archivos (10; la ficha preveía hasta 4)
- `src/Simulation/Roads/EditRoadHandlers.cs`: `CanEnd` deja de excluir la pasarela terminada.
- `src/Simulation/Roads/DeleteSegmentsHandler.cs`: llamada a `CanEnd`, que ya no pide las reglas.
- `src/Presentation/Tools/RoadEditMarks.cs`: ya no excluye la pasarela.
- `src/Presentation/Tools/RoadEditController.cs`, `src/Game/Valley/ValleyTools.cs`: una línea cada uno, quitar el parámetro que quedaba sin uso (con él, el build falla).
- `data/locale/en/tools.po`, `data/locale/es/tools.po`: el motivo de rechazo ya no nombra la pasarela.

Añadidos por la revisión (M1: la marca quedaba bajo el tablero), admitidos por encima del tope:
- `src/Presentation/Tools/RoadEditSight.cs`: cada pieza de una pasarela lleva las alturas de su tablero y sabe a qué altura va cada punto.
- `src/Presentation/Tools/RoadShapePieces.cs`: separa lo que va en el suelo de cada tablero.
- `src/Game/Tools/RoadEditMarksDrawing.cs`: marca, resaltado, selección, cola y textos siguen esa altura.

[PREGUNTA: aplicada la recomendada — son 10 archivos, sobre el tope de 6; 4 son mecánicos (parámetro muerto y textos) y 3 son el arreglo de la revisión; no se parte la historia]

## Dependencias
038 integrada. Comparte `EditRoadHandlers.cs` con la 035.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.

## Evidencias
**Fallo inicial** (tests nuevos, con el código sin cambiar):
```
dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~SessionFootbridgeRemovalTests|FullyQualifiedName~EditRoadTests"
  EditRoadTests.DeletingOrDismantling_AFinishedFootbridge_DismantlesIt (4 casos): Assert.True() Failure, Expected: True, Actual: False
  SessionFootbridgeRemovalTests (Delete_…, AfterDeleting_…, ADeletedFootbridge_…): Assert.Equal() Failure, Expected: ReasonCode { Id = 0 }, Actual: ReasonCode { Id = 2 }
dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~RoadEdit"
  RoadEditMarksTests.AFinishedFootbridge_IsMarked (Built, Cut): Expected: None, Actual: NotErasable
  RoadEditMarksTests.AMarkedFootbridgeThatIsFinished_KeepsItsMark: Expected: 0, Actual: 1
```

**Verde final** (2026-12-28, commit `8433c9f2e`):
- `dotnet build TheGrass.sln` sin warnings; `dotnet format --verify-no-changes` sin cambios.
- Rápidas (Debug): Simulation 11.244 y 1 omitida; Presentation 3.544.
- Lentas (Release): Roads 30, Session 37, SimCli 30.
- Después, `c3269215d` solo quita `using` sin uso de dos archivos de test: sus clases, 66 en verde.
- SimCli semilla 1, 1 día, con río: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambios. El soak lo pasa la principal.

**Arreglos de la revisión** (`previa-r1090-pasarela-borrar.md`), con su fallo inicial:
```
dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~RoadShape|FullyQualifiedName~RoadEditSight"   (14 fallos, 22 en verde)
  RoadShapeSurfaceTests.ADiscOverANodeOfADeck_IsLevelAtItsHeight: Expected: 5, Actual: 3
  RoadEditSightTests.WhatIsHighlightedSelectedMarkedOrQueuedOfAFootbridge_…: Expected: DeckRamp { StartM = 2, EndM = 3 }, Actual: null
```
- M1 y la deuda del resaltado y la selección: arregladas (`RoadShapeSurfaceTests`, `RoadEditSightTests`; el dibujo en sí se ve en la captura).
- m1: `ADeletedFootbridgeWithPathsAtItsNode_…` (cobertura de un comportamiento ya correcto, en verde desde que se escribe).
- m2: quitados los parámetros que no distinguían nada.
- m3: esta ficha y la cita de la 010d; la fila de `edicion-de-caminos.md` la cambia la principal.
- Verde final (2026-12-28): `dotnet build` sin warnings; rápidas: Presentation 3.559, Simulation 11.245 y 1 omitida. Sin cambios en `src/Simulation` desde las lentas y el hash de arriba: no se repiten.

**Captura**: NO VERIFICADA, pendiente. Qué mirar: en el valle, poner una pasarela, marcarla con la herramienta de borrar con la cámara alta y también inclinada (las rayas van sobre el tablero, siguiendo su rampa), confirmar y comprobar que desaparecen tablero y pilares. El resaltado y la selección, igual sobre el tablero.

**Cambios en tests anteriores**: `DeleteSegmentsTests` pierde los casos `Footbridge` y `FootbridgeBeingReplaced` (ya se pueden borrar); los tests de Edit que usaban una pasarela terminada como «no borrable» usan ahora un tramo en desmontaje; `DeleteSegment_OfAFinishedFootbridge_IsRejectedAndNothingChanges` se sustituye por `DeletingOrDismantling_AFinishedFootbridge_DismantlesIt`.

**Deuda** (`comprobar-deuda.ps1`): TD-465 (misma `EditRoadHandlers.cs`) sigue en caminos 035, que la recoge; las filas muertas de la pasarela borrada son el mismo caso.

**Desviación de la especificación**: las reglas 9 y 11 piden desmantelar la pasarela como obra y recuperar su madera. En el MVP se borra al instante y nada consume materiales (usuario, 2026-12-28). Con ella quedan sin cumplir, hasta que las obras tengan duración, el paso «Construido → Desmantelando» de `interfaz/herramientas-de-trazado/especificacion.md` (línea 432) y su CA-48q; la obra pendiente está en la fila de pasarelas de `production/epics/edicion-de-caminos.md`.

## Revisión de código
Autorrevisión del diff en el commit `8433c9f2e`: sin hallazgos. Revisión independiente `r1092` (sobre `a3ae77241`): CON DEFECTOS (M1, m1-m3 y una deuda), arreglados arriba; falta el repaso del revisor.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores sin recopilar; soak de 10 dias no repetido desde caminos 041
