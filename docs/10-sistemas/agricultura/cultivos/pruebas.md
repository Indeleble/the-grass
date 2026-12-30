---
titulo: Pruebas — Cultivos
sistema: agricultura/cultivos
estado: aprobado
fecha: 2026-11-29
relacionados: [./especificacion.md, docs/10-sistemas/produccion/recoleccion/pruebas.md, docs/10-sistemas/ecologia/vegetacion/pruebas.md, docs/10-sistemas/mundo/suelo/pruebas.md]
---

# Pruebas — Cultivos

Los criterios propios se comprueban con dobles para lo que aún no existe y con los sistemas reales para lo aprobado. **Dobles:** un **doble de vegetación** (plantas con especie, S, σ, estado y posición por comando; `plantar` y `cosechar` con las reglas de vegetación 17 y de recolección F1; sombra declarable por celda), un **doble de hidrología** (`H`, `H_ef` y agua visible por celda, declarables por día), un **doble de suelo** (salud `F`, capa fértil, `MO` por celda y el aporte de materia orgánica recibido), un **doble de clima** (ET0, `T_min_loc`, `T_max_loc` por día), un **doble de `colonos/trabajo`** (horas por paso y `ef` fija), un **doble de transporte** (1,08 m/s, `carga_max_kg` 20, un transportista que lleva montones a una pila con hueco) y un **doble de zonas** (zona urbana con dominio `agricultura` y aforo, zona de explotación `cultivo` con capacidad y asignación, campamento con aforo 12).

**Datos de prueba** (no son los de `data/`): celdas de 16 m² (la real la fija el ADR); año de 60 días (primavera 1–15, verano 16–30, otoño 31–45, invierno 46–60); `factor_calendario` 6,0875; jornada de 8 h; `m2_por_trabajador[cultivo]` 400; `superficie_minima_m2` 16; los cultivos `mijo` y `lenteja` y el perenne `nopal` con los valores propuestos de «Parámetros» de la especificación; `pila_exterior` con `comida` sin límite; `consumo_dia` 18 kg por día natural (× k = 109,6 kg por día de juego); `comida_inicial` 3.287 kg (540 × k; tiempo observable, 2026-11-30); `factor_aporte_fijadora` 3; especie `nopal` de vegetación con `comida_kg_adulta` 6, `s_fructifica_min` 0,5, `s_madurez` 0,9, `s_plantula` 0,02, `anios_hasta_adulta` 4, ventana de fruto 76–90 (`dia_inicio_fruto` 76, `dias_maduracion` 8).

Las **decisiones** 1 a 22 de la especificación las tomó el usuario el 2026-11-30 (todas las recomendadas): los criterios las reflejan y la columna «Depende de» dice cuáles. Si se cambia una, se cambian solo los criterios marcados.

## Criterios por regla

