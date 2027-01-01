# Historia 059: El río no sube a sus orillas ni se frena en los recodos

> **Épica**: hidrologia · **Estado**: Implementada · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
> **Origen**: bug visto por el usuario jugando (2026-12-28, semilla `development`): zanjas sin conexión con el río se llenan de agua. Diagnóstico: sesión r1065
> **Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobada), reglas 1 y 2 · **ADR**: ADR-0001, notas del 2026-12-04 y 2026-12-12; `agua-nucleo.md` §3
> **Cambia la simulación**: sí, el hash del agua desde el primer paso.

## Causa
El agua es de verdad y viene del río; no la inventa la vista. En primavera el río se sale de su cauce y cubre el lecho seco con una película de unos 2-3 cm, por debajo de los 5 cm que se dibujan (`visible_min_depth_m`). La zanja la recoge hasta que se ve.

El río se sale por un defecto del solver, no por el caudal ni por el cauce. La difusión θ mezcla el caudal de cada cara con el de las dos vecinas en la misma dirección, aunque una sea el cauce y la otra la orilla. El cauce es una escalera de celdas, así que pasa en cada recodo, con dos efectos:
1. **Frena el río**: la cara del cauce se mezcla con la de la orilla, casi parada, y el nivel sube.
2. **Sube agua a la orilla**: si la orilla está mojada, su cara recibe parte del empuje del río y saca agua del cauce aunque su superficie esté por debajo del borde.

## Medidas (gemela de CPU, Release; medidores desechables, ya borrados)
**Zanja de 16 × 40 m y 1 m de hondo, a 12 m del cauce, valle `development`, sin lluvia:**

| | Hoy | Con la regla provisional |
|---|---|---|
| Agua en la zanja a 12 m | 0 en el paso 300; 0,61 m en el 780 (13 h de juego) | 0 en el paso 1.600 |
| Agua en la zanja a 40 m | 1 cm en el paso 780 | 0 en el paso 1.600 |
| Lámina mediana del cauce (orillas de 0,50 m) | 0,51 m (r710) | 0,47 m |
| Agua total del valle | 22.158 m³ (paso 780) | 9.651 m³ (paso 1.600) |

- Sin río (caudal 0) las zanjas quedan secas y no hay agua fuera del cauce: toda viene de él. Ninguna infracción de conservación en el barrido de caudales (0, 25 y 50 %).
- Con el 25 % del caudal el río **también** se sale y la zanja a 12 m llega a 5,7 cm en el paso 1.200: bajar el caudal no lo arregla.
- El cauce está bien generado (3 semillas): continuo por caras, orillas de 0,5 m, pendiente ~0,00065.
- Quitando solo el freno (efecto 1), el cauce baja a 0,41 m pero siguen saliendo unos 15.700 L/s por encima de orillas más altas que el agua, y la zanja se llena. Quitando los dos, salen 81 L/s.
- Recién excavada, la zanja está seca; se llena cuando le llega la película. Encaja con lo que vio el usuario (vacías al excavar, llenas al poco). Excavar en pausa no se ha probado: por lectura, la orden solo cambia la cota del lecho y se aplica en el paso siguiente.

**No comprobado:** la GPU no se ha ejecutado. Su núcleo (`water_step.glsl`, `neighbour_flow`) tiene la misma fórmula y el usuario lo vio con ella.

## Decisiones (usuario, 2026-12-28)
1. **Opción A** (mezclar solo caras con lámina parecida): implementada y descartada, porque vaciaba el agua quieta (`FullBasin_…`: 59.174 de 60.000).
2. **Spike corto** (`prototypes/spike-difusion-recodos/INFORME.md`): cinco reglas; ninguna cumplía todo contra la 2D de 0,5 m.
3. **La tormenta y la recesión se juzgan contra la 2D de 2 m, y se implementa K2.** Se acepta que, tras una lluvia fuerte, el agua del cauce y la llanura se vaya antes que en el cálculo de 0,5 m. Los charcos de las hondonadas se conservan.

