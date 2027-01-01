# Historia 003: Campo de lo excavado por teselas

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
> **Rama**: `sesion/r1095-campo-excavado` · **Última actualización**: 2026-12-28
> **Capa**: Presentación · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017 (aprobado; nota del 2026-12-28)
> **Spike**: `prototypes/spike-suavizado-terrain3d/INFORME.md`, fila 3 (y `godot/shaders/dug_field.txt`).

## Criterios de aceptación
- [x] A partir de `PublishedEarthworks.Excavations` se calcula por teselas, cada 0,5 m, la distancia con signo al borde dibujado (margen 6 m) y la cota del fondo (manda el fondo más bajo). Líneas y arcos; esquema de teselas del campo de caminos. Test antes. (`DugFieldTests.Update_OfAStraightTrench*`, `_AtTheEndOfTheAxis_*`, `_InTwoPieces_*`, `_OfAnArc_*`, `_TwoNeighbouringTiles_*`, `_TheLowestRules`)
- [x] Qué formas valen en cada casilla lo decide la «Regla para la 003» de la ficha 002, y solo si su suelo está en la cota del fondo. Tests: relleno, forma nueva más estrecha sobre una vieja, cancelada y terminada, cruce. (`_NoLongerAtTheBottom_*`, `_ANarrowerShape*`, `_AtACrossing*`, `_AFinishedOrderStays_*`)
- [x] Sin cambios no recalcula ni reserva; con un cambio, solo las teselas afectadas. (`_WithoutChanges_*`, `_WithoutAffectingAShape_*`, `_AfterANewShape_*`, `_GroundArrivesAfter*`)
- [x] Sin Godot. (`src/Presentation` no referencia Godot; `ArchitectureTests`)

## Archivos (3)
`src/Presentation/View/DugField.cs`, `DugFieldTile.cs`, `DugShape.cs`

## Dependencias
002.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldTests"`, con firmas vacías): 14 de 14 fallan con `System.NotImplementedException : DugFieldSettings { SampleMm = 500, MarginMm = 6000 }`, p. ej. `Update_OfAStraightTrench_GivesTheSignedDistanceToTheDrawnEdgeAndItsBottom`.

**Verde final** (2026-12-28): el mismo comando, 14 de 14; `dotnet build` sin warnings; `dotnet format --verify-no-changes` limpio; `ArchitectureTests` 516 de 516.

**Arreglos de la revisión previa** (2026-12-28):
- S1, fallo inicial: `Take_WithAShapeFarAway_DoesNotBringBackAShapeDugOver`, se esperaba −2000 y daba −6000.
- M1, fallo inicial: `Update_AtARightAngleBend_CutsTheOuterCornerAsTheBandDoes`, se esperaba 0 y daba −1171,6.
- m1: se corrige el resumen de `DugFieldTile`. Su test es de caracterización y pasa de partida, porque el defecto estaba en el comentario.
- Verde final: `DugFieldTests` 18 de 18; rápidas de `TheGrass.sln`: Presentation 3591 de 3591 y Simulation 11289 con 1 omitida.

## Decisiones propias
- La banda de cada forma son las celdas de `StrokeBand.Cells`, las mismas que excava la simulación. El borde dibujado es plano en los dos extremos del eje, como la banda.
- Dentro de la banda, un punto sigue a su celda; en un borde entre celdas vale si vale cualquiera; fuera de la banda (talud, medias casillas en diagonal) sigue a la celda de banda más cercana.
- Dentro de varias formas manda el fondo más bajo; fuera de todas, el borde más cercano.
- Donde nada llega, la distancia es el margen y el fondo es el más alto de la tesela, para que la interpolación no hunda de más. Ese relleno puede diferir entre dos teselas vecinas; no se ve, porque ahí no se dibuja nada.
- En un quiebro, el lado exterior se corta en bisel, como `StrokeBand`; no hay extremo redondo.
- La muestra (0,5 m) y el margen (6 m) llegan como parámetro (`DugFieldSettings`); los pone en `data/` la 005.
- `Update` rehace de una vez todas las teselas afectadas. `[PREGUNTA: aplicada la recomendada, el tope por fotograma se pone al montar, historia 007]` (ADR-0017 D3).
- `ExcavationShape` añadida a la lista de tipos que la vista puede nombrar (`ArchitectureTests`).

## Revisión de código
Pendiente de la revisión independiente, que reparte la principal.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
