# Historia 046: Sin escalón en los bordes del tablero

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: diagnostico/esquina-pasarela-2027-01-01.md
> **Estado**: Implementada
> **Rama**: sesion/r1372-pasarelas-046
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2027-01-01
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4
> **Última actualización**: 2027-01-01

## Contexto
En el extremo alto de una pasarela en ladera la tierra llega al tablero en el eje, pero no en los bordes de su ancho (captura `11-a`). Solo se rellenan las celdas a menos de una celda del nodo; las de al lado solo se excavan (`src/Simulation/Roads/AccessRamp.cs:104-107`). Cuentas, sin la franja del camino: hasta 0,19 m en el borde con la pasarela alineada con la rejilla y 0,34 m en oblicuo con un 10 % de caída lateral (máximos). `FootbridgeAsDrawnTests.cs:157` y `:168` miden solo el eje.

**Visto en las capturas de la 045 (2027-01-01):** una rendija oscura y fina entre camino y tablero, sobre todo en el extremo alto en ladera (`evidencias/caminos-045/04-…-rendija-…` y `02-…-rendija-…`). No se sabe si viene del escalón o de la subida de 10 mm: CA-H046-4 lo mira.

## Criterios de aceptación
- [x] CA-H046-1 (`OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck`, con las excepciones de «Cifras»): test antes: con la altura de `default_footbridge_end_height_m`, la tierra queda a 0,05 m o menos del tablero también en los dos bordes de su ancho, al 10, 20 y 26 %, alineada y en oblicuo. Si el talud no lo permite, se demuestra con cifras.
- [x] CA-H046-2 (mismo test; `OnAHillside_TheGroundReachesTheDrawnDeck` y las lentas de `Roads`): la tierra no sobrepasa el tablero en ningún punto.
- [x] CA-H046-3 (`WithTheFirstRoadNotDone_TheOneOfTheOtherEndIsBuilt`, `OnEverySlope_TheSecondRoadIsBuiltWhereverTheFirstIs`, `OnAnySlope_ARoadAtEachEndIsBuiltOneAfterTheOtherOrInOnePlan`): no se construyen menos pasarelas con un camino por extremo que antes de la 046, tampoco si las dos órdenes llegan en el mismo paso (en pausa) o con la primera obra sin terminar, con tableros de 4, 6, 8 y 12 m. Lo que se ve válido y antes se aceptaba no se rechaza al aplicarse.
- [ ] CA-H046-4: captura del extremo alto, revisada por el usuario.

## Archivos
`src/Simulation/Roads/`: `AccessRamp.cs`, `RoadTerraformingRequest.cs`, `RoadPlanEvaluator.cs`, `RoadSectionsAgain.cs`; `src/Simulation/World/Terraforming/`: `RoadWorkOrders.cs`, `WorkOrderValidation.cs`.

## Dependencias
043 (Implementada). En serie con 042d.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
```
dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~FootbridgeAsDrawnTests.OnAHillside_TheGroundReachesBothBorders" -m:1
OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck (10, 20 y 26 %, sin y con caida lateral): 5 de 5 fallan
fall 1000, across 1000: 96 faults: a step of 0,175 m at the higher end, 750 mm across
fall 2600, across 0:    80 faults: a step of 0,221 m at the higher end, -750 mm across

Un camino en cada extremo con la primera obra sin terminar (segunda ronda, 2027-01-01):
WithTheFirstRoadNotDone_TheOneOfTheOtherEndIsBuilt: 6 de 6 fallan (4 m: 16 faults; 6 m: 11 faults; 8 m: 1 fault)
OnEverySlope_TheSecondRoadIsBuiltWhereverTheFirstIs: 4 m 418 faults, 6 m 334, 8 m 98 (en pausa)
Evaluate_AnOrderOnlyBesideThoseOfANode_...: Assert.Equal() Expected 1311978240, Actual 875871360
```
**Verde final** (lo rellena /dev-story):
- `dotnet test TheGrass.sln --filter "Category!=Slow"`: 17 140 pasan, 0 fallan, 1 saltado (ajeno, `CurveNodeCrossTests`).
- Lentas en Release de `Roads`, `Terraforming`, `Session` y `SimCli`: 340 pasan, 0 fallan.
- SimCli `--seed 1 --days 1` (Release, 8 hilos): día 1 12:00 = `535b9d6f9013378b` (sin cambio).