**K2:** la difusión iguala lo que ganan o pierden las dos celdas de la cara, en vez de igualar los caudales. Un río estable no gana ni pierde agua en ninguna celda, tampoco en un recodo, así que no se frena. Además, nunca saca agua de una celda cuya superficie no pasa del lecho de la otra.

## Comparación GPU–gemela en `twin-006` y `twin-013`
**Decisión del usuario (2026-12-28):** los dos casos se juzgan en un mapa más grande, con más de 350 casillas con agua y la misma IoU ≥ 0,997 de ADR-0001; el mapa pequeño se queda, comparado casilla por casilla. En 32 × 32 celdas, una sola casilla que difiera ya baja de 0,997.

| Caso | Mapa | Casillas mojadas (máximo) | IoU mínima (umbral) | Mayor diferencia en una casilla (límite) |
|---|---|---|---|---|
| `twin-006` | 256 × 256 | 4.047 | 0,99866 (0,997), en los 60 pasos | 199, dato |
| `twin-006` | 32 × 32 | 70 | 1,00000, dato | ≤ 5 hasta el paso 23 (10); 74 después (100) |
| `twin-013` | 256 × 256 | 1.258 | 0,99753 (0,997; 0,99 con el muro) | 11 hasta el paso 29 (20); 6.522 al levantar el muro, dato |
| `twin-013` | 32 × 32 | 58 | 0,96154, dato | ≤ 6 hasta el paso 50 (10); 36 después (50) |

- **El mapa grande es el pequeño ampliado:** mismas pendientes y misma lluvia; en el río, la entrada crece con el lado (3 filas × 8, 25 para quedar centrada).
- **El margen de `twin-013` es estrecho y depende del caudal.** El valle es simétrico, así que las casillas cruzan el umbral de dos en dos: para que dos quepan en el 0,3 % hacen falta **667**, y eso exigen los dos casos (`WidestAtLeast`; la decisión de «más de 350» contaba con una sola casilla). Con 9 filas de entrada, IoU 1,00000. Con 17 sale 0,99516 en un paso (411 mojadas, dos casillas de 2.000 frente a 2.001 unidades); no se anotó cuál: bajo el umbral de 0,997, salvo que caiga entre el 30 y el 49 (muro puesto, umbral 0,99), donde cumpliría. Con 33 **no cumple** solo en el 30, con 0,97737, por la causa de abajo; el 0,99667 del 39 cumple, porque con el muro puesto el umbral es 0,99.
- **Límites por casilla (propios, ajustados a lo medido):** 10 unidades (0,25 mm) donde los subpasos bastan; el paso 2 del `twin-006` pequeño se corre con el doble de subpasos y los cumple. Últimas películas: 100 desde el paso 24 de `twin-006` (mide 74; la gemela contra sí misma da hasta 90) y 50 desde el 51 de `twin-013` (mide 36). En el mapa grande de `twin-013`, 20 hasta el paso 29: se midieron 11 en los pasos 22 y 23 (decisión de la principal, 2026-12-28; comprobación añadida). `[PREGUNTA: aplicada la recomendada; ADR-0001 no fija ninguna diferencia por casilla]`.

**Causa de la casilla de `twin-006` que difería 188 unidades: faltan subpasos en ese paso.** Los subpasos se planifican con el agua del resumen anterior. El paso 2 empieza casi seco, con 23, y acaba con 20 cm de agua en la vaguada; el siguiente ya pide 72. El agua oscila en **las dos** versiones (una misma casilla pasa por 407, 4.814 y 6.780 unidades en subpasos seguidos) y un redondeo de 2 unidades en el primer subpaso crece hasta 188 en el último. Con el doble de subpasos en ese paso, la diferencia es de 5, y así se compara. Es la misma causa del paso 30 con 33 filas, al subir el muro: con el doble de subpasos, IoU 1,00000. No lo trae K2: sin difusión el caso de 33 filas sale peor (0,95009).

**Consecuencia para el juego (anterior a esta historia, sin arreglar aquí):** el juego planifica con el resumen de 8 pasos antes, así que una tormenta sobre suelo seco o un muro levantado en el río pueden dar pasos con oscilaciones. El balance de agua sigue exacto. No se ha medido en una partida. Lo recoge la [historia 060](historia-060-los-subpasos-no-llegan-tarde.md), igual que la energía de los depósitos hondos de abajo.

