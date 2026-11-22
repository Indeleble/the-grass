---
titulo: Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-22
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

La red de caminos y el efecto del terreno en el desplazamiento. Los senderos nacen solos del desgaste por uso. Los caminos de tierra los traza el jugador con una herramienta versátil (recta, libre o en curva; siguiendo el terreno o con rasante fija) y los construyen los colonos, con la terraformación que haga falta. Los cauces se cruzan por vado o por pasarela, y los caminos infiltran menos agua.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (bloque fundacional)` · Depende de: `mundo/generacion-del-mapa, mundo/terraformacion, agua/hidrologia, construccion/obras (modo de validación), ecologia/vegetacion (provisional), produccion/recursos-y-materiales (provisional)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Logística: transportistas, animales de carga, carros y caminos.
- §4 Terraformación: las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego.
- §3 Día a día: el jugador traza caminos.
- Mapa de sistemas: transporte a pie en el MVP; caminos es dueño del efecto del terreno y de los caminos en el desplazamiento.

## Visión general

Los caminos son la red por la que se mueven los colonos, y después los animales y los carros. Este subsistema define qué es un camino: una serie de nodos unidos por tramos, con un ancho, un tipo y sus cruces con otros caminos. También define cómo se forma o se construye y cuánto acelera o frena el desplazamiento. Y es el dueño del efecto del terreno en el movimiento de todo el juego: la pendiente, la superficie, el agua que se vadea y la vegetación densa (mapa de sistemas, dueños transversales). Cómo se calcula cada ruta es de arquitectura.

**Dos modos de trazado** (elección del usuario, 2026-11-21):
- **Seguir el terreno.** El camino se apoya sobre el relieve, con un perfil suavizado para que no salga abollado. Su límite es físico: ningún punto puede superar la pendiente máxima que permite recorrerlo su tipo de camino. Si la supera, esa parte no se puede construir así y la herramienta lo indica.
- **Rasante fija.** La inclinación de cada tramo la fijan los dos nodos que lo delimitan, los dos clics del jugador. El tramo resultante es una rampa recta y uniforme entre ellos. El camino encarga a `mundo/terraformacion` todo lo necesario para que sea construible: cortes, rellenos, taludes y, si hace falta, muros.

En los dos modos, el jugador puede fijar límites de pendiente para que la herramienta no supere el ángulo que elija.

**Continuidad (B: logistics, "Construcción de caminos", características 2, 5 y 7).** El camino resuelve solo las intersecciones, los cruces en T y en X y las uniones con caminos existentes. Nunca rompe la continuidad visual: sin huecos, sin solapes y sin saltos de altura entre tramos. Sus bordes se integran con el terreno y la vegetación de alrededor.

En el MVP hay dos tipos de camino:
- **Sendero.** Nace solo donde los colonos pasan muchas veces y se borra si dejan de pasar (B: logistics, "Tipos de camino"; elección del usuario, 2026-11-21). Se ve como un desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario). Muestra en el mundo por dónde se mueve la colonia y sugiere dónde merece la pena construir. **El jugador no traza senderos:** los convierte en camino (pilar 2; elección del usuario, 2026-11-22).
- **Camino de tierra.** El jugador lo traza y los colonos lo construyen, con trabajo y sin materiales.

El camino compactado y el pavimentado llegan con los carros (elección del usuario, 2026-11-21).

Al construirse, el camino retira las plantas de su superficie. Infiltra menos agua que el terreno de alrededor y por eso se embarra antes (pilar 1; elección del usuario, 2026-11-21 y 2026-11-22). Los cauces y las ramblas nunca se rellenan: se cruzan por un vado a ras del lecho, que se corta si el agua es mucha, o por una pasarela de madera sobre pilares, cuya altura elige el jugador (elección del usuario, 2026-11-22).

La herramienta para dibujar caminos tiene que ser muy versátil y resolver la mayoría de situaciones (B: logistics, "MUY IMPORTANTE"; usuario). Su interfaz es de `interfaz/herramientas-de-trazado`. Aquí se define lo que produce y las reglas que respeta.

## Fantasía del jugador

Al principio no hay caminos: hay colonos que van y vienen entre el campamento, el agua y la leña. A las pocas semanas, el suelo lo cuenta. Unas franjas gastadas con piedras apartadas a los lados marcan las rutas reales de la colonia (principio transversal). El jugador las lee y decide cuál merece convertirse en camino. No mueve a nadie: hace que moverse sea más fácil por donde le conviene (pilar 2).

Cuando traza, la herramienta está de su lado. En modo "seguir el terreno", el camino se pega al relieve y avisa donde es demasiado empinado. En modo "rasante fija", el jugador marca dos puntos y obtiene una rampa limpia, y el juego encarga los cortes, rellenos y muros que hagan falta. Los cruces se resuelven solos y nada se rompe a la vista. Una red bien trazada parece haber crecido con el valle (B: logistics, "Construcción de caminos", características 6 y 7).

Momento de referencia: el jugador sustituye el sendero que serpentea por la ladera por una rampa de rasante fija hasta la primera terraza, y los colonos empiezan a subir por ella en la mitad de tiempo.

## Diseño detallado
### Reglas

