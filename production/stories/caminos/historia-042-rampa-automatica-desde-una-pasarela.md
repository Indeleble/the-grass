# Historia 042: Un camino que sale de una pasarela baja en rampa hasta el suelo

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: sí
> **Estado**: Hecha (2027-01-01)
> **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: M · **Cambia la simulación**: sí
> **Versión del manifiesto**: 2026-12-12b · **Última actualización**: 2026-12-30
> **Origen**: el usuario, jugando (2026-12-30): desde un extremo de pasarela no le deja trazar un camino («Demasiado lejos del suelo»). Hallazgo J7 de `hallazgos-abiertos.md`. Partida en 042, 042b, 042c, 042d y 042e.
> **Especificación**: `docs/10-sistemas/logistica/caminos/especificacion.md` (aprobada), reglas 1, 3, 4 y 9 («Extremos») y F2 · **ADR**: ADR-0016 (aprobado) D3, D4 y D8

## Lo que pide el usuario
Trazar un camino entre un extremo de pasarela y el suelo, con la rampa generada sola **hasta que toque el suelo**. El objetivo general: una herramienta completa de caminos cuyo paso de colonos sea lo más real posible.

## Contexto
- La herramienta manda todo camino como «seguir el terreno» (`RoadPlanAssembler.cs:263`). En ese modo el perfil no puede separarse más de `max_terrain_adjustment_m` = 0,5 m (`TerrainFollowingProfile.cs:184` e `IsApart`). La regla 9 pide tratar ese tramo como rasante fija y ningún código lo hace.
- **Dónde va el arreglo:** en el perfil que calcula la simulación, no partiendo el trazo en la herramienta. La vista previa, el plano y la orden comparten evaluador; `PieceCutter` monta el plano sin leer el suelo; y un nodo en el pie de la rampa quedaría a 1,87 m del extremo con 0,5 m de altura, menos de los 2 m entre nodos.

## Criterios de aceptación
Datos de prueba: camino de tierra de 1,5 m (15°), llano exacto salvo que se diga otra cosa, y pasarela ya construida.
- [x] CA-H042-1: con el extremo a 1,00 m, un camino de 20 m desde su nodo es construible. Toma la cota del tablero en el nodo y baja a 15°: toca el suelo a 3,73 m (± 0,5 m, el paso de muestreo). Desde ahí sigue el terreno. *(Road_FromADeckOneMetreUp_RampsDownToTheGround)*
- [x] CA-H042-2: con el extremo a 0,50 m, a 2 m del nodo el perfil ya está en el suelo. *(Road_FromADeckHalfAMetreUp_IsOnTheGroundTwoMetresOn)*
- [x] CA-H042-3: con el extremo a 0,50 m y una ladera lateral del 5 %, es construible (el caso del usuario). *(Road_FromADeckOnASideSlope_IsBuildable)*
- [x] CA-H042-4: solo la rampa queda libre de `max_terrain_adjustment_m`. Pasado su pie, un lateral que incumple la regla 3 sigue sin ser construible. CA-13b (unión con otro camino a +0,75 m) no cambia. *(Road_PastTheFootOfTheRamp_KeepsToTheGround; CA-13b en TerrainFollowingProfileTests, sin tocar)*
- [x] CA-H042-5: con un límite de pendiente del jugador de 10°, la rampa de 1,00 m mide 5,67 m (± 0,5 m). *(Road_WithALimitOfThePlayer_RampsNoSteeper)*
- [x] CA-H042-6: si el suelo sube desde el extremo, la rampa sube con el mismo límite hasta tocarlo; si el extremo está a ras, no hay rampa. *(Road_WhereTheGroundClimbsFromTheEnd_RampsUpToIt, Road_FromADeckFlushWithTheGround_HasNoRamp)*
- [x] CA-H042-7: un camino de 3 m desde un extremo a 1,00 m no es construible. De momento, con `slope_too_steep`; el motivo propio es de la 042c. *(Road_ThatEndsBeforeTheGround_IsNotBuildable)*
- [x] CA-H042-8: entre dos extremos de pasarela, si las dos rampas no caben, el camino es una pendiente uniforme entre las dos cotas, y es construible si no pasa del máximo. *(Road_BetweenTwoDecks… (tres tests))*
- [x] CA-H042-9: el sentido del trazo no cambia el resultado (suelo → pasarela y pasarela → suelo). Vale igual si la pasarela va en el mismo plano. *(Road_DrawnTowardsTheDeck_IsTheSame, Road_FromAFootbridgeOfTheSamePlan_RampsAlike)*
- [x] CA-H042-10: construido el camino, comparte nodo con la pasarela y el encargo de terraformación lleva las cotas de la rampa. Con el extremo a 1,50 m, todos los pasos del suelo al tablero son transitables con `StepPassability` (CA-60b). *(Build_OfAnAccess_SharesTheNodeAndShapesAWalkableRamp)*
- [x] CA-H042-11: sin pasarelas, ningún plano cambia: día 1 12:00 con la semilla 1, `53c88b320adbd892`. *(SimCli --seed 1 --days 1, con río)*

