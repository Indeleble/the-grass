# Historia 046: Sin escalón en los bordes del tablero

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Arreglo de**: diagnostico/esquina-pasarela-2027-01-01.md
> **Estado**: Hecha (2027-01-02)
> **Rama**: sesion/r1372-pasarelas-046
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2027-01-01
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), regla 9 · **ADR**: ADR-0016 (aprobado) D4
> **Última actualización**: 2027-01-02

## Contexto
En el extremo alto de una pasarela en ladera la tierra llega al tablero en el eje, pero no en los bordes de su ancho (captura `11-a`). Solo se rellenan las celdas a menos de una celda del nodo; las de al lado solo se excavan (`src/Simulation/Roads/AccessRamp.cs:104-107`). Cuentas, sin la franja del camino: hasta 0,19 m en el borde con la pasarela alineada con la rejilla y 0,34 m en oblicuo con un 10 % de caída lateral (máximos). `FootbridgeAsDrawnTests.cs:157` y `:168` miden solo el eje.

**Visto en las capturas de la 045 (2027-01-01):** una rendija oscura y fina entre camino y tablero, sobre todo en el extremo alto en ladera (`evidencias/caminos-045/04-…-rendija-…` y `02-…-rendija-…`). No se sabe si viene del escalón o de la subida de 10 mm: CA-H046-4 lo mira.

## Criterios de aceptación
- [x] CA-H046-1 (`OnAHillside_TheGroundReachesBothBordersOfTheDrawnDeck`, con las excepciones de «Cifras»): test antes: con la altura de `default_footbridge_end_height_m`, la tierra queda a 0,05 m o menos del tablero también en los dos bordes de su ancho, al 10, 20 y 26 %, alineada y en oblicuo. Si el talud no lo permite, se demuestra con cifras.
- [x] CA-H046-2 (mismo test; `OnAHillside_TheGroundReachesTheDrawnDeck` y las lentas de `Roads`): la tierra no sobrepasa el tablero en ningún punto. **Excepción:** tablero de 4 m con 20 % de caída de través y las dos órdenes en pausa, hasta 3,5 mm; `OnEverySlope_TheSecondRoadIsBuiltWhereverTheFirstIs` no deja pasar de 5 mm (ver «Cifras»).
- [x] CA-H046-3 (`WithTheFirstRoadNotDone_TheOneOfTheOtherEndIsBuilt`, `OnEverySlope_TheSecondRoadIsBuiltWhereverTheFirstIs`, `OnAnySlope_ARoadAtEachEndIsBuiltOneAfterTheOtherOrInOnePlan`): no se construyen menos pasarelas con un camino por extremo que antes de la 046, tampoco si las dos órdenes llegan en el mismo paso (en pausa) o con la primera obra sin terminar, con tableros de 4, 6, 8 y 12 m. Lo que se ve válido y antes se aceptaba no se rechaza al aplicarse.
- [x] CA-H046-4: captura del extremo alto, revisada por el usuario (2027-01-02). Se acepta con el canto de unos 5 cm del borde derecho pendiente: el usuario eligió (a), quitarlo dentro de caminos 042d (CA-H042d-11). Ver «El canto del extremo alto».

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
- **Excepción a la regla 4. Decisión del usuario (2027-01-02): ACEPTADA** (opción a). Pendiente de llevarla a la especificación aprobada con `/propagate-design-change`; aquí no se ha editado. El trabajo de tierra en las celdas a las que pueden llegar los dos extremos se muestra entero en el precio, pero no cuenta al comprobar si el resultado ha cambiado, como ya pasa con preparar acopios: la primera obra puede adelantar parte. La regla 4 de `interfaz/herramientas-de-trazado` (aprobada) dice que se compara el coste necesario: habría que añadirle esta excepción. Alcance:
  - **Longitud del tablero:** hasta 19,5 m alineado con la rejilla, 20,75 m a 15°, 23,75 m a 30° y 28 m a 45° (los mayores, según dónde caiga en la rejilla; los menores, 17,75, 19, 21,75 y 26 m; longitudes de 0,25 en 0,25 m).
  - **Cuándo:** en todo camino que sale de una pasarela así, aunque en el otro extremo no haya ninguno: en pausa la vista previa no sabe de la otra orden.
  - **Cuánto queda sin comparar** del trabajo mostrado, contando la preparación de acopios que ya se excluía (camino de 16 m, medido por la revisión): de media entre el 48 y el 62 %, hasta el 73 %. En `main`: 0 % en llano, 12-18 % de media en ladera, 31 % como máximo.
  - **Consecuencia:** si otra obra cambia el terreno de esas celdas entre la vista previa y la orden, el camino se acepta con otro trabajo sin avisar. Clases, motivos, superficie y el resto de la tierra se siguen comparando.
  - **Opciones:** (a) **recomendada:** aceptar la excepción. (b) Quitarla: dando la segunda orden un paso después de la primera se rechazan 274 de 288 segundos caminos con tablero de 4 m, 334 de 432 con 6 m y 98 de 432 con 8 m; en pausa y con 12 m, ninguno.