1. **Red.**
   - Un camino es una serie de nodos unidos por tramos. Cada tramo tiene tipo, ancho, modo en planta y modo en alzado.
   - Dos nodos no pueden estar a menos de `separacion_nodos_min_m`.
   - Cuando un camino nuevo toca o cruza otro, se crea solo un nodo de unión (T o X).
   - [PREGUNTA] Límites de las uniones: ángulo mínimo, número máximo de ramas en un nodo, distancia mínima entre dos uniones y forma de la unión entre ramas de distinto ancho. El catálogo de uniones que se debe validar está en `interfaz/herramientas-de-trazado` (requisitos visuales).
   - **Prioridad de alturas en un plano** (de más a menos): la de un nodo existente al que se une; la que escribe el jugador; la del ajuste por límite (regla 4); la del terreno donde se hace clic. Así nunca hay saltos entre tramos.
   - Un ajuste de altura solo cambia los tramos del plano que se está dibujando, nunca los ya construidos, y el plano muestra la altura ajustada junto a la original.
2. **Modos en planta** (cómo va el camino visto desde arriba; B: logistics, característica 1; elección del usuario, 2026-11-21). Se combinan libremente con los dos modos en alzado.
   - **Recto:** cada clic es un nodo, y el tramo entre dos nodos es una recta.
   - **Libre:** a mano alzada. Produce trazados orgánicos que se suavizan solos en curvas (B: logistics, "Modo libre").
   - **Curva:** la curva sale tangente al tramo anterior y termina donde el jugador hace clic, así que la unión siempre es suave. Con una tecla cambia a curva de tres puntos (inicio, punto de control y final), para la primera curva de un camino o para curvas libres.
   - **Radio mínimo:** ninguna curva, de ningún modo, puede ser más cerrada que `radio_curva_min_m` de su tipo. Si el jugador la dibuja más cerrada, la herramienta la abre hasta ese radio y lo muestra.
3. **Modo en alzado "seguir el terreno".**
   - El tramo sigue un perfil longitudinal: el del terreno a lo largo del eje del camino, suavizado sobre `longitud_suavizado_m`.
   - La pendiente del perfil, medida en el sentido del tramo (F2), no puede superar `min(pendiente_max_grados[tipo], límite del jugador)`.
   - De lado, la superficie del camino es horizontal.
   - La diferencia entre la superficie del camino y el terreno (por el suavizado y por el aplanado lateral) se encarga a terraformación como pequeños cortes y rellenos, y en ningún punto puede pasar de `ajuste_terreno_max_m`.
   - La parte de un tramo que no cumple estas condiciones queda marcada como no construible en el plano.
4. **Modo en alzado "rasante fija".**
   - La altura de cada nodo es la del terreno donde se hace clic, o la que el jugador escriba (con la prioridad de la regla 1).
   - El tramo es una rampa de pendiente uniforme entre sus dos nodos, también a lo largo de una curva.
   - El camino encarga a `mundo/terraformacion` los cortes, rellenos, taludes y muros que hagan falta. Se rigen por las reglas y fórmulas de terraformación.
   - Si el jugador ha fijado un límite de pendiente, la herramienta ajusta la altura del segundo nodo para no superarlo (F3) y lo muestra.
   - Sin límite, una rampa más empinada que el máximo de su tipo no es construible.
5. **Política del plano (elección del usuario, 2026-11-22).**
   - Lo geométrico se ajusta solo y se muestra: el radio mínimo (regla 2), el límite de pendiente (regla 4) y la altura de las uniones (regla 1).
   - Lo que no se puede resolver así se marca como no construible, con su motivo, sin depender solo del color.
   - **Un plano con algún tramo no construible no se puede confirmar.** El jugador lo corrige o lo descarta.
6. **Construcción.**
   - El jugador confirma el plano y `construccion/obras` lo ejecuta. Caminos le pide como preferencia el orden desde el origen hacia el destino (B: logistics, "Construcción de caminos"), pero el orden lo decide obras (`mundo/terraformacion`, regla 3). Si un tramo se termina fuera de orden, la continuidad de la regla 1 se garantiza al terminar el camino entero.
   - En cada tramo, primero se hace lo que haya que terraformar y después la superficie.
   - Se retiran las plantas, que dejan su producto.
   - El camino de tierra cuesta trabajo por metro cuadrado y no gasta materiales. La pasarela gasta madera (regla 9).
   - Mientras un tramo está en obra, se recorre como el terreno sin camino.
   - En el modo de validación (ciclo 7 del mapa de sistemas) se aplica directamente.
7. **Senderos emergentes.**
   - El sendero no es un objeto de la red: es el desgaste del suelo de cada sitio. Un sitio es una celda de la rejilla del terreno (→ ADR).
   - Cada vez que un colono entra en un sitio suma una travesía a su uso. Cada día el uso decae un `decaimiento_uso_dia` (F4).
   - Al superar `umbral_sendero` aparece el sendero, y desaparece al bajar de `umbral_borrado_sendero`, que es más bajo.
   - El uso se registra también bajo un camino construido, aunque allí no se vea. Al desmantelar el camino, el desgaste aflora como sendero si supera el umbral de borrado.
   - En un sitio con agua visible (`profundidad_visible_min_m` de hidrología) el uso no crece.
   - El sendero acelera el paso, así que atrae más tránsito: es un bucle positivo deliberado. Lo frenan el número de colonos, el decaimiento y la pendiente.
   - El jugador convierte un sendero en camino con la herramienta.
