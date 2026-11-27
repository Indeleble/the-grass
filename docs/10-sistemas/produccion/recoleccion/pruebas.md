---
titulo: Pruebas — Recolección
sistema: produccion/recoleccion
estado: borrador
fecha: 2026-11-27
relacionados: [./especificacion.md, docs/10-sistemas/produccion/zonas/pruebas.md, docs/10-sistemas/colonos/necesidades/especificacion.md]
---

# Pruebas — Recolección

Los criterios propios se comprueban con zonas, almacenamiento y recursos reales y con dobles de prueba para lo que aún no existe: un **doble de vegetación** (plantas con especie, S, σ, estado y posición declarados por comando, con la lista de especies de abajo), un **doble de `colonos/trabajo`** (entrega horas por paso y una eficiencia `ef` fija a cada colono de un puesto), un **doble de transporte** (velocidad 1,08 m/s, `carga_max_kg` = 20, y un transportista que lleva montones a una pila con hueco) y un **edificio de prueba** (zona, función de trabajo, superficie, terminado). Salvo que se diga otra cosa, los datos de prueba son:

- Rejilla de celdas de 1 m² (la real la fija el ADR del spike); `dias_por_estacion` = 15 (año de 60 días: primavera 1–15, verano 16–30, otoño 31–45, invierno 46–60; segundo verano 76–90); jornada de 8 h; `m2_por_plaza` = 4.
- Tipos: `talar` y `recoger_frutos` con los valores propuestos de la especificación (Parámetros): `horas_retirar_planta` = 1, `rend_frutos_kg_h` = 4, `rendimiento_min_tala_m3` = 0,05, `carga_max_kg` = 20; `area_recoleccion` (dueño recolección, `superficie_minima_m2` = 4, capacidad `recolectar`); `pila_exterior` de almacenamiento (4 m², altura 1,5 m, madera y leña sin límite, residuo vegetal límite 0, comida sin límite, `volumen_apilado_m3_por_unidad` 1,5, 2,0 y 0,0025 m³/kg para madera, leña y comida).
- Especies de prueba (`data/` de prueba, no los de `data/`): `chopo` (talable; madera / leña / residuo 0,4 / 0,2 / 0,15 m³; `s_madurez` 0,9; rebrota), `sauce` (talable; 0,1 / 0,15 / 0,1), `retama` (no talable; 0 / 0,02 / 0,03), `nopal` (no talable; 0 / 0 / 0,1; cosecha: `comida_kg_adulta` 6, `s_fructifica_min` 0,5, verano, `dia_inicio_fruto` 1, `dias_ventana` 15, `dias_maduracion` 8).
- Masas: madera y leña 600 kg/m³, comida 1 kg/kg; 12 colonos consumen 18 kg/día de comida (necesidades, F6).

Las 18 preguntas de la especificación las **decidió el usuario el 2026-11-27: las recomendadas, salvo la 13** (canteras y arcilla no son de recolección: sistema propio `produccion/mineria`). Los criterios reflejan esas decisiones; la columna «Depende de» indica en cuál se apoya cada uno. Recolección no tiene criterios de canteras ni de arcilla (CA-45 comprueba la frontera).

## Análisis de cobertura del requisito de comida (con números)

Es el requisito clave de `colonos/necesidades` (decisión del usuario, 2026-11-27, su pregunta 15): 18 kg/día, 540 kg iniciales, primera fuente antes del día 31, sin ella muerte hacia el día 41. Todos los cálculos son exactos y se reproducen en los criterios CA-30 a CA-36 y CI-01 a CI-05.

### 1. Lo que cubre hoy lo aprobado: cero

| Fuente | Aporte a la comida | Motivo |
|---|---|---|
| Vegetación aprobada | 0 kg | Ninguna especie da `comida`; el nopal da 0,1 m³ de residuo vegetal; la lista de recursos dice que la comida llega de «cultivos y recolección (sin especificar)» |
| Generación aprobada (arranque) | 0 kg | El arranque son chopos (madera y leña); las xerófilas dispersas son retama, romero y tomillo; el nopal no se coloca |
| Fauna (caza y pesca) | 0 kg | Alpha (mapa, fila 36) |
| Cultivos | sin especificación | MVP, pero sin cifras: no se puede contar |

**Con lo aprobado: la comida llega a 0 el final del día 30 (540 / 18 = 30) y el primer día de hambre es el 31.** La recolección **no cubre el requisito** con lo aprobado.

### 2. Lo que cubre con las propuestas (nopalera + cosecha de tunas)

Parámetros: `comida_kg_adulta` = 6, ventana verano (días 16–30), `dias_maduracion` = 8, `rend_frutos_kg_h` = 4, D = 200 m, v = 1,08 m/s, `carga_max_kg` = 20.

**a) Puente que hay que cubrir (F4).** Los días 31 a 76 incluidos: 46 × 18 = **828 kg**. Nopales necesarios: ⌈828 / 6⌉ = **138**.

**b) Sensibilidad al rendimiento por planta (F4).** `N_min = ⌈828 / kg⌉`:

| `comida_kg_adulta` (kg) | 3 | 4 | 6 (propuesto) | 9 | 12 |
|---|---|---|---|---|---|
| `N_min` | 276 | 207 | 138 | 92 | 69 |

**c) Trabajo del puente (F2).** `h_kg` = 1/(4 × `ef`) + 2 × 200 / (1,08 × 3600 × 20) = 0,25/`ef` + 0,0051 h/kg.

| `ef` | h/kg | kg por colono y día (8 h) | Horas para 828 kg | Horas para 960 kg (N = 160) |
|---|---|---|---|---|
| 1,0 | 0,2551 | 31,4 | 211,2 | 244,9 |
| 0,75 | 0,3384 | 23,6 | 280,2 | 324,9 |
| 0,5 | 0,5051 | 15,8 | 418,2 | 484,9 |

**d) Plazo del edificio de trabajo (primer edificio, 828 kg).** Días necesarios = horas / (plazas × 8), redondeado hacia arriba; el edificio debe estar **terminado antes del día** de la tabla (la cosecha ocupa los días de ese día al 30, ambos incluidos). Toda la fruta está madura desde el día 23 (k = 8), y el máximo madurado acumulado (F1) no limita ningún caso de la tabla:

| `ef` | Plazas | Días de trabajo | Edificio terminado antes del día |
|---|---|---|---|
| 1,0 | 4 (16 m²) | 7 (6,6) | **24** |
| 1,0 | 9 (36 m²) | 3 (2,9) | **28** |
| 0,5 | 4 (16 m²) | 14 (13,1) | **17** |
| 0,5 | 9 (36 m²) | 6 (5,8) | **25** |

Con todo el colectivo con `ef` = 0,5 y para la cosecha completa de 960 kg con 4 plazas se necesitan 484,9 h frente a 4 × 8 × 15 = 480 h disponibles: **no cabe**; hace falta un edificio mayor.

**e) Balance de varios años (F4), población fija de 12, 18 kg/día, 1.080 kg/año.** `S_k` es el stock al final de la ventana k; `P_k` el stock justo antes de la ventana k (el día antes de que empiece):

| N | Cosecha/año | Déficit/año | `S_1` (día 30) | `P_2` (día 75) | `S_2` (día 90) | `P_3` (día 135) | `S_3` (día 150) | Primer día de hambre |
|---|---|---|---|---|---|---|---|---|
| 138 | 828 | 252 | 828 | 18 | 576 | −234 | — | **123** (año 3) |
| 160 | 960 | 120 | 960 | 150 | 840 | 30 | 720 | **191** (año 4) |
| 540 | 3.240 | −2.160 (sobra) | — | — | — | — | — | nunca (la fruta sobra) |

(Con N = 540 el stock crece cada año; las pilas se llenan y el proceso para por falta de hueco: la fruta sobrante se pudre. No se tabulan los stocks porque el hueco de la pila los limita.)

**f) Conclusión que prueban estos números.** La recolección **no cubre** el requisito con lo aprobado. Con la cosecha del nopal y una nopalera de arranque de **≥ 138** adultos (propuesta: 160) **sí cubre el puente del primer año** (día 31 en adelante) y mantiene a 12 colonos unos **tres años**, siempre que: (1) exista un edificio de trabajo terminado a tiempo (tabla d), (2) haya un área con frutos activos y una pila con hueco para ≥ 828 kg (≈ 2,1 m³ aparentes), y (3) la población no crezca. **No cubre la comida sostenida** de una colonia que crece: es un **requisito a `agricultura/cultivos`** (especificación, «Requisitos que deja a otros sistemas»): cubrir 18 kg/día (1,5 kg por adulto) de forma continua desde el año 2, creciente con la población.

### 3. Leña (F5)

| Caso (necesidades) | `lena_invierno` (m³) | Talas (chopo, 0,2 m³) | Horas de tala (`ef` = 1) | Acarreo (kg) | Viajes de 20 kg | Horas de acarreo (D = 150 m) |
|---|---|---|---|---|---|---|
| Con vivienda | 3,0 | ⌈(3,0 − 1) / 0,2⌉ = 10 | 10 | 1.200 | 60 | 4,6 |
| Sin vivienda (al raso) | 4,5 | ⌈(4,5 − 1) / 0,2⌉ = 18 | 18 | 2.100 | 105 | 8,1 |

Con `lena_arranque_min_m3` = 5 m³ en las plantas de arranque (V21), el margen es de 3 m³ (con vivienda) o 1,5 m³ (al raso). **La leña del primer invierno está cubierta** con lo aprobado; cabe en una jornada de 4 plazas (32 h). Condición: el mismo edificio, área y pila, antes de que la pila inicial de 1 m³ se agote (fecha que fija el calor de necesidades). De paso, 10 a 18 chopos dan 4,0 a 7,2 m³ de madera, y con 18 se supera la madera de arranque (6 m³).

