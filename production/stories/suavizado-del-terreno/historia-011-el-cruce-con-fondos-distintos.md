# Historia 011: En un cruce con fondos distintos, las dos zanjas se ven enteras

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Implementada · **Rama**: `sesion/r1099-cruce` · **Última actualización**: 2026-12-29
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados)
> **Origen**: `production/informes/revisiones/previa-r1097-tallado.md`, «Para una historia». **Antes de la 007.**

## Criterios de aceptación
- [x] Una forma vale también donde el suelo está por debajo de su fondo, si allí vale otra forma más honda y la casilla no se ha rellenado desde que quedó a su cota. Test antes. (`DugFieldCrossingTests`)
- [x] La publicación da las casillas rellenadas por cada encargo (tramos `Fill` terminados, también de cierre). No cambian el guardado ni el hash. (`Publish_GivesTheCellsTheirOrderHasFilled`, `Publish_GivesTheCellsAClosingFillHasFilled`; hash sin cambio)
- [x] Tests: cruce con fondos distintos en los dos órdenes y en un mismo encargo; rellenar y volver a cavar más estrecho (también más hondo); cancelar a medias y terminar más estrecho. (`DugFieldCrossingTests`)

## Archivos (7; la historia preveía 4)
`PublishedEarthworks`, `WorkOrders.Excavations`, `WorkOrders`, `WorkOrders.Saving` (una línea: la columna cambia de nombre), `DugField`, `DugHistory` (nuevo: el historial por casilla, para no engordar `DugField`), `EarthworksPublisher` (solo un comentario atrasado).

`[PREGUNTA: aplicada la recomendada]` Pasa de 6 archivos por el comentario de `EarthworksPublisher`; se ha preferido no dejarlo atrasado.

## Decisiones propias
- «Desde que quedó a su cota»: un encargo no posterior al de la forma cortó esa casilla con una forma de ese fondo o más honda, y ningún encargo desde aquel la ha rellenado. Cubre la honda cavada antes (la menos honda nunca cava las casillas comunes) (`DugHistory`).
- Cualquier tramo de relleno terminado anula, aunque no devuelva la casilla hasta arriba.
- `PublishedExcavation.Filled` es una propiedad y no un cuarto parámetro; `DugRevision` sube también al terminar un relleno.

## Pendiente
- **La escena de prueba sigue igual (`bottoms`, `bottoms-reversed`), por otra causa.** `DugFieldTile.Offer` (003) une dos formas por «dentro / borde más cercano», no por la que deja el suelo más bajo: fuera del borde de la honda y dentro de la menos honda queda un escalón. Alrededor de los dos cruces, 28 y 24 muestras demasiado altas (0,76 y 0,69 m); con la unión por altura mínima (prueba temporal), 0 y 0. La regla de la 011 no cambia ese campo (mismo hash con y sin ella). Capturas: `production/informes/evidencias/suavizado-011/`.
- `[PREGUNTA: aplicada la recomendada]` No se arregla aquí: hay que llevar la pendiente y el pie del talud a `DugFieldSettings` (`DugFieldTile`, `TerrainBuildSource`), fuera del alcance y del límite de archivos. Se propone una **historia 012, antes de la 007**.
- Para la 012: `DugTrialShapes` todavía da su relleno como casillas cortadas y no en `Filled` (hoy se dibuja igual).

## Dependencias
003.

## Evidencias
### Fallo inicial
`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~DugFieldCrossingTests" -m:1` (3 de 7 fallan):
```
Update_WithTheDeeperTrenchDugLast_KeepsTheShallowOneWholeAcross: The shallow trench is missing at x = 28000, z = 18 500.
Update_WithTheDeeperTrenchDugFirst_KeepsTheShallowOneWholeAcross: The shallow trench is missing at x = 28000, z = 18 500.
Update_WithBothInOneOrder_KeepsTheShallowOneWholeAcross: The shallow trench is missing at x = 28000, z = 18 500.
```
Los otros 4 (A, B y el relleno sobre el cruce) ya pasan: fijan lo que la regla nueva no puede romper.

La aserción de esa primera tanda era errónea (con zanjas paralelas a los ejes el defecto no se da: fallaba por la muestra del borde). Corregida con la honda en diagonal y repetida sin la regla nueva:
```
Update_WithTheDeeperTrenchDugLast / DugFirst / WithBothInOneOrder: Assert.Empty() Failure:
["(29500, 18500): distance 121,32034, bottom 80000", "(24500, 19500): distance 121,32034, bottom 80000", ...]
```
`dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~ExcavationPublicationTests" -m:1` (2 de 17 fallan):
```
Publish_GivesTheCellsAClosingFillHasFilled: Assert.Equal() Failure: Expected: [CellIndex { Value = 1 }] Actual: []
Publish_GivesTheCellsTheirOrderHasFilled: el encargo que solo rellena no se publicaba (una sola entrada).
```

### Verde final
- `dotnet build TheGrass.sln`: 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- Rápidas: Presentation 3610, Simulation 11324 (1 omitida), 0 fallos.
- Lentas de `World` y publicación en Release: 3, 0 fallos.
- SimCli semilla 1, 1 día, con río: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambios. El soak lo pasa la principal.

## Revisión de código
Pendiente de la revisión independiente (toca `src/Simulation`).

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
