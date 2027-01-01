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
- [x] En ladera, los dos extremos de la pasarela coinciden con el suelo o la rampa dentro de la tolerancia de `data/`. Test antes, reproduciendo el caso. — `Hillside_BothEndsOfTheDeckMeetTheGround`
- [ ] Captura en el juego revisada por el usuario. — pendiente: sin tomar en esta sesión

## Causa
De la simulación, no del dibujo ni de los datos. El terreno tiene una cota por celda de 2 m y en el extremo vale la media de las celdas vecinas. Con el tablero bajando desde ese extremo, la celda de delante queda a la cota del tablero (más baja) y la de detrás se excavaba hasta la del extremo: la media quedaba por debajo (0,10 m con un 20 % de caída, medido). Ahora la de detrás conserva la cota del camino que sube, hasta la línea del tablero prolongada.

## Archivos
2 de producción, en `src/Simulation/Roads/`: `AccessRamp.cs` (`DeckEnd.Bearing`) y `RoadPlanSurface.cs` (le pasa las cotas del camino). Test: `FootbridgeAccessTests.Hillside.cs` (nuevo).

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] `data/` no tiene una tolerancia para esto: el test usa los 0,05 m de la 042b.
- [PREGUNTA: aplicada la recomendada] Solo se corrige si el camino sube al alejarse del extremo de arriba. Si sale llano o bajando y el tablero baja, sigue el escalón que aceptó el usuario en la 042b (2026-12-31): quitarlo exigiría un lomo de tierra detrás del extremo.
- Las pasarelas ya construidas no cambian: el arreglo actúa al trazar el camino de acceso.

## Dependencias
- Ninguna.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~Hillside_Both" -m:1`: 3 fallan (caída del 20 %, extremo de arriba), 3 pasan (caída del 10 %: 0,05 m, en el límite).
`Hillside_BothEndsOfTheDeckMeetTheGround(end: (24000, 33000), fall: 2)`: `Assert.InRange() Failure` · `Range: (99500000 - 100000000)` · `Actual: 99000000` (0,10 m bajo el tablero).
**Verde final**: sobre `7b8614fd7`.
- `dotnet test TheGrass.sln --filter "Category!=Slow" -m:1`: Simulation 12447 pasan (1 omitido) y Presentation 4171; 0 fallan. Build sin avisos y formato correcto.
- Lentas en Release de `Roads`, `Session` y `SimCli`: 232 pasan, 0 fallan.
- SimCli `--seed 1 --days 1` con río (Release, 8 hilos): día 1 12:00 `535b9d6f9013378b`, 24:00 `4196cf8193ad2ac0`, sin cambios ni rechazos.

## Revisión de código
Pendiente: revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