8. **Desplazamiento.** Caminos es dueño del efecto del terreno (mapa de sistemas; F1).
   - La velocidad de un colono depende de la superficie (tipo de camino, o sustrato si no hay camino), de la pendiente en el sentido de la marcha, del agua que pisa y de la vegetación densa. Ir y volver pueden costar distinto.
   - Por encima de `pendiente_max_transitable_grados` un sitio sin camino no se puede recorrer. Por debajo, la pendiente solo modula la velocidad (Tobler).
   - Un sitio con agua más profunda que `profundidad_vadeable_max_m` no se puede recorrer.
   - Un sitio se embarra cuando no puede absorber el agua que le llega (F1). Como un camino infiltra menos, se embarra antes que el terreno de alrededor (pilar 1; B: logistics, "barro en lluvia").
   - Los animales y los carros tendrán sus propias tablas cuando lleguen.
9. **Cruce de cauces: vado y pasarela (elección del usuario, 2026-11-21 y 2026-11-22).**
   - Un cauce es el cauce del río o una rambla, tal como los traza `mundo/generacion-del-mapa`, lleven agua o no. Se reconoce por la geometría, no por el agua.
   - Un camino nunca rellena un cauce, porque haría de dique. El tramo que lo cruza es un vado o una pasarela, a elección del jugador, sea cual sea el modo en alzado.
   - **Vado:** va a ras del lecho, sin terraformar. Se pasa más despacio y se corta mientras el agua pase de `profundidad_vadeable_max_m`. Su longitud máxima es `longitud_vado_max_m`, para que un camino no recorra el lecho (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22).
   - **Pasarela:** un tablero de madera sobre pilares de madera, que no toca el lecho ni corta el flujo.
     - El jugador elige su altura entre `altura_pasarela_min_m` y `altura_pasarela_max_m`, medida sobre el punto más bajo del lecho que cruza. Más altura cuesta más madera y más trabajo (F5).
     - Su longitud máxima es `luz_pasarela_max_m`.
     - Los dos extremos del tablero se unen a los tramos vecinos a su altura. Esos tramos de acceso se tratan como rasante fija.
     - El paso se corta mientras el agua llegue al tablero. En el MVP no hay daños.
   - No hay uniones sobre el tablero de una pasarela ni dentro de un vado: la red solo se une en tierra firme (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22). Un cruce a distinto nivel queda fuera del MVP (regla 15).
   - El plano muestra la profundidad actual del agua y, en la pasarela, la altura del tablero sobre ella.
   - **Garantía de cruce:** la validación de datos exige `ancho_cauce_m` (de generación) ≤ `luz_pasarela_max_m` y ≤ `longitud_vado_max_m`, así que el cauce siempre se puede cruzar con una pasarela o un vado.
   - Los puentes (pilares de piedra, más luz) están fuera del MVP.
10. **Agua (elección del usuario, 2026-11-21).** En cada sitio, la infiltración se multiplica por `factor_infiltracion_camino`: el del camino si lo hay; si no, el del sendero si el sitio tiene sendero (regla 7); si no, 1. Es el contrato con `agua/hidrologia`, que lo aplica en su F2.
11. **Edición** (B: logistics, característica 8).
    - Se pueden mover, añadir y eliminar nodos, cambiar el ancho o el tipo, dividir un camino y eliminar segmentos sin rehacer el resto.
    - Cambiar algo ya construido es un plano nuevo solo para lo que cambia, con su coste y las mismas reglas. Si es de rasante fija, la terraformación ya hecha se queda (es permanente) y se encarga solo la nueva.
    - Editar un tramo en obra pide confirmación: lo pendiente se cancela y se planifica lo nuevo. Lo ya hecho y la tierra acopiada se quedan (`mundo/terraformacion`, regla 12). Una unión nueva sobre un tramo en obra lo parte, así que cuenta como editarlo (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22).
    - Eliminar un tramo lo desmantela. Su desgaste se queda como sendero, que se borra con el tiempo si nadie lo usa.
12. **Terreno.** Caminos nunca cambia la altura por su cuenta: todo cambio pasa por terraformación.
    - La terraformación que encarga un camino nunca lo borra.
    - **Obra de terraformación ajena con la opción "respetar caminos"** (elección del usuario, 2026-11-22): el camino es un borde duro, también si está en obra (revisión de `interfaz/herramientas-de-trazado`, 2026-11-22). La obra no cambia el terreno bajo el camino ni al otro lado. El camino conserva su posición y su altura, y los taludes, muros y rampas necesarios quedan del lado de la obra.
    - **Sin esa opción:** la obra borra solo la parte del camino que pisa su huella (`mundo/terraformacion`, regla 8). El tramo se parte en dos, con un nodo suelto a cada lado, y se avisa en el mundo (`mundo/terraformacion`, regla 11). Si la parte pisada incluye un nodo de unión, el nodo se borra y cada rama queda con un nodo suelto en el borde de la obra.
    - Un **nodo suelto** es solo el que deja así una obra; un extremo cualquiera de un camino no lo es. Se marca como tal hasta que se reúne con otro nodo suelto o se borra (`interfaz/herramientas-de-trazado`, regla 15; revisión de esa especificación, 2026-11-22, tercera).
    - Dentro de `margen_borde_rio_m` de la entrada o la salida del río (`mundo/terraformacion`, regla 11), un tramo que necesite terraformación no es construible.