**Cifras y decisiones**
- Se rellenan todas las celdas que lee el ancho del extremo, no solo las de menos de una celda del nodo. Si terraformación rechaza esa orden (talud), el tramo vuelve al relleno anterior.
- Antes: escalón de hasta 0,221 m en el borde. Ahora 0,05 m o menos, salvo donde el talud del relleno baja el apoyo. En las posiciones del test: 0,054 m al 26 % y 0,052 m al 20 % con 10 % de caída lateral (admite 0,08 m, como ya hacía en el eje). En otras posiciones, medido por la revisión: 0,063 m al 20 % con 10 % lateral (extremo en 24 000/24 000, dirección 966/259) y 0,088 m al 20 % con 20 % lateral; estos dos son iguales que antes de la 046.
- En tableros de 4 m al 20 %, con el extremo bajo ya hecho, queda 0,064 m en una de las posiciones medidas.
- **Decisión del usuario (2027-01-01):** se conservan los bordes y no se acepta perder el segundo camino. Medido con 432 casos por tablero (4 posiciones, 6 direcciones, caída de 0, 10 y 20 % a lo largo y de través, en los dos órdenes). Casos construidos:

  | Tablero | En pausa: antes de la 046 | 046 sin este arreglo | Ahora | Un paso después: antes de la 046 | Ahora |
  |---|---|---|---|---|---|
  | 4 m | 22 | 14 | 432 | 22 | 426 |
  | 6 m | 258 | 98 | 432 | 258 | 432 |
  | 8 m | 392 | 334 | 432 | 392 | 432 |
  | 12 m | 432 | 432 | 432 | 432 | 432 |

  No se pierde ningún caso de los que se aceptaban antes, y en ninguno de ellos crece el escalón. «Un paso después» es la orden dada en el paso siguiente a la primera, cuando su obra mueve tierra. Los 6 que faltan (4 m con 20 % de través) tampoco se aceptaban antes y se aceptan un paso más tarde.
- **Cómo:** en las celdas a las que llegan los dos extremos, cada orden hace toda su tierra y no estorba a la otra; donde coinciden queda el relleno más alto. Antes la segunda se rechazaba por solape, o dejaba sus taludes a la primera y cambiaba de precio.
- **[PREGUNTA: aplicada la recomendada]** El trabajo de tierra en esas celdas se muestra entero en el precio, pero no cuenta al comprobar si el resultado ha cambiado, como ya pasa con preparar acopios: la primera obra puede adelantar parte. Solo en pasarelas cortas (hasta unos 18 m); clases, motivos, superficie y el resto de la tierra se siguen comparando. La regla 4 de `interfaz/herramientas-de-trazado` (aprobada) dice que se compara el coste necesario: hay que añadirle esta excepción.
- Con tablero de 4 m y 20 % de través, en pausa, la tierra pasa del tablero hasta 4 mm (32 casos, ninguno se construía antes). El dibujo sube el tablero 10 mm, así que no se ve.
- **Sin efecto hoy, a vigilar:** si dos rellenos de la misma celda reservan tierra antes de que se haga el primero, la celda quedaría alta. Nadie envía todavía `terraforming.reserve_earth`; por lectura del código, dos caminos que se unen con cotas distintas ya podían darlo. Disparador: la historia que haga que las obras reserven tierra (`ReserveEarth.cs`, `ApplySegmentHandler.cs`).
- Test cambiado: `Ground_UnderTheDeckIsLaidOnlyNextToTheNode` (CA-H042b-3) admite a los lados media anchura más.
- Línea base de tamaños rebajada (`RoadPlanChecks` 780→778, `PiecesOf` 39→33).
- Deuda: `comprobar-deuda.ps1` da una EXACTA, TD-497 (`RoadPlanEvaluator.cs`, esfuerzo M), que ya tiene historia (herramientas-de-trazado 090) y no se paga aquí. Las demás son de CARPETA; ningún disparador cumplido.

## Revisión de código
Pendiente de la revisión independiente previa a la integración (`src/Simulation`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
