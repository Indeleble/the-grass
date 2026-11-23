---
titulo: Hidrología
sistema: agua/hidrologia
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
---

# Hidrología

## Resumen

Simula todo el agua del valle de forma continua: el río que entra por el borde, con años secos y húmedos; el agua superficial, que sigue la gravedad y forma charcas y crecidas; la humedad del suelo, que leen suelo, vegetación y cultivos; y un acuífero que devuelve al cauce lo que se infiltró. El jugador no la maneja: cambia el terreno y la vegetación, y el agua responde. La única forma de tener más agua es retenerla (D14).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (bloque fundacional)` · Depende de: `mundo/generacion-del-mapa, mundo/clima y partida/tiempo (contrato), mundo/suelo y ecologia/vegetacion (contrato provisional)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §3 Estacional: el verano es la estación crítica; crecidas, sequías y desbordes forman parte del año.
- §4 Terreno y agua: el agua sigue la gravedad, los cuerpos de agua emergen, hay inundaciones y no hay contaminación (D12); modelo simplificado y creíble.
- §4 Clima y estaciones: clima regional como parámetro; la vegetación solo cambia el microclima (D14).
- D34: la tecnología no cierra el balance de agua sin ecosistema. D37: el antiguo río con caudal mínimo.
- §9 Anti-pilares: sin física de fluidos real; sin congelación del agua.
- Lore 6.2 (agua): precipitación, escorrentía, infiltración, retención, evaporación, acuíferos, caudales y humedales.

## Visión general

La hidrología simula todo el agua del valle de forma continua, en todo el mapa y no solo cerca de la cámara (R-04). No es física de fluidos (B: water H-01): es un balance de agua que sigue la gravedad sobre el terreno, con cinco partes que se pasan agua entre sí:
- **El río que entra por el borde aguas arriba** (D37), con un caudal que cambia con las estaciones y que algunos veranos puede cortarse. Lo que sale por el borde aguas abajo se pierde.
- **El agua superficial:** baja por la pendiente, se acumula en las depresiones formando charcas y lagos, desborda por el punto más bajo cuando se llena y crece en las crecidas (D12). Ningún cuerpo de agua tiene tamaño fijo: su forma sale del volumen que guarda y de la geometría del terreno (B: water H-02b).
- **La humedad del suelo** de cada sitio: la infiltración la sube y la evaporación la baja. Hidrología la calcula; suelo, vegetación y cultivos la leen.
- **El acuífero:** lo recarga el agua que se infiltra más allá del suelo, y descarga despacio hacia el cauce y las zonas bajas. Es el caudal base que mantiene el arroyo cuando no llueve.
- **Las salidas:** evaporación, consumo (colonos, riego) y la salida aguas abajo.

El jugador no maneja la hidrología directamente. Cambia el terreno (terraformación, canales, diques) y la vegetación, y el agua responde: un canal más bajo que el terreno lleva el agua porque el flujo no distingue lo natural de lo construido (B: water, "El flujo sigue el terreno"). Con la lluvia regional fija (D14), la única forma de tener más agua en el valle es retenerla: la vegetación aumenta la infiltración y reduce la evaporación, y el acuífero devuelve esa agua al río meses después. Ese es el bucle del pilar 1.

Sin hidrología no hay juego: el agua decide dónde hay vida, dónde se cultiva y dónde se puede vivir. En el MVP el agua no erosiona ni deposita sedimento; queda para más adelante (elección del usuario, 2026-11-21).

## Fantasía del jugador

El jugador no toca el agua: la lee y la prepara. En primavera el arroyo baja lleno y las charcas de los meandros brillan. En verano la charca se encoge, el borde de grava queda al aire y algunos años el río deja de entrar por el borde. Lo que el jugador hizo antes (un dique, una charca excavada, vegetación junto al agua) decide si la colonia pasa el verano con holgura o mirando el lecho seco (§3; pilar 2: condiciones, no órdenes).

La recompensa llega con los años. Después de reforestar las laderas y la ribera, el arroyo aguanta un verano entero que antes lo habría cortado. No ha llovido más (D14): el valle ha aprendido a guardar el agua, que se infiltró en invierno y vuelve al cauce desde el acuífero (pilar 1). El jugador lo ve en el mundo y no en un número (principio transversal).

