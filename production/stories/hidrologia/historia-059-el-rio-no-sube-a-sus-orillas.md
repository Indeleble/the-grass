# Historia 059: El río no sube a sus orillas ni se frena en los recodos

> **Épica**: hidrologia · **Estado**: Bloqueada (K2 implementada en CPU y GPU; dos casos GPU–gemela, `twin-006` y `twin-013`, quedan por debajo de la IoU de 0,997: ver «Lo que no cumple») · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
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

## Lo que no cumple
**CA-H059-5, `twin-006` y `twin-013`.** ADR-0001 pide IoU ≥ 0,997 entre GPU y gemela en hidrograma y lluvia. Los umbrales no se han tocado y los dos casos están en rojo:

| Caso | IoU | Celdas mojadas | Qué difiere |
|---|---|---|---|
| `twin-006`, paso 2 | 0,986 | 73 | una celda: 2.154 frente a 1.966 unidades (umbral, 2.000) |
| `twin-013`, paso 14 | 0,962 | 26 | una celda: 2.001 frente a 2.000 unidades |

En mapas tan pequeños, 0,997 exige que no difiera ni una celda. Las medidas apuntan a redondeo, no a un fallo de la copia en la GPU:
- **`twin-013`:** ninguna celda difiere más de 4 unidades (0,1 mm) en los 24 primeros pasos. Sin difusión (θ = 1), el mismo caso también baja, a 0,952 en el paso 5; y ahí la gemela contra sí misma, con una unidad más de agua en una celda, baja igual.
- **`twin-006`:** la diferencia de 188 unidades sale en un solo paso, el que arranca en seco con 23 subpasos. Sin difusión es igual de grande (191), pero ninguna celda cruza el umbral. Con K2, una unidad más de agua en la gemela mueve como mucho 16, así que esa diferencia es anterior a K2 y **su causa no está aislada**. Del paso 3 al 23 vuelve a 2-4 unidades; en el 24, con el mapa ya casi seco, sube a 55 (la gemela contra sí misma, hasta 90).
- **En el valle de 1 km del spike**, donde una celda no decide, K2 cumple en todos los pasos: IoU mínima 0,9986 en el hidrograma (330 pasos), 0,9983 con lluvia de 1 h y 0,9987 en la tormenta (90 pasos cada una); volumen ≤ 1,9e-6. La nota de fidelidad de ADR-0001 cita ≤ 1,5e-7 como medida, no como umbral.

[PREGUNTA] ¿Cómo se comprueba la tolerancia en esos dos casos? **Recomendado:** mantener 0,997 y pasar los dos a un mapa donde una celda pese menos del 0,3 % (más de 350 celdas mojadas), y dejar en el mapa pequeño la diferencia por celda. Alternativa: admitir una celda de diferencia en el mapa pequeño. Cualquiera de las dos cambia la prueba, así que la decide el usuario.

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

## Repaso de lo que contaba con la película
- **Herramientas 087**: `TrenchFromTheRiverTests` pasaba gracias al defecto. En la semilla `1` su zanja vuelve a cruzar un meandro; el tramo bajo agua no se excava y el extremo queda tras una orilla 0,47 m por encima del agua, que solo se mojaba porque el río trepaba. La parte conectada se llena (634 mm). Corregida la elección de orilla del test (la zanja no vuelve a cruzar el agua), sin tocar lo que exige. **Consecuencia para el jugador:** una zanja que cruza el río queda cortada en ese tramo.
- El mismo test, si el agua no llega antes del cierre del día, no acaba con su aserción sino con «The photo of step 1080 … is not published»: pide láminas cada 30 pasos y pisa la del cierre. Visto una vez; no investigado en la partida.
- **Vegetación 038 y 039**: sus criterios no cambian. La hierba bebe solo de agua de 5 cm o más (`visible_min_depth_m`) y la película no llegaba. Sí cambia un dato de la 038: el río de primavera lleva unos 46 cm de mediana (medido), no los 35 estimados. La medida de la ribera del río real (039) debe hacerse después de esta historia.

## Texto propuesto (principal, modo admin)
Aplicarlo cuando se resuelva la [PREGUNTA] de los casos de GPU.

**ADR-0001, nota nueva:** «**2026-12-28 (admin, decisión del usuario; historia hidrología 059; sin cambiar el texto anterior).** Precisa y corrige la nota del 2026-12-04.
1. **Difusión θ.** El numerador del caudal de superficie pasa a `q + (1 − θ)·e − g·h·Δt·S`, con `e = ((q_ant − L(A)) + (q_sig + L(B)))/2 − q`. A y B son las celdas de la cara y `L(X)` es lo que sale menos lo que entra en X por sus dos caras transversales, con caudales viejos. En el borde, el término de la vecina que falta es `q`. `e` es 0 si sacaría agua de una celda cuya superficie no pasa del lecho de la otra. En una dimensión es la θ de antes. Con la mezcla anterior, el río se frenaba en cada recodo y su empuje subía agua a orillas más altas que él. `theta_difusion` sigue en 0,9.
2. **Validación.** La tormenta en un paso (IoU a 1 h ≥ 0,9; agua a las 3 h ± 11 %; el pico, dato) y la recesión del hidrograma (IoU ≥ 0,78) se juzgan contra la **2D de 2 m en coma flotante, sin difusión**. La meseta y el pico del hidrograma siguen contra la 2D de 0,5 m (IoU ≥ 0,9 y ≤ 5 %): K2 da 0,928 y 0,2 %, así que ya no hace falta aceptar 0,86. Se acepta que, tras una lluvia fuerte, el agua del cauce y la llanura se vaya antes que con celdas de 0,5 m.
3. **Corrección de la causa.** El punto 2 de aquella nota dice que la oscilación de los enteros vacía «depósitos, charcos y vaguadas», y su «Validación», que `int` pierde el 57 % del agua por ella. En la tormenta no es así: a 2 m, el cálculo en coma flotante acaba con la misma agua que el de enteros (2.257 y 2.246 m³), y los charcos conservan la suya (511 m³). La diferencia con 0,5 m sale del tamaño de celda. La oscilación en depósitos hondos sí es real.»

