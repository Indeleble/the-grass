# Historia 031: El agua pasa entre una zanja excavada y una acequia (tests de cruce)

> **Épica**: obras-hidraulicas (`production/epics/obras-hidraulicas.md`), «Previsto a petición del usuario (2026-12-29)»
> **Estado**: Hecha (2027-01-01)
> **Capa**: Núcleo
> **Tipo**: Integración (tests de cruce; sin código de producción)
> **Estimación**: M
> **Rama**: `sesion/r1238-031-032`
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-31 (r1215: criterios revisados contra el código, con las 040, 041, 046 y 052 integradas); 2026-12-29 (r1141: el extremo junto a la zanja desagua; r1137: rehecha con la regla nueva de la toma; r1133: creada)

## Contexto
**Origen**: petición del usuario (2026-12-29). El jugador excava zanjas de 2 m (terraformación: baja la celda) y traza acequias (canal en las caras: no la baja). Nadie ha comprobado con agua el paso de una a otra. Va antes de la 016, que las pone juntas en manos del jugador. Práctica 5 de épica (`.claude/rules/sesiones.md`).
**Regla nueva** (usuario, 2026-12-29): el hondo se mide desde el terreno de la orilla y solo entra agua si la de la zanja supera el fondo de la acequia en la boca. La ficha anterior medía desde el fondo de la zanja; sus criterios y su pregunta sobre el límite de hondura ya no valen. Cuentas: [propuesta](../../../docs/30-investigacion/toma-y-tamano-de-acequias-2026-12-29.md), §2 y «Aplicación y correcciones».
**Especificación**: `agua/obras-hidraulicas` (aprobada), reglas 2, 3 y 9, F1; casos límite 1 a 3 y 20 a 24.
**Pruebas**: CA-10, CA-49, CA-51, CA-52 (la parte del agua; el corte del trazo ya lo prueba la 041) y CA-60.
**Requisitos**: TR-agua-015, TR-ohid-001.
**ADR**: ADR-0020 (aprobado), D1, D2, «Criterios de validación» 2 y nota del 2026-12-29; ADR-0001 (aprobado), D3 y D4.
**Ensamblados**: ninguno de producción; tests de Simulation y WaterGpu · **APIs de Godot**: las del arnés

### Qué hay (leído en el código, `dfb1ca3f1`)
- La 037 prueba la boca en caras sueltas y en un caso; la 038, su paridad. Aquí se prueban las obras **enteras**, construidas con `ditches.build` (versión 3: una orden con uno o varios trazos, 052), con la zanja excavada y el agua de las dos.
- Sin boca entre las dos (zanja excavada después, junto al extremo), la 046 abre el extremo si el fondo de la zanja queda por debajo de la solera. Si no, el agua solo pasa por encima del terreno (`SurfaceFlux.DepthUnits`).
- **Qué es hueco para el trazo** (041, regla del usuario del 2026-12-31): una zanja excavada o el cauce **mientras no se rellene**, sin mirar alturas. Con cualquier relleno es terreno y la acequia sigue por ella. Aquí los trazos se dan ya cortados; el corte es de los tests de la 041.
- `ChannelMouthTests` (037) ya prueba la boca con la zanja de una celda y su nivel fijo, y `DitchOpenEndsTests` (046) el extremo abierto en acequias cortas. Lo nuevo aquí: la orden de verdad, la zanja de 20 m que sube y baja, y los dos sentidos encadenados.
- Base de los tests: `ChannelTestSolver`, `PlannedByTheGame` (en `ChannelMouthTests.cs`: los subpasos del juego, con lo de la 051) y `ChannelNarrowBackwater`; en la GPU, `ChannelWaterMaps` y `Parity`. Los montajes `MouthRig`, `Rig` (046) y `Game` (`BuildDitchTests`) no unen orden, terreno y agua: hace falta uno que lo haga, común con la 032.
- Abierto, y no bloquea: el caudal que entra de un depósito sin aporte depende de los subpasos ([049](historia-049-la-difusion-y-los-subpasos-en-las-acequias.md)). Por eso los criterios de caudal llevan aporte.

## Escenario común
Terreno a 10,00 m. Zanja de 1 × 10 celdas (20 m) y 1 m de hondo (fondo a 9,00). Acequia recta de 100 m y 0,5 m de ancho, alineada con ella, con boca. Dos variantes: **llana** (terreno llano, pendiente 0, la de por defecto) e **inclinada** (terreno y acequia con pendiente 0,01; la zanja y su terreno siguen llanos, fondo horizontal a 9,00). Pasos de 2 s, como `MouthRig`, con los subpasos del planificador.
**Referencia**: la misma acequia sola, medida en el mismo test, con el aporte en su cabecera y salida libre en su última celda. **Régimen**: el caudal cambia menos del 1 % en media hora.

