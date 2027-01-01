# Historia 161: Se apunta al muro donde se ve, y el rótulo no queda tapado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Arreglo de**: prueba en el juego de 157-2 y caminos 042c (2027-01-01)
> **Estado**: Implementada
> **Capa**: Presentación
> **Tipo**: UI
> **Estimación**: M
> **Rama**: sesion/r1331-muro-rotulo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
Borrar apuntando al centro de un muro dice «Aquí no hay nada que borrar»; solo lo marca en su borde inferior (`production/informes/evidencias/herramientas-de-trazado-157-2/`). El rótulo de un motivo queda cortado por el panel (`evidencias/caminos-042c/`). Con la orden de demoler en pausa, no se puede volver a marcar ese muro y no se dice nada.

## Criterios de aceptación
- [x] Apuntar a cualquier parte visible del muro lo marca para borrar, con la cámara inclinada. Test antes. (`RoadEditWallAimTests.Delete_OnTheFaceOfAWall_MarksIt`, `…BesideTheFaceOfAWall_MarksNothing`, `…WithNoGroundBehind_MarksIt`, `…ThatHidesARoad_MarksTheWall`.)
- El rótulo cortado por el panel pasa a las historias 162 y 162-2: con ellas la rama pasaría de 6 archivos de producción.
- [x] Lo resaltado es lo que Supr marca (revisión previa, hallazgos 1, 2 y 4). Test antes. (`RoadEditInputTests.Hover_WithNothingSelected_HighlightsWhatDeleteMarks`; `RoadEditWallAimTests.Hover_OnAWallThatHidesARoad_HighlightsNoRoad`, `Delete_OnADeckOverAWall_MarksTheFootbridgeHighlighted`, `…ThatADeckDoesNotHide_MarksTheWall`, `…BehindGrazedGround_MarksNothing`, `…AgainstTheSky_ReachesAsFarAsTheCameraSees`.)
- [x] «En cola» se quita al dejar de apuntar a ese muro o al caer (hallazgo 3). Test antes. (`RoadEditWallAimTests.Queued_*`.)
- [x] Apuntar a un muro con la demolición ya en cola dice que está en cola, en los dos idiomas. Test antes. (`Delete_OnAWallAlreadyInTheQueue_SaysItIsQueued`; texto `tools.mark.queued`, ya en `en` y `es`.)
- [ ] Captura en el juego revisada por el usuario. **Pendiente**: pulsar Supr sobre el centro de un muro con la cámara inclinada, y otra vez con la orden en pausa («En cola»); pasar el cursor por un camino sin nada seleccionado (se resalta solo el tramo) y por una pasarela que cruza un muro.

## Archivos
6 de producción: `src/Presentation/Tools/WallDemolitionController.cs`, `src/Presentation/Tools/RoadEditInput.cs`, `src/Presentation/Tools/RoadEditReason.cs`, `src/Game/Tools/CursorGround.cs`, `src/Game/Tools/RoadEditNode.cs`, `src/Game/Valley/ValleyTools.cs`.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Con la tecla de borrar, un muro visible bajo el cursor gana al camino que tapa; lo seleccionado con clic gana a los dos. El clic no cambia: puede elegir el camino tapado, que queda seleccionado a la vista.
- **Sin nada seleccionado, se resalta lo que Supr marcaría**: el tramo bajo el cursor, no el camino entero ni el nodo (indicación de la principal, 2027-01-01). Cambia CA-H140-2 y CA-H141b-1: el resaltado ya no anuncia que un clic elegirá el camino o el nodo, y la regla 15 de la especificación aprobada resuelve lo que hay bajo el cursor en ese orden. [PREGUNTA: ¿se ajusta la regla 15?]
- [PREGUNTA: aplicada la recomendada] Con algo seleccionado, el relleno señala lo que Supr marca, y el contorno al pasar el cursor sigue anunciando el clic siguiente (regla 15).
- El tablero de una pasarela tapa con su cara superior; su canto y sus pilares no se cuentan.
- [PREGUNTA: aplicada la recomendada] «En cola» reutiliza el texto de la marca (`tools.mark.queued`), sin texto nuevo.
- Un tramo guardado sin línea no tiene cara: se sigue apuntando por el suelo.

## Revisión de código
Pendiente.

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~RoadEditWall" -m:1` → 5 fallan, 13 pasan.
- `Delete_OnTheFaceOfAWall_MarksIt` (66,8 y 68,42), `…WithNoGroundBehind_MarksIt`, `Delete_OnAWallThatHidesARoad_MarksTheWall`: `Assert.Equal() Failure: Collections differ — Expected: [WallId { Value = 5 }] Actual: []`.
- `Delete_OnAWallAlreadyInTheQueue_SaysItIsQueued`: `Expected: "tools.mark.queued" Actual: "tools.edit.nothing_there"`.

- Arreglos de la revisión previa: `--filter "FullyQualifiedName~RoadEdit"` → 16 fallan, 167 pasan. Por ejemplo, `Delete_OnADeckOverAWall_…`: `Assert.Equal() Failure: Collections differ — Expected: [1] Actual: []`; `Hover_OnAWallThatHidesARoad_HighlightsNoRoad`: `Expected: RoadSelection { Kind = None, Id = 0 } Actual: RoadSelection { Kind = Road, Id = 1 }`; `Queued_*`: `Expected: null Actual: "tools.mark.queued"`.

**Verde final**: `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 4194 pasan, Simulation 12441 pasan (1 omitido), 0 fallan (tras los arreglos). Lentas de `Tools` en Release: 5 de 5.
- La tanda entera de `Presentation.Tests` (con lentas) dio 2 fallos de tiempo, ajenos: `DitchAxisFieldTimeTests` y `DitchFieldTimeTests` (medianas de 7,9 y 7,4 ms sobre 2 ms, en Debug).
- Deuda: TD-513 (CARPETA), disparador no cumplido (no se toca el guardado).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