Momento de referencia: el primer verano en que el jugador comprueba que el agua sigue corriendo junto a la ribera que plantó, mientras aguas arriba, donde no plantó, el lecho está seco.

## Diseño detallado
### Reglas

1. **Gravedad (B: water H-01).** El agua superficial solo va hacia donde su superficie queda más baja (terreno más lámina de agua). Nada la sube, salvo obras que gasten trabajo o energía (`agua/obras-hidraulicas`, más adelante).
2. **Entrada por el borde (D37).** El caudal de entrada es el `caudal_entrada_m3s` de la estación por el factor del tipo de año (F1). Es alto en primavera, medio en otoño e invierno y bajo en verano (B: water, "Balances estacionales", con el río en lugar de los manantiales). El factor anual (años secos y húmedos) es de `mundo/clima`; mientras clima no exista, sale de una secuencia determinista por semilla con los parámetros de `data/`. En un año seco, el caudal de verano puede llegar a 0 (elección del usuario, 2026-11-21). **El primer año nunca es seco** (elección del usuario, 2026-11-21).
3. **Lluvia.** Cae sobre todo el mapa según la estación (contrato con clima; fija en `data/` mientras no exista). Lo que el suelo admite se infiltra y el resto escurre.
4. **Escorrentía.** El agua que no se infiltra baja por la pendiente y se concentra en las ramblas y en el cauce.
5. **Acumulación (B: water, "La acumulación es emergente").** En cada depresión el agua guarda un volumen. Se ve como charca o lago solo si su profundidad supera `profundidad_visible_min_m`. Cuando la depresión se llena, desborda por su punto más bajo. Un lecho seco o un meandro abandonado al que llega agua vuelve a llevarla, sin regla especial (B: water H-17).
6. **Infiltración.** El agua pasa al suelo según el sustrato (grava y arena mucho, limo medio, arcilla poco, roca casi nada) y según la vegetación, que la aumenta. Un suelo saturado no admite más. Junto al agua, la humedad se extiende de lado hasta `alcance_humedad_lateral_m` (B: world-generation, "Simulación hídrica"; B: water H-13).
7. **Humedad del suelo (de 0 a 100, D3).**
   - Sube con la infiltración.
   - Baja con la evaporación, que depende de la estación y del microclima; la vegetación da sombra y la reduce.
   - Baja también con lo que consumen las plantas, que es dato de vegetación.
   - Por encima de la capacidad de retención del sustrato, el exceso percola al acuífero.
8. **Acuífero (elección del usuario, 2026-11-21).** Es un depósito por zona amplia del mapa. Lo recarga la percolación. Descarga despacio hacia el cauce y las zonas bajas, y descarga más cuanto más lleno está. Tiene un tope: lleno, ya no admite más y el agua sigue por la superficie. En el futuro expone el nivel freático para los pozos (`agua/obras-hidraulicas`).
9. **Evaporación del agua libre:** según la estación, reducida por la vegetación de la orilla (B: water, "Crecer un foco de agua existente").
10. **Consumo.** Beber, regar o mover un molino son comandos de otros sistemas que retiran agua de un sitio concreto. Nunca se retira más de la que hay.
11. **Salida.** El agua sale del mapa solo por los puntos de salida del río: las celdas del borde aguas abajo que ocupa el cauce (`mundo/generacion-del-mapa`, regla 7). El resto de los bordes no deja pasar agua; generación drena el terreno hacia el cauce para que no se forme un lago contra el borde.
12. **Crecidas (D12).** Emergen de los picos de caudal de entrada y de la lluvia, sin guion. Una crecida ordinaria (el pico de un año normal) no puede subir el agua más de `altura_terraza_inicio_min_m` sobre el cauce: es el contrato F3 con generación. Las extraordinarias llegan con los años húmedos que defina clima. Hidrología marca qué sitios se inundan; los daños, si los hay, son de construcción.
13. **Respuesta al terreno.** Cualquier cambio de altura (terraformación, canales, diques) entra en vigor de inmediato y el agua se redistribuye con estas mismas reglas. La simulación no distingue lo natural de lo construido (B: water, "El flujo sigue el terreno").
14. **Asentamiento inicial.** La partida empieza en primavera (elección del usuario, 2026-11-21). Tras la generación, el valle se simula con las condiciones de primavera hasta que el volumen total de agua superficial varíe menos de `umbral_asentamiento` durante `dias_estables_asentamiento`. El acuífero no se simula hasta llenarse: empieza en `nivel_acuifero_inicial`, porque llenarlo de verdad llevaría años de juego.
15. **Ritmos y determinismo.** El agua superficial avanza con el reloj hidrológico (→ ADR); la humedad del suelo y el acuífero, con paso diario (R-05). Todas las tasas se expresan por día de juego, así que la duración del día (D18) no cambia los balances. Misma semilla y mismas órdenes dan el mismo agua en el mismo equipo. Entre equipos distintos se admite una pequeña tolerancia (respuesta del usuario en R-04).
16. **Fuera del MVP:** erosión y sedimento (elección del usuario, 2026-11-21), contaminación (D12) y congelación (B: water H-21). La lluvia nunca cambia por lo que haga el jugador (D14).