## Criterios de aceptación
- [x] **A. La zanja da agua solo si llega al fondo de la acequia.** Zanja con 0,5 m de agua (superficie a 9,50), sin aporte, variante llana, 1 h. Con hondo 0,30 y 0,50: **0 unidades** en la acequia. Con 0,51: entra agua, y el nivel medio de la zanja no baja nunca de 9,49. — `ABedAtOrAboveTheWaterOfTheTrench_TakesNothing`, `ABedACentimetreUnderTheWater_TakesIt_AndTheTrenchStays`
- [x] **A con aporte**: hondo 0,60 y 0,03 m³/s en el extremo cerrado de la zanja. El nivel de la zanja sube hasta que la acequia se lo lleva todo: en régimen, caudal a 50 m de 0,03 m³/s ± 5 % y altura allí, la de la referencia ± 10 %. En llano, la altura en la boca es de unos 0,29 m, y la zanja queda a unos 9,69; en la inclinada, unos 0,12 m y 9,52 (curva de `ChannelNarrowBackwater`). Las dos variantes. — `AFedTrench_RisesUntilTheDitchTakesItAll` (0,5 × 0,6)
- [x] **E. La acequia vierte en la zanja**: hondo 0,3, aporte en la cabecera (0,03 m³/s la inclinada; 0,015 la llana, que con 0,03 iría llena hasta el borde), zanja con salida que la mantiene a 0,3 m de agua. La última solera queda a 9,70 en la variante llana. El agua cae 0,40 m y **no remansa**: caudal y altura a 50 m, los de la referencia, ± 5 % y ± 10 %. Las dos variantes. — `ADitchThatFallsIntoATrench_DoesNotBackUp` (0,5 × 0,3), `WaterThatFallsIntoTheTrench_DoesNotFeelHowFarBelowTheBedItIs`
- [x] **E con la zanja llena**: al cerrar la salida, la zanja sube. Por debajo de la solera, la altura a 50 m no cambia (± 2 mm). Con la zanja a 9,90, la superficie en la última celda de la acequia es 9,90 ± 1 cm. — `AFillingTrench_IsFeltOnlyAboveTheBed`
- [x] **F. Cruce**: dos acequias de hondo 0,3 a los lados de la zanja, como las deja la 041: una orden con dos trazos, cada uno con su boca (variante llana, 0,015 m³/s). La primera vierte; la segunda recibe **0 unidades** hasta que la zanja tiene 0,70 m (28 m³), y después lleva el aporte ± 5 %. — `TheDitchBeyondATrench_GetsNothingUntilTheTrenchIsFullToItsBed`
- [x] **Nivel sin escalones hacia arriba**: en régimen, la superficie libre nunca sube más de 5 mm de una celda a la siguiente en el sentido del agua, tampoco en la boca (la tolerancia de `ChannelMouthTests`). — en las dos pruebas de régimen; en E se salta la celda del aporte
- [x] **Desborde**: variante llana, acequia de 60 m y hondo 0,3 que vierte en la zanja sin salida, 0,015 m³/s durante 1,5 h (81 m³ para unos 49 de hueco). No hay agua en ninguna celda sin zanja ni acequia mientras ninguna celda de las dos pasa de 9,97 (los 3 cm de `PluggedEnd_…`; rebosa antes por la cabecera, unos 1 cm más alta que la zanja); al final sí, y las celdas de la zanja tienen el mismo nivel ± 1 cm. — `WithoutExit_NothingLeavesTheTrenchAndTheDitchUntilTheyAreFull`
- [x] **Zanja junto al extremo, sin boca** (usuario, 2026-12-29: desagua hacia cualquier agujero): la acequia, de hondo 0,3 y a medio llenar, acaba en la celda de al lado de la zanja. Vierte en ella a 9,70 y da, en régimen, el mismo caudal ± 5 % y la misma altura a 50 m ± 10 % que la misma acequia con boca (variante llana, 0,015 m³/s). Con una celda de tierra entre el extremo y la zanja no pasa **ni una unidad** hasta que rebosa. — `AnEndBesideATrench_PoursIntoItAsAMouthDoes`, `AnEndWithACellOfGroundToTheTrench_GivesItNothingUntilItOverflows`
- [x] **Hondonada natural** (caso F bis): con hondo 0,3 y una hondonada de 0,4 m a mitad de trazo, la solera baja con ella y no vuelve a subir: variante llana, 0,015 m³/s en cabecera, salida libre; a la salida corta 0,70 m; en régimen, caudal al final ± 5 % del aporte y sin agua fuera de las celdas de la acequia. — `ABedThatGoesDownWithAHollow_DoesNotComeUp_AndStillCarries`
- [x] **Zanja a medio rellenar** (regla de la 041): la acequia, de hondo 0,3, cruza de lado a lado la zanja por una celda rellenada de 9,00 a 9,50; las demás siguen a 9,00 y secas. Es una sola acequia: su solera baja a 9,20 en esa celda y no vuelve a subir. Variante llana, 0,015 m³/s: **0 unidades** en el resto de la zanja y, en régimen, caudal al final ± 5 % del aporte. — `ACellOfTheTrenchHalfFilled_TakesTheDitchAcross_WithoutGivingWaterToTheTrench`
- [x] En todos los casos: balance de masa **exacto, a la unidad**, 0 celdas negativas y mismo hash con 1 y 16 hilos (en un caso por sentido). — `AssertBalance` en todos; `TheWaterOfATrenchAndADitch_IsTheSameWithOneAndSixteenThreads`
- [x] **GPU**: `channel-water-trench-out` (A con aporte, llana) y `channel-water-trench-in` (E, inclinada), con las condiciones de paridad de `channel-water-straight0`. — arnés, los dos PASS
- [x] Un caso por sentido con 1 m de ancho, 0,5 de hondo y 0,06 m³/s (inclinada), y otro con 0,2 × 0,3 m y 0,005 m³/s (llana), con las mismas tolerancias. — `TheWideSlopingDitch_IsAsDeepAsAloneWithTheSubstepsOfTheGame` (1 m, sin `Skip` desde la 054) y los casos de 0,2 m de A y E
- [x] **Dos balsas a nivel** (usuario, 2026-12-31: el agua decide su sentido): acequia de 100 m y hondo 0,5 entre dos balsas de 40 m² a 9,90 y 9,60. Se igualan y, al echar 9 m³ en la segunda, el agua vuelve a la primera. — `TwoPonds_LevelOut_AndTheWaterComesBackWhenTheSecondIsFilled`