| ID | Regla | GIVEN / WHEN / THEN | Depende de |
|---|---|---|---|
| CA-01 | 2 | GIVEN datos de un cultivo con Σ `frac_i` = 0,9, o `estaciones_siembra` vacío, o un perenne con otro cultivo en su rotación, o `dias_ciclo` ≤ 0 · WHEN se validan al arrancar · THEN se rechazan nombrando el cultivo y el campo; con `mijo` y `lenteja` válidos, arranca | P1 |
| CA-02 | 3 | GIVEN una zona `cultivo` de 8.000 m² asignada al campamento · WHEN se calcula la capacidad · THEN es `min(⌊8.000/400⌋, celdas con tarea pendiente)`: 20 con 500 celdas pendientes y 5 con 5 | P3 |
| CA-03 | 3 | GIVEN una zona recién dibujada · WHEN se lee su rotación · THEN es `[mijo]`; GIVEN la rotación `[nopal, mijo]` · WHEN se intenta guardar · THEN se rechaza (un perenne solo puede ir solo) | P3 |
| CA-04 | 3 | GIVEN una zona `cultivo` y una zona `tala` o `recoleccion` que se solapan · WHEN se delimita · THEN se rechaza nombrando la otra (zonas) | — |
| CA-05 | 4 | GIVEN celdas de la zona: A sin capa fértil, B con agua visible, C bajo una pila, D con un tronco en su celda, E con un montón, F libre y fértil · WHEN se calcula la elegibilidad para sembrar · THEN solo F es elegible; al retirar el montón, E lo es | — |
| CA-06 | 5 | GIVEN una celda madura y una vacía elegible, ambas a igual distancia, en primavera · WHEN un genérico elige · THEN cosecha la madura; GIVEN dos celdas vacías a distinta distancia de la pila · THEN elige la más cercana; con empate, la de menor identificador | P17 |
| CA-07 | 5 | GIVEN una celda reservada por el colono A · WHEN el colono B elige · THEN no puede; GIVEN A interrumpe a las 0,3 h de 0,56 h necesarias (0,035 × 16) · WHEN vuelve · THEN conserva las 0,3 h | — |
| CA-08 | 5 | GIVEN 12 genéricos y un campo sin tareas pendientes (todas las celdas en crecimiento) · WHEN pasa el paso · THEN pasan a ocio sin desasignarse | — |
| CA-09 | 6 | GIVEN una celda vacía y 100 kg de `comida` en la pila · WHEN se completa `sembrar` · THEN la pila pierde 0,16 kg (0,01 × 16), reservados antes de salir el colono, y la celda pasa a En crecimiento | P4 |
| CA-10 | 6 | GIVEN 0 kg de comida libre · WHEN el genérico busca tarea · THEN no siembra; el proceso muestra «sin semilla»; la cosecha de celdas maduras sigue | P4 |
| CA-11 | 6 | GIVEN el comando `plantar` de un nopal en una celda libre · WHEN se aplica · THEN la pila de comida no cambia ni ningún recurso; el coste es 0,25 h | P5 |
| CA-12 | 7 | GIVEN verano (día 20) con celdas vacías y semilla · WHEN eligen los genéricos · THEN no siembran `mijo` (su estación es primavera); en primavera (día 8), sí | P6 |
| CA-13 | 7 | GIVEN un comando directo de sembrar `mijo` el día 40 (otoño, `T_min_loc` −1 °C en emergencia) · WHEN corre la celda · THEN el juego lo acepta y la helada lo daña por F3: ninguna regla de ventana lo impide | P6 |
| CA-14 | 8 | GIVEN `mijo` sembrado el día 8 · WHEN `c` = 12,5 · THEN fase vegetativa (fin de emergencia a 12); `c` = 50 · floración (fin de vegetativa a 50); `c` = 62,1 · llenado; `c` = 100 · madura; `c` = 130 · perdida | — |
| CA-15 | 9 | GIVEN una celda madura con `R` = 0,667 y `p` = 1 · WHEN se completa `cosechar` · THEN la pila recibe 1,6 kg de `comida`, la celda queda Vacía con su rastrojo y su posición en la rotación avanza una entrada | — |
| CA-16 | 9 | GIVEN una celda madura que nadie cosecha · WHEN acaba la ventana de 30 días naturales · THEN la celda queda Vacía, la `comida` no sube, el rastrojo recibe `paja + Y` y la masa total se conserva (pilar 3) | — |
| CA-17 | 10 | GIVEN la pila llena y una celda madura · WHEN se cosecha · THEN la cosecha no se detiene; el grano queda como montón visible en la celda de la pila más cercana libre; sin pila en la zona, queda donde el colono llena la carga | P12 |
| CA-18 | 11 | GIVEN una zona `[nopal]` de 100 m² y `separacion_m` 2,5 · WHEN se plantan los huecos · THEN se emiten `plantar` en una malla de ≥ 2,5 m; un comando rechazado (celda no libre) se salta sin crear nada; una planta muerta deja un hueco que se replanta la primavera siguiente | — |
| CA-19 | 11 | GIVEN un nopal con S ≥ 0,5 y fruta disponible · WHEN lo cosecha un genérico de la zona `cultivo` · THEN usa F1 y F2 de recolección, el nopal no pierde vigor ni tamaño y la comida llega por carga | P18 |
| CA-20 | 12 | GIVEN el paso de la siembra, de la cosecha y 10 pasos después · WHEN se mira el aporte al suelo · THEN siembra −0,48 kg, cosecha +0,53 kg de raíz, y el rastrojo cede en cada paso lo que pierde; la suma de lo cedido más lo que queda es 2,13 kg | P10, P11 |
| CA-21 | 12 | GIVEN una `lenteja` y un `mijo` con igual `R × p` y `factor_aporte_fijadora` 3 · WHEN se cosechan · THEN la lenteja aporta el triple de raíz y de rastrojo por unidad de paja; suelo no recibe «presencia de fijadora» | P10 |
| CA-22 | 12 | GIVEN una celda sin suelo o con agua visible · WHEN se publica un aporte · THEN suelo no lo aplica (su regla 7) y el rastrojo sigue cediendo masa conservada: lo que no llega no se cuenta | — |
| CA-23 | 13 | GIVEN una celda con `mijo` en llenado y ET0 = 7 · WHEN cierra el paso · THEN publica `T_cultivos` = 5,6 mm por día natural; cultivos no emite ninguna extracción de agua | P20 |
| CA-24 | 14 | GIVEN una celda Vacía, una con `mijo` en llenado (`c_fase` 0,8, `p` 1) y una con agua visible · WHEN se publica `c_cult` · THEN 0, 0,8 y 0; una celda recién cosechada cuenta 0 (el segado no cuenta) | — |
| CA-25 | 15 | GIVEN `mijo` en floración y una noche con `T_min_loc` −1 °C en un llano, y la misma noche con +4 °C en la ladera arbolada · WHEN corre F3 · THEN el llano pierde 0,5 de `p` y la ladera nada; sin evento ni aviso | — |
| CA-26 | 16 | GIVEN dos celdas con el mismo `H_ef` y `F`, una bajo un chopo adulto (densidad 0,6, `frac` 1) y otra sin sombra · WHEN se calcula `v` · THEN la sombreada usa `f_luz` = 1 − 0,6 × 0,9 = 0,46 y la otra 1; la sombreada acumula menos `R` | — |
| CA-27 | 17 | GIVEN el mismo cultivo en dos estaciones con idénticas `H_ef`, `F` y `T` · WHEN se calcula `R` · THEN el resultado es el mismo: no hay multiplicador por estación | — |
| CA-28 | 19 | GIVEN la misma semilla, órdenes y datos · WHEN se ejecuta dos veces, a 1x y a 50x, y con un primer día parcial · THEN el mismo hash de estado y el mismo `R` final (F2, F3 suman exacta); no se usa ningún número aleatorio ni `DateTime` | — |
| CA-29 | 19 | GIVEN el orden de la fase 3 · WHEN corre un paso · THEN cultivos corre después de vegetación; vegetación del paso *k* lee `c_cult` y `T_cultivos` del cierre del paso *k* − 1; los comandos se aplican en la fase 1 del paso *k* + 1 | — |
| CA-30 | 20 | GIVEN un campo que se pierde por helada, sed o ventana · WHEN corre cualquier paso · THEN no se emite ningún aviso de cultivos; el panel y la capa no muestran rendimiento esperado, cosecha prevista ni días hasta la cosecha | — |
| CA-31 | 21 | GIVEN la API de comandos del jugador · WHEN se busca «sembrar», «cosechar» o «mover comida» sobre una celda o un colono · THEN no existe; solo zona, rotación, asignación y límites | — |
| CA-32 | 5 | GIVEN el cultivo con `categoria_habilidad` agricultura · WHEN un colono con más habilidad trabaja la misma celda · THEN las horas bajan (`ef` mayor) y `Y` no cambia | P9 |

