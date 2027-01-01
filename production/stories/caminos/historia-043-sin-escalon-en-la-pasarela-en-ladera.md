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
- **Tablero a 30°** (destino: caminos 042d, CA-H042d-7): con acceso en el extremo bajo, el terreno pasa del borde del tablero hasta 0,022 m al 10 %, 0,044 m al 20 % y 0,057 m al 26 %, igual antes de la historia. Con acceso solo en el alto, cuatro casos de 0,001 a 0,009 m.
- **Resto de tableros (este, sur y 45°)**: el terreno no pasa del tablero por más de 1 mm en ningún caso con un camino por extremo. La tierra a mitad de tablero (0,073 m al 26 %, a 45°) está corregida: el apoyo subía la celda del extremo menos de 1 mm, su talud llegaba bajo el tablero y no se medía porque el camino no rellenaba nada.
- **Dos caminos en el extremo alto** (destino: caminos 042d, CA-H042d-2 y CA-H042d-6; recuento por caída en `previa-r1330-escalon.md`). Al 10 % se construyen todas las parejas; al 20 y 26 %, solo una parte:
  - Se rechazan con `ramp_too_steep`, por la pendiente del cruce, los de lado tras el recto, tras un oblicuo o tras otro de lado desde el 20 %, y cualquiera tras el recto al 26 %. Antes de la historia, 34 de esas parejas se admitían al 20 %.
  - Con la primera obra sin empezar, varias desde el 20 %: `earthworks_rejected 4`, porque las franjas piden cotas distintas en otras celdas. Ya pasaba antes.
  - Con la primera obra hecha, varias al 26 %: `slope_too_steep`.
  - Algunas se construyen con tierra sobre el tablero. Nodo en el centro de una celda, oblicuo ya hecho y después uno de lado: 0,050 m al 10 % y 0,100 m al 20 %. Nodo fuera de la rejilla al 26 %, de lado y después recto: hasta 0,055 m.
- **Un camino en cada extremo, al 26 % y con el tablero en oblicuo** (destino: caminos 042d, CA-H042d-6): con el primero sin empezar, el del otro extremo se rechaza con `earthworks_rejected 4` con el nodo en (25000, 33000) a 45° y en (24000, 32000) a 30°. Con la primera obra hecha se construye. Ya pasaba antes del último arreglo.

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Hillside_Both" -m:1`: 3 fallan (caída del 20 %, extremo de arriba), 3 pasan (caída del 10 %: 0,05 m, en el límite).
`Hillside_BothEndsOfTheDeckMeetTheGround(end: (24000, 33000), fall: 2)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99000000` (0,10 m bajo el tablero).
Arreglo de la revisión previa (`d5ff3cbe4`), sobre el código de `7b8614fd7`: `--filter "FullyQualifiedName~Hillside_"`, 33 fallan y 71 pasan. `Hillside_BothEndsOfTheDeckMeetTheGround(end: (24300, 33900), fall: 2600, way: este)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99467650` (0,053 m). Segundo camino al 20 %: `Assert.Equal() Failure` · `Actual: "earthworks_rejected 4"`.
Arreglo del repaso (`79d5d3885`), sobre el código de `0b6af10a8`: `Hillside_TheHigherEndMeetsARoadAtAnyAngle(end: (24300, 33900), fall: 2600, way: (707, 707))` falla con `732,46 over a deck of 7998,79 mm at 41 of 79` (0,073 m de tierra sobre el tablero).
**Verde final**: sobre `87a4c310e`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 12522 pasan (1 omitido) y Presentation 4171; 0 fallan.
- Lentas de `Roads`, `Session` y `SimCli` en Release: 229 pasan, 0 fallan.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios ni rechazos.

## Revisión de código
Revisión independiente (`previa-r1330-escalon.md`, 2027-01-01): CON DEFECTOS, 3 hallazgos. Corregidos en `0b6af10a8`. Primer repaso: CON DEFECTOS, 2 hallazgos (tierra a mitad de tablero y «Lo que queda»). Corregidos en `87a4c310e` y en esta ficha; lo que no se puede arreglar aquí, en caminos 042d. Falta el segundo repaso.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