## Si un criterio no se cumple
No se ajusta la tolerancia. El fallo se anota con su medida y se arregla en la misma rama, con su test antes, si cabe en 5 archivos (candidatos: `DitchCells.cs`, `DitchLevel.cs`, `ChannelFlux.cs` y `water_step.glsl`; la gemela y la GPU, a la vez). Si obliga a cambiar la fórmula de ADR-0020 D1, la sesión para y lo dice.

## Archivos
Producción: 0 (≤ 5).
Tests: `tests/Simulation.Tests/Water/TrenchAndDitchTests.cs` (nuevo, `Slow` si pasa de 10 s), `Water/BuiltDitchRig.cs` (nuevo: orden, terreno y gemela; lo reutiliza la 032), `tests/WaterGpu.Harness/ChannelWaterMaps.cs` y `ChannelWaterCases.cs`.

## Fuera de alcance
- Uniones de 3 o más caras con canal ([032](historia-032-uniones-de-acequias-con-agua.md)).
- Recortar y partir el trazo ([041](historia-041-recortar-en-la-boca-y-partir-al-cruzar.md)).
- El río del valle con y sin toma: criterio de la [040](historia-040-construir-acequia-con-tamano-y-toma.md).
- Infiltración ([033](historia-033-infiltracion-desde-la-acequia.md)), compuertas y conductos.
- El aspecto del encuentro (017e a 017i).

## Deuda
- `comprobar-deuda.ps1 -Archivos` con los archivos de producción que se toquen, si hay arreglo.

## Qué cambia en el hash, la huella y el soak
Nada, salvo que haga falta un arreglo; entonces, solo con acequias.

## Dependencias
- Depende de: 040 (y por ella, 036, 037 y 038), 046 y 052: todas integradas.
- Desbloquea: 016.
- En serie con: 032, que va después (comparten el montaje y los dos archivos del arnés).

## Evidencias
**Tipo**: Integración · **Exigido**: tests y arnés en verde. Como no hay implementación, se rompe el código a propósito y se anota qué test cae y con qué aserción: (a) la solera de la boca, medida desde la celda de la zanja; (b) el fondo de la zanja por encima de la celda; (c) la caída sin límite de pendiente. Las roturas no se dejan en ningún commit.
**Fallo inicial** (sin implementación: tres roturas a propósito, ninguna en un commit; `dotnet test tests/Simulation.Tests -c Release --filter "FullyQualifiedName~TrenchAndDitchTests"`):
- (a) solera de la boca medida desde la celda de la zanja (`BuildDitchHandler.CheckMouth`): 15 fallos de 23. `ABedAtOrAboveTheWaterOfTheTrench_TakesNothing`: `Assert.Equal() Expected: 0 Actual: 9170`; E llana: `Expected: 9,7 Actual: 8,7`.
- (b) el fondo de la zanja puede quedar por encima de la celda (`DitchCells.Update`): 3 fallos. `Expected: 0 Actual: 2062`; `AFillingTrench_…`: `Range (9,89 - 9,91) Actual: 10,05`.
- (c) la caída sin límite de pendiente (`ChannelFlux.SurfaceSeenFrom`): con los primeros tests no caía ninguno; se añadió `WaterThatFallsIntoTheTrench_…`, que falla: `Assert.Equal() Collections differ: [1922, 1948, …] / [1925, 1952, …]`.

