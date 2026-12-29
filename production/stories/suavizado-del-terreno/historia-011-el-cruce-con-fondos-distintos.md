# Historia 011: En un cruce con fondos distintos, las dos zanjas se ven enteras

> **Épica**: suavizado-del-terreno (`production/epics/suavizado-del-terreno.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: `sesion/r1099-cruce` · **Última actualización**: 2026-12-29
> **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Especificación**: `mundo/terraformacion` (aprobada), «Forma de lo excavado» · **ADR**: ADR-0017, ADR-0010 (aprobados)
> **Origen**: `production/informes/revisiones/previa-r1097-tallado.md`, «Para una historia». **Antes de la 007.**

## Criterios de aceptación
- [ ] Una forma vale también donde el suelo está por debajo de su fondo, si allí vale otra forma más honda y la casilla no se ha rellenado desde que quedó a su cota. Test antes.
- [ ] La publicación da las casillas rellenadas por cada encargo (tramos `Fill` terminados, también de cierre). No cambian el guardado ni el hash.
- [ ] Tests: cruce con fondos distintos en los dos órdenes y en un mismo encargo; rellenar y volver a cavar más estrecho (también más hondo); cancelar a medias y terminar más estrecho.

## Archivos (4)
`PublishedEarthworks`, `WorkOrders.Excavations`, `WorkOrders`, `DugField`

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

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
