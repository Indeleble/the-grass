# Historia 043: La pasarela en ladera llega sin escalón por los dos extremos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Arreglo de**: prueba en el juego de caminos 042b (2027-01-01)
> **Estado**: Hecha (2027-01-02)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1330-escalon
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
En ladera, el tablero de la pasarela queda más alto que el camino en el extremo de arriba, con escalón visible (`production/informes/evidencias/caminos-042b/DEFECTO-ladera-extremo-de-arriba-escalon.png`). El criterio de la 042b pide «sin escalón».

## Criterios de aceptación
- [x] En ladera, los dos extremos de la pasarela coinciden con el suelo o la rampa dentro de la tolerancia de `data/`. Test antes, reproduciendo el caso. — `Hillside_BothEndsOfTheDeckMeetTheGround`, `Hillside_TheHigherEndMeetsARoadAtAnyAngle`, `Hillside_TheLowerEndMeetsARoadAtAnyAngle`, `Hillside_TheLowerEndMeetsTheGroundAtTheFootOfTheSlope`, `Hillside_TheHigherEndTakesASecondRoad`, `Hillside_ThatFallsAcrossTheDeckToo_LeavesNoEarthOverItsBorders`, `Hillside_ThatFallsAcrossTheDeckToo_TakesARoadAtEachEnd`. Con un 10 % de caída de través el escalón llega a 0,088 m (ver «Lo que queda»)
- [ ] Captura en el juego revisada por el usuario. — pendiente: sin tomar en esta sesión

## Causa
De la simulación, no del dibujo ni de los datos. El terreno tiene una cota por celda de 2 m y en el extremo vale la media de las celdas vecinas. Con el tablero bajando desde ese extremo, la celda de delante queda a la cota del tablero (más baja) y la de detrás se excavaba hasta la del extremo: la media quedaba por debajo (0,10 m con un 20 % de caída, medido). Ahora la de detrás conserva la cota del terreno si sube, hasta la línea del tablero prolongada. No depende del camino: todos los de un mismo extremo piden lo mismo para una celda.

El extremo bajo tenía el defecto inverso: las celdas de delante, bajo el tablero, se excavaban hasta la cota del extremo y el talud subía hasta el alto (0,102 m al 26 % a 45°, 0,142 m al 26,5 %). Ahora las celdas siguen la línea del tablero, prolongada hacia atrás. Si detrás el terreno es llano o baja menos, no se excava, y las de delante suben solo lo que compensan las de detrás en todo el ancho del tablero.

La tierra sobre el borde a 30° tenía otras dos causas: el ajuste de taludes no miraba las celdas de detrás del extremo, y `IsOver` dejaba fuera celdas que el borde en oblicuo sí lee.

Si la ladera cae también de través, el terreno del lado alto pasa del tablero fuera de su borde, y la media del borde lo pasaba al subir las celdas de apoyo. Ahora esa celda vecina, si el borde del extremo la lee, se rebaja hasta la línea del tablero, y lo que aún sobre lo ceden las celdas de debajo, las de apoyo las últimas. Rebajar también la siguiente a lo largo del tablero se probó y se descartó: las obras de los dos extremos se solapaban y se rechazaban muchos segundos caminos.

### Segunda causa (PJ-11, 2027-01-01, `sesion/r1355-escalon-visible`)
Las capturas del juego (`production/informes/evidencias/caminos-043/`) seguían con un escalón de unos 15 cm. Los tests de esta historia ponen el extremo a ras del suelo; la herramienta lo pone a 0,5 m, y entonces el terreno de detrás no supera la cota del extremo y se trataba como llano. Ahora sube desde el extremo lo mismo que la ladera, hasta la línea del tablero. Medidas y descartes: `production/informes/diagnostico/escalon-pasarela-2027-01-01.md`. Las cifras de «Lo que queda» son con el extremo a ras.

## Archivos
4 de producción, en `src/Simulation/Roads/`: `AccessRamp.cs` (`DeckEnd`, `DeckUnderside`, `GroundShares`), `RoadPlanSurface.cs`, `RoadPlanEvaluator.cs` y `RoadTerraformingRequest.cs` (le pasan el terreno). Tests: `FootbridgeAccessTests.Hillside.cs` (nuevo) y `FootbridgeAccessTests.Game.cs` (acceso en cualquier dirección).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `data/` no tiene una tolerancia para esto: el test usa los 0,05 m de la 042b.
- El escalón se quita siempre que el terreno suba detrás del extremo de arriba, salga el camino recto, en oblicuo o llano cruzando la ladera.
- El límite de tierra bajo el tablero (`IsOver`) incluye ahora las celdas de detrás del extremo: un camino a 45° dejaba tierra hasta 3,7 cm por encima del borde del tablero, y ya ocurría antes de esta historia con el nodo en el centro de una celda.
- Las pasarelas ya construidas no cambian: el arreglo actúa al trazar el camino de acceso.

- Aceptado por el usuario el 2027-01-01 (PJ-11): Se acepta construir menos segundos caminos en un mismo extremo levantado a cambio de quitar el escalón con un camino por extremo, que es el caso normal. Cifras en el punto siguiente.

