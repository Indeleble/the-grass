---
titulo: Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-21
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
---

# Caminos

## Resumen

La red de caminos y el efecto del terreno en el desplazamiento. Los senderos nacen solos del desgaste por uso. Los caminos de tierra los traza el jugador con una herramienta versátil (recta, libre o en curva; siguiendo el terreno o con rasante fija) y los construyen los colonos, con la terraformación que haga falta. El río se cruza por vado o pasarela, y los caminos infiltran menos agua.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (bloque fundacional)` · Depende de: `mundo/generacion-del-mapa, mundo/terraformacion, agua/hidrologia, construccion/obras (modo de validación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Logística: transportistas, animales de carga, carros y caminos.
- §4 Terraformación: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- §3 Día a día: el jugador traza caminos.
- Mapa de sistemas: transporte a pie en el MVP; caminos es dueño del efecto del terreno y de los caminos en el desplazamiento.

## Visión general

Los caminos son la red por la que se mueven los colonos, y después los animales y los carros. Este subsistema define qué es un camino: una serie de nodos unidos por tramos, con un ancho, un tipo y sus cruces con otros caminos. También define cómo se forma o se construye y cuánto acelera o frena el desplazamiento. Y es el dueño del efecto del terreno en el movimiento de todo el juego: la pendiente, la superficie, el agua que se vadea y la vegetación densa (mapa de sistemas, dueños transversales). Cómo se calcula cada ruta es de arquitectura.

**Dos modos de trazado** (elección del usuario, 2026-11-21):
- **Seguir el terreno.** El camino se apoya sobre el relieve tal como está. Su límite es físico: ningún tramo puede superar la pendiente máxima que permite recorrerlo su tipo de camino. Si la supera, ese tramo no se puede construir así y la herramienta lo indica.
- **Rasante fija.** La inclinación de cada tramo la fijan los dos nodos que lo delimitan, los dos clics del jugador. El tramo resultante es una rampa recta y uniforme entre ellos. El camino encarga a `mundo/terraformacion` todo lo necesario para que sea construible: cortes, rellenos, taludes y, si hace falta, muros.

En los dos modos, el jugador puede fijar límites de pendiente para que la herramienta no supere el ángulo que elija.

**Continuidad (B: logistics, "Construcción de caminos", características 2, 5 y 7).** El camino resuelve solo las intersecciones, los cruces en T y en X y las uniones con caminos existentes. Nunca rompe la continuidad visual: sin huecos, sin solapes y sin saltos de altura entre tramos. Sus bordes se integran con el terreno y la vegetación de alrededor.

En el MVP hay dos tipos de camino:
- **Sendero.** Nace solo donde los colonos pasan muchas veces y se borra si dejan de pasar (B: logistics, "Tipos de camino"; elección del usuario, 2026-11-21). Se ve como un desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario). Muestra en el mundo por dónde se mueve la colonia y sugiere dónde merece la pena construir.
- **Camino de tierra.** El jugador lo traza y los colonos lo construyen desde el origen hacia el destino, con trabajo y sin materiales.

El camino compactado y el pavimentado llegan con los carros (elección del usuario, 2026-11-21).

Al construirse, el camino retira las plantas de su superficie. Infiltra menos agua que el terreno de alrededor (pilar 1; elección del usuario, 2026-11-21). El río se cruza por un vado mientras el agua es poca; en una crecida no se cruza. Un camino puede llevar una pasarela de madera sobre el agua, que no corta el flujo (elección del usuario, 2026-11-21).

La herramienta para dibujar caminos tiene que ser muy versátil y resolver la mayoría de situaciones (B: logistics, "MUY IMPORTANTE"; usuario). Su interfaz es de `interfaz/herramientas-de-trazado`. Aquí se define lo que produce y las reglas que respeta.

## Fantasía del jugador

Al principio no hay caminos: hay colonos que van y vienen entre el campamento, el agua y la leña. A las pocas semanas, el suelo lo cuenta. Unas franjas gastadas con piedras apartadas a los lados marcan las rutas reales de la colonia (principio transversal). El jugador las lee y decide cuál merece convertirse en camino. No mueve a nadie: hace que moverse sea más fácil por donde le conviene (pilar 2).

Cuando traza, la herramienta está de su lado. En modo "seguir el terreno", el camino se pega al relieve y avisa donde es demasiado empinado. En modo "rasante fija", el jugador marca dos puntos y obtiene una rampa limpia, y el juego encarga los cortes, rellenos y muros que hagan falta. Los cruces se resuelven solos y nada se rompe a la vista. Una red bien trazada parece haber crecido con el valle (B: logistics, "Construcción de caminos", características 6 y 7).