- Con tablero de 4 m y 20 % de través, en pausa, la tierra pasa del tablero hasta 3,5 mm (32 casos de 432, ninguno se construía antes). El dibujo sube el tablero 10 mm, así que no se ve. En los demás casos del test, 1 mm o menos (redondeo).
- **La tierra compartida se cobra dos veces. Decisión del usuario (2027-01-02): se corrige cuando haya colonos** (opción a). Destino: fila PA5 de «Pendiente» en `production/epics/pasarelas.md`. Con las dos órdenes en pausa, cada una lleva el trabajo de toda su tierra. Lo que suman de más sobre un solo plano con los dos caminos (medido por la revisión, 180 casos; en `main`, 0 en los que se construyen):

  | Tablero | Media | Máximo |
  |---|---|---|
  | 4 m | 3,7 % | 23,5 % |
  | 6 m | 1,5 % | 13,8 % |
  | 8 m | 0,3 % | 6,0 % |

  El relleno pedido se repite igual (hasta un 27 % con 4 m). Hoy solo se nota en el precio que se ve: nada gasta ese trabajo y cada celda recibe solo la tierra que le falta (`ApplySegmentHandler.LeftToGo`). **Cobrarla una vez es posible sin perder caminos**, porque esa parte ya no se compara (depende de la excepción a la regla 4); por lectura del código, sin probarlo:
  - (a) **Recomendada:** dejarlo así y, en la historia en que los colonos hagan las obras, contar el trabajo de cada tramo con la tierra que falta al empezarlo. Vale en cualquier orden y al cancelar una de las dos. El precio mostrado en pausa seguiría sumando de más.
  - (b) Ahora: descontar de la segunda orden lo que ya hará la primera, y devolvérselo si la primera se cancela. Unos 4 archivos de simulación (`WorkOrderValidation.cs`, `RoadWorkOrders.cs`, `Segments.cs`, `CancelWorkOrderHandler.cs`), con sus tests, las lentas y otra revisión. Lo mostrado en pausa también seguiría sumando de más.
- **Sin efecto hoy, a vigilar:** (1) el trabajo doble de la tierra compartida (PA5): queda fijado al crear la orden y los colonos lo harían dos veces. Disparador: la historia en que los colonos hagan las obras, la primera que gaste `Segment.Work` (`Segments.cs`, `WorkOrders.WorkOf`). (2) Si dos rellenos de la misma celda reservan tierra antes de que se haga el primero, la celda quedaría alta. Nadie envía todavía `terraforming.reserve_earth`; por lectura del código, dos caminos que se unen con cotas distintas ya podían darlo. Disparador: la historia que haga que las obras reserven tierra (`ReserveEarth.cs`, `ApplySegmentHandler.cs`).
- **Dos caminos en el mismo extremo** (fuera de CA-H046-3, que habla de uno por extremo): con la primera obra hecha, en 360 casos con el segundo a 45° o 90°, `main` construye 174 y la 046 169: se pierden 23 y se ganan 18 (medido por la revisión). Destino: CA-H042d-10 de la 042d.
- Test cambiado: `Ground_UnderTheDeckIsLaidOnlyNextToTheNode` (CA-H042b-3) admite a los lados media anchura más.
- Línea base de tamaños rebajada (`RoadPlanChecks` 780→778, `PiecesOf` 39→33).
- Deuda: `comprobar-deuda.ps1` da una EXACTA, TD-497 (`RoadPlanEvaluator.cs`, esfuerzo M), que ya tiene historia (herramientas-de-trazado 090) y no se paga aquí. Las demás son de CARPETA; ningún disparador cumplido.