## Criterios por fórmula

| ID | Fórmula | GIVEN / WHEN / THEN |
|---|---|---|
| CA-F1a | F1 | `mijo`, salud 20 (`fertilidad_opt` 30), `H_ef` 30, sin sombra → `v` = 0,667; salud 2,5 → 0,083; salud 60 → 1; salud 0 o sin capa fértil → 0; `H_ef` 3 (`h_min` 8, margen 10) → `f_H` = 0,5 y `v` = mín(0,5, 0,667) = 0,5 (el peor factor manda) |
| CA-F1b | F1 | Sustrato fuera de `sustratos` (grava) → `adm_sustrato` = 0 → `v` = 0, sin error; `fert_opt` = `fert_min` → rechazado al validar |
| CA-F2a | F2 | `mijo` sembrado el día 8 → `dia_madurez` = 8 + 100 / 6,0875 = 24,43; la ventana acaba hacia el 29,36 (30 / 6,0875 = 4,93) |
| CA-F2b | F2 | Un paso que cruza la frontera de fase: la fase es la de `c` al empezar el paso; el error máximo es de un paso y `R` total no cambia con la velocidad (CA-28) |
| CA-F3a | F3 | `mijo`, floración, `v` = 0,667, Δ = 6,0875 → ΔR = 0,35 × 0,667 × 6,0875 / 12 = 0,118; `R` final con `v` = 0,667 todo el ciclo = 0,667; con `v` = 1 en todo el ciclo, 1 (Σ peso = 1) |
| CA-F3b | F3 | `p` = 1, noche de −1 °C en floración (umbral 2 °C, `dano_helada` 0,5) → `p` = 0,5; segunda noche → 0 y la celda se pierde; en la fase vegetativa (umbral 0 °C) la misma noche no cambia `p` |
| CA-F3c | F3 | `v` = 0,05 (< `v_estres` 0,15), Δ = 6,0875 → `p` baja 0,02 × (0,10 / 0,15) × 6,0875 = 0,0812; con agua visible 1 paso → además 0,05 × 6,0875 = 0,3044; `p` nunca baja de 0 |
| CA-F4 | F4 | `mijo` con `R` 0,667 y `p` 1, celda de 16 m² → `Y` = 1,6 kg; `p` 0,5 → 0,8; salud 60 (`R` 1) → 2,4; `R` 0 → 0 y la celda se pierde sin comida |
| CA-F5 | F5 | ET0 7, `mijo` en llenado, `p` 1 → `T_cultivos` 5,6; `p` 0,5 → 2,8 y `c_cult` 0,4; celda Vacía → 0 |
| CA-F6a | F6 | `mijo` con `R × p` = 0,667, celda de 16 m² → siembra −0,48 kg; cosecha raíz +0,53 y rastrojo 2,13 kg; primer paso (rastrojo a 1 año) pierde 2,13 × (1 − e^(−0,0384)) = 0,080 kg |
| CA-F6b | F6 | `lenteja` (`f_fij` 3, `paja` 0,10, `raiz` 0,04, `R × p` 0,57) → raíz 1,09 kg y rastrojo 2,74 kg; la celda perdida con `Y` = 0,91 añade ese grano al rastrojo y no a la comida |
| CA-F6c | F6 | Un aporte de −0,48 kg sobre una celda con `MO` 0,05 % → suelo no baja de 0 (su `clamp`); el rango del aporte −2 a 10 se cumple en todos los pasos del ciclo |
| CA-F7 | F7 | `ef` 1, D 200 m, v 1,08, carga 25 (`carga_ref_kg` de F1 de logística; C-A2) → cosechar 0,0304 h/m² de referencia = 0,00500 h/m² en el sitio con k = 6,0875 (≈ 1.600 m² por jornada de juego); sembrar 0,035 h/m² de referencia (≈ 1.391 m²); `ef` 0,5 → 0,0604 h/m² de referencia = 0,00992 h/m² en el sitio |
| CA-F8 | F8 | `mijo` salud 20 → `y_neto` 0,09 kg/m², consumo 6.574 kg (k = 6,0875), A = 73.050 m², semilla 730 kg, `H_año` 780 h en el sitio; margen de la cosecha sobre el consumo + semilla ~10 % (E-A2) y una helada en floración (`p` = 0,5) deja el año por debajo del consumo (se mide en el soak del año 1); salud 60 → A = 46.961 m²; `lenteja` salud 20 → A = 134.170 m²; `y_neto` ≤ 0 → «no se sostiene» (sin error) |
| CA-F9 | F9 | 73.050 m², n = 12 → `T_siembra` 5 días, `T_cosecha` 4 ≤ 4,93 (F9 con k); n = 6 → `A_cosechada` 48.017 m² (66 %); n = 6 y `ef` 0,5 → 24.008 m² (33 %); las celdas sin cosechar se pierden (CA-16) |
| CA-F10a | F10 | Nopal plantado el día 10: S = 0,477 el día 76 y 0,5016 el día 81 (fructifica desde el 81); S = 0,741 el día 150 (4,9 kg); S = 0,854 el día 210 (5,7 kg) |
| CA-F10b | F10 | 1.590 plantas a 5 m → 39.750 m²; plantar 65 h en el sitio (k = 6,0875); con despensa sostienen a 12 colonos contando lo que se estropea (472 h al año, cifra de papel: la comprueba el soak) |
| CA-F10c | F10 | Nopal en grava (F 2,5, `v` 0,31, `v_pleno` 0,8) → `S_pot` 0,39 < 0,5: nunca fructifica; en arena (F 7,5) sí |