## Fallo esperado
CA-H042-1: `Assert.Equal() Failure  Expected: Buildable  Actual: NotBuildable`, con `terrain_adjustment` entre los motivos. CA-H042-2: la cota a 2 m del nodo es 0,375 m y no 0 (hoy la diferencia se reparte en 8 m, `junction_ramp_m`).

## Archivos (5 de producción)
- `src/Simulation/Roads/AccessRamp.cs` (nuevo): la rampa, pura y en enteros.
- `src/Simulation/Roads/TerrainFollowingProfile.cs`: el perfil usa la rampa en los extremos que son de un tablero, y `HeightOnSection` también.
- `src/Simulation/Roads/RoadPlanElevation.cs` (nuevo): la clase sale de `TerrainFollowingProfile.cs` (488 líneas) en un `refactor(...)` previo. Aquí se decide qué extremos son de un tablero.
- `src/Simulation/Roads/RoadPlanRamps.cs` y `RoadPlanEvaluator.cs` (arreglo H2): la rampa de una unión empieza en el pie de la del tablero.

Tests: `tests/Simulation.Tests/Roads/AccessRampTests.cs`, `FootbridgeAccessTests.cs`, `FootbridgeAccessTests.Game.cs` y `FootbridgeAccessTests.Junctions.cs` (nuevos).
**Deuda que toca:** TD-481 (EXACTA, S): `PointAt` busca la cuerda en orden. Se paga aquí, en commit aparte.

## Decisiones propias
- [PREGUNTA: aplicada la recomendada] El tramo se guarda como «seguir el terreno»; la rampa sale de que su nodo es de una pasarela.
- [PREGUNTA: aplicada la recomendada] «Tocar el suelo» es la primera muestra del perfil a no más de un paso del límite, o la primera al otro lado de la rampa si el suelo la cruza (H1). Un extremo a un paso o menos del suelo ya lo toca: si el suelo sube desde ahí, la rampa sube como desde uno a ras. Con el extremo a ras no hay rampa, aunque el suelo se empine más adelante: eso es la regla 3 de siempre (`AccessRamp.Lay`).
- [PREGUNTA: aplicada la recomendada] El tramo no guarda el límite del jugador: al unir un camino a una rampa **aún sin terraformar**, su cota se lee con el máximo del tipo. Terraformada, se lee del suelo (`RoadPlanElevation.HeightOnSection`).
- [PREGUNTA: aplicada la recomendada] La rampa se para en la última muestra antes de la siguiente cota impuesta (nodo de la red en el trazo); si no la alcanza, `slope_too_steep` (H4). Con el nodo entre dos muestras se pierde hasta 0,5 m de recorrido. La rampa única entre dos pasarelas solo se da sin cotas en medio.
- [PREGUNTA: aplicada la recomendada] Solo los **extremos** de un tramo del plano salen en rampa; un tramo que pasa por el nodo de una pasarela sin terminar en él queda como antes (042d).
- [PREGUNTA: aplicada la recomendada] Con otro camino que cruza cerca, la rampa tiene que caber antes de la plataforma de la unión, que con caminos de 1,5 m llega a 2,75 m de su nodo (H2). Con el extremo a 1,00 m es construible desde 7 m; a 6 m no, aunque la revisión lo pedía: la plataforma empieza a 3,25 m y la rampa acaba a 3,73 m. Con 0,50 m, desde 5 m; con 0,66 m, desde 5,5 m.
- [PREGUNTA: aplicada la recomendada] Si la plataforma de una unión alcanza el extremo del tablero a otra cota, `ramp_too_steep` (resto de H4). El repaso pedía rechazar cualquier diferencia; se admite hasta un paso de muestreo al límite (0,134 m a 15°), el mismo margen con el que un extremo «ya toca el suelo». Sin él, un extremo a ras en terreno irregular no sería construible, porque el plano de la unión y el suelo difieren unos centímetros (`RoadPlanRamps.StepsOffDecks`). El margen es el mismo en el eje y en los dos bordes (H5): a ras y con 1,5 m de ancho, se admite hasta un 17 % de ladera lateral.
- El test de «suelo que sube» se cambió tras el rojo: su banco empezaba 1 m más allá de un extremo a ras, que según CA-H042-6 no lleva rampa. Ahora sube desde el propio extremo.

## Fuera de alcance
Hueco entre tablero y tierra y captura (042b); motivo propio (042c); varios caminos en un extremo (042d); rótulos (042e). Que los colonos lo recorran en partida espera a la rejilla de rutas (TD-498).

## Dependencias
Texto aprobado por el usuario y aplicado el 2026-12-30.