## Propios

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Depende de | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|------------|-----------------------------------|
| CA-01 | GIVEN, cada uno por separado: un tipo de recolección sin objetivo; sin recurso que dar; con un comando que no existe; con un modo de salida fuera de la lista; con trabajo ≤ 0; con una categoría o un atributo que no existen; `rend_frutos_kg_h` = 0 y −1; una especie talable sin madera, leña ni residuo (los tres 0); una especie con cosecha con `dias_maduracion` > `dias_ventana`; con `dia_inicio_fruto` + `dias_ventana` − 1 > `dias_por_estacion` WHEN arranca THEN se rechaza cada uno con un error que nombra el tipo o la especie y el campo. Con `rend_frutos_kg_h` = 0,5 (fuera del rango seguro, dentro del duro) y `rendimiento_min_tala_m3` = 0 se acepta | Reglas 2, 4, 5; Parámetros (validación) | — | automático |
| CA-02 | GIVEN una especie con cosecha sin ningún proceso que la pida WHEN arranca THEN se acepta con un aviso del validador (no error) | Parámetros (validación) | — | automático |
| CA-03 | GIVEN un mod que añade el tipo de recolección `recoger_junco` (objetivo `junco`, comando `cosechar`, categoría Recolección) y una cosecha de `junco` WHEN arranca THEN se acepta; el proceso aparece en las zonas con un área activa para él; con el mod ausente, no | Regla 2; Parámetros (para el modder) | — | automático |
| CA-04 | GIVEN una zona con un edificio de trabajo terminado (16 m²) y una pila WHEN el jugador delimita un área de recolección de 4 celdas contiguas dentro de la zona THEN existe en la fase 1 del paso siguiente, sin obra, sin coste, sin material y sin alterar terreno ni agua; la capacidad `recolectar` cuenta desde ese paso (zonas, regla 7); de 3 celdas, no contigua (diagonal), fuera de la zona o sobre un edificio se rechaza con la causa y la celda. Frontera: exactamente 4 celdas se acepta. Reducirla a 2 celdas después se acepta (la mínima solo al delimitar) | Regla 3; zonas, reglas 3 y 5 | — | automático |
| CA-05 | GIVEN, cada caso por separado, celdas con agua visible, con un camino, con una pasarela, con un montón suelto, con un acopio y con plantas WHEN se delimita un área que las incluye THEN se acepta en todos (la física decide qué se puede hacer dentro); el área no corta el paso ni cambia nada de lo que incluye | Regla 3 (sin restricción física) | — | automático |
| CA-06 | GIVEN un área nueva WHEN se consulta THEN `talar` y `recoger_frutos` están activos (por defecto); con solo `recoger_frutos`, `talar` está *Falta una capacidad* (`recolectar`) y `recoger_frutos`, operativo si hay fruta; con los dos desactivados, ambos *Falta una capacidad*; reactivar uno lo vuelve a poner operativo en el paso siguiente | Regla 3 (casillas por tipo); regla 10 | Pregunta 6 | automático |
| CA-07 | GIVEN dos zonas Z1 (con área, edificio y 4 colonos) y Z2 (con edificio y 4 colonos, sin área) y plantas elegibles solo en el área de Z1 WHEN trabajan THEN solo los colonos de Z1 recogen; los de Z2, con *Falta una capacidad*, no salen a recoger nada; ninguno recoge fuera de las áreas de su zona | Regla 3 (zona del colono) | — | automático |
| CA-08 | GIVEN plantas de prueba en un área con `talar` activo: un chopo vivo con S = 0,9 y σ = 1 (rinde 0,4 + 0,2 = 0,6 m³); un chopo con S = 0,1 y `s_base` = 0,1 (rinde 0); una retama; un nopal; un tocón; un chopo reservado por otro colono; un chopo muerto en pie WHEN se evalúa la elegibilidad THEN son elegibles el primero y el chopo muerto en pie; no lo son los demás (la retama y el nopal no son talables; el tocón no se tala; el reservado está ocupado; el de rendimiento 0 está bajo el umbral) | Regla 4; casos límite (tocón, S ≤ `s_base`) | Preguntas 7 y 8 | automático |
| CA-09 | GIVEN dos chopos jóvenes que rinden (madera + leña) 0,05 m³ y 0,049 m³ WHEN se evalúa THEN el de 0,05 es elegible (el umbral es ≥) y el de 0,049, no; con `rendimiento_min_tala_m3` = 0, ambos | Regla 4 (umbral; frontera) | Pregunta 8 | automático |
| CA-10 | GIVEN un chopo adulto elegible a 20 m de la pila y un colono con `ef` = 1 WHEN lo tala THEN tarda `horas_retirar_planta` = 1 h de trabajo efectivo (con `ef` = 0,5, 2 h); al completarse se emite el comando `talar`; vegetación aplica F11 (0,4 m³ de madera, 0,2 de leña, 0,15 de residuo) y deja la cepa o el tocón según sus reglas; las tres cantidades nacen **como un montón en la celda del chopo** (no en la pila); retirar el chopo con una obra de terraformación da lo mismo con el mismo trabajo | Reglas 2, 4, 7, 8; F2; recursos, regla 10 | Pregunta 4 | automático |
| CA-11 | GIVEN un chopo muerto en pie que conserva 0,186 m³ de madera WHEN se tala THEN da lo que le queda (F11 de vegetación), pasa a tocón y no le cuesta vigor a nadie; un tocón no es elegible (CA-08) | Regla 4; regla 11 | — | automático |
| CA-12 | GIVEN el nopal de prueba WHEN se evalúa F1 a lo largo de la ventana THEN con S ≥ 0,9, σ = 1: día 1 → 0,75 kg; día 2 → 1,5; día 4 → 3; día 7 → 5,25; día 8 al 15 → 6; con S = 0,45 → 3 kg tras la maduración; con S = 0,4 (< `s_fructifica_min`) → 0; con σ = 0,5 → 3 kg; muerto o tocón → 0; el día 16 de la estación, o el día 0 antes de `dia_inicio_fruto`, → 0 | F1 | — | automático |
| CA-13 | GIVEN un nopal con 6 kg madurados y 2 kg ya cosechados WHEN se consulta THEN `disponible` = 4 kg; al empezar la siguiente ventana `cosechado_p` vuelve a 0 y el disponible del día 1 es 0,75 kg; la fruta madura de cada planta se calcula desde la fecha, sin guardarse (CA-35) | F1; regla 5 | Propuesta a vegetación | automático |
| CA-14 | GIVEN un nopal que se cosecha en la ventana WHEN se compara el estado de la planta antes y después THEN su S, su σ, su posición, sus propágulos y su dispersión son idénticos (hash de la planta, salvo `cosechado_p`); cosechar no cambia la tabla de dispersión del año | Regla 5; regla 11 | Pregunta 9 | automático |
| CA-15 | GIVEN un nopal con fruta madura sin cosechar WHEN termina la ventana (día 31) THEN `disponible` = 0; los kg sin cosechar se suman al aporte de materia orgánica de la celda de la planta (vegetación F10) en el mismo paso; el recurso `comida` no recibe ninguna entrada; la masa no cuenta como extraída (recursos F4 sigue cuadrando) | Regla 5 (fruta caída); regla 11 | Pregunta 10; propuesta a vegetación | automático |
| CA-16 | GIVEN F2 con `ef` = 1, D = 200 m, v = 1,08 m/s, carga 20 kg WHEN se calcula THEN `h_kg` = 0,2551 h/kg y un colono de 8 h recoge 31,4 kg/día; con `ef` = 0,5, 0,5051 h/kg y 15,8 kg/día; con D = 0 (la planta en la pila), 0,25 y 32 kg/día; con carga 5 kg y D = 200 m, 0,25 + 0,0206 = 0,2706 h/kg | F2 | `carga_max_kg` (provisional) | automático |
| CA-17 | GIVEN 4 colonos con `ef` = 1 en frutos, D = 200 m y fruta madura de sobra WHEN pasa una jornada de 8 h THEN recogen unos 125,4 kg (4 × 8 / 0,2551); con 9 colonos, unos 282,2 kg (F3); con la fruta madura limitada a 60 kg en el área, recogen solo 60 kg y paran con «nada que recoger» | F3; regla 6 | — | automático |
| CA-18 | GIVEN un colono que recoge frutos con `carga_max_kg` = 20 WHEN ha recogido 20 kg THEN la carga nace **en tránsito** hacia la pila con hueco (recursos, regla 9, cuarta manera) con sitio apartado en el destino; nunca excede 20 kg; al llegar se deposita (operación indivisible: `comida` pasa de la carga a la pila en la misma fase); mientras viaja no cuenta en las existencias (recursos, regla 7) | Regla 8 (carga) | Pregunta 4 | automático |
| CA-19 | GIVEN una carga de 20 kg que llega a una pila que solo tiene hueco para 12 kg (se llenó por otra carga) WHEN se deposita THEN entran 12 kg y los 8 kg restantes quedan como montón en la celda libre más cercana (recursos, regla 9); no se pierde nada (F4 de recursos: entradas − salidas = existencias + tránsito + obra + montones) | Regla 8; casos límite (frutos) | — | automático |
| CA-20 | GIVEN una zona con tres pilas con hueco para comida: L1 (prioridad baja, a 3 m, id `a`), L2 (normal, a 8 m, id `b`), L3 (normal, a 8 m, id `c`) WHEN un colono deposita fruta THEN va a L2 (prioridad → distancia → identificador); con L3 a 5 m, a L3; con L2 y L3 sin hueco, a L1; con las tres sin hueco, el proceso está parado por la regla 9 (CA-24) y lo ya recogido queda como montón en su celda | Regla 8 (qué pila); almacenamiento, regla 4 | — | automático |
| CA-21 | GIVEN el chopo de CA-10 a 500 m de la pila, en una zona con una pila con hueco WHEN se tala THEN la madera, la leña y el residuo nacen como un montón **en la celda del chopo**, nunca en la pila; el transportista de prueba los lleva después a la pila (el montón vale un nivel por debajo de baja: almacenamiento, regla 6); no hay entrada de recursos en la pila hasta que llegan. Un productor de prueba que nazca en la pila local (opción 4c) sería otro comportamiento | Regla 8 (no nace en la pila); recursos, regla 9 | Preguntas 4 y 16 | automático |
| CA-22 | GIVEN una zona con área activa, edificio y una pila llena (leña y madera sin hueco) WHEN se consulta `talar` THEN *Detenido por el productor* con motivo «sin hueco»; si se vacía parte de la pila, `talar` reanuda en el paso siguiente; con la pila vacía pero con límite de leña y de madera en 0, también «sin hueco»; con una zona **sin pila**, «sin hueco» (la regla 9 prevalece sobre zonas, CA-22 de zonas para esta fuente) | Regla 9; zonas, regla 7 | Pregunta 5 | automático |
| CA-23 | GIVEN una pila con hueco para exactamente 0,6 m³ de leña (1,2 m³ aparentes con el factor de apilado 2,0), límite de madera 0, y 10 chopos elegibles (0,2 m³ de leña cada uno) WHEN el equipo talar trabaja con transportistas lentos (los montones no llegan en 5 pasos) THEN se talan 3 chopos y no más (3 × 0,2 = 0,6 m³ de leña ya ocupan el hueco aunque los montones no hayan llegado); cuando los transportistas llevan los montones y la leña se consume, `talar` reanuda | Regla 9 (hueco menos lo pendiente) | Pregunta 5 | automático |
| CA-24 | GIVEN un área con solo plantas que no son talables ni cosechables y fuera de la ventana de fruta WHEN se consulta THEN `talar` y `recoger_frutos` están *Detenido por el productor* («nada que recoger»): sin error ni aviso; cuando llega el verano, `recoger_frutos` pasa a operativo sin que el jugador haga nada | Regla 5; regla 6; casos límite | — | automático |
| CA-25 | GIVEN la zona con proceso `recoger_frutos` WHEN faltan, por separado y a la vez, el edificio (ancla), el área (capacidad), la plaza y el hueco THEN el estado es el primero que falla en el orden fijo de zonas (ancla → capacidad → plazas → detenido por el productor) y el panel lista lo demás; ningún texto menciona lo que podría pasar | Regla 10; zonas, regla 7 | — | automático |
| CA-26 | GIVEN dos colonos que eligen el mismo chopo en el mismo paso WHEN se aplican los comandos THEN gana el de menor identificador; el otro elige otra planta en el paso siguiente; para frutos, las reservas de kilos se atienden en el mismo orden y la última se acorta a lo disponible; con el orden de los colonos invertido, el resultado es el mismo (el criterio es el identificador, no el orden de llegada) | Regla 6; casos límite | — | automático |
| CA-27 | GIVEN tres chopos elegibles C1 (id 1, a 40 m de la pila), C2 (id 2, a 25 m) y C3 (id 3, a 25 m) WHEN un colono elige THEN elige C2 (la más cercana a la pila; empate con C3 por identificador); si la pila cambia de celda, la elección sigue el nuevo orden; con el mismo estado y la misma semilla, siempre la misma | Regla 6 (elección) | Pregunta 17 | automático |
| CA-28 | GIVEN un chopo elegible con agua profunda encima (lámina ≥ `profundidad_visible_min_m` + histéresis) WHEN se evalúa THEN no es elegible; si el agua llega durante la tala, el trabajo espera sin perderse y la reserva se mantiene; al bajar el agua, continúa con las horas ya hechas | Regla 6 (alcanzable); casos límite | — | automático |
| CA-29 | GIVEN un colono talando un chopo WHEN una obra de terraformación retira ese chopo en el mismo paso THEN la obra se aplica antes (orden de `partida/tiempo`); la tala se cancela y el trabajo se libera; la planta no entrega dos veces; el colono elige otra | Casos límite (obra retira la planta) | — | automático |
| CA-30 | GIVEN el escenario de **datos aprobados** (vegetación sin cosecha, sin nopalera), 12 colonos y 540 kg de comida WHEN pasan 40 días THEN `recoger_frutos` no tiene objetivo (*Detenido: nada que recoger*), la `comida` extraída por recolección es 0 kg, el stock llega a 0 al final del día 30 y el primer día de hambre es el 31 (el doble de necesidades marca la carencia) | Regla 12; análisis 1 | Pregunta 1 | automático |
| CA-31 | GIVEN F4 con `consumo_dia` = 18, `comida_inicial` = 540, `dia_siguiente_fruta` = 76 WHEN se calcula THEN `H_puente` = 828 kg; `N_min` = 138 con 6 kg por planta; 276 con 3 kg; 207 con 4; 92 con 9; 69 con 12 (tabla b del análisis); con `comida_kg_adulta` = 5,5 (no entero), `N_min` = ⌈828 / 5,5⌉ = 151 (el redondeo es hacia arriba) | F4; análisis 2a, 2b | Pregunta 3 | automático |
| CA-32 | GIVEN F4 con N = 160, 138 y 540 WHEN se evalúa el balance anual THEN: N = 160 → `S_1` 960, `P_2` 150, `S_2` 840, `P_3` 30, `S_3` 720, hambre desde el día 191; N = 138 → 828, 18, 576, −234, hambre desde el día 123; N = 540 → nunca hay hambre (fruta de sobra) | F4; análisis 2e | Pregunta 2 | automático |
| CA-33 | GIVEN F2 y F3 con `ef` = 1, 0,75 y 0,5 WHEN se calculan las horas del puente THEN 211,2 / 280,2 / 418,2 h para 828 kg y 244,9 / 324,9 / 484,9 h para 960 kg (tabla c); y el plazo del edificio con 4 y 9 plazas: 24 y 28 con `ef` = 1; 17 y 25 con `ef` = 0,5 (tabla d); con `ef` = 0,5 y 4 plazas, 960 kg no caben (484,9 h > 480 h) | F2, F3; análisis 2c, 2d | — | automático |
| CA-34 | GIVEN F5 con los valores de necesidades WHEN se calcula THEN con vivienda 10 talas, 10 h, 1.200 kg y 60 viajes; al raso 18 talas, 18 h, 2.100 kg y 105 viajes; con `lena_inicial` = 0, 15 y 23 talas; con la leña de arranque (5 m³) el margen es de 3 y 1,5 m³ | F5; regla 13 | — | automático |
| CA-35 | GIVEN el estado de recolección y de fruta tras ejecutar 100 días sin comandos, sin plantas elegibles y sin colonos que trabajen WHEN se compara con el inicial THEN el hash de recolección es idéntico (nada avanza por tick; la fruta se calcula por fecha al leerse y no se guarda) | Regla 14; F1 | — | automático |
| CA-36 | GIVEN cualquier comando de recolección (`talar`, `cosechar`, entradas de recursos, casillas del área) emitido en el paso *k* WHEN se ejecuta THEN se aplica en la fase 1 del paso *k* + 1 en el orden total de `partida/tiempo`; un comando que deja de ser posible al aplicarse (planta ya retirada) se rechaza sin cambios y libera el trabajo | Regla 14 | — | automático |
| CA-37 | GIVEN la misma semilla, el mismo escenario y los mismos comandos WHEN se ejecuta dos veces, y a 1x, 5x y 50x THEN el hash de recolección, las plantas taladas, los kilos recogidos y las existencias son idénticos; recolección no consume números aleatorios | Regla 14 (determinismo; misma velocidad) | — | automático |
| CA-38 | GIVEN una zona con área, edificio y pila WHEN se intenta, desde cualquier comando, asignar un colono a una planta o a un área, elegir qué planta se tala, mandar cosechar, crear o mover `comida` o `lena` a mano THEN no existe tal comando; las únicas acciones del jugador son zonas, áreas (y sus casillas), edificios, pilas, límites y prioridades | Regla 15; recursos, regla 13 | — | automático |
| CA-39 | GIVEN el panel de la zona de recolección en cualquier estado (con hueco, sin hueco, sin fruta, sin ancla, ventana abierta, ventana cerrada) WHEN se recogen todos los textos y eventos que emite recolección THEN ninguno contiene «se acabará», «faltará», «podría» ni equivalentes de predicción; los avisos de recolección propios son 0 (el hambre es de necesidades) | Regla 16; principio transversal | — | automático |
| CA-40 | GIVEN un edificio de trabajo de recolección con carga en camino WHEN se desmantela THEN los procesos pasan a *Falta el elemento ancla* en el mismo paso en que termina el desmantelamiento (mientras dura, sigue funcionando: obras, regla 10); los colonos con carga la depositan en la pila y quedan libres para `colonos/trabajo` | Casos límite (edificio) | — | automático |
| CA-41 | GIVEN una pila a la que llega un colono con carga y que pasa a Con agua o En retirada WHEN llega THEN la carga se deja según almacenamiento (reglas 11 y 12): como último recurso, un montón en la celda libre más cercana; nunca se tira | Casos límite (frutos) | `colonos/transporte` | automático |
| CA-42 | GIVEN una secuencia de 10 000 comandos y pasos aleatorios con semilla fija (áreas, casillas, plantas que aparecen y mueren, colonos que se mueven, pilas que se llenan, obras que retiran plantas, ventanas de fruta) WHEN se aplican THEN, al final de cada fase: ninguna planta está reservada por dos colonos para talar; ningún colono lleva más de `carga_max_kg`; `comida` extraída = existencias + tránsito + montones + consumida (recursos, F4); toda cosecha ≤ `maduro` de su planta; ninguna planta con S < `s_fructifica_min` da fruta; el hash coincide entre dos ejecuciones | Reglas 5, 6, 8, 14; F1; recursos F4 | — | automático |
| CA-43 | GIVEN un nopal cargado de tunas, un colono recogiéndolas y un montón de leña junto a un chopo talado WHEN se toma una captura en verano THEN se ven las tunas en la planta (menos tras recoger), el colono con la cesta, el montón y el tocón; no hay marca, valla ni cartel del área fuera de la herramienta de zonas | Requisitos visuales | — | captura |
| CA-45 | GIVEN el catálogo de tipos de recolección del MVP y un mod de datos que declare un tipo cuyo comando o recurso extrae de la columna de estratos (roca, arcilla, grava) WHEN arranca el juego THEN el MVP solo trae `talar` y `recoger_frutos`, ninguno de los dos actúa sobre celdas de roca o arcilla (no hay tipo `extraer`), y un tipo que pida extraer del subsuelo se rechaza nombrando el tipo: es de `produccion/mineria` | Regla 2; frontera con minería (pregunta 13) | Pregunta 13 | automático |
| CA-44 | GIVEN 200 nopales con fruta y 12 colonos recogiendo WHEN se mide el coste por paso THEN el cálculo de fruta por fecha y la elección de plantas caben en el presupuesto de la fase de recolección (valor fijado por el ADR de rendimiento) | Pendiente de arquitectura | ADR | soak |

