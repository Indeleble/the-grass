# Revisión previa: r1171-apoyo (caminos 042b, el extremo de la pasarela se apoya en la rampa)

Sesión r1174-revisar-apoyo, independiente y de solo lectura, 2026-12-30. Diff `main...sesion/r1171-apoyo`, commit `6713d771e` (último con código, `693ad672a`).

Veredicto: APROBADA
Hallazgos abiertos: 0
Deuda solucionable pendiente: 0

Tras el repaso de `b21a4d4ba`..`ffb5fbdde` (al final). La primera pasada dio defectos: serios 1 · medios 1 · menores 1. Con el tablero a nivel, o bajando menos de unos 13°, el apoyo funciona. Los dos primeros hallazgos salen con el tablero bajando.

## Las dos lecturas aplicadas
- **CA-3, talud más allá de una celda: la lectura es correcta, pero el código no la cumple.** El talud natural del relleno es inevitable sin muro, y en `main` ya existía. Pero con más de unos 13° lo que hay más allá de una celda no es talud: es relleno puesto a la cota del tablero (hallazgo 1).
- **CA-2, terreno que asoma junto al otro extremo: sí es un defecto, y se arregla en esta rama** (hallazgo 2). No es un límite de la rejilla: basta con rellenar menos la última celda bajo el tablero.

## Hallazgos

### 1. Serio: con el tablero a más de unos 13°, la tierra llena todo el hueco bajo la pasarela
`src/Simulation/Roads/RoadTerraformingRequest.cs:450` (`UnderTheDecks`) y `:470` (`OverTheDecks`).

- **Causa:** la celda que sobresale entra en la franja a la cota del tablero, y una celda de la franja tiene talud propio. Ese talud baja 0,47 m hasta la celda siguiente, y el tablero a 15° baja 0,54 m: vuelve a sobresalir y se repite hasta el otro extremo.
- **Medido** (extremo entre dos celdas, tablero de 12 m, terreno llano, cotas en m sobre él):

| Distancia al extremo | 1 m | 3 m | 5 m | 7 m | 9 m | 11 m |
|---|---|---|---|---|---|---|
| Tierra con caída de 2,7 m (12,7°) | 2,48 | 2,01 | 1,08 | 0,14 | 0 | 0 |
| Tierra con caída de 2,8 m (13,1°) | 2,57 | 2,10 | 1,63 | 1,17 | 0,70 | 0,23 |
| Tablero con caída de 2,8 m | 2,57 | 2,10 | 1,63 | 1,17 | 0,70 | 0,23 |

- **Tapa el cauce:** con un cauce de 4 m de ancho y 0,3 m de hondo bajo un tablero de 12 m que cae 2,9 m, el fondo pasa de −0,3 m a 1,21 y 0,73 m. La pasarela queda como un dique.
- **Contradice** CA-H042b-3, la regla 9 aprobada («hasta una celda desde el extremo») y la propia ficha («No añade tierra al talud, solo la recorta»).
- **No lo ve ningún test:** `Ground_UnderTheDeckIsLaidOnlyNextToTheNode` solo prueba el tablero a nivel.
- **Arreglo recomendado:** quitar el bucle y bajar las celdas de apoyo lo justo para que el primer tramo de su talud quepa bajo el tablero. A 15° son unos 7 cm, y unos 10 en diagonal (calculado). CA-1 pasa de sus 5 cm solo en ese caso, y la ficha ya dice que manda CA-2.
- **Alternativa:** conservar el recorte, pero fijando las celdas siguientes a su talud original.
- **Test antes:** tablero de 12 m a 14-15°, en las tres posiciones del nodo. Más allá de una celda, el terreno no pasa del talud que baja desde el apoyo. Otro con un cauce bajo el tablero que quede sin tocar fuera de ese talud.

### 2. Medio: la tierra pasa hasta 13 cm por encima del tablero en su otro extremo
`src/Simulation/Roads/AccessRamp.cs:32` (`HeightBeside`), usado en `:58` y en `RoadTerraformingRequest.cs:481`.

- **Causa:** la última celda bajo el tablero se deja a la cota del tablero sobre ella. Entre esa celda y la de fuera, el terreno va en línea recta y corta por encima de la punta.
- **Medido,** con el otro extremo a ras de suelo y entre dos celdas: 12,5 cm con tableros de 2, 4 y 6 m; 13,4 cm con uno de 8 m. Con ese extremo en el centro de una celda, 0.
- **La ficha se queda corta:** habla de «milímetros», y de 12 cm solo para el tablero de 2 m. El test no lo ve porque para una celda antes del final.
- **Relación con el 1:** arreglado aquel, los tableros largos dejan de fallar, porque el talud no llega. Quedan los cortos, de hasta unos 4 m.
- **Arreglo recomendado:** limitar también esa celda para que el terreno en la punta no pase del tablero, sin bajar nunca del suelo actual. Con el suelo de fuera a ras, la celda se queda como está.
- **Coste:** en un tablero de 2 m con 0,5 m de caída, esa celda también apoya el primer extremo, y allí quedaría un escalón de unos 25 cm (calculado). Es lo que manda la decisión ya escrita, «manda el 2», y la regla 9 («sin pasar de él»).
- **Test antes:** `AssertUnderTheDeck` hasta el final del tablero, con 2, 4 y 8 m y las tres posiciones del nodo.

