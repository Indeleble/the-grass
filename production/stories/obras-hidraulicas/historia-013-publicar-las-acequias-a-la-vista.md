# Historia 013: Publicar las acequias a la vista (trazo, tipo y ancho)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: En curso (la 006, 007 y 008 integradas el 2026-12-29)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1124-publicar-acequias
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-23 (r685: creada)

## Contexto
**Origen**: ADR-0020 D2, «Vista»: la malla de la zanja sigue el **trazo publicado** (ADR-0017); el agua está en las celdas de la cadena. Cualquiera de las opciones del prototipo de aspecto (`prototypes/aspecto-acequia/README.md`) necesita el trazo y su ancho; si el prototipo elige B2 o C y pide además el nivel por cara o el orden de la cadena, se añade aquí antes de `Lista` (fila AA2 de su Destino).
**Especificación**: `agua/obras-hidraulicas` (aprobada), «Requisitos visuales y sonoros» (la obra se lee en el mundo, sin etiquetas).
**Pruebas**: CA-41 (la parte de datos: lo que la vista recibe sigue la curva).
**Requisitos**: TR-ohid-001.
**ADR**: ADR-0017 (aprobado), publicación a la vista; ADR-0020 (aprobado), D2; ADR-0029 (aprobado), raíz.
**Ensamblados**: Simulation y Presentation · **APIs de Godot**: ninguna

### Qué hay hoy (leído en el código, `cda6f72d`)
- `RoadNetworkPublisher` se crea en `SessionRoads.cs:44` y se registra en `GameSession.cs:127`; la vista lo consume con `RoadFieldTracker` (`src/Presentation/View/RoadFieldTracker.cs`), que dice qué trozos hay que rehacer.

## Criterios de aceptación
- [ ] `DitchPublisher` publica, en cada paso con cambios, las acequias nuevas o quitadas: id, trazo canónico (o su polilínea en mm, la misma de `GridResolve`), ancho del tipo en mm. La lista de celdas de su cadena en orden **no se exige** (solo la usaría la opción B2 del prototipo; se añade en una fila aparte o en la 017 si el veredicto la pide). Fuera del hash. Test antes (aserción que falla: tras construir una acequia, la publicación del paso no la trae).
- [ ] Publica además, en orden, las caras de la cadena de cada acequia con la cota de su solera (sin la solera no se puede tallar el fondo, 017c). Test antes.
- [ ] `DitchMirror` (Presentation) mantiene la copia de la vista y dice qué trozos de vista toca cada acequia nueva o quitada, como `RoadFieldTracker`.
- [ ] Al cargar, la primera publicación trae todas las acequias.
- [ ] La publicación no reserva memoria por paso sin cambios.

## Archivos
Producción: 4 (≤ 5).
- src/Simulation/HydraulicWorks/DitchPublisher.cs (nuevo)
- src/Simulation/Session/SessionDitches.cs (modifica: lo crea la 006)
- src/Simulation/Session/GameSession.cs (lo registra; ver la reclamación de r323 en la 006)
- src/Presentation/View/DitchMirror.cs (nuevo)
Tests: `tests/Simulation.Tests/HydraulicWorks/` y `tests/Presentation.Tests/View/`.

## Fuera de alcance
- Dibujar (017).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los cuatro.

## Qué cambia en el hash, la huella y el soak
Nada (la publicación está fuera del hash).

## Dependencias
- Depende de: 006; el veredicto del prototipo de aspecto (por si cambia lo publicado).
- Desbloquea: 017.
- En serie con: 006 (comparten `SessionDitches.cs` y `GameSession.cs`).

## Evidencias
**Tipo**: Lógica · **Exigido**: tests en verde; el test antes que la implementación.
**Fallo inicial** (con firmas vacías: el publicador sin registrar y la copia devolviendo nada):

```
dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~SessionDitchPublication"
  Build_InAGame_IsInThePublicationOfTheStepWithItsTypeWidthAndTrace: No publication brings the ditches.
  (igual: ACurvedDitch, TheFaces, AStepThatDoesNotTouch, ASecondDitch, ALoadedGame)
  PublishingWithoutChanges_AllocatesNothing: Expected: 20  Actual: 0
  Con error: 7, Superado: 0
dotnet test tests/Presentation.Tests -m:1 --filter "FullyQualifiedName~DitchMirror"
  ANewDitch_MarksTheChunksItRunsThroughAndIsKept: Expected: [0, 1]  Actual: []
  Con error: 7, Superado: 0
```
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: fuera del hash.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 017.)
- [ ] /revisar-codigo aprobado.