## Casos límite

| ID | GIVEN / WHEN / THEN |
|---|---|
| CA-L01 | Terraformación excava bajo una celda con cultivo y pierde la capa fértil → `v` = 0, `p` baja por sed hasta 0, la celda se pierde; su rastrojo no llega al suelo sin suelo |
| CA-L02 | Una crecida cubre una celda con cultivo 3 días de juego → `c_cult` 0 y `p` baja por anegamiento (0,05 × 6,0875 por paso); al bajar el agua sigue si `p` > 0; no se siembra ni se cosecha mientras haya agua |
| CA-L03 | Se borra la zona con 50 celdas en curso → las celdas conservan su estado y su reloj; nadie las cosecha, se pierden en su ventana; al dibujar otra zona encima, vuelven a ser de ella |
| CA-L04 | Se cambia la rotación de `[mijo]` a `[lenteja, barbecho]` con celdas en curso → las celdas en curso no cambian; cada una toma la nueva entrada cuando pasa a Vacía; la entrada `barbecho` deja la celda Vacía una estación de siembra completa |
| CA-L05 | Se pide cambiar a `[nopal]` con anuales en curso → se rechaza hasta que acaben (P21) |
| CA-L06 | Semilla para 40 celdas de 100 → se siembran 40 en el orden de elección y las 60 quedan Vacías con «sin semilla» |
| CA-L07 | Los colonos hambrientos reservan antes la comida → no hay semilla y no se siembra; sin aviso ni prioridad propia |
| CA-L08 | Helada de −1 °C el día 2 del cultivo (emergencia, umbral 0 °C, `dano` 0,4) → `p` = 0,6; la celda sigue; `Y` de esa celda baja un 40 % |
| CA-L09 | Todo el ciclo en grava (`v` 0,083 > `v_estres`) → `R` = 0,083 y rinde 0,2 kg por celda; en suelo con `v` = 0 la celda se pierde sin dar nada y la semilla queda en el rastrojo |
| CA-L10 | Zona urbana sin pila → no hay semilla (no se siembra); cosechar deja el grano como montón donde se llena la carga; nada desaparece |
| CA-L11 | Primer día parcial (Δ menor) y paso con Δ 9,13 → `R` suma exacta, mismo resultado que en pasos pequeños (invariante de tiempo) |
| CA-L12 | `ef` 0,2 (colono sin experiencia) y 73.050 m² → `T_cosecha` = ⌈2.192 / (584,4 × 0,2)⌉ = 19 días > 4,93: se cosechan 19.208 m² (26 %) con n = 12 y el resto se pierde |
| CA-L13 | Comando `plantar` rechazado por `distancia_min_m` (otra planta a 1 m) → se salta; no se reintenta en el mismo paso |
| CA-L15 | Tarea `abonar` (decisión del usuario, 2026-11-30; `horas_abonar_m2` provisional): pila local con `compost` y celda Vacía → el colono envía `AplicarEnmienda` con la `dosis_ref` de la ficha tras `horas_abonar_m2 / (ef × k)`; sin enmienda en la pila, o con la celda con cultivo o bajo agua, la tarea no existe y el genérico pasa a ocio |
| CA-L14 | Un mod añade un cultivo con una fase sin datos → se rechaza al arrancar; con todos los campos, funciona sin código nuevo |