## De integración

Con zonas, almacenamiento, recursos y los dobles de trabajo, transporte, edificios y vegetación (con las propuestas aplicadas). Las que dependen de sistemas sin especificar se marcan «por definir» hasta que existan.

| ID | Criterio (GIVEN / WHEN / THEN) | Sistemas | Depende de | Tipo |
|----|--------------------------------|----------|------------|------|
| CI-01 | **El puente de la comida, caso nominal.** GIVEN 12 colonos con `ef` = 1, 540 kg de comida, una nopalera de 160 nopales adultos de 6 kg a una distancia media de 200 m de la pila, una zona con área activa y pila (hueco para 1.000 kg), y un edificio de trabajo de 16 m² (4 plazas) terminado al principio del día 23 WHEN pasan los días 1 a 80 THEN el stock de comida **no llega nunca a 0** (mínimo ≥ 18 kg por día), no hay ningún colono En carencia de comida, se recogen ≥ 828 kg en la ventana (960 con colonos libres), y el primer kilo llega a la pila **antes del final del día 30** | recolección, zonas, almacenamiento, recursos, necesidades, vegetación (propuesta), generación (propuesta), edificios (doble) | Preguntas 1 a 3 y 11 | automático |
| CI-02 | **El puente con edificio tardío.** GIVEN el escenario de CI-01 con el edificio terminado al principio del día 25 (4 plazas, `ef` = 1) WHEN pasan los días 1 a 80 THEN se recogen menos de 828 kg en la ventana y el stock llega a 0 antes del día 76 (lo máximo en 6 días es 6 × 125,4 = 752 kg): hay hambre en algún día entre el 31 y el 75 (hacia el día 72); el hambre es la que muestra necesidades y recolección no emite ningún aviso. Con el edificio al principio del día 24, se recogen 7 × 125,4 = 878 kg ≥ 828 y no hay hambre | recolección, zonas, necesidades | Pregunta 11 | automático |
| CI-03 | **El puente con rendimiento bajo.** GIVEN el escenario de CI-01 con `comida_kg_adulta` = 3 kg (N = 160, 480 kg al año) WHEN pasan los días 1 a 80 THEN la cosecha es de 480 kg y el stock llega a 0 hacia el día 57 (480 / 18 = 26,7 días tras el día 30): hay hambre; con N = 276 (tabla b), no | recolección, vegetación (doble), necesidades | Pregunta 3 | automático |
| CI-04 | **El primer año completo con 160 nopales.** GIVEN el escenario de CI-01 WHEN pasan 200 días (hasta el año 4 día 20) con 12 colonos, sin crecimiento y sin cultivos THEN el primer día de hambre es el **191**; los años 2 y 3 no tienen hambre; los stocks coinciden con el análisis 2e (960, 840, 720 al final de cada ventana) con una tolerancia de ± 1 kg por redondeo | recolección, necesidades | Pregunta 2 | automático / soak |
| CI-05 | **Sin nopalera: lo aprobado.** GIVEN el escenario de CI-01 con los datos aprobados (sin nopalera ni cosecha) WHEN pasan 45 días THEN no se recoge nada de comida, el stock llega a 0 al final del día 30 y el primer día de hambre es el 31; los colonos mueren hacia el día 41 (necesidades, su pregunta 15); es la demostración de que la recolección no cubre el requisito con lo aprobado | recolección, necesidades, vegetación aprobada | Pregunta 1 | automático |
| CI-06 | **Leña del primer invierno.** GIVEN 12 colonos, la leña de arranque (5 m³ en pie en 25 chopos de 0,2 m³), 1 m³ en la pila del campamento, una zona con área (tala activa), edificio de 16 m² terminado, pila con hueco para 8 m³ aparentes y el calor de necesidades de CI-06 WHEN llega el primer invierno THEN la pila de leña nunca llega a 0 con vivienda (3,0 m³) ni al raso (4,5 m³); se talan entre 10 y 18 chopos y esa leña llega a la pila antes de que el calor la gaste; se tala un chopo adicional solo cuando hay hueco (CA-23); los chopos talados rebrotan según vegetación | recolección, necesidades, vegetación, almacenamiento | — | automático / soak |
| CI-07 | **Leña y madera de arranque.** GIVEN el escenario de CI-06 WHEN se talan 18 chopos THEN la madera acumulada (7,2 m³) más la que quede en pie no baja de `madera_arranque_min_m3` = 6 m³ (generación, V16): el jugador puede construir la pasarela y el muro de madera si dibujó el área para tala sin vaciar el soto; con un límite de leña de 3,0 m³ y un límite de madera de 0 en la pila se talan 15 chopos y no más (3,0 / 0,2); con límite de leña de 3,0 m³ y de madera de 3,0 m³ se talan 15 (manda la leña, que es la que sigue teniendo hueco: la regla 9 para solo cuando no hay hueco para ninguna de las dos) y la madera que pasa del límite queda en montones | recolección, almacenamiento, generación | Pregunta 5 | automático |
| CI-08 | **Todos los procesos a la vez.** GIVEN una zona con 4 plazas, `talar` y `recoger_frutos` operativos con prioridad normal y fruta y leña pendientes WHEN trabaja el doble de `colonos/trabajo` THEN ambos reciben horas según prioridades y cuellos de botella (trabajo), nunca quedan los cuatro colonos en un proceso sin hacer el otro cuando los dos están operativos y con la misma prioridad; con `recoger_frutos` en alta, los 4 en frutos hasta agotar la fruta madura | recolección, zonas, trabajo (doble) | `colonos/trabajo` (por definir) | automático (por definir) |
| CI-09 | **Los montones de la tala.** GIVEN 10 chopos talados con sus montones en el soto y un transportista de prueba WHEN pasan los pasos THEN los 10 montones (madera, leña, residuo) llegan a la pila con hueco (el residuo se queda en montón: su límite es 0); la leña y la madera cuentan en las existencias al llegar y no antes (recursos, regla 7); el residuo sigue como montón y se pudre (recursos, regla 9) | recolección, almacenamiento, recursos, transporte (doble) | `logistica/transporte` (por definir) | automático (por definir) |
| CI-10 | **Misma obra y tala.** GIVEN un encargo de terraformación cuya huella incluye 5 chopos talables y un área de recolección sobre los mismos chopos WHEN trabajan ambos THEN cada chopo lo atiende uno solo (el primero que llega en el orden de `partida/tiempo`); si lo retira la obra, la recolección elige otro; si lo tala la recolección, la obra no lo retira (ya no está); el material que da es el mismo y la obra no paga la tala (tramo de traslado de terraformación, regla 13) | recolección, terraformación, vegetación | — | automático |
| CI-11 | **Soak de recolección.** GIVEN la semilla fija del escenario nominal WHEN se ejecuta `/soak-test` 5 años (300 días) con 12 colonos THEN el hash de recolección es el mismo entre dos ejecuciones; sin fugas de memoria ni deriva del coste por paso; las métricas de salud de la especificación (kilos recogidos, plantas taladas, procesos parados por motivo, fruta caída) se registran por día y no hay regresión frente a la referencia de CI-04 | todos | — | soak |