13. **Ancho:** configurable entre `ancho_min_m` y `ancho_max_m` de su tipo. La validación de datos exige `radio_curva_min_m` > `ancho_max_m` / 2 en cada tipo (con la igualdad, el borde interior acabaría en punta), para que el borde interior de una curva no se cruce consigo mismo.
14. **Determinismo.** Los planos y las ediciones son comandos. Con el mismo estado y los mismos comandos, la red y el desgaste son los mismos.
15. **Fuera del MVP:**
    - caminos compactado y pavimentado (elección del usuario, 2026-11-21);
    - tablas de animales y carros;
    - mantenimiento y desgaste de los caminos construidos;
    - puentes;
    - cruces a distinto nivel.

### Estados y transiciones

**Tramo de camino**

| Estado | Pasa a | Cuándo |
|---|---|---|
| Plano | En obra | El jugador confirma el plano (solo si todos sus tramos son construibles) |
| Plano | — (se borra) | El jugador lo descarta |
| En obra | Construido | Terminan su terraformación y su superficie |
| En obra | — (se cancela) | El jugador lo edita o lo elimina: lo hecho se queda |
| En obra | Borrado (en parte) | Una terraformación ajena sin "respetar caminos" pasa por él |
| Construido | Cortado | En un vado, el agua pasa de `profundidad_vadeable_max_m`; en una pasarela, llega al tablero |
| Cortado | Construido | El agua baja `histeresis_agua_m` por debajo de ese nivel |
| Construido o Cortado | Borrado (en parte) | Una terraformación ajena sin "respetar caminos" pasa por él: el tramo se parte y la parte pisada no vuelve |
| Construido o Cortado | Desmantelado | El jugador lo elimina: queda el desgaste |

**Desgaste de un sitio:** sin desgaste → sendero al superar `umbral_sendero`; sendero → sin desgaste al bajar de `umbral_borrado_sendero`.

**Barro de un sitio:** seco → embarrado cuando el exceso de agua del día supera `exceso_barro_mm` (F1); embarrado → seco tras `dias_secado_barro` días seguidos sin superarlo.

**Cadencias**

| Qué | Cuándo avanza |
|---|---|
| Uso, decaimiento y sendero (F4) | Una vez por día de juego |
| Barro | Una vez por día de juego, tras la humedad del suelo (hidrología, F3) |
| Cortado y Construido | Con el reloj hidrológico, al cruzar los umbrales |
| Obra | Con el trabajo de los colonos (obras) |
| Planos y ediciones | Por comando |

### Interacción con otros sistemas

| Sistema | Entra a caminos | Sale de caminos | Dueño |
|---|---|---|---|
| mundo/generacion-del-mapa | Terreno, sustrato, trazado del cauce y de las ramblas | — | Generación |
| mundo/terraformacion | Cortes, rellenos y muros ejecutados; partes de tramo que borra | Encargos de cortes y rellenos; bordes duros ("respetar caminos") | Terraformación: el terreno. Caminos: lo que pide y sus bordes |
| agua/hidrologia | Profundidad del agua; exceso de agua del día (agua disponible menos infiltrada, F2) | `factor_infiltracion_camino` por sitio | Hidrología: el agua. Caminos: su factor |
| construccion/obras | Avance de los tramos | Encargos de camino; orden preferido | Obras |
| colonos, logistica/transporte | Travesías de los colonos (uso) | Factores de desplazamiento; sitios intransitables | Caminos (los factores) |
| ecologia/vegetacion | Densidad de vegetación; producto de las plantas retiradas | Plantas retiradas | Vegetación |
| produccion/recursos-y-materiales | — | Madera de las pasarelas | Recursos |
| interfaz/herramientas-de-trazado | El dibujo del jugador | Plano, ajustes, avisos y coste | Interfaz |
| Arquitectura (rutas) | — | Red y coste de desplazamiento por sitio y sentido | ADR |

## Fórmulas

### F1. Velocidad de un colono

La fórmula se define como:

`v = v_base × f_superficie × f_pendiente × f_agua × f_veg`

`f_pendiente = exp(−3,5 × |s + 0,05|) / exp(−3,5 × 0,05)` si `atan(|s|) ≤ pendiente_max_transitable_grados` o hay camino; si no, el sitio es intransitable (función de senderismo de Tobler, 1993, normalizada para que en llano valga 1)

`f_veg = 1 − freno_veg_max × densidad`

`exceso = agua_disponible − I` (de hidrología, F2); hay barro si el exceso del día supera `exceso_barro_mm` en un camino de tierra o sobre limo o arcilla, y dura hasta `dias_secado_barro` días seguidos sin superarlo

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| v_base | float | 0,5–2 | m/s | data/ | Velocidad a pie en llano (`velocidad_base_m_s`; provisional hasta que colonos defina la suya) |
| f_superficie | float | 0,06–1,8 | — | data/ | `factor_superficie_camino[tipo]` si hay camino o sendero; si no, `factor_superficie_sustrato[sustrato]`; por `factor_barro` si hay barro |
| s | float | — | m/m | calculado | Pendiente en el sentido de la marcha (positiva cuesta arriba); `s = tan(pendiente en grados)` |
| 3,5 y 0,05 | float | — | — | constante universal | Coeficientes empíricos de Tobler (1993) |
| f_agua | float | 0–1 | — | calculado | 1 con agua por debajo de `profundidad_visible_min_m` (hidrología); `factor_vado` hasta `profundidad_vadeable_max_m`; 0 por encima (intransitable) |
| freno_veg_max | float | 0–0,5 | — | data/ | Freno máximo de la vegetación densa |
| densidad | float | 0–1 | — | calculado | Densidad de vegetación del sitio (de `ecologia/vegetacion`) |
| agua_disponible, I | float | ≥ 0 | mm/día | calculado | Lluvia más lámina, e infiltración del día (hidrología, F2) |

