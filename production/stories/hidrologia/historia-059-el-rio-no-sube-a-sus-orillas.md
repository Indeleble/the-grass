# Historia 059: El río no sube a sus orillas ni se frena en los recodos

> **Épica**: hidrologia · **Estado**: Bloqueada (la opción A, aprobada e implementada, arregla el río pero falla la balsa llena y la validación de tormenta: ver «Tercera decisión») · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M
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

## Primera decisión (usuario, 2026-12-28): opción A
«Cambia la fórmula». La difusión θ solo mezcla caras con una lámina parecida: si la de la vecina es menos de la mitad o más del doble de la propia, no cuenta y se usa el caudal propio, como en el borde del mapa. Descartadas: B, quitar la difusión (vuelve la inestabilidad en agua quieta de S-7f y S-7g); C, bajar el caudal o ahondar el cauce (no quita la causa).

Está implementada en CPU y GPU, sin excepciones. Arregla el río, pero **vacía el agua quieta**: la balsa llena acaba un 1,4 % por debajo de su capacidad y la tormenta pierde casi la mitad de los charcos. Es la inestabilidad que la difusión θ vino a curar. **La rama no se puede integrar así.**

## Tercera decisión: con qué se juzga la tormenta (spike del 2026-12-28)
El spike pedido (`prototypes/spike-difusion-recodos/INFORME.md`) probó cinco reglas y **ninguna cumple todo**. El código de la rama no ha cambiado: sigue la opción A.
- **K3, la más cercana con los criterios de hoy,** cumple lo que cumple la A y además la balsa llena; falla la tormenta y la recesión igual que ella.
- **K2** cumple todo lo del río, la zanja y la balsa. Falla la tormenta y la recesión por más, comparada con celdas de 0,5 m; comparada con el mismo cálculo a 2 m, casi coincide (IoU 0,984 y 0,998, agua −0,6 %).
- **La causa supuesta de ese fallo es falsa:** con todas las reglas medidas, también sin difusión, los charcos conservan su agua. La diferencia sale de comparar celdas de 2 m con celdas de 0,5 m, y la regla anterior la compensaba con el mismo freno que desborda el río. Corrige lo que se dice abajo de los charcos.

[PREGUNTA] ¿Se juzgan la tormenta y la recesión contra la 2D de 2 m y se implementa K2 (recomendado)? Tras una lluvia fuerte, el agua del cauce y la llanura se iría antes que en el cálculo fino. Falta medir K2 en GPU, su coste y los embalses hondos de S-7g.

## Segunda decisión: el agua quieta
**Respondida (usuario, 2026-12-28):** spike corto; resultado, arriba.

El río y el agua quieta piden lo contrario. La mezcla con la cara somera de la orilla es la que calma el chapoteo de una balsa; en un recodo, esa misma mezcla frena el río.

Medido en el valle `development` con el caudal base de primavera, a los 720 pasos (la zanja es la de CA-H059-3):

| Regla | `FullBasin_…` | Lámina mediana del cauce | Fuera del cauce, 1-5 cm | Zanja a 12 m |
|---|---|---|---|---|
| **1. Opción A sin más (la de la rama)** | falla: 59.174 de 60.000 | 0,464 m | 1,35 ha | seca |
| La vecina somera cuenta 0,08 (lo mínimo para la balsa) | pasa | 0,511 m, rebosa | 27,9 ha | 24,8 m³ |
| La vecina somera cuenta 0,125 | pasa | rebosa (0,494 m en el paso 480) | 21,8 ha en el 480 | 466 m³ en el paso 1.440 |
| La somera cuenta entera si el agua va cuesta arriba | pasa | 0,521 m, rebosa | 35,3 ha | 142 m³ |
| 2. La somera cuenta con el agua que gira | pasa | 0,464 m | 1,23 ha | seca |

Las orillas miden 0,498 m. Ningún peso fijo sirve: la balsa necesita unos 0,08 y con 0,08 el río ya rebosa.

- **La opción 1** falla la balsa y la tormenta. En el modelo en una dimensión la balsa pierde un 1,4-1,8 % con 3 celdas de largo y nada con 5 o 10.
- **La opción 2** es otra fórmula (idea distinta de la aprobada): donde la vecina es más somera, a su caudal se le suma lo que sale de lado por la celda que comparten. Arregla la balsa y el río, pero **falla la tormenta igual que la 1**. Prototipo solo en CPU, no está en la rama.
- **Recomendado: un spike corto** que busque una regla que cumpla a la vez las cuatro pruebas: valle con zanja seca, balsa llena, recesión del hidrograma y tormenta. Las cuatro ya se pueden medir; la referencia de la tormenta tarda unos 45 min. Mientras tanto, en `main` sigue el defecto.
- **Alternativa:** aceptar la opción 1 sabiendo que los charcos y las balsas pequeñas se vacían solos. Hoy en la partida no llueve, así que se notaría poco; pasaría a verse al llegar la lluvia. Exige que el usuario cambie los criterios de ADR-0001 y de `FullBasin_…`.