**Verde final** (mismo comando): 23 pasan, 1 teoría omitida (el defecto; dos casos). Arnés `channel-water-trench-out`, `channel-water-trench-in` y `channel-water-straight0`: PASS (IoU 1,00000; mayor diferencia 3, 2 y 5 unidades). **Con la [054](historia-054-los-subpasos-y-la-velocidad-del-agua.md)** (2026-12-31) pasan los 25, ninguno omitido.

| Caso | L/s (referencia) | Altura a 50 m, m (referencia) | Otros |
|---|---|---|---|
| A llana 0,5 × 0,6 | 30 (30) | 0,233 (0,234) | zanja 9,683; boca 0,283 |
| A inclinada 0,5 × 0,6 | 30 (30) | 0,114 (0,120) | zanja 9,509; boca 0,115 |
| E llana 0,5 × 0,3 | 15 (15) | 0,162 (0,163) | última solera 9,70 |
| E inclinada 0,5 × 0,3 | 30 (30) | 0,115 (0,120) | |
| A llana 0,2 × 0,3 | 4,99 (5) | 0,171 (0,171) | 3 h hasta régimen; zanja 9,909 |
| E llana 0,2 × 0,3 | 5 (5) | 0,170 (0,171) | |
| 1 m, inclinada, los dos sentidos | 60 (60) | 0,106 (0,120; con 8 subpasos en la referencia, 0,106) | |
| Sin boca junto a la zanja | 15 (15) | 0,162 (0,162) | |

Cruce: la zanja pasa de 9,70 a los 2078 s y la segunda lleva 15 L/s. Desborde: primera unidad fuera con las celdas a 10,001 m; zanja entre 10,009 y 10,009. Con una celda de tierra: primera unidad en la zanja con la acequia a 10,005 m. Balsas: igualadas a los 402 s en 9,655 m (la acequia guarda unos 8 m³); tras llenar, 9,725 en las dos y 4,5 m³ de vuelta; salpican 3,2 L al entrar en la acequia seca.

**Defecto encontrado (arreglado en la 054; las tablas de aquí son de antes)**: la altura de una acequia inclinada depende de los subpasos. El planificador cuenta la onda y no la velocidad del agua; cuando `v · Δt / L` pasa de 1/4, el tope del cuarto del donante (`ChannelFlux`) sujeta el caudal y el agua se acumula. El caudal de régimen no cambia; la altura sí. Medido (pendiente 0,01, 100 m):

| Paso y subpasos | 0,5 m, 30 L/s | 1 m, 60 L/s |
|---|---|---|
| 2 s, N = 2 (planificador) | 0,120 | 0,120 |
| 2 s, N = 3, 4 y 8 | 0,114 a 0,115 | 0,106 |
| 60 s, N = 52 (planificador, paso del juego) | **0,139** | **0,139** |
| 60 s, N = 60 | 0,120 | 0,120 |
| 60 s, N = 120 | 0,115 | 0,106 |

En el paso del juego la acequia va un 21 % (0,5 m) o un 31 % (1 m) más llena de lo que da su caudal. Es distinto de la [049](historia-049-la-difusion-y-los-subpasos-en-las-acequias.md) (difusión θ). Va en la [054](historia-054-los-subpasos-y-la-velocidad-del-agua.md), ya implementada. Las referencias inclinadas de esta historia (0,120) están afectadas; las de 0,5 m entran en el ± 10 %.

**Ojo al montar pruebas**: el planificador solo cuenta las caras que le traen las entradas. Un montaje que meta los canales directamente en el solver debe repetirlos en la primera entrada (lo hace `BuiltDitchRig`); sin eso, elige pocos subpasos y la acequia oscila y rebosa.

**Decisiones propias**: una sola geometría para A y E (trazo de la celda 10 a la 60, zanja a un lado u otro); el aporte entra subpaso a subpaso; los casos de cruce usan 50 m por acequia; la hondonada ocupa 5 celdas de todo el ancho; balsas de 1 × 10 celdas.

## Revisión de código
Sin revisión propia: la sesión es de solo tests y va sin subagentes. Pendiente de la revisión independiente antes de integrar.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A sin arreglos)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado.

## Notas de cierre
**Cerrada**: 2027-01-01 (cierre en lote) · **Evidencias**: 2027-01-01-bateria-b.md (commit 83dfdbe29), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: Cierre en lote del 2027-01-01: el usuario acepta las decisiones propias (trazado, huecos, plano que cambia, sentido, a nivel, escalon al continuar, cambio de ancho u hondo). El sentido del agua es reversible (regla 3). 017h aceptada por ahora.