## Interacción con otros sistemas

| ID | GIVEN / WHEN / THEN |
|---|---|
| CI-01 | **Puente del día 31.** GIVEN el campamento con 12 genéricos, zona `[mijo]` de 73.050 m² asignada el día 1 y el limo de arranque (salud 20), semilla de los 3.287 kg · WHEN se siembra del día 1 al 5 y no hay hambre aún · THEN las primeras celdas maduran desde el día ~17,4, la cosecha cabe en la ventana (CA-F9) y la pila recibe ≈ 7.300 kg brutos (6.574 netos de la semilla de 730 kg); la comida inicial tras la semilla (2.557 kg) se agota hacia el día ~24 y la primera cosecha (día ~21) llega antes; con siembra el día 8 (madura el 24,4) hay hambre breve, sin aviso (necesidades, regla 27) |
| CI-02 | **Cosecha contra hambre.** GIVEN una pila en 30 kg y el campo en ventana · WHEN los colonos comen y cosechan · THEN la comida sube con la cosecha y el hambre cesa sin que nada lo ordene |
| CI-03 | **Rotación frente a monocultivo (suelo).** GIVEN dos zonas iguales de 5.000 m², una `[mijo]` y otra `[mijo, lenteja]`, 10 ciclos · WHEN se compara `MO` · THEN la rotada tiene mayor `MO` y mayor `Y` media; sin bonos fijos (P10) |
| CI-04 | **Orden del paso.** GIVEN hidrología → suelo → vegetación → cultivos · WHEN un día cambia `H` · THEN `v` de hoy usa la `H` de hoy y vegetación y suelo reciben `c_cult` del cierre de ayer |
| CI-05 | **Plantación sostiene a 12 colonos.** GIVEN 1.590 nopales plantados a 5 m el día 10, con despensa y secando en arena o limo · WHEN llega el año 4 · THEN la cosecha del verano sostiene a 12 colonos con `v` = σ = 1 (cifra de papel, sin recalcular por año) y menos con `v` menor (tabla de sensibilidad); la nopalera de arranque sin repoblar se agota hacia el día 191 (recolección F4) |
| CI-06 | **Frontera con recolección.** GIVEN una zona `recoleccion` y una `cultivo` sobre la misma plantación · WHEN se dibujan · THEN se rechaza el solape; la plantación se cosecha solo desde su zona `cultivo` con F1 y F2 de recolección |
| CI-07 | **Almacenamiento y semilla.** GIVEN una pila reservada por un transportista · WHEN un genérico reserva semilla · THEN la reserva compite por el orden de almacenamiento y la semilla reservada no se puede comer |
| CI-08 | **Guardado.** GIVEN un campo en curso y una rotación · WHEN se guarda y se recarga · THEN cultivo, reloj, `R`, `p`, rastrojo, posición de rotación y reserva son idénticos; el hash coincide |
| CI-09 | **Soak.** GIVEN una partida de 20 años de juego con semilla fija · WHEN se ejecuta SimCli dos veces · THEN el mismo hash; la masa de comida más suelo más rastrojo se conserva; sin NaN, sin fugas de memoria ni deriva del coste por paso |
| CI-10 | **Calibración conjunta.** `paja_kg_m2`, `raiz_kg_m2`, `laboreo_kg_m2` y `anios_descomposicion_rastrojo` se calibran con los de suelo y vegetación (CA-11d de suelo y vegetación, S2b): ninguno se cambia sin repasar el otro lado |