### 3. Menor: falta documentar un parámetro
`src/Simulation/Roads/AccessRamp.cs:21`: `DeckEnd` documenta `Axis` y `HeightTenthMm`, pero no `FarHeightTenthMm`.

## Casos parecidos buscados
- **A los lados del tablero:** camino de 1,5, 3 y 4 m, y eje desplazado 0,3 y 0,9 m del centro de la celda. La tierra no pasa del tablero.
- **Tablero a nivel, camino de 4 m:** solo queda el talud natural, 3 cm en la celda siguiente. Con el tablero subiendo, por lectura, el apoyo no pasa de la cota del extremo.
- **`SurfacesOf`** no recorta el talud. Hoy solo la usan los tests; al quitar el bucle desaparece la diferencia.
- **Orden y vista previa:** `BuildRoadHandler`, `RoadSectionsAgain` y el evaluador usan el mismo `PiecesOf`, así que los dos hallazgos salen igual en el coste y en la obra.

## Comprobado
- **Filtro sin modelo:** `comprobar-antes-de-revisar.ps1` completo en r1171, 0 avisos.
- **Deuda:** la única coincidencia exacta es TD-497 (tamaño de `RoadPlanEvaluator.cs`, esfuerzo M), que ya tiene destino en la historia 090 de herramientas.
- **Tests** rápidos de `Roads` (Debug, en r1171): 1.721 pasan, 0 fallos, 1 omitido.
- **Medidas:** sonda desechable en mi worktree, compilando las fuentes de r1171 sin tocarlas.
- **Orden de commits:** el test va antes que la implementación, y el fallo inicial es de aserción.
- **No repetido:** rápidas enteras, lentas y SimCli con río; valen los de la ficha hasta que cambie el código.

## Para la principal
- `RoadPlanElevation.cs` está en el diff y no figura en los reclamos de r1171: hay que añadirlo.
- Tras el arreglo tocan otra vez las lentas de `Roads` y el hash con río (`53c88b320adbd892` a las 12:00).
- La ficha debe corregir las dos decisiones citadas y el «milímetros».
- **Para el usuario, al cerrar:** la regla 9 dice «hasta una celda» y no menciona el talud natural. Recomiendo añadir «más el talud de ese relleno».
## Repaso de los arreglos (r1177-repaso-apoyo, 2026-12-30)
Solo `b21a4d4ba`..`ffb5fbdde`, contra los tres hallazgos. Los tres están cerrados.
- **1 (serio), cerrado.** Ya no hay bucle que ponga tierra más allá del apoyo: `DeckBanks.Fitted` baja la celda de la que sale el talud. Lo cubre `Ground_UnderASteepDeckIsOnlyTheBankOfItsBearing`, con y sin cauce.
- **2 (medio), cerrado.** `DeckUnderside.GiveWayAt` baja la última celda para que el terreno no pase de la punta. Lo cubren `Ground_IsNeverOverTheFarEndOfAShortDeck` y los tres barridos `Ground_FitsUnder*`.
- **3 (menor), cerrado.** `DeckEnd` documenta todos sus parámetros.
**Las celdas vecinas no excavan.** `Ease` solo toca celdas de la franja que ya suben sobre el suelo, y `LowerTo` y `LimitOf` nunca bajan del suelo actual; un desmonte del camino queda igual. Una celda rebajada hasta el suelo no genera talud (`Batters.GrowFrom`).
**Medido** con las DLL de r1171, sin escribir fuentes: 584 accesos sobre orillas en pendiente, que los tests no cubren (cauce pegado al extremo, a 1 y a 2 m; tableros de 4, 6 y 10 m a 10, 13 y 15°; extremo a ras, a 0,2 y a 0,4 m). En ninguno pasa la tierra del tablero ni se excava una celda desde el extremo hacia el tablero. Otras 388 combinaciones no se podían construir y no cuentan.
**Tests** (r1171): `Roads` rápidos en Debug, 1.729 pasan, 0 fallos, 1 omitido; `Roads` lentos en Release, 159 pasan. Premisas sin hallazgos. No repetidos: `Session`, `SimCli` y el hash con río (la ficha da el esperado).
**Para la principal, no es hallazgo:** la ficha da unos 0,25 m de escalón en los tableros cortos y empinados. Con uno de 4 m a 15° sobre un cauce he medido hasta unos 0,4 m. Es el coste de «manda el 2»; conviene corregir la cifra al cerrar.