**`agua-nucleo.md` §3, `step_fused`, párrafo «Difusión θ»:** «**Difusión θ en la superficie (notas de ADR-0001 del 2026-12-04 y del 2026-12-28):** el numerador del caudal de superficie es `q + (1 − θ)·e − g·h·Δt·S`, con `e = ((q_ant − L(A)) + (q_sig + L(B)))/2 − q` y `theta_difusion` = 0,9 en `data/`. `q_ant` y `q_sig` son los caudales viejos de las caras vecinas en la misma dirección (en el borde, el término entero es `q`); `L(X)` es lo que sale menos lo que entra en la celda X por sus dos caras transversales. `e` = 0 si sacaría agua de una celda cuya superficie no pasa del lecho de la otra. Son seis lecturas más de `q` por cara, solo con θ < 1; `th_h` no se usa. El caudal de canal y el del conducto no la llevan.»
**`agua-nucleo.md` §3, activación:** donde dice «que lee el caudal de la cara anterior, hasta dos celdas más allá del agua», «que lee los caudales de las caras anterior, siguiente y transversales, hasta dos celdas más allá del agua». El alcance no cambia.
**`agua-nucleo.md` §11, «Fidelidad»:** quitar «(en la meseta se acepta IoU 0,86 con el remedio)» y, en la tormenta de S-4 y la recesión, poner la referencia y los umbrales del punto 2.

## Criterios de aceptación
- [x] CA-H059-1: el agua no pasa del cauce a una orilla mojada más alta que su superficie (`WaterBelowTheBank_IsNotLiftedOntoIt`).
- [x] CA-H059-2: un cauce que gira en cada celda lleva la misma lámina que uno recto, ± 10 % (`AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`).
- [x] CA-H059-3: en el valle `development`, con el caudal base de primavera, una zanja a 12 m del cauce sigue seca al cabo de un día de juego (lenta, `ATrenchTwelveMetresFromTheChannel_…`).
- [x] CA-H059-4: `FullBasin_…` y los ocho casos de `FlatSheetStabilityTests` pasan sin cambiar sus tolerancias. Contra la 2D de 2 m en coma flotante, la tormenta cumple IoU a 1 h ≥ 0,9 y agua a las 3 h ± 11 %, y la recesión, IoU ≥ 0,78 (referencia aprobada por el usuario el 2026-12-28; medido en el banco). `AStorm_LeavesAsItDoesWithoutTheDiffusion` lo vigila en un valle pequeño: agua ± 1 % e IoU ≥ 0,98 frente a la misma gemela sin difusión.
- [ ] CA-H059-5: la GPU aplica la misma regla y pasa su comparación con la gemela (`tests/WaterGpu.Harness`). **No cumplido:** 39 de 41; fallan `twin-006` y `twin-013` (ver «Lo que no cumple»).
- [x] CA-H059-6: coste por paso antes y después, anotado, en CPU y GPU.

## Archivos (3 de producción)
`src/Simulation/Water/FaceMoves.cs`, `src/Simulation/Water/WaterKernelCoefficients.cs`, `src/WaterGpu/water_step.glsl`.
Documentos (principal, modo admin): nota en ADR-0001 y `agua-nucleo.md` §3.

## Evidencias
**Fallo inicial** (2026-12-28):
- `WaterBelowTheBank_IsNotLiftedOntoIt`, con la regla anterior: `Range: (0 - 10) Actual: 101`.
- `AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`, con la regla anterior: `Range: (6196,5 - 7573,5) Actual: 11167`.
- `FullBasin_…`, con la opción A: `Range: (60000 - 61200) Actual: 59174`.
- `AStorm_LeavesAsItDoesWithoutTheDiffusion`, con la opción A: a los 20 pasos `Range: (3747566,79 - 3823275,21) Actual: 3882826`; a los 60, `Range: (1272032,19 - 1297729,81) Actual: 1351298`.

**Verde final** (2026-12-28, K2; **dos casos de GPU en rojo**):
- Rápidas (Debug): Simulation 11.058 y 1 omitida; Presentation 3.465.
- Lentas (Release): `Water` 21, `Session` 37, `SimCli` 27, y zanjas, presa y humedad por cercanía 6. Sin pasar: las de coste de `Vegetation`.
- GPU: 39 de 41. Rojos: `twin-006` y `twin-013`.
- Huellas renovadas: `CpuWaterSolverGoldenTests.ExpectedHash` (`0x1D30_8E37_73A0_9F79`) y la de `WaterPublicAccessTests` (`8_093_291_722_618_942_993`).

## Hash y soak
Cambia todo el soak: renovar las líneas base necesita el OK del usuario y no se han tocado. Semilla 1 con río: día 1 12:00 `d0dd847bbbbb5eac` → `b51f042d117a7f13`; día 1 24:00, `6afe0a3b8f8d1725`. Sin soak.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