Momento de referencia: el jugador sustituye el sendero que serpentea por la ladera por una rampa de rasante fija hasta la primera terraza, y los colonos empiezan a subir por ella en la mitad de tiempo.

## Diseño detallado
### Reglas

1. **Red.** Un camino es una serie de nodos unidos por tramos. Cada tramo tiene tipo, ancho, modo en planta y modo en alzado. Cuando un camino nuevo toca o cruza otro, se crea solo un nodo de unión (T o X). En una unión, la altura del nodo existente manda, de modo que nunca hay saltos entre tramos.
2. **Modos en planta** (cómo va el camino visto desde arriba; B: logistics, característica 1; elección del usuario, 2026-11-21). Se combinan libremente con los dos modos en alzado.
   - **Recto:** cada clic es un nodo, y el tramo entre dos nodos es una recta.
   - **Libre:** a mano alzada. Produce trazados orgánicos que se suavizan solos en curvas (B: logistics, "Modo libre").
   - **Curva:** la curva sale tangente al tramo anterior y termina donde el jugador hace clic, así que la unión siempre es suave. Con una tecla cambia a curva de tres puntos (inicio, punto de control y final), para la primera curva de un camino o para curvas libres.
   - **Radio mínimo:** ninguna curva, de ningún modo, puede ser más cerrada que `radio_curva_min_m` de su tipo. La herramienta no deja cerrarla más.
3. **Modo en alzado "seguir el terreno".**
   - El tramo va sobre el relieve.
   - La pendiente a lo largo del tramo no puede superar `min(pendiente_max_grados[tipo], límite del jugador)`.
   - De lado, el camino se aplana solo con un desmonte o terraplén lateral de hasta `ajuste_transversal_max_m`, que se encarga a terraformación.
   - Un tramo que no cumple estas condiciones queda marcado como no construible en el plano.
4. **Modo en alzado "rasante fija".**
   - La altura de cada nodo es la del terreno donde se hace clic, o la que el jugador escriba.
   - El tramo es una rampa de pendiente uniforme entre sus dos nodos, también a lo largo de una curva.
   - El camino encarga a `mundo/terraformacion` los cortes, rellenos, taludes y muros que hagan falta. Se rigen por las reglas y fórmulas de terraformación.
   - Si el jugador ha fijado un límite de pendiente, la herramienta ajusta la altura del segundo nodo para no superarlo.
   - Sin límite, una rampa más empinada que el máximo de su tipo no es construible.
5. **Construcción.**
   - El jugador confirma el plano y `construccion/obras` lo ejecuta desde el origen hacia el destino (B: logistics, "Construcción de caminos").
   - En cada tramo, primero se hace lo que haya que terraformar y después la superficie.
   - Se retiran las plantas, que dejan su producto.
   - El camino de tierra cuesta trabajo por metro cuadrado y no gasta materiales.
   - En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente.
6. **Senderos emergentes.**
   - El sendero no es un objeto de la red: es el desgaste del suelo de cada sitio.
   - Cada paso de un colono suma uso al sitio, y cada día el uso decae un `decaimiento_uso_dia`.
   - Al superar `umbral_sendero` aparece el sendero, y desaparece al bajar de `umbral_borrado_sendero`, que es más bajo.
   - El jugador puede convertir un sendero en camino con la herramienta.
7. **Desplazamiento.** Caminos es dueño del efecto del terreno (mapa de sistemas; F1).
   - La velocidad de un colono depende de la superficie (tipo de camino, o sustrato si no hay camino), de la pendiente, del agua que pisa y de la vegetación densa.
   - Un camino de tierra con humedad alta se embarra y es más lento (B: logistics, "barro en lluvia").
   - Los animales y los carros tendrán sus propias tablas cuando lleguen.
8. **Vado y pasarela (elección del usuario, 2026-11-21).**
   - Se vadea agua de hasta `profundidad_vadeable_max_m`, más despacio; si es más profunda, no se puede pasar.
   - Una pasarela es un tramo de madera a `altura_pasarela_m` sobre el agua normal. No toca el terreno ni corta el flujo.
   - Su luz máxima es `luz_pasarela_max_m` y cuesta `madera_pasarela_m3_por_m` de madera por metro.
   - Si el agua llega a la pasarela, el paso se corta mientras dure la crecida. En el MVP no hay daños.
