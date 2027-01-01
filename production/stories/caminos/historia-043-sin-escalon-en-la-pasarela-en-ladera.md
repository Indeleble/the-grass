# Historia 043: La pasarela en ladera llega sin escalón por los dos extremos

> **Épica**: caminos (`production/epics/caminos.md`)
> **Arreglo de**: prueba en el juego de caminos 042b (2027-01-01)
> **Estado**: Implementada
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: S
> **Rama**: sesion/r1330-escalon
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-01

## Contexto
En ladera, el tablero de la pasarela queda más alto que el camino en el extremo de arriba, con escalón visible (`production/informes/evidencias/caminos-042b/DEFECTO-ladera-extremo-de-arriba-escalon.png`). El criterio de la 042b pide «sin escalón».

## Criterios de aceptación
- [x] En ladera, los dos extremos de la pasarela coinciden con el suelo o la rampa dentro de la tolerancia de `data/`. Test antes, reproduciendo el caso. — `Hillside_BothEndsOfTheDeckMeetTheGround`, `Hillside_TheHigherEndMeetsARoadAtAnyAngle`, `Hillside_TheHigherEndTakesASecondRoad`
- [ ] Captura en el juego revisada por el usuario. — pendiente: sin tomar en esta sesión

## Causa
De la simulación, no del dibujo ni de los datos. El terreno tiene una cota por celda de 2 m y en el extremo vale la media de las celdas vecinas. Con el tablero bajando desde ese extremo, la celda de delante queda a la cota del tablero (más baja) y la de detrás se excavaba hasta la del extremo: la media quedaba por debajo (0,10 m con un 20 % de caída, medido). Ahora la de detrás conserva la cota del terreno si sube, hasta la línea del tablero prolongada. No depende del camino: todos los de un mismo extremo piden lo mismo para una celda.

## Archivos
4 de producción, en `src/Simulation/Roads/`: `AccessRamp.cs` (`DeckEnd.Bearing`, `DeckEnd.IsOver`), `RoadPlanSurface.cs`, `RoadPlanEvaluator.cs` y `RoadTerraformingRequest.cs` (le pasan el terreno). Tests: `FootbridgeAccessTests.Hillside.cs` (nuevo) y `FootbridgeAccessTests.Game.cs` (acceso en cualquier dirección).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `data/` no tiene una tolerancia para esto: el test usa los 0,05 m de la 042b.
- El escalón se quita siempre que el terreno suba detrás del extremo de arriba, salga el camino recto, en oblicuo o llano cruzando la ladera.
- El límite de tierra bajo el tablero (`IsOver`) incluye ahora las celdas de detrás del extremo: un camino a 45° dejaba tierra hasta 3,7 cm por encima del borde del tablero, y ya ocurría antes de esta historia con el nodo en el centro de una celda.
- Las pasarelas ya construidas no cambian: el arreglo actúa al trazar el camino de acceso.

## Lo que queda, con cifras
Medido en ladera uniforme del 10, 20 y 26 %, con el nodo en cuatro posiciones, tablero de 8 m al este, al sur, a 30° y a 45°, y camino recto, a 45° y de lado.
- **Escalón del extremo alto**: 0,001 m como mucho en todos los casos que se construyen (antes, hasta 0,13 m).
- **Terreno llano o que baja detrás del extremo**: sigue el escalón de la 042b, aceptado por el usuario (2026-12-31): 0,05 m al 10 %, 0,10 m al 20 % y 0,13 m al 26 % (cifras de la revisión previa). Quitarlo exigiría un lomo de tierra.
- **Tablero a 30°, extremo bajo con su acceso**: el terreno pasa del borde del tablero hasta 0,022 m al 10 %, 0,044 m al 20 % y 0,057 m al 26 %. Igual antes del arreglo.
- **Ladera del 26 %, a mitad de tablero**: en algunos casos el terreno pasa del tablero hasta 0,076 m. Ya ocurría antes del arreglo, en otros casos y en algunos de los mismos. La causa no se ha investigado.
- **Dos caminos en el extremo alto**: con el nodo fuera de la rejilla se construyen los dos al 10 y 20 % si el recto va en segundo lugar, también con la primera obra sin empezar. Siguen rechazados:
  - El segundo de lado tras el recto, desde el 20 %, y cualquier segundo tras el recto al 26 %: `ramp_too_steep`, por la pendiente del cruce. Es igual con el nodo en cualquier posición. Con el nodo fuera de la rejilla, antes del arreglo se admitían dos casos al 20 %, de lado y con el recto ya construido: con el tablero al este quedaba un escalón de 0,071 m y con el tablero al sur el terreno pasaba 0,062 m del tablero.
  - Con la primera obra sin empezar y el nodo en la rejilla, varias parejas desde el 20 %: `earthworks_rejected 4`, porque las franjas piden cotas distintas en otras celdas. También al 26 % fuera de la rejilla con el tablero al sur. Ya pasaba antes.
  - Con la primera obra hecha, varias parejas al 26 %: `slope_too_steep`.

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Hillside_Both" -m:1`: 3 fallan (caída del 20 %, extremo de arriba), 3 pasan (caída del 10 %: 0,05 m, en el límite).
`Hillside_BothEndsOfTheDeckMeetTheGround(end: (24000, 33000), fall: 2)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99000000` (0,10 m bajo el tablero).
Arreglo de la revisión previa (`d5ff3cbe4`), sobre el código de `7b8614fd7`: `--filter "FullyQualifiedName~Hillside_"`, 33 fallan y 71 pasan. `Hillside_BothEndsOfTheDeckMeetTheGround(end: (24300, 33900), fall: 2600, way: este)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99467650` (0,053 m). Segundo camino al 20 %: `Assert.Equal() Failure` · `Actual: "earthworks_rejected 4"`.
**Verde final**: sobre `0b6af10a8`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 12522 pasan (1 omitido) y Presentation 4171; 0 fallan. Build sin avisos y formato correcto.
- `Roads` entera en Release, con las lentas: 2079 pasan (1 omitido), 0 fallan.
- Lentas de `Session` y `SimCli` en Release: 70 pasan, 0 fallan.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios ni rechazos.

## Revisión de código
Revisión independiente (`previa-r1330-escalon.md`, 2027-01-01): CON DEFECTOS, 3 hallazgos. Corregidos en `0b6af10a8`; falta el repaso del revisor.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
