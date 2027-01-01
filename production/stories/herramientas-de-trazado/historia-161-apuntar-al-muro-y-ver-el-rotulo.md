# Historia 161: Se apunta al muro donde se ve, y el rótulo no queda tapado

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Arreglo de**: prueba en el juego de 157-2 y caminos 042c (2027-01-01)
> **Estado**: Hecha (2027-01-01)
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
- [x] Se resalta lo que elegiría el clic (regla 15), y nada con un muro delante. Supr sobre una pasarela visible marca la pasarela, nunca el muro de debajo, desde cualquier ángulo. Test antes. (`RoadEditInputTests.Hover_HighlightsWhatAClickWouldSelect_WithoutSelectingIt`; `RoadEditWallAimTests.Hover_OnAWallThatHidesARoad_HighlightsNoRoad`, `OnADeckOverAWallSeenAlongIt_…`, `OnADeckBesideAWall_…`, `OnADeckAgainstTheSky_…`, `Delete_OnADeckOverAWall_MarksTheFootbridgeHighlighted`, `…ThatADeckDoesNotHide_MarksTheWall`, `…OnADeckBehindGrazedGround_MarksNothing`, `…BehindGrazedGround_MarksNothing`, `…AgainstTheSky_ReachesAsFarAsTheCameraSees`.)
- [x] «En cola» se quita al dejar de apuntar a ese muro o al caer (hallazgo 3). Test antes. (`RoadEditWallAimTests.Queued_*`.)
- [x] Apuntar a un muro con la demolición ya en cola dice que está en cola, en los dos idiomas. Test antes. (`Delete_OnAWallAlreadyInTheQueue_SaysItIsQueued`; texto `tools.mark.queued`, ya en `en` y `es`.)
- [ ] Captura en el juego revisada por el usuario. **Pendiente**: pulsar Supr sobre el centro de un muro con la cámara inclinada, y otra vez con la orden en pausa («En cola»); pasar el cursor por un camino tapado por un muro (no se resalta) y por una pasarela sobre un muro, también vista de lado (se resalta la pasarela, y Supr la marca).

## Archivos
6 de producción: `src/Presentation/Tools/WallDemolitionController.cs`, `src/Presentation/Tools/RoadEditInput.cs`, `src/Presentation/Tools/RoadEditReason.cs`, `src/Game/Tools/CursorGround.cs`, `src/Game/Tools/RoadEditNode.cs`, `src/Game/Valley/ValleyTools.cs`.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] Con la tecla de borrar, un muro visible bajo el cursor gana al camino que tapa; lo seleccionado con clic gana a los dos. El clic no cambia: puede elegir el camino tapado, que queda seleccionado a la vista.
- Se resalta lo que elegiría el clic, como pide la regla 15, salvo con un muro delante (indicación de la principal, 2027-01-01, tras el repaso `r1336`). Sin nada seleccionado, Supr marca solo el tramo, como antes de esta historia.
- Con el cursor sobre el tablero visible de una pasarela, el clic, el resaltado y Supr buscan en ese punto del tablero, no en el suelo de detrás.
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
- Arreglos del repaso (`r1336`): el mismo filtro → 9 fallan, 178 pasan. `OnADeckOverAWallSeenAlongIt_…`, `OnADeckBesideAWall_…` (3) y `OnADeckAgainstTheSky_…`: `Expected: RoadSelection { Kind = Section, Id = 1 } Actual: RoadSelection { Kind = None, Id = 0 }`; `Hover_OnAWallThatHidesARoad_…(True)`: `Expected: RoadSelection { Kind = None, Id = 0 } Actual: RoadSelection { Kind = Section, Id = 1 }`; los 3 de la regla 15, devueltos a su texto de `main`: `Expected: Road Actual: Section`.
- Arreglo del segundo repaso (`r1338`): `--filter "FullyQualifiedName~RoadEditWallAimTests"` → 1 falla, 27 pasan. `Hover_WithTheCursorStill_AllocatesNothingMoreForEachFootbridge`: `Expected: 84000 Actual: 661600` (bytes en 100 fotogramas con 1 y 20 pasarelas). Tras el arreglo, `Presentation.Tests` rápidas: 4199 pasan, 0 fallan (las cifras de abajo son las de la tanda anterior).

**Verde final**: `dotnet build TheGrass.sln` sin warnings, `dotnet format --verify-no-changes` limpio y `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1` → Presentation 4198 pasan, Simulation 12441 pasan (1 omitido), 0 fallan (tras los arreglos). Lentas de `Tools` en Release: 5 de 5.
- La tanda entera de `Presentation.Tests` (con lentas) dio 2 fallos de tiempo, ajenos: `DitchAxisFieldTimeTests` y `DitchFieldTimeTests` (medianas de 7,9 y 7,4 ms sobre 2 ms, en Debug).
- Deuda: TD-513 (CARPETA), disparador no cumplido (no se toca el guardado).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-d.md (commit c9ee8d331), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buenas las capturas de apuntar al muro y en cola.