## Medidas con K2
**Valle `development`, un día (1.440 pasos), zanja a 12 m del cauce.** Orillas de 0,498 m; fuera del cauce no cuenta la charca:

| | Lámina mediana del cauce | Fuera del cauce, 1-5 cm | Sale del cauce a la orilla | Cuesta arriba | Zanja |
|---|---|---|---|---|---|
| Caudal base, paso 720 | 0,411 m | 1,15 ha | 0 L/s | 0 | seca |
| Caudal base, paso 1.440 | 0,411 m | 1,15 ha | 0 L/s | 0 | seca |
| Crecida (× 1,66), paso 360 | 0,499 m | 12,74 ha | 1.055 L/s | 0 | seca |
| Crecida, paso 720 | 0,509 m | 25,49 ha | 2.172 L/s | 0 | 55 m³ |
| Crecida, paso 1.440 | 0,510 m | 30,85 ha | 2.539 L/s | 0 | 330 m³ |

En la crecida el río **desborda por caudal**, no por el defecto, y la superficie se estabiliza en unas 31 ha. Las zanjas cercanas sin conexión se mojarán cada primavera; si no se quiere, es otra decisión, de caudal o de cauce.

**Tormenta y recesión contra la 2D de 2 m** (banco de S-7g en CPU, valle de 1 km):

| | Umbral | Regla anterior | K2 |
|---|---|---|---|
| Hidrograma, IoU en la meseta | ≥ 0,9 | 0,927 | 1,000 |
| Hidrograma, IoU tras la recesión | ≥ 0,78 | 0,544 | 0,998 |
| Hidrograma, error del pico | ≤ 5 % | 0,2 % | < 0,1 % |
| Tormenta, IoU a 1 h | ≥ 0,9 | 0,869 | 0,984 |
| Tormenta, agua a las 3 h | ± 11 % | +105 % | −0,6 % |
| Tormenta, error máximo del pico | dato | 11,9 % | 5,7 % |

Contra la 2D de 0,5 m, K2 da 0,928 en la meseta, pero 0,429 tras la recesión, ≤ 0,824 en la tormenta y −57 % de agua.

**Embalses hondos de S-7f y S-7g** (banco de canales, `factor_cfl_2d` 0,7):

| | Criterio | Regla anterior | K2 |
|---|---|---|---|
| Oscilación, DQ / DA / DA-2m / DA-0,3m | ≤ 5 mm | 1,2 / 1,1 / 0,9 / 1,7 | 0,6 / 1,8 / 1,1 / 2,8 |
| Energía, última hora entre segunda, mismos casos | ≤ 1 | **1,072** / **1,016** / **1,011** / 0,997 | **1,058** / **1,008** / 0,955 / **1,025** |
| Oscilación, DA-0,1m | dato | 4,4 mm | 5,8 mm |
| C3KF, t50 | 44,5-74,2 min | 59,0 | 59,2 |
| GR a media apertura, caudal / subida | 0,0285-0,0314 m³/s; 0,017-0,033 m | 0,0298; 0,025 | 0,0298; 0,025 |

- La energía pasa de 1 en tres de los cuatro depósitos **con las dos reglas**. S-7f la cumplía con `factor_cfl_2d` 0,8; el cambio a 0,7 es de la historia 031. La oscilación sigue por debajo de 3 mm. No es un criterio de esta historia, pero K2 no lo arregla y DA-0,3m pasa a incumplirlo.
- Balance 0, ninguna celda negativa, 0 topes en los depósitos y mismo hash con 1 y 16 hilos.
- En la GPU, un estanque de 8 m se calma hasta 28 unidades (0,7 mm; se admiten 5 mm).

**Coste por paso** (dato; mismo estado y subpasos, K2 y `main` alternadas):

| | Regla anterior | K2 |
|---|---|---|
| CPU, valle a los 180 pasos, 191 subpasos (mediana de 10, dos rondas) | 154 y 154 ms | 176 y 159 ms (+3 a +15 %) |
| GPU, embalse de 30 m a 4 km, 865 subpasos (dos rondas) | 1.079 y 1.082 ms | 1.078 y 1.078 ms |