## Lo que queda, con cifras
Medido con una prueba temporal, ya retirada, en ladera uniforme: tablero de 8 m, nodo en cuatro posiciones, caídas del 10, 20, 24, 25, 26 y 26,5 %, tablero al este, al sur y a 15°, 30°, 45°, 60° y 75°. Entre paréntesis, lo mismo en `ca8bc53bf`.
- **Un camino en un extremo** (1680 casos: recto, oblicuo o de lado): se construyen todos, ninguno deja tierra sobre el tablero (0,057 m) y el escalón máximo es 0,0015 m (0,142 m).
- **Un camino recto en cada extremo** (672 casos: los dos órdenes, con la primera obra hecha o sin empezar): se construyen todos (se rechazaban 61), sin tierra (0,057 m) y con 0,0011 m de escalón como mucho (0,142 m).
- **Llano o media pendiente detrás del extremo bajo** (1260 casos, 10, 20 y 26 %): se construyen todos, sin tierra sobre el tablero (0,012 m). El extremo bajo queda hasta 0,028 m sobre el suelo (0,000 m); el límite del test es 0,05 m.
- **Terreno llano o que baja detrás del extremo alto**: sigue el escalón de la 042b, aceptado por el usuario (2026-12-31): 0,05 m al 10 %, 0,10 m al 20 % y 0,13 m al 26 % (cifras de la revisión previa, no repetidas).
- **Ladera que cae también un 5 o un 10 % de través** (el terreno, rebajado para que el tablero no lo corte; entre paréntesis, lo mismo en `806aa25e3`). Ninguno de estos casos deja tierra sobre el tablero:
  - Un camino en un extremo (1920 casos): se construyen todos; 0 con tierra (975, hasta 0,047 m).
  - Un camino en cada extremo (1536 casos: dos órdenes, primera obra hecha o sin empezar): se construyen 1522 (1508); los 14 que no, al 26 % y con la primera obra sin empezar, por `earthworks_rejected 4`. 0 con tierra (1196, hasta 0,046 m). Con el 5 % de través el escalón máximo es 0,044 m (0,042 m). Con el 10 %, 288 pasan de 0,05 m, hasta 0,088 m (246, hasta 0,085 m); sin obra ya hay 0,076 m. Destino: caminos 042d, CA-H042d-8.
- **Dos caminos en el mismo extremo** (destino: caminos 042d, CA-H042d-2 y CA-H042d-6). Tablero al este, al sur, a 30° y a 45°; 320 parejas ordenadas por fila:

| Extremo | Caída | Obra del primero | Se construyen | Rechazos | Con tierra sobre el tablero |
|---|---|---|---|---|---|
| Alto | 10 % | sin empezar | 320 (320) | ninguno | 0 (0) |
| Alto | 10 % | hecha | 320 (320) | ninguno | 26, hasta 0,050 m (29, 0,050 m) |
| Alto | 20 % | sin empezar | 159 (159) | 128 `ramp_too_steep`, 33 `earthworks_rejected 4` | 0 (0) |
| Alto | 20 % | hecha | 199 (199) | 121 `ramp_too_steep` | 23, hasta 0,100 m (25, 0,100 m) |
| Alto | 26 % | sin empezar | 35 (35) | 256 `ramp_too_steep`, 29 `earthworks_rejected 4` | 18, hasta 0,076 m (18, 0,076 m) |
| Alto | 26 % | hecha | 54 (54) | 237 `ramp_too_steep`, 29 `slope_too_steep` | 27, hasta 0,153 m (28, 0,153 m) |
| Bajo | 10 % | sin empezar | 280 (280) | 40 `earthworks_rejected 4` | 0 (80, 0,050 m) |
| Bajo | 10 % | hecha | 320 (320) | ninguno | 17, hasta 0,019 m (151, 0,041 m) |
| Bajo | 20 % | sin empezar | 154 (111) | 128 `ramp_too_steep`, 38 `earthworks_rejected 4` | 0 (27, 0,099 m) |
| Bajo | 20 % | hecha | 193 (154) | 127 `ramp_too_steep` | 4, hasta 0,008 m (85, 0,082 m) |
| Bajo | 26 % | sin empezar | 49 (31) | 256 `ramp_too_steep`, 15 `earthworks_rejected 4` | 7, hasta 0,013 m (9, 0,066 m) |
| Bajo | 26 % | hecha | 49 (84) | 253 `ramp_too_steep`, 18 `slope_too_steep` | 3, hasta 0,013 m (53, 0,105 m) |

  Cada rechazo se cuenta por su primer motivo. En el extremo bajo, con la primera obra hecha, se dejan de construir 86 parejas al 20 % y 78 al 26 %; de ellas 28 y 21 quedaban bien (escalón de 0,05 m como mucho y nada sobre el tablero). Se ganan 125 y 43. Recuperar esas 49 es obligatorio en CA-H042d-6. Tabla repetida tras el arreglo de la caída de través: solo cambia una pareja (alto, 26 %, obra hecha).