9. **Agua (elección del usuario, 2026-11-21).** Un camino multiplica la infiltración del sitio por `factor_infiltracion_camino[tipo]`. Es el contrato con `agua/hidrologia`, que lo aplica en su F2.
10. **Edición** (B: logistics, característica 8).
    - Se pueden mover, añadir y eliminar nodos, cambiar el ancho o el tipo, dividir un camino y eliminar segmentos sin rehacer el resto.
    - Cambiar algo ya construido es un encargo nuevo solo para lo que cambia.
    - Eliminar un tramo lo desmantela. Su desgaste se queda como sendero, que se borra con el tiempo si nadie lo usa.
11. **Terreno.** Caminos nunca cambia la altura por su cuenta: todo cambio pasa por terraformación. Si una obra de terraformación pasa por un tramo, lo borra (`mundo/terraformacion`, regla 11).
12. **Ancho:** configurable entre `ancho_min_m` y `ancho_max_m` de su tipo.
13. **Determinismo.** Los planos y las ediciones son comandos.
14. **Fuera del MVP:**
    - caminos compactado y pavimentado (elección del usuario, 2026-11-21);
    - tablas de animales y carros;
    - mantenimiento y desgaste de los caminos construidos;
    - puentes de piedra.

### Estados y transiciones

**Tramo de camino**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Plano | En obra | El jugador lo confirma |
| Plano | — (se borra) | El jugador lo descarta |
| En obra | Construido | Terminan su terraformación y su superficie |
| Construido | Cortado | El agua cubre el vado o la pasarela |
| Cortado | Construido | Baja el agua |
| Construido | Borrado | Terraformación pasa por él (no vuelve) |
| Construido | Desmantelado | El jugador lo elimina: queda el desgaste |

**Desgaste de un sitio:** sin desgaste → sendero al superar `umbral_sendero`; sendero → sin desgaste al bajar de `umbral_borrado_sendero`.

### Interacción con otros sistemas

| Sistema | Entra a caminos | Sale de caminos | Dueño |
|---|---|---|---|
| mundo/terraformacion | Cortes, rellenos y muros ejecutados; tramos que borra | Encargos de cortes y rellenos | Terraformación: el terreno. Caminos: lo que pide |
| agua/hidrologia | Profundidad del agua en vados y pasarelas; humedad (barro) | `factor_infiltracion_camino` | Hidrología: el agua. Caminos: su factor |
| construccion/obras | Avance de los tramos | Encargos de camino | Obras |
| colonos, logistica/transporte | Pasos de los colonos (uso) | Factores de desplazamiento | Caminos (los factores) |
| ecologia/vegetacion | Densidad de vegetación; producto de las plantas retiradas | Plantas retiradas | Vegetación |
| produccion/recursos-y-materiales | — | Madera de las pasarelas | Recursos |
| interfaz/herramientas-de-trazado | El dibujo del jugador | Plano, avisos y coste | Interfaz |
| Arquitectura (rutas) | — | Red y coste de desplazamiento por sitio | ADR |

## Fórmulas

### F1. Velocidad de un colono

La fórmula se define como:

`v = v_base × f_superficie × f_pendiente × f_agua × f_veg`

`f_pendiente = exp(−3,5 × |s + 0,05|) / exp(−3,5 × 0,05)` (función de senderismo de Tobler, 1993, normalizada para que en llano valga 1)

`f_veg = 1 − freno_veg_max × densidad`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| v_base | float | 0,5–2 | m/s | data/ | Velocidad a pie en llano (`velocidad_base_m_s`; provisional hasta que colonos defina la suya) |
| f_superficie | float | 0,3–1,5 | — | data/ | `factor_superficie_camino[tipo]` si hay camino; si no, `factor_superficie_sustrato[sustrato]`; por `factor_barro` si hay barro |
| s | float | −1–1 | m/m | calculado | Pendiente en el sentido de la marcha (positiva cuesta arriba) |
| 3,5 y 0,05 | float | — | — | constante universal | Coeficientes empíricos de Tobler (1993) |
| f_agua | float | 0–1 | — | calculado | 1 en seco; `factor_vado` con agua ≤ `profundidad_vadeable_max_m`; 0 por encima |
| freno_veg_max | float | 0–0,5 | — | data/ | Freno máximo de la vegetación densa |
| densidad | float | 0–1 | — | calculado | Densidad de vegetación del sitio (de `ecologia/vegetacion`) |