## Umbral de dibujo (decisión del usuario, 2026-12-28)
El agua se dibuja desde 1 cm: dato propio `drawn_min_depth_m` en `data/game/water_view/`, de presentación y fuera del hash. `visible_min_depth_m` sigue en 0,05 y ya no lo lee el dibujo. El borde sigue fundiéndose en los 5 cm siguientes, así que una película de 2-3 cm es un velo tenue.

**Captura** (semilla por defecto, día 4, 15:00): el velo se ve en la llanura junto al lago del sur, sin parches. Desde lejos el río aparece cortado en un tramo recto; de cerca está entero. Pasa igual con el umbral a 5 cm, así que es anterior; la explicación probable, sin comprobar, es que el terreno lejano simplificado tapa el cauce estrecho. Lo confirma y arregla la [historia 045 de render](../render-del-terreno-y-camara/historia-045-el-rio-no-se-corta-de-lejos.md).

**Qué debe mirar el usuario:** la llanura junto al río en una crecida de primavera, de cerca y de lejos, y si el velo molesta.

## Repaso de lo que contaba con la película
- **Herramientas 087**: `TrenchFromTheRiverTests` pasaba gracias al defecto. En la semilla `1` su zanja vuelve a cruzar un meandro; el tramo bajo agua no se excava y el extremo queda tras una orilla 0,47 m por encima del agua, que solo se mojaba porque el río trepaba. La parte conectada se llena (634 mm). Corregida la elección de orilla del test (la zanja no vuelve a cruzar el agua), sin tocar lo que exige. **Consecuencia para el jugador:** una zanja que cruza el río queda cortada en ese tramo.
- El mismo test podía acabar, sin llegar a su aserción, con «The photo of step 1080 … is not published». **Arreglado:** con un montón en el agua, la partida pide su lámina cada 8 pasos; la petición del test le cambiaba la fase y una quedaba en vuelo al cerrar el día. El test lee ahora el agua del solver, sin pedir láminas. En la partida no hay otro que las pida además de los montones y el cierre.
- **Vegetación 038 y 039**: sus criterios no cambian. La hierba bebe solo de agua de 5 cm o más (`visible_min_depth_m`) y la película no llegaba. Sí cambia un dato de la 038: el río de primavera lleva unos 46 cm de mediana (medido), no los 35 estimados. La medida de la ribera del río real (039) debe hacerse después de esta historia.

## Texto propuesto (principal, modo admin)
La prueba ya cumple: se puede aplicar.

**ADR-0001, nota nueva:** «**2026-12-28 (admin, decisión del usuario; historia hidrología 059; sin cambiar el texto anterior).** Precisa y corrige la nota del 2026-12-04.
1. **Difusión θ.** El numerador del caudal de superficie pasa a `q + (1 − θ)·e − g·h·Δt·S`, con `e = ((q_ant − L(A)) + (q_sig + L(B)))/2 − q`. A y B son las celdas de la cara y `L(X)` es lo que sale menos lo que entra en X por sus dos caras transversales, con caudales viejos. En el borde, el término de la vecina que falta es `q`. `e` es 0 si empuja desde una celda cuya superficie no pasa del lecho de la otra. En una dimensión es la θ de antes. Con la mezcla anterior, el río se frenaba en cada recodo y su empuje subía agua a orillas más altas que él. `theta_difusion` sigue en 0,9.
2. **Validación.** La tormenta en un paso (IoU a 1 h ≥ 0,9; agua a las 3 h ± 11 %; el pico, dato) y la recesión del hidrograma (IoU ≥ 0,78) se juzgan contra la **2D de 2 m en coma flotante, sin difusión**. La meseta y el pico del hidrograma siguen contra la 2D de 0,5 m (IoU ≥ 0,9 y ≤ 5 %): K2 da 0,928 y 0,2 %, así que ya no hace falta aceptar 0,86. Se acepta que, tras una lluvia fuerte, el agua del cauce y la llanura se vaya antes que con celdas de 0,5 m.
3. **Corrección de la causa.** El punto 2 de aquella nota dice que la oscilación de los enteros vacía «depósitos, charcos y vaguadas», y su «Validación», que `int` pierde el 57 % del agua por ella. En la tormenta no es así: a 2 m, el cálculo en coma flotante acaba con la misma agua que el de enteros (2.257 y 2.246 m³), y los charcos conservan la suya (511 m³). La diferencia con 0,5 m sale del tamaño de celda. La oscilación en depósitos hondos sí es real.
4. **Comparación GPU–gemela.** Los umbrales no cambian (IoU ≥ 0,997 en hidrograma y lluvia, ≥ 0,99 con obstáculos). Se juzgan en mapas con al menos 667 casillas por encima de 5 cm: en un valle simétrico cruzan el umbral de dos en dos, y con menos, dos casillas deciden. En los mapas pequeños se compara la diferencia por casilla: 0,25 mm donde los subpasos bastan, y 2,5 mm o menos en las últimas películas. Los subpasos salen de un resumen anterior, así que el primer paso de una lluvia sobre suelo seco o de un muro nuevo puede ir corto y oscilar en las dos versiones.»