## Sensibilidad (superficie de `mijo` para 12 colonos; F8, con k = 6,0875: consumo 6.574 kg; `H_año` en horas en el sitio)
| Salud del suelo | `R̄` | `y_neto` (kg/m²) | A (m²) | `H_año` (h) |
|---|---|---|---|---|
| 10 | 0,333 | 0,040 | 164.363 | 1.755 |
| 20 | 0,667 | 0,090 | 73.050 | 780 |
| 30 o más | 1 | 0,140 | 46.961 | 501 |

Con la helada de floración un año de cada cuatro (`p̄` = 0,875), A sube un 14 % de media. El campo grande en suelo pobre es más trabajo que el nopal (275 h al año): es la tensión que el jugador ve y no una regla.

## Valores que dependen de decisiones del usuario (2026-11-30)
CA-01, 02, 03 (P1, P3), CA-06 (P17), CA-09 a CA-11 (P4, P5), CA-12 y CA-13 (P6), CA-17 (P12), CA-19 (P18), CA-20 y CA-21 (P10, P11), CA-23 (P20), CA-32 (P9), CA-L05 (P21), CI-03 (P10). Todos los valores numéricos son propuestas de análisis propio: se recalculan al calibrar con el soak.

## Cambio admin (2026-12-03): ADR-0023

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|---|---|---|---|
| CA-33 | GIVEN dos celdas de cultivo dentro de la misma celda de microclima y una tercera en la vecina, con fotos distintas WHEN corre el paso diario THEN las dos primeras reciben el mismo daño por helada o calor y la tercera el de su celda, sin interpolar | Clima, regla 10; ADR-0023 D1 | automático |

## Cambio admin (2026-12-13): la rejilla nunca se ve (D45)

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre | Tipo |
|---|---|---|---|
| CA-34 | GIVEN un campo de borde oblicuo con celdas en fases distintas WHEN se toman capturas THEN el borde sigue la forma dibujada y las fases se funden, sin casillas (lo revisa el usuario) | Requisitos visuales; D45 | captura |