- **Extremos a 0,5 m, como los pone la herramienta (PJ-11)**: escalón de 0,05 m como mucho al 10 y 20 % y de 0,076 m al 26 % (antes 0,157 m). Dos caminos en el mismo extremo alto, primera obra hecha: se construyen 145 de 320 al 10 % (antes 183) y 69 al 20 % (antes 147), con hasta 0,042 y 0,124 m de tierra sobre el tablero (antes 0,070 y 0,140 m); con la primera obra sin hacer, ninguna, igual que antes. Al 26 % se construyen 126 → 31 y la tierra máxima sube de 0,217 a 0,259 m. Destino: caminos 042d, CA-H042d-9 (pérdida aceptada por el usuario, 2027-01-01).

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Hillside_Both" -m:1`: 3 fallan (caída del 20 %, extremo de arriba), 3 pasan (caída del 10 %: 0,05 m, en el límite).
`Hillside_BothEndsOfTheDeckMeetTheGround(end: (24000, 33000), fall: 2)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99000000` (0,10 m bajo el tablero).
Arreglo de la revisión previa (`d5ff3cbe4`), sobre el código de `7b8614fd7`: `--filter "FullyQualifiedName~Hillside_"`, 33 fallan y 71 pasan. `Hillside_BothEndsOfTheDeckMeetTheGround(end: (24300, 33900), fall: 2600, way: este)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99467650` (0,053 m). Segundo camino al 20 %: `Assert.Equal() Failure` · `Actual: "earthworks_rejected 4"`.
Arreglo del repaso (`79d5d3885`), sobre el código de `0b6af10a8`: `Hillside_TheHigherEndMeetsARoadAtAnyAngle(end: (24300, 33900), fall: 2600, way: (707, 707))` falla con `732,46 over a deck of 7998,79 mm at 41 of 79` (0,073 m de tierra sobre el tablero).
Arreglo del segundo repaso (`41082117e`), sobre el código de `ca8bc53bf`: `--filter "FullyQualifiedName~Hillside_"`, 27 fallan y 197 pasan. `Hillside_TheLowerEndMeetsARoadAtAnyAngle(end: (25000, 33000), fall: 2600, way: (707, 707))`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 98983000` (0,102 m). A 30°: `565,83 over a deck of 7999,82 mm at 79 of 79` (0,057 m). Un camino en cada extremo: `Actual: "earthworks_rejected 4"`.
Arreglo del tercer repaso (`7e4ec2cc5`), sobre el código de `806aa25e3`: `--filter "FullyQualifiedName~Hillside_"` en Release, 88 fallan y 232 pasan. `500 across, lower first False, done False: 230,625 over a deck of 8000 mm at 80 of 80, -750` (0,023 m de tierra sobre el borde).
**Verde final**: sobre `894ab3380`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 12642 pasan (1 omitido) y Presentation 4171; 0 fallan.
- `Roads` completo, con las lentas, en Release: 2208 pasan (1 omitido), 0 fallan. Las lentas de `Session` y `SimCli` se pasaron sobre `eb5e72d12` y no se han repetido: quedan para la batería.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios ni rechazos.

**PJ-11, fallo inicial** (`3c28da27d`, sobre el código de `551f5129b`): `--filter "FullyQualifiedName~FootbridgeAsDrawn"` en Release, 4 fallan y 1 pasa. `OnAHillside_TheGroundReachesTheDrawnDeck(fall: 2600)`: `Assert.True() Failure` · `a step of 0,157 m at the higher end`; al 20 %, `a step of 0,100 m at the higher end`.
**PJ-11, verde final** (`4bec25295`): los 5 pasan. Rápidas: Simulation 12684 pasan (1 omitido) y Presentation 4221; 0 fallan. Lentas de `Roads`, `Session` y `SimCli` en Release: 325 pasan. SimCli `--seed 1 --days 1` con río: día 1 12:00 `535b9d6f9013378b` y 24:00 `4196cf8193ad2ac0`, sin cambios ni rechazos. Soak: pendiente de la principal.

## Revisión de código
Revisión independiente (`previa-r1330-escalon.md`, 2027-01-01): CON DEFECTOS, 3 hallazgos. Corregidos en `0b6af10a8`. Primer repaso: CON DEFECTOS, 2 hallazgos (tierra a mitad de tablero y «Lo que queda»). Corregidos en `87a4c310e` y en esta ficha. Segundo repaso: CON DEFECTOS, 2 hallazgos (escalón del alto con acceso en el bajo y dos frases de la ficha) y 1 deuda. Corregidos en `eb5e72d12` y en esta ficha; lo que no se puede arreglar aquí, en caminos 042d. Tercer repaso: CON DEFECTOS, 2 hallazgos menores (tierra sobre el borde con caída de través y CA-H042d-6). El primero, corregido en `894ab3380`, con el escalón residual en CA-H042d-8; el segundo, en la 042d. Falta el cuarto repaso.

**PJ-11:** revisado y aprobado (previa-r1355-escalon-visible.md).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Captura de caminos 046 aceptada por el usuario (2027-01-02) como estado actual de las pasarelas; el canto queda en 042d