**`agua-nucleo.md` §3, `step_fused`, párrafo «Difusión θ»:** «**Difusión θ en la superficie (notas de ADR-0001 del 2026-12-04 y del 2026-12-28):** el numerador del caudal de superficie es `q + (1 − θ)·e − g·h·Δt·S`, con `e = ((q_ant − L(A)) + (q_sig + L(B)))/2 − q` y `theta_difusion` = 0,9 en `data/`. `q_ant` y `q_sig` son los caudales viejos de las caras vecinas en la misma dirección (en el borde, el término entero es `q`); `L(X)` es lo que sale menos lo que entra en la celda X por sus dos caras transversales. `e` = 0 si empuja desde una celda cuya superficie no pasa del lecho de la otra. Son seis lecturas más de `q` por cara, solo con θ < 1; `th_h` no se usa. El caudal de canal y el del conducto no la llevan.»
**`agua-nucleo.md` §3, activación:** donde dice «que lee el caudal de la cara anterior, hasta dos celdas más allá del agua», «que lee los caudales de las caras anterior, siguiente y transversales, hasta dos celdas más allá del agua». El alcance no cambia.
**`agua-nucleo.md` §11, «Fidelidad»:** quitar «(en la meseta se acepta IoU 0,86 con el remedio)» y, en la tormenta de S-4 y la recesión, poner la referencia y los umbrales del punto 2.
**`agua-nucleo.md`, pruebas, «GPU frente a gemela dentro de la tolerancia»:** añadir «en mapas con al menos 667 casillas por encima de 5 cm; en los pequeños, por casilla».
**Hidrología (aprobada), por el umbral de dibujo:** `especificacion.md`, Requisitos visuales: «Borde del agua» y «Lámina por paso, señales por día» dicen que la lámina se dibuja con `profundidad_visible_min_m`; pasa a dibujarse desde 1 cm (`drawn_min_depth_m`, de presentación). Ya no es cierto que una celda muestre lámina si y solo si su estado es Con agua o Inundado, ni que coincidan al cerrar el día (caso límite «Si una lámina queda justo en el umbral visible»). `pruebas.md`, nota de las tomas: mismo cambio.

## Criterios de aceptación
- [x] CA-H059-1: el agua no pasa del cauce a una orilla mojada más alta que su superficie (`WaterBelowTheBank_IsNotLiftedOntoIt`).
- [x] CA-H059-2: un cauce que gira en cada celda lleva la misma lámina que uno recto, ± 10 % (`AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`).
- [x] CA-H059-3: en el valle `development`, con el caudal base de primavera, una zanja a 12 m del cauce sigue seca al cabo de un día de juego (lenta, `ATrenchTwelveMetresFromTheChannel_…`).
- [x] CA-H059-4: `FullBasin_…` y los ocho casos de `FlatSheetStabilityTests` pasan sin cambiar sus tolerancias. Contra la 2D de 2 m en coma flotante, la tormenta cumple IoU a 1 h ≥ 0,9 y agua a las 3 h ± 11 %, y la recesión, IoU ≥ 0,78 (referencia aprobada por el usuario el 2026-12-28; medido en el banco). `AStorm_LeavesAsItDoesWithoutTheDiffusion` lo vigila en un valle pequeño: agua ± 1 % e IoU ≥ 0,98 frente a la misma gemela sin difusión.
- [x] CA-H059-5: la GPU aplica la misma regla y pasa su comparación con la gemela (`tests/WaterGpu.Harness`).
- [x] CA-H059-6: coste por paso antes y después, anotado, en CPU y GPU.
- [x] CA-H059-7: el agua se dibuja desde 1 cm, con un dato propio de la presentación que no sigue a `visible_min_depth_m` (`WaterView_DrawnMinDepth_DoesNotFollowTheVisibleDepthOfHydrology`).