## Cobertura de requisitos

| Requisito o regla | Criterios |
|---|---|
| Regla 1 (qué es) | CA-10, CA-42, CI-05 |
| Regla 2 (tipos) | CA-01, CA-03 |
| Regla 3 (área) | CA-04, CA-05, CA-06, CA-07 |
| Regla 4 (qué se tala) | CA-08, CA-09, CA-10, CA-11 |
| Regla 5 (frutos) | CA-12, CA-13, CA-14, CA-15, CA-24 |
| Regla 6 (elección y reserva) | CA-17, CA-24, CA-26, CA-27, CA-28 |
| Regla 7 (trabajo) | CA-10, CA-16, CA-33 |
| Regla 8 (destino de lo recogido) | CA-10, CA-18, CA-19, CA-20, CA-21 |
| Regla 9 (parada por hueco) | CA-22, CA-23, CI-06, CI-07 |
| Regla 10 (procesos en zona) | CA-06, CA-25, CI-08 |
| Regla 11 (regeneración) | CA-11, CA-14, CA-15 |
| Regla 12 (comida) | CA-30 a CA-33, CI-01 a CI-05 |
| Regla 13 (leña) | CA-34, CI-06, CI-07 |
| Regla 14 (ritmo y determinismo) | CA-35, CA-36, CA-37, CI-11 |
| Regla 15 (lo que el jugador no puede) | CA-38 |
| Regla 16 (avisos y estados) | CA-25, CA-39 |
| F1 | CA-12, CA-13 |
| F2, F3 | CA-16, CA-17, CA-33 |
| F4 | CA-31, CA-32, CI-01 a CI-05 |
| F5 | CA-34, CI-06 |
| Casos límite (obra retira planta, edificio, agua, pila) | CA-28, CA-29, CA-40, CA-41 |
| Requisitos visuales | CA-43 |
| Rendimiento (ADR) | CA-44 |