### Estados y transiciones

| Estado | Condición | Pasa a |
|---|---|---|
| Seco | Humedad < `humedad_seco_max` | Húmedo, cuando le llega agua |
| Húmedo | Humedad ≥ `humedad_seco_max`, sin lámina visible | Seco, por evaporación; Con agua |
| Con agua | Lámina ≥ `profundidad_visible_min_m` (cauce, charca, lago) | Húmedo, al bajar del umbral; Inundado |
| Inundado | Con agua donde con caudal normal no la habría (llanura en crecida) | Con agua, cuando baja la crecida |

El cauce, además, está **corriente** o **cortado** (sin agua visible en algún tramo). Es la señal del verano seco.

### Interacción con otros sistemas

| Sistema | Entra a hidrología | Sale de hidrología | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Terreno, columna de estratos, mapa estático del agua (con puntos de entrada y salida) y punto de inicio | Agua asentada | Generación: terreno. Hidrología: asentamiento |
| mundo/clima, partida/tiempo | Lluvia y evaporación por estación, factor anual | — | Clima (contrato; fijo en `data/` mientras no exista) |
| mundo/suelo | Retención y permeabilidad por sustrato (fijas en `data/` mientras no exista) | Humedad del suelo | Hidrología (humedad) |
| ecologia/vegetacion | Aumento de infiltración, sombra, consumo de las plantas (fijos en `data/` mientras no exista) | Humedad del suelo, agua cercana | Vegetación (sus efectos); hidrología (la humedad) |
| mundo/terraformacion, agua/obras-hidraulicas | Cambios de terreno y obras (comandos) | Redistribución del agua | Ellos (el cambio); hidrología (la respuesta) |
| agua/riego, colonos/necesidades, energia/mecanica | Extracciones (comandos) | Agua disponible y caudal por sitio | Hidrología |
| construccion/edificios, construccion/obras | — | Sitios inundados | Hidrología (el dato); construcción (los daños) |
| logistica/caminos | `factor_infiltracion_camino` por sitio | Profundidad del agua; exceso de agua del día por sitio (`agua_disponible − I`, F2), para el barro | Hidrología (el dato); caminos (su factor y el barro) |
| interfaz/capas-de-informacion | — | Humedad, profundidad, flujo, acuífero | Hidrología (el dato) |

## Fórmulas

Especificación de intención (decisión del usuario, 2026-11-21): se formulan los balances, no el método numérico. Cómo se mueve el agua superficial celda a celda (tuberías virtuales, LISFLOOD-FP u otro) es del ADR del spike R-04. Los modelos de suelo simplifican el balance de "cubo" de FAO-56 (Allen et al., 1998): una sola capa de suelo y evaporación proporcional a la humedad. Todas las tasas son por día de juego.

### F1. Caudal de entrada

La fórmula Q_entrada se define como:

`Q_entrada = caudal_entrada_m3s[e] × factor(e, tipo_año)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| caudal_entrada_m3s[e] | float | 0–2 | m³/s | data/ | Caudal de un año normal en la estación e |
| factor(e, tipo_año) | float | 0–2 | — | calculado | 1 en año normal; `factor_anio_seco` fuera del verano y 0 en verano en año seco; `factor_anio_humedo` en año húmedo |
| tipo_año | enum | normal, seco, húmedo | — | calculado | Se sortea con la semilla con `prob_anio_seco` y `prob_anio_humedo`; el año 1 es siempre normal (contrato con clima) |

**Rango de salida:** de 0 a `caudal_entrada_m3s[primavera] × factor_anio_humedo`.
**Ejemplo:** verano normal: 0,03 m³/s × 1 = 0,03 m³/s. Verano seco: 0.

### F2. Infiltración diaria

La fórmula I se define como:

`I = min(agua_disponible, k_infiltracion_mm_dia[sustrato] × factor_infiltracion_camino × (1 + mejora_veg × cobertura) × (1 − H / 100))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| agua_disponible | float | ≥ 0 | mm/día | calculado | Lluvia más lámina de agua sobre el sitio |
| k_infiltracion_mm_dia[sustrato] | float | 1–1000 | mm/día | data/ | Capacidad de infiltración del sustrato (de suelo; provisional) |
| factor_infiltracion_camino | float | 0–1 | — | data/ | 1 sin camino; si hay camino o sendero, el valor de su tipo (de `logistica/caminos`, regla 9) |
| mejora_veg | float | 0–1 | — | data/ | Cuánto aumenta la infiltración la vegetación (de vegetación; provisional) |
| cobertura | float | 0–1 | — | calculado | Cobertura vegetal del sitio (de vegetación) |
| H | float | 0–100 | % | calculado | Humedad del suelo (F3) |

**Rango de salida:** de 0 a `k_infiltracion_mm_dia × 2`. Con el suelo saturado (H = 100), I = 0: es el freno del bucle vegetación → agua.
**Ejemplo:** limo (50 mm/día), `mejora_veg` 0,5 con cobertura 0,5 y H = 40: 50 × 1,25 × 0,6 = 37,5 mm/día como máximo.

### F3. Agua del suelo (cubo)

La fórmula se define como:

`W' = W + I − E_suelo − T_plantas` · `P = max(0, W' − W_max)` · `W = clamp(W', 0, W_max)` · `H = 100 × W / W_max`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| W | float | 0–W_max | mm | calculado | Agua guardada en el suelo |
| W_max | float | 5–200 | mm | data/ | `retencion_mm[sustrato]` (de suelo; provisional). Mínimo 5 mm, incluso en roca |
| I | float | ≥ 0 | mm/día | calculado | F2 |
| E_suelo | float | ≥ 0 | mm/día | calculado | F4 |
| T_plantas | float | ≥ 0 | mm/día | calculado | Consumo de las plantas (de vegetación) |
| P | float | ≥ 0 | mm/día | calculado | Percolación al acuífero |
| H | float | 0–100 | % | calculado | Humedad del suelo, el parámetro que leen suelo, vegetación y cultivos |

**Rango de salida:** H de 0 a 100. Si W_max fuera 0, H no existiría: por eso el mínimo es 5 mm, y la validación de datos lo exige.
**Ejemplo:** arcilla (200 mm) con W = 150, I = 10, E = 4 y T = 2: W' = 154, sin percolación, H = 77.

### F4. Evaporación

Las fórmulas se definen como:

`E_suelo = ET0[e] × (1 − sombra_veg × cobertura) × H / 100`
`E_libre = ET0[e] × (1 − sombra_orilla × cobertura_orilla)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| ET0[e] = `et0_mm_dia`[e] | float | 0–10 | mm/día | data/ | Demanda de evaporación de la estación (contrato con clima; provisional) |
| sombra_veg, sombra_orilla | float | 0–0,8 | — | data/ | Cuánto reduce la evaporación la vegetación (de vegetación; provisional) |
| cobertura, cobertura_orilla | float | 0–1 | — | calculado | Cobertura vegetal del sitio o de la orilla |
| H | float | 0–100 | % | calculado | F3 |

**Rango de salida:** de 0 a ET0. Un suelo seco casi no evapora. El tope de 0,8 en la sombra impide que la vegetación anule la evaporación (D34: nada cierra el balance gratis).
**Ejemplo:** charca en verano (ET0 = 7) con la orilla al 50 % y `sombra_orilla` 0,4: 7 × 0,8 = 5,6 mm/día.

### F5. Acuífero (depósito lineal)

La fórmula se define como:

`D = k_descarga × V` · `V' = V + Σ P − D − extracciones` · si V' > V_max, el exceso vuelve a la superficie como escorrentía · `V = max(0, min(V', V_max))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| V | float | 0–V_max | m³ | calculado | Agua del acuífero de una zona |
| V_max | float | > 0 | m³ | data/ | `capacidad_acuifero_m3_por_ha` × superficie de la zona |
| Σ P | float | ≥ 0 | m³/día | calculado | Percolación de todos los sitios de la zona (F3) |
| k_descarga = `k_descarga_dia` | float | 0,001–0,05 | 1/día | data/ | Fracción del acuífero que descarga al cauce y a las zonas bajas cada día |
| extracciones | float | ≥ 0 | m³/día | calculado | Pozos (más adelante) |

**Rango de salida:** V de 0 a V_max.
**Extremos:**
- Con k_descarga = 0, el acuífero nunca devuelve agua y el bucle del pilar 1 muere. Por eso el mínimo es mayor que 0.
- Con valores altos, devuelve el agua enseguida y no sirve de reserva para el verano.

**Ejemplo:** con k = 0,01, un acuífero con 100.000 m³ aporta 1.000 m³/día (0,012 m³/s) al cauce. Es más o menos el caudal de verano: con un acuífero lleno, el arroyo aguanta aunque se corte el borde.

### F6. Condición de crecida ordinaria (contrato F3 con generación)

La condición se define como:

`nivel_max_crecida_ordinaria − h_cauce ≤ altura_terraza_inicio_min_m`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| nivel_max_crecida_ordinaria | float | — | m | calculado | Nivel más alto del agua junto al punto de inicio con el pico de un año normal: `caudal_entrada_m3s[primavera]` más la lluvia máxima de la estación |
| h_cauce | float | — | m | calculado | Altura del cauce junto al punto de inicio |
| altura_terraza_inicio_min_m | float | 1–10 | m | data/ | Parámetro de `mundo/generacion-del-mapa` |

**Rango de salida:** se cumple o no se cumple. Si no se cumple, el ajuste es del caudal o del ancho del lecho, y lo detectan las pruebas.

## Casos límite

- **Si un año seco sigue a otro:** puede pasar, pero nunca hay más de `max_anios_secos_seguidos` (2) seguidos. Si el sorteo da uno más, ese año es normal (elección del usuario, 2026-11-21). Hay rachas duras, pero el jugador que se prepara puede aguantarlas.
- **Si el borde da 0 y el acuífero está vacío:** el cauce se corta y la charca se evapora hasta secarse. La colonia puede quedarse sin agua y extinguirse (D4). El aviso crítico de agua es de `interfaz/avisos`.
- **Si se pide más agua de la que hay:** se entrega la que hay. El sistema que la pidió recibe menos y decide qué hacer.
- **Si varias extracciones piden a la vez al mismo sitio y no hay para todas:** cada una recibe la misma fracción de lo que pidió (elección del usuario, 2026-11-21). El reparto es determinista.
- **Si la terraformación crea una depresión sin salida:** se llena con lluvia y escorrentía y se convierte en charca, por las mismas reglas.
- **Si un dique o un terraplén corta el cauce entero:** el agua sube aguas arriba hasta desbordar por el punto más bajo y puede inundar lo que haya allí (regla 13).
- **Si el agua llega a un borde que no es el de salida:** se queda ahí, porque el borde está cerrado, y puede formar un lago contra él.
- **Si el acuífero está lleno y sigue llegando agua:** el exceso vuelve a la superficie (F5). Las zonas bajas se encharcan.
- **Si una crecida extraordinaria llega al campamento:** está permitido. La garantía de generación solo cubre la crecida ordinaria (F6).
- **Si el asentamiento no se estabiliza:** se corta al llegar a `dias_max_asentamiento` y la partida empieza con el agua como esté. Como la generación, nunca falla.
- **Si la humedad llega a 0:** E_suelo = 0 y el sitio se queda seco hasta que le llegue agua.
- **Si la partida está en pausa o va a otra velocidad:** en pausa no avanza nada. Con la misma semilla y las mismas órdenes, la velocidad no cambia el resultado; cómo se garantiza es del ADR.
- **Si un mod cambia los parámetros:** el agua cambia, y el guardado registra el mod (CLAUDE.md).

## Dependencias

**Hidrología depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Terreno, columna de estratos, mapa estático del agua (con puntos de entrada y salida) y punto de inicio (F6) | — |
| mundo/clima | Fuerte | Lluvia y ET0 por estación; tipo de año | Contrato provisional: valores fijos en `data/` y sorteo por semilla (ciclo 7 del mapa de sistemas) |
| partida/tiempo | Fuerte | Estaciones y día de juego | Provisional: `dias_por_estacion` en `data/` hasta el prototipo de D18 |
| mundo/suelo | Fuerte | `k_infiltracion_mm_dia` y `retencion_mm` por sustrato | Provisional: fijos por sustrato en `data/` (ciclo 2 del mapa de sistemas) |
| ecologia/vegetacion | Débil | Cobertura, `mejora_veg`, sombra y consumo de las plantas | Provisional: coeficientes fijos en `data/`, con la cobertura de las plantas iniciales |
| mundo/terraformacion, agua/obras-hidraulicas | Débil | Cambios de terreno (comandos) | Para validar, los cambios se aplican directamente (ciclo 7 del mapa de sistemas) |
| logistica/caminos (borrador) | Débil | `factor_infiltracion_camino` por sitio (F2) | — |

**Dependen de hidrología:** mundo/generacion-del-mapa (asentamiento), mundo/suelo, ecologia/vegetacion, agricultura/cultivos, agua/riego, agua/obras-hidraulicas, mundo/terraformacion, colonos/necesidades, energia/mecanica, construccion/edificios y construccion/obras (inundación), interfaz/capas-de-informacion e interfaz/avisos. Generación ya nombra a hidrología en sus dependencias; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Propuestas para un mediterráneo semiárido de unos 300 mm de lluvia al año. Se revisan tras el spike R-04 y con las especificaciones de clima, suelo y vegetación.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `caudal_entrada_m3s` (primavera / verano / otoño / invierno) | 0,3 / 0,03 / 0,1 / 0,15 | 0–2 | Deja de ser un "caudal mínimo"; crecidas sobre el campamento (F6) | No se ve arroyo | F1, F6 |
| `factor_anio_seco` | 0,5 | 0,2–0,9 | Los años secos no se notan | Primaveras secas encadenadas | F1 |
| `factor_anio_humedo` | 1,6 | 1,1–2,5 | Crecidas extraordinarias muy dañinas | Sin años de alivio | F1, regla 12 |
| `prob_anio_seco` | 0,2 | 0–0,5 | El valle es inhabitable | Sin tensión de verano | F1 |
| `prob_anio_humedo` | 0,15 | 0–0,4 | Inundaciones frecuentes | — | F1 |
| `max_anios_secos_seguidos` | 2 | 1–4 | Rachas imposibles de aguantar | — | Casos límite |
| `lluvia_mm_dia` (primavera / verano / otoño / invierno) | 0,9 / 0,2 / 1,3 / 0,9 | 0–5 | Deja de ser semiárido | Nada que infiltrar | F2 (contrato con clima) |
| `et0_mm_dia` (primavera / verano / otoño / invierno) | 4 / 7 / 3 / 1 | 0–10 | Charcas imposibles | El verano no aprieta | F4 (contrato con clima) |
| `k_infiltracion_mm_dia` (grava / arena / limo / arcilla / roca) | 500 / 300 / 50 / 10 / 1 | 1–1000 | Nada escurre | Todo escurre | F2 (provisional, de suelo) |
| `retencion_mm` (grava / arena / limo / arcilla / roca) | 40 / 60 / 180 / 200 / 5 | 5–300 | La humedad no baja nunca | Se seca en un día | F3 (provisional, de suelo) |
| `mejora_veg` | 0,5 | 0–1 | La vegetación es una solución mágica | Plantar no cambia el agua (rompe el pilar 1) | F2 (provisional, de vegetación) |
| `sombra_veg`, `sombra_orilla` | 0,4 | 0–0,8 | Anula la evaporación (D34) | Plantar en la orilla no ayuda | F4 (provisional, de vegetación) |
| `alcance_humedad_lateral_m` | 2 | 1–10 | El riego deja de hacer falta | Solo el borde del agua se humedece | Regla 6 (B: water H-13) |
| `profundidad_visible_min_m` | 0,05 | 0,01–0,2 | Charcas reales invisibles | Charcos por todas partes | Regla 5, render |
| `humedad_seco_max` | 15 | 5–30 | Casi todo "seco" | Casi nada "seco" | Estados (B: world-generation, "Erial: humedad < 15") |
| `capacidad_acuifero_m3_por_ha` | 500 | 100–5000 | El arroyo no se corta nunca | El acuífero no amortigua | F5 |
| `k_descarga_dia` | 0,01 | 0,001–0,05 | Sin reserva para el verano | Recarga que nunca vuelve | F5 |
| `nivel_acuifero_inicial` (fracción de V_max) | 0,5 | 0–1 | El primer verano es demasiado fácil | Sin reserva al empezar | Regla 14 |
| `umbral_asentamiento` (fracción del volumen por día) | 0,01 | 0,001–0,05 | Agua sin asentar al empezar | Asentamiento lento | Regla 14 |
| `dias_estables_asentamiento` | 5 | 1–30 | Asentamiento lento | Falsas estabilidades | Regla 14 |
| `dias_max_asentamiento` | 365 | 30–1000 | Supera los 60 s de generación | Agua sin asentar | Regla 14, generación |
| `dias_por_estacion` (provisional) | 30 | 5–90 | — | — | Contrato con tiempo, hasta el prototipo de D18 |

## Requisitos visuales y sonoros

- **Lo que se dibuja lee siempre el estado real** (B: water, "Concepto central", principio 2).
  - El ancho y la profundidad aparentes del cauce siguen el caudal.
  - Un río que pierde caudal se estrecha y deja el lecho a la vista (B: water, "Ríos").
- **Suelo húmedo y seco:** el húmedo es más oscuro y de otro tono que el seco, en gradiente según H. Además del color cambia la textura: la arcilla seca se agrieta (B: water, "Lo que se ve sin herramientas").
- **Charca que mengua:** deja una franja de barro y orilla húmeda que delata el verano.
- **Flujo:** su dirección y velocidad se leen en la superficie del agua (técnica de flow map, R-04).
- **Inundación:** se distingue del agua permanente (más turbia y sin cauce definido).
- **Lo que necesita la vista:** en cada sitio, profundidad, velocidad, humedad, si está inundado y si el cauce está cortado.
- **Presupuesto de render del agua:** → ADR (R-04, R-06).
- **Sonido:** el arroyo suena cerca del cauce, con un volumen que sigue el caudal, y la crecida suena más. Cuando el cauce se corta, el silencio es la señal. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Capa hídrica** (de `interfaz/capas-de-informacion`; B: water, "Overlay hídrico"): humedad del suelo, profundidad, dirección del flujo y nivel del acuífero por zona. Sustituye a las "zonas de captación de cada manantial", que dejan de existir con D37. No depende solo del color: al pasar el cursor se ven los valores.
- **Consulta de un sitio:** humedad, agua y sustrato.
- **Avisos críticos** (de `interfaz/avisos`): cauce cortado, charca a punto de secarse e inundación.

📌 Interfaz: el ux-designer debe especificar la capa hídrica y los avisos en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | Terreno, columna de estratos, mapa estático del agua y puntos de entrada y salida (reglas 6 y 7); `altura_terraza_inicio_min_m` | Reglas 2, 6, 11 y 14; F6 |
| mundo/clima (sin especificación) | Lluvia, ET0 y tipo de año | F1, F2, F4 |
| partida/tiempo (sin especificación) | Estaciones y día de juego | Regla 15 |
| mundo/suelo (sin especificación) | Infiltración y retención por sustrato | F2, F3 |
| ecologia/vegetacion (sin especificación) | Cobertura, mejora de la infiltración, sombra y consumo | F2, F3, F4 |

## Pendiente de arquitectura (→ ADR)

Del spike R-04 (junto con R-01 y R-06):
- **Simulación del agua superficial:**
  - método del agua superficial;
  - estrategia por niveles de detalle (red 1D en todo el mapa y 2D local) o una sola rejilla;
  - resolución del agua frente a la del terreno;
  - reloj hidrológico;
  - CPU o GPU, con referencia en CPU para los tests y /soak-test;
  - activación dispersa por zonas;
  - canales finos por debajo de la celda, junto con `agua/obras-hidraulicas`.
- **Otras decisiones:**
  - tamaño de las zonas de acuífero;
  - guardado del estado del agua;
  - mismo resultado a cualquier velocidad de juego;
  - asentamiento dentro de los 60 s de generación (objetivo del usuario).

## Preguntas abiertas

Ninguna nueva. La duración de las estaciones depende del prototipo de D18 (pregunta 3 del mapa de sistemas); hasta entonces se usa `dias_por_estacion`.