Hay barro en un camino de tierra, o sobre limo o arcilla, cuando la humedad del suelo (hidrología, F3) supera `humedad_barro`.

**Rango de salida:** de 0 (agua profunda) a unos 1,6 m/s (camino de tierra en bajada suave). Tobler nunca da 0 y la vegetación frena como mucho a la mitad, así que solo el agua profunda corta el paso.
**Ejemplo:** camino de tierra con una subida del 10 %: 1,2 × 1,25 × 0,59 ≈ 0,89 m/s. Ladera de grava sin camino al 20 %: 1,2 × 0,9 × 0,41 ≈ 0,44 m/s, la mitad.

### F2. Pendiente de un tramo

La fórmula se define como:

- Rasante fija: `pendiente = atan(|h₂ − h₁| / L_planta)`
- Seguir el terreno: la pendiente local máxima a lo largo del tramo (`mundo/generacion-del-mapa`, F1)
- Condición: `pendiente ≤ min(pendiente_max_grados[tipo], límite del jugador)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h₁, h₂ | float | — | m | calculado | Altura de los dos nodos |
| L_planta | float | > 0 | m | calculado | Longitud del tramo vista desde arriba, también a lo largo de una curva |
| pendiente_max_grados[tipo] | float | 5–45 | ° | data/ | Pendiente máxima transitable del tipo |

**Rango de salida:** de 0 a 90°; se cumple o no la condición. L_planta nunca es 0: dos nodos no pueden coincidir.
**Ejemplo:** 4 m de desnivel en 50 m dan 4,6°.

### F3. Ajuste con límite (regla 4)

La fórmula se define como:

`h₂' = h₁ ± tan(límite) × L_planta` (solo si la pendiente supera el límite)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| límite | float | 0–`pendiente_max_grados[tipo]` | ° | calculado | Límite que fija el jugador en la herramienta |

**Rango de salida:** la nueva altura del segundo nodo, con la misma dirección (sube o baja) que la del clic.
**Ejemplo:** con un límite de 8° en 50 m, la diferencia de altura máxima es de 7,0 m.

### F4. Uso y sendero

La fórmula se define como:

`uso' = uso × (1 − decaimiento_uso_dia) + pasos_del_dia`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| uso | float | ≥ 0 | pasos | calculado | Uso acumulado del sitio |
| decaimiento_uso_dia | float | 0,01–0,5 | 1/día | data/ | Fracción del uso que se olvida cada día |
| pasos_del_dia | int | ≥ 0 | pasos | calculado | Colonos que han pisado el sitio ese día |
| umbral_sendero, umbral_borrado_sendero | float | > 0 | pasos | data/ | Aparece por encima del primero; se borra por debajo del segundo, que es menor |

**Rango de salida:** ≥ 0. En equilibrio, `uso = pasos / decaimiento_uso_dia`.
**Ejemplo:** con 0,05 de decaimiento y un umbral de 100, hacen falta 5 pasos al día sostenidos para que salga un sendero.
**Extremo:** con decaimiento 0 nunca se borraría un sendero; por eso el mínimo es mayor que 0.

### F5. Trabajo de construcción

La fórmula se define como:

`trabajo = área × horas_camino_m2[tipo] + trabajo_terraformacion + L_pasarela × horas_pasarela_m`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| área | float | ≥ 0 | m² | calculado | Superficie del camino |
| horas_camino_m2[tipo] | float | 0,1–4 | h/m² | data/ | Trabajo de superficie por tipo |
| trabajo_terraformacion | float | ≥ 0 | h | calculado | F3 de `mundo/terraformacion` para los cortes y rellenos encargados |
| L_pasarela | float | ≥ 0 | m | calculado | Longitud de pasarela |
| horas_pasarela_m | float | 1–20 | h/m | data/ | Trabajo por metro de pasarela |

**Rango de salida:** ≥ 0 horas de trabajo de un colono.
**Ejemplo:** 100 m de camino de tierra de 2 m de ancho con 0,5 h/m²: 100 h, más lo que haya que terraformar.

## Casos límite