## Medidas con la opción A
**Crecida de primavera** (caudal base × 1,66 desde el principio, `development`): **desborda**, y aquí es por caudal, no por el defecto. La 1 y la 2 dan lo mismo.

| Paso | Lámina mediana del cauce | Fuera del cauce, 1-5 cm | Más de 5 cm fuera (sin contar charca) | Zanja a 12 m |
|---|---|---|---|---|
| Base, 720 | 0,464 m | 1,35 ha | 0 | seca |
| Crecida, 360 | 0,501 m | 21,05 ha | 0 | seca |
| Crecida, 720 | 0,518 m | 40,39 ha | 640 m² (la propia zanja) | 174 m³ |

Son 12 h de crecida de los 3 días que dura; no se ha medido más allá y la superficie seguía creciendo. Las zanjas cercanas sin conexión **se mojarán cada primavera**. Si no se quiere, es una decisión de caudal o de cauce, aparte.

**Validación de ADR-0001** (banco de S-7g en CPU, valle de 1 km, `factor_cfl_2d` 0,7, frente a la 2D de 0,5 m):

| Hidrograma | Error del pico | IoU en la meseta | IoU tras la recesión |
|---|---|---|---|
| Regla anterior | ≤ 0,4 % | 0,860 | 0,790 |
| Opción 1 | ≤ 0,3 % | 0,900 | 0,547 |
| Opción 2 | ≤ 0,3 % | 0,900 | 0,547 |

| Tormenta de 20 mm en un paso | Error máximo del pico (dato) | IoU a 1 h (≥ 0,9) | Agua a las 3 h | IoU a las 3 h |
|---|---|---|---|---|
| Regla anterior | 16,7 % | 0,932 | 4.635 m³ (−10 %) | 0,550 |
| Opción 1 | 21,5 % | **0,867, falla** | **2.727 m³ (−47 %)** | 0,189 |
| Opción 2 | 21,5 % | **0,867, falla** | **2.730 m³ (−47 %)** | 0,189 |

La referencia de 0,5 m acaba con 5.168 m³. La caída de la IoU tras la recesión del hidrograma apunta a lo mismo: el agua quieta que debía quedarse se va.

**Coste por paso** (mismo estado y subpasos, máquina en reposo; dato, sin umbral):

| | Regla anterior | Opción 1 | Opción 2 |
|---|---|---|---|
| CPU, valle a los 180 pasos, 191 subpasos (mediana de 5 rondas) | 113 ms | 112 ms | 127 ms (+13 %) |
| GPU, embalse de 30 m a 4 km, 865 subpasos (`measure-reservoir`) | 1.069 ms | 1.066 ms | sin medir |

En CPU las rondas varían mucho (105-471 ms). En GPU, por el hilo de render sale de 890 a 1.245 ms con la nueva y de 1.073 a 1.175 con la anterior: la diferencia queda dentro del ruido.

**Fuera del cauce, sin ser el defecto:** la charca rebosa por su orilla baja (33 L/s) y una rambla deja 6 L/s.

## Repaso de lo que contaba con la película
- **Herramientas 087**: `TrenchFromTheRiverTests` pasaba gracias al defecto. En la semilla `1` su zanja vuelve a cruzar un meandro; el tramo bajo agua no se excava y el extremo queda tras una orilla 0,47 m por encima del agua, que solo se mojaba porque el río trepaba. La parte conectada se llena (634 mm). Corregida la elección de orilla del test (la zanja no vuelve a cruzar el agua), sin tocar lo que exige. **Consecuencia para el jugador:** una zanja que cruza el río queda cortada en ese tramo.
- El mismo test, si el agua no llega antes del cierre del día, no acaba con su aserción sino con «The photo of step 1080 … is not published»: pide láminas cada 30 pasos y pisa la del cierre. Visto una vez; no investigado en la partida.
- **Vegetación 038 y 039**: sus criterios no cambian. La hierba bebe solo de agua de 5 cm o más (`visible_min_depth_m`) y la película no llegaba. Sí cambia un dato de la 038: el río de primavera lleva unos 46 cm de mediana (medido), no los 35 estimados. La medida de la ribera del río real (039) debe hacerse después de esta historia.