## Archivos (3 de producción en el solver, 4 en el dibujo)
`src/Simulation/Water/FaceMoves.cs`, `src/Simulation/Water/WaterKernelCoefficients.cs`, `src/WaterGpu/water_step.glsl`. Dibujo: `src/Content/WaterViewBinding.cs`, `src/Content/BaseGameContent.cs`, `src/Game/Water/WaterSurfaceView.cs`, `src/Game/Water/water_surface.gdshader`, y `data/game/water_view/`. Pasa de 6 porque el usuario añadió el umbral a esta historia.
Documentos (principal, modo admin): los de «Texto propuesto».

## Evidencias
**Fallo inicial** (2026-12-28):
- `WaterBelowTheBank_IsNotLiftedOntoIt`, con la regla anterior: `Range: (0 - 10) Actual: 101`.
- `AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`, con la regla anterior: `Range: (6196,5 - 7573,5) Actual: 11167`.
- `FullBasin_…`, con la opción A: `Range: (60000 - 61200) Actual: 59174`.
- `AStorm_LeavesAsItDoesWithoutTheDiffusion`, con la opción A: a los 20 pasos `Range: (3747566,79 - 3823275,21) Actual: 3882826`; a los 60, `Range: (1272032,19 - 1297729,81) Actual: 1351298`.

- `BaseData_WaterView_HasTheStartingValues`, sin leer el dato: `Assert.Equal() Failure`, `DrawnMinDepthM = 0,01` esperado y `0` leído.

**Verde final** (2026-12-28, con `main` fusionada):
- Rápidas (Debug): Simulation 11.210 y 1 omitida; Presentation 3.501.
- Lentas (Release): 493 de `Vegetation`, `Water`, `Terraforming`, `Session`, `Content` y `SimCli`, incluidas las de coste de vegetación.
- GPU: 70 de 70 casos (los `measure-*` son medidas y no se han repetido).
- Huellas renovadas: `CpuWaterSolverGoldenTests.ExpectedHash` (`0x1D30_8E37_73A0_9F79`) y la de `WaterPublicAccessTests` (`8_093_291_722_618_942_993`).

- Arreglos de la previa (2026-12-28): `twin-006` y `twin-013` en la GPU, en verde; lentas de `Terraforming` (15) y clases de `Content` y `WindingChannel` (2.154), en verde. Fallo reproducido antes de arreglar `TrenchFromTheRiverTests`, con una profundidad que nunca se alcanza: «The photo of step 1080, which closed the day, is not published at step 1088»; después termina en su aserción.

## Hash y soak
Cambia todo el soak: renovar las líneas base necesita el OK del usuario y no se han tocado. Semilla 1 con río: día 1 12:00 `d0dd847bbbbb5eac` → `b51f042d117a7f13`; día 1 24:00, `6afe0a3b8f8d1725`. Repetido con `main` fusionada y el umbral de dibujo: los mismos valores. Los arreglos de la previa no cambian código que se ejecute (tests, textos y la descripción de un esquema). El soak lo pasa la principal.

## Revisión de código
2026-12-28, autorrevisión de la sesión. Revisión independiente (r1087, `production/informes/revisiones/previa-r1065-zanja-con-agua.md`): K2 correcta; H1 y H4 a H8 arreglados en la rama, H2 y H3 pasan a la historia 060 de hidrología y a la 045 de render. **Falta el repaso del revisor.**

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