- **Si un camino nuevo cruza otro a distinta altura:** para unirse tienen que estar a la misma altura. El nodo de unión toma la altura del camino existente y la rasante del nuevo se recalcula. Si así se pasa de su pendiente máxima, no se puede cruzar a nivel y el plano lo avisa. Los cruces a distinto nivel quedan fuera del MVP.
- **Si una curva se dibuja más cerrada que su radio mínimo:** la herramienta la abre hasta `radio_curva_min_m`.
- **Si un camino cruza agua corriente:** nunca se rellena sobre el agua, porque haría de dique. Ese tramo es un vado, si el agua es poca, o una pasarela, a elección del jugador.
- **Si una pasarela supera su luz máxima:** no se puede construir, y el plano lo avisa.
- **Si solo parte de un tramo "siguiendo el terreno" es demasiado empinada:** solo esa parte se marca como no construible. El jugador puede pasarla a rasante fija o cambiar el trazado.
- **Si un tramo se solapa con otro sin compartir nodos:** no se permite, y el plano lo avisa.
- **Si el límite que fija el jugador es mayor que el máximo del tipo:** se usa el del tipo.
- **Si terraformación borra un tramo:** la red queda partida, y los nodos sueltos siguen ahí. Desde el plano se puede volver a unir.
- **Si se desmantela un camino con rasante fija:** los cortes y rellenos que hizo terraformación se quedan, porque son permanentes. Solo desaparece la superficie.
- **Si se edita un tramo que está en obra:** lo pendiente se cancela y se planifica lo nuevo. Lo ya hecho se queda.
- **Si los colonos cruzan campos de cultivo:** el desgaste se aplica igual, salvo que la especificación de `produccion/zonas` lo impida. Lo decide zonas.
- **Si un vado está bajo agua:** ahí no se forma sendero.
- **Si una crecida corta un camino:** el tramo pasa a Cortado. Buscar otra ruta es cosa de la arquitectura de rutas.

## Dependencias

**Caminos depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Terreno, sustrato y cauce | — |
| mundo/terraformacion (borrador) | Fuerte | Cortes y rellenos; tramos borrados | — |
| agua/hidrologia (borrador) | Fuerte | Profundidad del agua y humedad del suelo | — |
| construccion/obras | Fuerte | Ejecuta los tramos | Modo de validación: aplica directamente (ciclo 7 del mapa de sistemas) |
| ecologia/vegetacion | Débil | Densidad de vegetación; plantas retiradas | Provisional: densidad 0 y leña por planta en `data/` |
| produccion/recursos-y-materiales | Débil | Madera de las pasarelas | Provisional: ID `madera` |

**Dependen de caminos:** logistica/transporte, colonos/trabajo y colonos/necesidades (al desplazarse), produccion/zonas, construccion/obras, agua/hidrologia (`factor_infiltracion_camino`), interfaz/herramientas-de-trazado (base), interfaz/capas-de-informacion y la arquitectura de rutas. Hidrología ya la nombra; los demás tendrán que hacerlo cuando tengan especificación.

## Parámetros (van a data/)

Valores propuestos; se revisan con las especificaciones de colonos y transporte.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `velocidad_base_m_s` (provisional) | 1,2 | 0,5–2 | Las distancias no importan | Todo queda lejos | F1 |
| `factor_superficie_camino` (sendero / tierra) | 1,10 / 1,25 | 1–1,8 | Construir caminos es obligatorio | Los caminos no merecen la pena | F1 (B: logistics, "Tipos de camino") |
| `factor_superficie_sustrato` (grava / arena / limo / arcilla / roca) | 0,9 / 0,7 / 0,9 / 0,85 / 0,8 | 0,3–1 | — | El campo a través es impracticable | F1 |
| `humedad_barro` | 70 | 40–95 | Nunca hay barro | Barro casi siempre | F1, hidrología |
| `factor_barro` | 0,6 | 0,2–1 | La lluvia no se nota | La lluvia paraliza la colonia | F1 |
| `profundidad_vadeable_max_m` | 0,5 | 0,2–1 | Se cruza cualquier río | El arroyo es una barrera | Regla 8 |
| `factor_vado` | 0,4 | 0,1–0,8 | Vadear es gratis | — | F1 |
| `freno_veg_max` | 0,3 | 0–0,5 | El matorral es un muro | La vegetación no se nota | F1 |
| `pendiente_max_grados` (sendero / tierra) | 30 / 15 | 5–45 | Caminos irreales | Casi nada es construible | F2 |
| `radio_curva_min_m` (sendero / tierra) | 2 / 5 | 1–50 | Curvas imposibles en ladera | Zigzags irreales | Regla 2 |
| `ajuste_transversal_max_m` | 0,5 | 0–2 | Terraformación escondida | Seguir el terreno no sirve en ladera | Regla 3 |
| `ancho_min_m` / `ancho_max_m` (sendero; tierra) | 0,8–1,5; 1,5–4 | 0,5–6 | — | — | Regla 12 |
| `horas_camino_m2` (tierra) | 0,5 | 0,1–4 | Nadie construye caminos | Caminos gratis | F5 |
| `altura_pasarela_m` | 0,8 | 0,3–3 | — | Se corta con cualquier subida del agua | Regla 8 |
| `luz_pasarela_max_m` | 15 | 3–40 | — | El cauce no se puede cruzar | Regla 8 |
| `madera_pasarela_m3_por_m` | 0,15 | 0,05–1 | Pasarelas carísimas | — | Regla 8 |
| `horas_pasarela_m` | 4 | 1–20 | — | — | F5 |
| `factor_infiltracion_camino` (sendero / tierra) | 0,7 / 0,5 | 0–1 | Los caminos no afectan al agua | Escorrentía exagerada | Regla 9, hidrología F2 |
| `decaimiento_uso_dia` | 0,05 | 0,01–0,5 | Senderos efímeros | Senderos eternos | F4 |
| `umbral_sendero` / `umbral_borrado_sendero` | 100 / 40 | 10–1000 | No salen senderos | Senderos por todas partes | F4 |