**Rango de salida:** 0 (intransitable: agua profunda o pendiente fuera de camino) o positiva. Con los valores iniciales, el máximo es 1,2 × 1,25 × 1,19 ≈ 1,79 m/s, en camino de tierra y bajada del 5 %. Con los extremos de los rangos seguros, 2 × 1,8 × 1,19 ≈ 4,3 m/s. La vegetación frena como mucho a la mitad.
**Ejemplos:**
- Camino de tierra con una subida del 10 %: f_pendiente = exp(−0,525) / exp(−0,175) ≈ 0,705, y v = 1,2 × 1,25 × 0,705 ≈ 1,06 m/s.
- Ladera de grava sin camino al 20 %: f_pendiente ≈ 0,497, y v = 1,2 × 0,9 × 0,497 ≈ 0,54 m/s, la mitad.
- Camino de tierra embarrado en llano: 1,2 × 1,25 × 0,6 = 0,90 m/s, por debajo de la grava sin camino (1,08 m/s). Es intencionado: con barro, el atajo campo a través puede compensar.

### F2. Pendiente de un tramo

La fórmula se define como:

- Rasante fija: `pendiente = atan(|h₂ − h₁| / L_planta)`
- Seguir el terreno: la pendiente máxima del perfil suavizado (regla 3), medida en el sentido del eje del tramo con la F1 de `mundo/generacion-del-mapa` aplicada a puntos consecutivos del eje
- Condición: `pendiente ≤ min(pendiente_max_grados[tipo], límite del jugador)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h₁, h₂ | float | — | m | calculado | Altura de los dos nodos |
| L_planta | float | ≥ `separacion_nodos_min_m` | m | calculado | Longitud del tramo vista desde arriba, también a lo largo de una curva |
| pendiente_max_grados[tipo] | float | 5–30 | ° | data/ | Pendiente máxima del tipo; nunca mayor que `pendiente_max_transitable_grados` |
| longitud_suavizado_m | float | 2–30 | m | data/ | Longitud sobre la que se suaviza el perfil |

**Rango de salida:** de 0 a 90°; se cumple o no la condición. Un camino que va por una curva de nivel tiene pendiente 0 aunque la ladera sea empinada.
**Ejemplo:** 4 m de desnivel en 50 m dan 4,6°.

### F3. Ajuste con límite (regla 4)

La fórmula se define como:

`h₂' = h₁ ± tan(límite) × L_planta` (solo si la pendiente supera el límite)

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| límite | float | 0–`pendiente_max_grados[tipo]` | ° | calculado | Límite que fija el jugador en la herramienta |

**Rango de salida:** la nueva altura del segundo nodo, con la misma dirección (sube o baja) que la del clic. Si el segundo nodo es una unión o tiene altura escrita, manda esa altura (regla 1) y, si así se pasa del límite, el tramo no es construible.
**Ejemplo:** con un límite de 8° en 50 m, la diferencia de altura máxima es de 7,03 m.

### F4. Uso y sendero

La fórmula se define como:

`uso' = uso × (1 − decaimiento_uso_dia) + travesias_del_dia`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| uso | float | ≥ 0 | travesías | calculado | Uso acumulado del sitio |
| decaimiento_uso_dia | float | 0,01–0,5 | 1/día | data/ | Fracción del uso que se olvida cada día |
| travesias_del_dia | int | ≥ 0 | travesías | calculado | Veces que un colono ha entrado en el sitio ese día |
| umbral_sendero, umbral_borrado_sendero | float | > 0 | travesías | data/ | Aparece por encima del primero; se borra por debajo del segundo. La validación de datos exige que el segundo sea menor |

**Rango de salida:** ≥ 0. En equilibrio, `uso = travesías diarias / decaimiento_uso_dia`, al que se llega sin superarlo. Para que salga un sendero hacen falta más de `umbral_sendero × decaimiento_uso_dia` travesías diarias sostenidas.
**Ejemplo:** con 0,05 de decaimiento y un umbral de 100, 5 travesías diarias no bastan (el uso tiende a 100 sin pasarlo). Con 6, `uso = 120 × (1 − 0,95ⁿ)` supera 100 el día 35. Sin uso, un sendero de 100 baja de 40 el día 18.
**Extremo:** con decaimiento 0 nunca se borraría un sendero; por eso el mínimo es mayor que 0.

### F5. Trabajo y madera de construcción

Las fórmulas se definen como:

`trabajo = área × horas_camino_m2[tipo] + trabajo_terraformacion + L_pasarela × (horas_pasarela_m + horas_pilares_m2 × altura_pasarela)`