## Evidencias
**Fallo inicial**: `dotnet test tests/Simulation.Tests -m:1 --filter "FullyQualifiedName~AccessRampTests|FullyQualifiedName~FootbridgeAccessTests"`: 21 fallan, 3 pasan (lo que ya se cumplía: extremo a ras, pendiente uniforme por encima del máximo, mitad exacta).
```
Road_FromADeckOneMetreUp_RampsDownToTheGround        Expected: Not NotBuildable  Actual: NotBuildable (terrain_adjustment)
Road_FromADeckHalfAMetreUp_IsOnTheGroundTwoMetresOn  Expected: 0      Actual: 3750
HeightOnABuiltAccess_IsThatOfItsRamp                 Expected: 4641   Actual: 7500
Build_OfAnAccess_SharesTheNodeAndShapesAWalkableRamp Expected: ReasonCode 0  Actual: ReasonCode 1
AccessRampTests (7 casos)                            System.NotImplementedException
```
**Verde final**: build sin warnings; `dotnet format --verify-no-changes` limpio; rápidas `dotnet test TheGrass.sln --filter "Category!=Slow"`: 3 801 de Presentation y 11 724 de Simulation (1 omitido), 0 fallos; lentas de `Roads` en Release: 30 de 30; `SimCli --seed 1 --days 1`: 12:00 `53c88b320adbd892`, `data_hash` a901f7cf…. Después solo se quitaron cuatro `using` sin uso: build y formato otra vez limpios.
**Arreglos de la revisión, fallo inicial**: 12 de 42 fallan, entre ellos:
```
H1 Road_WhoseRampMeetsABank_IsNotBuildable(3)               Not found: "slope_too_steep"
H2 Road_ThatCrossesAnotherPastItsRamp_IsBuildable           Expected: Not NotBuildable  Actual: NotBuildable
H3 Road_FromADeckAlmostFlush_IsAsFreeOf…(1300)              Expected: Not NotBuildable  Actual: NotBuildable
H4 Road_WhoseRampDoesNotReachANodeBetweenTwoSamples_…       Not found: "slope_too_steep"
```
**Arreglos, verde final**: build sin warnings y `dotnet format` limpio; rápidas de la solución: 3 801 de Presentation y 11 744 de Simulation (1 omitido), 0 fallos; lentas de `Roads` en Release: 30 de 30; `SimCli --seed 1 --days 1`: 12:00 `53c88b320adbd892`, igual. Después solo se quitaron dos `using` sin uso: compila y pasan los 62 tests de rampas y accesos y las 3 lentas de uniones.
**Resto de H4, fallo inicial**: 8 de 44 fallan, todos de `Road_WhoseJunctionReachesTheDeckAtAnotherHeight_IsNotBuildable` (0,20, 0,50, 0,66 y −0,50 m; cruce de 2,0 a 2,7 m; los dos sentidos): `Not found: "ramp_too_steep"`, `Collection: ["joined_node"]`. A ras, a 0,13 m y a ras en ladera del 10 % ya eran construibles y lo siguen siendo.
**Resto de H4, verde final**: build sin warnings y `dotnet format` limpio; rápidas de la solución: 3 801 de Presentation y 11 757 de Simulation (1 omitido), 0 fallos; lentas de `Roads` en Release: 30 de 30; `SimCli --seed 1 --days 1`: 12:00 `53c88b320adbd892`, igual.
**H5, fallo inicial**: 13 de 59 fallan: los 7 casos de `Road_WhoseJunctionLeavesAStepAtAnEdgeOfTheDeck_IsNotBuildable` (a ras con lateral del ±25 %, a ±0,13 m con el 20 %), con `Not found: "ramp_too_steep"`, `Collection: ["joined_node"]`, y los 6 del barrido `StepOffADeck_OnAnySideSlope_IsAllowedUpToThatOfASample` (`Expected: True  Actual: False`): lateral de −25 a +25 %, extremo de −0,30 a +0,30 m, cruce a 2,0, 2,5 y 2,7 m, los dos sentidos (462 casos).
**H5, verde final**: build sin warnings y `dotnet format` limpio; rápidas de la solución: 3 801 de Presentation y 11 772 de Simulation (1 omitido), 0 fallos; lentas de `Roads` en Release: 30 de 30; `SimCli --seed 1 --days 1`: 12:00 `53c88b320adbd892`, igual.
**Deuda pagada**: TD-481, la parte de `PointAt` (búsqueda binaria, commit aparte); la altura sobre un tramo existente sigue rehaciendo su perfil.

## Revisión de código
Solo autorrevisión de la sesión sobre su diff (casos límite: extremo a ras, a un paso justo, rampa que no llega, los dos sentidos, pasarela del mismo plano, trazo sin longitud); sin hallazgos. Revisión independiente en `production/informes/revisiones/previa-r1156-rampa.md` (r1157): H1 a H4, corregidos en la rama con su test antes. Repaso (r1160): H1 a H3 cerrados; el resto de H4 se corrige después, con su test antes. Repaso (r1161): H4 cerrado; sale H5 (el escalón solo se medía en el eje), corregido con su test antes. Repaso (r1163): H5 cerrado, APROBADA.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: 2027-01-01: el usuario da por buena la captura de la rampa; el monticulo rojizo del relleno se ajusta mas adelante.