**El canto del extremo alto** (2027-01-02, captura `03-extremo-alto-desde-el-camino-borde-derecho.png`)
- **Qué es:** tierra baja. Lo oscuro es el frente del tablero, que asoma porque la tierra no llega a él por el lado hacia el que cae la ladera. Sin caída de través la tierra queda a ras (0 mm) al 10 y 20 %. Con ella, las celdas de detrás del extremo en el lado bajo se quedan a la cota del extremo y no suben hasta la línea del tablero (`AccessRamp.cs`, `HeightAtAHigherEnd`).
- **Arreglo probado y retirado:** esas celdas suben lo que sube el suelo en el eje. Test `ef7d79f0b`, arreglo `00fbb6c0d`; los dos están revertidos en esta rama y se recuperan de su historial. Canto máximo (y medio) en el extremo alto, sin contar los 10 mm que sube el dibujo, el mayor entre el suelo leído y el dibujado (tableros de 4, 6 y 8 m, 72 casos por fila):

  | Caída a lo largo / detrás / de través | Hoy | Con el arreglo |
  |---|---|---|
  | 10 / 10 / 10 % | 52 mm (26) | 0 (0) |
  | 10 / 10 / 20 % | 62 (31) | 2 (0) |
  | 20 / 20 / 10 % | 72 (34) | 0 (0) |
  | 20 / 20 / 20 % | 104 (51) | 2 (0) |
  | 20 / 16 / 10 % | 79 (42) | 20 (10) |
  | 10 / 5 / 10 % | 52 (31) | 25 (12) |
  | 26 / 26 / 10 % | 96 (67) | 76 (42) |

  Al 26 % no llega a ras porque el talud cae menos que el tablero. Con el suelo de detrás más llano que el tablero tampoco: habría que levantar un lomo en el camino.
- **Por qué se ha retirado:** pierde caminos que hoy se construyen. Con un camino, o uno por extremo, ninguno (2733 de 2880 antes y después, sin tierra sobre el tablero). Con **dos en el mismo extremo alto** y la primera obra hecha (el segundo a 45° o 90°), de 486 a 339 de 1440: se pierden 147, de ellos 46 buenos (sin tierra sobre el tablero y canto de 50 mm o menos), y no se gana ninguno. Ejemplo: tablero de 8 m, extremo en (25000, 33000), dirección (866, 500), 10 % a lo largo y de través, segundo camino a 45°.
- **Por qué no hay término medio en la tierra** (por lectura del código y las cifras): la altura en el borde es la media de las celdas de alrededor. Las de delante no pueden pasar del tablero, así que las de detrás tienen que llegar a su línea. El extremo queda entonces nivelado de lado a lado, y un segundo camino arranca más alto sobre el lado que cae. Motivos de las 49 pérdidas con 8 m: `terrain_adjustment` (0,5 m de ajuste) 28, `ramp_too_steep` 10 y los dos 11.
- **Decidido por el usuario (2027-01-02): (a).** El arreglo se hace dentro de la 042d (CA-H042d-11); el canto sigue hasta entonces.

## Revisión de código
Pendiente de la revisión independiente previa a la integración (`src/Simulation`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-02 (cierre en lote) · **Evidencias**: 2027-01-02-bateria-b.md (commit 31b8430a8), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Captura de caminos 046 aceptada por el usuario (2027-01-02) como estado actual de las pasarelas; el canto queda en 042d