## Requisitos visuales y sonoros

- **Sendero:** desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario, 2026-11-21). Aparece y se desvanece de forma gradual según el uso.
- **Camino de tierra:**
  - bordes irregulares, con variación natural y textura de la propia tierra (B: logistics, característica 6);
  - "Los caminos no deberían parecer bandas geométricas artificiales";
  - cuando se embarra, se nota.
- **Continuidad:** las uniones, los cruces y los tramos curvos se ven sin huecos, solapes ni saltos. Los bordes se funden con la vegetación y el suelo de alrededor (B: logistics, característica 7).
- **Obra:** se ve avanzar desde el origen hacia el destino.
- **Pasarela:** de madera, visible sobre el agua. Vado: se ven los colonos cruzando con el agua por las piernas.
- **Lo que necesita la vista:** nodos, tramos (forma, ancho, tipo y rasante), el desgaste de cada sitio y el estado de cada tramo.
- **Coste de render de una red grande:** → ADR (B: logistics, característica 10).
- **Sonido:** pasos que cambian según la superficie (tierra, grava o agua). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramienta de caminos:**
  - modos en planta: recto, libre y curva (la curva, tangente con clic final, o de tres puntos con una tecla);
  - modos en alzado: seguir el terreno o rasante fija;
  - límite de pendiente configurable;
  - tipo y ancho;
  - convertir un sendero en camino.
- **Mientras se dibuja:**
  - pendiente de cada tramo;
  - tramos no construibles, marcados sin depender solo del color;
  - cortes y rellenos previstos;
  - vados y pasarelas;
  - coste de trabajo y de madera.
- **Edición:** mover, añadir y borrar nodos, dividir un camino, borrar segmentos y cambiar tipo o ancho (B: logistics, característica 8).
- **Consulta de un sitio:** velocidad relativa y su motivo (pendiente, barro, vado, vegetación).
- **Requisito del usuario:** la herramienta tiene que ser muy versátil y resolver la mayoría de situaciones.

📌 Interfaz: el ux-designer debe especificar la herramienta en `docs/10-sistemas/interfaz/herramientas-de-trazado/` (la base: caminos y terreno) antes de las historias.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | F1 (pendiente local), sustrato, cauce | F1, F2 |
| mundo/terraformacion | Encargos; F3 (trabajo), F4 y F5 (taludes y muros); regla 11 (borrado de caminos) | Reglas 3, 4 y 11; F5 |
| agua/hidrologia | F2 (factor de infiltración), F3 (humedad: barro), profundidad del agua | Reglas 8 y 9; F1 |
| construccion/obras (sin especificación) | Ejecución de los tramos | Regla 5 |
| ecologia/vegetacion (sin especificación) | Densidad; producto de las plantas retiradas | Regla 5; F1 |
| produccion/recursos-y-materiales (sin especificación) | Madera de las pasarelas | Regla 8 |

## Pendiente de arquitectura (→ ADR)

- Algoritmo de rutas y cómo usa el coste de desplazamiento de cada sitio, con cientos de colonos (D2).
- Representación de la red: nodos, tramos y curvas.
- Generación de la malla del camino y cómo se funde con el terreno (R-06).
- Coste de una red grande y actualizaciones localizadas (B: logistics, característica 10).
- Registro del uso de cada sitio a escala del mapa.

## Preguntas abiertas

Ninguna.