## Texto propuesto (principal, modo admin)
**No aplicarlo todavía:** describe la opción 1 y solo vale si el usuario la acepta. Si sale otra regla del spike, se reescribe.
**ADR-0001, nota nueva:** «**2026-12-28 (admin, decisión del usuario; historia hidrología 059; precisa el punto 2 de la nota del 2026-12-04).** La difusión θ solo cuenta el caudal de una cara vecina si su lámina no pasa del doble de la propia ni baja de su mitad; si no, cuenta el propio, como en el borde. Con la mezcla sin condición, el río se frenaba en cada recodo y su empuje subía agua a orillas más altas que él. El factor 2 es un valor técnico del esquema (`AlikeSheetRatio`), no de `data/`.»
**`agua-nucleo.md` §3, `step_fused`, «Difusión θ»:** donde dice «los caudales viejos de las caras vecinas en la misma dirección (en el borde, el propio)», «los caudales viejos de las caras vecinas en la misma dirección **cuya lámina esté entre la mitad y el doble de la propia (si no, y en el borde, el propio; historia hidrología 059)**»; y donde dice «sin rama por lámina (`th_h` no se usa)», «`th_h` no se usa». El alcance de activación no cambia: sigue leyendo hasta dos celdas más allá del agua.

## Criterios de aceptación
- [x] CA-H059-1: el agua no pasa del cauce a una orilla mojada más alta que su superficie (`WaterBelowTheBank_IsNotLiftedOntoIt`).
- [x] CA-H059-2: un cauce que gira en cada celda lleva la misma lámina que uno recto, ± 10 % (`AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`).
- [x] CA-H059-3: en el valle `development`, con el caudal base de primavera, una zanja a 12 m del cauce sigue seca al cabo de un día de juego (lenta). (`ATrenchTwelveMetresFromTheChannel_…`)
- [ ] CA-H059-4: `FullBasin_…` y `FlatSheetStabilityTests` pasan sin cambiar sus tolerancias. **No cumplido:** pasa `FlatSheetStabilityTests`; `FullBasin_…` falla (59.174 de 60.000). Además falla la validación de tormenta de ADR-0001.
- [x] CA-H059-5: la GPU aplica la misma regla y pasa su comparación con la gemela (`tests/WaterGpu.Harness`). (39 casos; `bank-not-climbed` y `twin-winding` nuevos)
- [x] CA-H059-6: coste por paso antes y después, anotado, en CPU y GPU.

## Archivos (4 de producción)
`src/Simulation/Water/FaceMoves.cs`, `src/Simulation/Water/WaterKernelCoefficients.cs`, `src/WaterGpu/water_step.glsl`, `src/WaterGpu/GpuWaterCore.cs`.
Documentos (principal, modo admin): nota en ADR-0001 y `agua-nucleo.md` §3.

## Evidencias
**Fallo inicial** (2026-12-28, `WindingChannelTests`):
- `WaterBelowTheBank_IsNotLiftedOntoIt`: `Range: (0 - 10) Actual: 101`.
- `AChannelThatTurnsAtEveryCell_RunsAsDeepAsAStraightOne`: `Range: (6196,5 - 7573,5) Actual: 11167`.

- `ATrenchTwelveMetresFromTheChannel_…`: con la vecina somera a 0,125, 4.661.176 unidades en la zanja.

**Verde final** (2026-12-28, parcial; **un test en rojo**):
- `Water` rápidas (Release): 647 de 648. Falla `FullBasin_SpillsOverTheLowestLipAndKeepsItsCapacity`: `Range: (60000 - 61200) Actual: 59174`.
- Lentas (Release) de `Water`, `Session`, `SimCli`, la presa, las zanjas y la humedad por cercanía: en verde. Sin pasar: los tests de coste de vegetación.
- Rápidas de la solución (Debug): 14.520 pasan, 1 omitida y 1 en rojo, la misma `FullBasin_…`.
- GPU: 39 de 39; IoU 1,0 por encima de 5 cm frente a la gemela.
- Huellas renovadas: `CpuWaterSolverGoldenTests` (`0x2E21_6AE5_7553_E0D1`, dos casos) y `DamBreak_AfterSixtySteps_…` (`2_726_015_674_282_482_949`). Con otra regla hay que volver a renovarlas.

## Hash y soak
Cambia todo el soak: renovar las líneas base necesita el OK del usuario y no se han tocado. Semilla 1, día 1 12:00 con río: `d0dd847bbbbb5eac` → `80fdd46cd2865905`. Sin soak: la regla no es la definitiva.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
