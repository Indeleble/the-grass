---
titulo: Pruebas — Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-23
relacionados:
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Pruebas — Caminos

Los nombres entre comillas invertidas son parámetros de `data/`, con los valores iniciales de la especificación salvo que el criterio diga otros.

**Cómo se prueban.**
- **Automático (validación):** en el modo de validación, que aplica los planos directamente.
- **Automático (doble):** los criterios que necesitan obras en curso, colonos que se mueven o agua usan en el test un doble de `construccion/obras`, de los colonos o de `agua/hidrologia` que hace lo que el test le dice. Hasta que existan esas especificaciones, el doble solo cumple lo que dice esta especificación.
- **Tolerancias:** alturas y distancias, 1e-6 m (o la tolerancia de la celda que fije el ADR); ángulos, 1e-6°; velocidades y usos, lo que diga cada criterio. Los umbrales de agua se prueban en milímetros enteros.
- Los criterios de uniones (ángulos, ramas, distancias) esperan a la [PREGUNTA] de la regla 1.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un camino nuevo que cruza uno existente WHEN se confirma THEN se crea un nodo X compartido por los dos | Regla 1 | automático (validación) |
| CA-02 | GIVEN un camino nuevo que termina sobre uno existente WHEN se confirma THEN se crea un nodo T, con la altura del tramo existente en ese punto | Regla 1 | automático (validación) |
| CA-03 | GIVEN un nodo de unión con un camino existente 1 m más alto que el terreno del clic WHEN se dibuja en rasante fija THEN el nodo toma la altura del existente y el plano muestra la altura original y la ajustada; ningún tramo construido cambia | Regla 1 | automático |
| CA-04 | GIVEN un camino de tierra que se une a uno existente 3 m más alto a 10 m de distancia (16,7° > 15°) WHEN se dibuja THEN el tramo es no construible, el plano no se puede confirmar y no se crea el nodo | Caso límite del cruce a distinta altura, regla 5 | automático |
| CA-05 | GIVEN un nodo existente WHEN se coloca otro a 1,99 m sin unirse THEN no es construible; a 2,00 m, sí | Regla 1 | automático |
| CA-05b | GIVEN un trazo que pasa a 1,5 m de un nodo sin terminar en él WHEN se dibuja THEN se desvía hasta el nodo y se une a él, marcado como ajustado; una unión sobre un tramo a 1,5 m de uno de sus nodos se hace en ese nodo | Regla 1 | automático |
| CA-05c | GIVEN un trazo paralelo a un camino con el eje a 1,9 m del suyo WHEN se dibuja THEN reutiliza esa parte sin coste; con el eje a 3 m y los bordes tocándose, es un solape no construible | Regla 1 | automático |
| CA-05d | GIVEN un anillo de dos nodos WHEN se dibuja THEN no es construible; con tres, sí | Regla 1 | automático |
| CA-06 | GIVEN dos clics en modo recto WHEN se dibuja THEN el tramo es una recta entre ellos | Regla 2 | automático |
| CA-07 | GIVEN una curva tangente WHEN se dibuja THEN la dirección en la unión con el tramo anterior difiere menos de 1° | Regla 2 | automático |
| CA-08 | GIVEN una curva dibujada con radio 3 m y `radio_curva_min_m` = 5 WHEN se suelta THEN el radio mínimo de la curva resultante es ≥ 5 m (± 0,01) y el plano muestra el ajuste | Regla 2, caso límite del radio | automático |
| CA-09 | GIVEN una curva de tres puntos WHEN se dibuja THEN pasa por el inicio y el final (± 0,01 m), y al mover el punto de control cambia su forma sin mover los extremos | Regla 2 | automático |
| CA-10 | GIVEN un trazo a mano alzada fijo de prueba (semilla 7, ruido de 0,3 m de amplitud) WHEN se suelta THEN la curvatura muestreada cada 0,5 m es ≤ 1 / `radio_curva_min_m` (± 1e-3) en todos los puntos | Regla 2 | automático |
| CA-11 | GIVEN una ladera de 20° y un tramo por una curva de nivel en "seguir el terreno" WHEN se dibuja THEN la pendiente del tramo es 0° (± 0,5°); con ancho 2 m o 2,74 m es construible, con 2,76 m no (aplanado lateral sobre `ajuste_terreno_max_m`) | Regla 3, F2, caso límite de la ladera | automático |
| CA-12 | GIVEN "seguir el terreno" sobre un perfil con 20 m a 20° entre partes de 5° WHEN se dibuja un camino de tierra THEN se marca como no construible la parte cuya pendiente suavizada pasa de 15° y el plano no se puede confirmar; un perfil a 15,00° es construible | Regla 3, regla 5, caso límite del tramo parcial | automático |
| CA-13 | GIVEN "seguir el terreno" WHEN el terreno tiene un bulto de 0,3 m THEN es construible y ningún corte pasa de 0,3 m; con un bulto cuya diferencia tras suavizar es de 0,50 m, construible; con 0,51 m, no | Regla 3 | automático |
| CA-14 | GIVEN rasante fija entre dos nodos, en recta y en curva WHEN se dibuja THEN en puntos cada 1 m de arco la pendiente difiere ≤ 0,1° de atan(Δh / L_planta), y cada tramo que cambia el terreno tiene su propio encargo de terraformación | Regla 4, regla 6, F2 | automático |
| CA-15 | GIVEN 4 m de desnivel en 50 m WHEN se calcula F2 THEN da 4,57° (± 0,01) | F2 | automático |
| CA-16 | GIVEN un límite de 8° en un tramo de 50 m WHEN el clic queda 10 m más alto THEN la diferencia se ajusta a 7,03 m (± 0,01); 10 m más bajo, −7,03 m; 5 m más alto, no cambia; con límite 0°, el tramo queda horizontal | Regla 4, F3 | automático |
| CA-16b | GIVEN un segundo nodo que es una unión cuya altura da más pendiente que el límite WHEN se dibuja THEN manda la altura de la unión y el tramo no es construible | Regla 1, F3 | automático |
| CA-17 | GIVEN un camino de tierra (máximo 15°) WHEN el jugador fija un límite de 10° THEN manda 10°; con 15,01° o 20°, manda 15° | Caso límite del límite del jugador | automático |
| CA-18 | GIVEN un tramo que se solapa con otro sin nodos comunes WHEN se intenta confirmar THEN no se puede | Caso límite del solape, regla 5 | automático |
| CA-19 | GIVEN un ancho pedido de 1,49 y de 4,01 m en un camino de tierra WHEN se dibuja THEN queda en 1,5 y 4 m; 1,5 y 4 m se aceptan tal cual | Regla 13, caso límite del ancho | automático |
| CA-20 | GIVEN datos en los que, uno cada vez: `radio_curva_min_m` = `ancho_max_m` / 2; `umbral_borrado_sendero` = `umbral_sendero`; `ancho_cauce_m` = `luz_pasarela_max_m` + 0,01; `ancho_cauce_m` = `longitud_vado_max_m` + 0,01; `pendiente_max_grados` > `pendiente_max_transitable_grados`; `altura_pasarela_min_m` > `altura_pasarela_max_m`; `ancho_min_m` > `ancho_max_m`; `histeresis_agua_m` ≥ `profundidad_vadeable_max_m` o ≥ `altura_pasarela_min_m` WHEN se validan al arrancar THEN la validación falla con un mensaje que nombra el parámetro; con `radio_curva_min_m` = `ancho_max_m` / 2 + 0,01 y `ancho_cauce_m` = `luz_pasarela_max_m`, pasa | Reglas 9 y 13, F2, F4, Parámetros | automático (datos) |
| CA-21 | GIVEN un camino confirmado WHEN se construye en el modo de validación THEN en cada tramo su encargo de terraformación termina antes que la superficie | Regla 6 | automático (validación) |
| CA-22 | GIVEN un camino confirmado sobre 5 plantas fuera de la huella de su terraformación WHEN se construye THEN las 5 se retiran, dejan su producto y suman 5 × `horas_retirar_planta` al trabajo | Regla 6, F5 | automático (validación) |
| CA-23 | GIVEN un tramo en obra con un escalón de 1 m que deja su terraformación WHEN un colono lo recorre THEN su velocidad es la del terreno sin camino y no puede dar el paso del escalón | Regla 6, regla 8 | automático (doble) |
| CA-23b | GIVEN un tramo construido que se reemplaza por una edición WHEN un colono lo recorre antes de que la obra nueva sustituya su superficie THEN se mueve con la velocidad del camino | Regla 11, estados | automático (doble) |
| CA-24 | GIVEN 6 travesías al día con `decaimiento_uso_dia` = 0,05 y `umbral_sendero` = 100, desde uso 0 WHEN pasan los días THEN el día 34 no hay sendero (uso 99,02 ± 0,01) y el día 35 sí (uso 100,07 ± 0,01) | Regla 7, F4 | automático |
| CA-25 | GIVEN 5 travesías al día con los mismos datos WHEN pasan 400 días THEN no hay sendero | F4 | automático |
| CA-26 | GIVEN un sitio con uso 100 y sendero WHEN pasan días sin travesías THEN el día 17 sigue el sendero y el día 18 se borra (uso 39,7) | Regla 7, F4 | automático |
| CA-27 | GIVEN un sitio con sendero WHEN se fija su uso en 41, luego 40, luego 39,99 THEN sigue con sendero con 41 y 40, y lo pierde con 39,99; WHEN después sube a 60 y a 100 THEN no reaparece; con 100,01, sí | Regla 7 (histéresis) | automático |
| CA-28 | GIVEN un sitio con 0,05 m de agua WHEN lo cruzan colonos durante 10 días THEN su uso no crece (uso ≤ uso inicial × 0,95¹⁰); con 0,049 m, crece | Regla 7, caso límite del vado | automático (doble) |
| CA-29 | GIVEN la función de Tobler normalizada WHEN se evalúa THEN f(0) = 1,000, f(−0,05) = 1,191 y f(−0,04) y f(−0,06) son menores (± 0,001) | F1 | automático |
| CA-30 | GIVEN un camino de tierra con una subida del 10 % WHEN se calcula la velocidad THEN da 1,06 m/s, y en bajada del 10 %, 1,50 m/s (± 0,01) | F1, regla 8 | automático |
| CA-31 | GIVEN una ladera de grava sin camino al 20 % WHEN se calcula la velocidad THEN da 0,54 m/s (± 0,01); un sendero en llano da 1,32 m/s; con densidad de vegetación 1, `f_veg` = 0,7 | F1 | automático |
| CA-32 | GIVEN un paso sin camino WHEN su pendiente es 30,00° THEN es transitable; con 30,01°, no; con un camino construido a 31°, sí; con un sendero a 31°, no; y un paso a 0° sobre una ladera de 40° (por la curva de nivel), sí | F1, regla 8 | automático |
| CA-33 | GIVEN agua de 0,049, 0,050, 0,500 y 0,501 m en un sitio que no es vado ni pasarela WHEN se calcula f_agua THEN da 1, `factor_vado`, `factor_vado` y 0 | F1, regla 8 | automático |
| CA-33b | GIVEN un vado no cortado con 0,47 m de agua tras haber estado cortado y reabierto, y una pasarela no cortada con 0,8 m de agua bajo un tablero a 1 m WHEN se calcula f_agua THEN el vado da `factor_vado` y la pasarela 1 | F1, regla 9 | automático |
| CA-34 | GIVEN un camino de tierra sobre limo y el limo de al lado, con agua e infiltración fijadas para que el exceso del camino sea de 2,00 mm y luego de 2,01 mm WHEN se evalúa el barro THEN con 2,00 mm no hay barro y con 2,01 mm el camino se embarra (el terreno de al lado no) y su velocidad se multiplica por `factor_barro`; tras 1 día sin superarlo sigue embarrado, tras 2 está seco, y un día que lo supera reinicia la cuenta | F1, regla 8 | automático (doble) |
| CA-35 | GIVEN un camino que cruza el cauce del río, en rasante fija y en seguir el terreno WHEN se confirma THEN ningún encargo rellena el cauce: ese tramo es vado o pasarela, y el vado no genera ningún encargo | Regla 9, caso límite del cauce | automático |
| CA-36 | GIVEN un camino en rasante fija que cruza una rambla seca, una zanja excavada por el jugador y una charca WHEN se confirma THEN no se encarga relleno en ninguna de ellas | Regla 9 | automático |
| CA-36b | GIVEN un camino junto a la orilla cuyo relleno tendría un talud que entra 0,5 m en el cauce WHEN se dibuja THEN esa parte no es construible | Regla 9 (huella) | automático |
| CA-37 | GIVEN un vado y un doble de hidrología WHEN la profundidad máxima sobre el tramo pasa de 500 a 501 mm THEN pasa a Cortado; WHEN baja a 460 mm THEN sigue Cortado; a 451 mm, sigue; a 450 mm, vuelve a Construido | Regla 9, estados (histéresis) | automático (doble) |
| CA-38 | GIVEN una pasarela con el tablero a cota 101,000 m WHEN la superficie del agua llega a 101,000 THEN sigue Construida; a 101,001, Cortada; baja a 100,951, sigue Cortada; a 100,950, vuelve | Regla 9, estados | automático (doble) |
| CA-39 | GIVEN un colono a mitad de un vado WHEN el vado pasa a Cortado THEN sigue avanzando con `factor_vado` hasta salir, y ningún colono empieza a cruzarlo mientras siga Cortado; lo mismo en una pasarela | Caso límite del paso cortado | automático (doble) |
| CA-39b | GIVEN un vado terminado con el agua ya en 0,6 m WHEN termina la obra THEN queda Cortado | Estados, caso límite | automático (doble) |
| CA-40 | GIVEN pasarelas WHEN la luz es 15,00 o 15,01 m THEN la primera es construible y la segunda no; WHEN la altura sobre la orilla más alta es 0,49, 0,50, 4,00 o 4,01 m THEN solo 0,50 y 4,00 son construibles | Regla 9, caso límite de la pasarela | automático |
| CA-40b | GIVEN vados de 15,00 y 15,01 m (`longitud_vado_max_m` = 15) WHEN se dibujan THEN el primero es construible y el segundo no | Regla 9, caso límite del vado | automático |
| CA-40c | GIVEN una pasarela WHEN un camino nuevo termina sobre su tablero THEN no es construible y no se crea el nodo; terminando en el extremo, en tierra firme, sí | Regla 9 | automático |
| CA-40d | GIVEN un vado WHEN un camino nuevo termina dentro de él THEN no es construible y no se crea el nodo | Regla 9 | automático |
| CA-40e | GIVEN una pasarela a 4 m cuyos accesos rellenan 1,5 m sobre el terreno WHEN se dibuja THEN el plano incluye la terraformación de los accesos en el coste de la pasarela y avisa "el acceso puede hacer de dique"; con accesos de 1,00 m, no avisa | Regla 9, F5 | automático |
| CA-41 | GIVEN una pasarela sobre el cauce, con sus accesos fuera de él WHEN se compara la simulación con y sin la pasarela THEN la altura del lecho y la profundidad del agua de cada celda del cauce son iguales | Regla 9, interacción con hidrología | automático (doble) |
| CA-42 | GIVEN 100 m de camino de tierra de 2 m de ancho sin terraformación ni plantas, y una pasarela de 10 m a 1 m de altura WHEN se calcula F5 THEN el trabajo es 150 h y la madera 2,0 m³ (± 1e-6); a 3 m de altura, 170 h y 3,0 m³; una pasarela de 0 m suma 0 | F5 | automático |
| CA-43 | GIVEN un camino de tierra con agua disponible por encima de la capacidad de infiltración WHEN se calcula la infiltración THEN es 0,5 veces la del mismo sitio sin camino; con camino y sendero en el mismo sitio, 0,5 (no 0,35) | Regla 10, hidrología F2 | automático |
| CA-44 | GIVEN un sitio con sendero y agua disponible por encima de la capacidad WHEN se calcula la infiltración THEN es 0,7 veces la del sitio sin desgaste; con agua por debajo de la capacidad, ambas son iguales al agua disponible; un vado, una pasarela y un tramo en obra usan 1 | Regla 10, hidrología F2 | automático |
| CA-45 | GIVEN un camino construido WHEN se mueve un nodo intermedio THEN solo cambian sus 2 tramos; un nodo de unión de 3 ramas, sus 3 tramos; un extremo, su tramo; el resto conserva su hash | Regla 11 | automático (validación) |
| CA-46 | GIVEN un camino construido WHEN se divide un tramo o se borra un segmento THEN el resto de tramos no cambia | Regla 11 | automático (validación) |
| CA-47 | GIVEN un camino de rasante fija construido sobre sitios que ya eran sendero con uso 80, y otros con uso 80 que nunca lo fueron WHEN se desmantela THEN la superficie desaparece, la terraformación hecha se queda, los primeros muestran sendero y los segundos no | Regla 7, regla 11, caso límite del desmantelado | automático (validación) |
| CA-48 | GIVEN un tramo en obra con parte de su terraformación terminada WHEN se mueve un nodo y se confirma la edición THEN lo terminado se queda, su encargo se cancela (pasa por "cerrando") y se planifica lo nuevo; si el jugador rechaza la confirmación, nada cambia | Regla 11, caso límite de la edición en obra | automático (doble) |
| CA-48b | GIVEN un tramo en obra WHEN un camino nuevo se une a él con una T THEN se pide la confirmación de editar un tramo en obra; al aceptarla, su encargo se cancela; sobre un tramo construido no se pide | Regla 11 | automático (doble) |
| CA-50 | GIVEN una obra ajena con "respetar caminos" cuya área atraviesa un camino WHEN termina THEN ninguna celda de la franja del camino cambia, la obra se ha hecho a los dos lados con su talud contra el camino, y el camino conserva posición y altura; lo mismo con el camino en obra | Regla 12 (ver terraformación CA-17c) | automático (validación) |
| CA-51 | GIVEN una obra ajena sin "respetar caminos" que pisa 4 m del interior de un tramo de 50 m WHEN termina el tramo de obra que lo pisa THEN quedan dos caminos, cada uno con un nodo suelto en el borde de la obra, se emite el aviso y no hay material en ningún acopio | Regla 12, caso límite del borrado | automático (validación) |
| CA-51b | GIVEN una obra sin "respetar caminos" que pisa un nodo de unión de 3 ramas, otra que se come el extremo de un camino y otra que deja un resto de 1,5 m WHEN terminan THEN hay 3 nodos sueltos, el nuevo extremo es suelto y el resto de 1,5 m se borra; un vado pisado se borra entero | Regla 12 | automático (validación) |
| CA-51c | GIVEN dos nodos sueltos WHEN se reúnen THEN se crea un tramo nuevo sobre el hueco, los tramos construidos no cambian y los dos dejan de ser sueltos; un nodo suelto que se prolonga deja de serlo | Regla 12 | automático (validación) |
| CA-51d | GIVEN un tramo en obra pisado sin "respetar caminos" WHEN termina el tramo de obra THEN su encargo se cancela y cada resto vuelve a "confirmado sin empezar" con un encargo nuevo | Regla 12, estados | automático (doble) |
| CA-52 | GIVEN un tramo de rasante fija cuya huella de terraformación queda a `margen_borde_rio_m` − 0,01 de la entrada del río WHEN se dibuja THEN no es construible; a `margen_borde_rio_m` exactos, sí; lo mismo en la salida y en seguir el terreno | Regla 12 | automático |
| CA-53 | GIVEN el sitio de un colono que se vuelve intransitable WHEN se aplica THEN el colono pasa al sitio transitable más cercano, y con dos a la misma distancia, al de menor índice | Regla 8 (rescate) | automático (doble) |
| CA-54 | GIVEN un plano confirmado sin empezar WHEN se cancela THEN no queda nada; empezado, lo hecho se queda | Estados | automático (doble) |
| CA-55 | GIVEN una partida con red, uso, barro, un tramo Cortado y un colono cruzándolo WHEN se guarda y se carga THEN la red, el uso, el barro, los estados y el colono que cruza son idénticos | Pendiente de arquitectura (guardado) | automático (bloqueado por el ADR de guardado) |
| CA-56 | GIVEN las semillas 1, 42 y 1000 y la misma lista de comandos de camino WHEN SimCli se ejecuta dos veces 365 días con cada una THEN el hash de la red, el uso, el barro y los estados es idéntico, sin deriva de memoria ni del coste por paso | Regla 14 | soak |
| CA-57 | GIVEN un sendero, un cruce en X y una curva WHEN el usuario revisa la captura THEN el sendero se ve como desgaste con piedras en los bordes, y no hay huecos, solapes ni saltos | Requisitos visuales y sonoros | captura |
| CA-58 | GIVEN un camino de tierra en ladera WHEN el usuario revisa la captura THEN tiene bordes irregulares, no parece una banda geométrica y no flota ni se entierra | Requisitos visuales y sonoros | captura |
| CA-59 | GIVEN un vado Cortado, un vado seco, una pasarela con pilares, un camino partido con sus nodos sueltos y un tramo no construible del plano WHEN el usuario revisa capturas cerca, lejos y en escala de grises THEN cada estado se reconoce en el mundo sin abrir ningún panel y sin depender del color | Requisitos visuales (estados críticos) | captura |
