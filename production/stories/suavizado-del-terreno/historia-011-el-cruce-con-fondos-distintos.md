# Historia 011: En un cruce con fondos distintos, las dos zanjas se ven enteras

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: Hecha (2026-12-30)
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

## Arreglos de la previa (`previa-r1099-cruce.md`)
- **M1:** en suelo más hondo la forma vale si su propio encargo cavó esa casilla o si ya vale por su fondo en una de las ocho de alrededor. Al cambiar el relieve de un trozo se juzgan también las casillas pegadas a él (`DugHistory`, `DugField`).
- **M2:** `DugHistory` ya no hace un índice por casilla: busca entre las formas cercanas solo donde el suelo está por debajo del fondo. Release, 512×512, 200 encargos, mediana de 60: 1,56 ms y 35 KB (antes 9,45 ms y 12,5 MB; `main`, 1,22 ms y 34 KB). Con 100 zanjas cruzadas con otras 100, 3,83 ms y 38 KB. También toca `DugShape` (octavo archivo).
- **M3 y m1:** historia 012, en esta misma rama.

## Pendiente
- **m2, sin hacer: 9 capturas sobrantes** en `production/informes/evidencias/suavizado-011/` (todas menos `bottoms` y `bottoms-reversed`). El borrado se denegó; **lo decide el usuario**.
- Soak: lo pasa la principal.

## Dependencias
003.

## Evidencias
**Fallo inicial**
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

**Verde final**
- `dotnet build TheGrass.sln`: 0 avisos; `dotnet format --verify-no-changes` sin cambios.
- Rápidas: Presentation 3610, Simulation 11324 (1 omitida), 0 fallos.
- Lentas de `World` y publicación en Release: 3, 0 fallos.
- SimCli semilla 1, 1 día, con río: día 1 12:00 `b51f042d117a7f13` y 24:00 `6afe0a3b8f8d1725`, sin cambios. El soak lo pasa la principal.

**Arreglos de la previa** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~Dug" -m:1`), fallo inicial:
```
Update_WithTheShallowOneOnlyConfirmed_LeavesTheDeeperOneAsItWas: Assert.Empty() Failure: Collection was not empty
Update_WithTheShallowOneCancelledBeforeTheCrossing_LeavesTheDeeperOneAsItWas: Assert.Empty() Failure: Collection was not empty
Take_WithManyOrdersDug_AllocatesFarLessThanTheirCells: Assert.InRange() Failure
```
Verde final: ver la ficha 012 (misma tanda). `src/Simulation` no cambia en esta ronda: no se repite el hash.

## Revisión de código
Revisión independiente `previa-r1099-cruce.md` (2026-12-29): CON DEFECTOS. M1, M2, M3 y m1 cerrados en el repaso; m2 espera al usuario. R1 y R2, del repaso, arreglados (ver la ficha 012); falta que el revisor los mire.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.

## Notas de cierre
**Cerrada**: 2026-12-30 (cierre en lote) · **Evidencias**: 2026-12-30-bateria-b.md (commit 8a007e784), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2026-12-30: capturas dadas por buenas sin verlas (los defectos saldran al jugar); decisiones menores sin recopilar
