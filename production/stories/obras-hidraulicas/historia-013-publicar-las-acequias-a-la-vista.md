# Historia 013: Publicar las acequias a la vista (trazo, tipo y ancho)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), fila OH2 («Vista»)
> **Estado**: Hecha (2026-12-30)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: S
> **Rama**: sesion/r1124-publicar-acequias
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-29 (r1124: implementada)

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
- [x] `DitchPublisher` publica, en cada paso con cambios, las acequias nuevas o quitadas: id, trazo canónico (o su polilínea en mm, la misma de `GridResolve`), ancho del tipo en mm. La lista de celdas de su cadena en orden **no se exige** (solo la usaría la opción B2 del prototipo; se añade en una fila aparte o en la 017 si el veredicto la pide). Fuera del hash. Test antes (aserción que falla: tras construir una acequia, la publicación del paso no la trae). → `SessionDitchPublicationTests`: `Build_InAGame_…`, `ACurvedDitch_…`, `AStepThatDoesNotTouch…`, `ASecondDitch_…`. Las quitadas las detecta la copia (`ARemovedDitch_…`); aún no hay orden que quite una.
- [x] Publica además, en orden, las caras de la cadena de cada acequia con la cota de su solera (sin la solera no se puede tallar el fondo, 017c). Test antes. → `TheFaces_ArePublished…`
- [x] Publica también las celdas que une la cadena, en orden desde el inicio del trazo (n + 1 `CellIndex`; la cara *k* está entre la *k* y la *k* + 1): las pide la 017g. Test antes. → `TheCells_ArePublishedInTheOrderOfTheChain`
- [x] `DitchMirror` (Presentation) mantiene la copia de la vista y dice qué trozos de vista toca cada acequia nueva o quitada, como `RoadFieldTracker`. → `DitchMirrorTests`
- [x] Al cargar, la primera publicación trae todas las acequias. → `ALoadedGame_IsDeliveredWithEveryDitch`
- [x] La publicación no reserva memoria por paso sin cambios. → `PublishingWithoutChanges_AllocatesNothing` (y `Apply_…` en la copia)

## Archivos
Producción: 6 (uno más de lo previsto; dentro del máximo de `CLAUDE.md`: `ArchitectureTests` exige que lo que lee Presentation viva en `Publication`).
- src/Simulation/HydraulicWorks/DitchPublisher.cs (nuevo)
- src/Simulation/Publication/PublishedDitches.cs (nuevo)
- src/Simulation/Geometry/ChannelResolve.cs (`PolylineOf` pasa a `internal`; `StartCellOf`)
- src/Simulation/Session/SessionDitches.cs
- src/Simulation/Session/GameSession.cs
- src/Presentation/View/DitchMirror.cs (nuevo)
Tests: `tests/Simulation.Tests/HydraulicWorks/` y `tests/Presentation.Tests/View/`.

## Fuera de alcance
- Dibujar (017).

## Deuda
- `comprobar-deuda.ps1 -Rama` (2026-12-29): EXACTAS TD-418 (medir la generación, M; ajena), TD-437 y TD-445 (bloqueadas por decisión del usuario). Ningún disparador cumplido.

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
**Verde final** (2026-12-29, código de `93a89633f`): `SessionDitchPublicationTests` 7 de 7 y `DitchMirrorTests` 7 de 7. Rápidas de `TheGrass.sln`: 3709 + 11584 pasan, 0 fallan, 1 omitido; build sin warnings; formato sin cambios. Lentas en Release (`Session`, `SimCli`, `Geometry`, `Publicacion`): 114 pasan, 0 fallan. SimCli `--seed 1 --days 1` con río: 12:00 `53c88b320adbd892` (referencia), 24:00 `0c6d60f624eafa2c`, sin violaciones. Después solo se quitó un `using` sin uso: `SessionDitchPublicationTests` y `ArchitectureTests`, 68 de 68.

**Arreglos de la revisión (2026-12-29)**
Fallo inicial de M1 (`d0a5f060b`, con las celdas publicadas vacías):

```
TheCells_ArePublishedInTheOrderOfTheChain(trace: "13000,25000 11000,25000", cells: "6,12 5,12")
  Assert.Equal() Failure: Collections differ
  Expected: [GridCell { X = 6, Z = 12 }, GridCell { X = 5, Z = 12 }]  Actual: []
  Con error: 8, Superado: 9
```
m1: el código ya era correcto, así que los dos tests del ancho pasan desde el principio. Comprobados con mutaciones: con el ancho fijo en 50 cm fallan los dos (500 en vez de 1 000 y de 600); con el ancho sacado del tipo falla `ADitchDugWiderThanItsType_…`.
Verde final (código de `a5a7d98db`): `SessionDitchPublicationTests` 17 de 17. Rápidas de `TheGrass.sln`: 3709 + 11594 pasan, 0 fallan, 1 omitido; formato sin cambios. Lentas en Release (`Session`, `SimCli`, `Geometry`, `Publicacion`): 114 pasan, 0 fallan. SimCli `--seed 1 --days 1` con río: mismos hashes (12:00 `53c88b320adbd892`, 24:00 `0c6d60f624eafa2c`), sin violaciones.

## Revisión de código
Revisión independiente (`previa-r1124-publicar-acequias.md`, sesión r1127, sobre `4c8491c18`): CON DEFECTOS, M1 (medio) y m1 (menor). Los dos arreglados en la rama (`d0a5f060b`, `a5a7d98db`); Repaso del revisor: APROBADA, 0 hallazgos (2026-12-29).

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` Se publica el conjunto entero de acequias, compartido y rehecho solo cuando cambian los ids (como los caminos); quién es nueva o quitada lo dice la copia. No hace falta un contador de revisión en `Ditches`.
- `[PREGUNTA: aplicada la recomendada]` Se publica la polilínea de `GridResolve`, no el `Stroke`: la vista no vuelve a muestrear arcos.
- `[PREGUNTA: aplicada la recomendada]` El ancho es el de los canales excavados, no el que hoy dé `data/` a su tipo (ADR-0012 D12).
- Se publican las celdas y no el `FaceIndex` de cada cara: Presentation no puede nombrarlo y nada de la vista lo usa. La celda de inicio sale del trazo con la misma regla que `ChannelWalker` (un punto sobre una línea es de la celda por la que sale), porque con una sola cara la cadena no dice el sentido.
- La solera se publica como cota absoluta (cota de la cara menos lo excavado), en unidades de `Elevation`.
- `DitchMirror` usa `RoadFieldTracker` por dentro: mismo criterio de alcance, medio ancho más el margen que se le pase (lo pondrá la 017b).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A: fuera del hash.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Con la 017.)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: lo visible, dado por bueno sin verlo (los defectos saldran al jugar); decisiones menores de las sesiones sin recopilar; soak de 10 dias no repetido desde obras 010 y caminos 041; 034 cierra con fallos conocidos, que pasan a 036, 037 y 050