`madera = L_pasarela × (madera_tablero_m3_por_m + madera_pilares_m3_por_m2 × altura_pasarela)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| área | float | ≥ 0 | m² | calculado | Superficie del camino sin contar las pasarelas |
| horas_camino_m2[tipo] | float | 0,1–4 | h/m² | data/ | Trabajo de superficie por tipo |
| trabajo_terraformacion | float | ≥ 0 | h | calculado | F3 de `mundo/terraformacion` para los cortes y rellenos encargados |
| L_pasarela | float | 0–`luz_pasarela_max_m` | m | calculado | Longitud de cada pasarela |
| altura_pasarela | float | `altura_pasarela_min_m`–`altura_pasarela_max_m` | m | calculado | Altura elegida por el jugador (regla 9) |
| horas_pasarela_m | float | 1–20 | h/m | data/ | Trabajo del tablero por metro |
| horas_pilares_m2 | float | 0,2–10 | h/m² | data/ | Trabajo de pilares por metro de pasarela y metro de altura |
| madera_tablero_m3_por_m | float | 0,05–1 | m³/m | data/ | Madera del tablero por metro |
| madera_pilares_m3_por_m2 | float | 0,01–0,5 | m³/m² | data/ | Madera de pilares por metro de pasarela y metro de altura |

**Rango de salida:** ≥ 0 horas de trabajo de un colono y ≥ 0 m³ de madera.
**Ejemplo:** 100 m de camino de tierra de 2 m de ancho con 0,5 h/m² son 100 h. Una pasarela de 10 m a 1 m de altura suma 10 × (4 + 1 × 1) = 50 h y 10 × (0,15 + 0,05 × 1) = 2,0 m³ de madera. A 3 m de altura serían 70 h y 3,0 m³.

## Casos límite

- **Si un camino nuevo cruza otro a distinta altura:** el nodo de unión toma la altura del camino existente y la rasante del nuevo se recalcula (regla 1). Si así se pasa de su pendiente máxima, no se puede cruzar a nivel: el tramo no es construible y no se crea el nodo. Los cruces a distinto nivel quedan fuera del MVP.
- **Si una curva se dibuja más cerrada que su radio mínimo:** la herramienta la abre hasta `radio_curva_min_m` y lo muestra.
- **Si un camino cruza un cauce o una rambla:** nunca se rellena, aunque esté seco. Ese tramo es un vado o una pasarela (regla 9).
- **Si una pasarela supera su luz máxima o su altura está fuera de rango, o un vado supera `longitud_vado_max_m`:** no es construible, y el plano lo avisa.
- **Si una unión cae sobre el tablero de una pasarela o dentro de un vado:** no es construible (regla 9).
- **Si el ancho pedido está fuera de rango:** la herramienta no deja salir de `ancho_min_m`–`ancho_max_m`.
- **Si solo parte de un tramo "siguiendo el terreno" es demasiado empinada:** solo esa parte se marca como no construible, y el plano no se puede confirmar hasta corregirla. El jugador puede pasarla a rasante fija o cambiar el trazado.
- **Si un tramo se solapa con otro sin compartir nodos:** no es construible, y el plano lo avisa.
- **Si el límite que fija el jugador es mayor que el máximo del tipo:** se usa el del tipo. Si es menor, se usa el del jugador.
- **Si una terraformación ajena borra parte de un tramo:** el tramo se parte, y los nodos sueltos siguen ahí, con un aviso en el mundo. Desde el plano se puede volver a unir.
- **Si se desmantela un camino con rasante fija:** los cortes y rellenos que hizo terraformación se quedan, porque son permanentes. Solo desaparece la superficie.
- **Si se edita un tramo que está en obra:** se pide confirmación; lo pendiente se cancela y se planifica lo nuevo. Lo ya hecho se queda.
- **Si un colono está cruzando un vado cuando se corta:** termina de cruzar. Nadie empieza a cruzar un paso cortado.
- **Si el agua oscila alrededor del umbral de un vado o una pasarela:** la histéresis (`histeresis_agua_m`) evita que el tramo cambie de estado a cada subida y bajada.
- **Si la lluvia es la media fija de `data/` (sin clima):** casi nunca supera `exceso_barro_mm`, así que el barro aparece sobre todo con lámina de agua (charcas, inundación). Con tormentas de `mundo/clima` aparecerá más.
- **Si un vado está bajo agua:** ahí no crece el uso ni se forma sendero.
- **Si una crecida corta un camino:** el tramo pasa a Cortado. Buscar otra ruta es cosa de la arquitectura de rutas.
- [PREGUNTA] **Si los colonos cruzan campos de cultivo:** ¿el desgaste se aplica igual o los campos lo impiden? Se decide con `produccion/zonas`.

## Dependencias

**Caminos depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (borrador) | Fuerte | Terreno, sustrato, trazado del cauce y de las ramblas; `ancho_cauce_m` (garantía de cruce) | — |
| mundo/terraformacion (borrador) | Fuerte | Cortes y rellenos; bordes duros ("respetar caminos"); partes de tramo borradas | — |
| agua/hidrologia (borrador) | Fuerte | Profundidad del agua; exceso de agua del día (F2) | — |
| construccion/obras | Fuerte | Ejecuta los tramos | Modo de validación: aplica directamente (ciclo 7 del mapa de sistemas) |
| ecologia/vegetacion | Débil | Densidad de vegetación; plantas retiradas; efecto del sendero sobre las plantas | Provisional: densidad 0, leña por planta en `data/` y sin efecto del sendero |
| produccion/recursos-y-materiales | Débil | Madera de las pasarelas | Provisional: ID `madera` |

**Dependen de caminos:** logistica/transporte, colonos/trabajo y colonos/necesidades (al desplazarse), produccion/zonas, construccion/obras, agua/hidrologia (`factor_infiltracion_camino`), mundo/terraformacion ("respetar caminos"), interfaz/herramientas-de-trazado (base), interfaz/capas-de-informacion y la arquitectura de rutas. Hidrología y terraformación ya la nombran; los demás tendrán que hacerlo cuando tengan especificación.

Hidrología expone el exceso de agua del día por sitio (`agua_disponible − I`, F2) para el barro, y la regla 11 de terraformación recoge la opción "respetar caminos" (regla 12 de caminos); las dos se actualizaron con esta revisión (2026-11-22).

## Parámetros (van a data/)

Valores propuestos; se revisan con las especificaciones de colonos y transporte.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `velocidad_base_m_s` (provisional) | 1,2 | 0,5–2 | Las distancias no importan | Todo queda lejos | F1 |
| `factor_superficie_camino` (sendero / tierra) | 1,10 / 1,25 | 1–1,8 | Construir caminos es obligatorio | Los caminos no merecen la pena | F1 (B: logistics, "Tipos de camino") |
| `factor_superficie_sustrato` (grava / arena / limo / arcilla / roca) | 0,9 / 0,7 / 0,9 / 0,85 / 0,8 | 0,3–1 | — | El campo a través es impracticable | F1 |
| `pendiente_max_transitable_grados` | 30 | 20–45 | Se suben acantilados | Las laderas son muros | F1, regla 8 |
| `exceso_barro_mm` | 2 | 0,5–20 | Nunca hay barro | Barro casi siempre | F1, hidrología F2 |
| `dias_secado_barro` | 2 | 1–10 | El barro dura semanas | El barro no se nota | F1 |
| `factor_barro` | 0,6 | 0,2–1 | La lluvia no se nota | La lluvia paraliza la colonia | F1 |
| `profundidad_vadeable_max_m` | 0,5 | 0,2–1 | Se cruza cualquier río | El arroyo es una barrera | Reglas 8 y 9 |
| `factor_vado` | 0,4 | 0,1–0,8 | Vadear es gratis | — | F1 |
| `histeresis_agua_m` | 0,05 | 0,01–0,3 | Pasos cortados mucho tiempo | Los tramos parpadean | Estados |
| `freno_veg_max` | 0,3 | 0–0,5 | El matorral es un muro | La vegetación no se nota | F1 |
| `pendiente_max_grados` (tierra) | 15 | 5–30 | Caminos irreales | Casi nada es construible | F2 |
| `radio_curva_min_m` (tierra) | 5 | 1–50; > `ancho_max_m` / 2 | Curvas imposibles en ladera | Zigzags irreales | Reglas 2 y 13 |
| `separacion_nodos_min_m` | 2 | 0,5–10 | Trazados toscos | Pendientes absurdas en tramos mínimos | Regla 1, F2 |
| `longitud_suavizado_m` | 8 | 2–30 | El camino se separa del relieve | Camino abollado | Regla 3, F2 |
| `ajuste_terreno_max_m` | 0,5 | 0–2 | Terraformación escondida | Seguir el terreno no sirve en ladera | Regla 3 |
| `ancho_min_m` / `ancho_max_m` (tierra) | 1,5 / 4 | 0,5–6 | — | — | Regla 13 |
| `horas_camino_m2` (tierra) | 0,5 | 0,1–4 | Nadie construye caminos | Caminos gratis | F5 |
| `altura_pasarela_min_m` / `altura_pasarela_max_m` | 0,5 / 4 | 0,3–6 | Pasarelas irreales | Se corta con cualquier subida del agua | Regla 9, F5 |
| `luz_pasarela_max_m` | 15 | 3–40; ≥ `ancho_cauce_m` | — | El cauce no se puede cruzar | Regla 9 |
| `longitud_vado_max_m` | 15 | 3–40; ≥ `ancho_cauce_m` | Caminos que recorren el lecho | El cauce no se puede vadear | Regla 9 |
| `madera_tablero_m3_por_m` | 0,15 | 0,05–1 | Pasarelas carísimas | — | F5 |
| `madera_pilares_m3_por_m2` | 0,05 | 0,01–0,5 | Solo pasarelas bajas | La altura sale gratis | F5 |
| `horas_pasarela_m` | 4 | 1–20 | — | — | F5 |
| `horas_pilares_m2` | 1 | 0,2–10 | Solo pasarelas bajas | La altura sale gratis | F5 |
| `factor_infiltracion_camino` (sendero / tierra) | 0,7 / 0,5 | 0–1 | Los caminos no afectan al agua | Escorrentía exagerada | Regla 10, hidrología F2 |
| `decaimiento_uso_dia` | 0,05 | 0,01–0,5 | Senderos efímeros | Senderos eternos | F4 |
| `umbral_sendero` / `umbral_borrado_sendero` | 100 / 40 | 10–1000; el segundo menor | No salen senderos | Senderos por todas partes | F4 |

## Requisitos visuales y sonoros

- **Sendero:** desgaste del terreno de debajo, con algunas piedras en los bordes (elección del usuario, 2026-11-21). Aparece y se desvanece de forma gradual: la intensidad sigue al uso del sitio (`uso / umbral_sendero`), no al estado binario.
- **Camino de tierra:**
  - bordes irregulares, con variación natural y textura de la propia tierra (B: logistics, característica 6);
  - "Los caminos no deberían parecer bandas geométricas artificiales" (lo juzga el usuario en captura);
  - cuando se embarra, se nota.
- **Continuidad:** las uniones, los cruces y los tramos curvos se ven sin huecos, solapes ni saltos. Los bordes se funden con la vegetación y el suelo de alrededor (B: logistics, característica 7).
- **Obra:** se ve avanzar tramo a tramo.
- **Pasarela:** tablero y pilares de madera, visibles sobre el agua; la altura de los pilares se lee. **Vado:** se ven los colonos cruzando con el agua por las piernas.
- **Estados críticos en el mundo (principio transversal):** un tramo Cortado se ve cortado (agua sobre el vado o el tablero); una parte Borrada deja los extremos del camino visiblemente interrumpidos; un tramo no construible del plano se marca con forma o rayado, no solo con color.
- **Lo que necesita la vista:** nodos, tramos (forma, ancho, tipo y rasante), pasarelas (altura), el uso de cada sitio, el barro y el estado de cada tramo.
- **Coste de render de una red grande:** → ADR (B: logistics, característica 10).
- **Sonido:** pasos que cambian según la superficie (tierra, grava, barro o agua). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Herramienta de caminos:**
  - modos en planta: recto, libre y curva (la curva, tangente con clic final, o de tres puntos con una tecla);
  - modos en alzado: seguir el terreno o rasante fija, con la altura escrita a mano en un nodo;
  - límite de pendiente configurable;
  - tipo y ancho (en el MVP, solo camino de tierra);
  - vado o pasarela en cada cruce de cauce, y la altura de la pasarela;
  - convertir un sendero en camino.
- **Mientras se dibuja:**
  - pendiente de cada tramo;
  - ajustes automáticos (radio, límite, altura de unión), con el valor original;
  - tramos no construibles y su motivo, marcados sin depender solo del color; la confirmación queda bloqueada mientras haya alguno;
  - cortes y rellenos previstos;
  - vados y pasarelas, con la profundidad actual del agua y la altura del tablero sobre ella;
  - plantas que se retirarán;
  - coste de trabajo y de madera.
- **Edición:** mover, añadir y borrar nodos, dividir un camino, borrar segmentos, reunir nodos sueltos y cambiar tipo o ancho (B: logistics, característica 8). Confirmación al editar un tramo en obra.
- **Consulta de un tramo:** tipo, ancho, pendiente, estado y su motivo (por ejemplo, "cortado: agua 0,7 m sobre el vado").
- **Consulta de un sitio:** velocidad relativa y su motivo (pendiente, barro, vado, vegetación), y el uso.
- **Avisos:** tramo cortado y camino partido por una terraformación (de `interfaz/avisos`).
- **Requisito del usuario:** la herramienta tiene que ser muy versátil y resolver la mayoría de situaciones.

📌 Interfaz: el ux-designer debe especificar la herramienta en `docs/10-sistemas/interfaz/herramientas-de-trazado/` (la base: caminos y terreno) antes de las historias, incluida la opción "respetar caminos" de la terraformación.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| mundo/generacion-del-mapa | F1 (pendiente entre puntos), sustrato, trazado del cauce y de las ramblas, `ancho_cauce_m` | Reglas 8 y 9; F2 |
| mundo/terraformacion | Encargos; F3 (trabajo), F4 y F5 (taludes y muros); regla 3 (orden de obra); regla 11 (caminos y margen del río); regla 12 (permanencia) | Reglas 3, 4, 6, 11 y 12; F5 |
| agua/hidrologia | F2 (infiltración y exceso de agua), profundidad del agua, `profundidad_visible_min_m` | Reglas 7, 8, 9 y 10; F1 |
| construccion/obras (sin especificación) | Ejecución y orden de los tramos | Regla 6 |
| ecologia/vegetacion (sin especificación) | Densidad; producto de las plantas retiradas; efecto del sendero | Reglas 6 y 7; F1 |
| produccion/recursos-y-materiales (sin especificación) | Madera de las pasarelas | Regla 9; F5 |

## Pendiente de arquitectura (→ ADR)

- **Rutas** con cientos de colonos (D2):
  - algoritmo y cómo usa el coste de desplazamiento de cada sitio;
  - coste distinto en cada sentido;
  - sitios intransitables;
  - campo a través además de la red;
  - invalidación de rutas por obras, crecidas, barro, senderos y red partida.
- **Representación de la red:** nodos, tramos y curvas (tipo de curva y muestreo).
- **Malla del camino:**
  - generación y actualización localizada tras una edición o una terraformación;
  - uniones T y X y costuras entre trozos;
  - relación con el terreno (malla superpuesta, deformación o calco);
  - fundido de bordes;
  - LOD.

  Depende del spike R-06 (B: logistics, característica 10).
- **Desgaste:**
  - registro del uso de cada sitio a escala del mapa, denso o disperso;
  - resolución frente al ancho de un sendero;
  - cómo se pinta;
  - piedras de los bordes, deterministas con semilla.
- **Determinismo:** orden de aplicación de comandos y de suma del uso, y `exp` de Tobler igual en todos los equipos (por ejemplo, tabla por pendiente).
- **Guardado** de la red, el uso, el barro y los estados.

## Preguntas abiertas

- [PREGUNTA] Desgaste sobre campos de cultivo (Casos límite): se decide con `produccion/zonas`. **Aplazada por el usuario (2026-11-22)** a la especificación de zonas; no bloquea la aprobación de caminos.
- [PREGUNTA] Límites de las uniones (regla 1): ángulo mínimo, número máximo de ramas en un nodo, distancia mínima entre dos uniones y forma de la unión entre ramas de distinto ancho. El usuario pide decidirlos cuando corresponda, junto con un sistema de validación extenso de uniones (2026-11-22). Afecta a reglas: impide la aprobación hasta que se decida o se aplace de forma explícita.
