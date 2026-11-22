---
titulo: Pruebas — Caminos
sistema: logistica/caminos
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/pruebas.md
  - docs/10-sistemas/agua/hidrologia/pruebas.md
---

# Pruebas — Caminos

Los nombres entre comillas invertidas son parámetros de `data/`, con los valores iniciales de la especificación salvo que el criterio diga otros. Mientras `construccion/obras` no exista, los criterios se prueban en el modo de validación, que aplica los tramos directamente.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un camino nuevo que cruza uno existente WHEN se confirma THEN se crea un nodo X compartido por los dos | Regla 1 | automático |
| CA-02 | GIVEN un camino nuevo que termina sobre uno existente WHEN se confirma THEN se crea un nodo T | Regla 1 | automático |
| CA-03 | GIVEN un nodo de unión con un camino existente 1 m más alto que el terreno del clic WHEN se dibuja en rasante fija THEN el nodo toma la altura del existente y el plano muestra la altura original y la ajustada | Regla 1 | automático |
| CA-04 | GIVEN un camino de tierra que se une a uno existente 3 m más alto a 10 m de distancia (16,7° > 15°) WHEN se dibuja THEN el tramo es no construible, el plano no se puede confirmar y no se crea el nodo | Caso límite del cruce a distinta altura, regla 5 | automático |
| CA-05 | GIVEN dos clics a 1 m de distancia con `separacion_nodos_min_m` = 2 WHEN se intenta crear el segundo nodo THEN no se crea | Regla 1 | automático |
| CA-06 | GIVEN dos clics en modo recto WHEN se dibuja THEN el tramo es una recta entre ellos | Regla 2 | automático |
| CA-07 | GIVEN una curva tangente WHEN se dibuja THEN la dirección en la unión con el tramo anterior difiere menos de 1° | Regla 2 | automático |
| CA-08 | GIVEN una curva dibujada con radio 3 m y `radio_curva_min_m` = 5 WHEN se suelta THEN el radio mínimo de la curva resultante es ≥ 5 m (± 0,01) y el plano muestra el ajuste | Regla 2, caso límite del radio | automático |
| CA-09 | GIVEN una curva de tres puntos WHEN se dibuja THEN pasa por el inicio y el final (± 0,01 m), y al mover el punto de control cambia su forma sin mover los extremos | Regla 2 | automático |
| CA-10 | GIVEN un trazo a mano alzada con ruido WHEN se suelta THEN la curvatura muestreada cada 0,5 m es ≤ 1 / `radio_curva_min_m` en todos los puntos, y la desviación máxima respecto al trazo es ≤ 0,5 m | Regla 2 | automático |
| CA-11 | GIVEN una ladera de 20° y un tramo que la recorre por una curva de nivel en "seguir el terreno" WHEN se dibuja THEN la pendiente del tramo es 0° (± 0,5°) y es construible | Regla 3, F2 | automático |
| CA-12 | GIVEN "seguir el terreno" sobre un perfil con una parte de 20° entre partes de 5° WHEN se dibuja un camino de tierra THEN solo la parte de 20° se marca como no construible y el plano no se puede confirmar | Regla 3, regla 5, caso límite del tramo parcial | automático |
| CA-13 | GIVEN "seguir el terreno" sobre un terreno con un bulto de 0,3 m y 2 m de largo WHEN se dibuja THEN la superficie del camino lo suaviza, y en ningún punto la diferencia con el terreno pasa de `ajuste_terreno_max_m` | Regla 3 | automático |
| CA-14 | GIVEN rasante fija entre dos nodos, en recta y en curva WHEN se dibuja THEN en puntos cada 1 m de arco la pendiente difiere ≤ 0,1° de atan(Δh / L_planta), y se crean los encargos de terraformación necesarios | Regla 4, F2 | automático |
| CA-15 | GIVEN 4 m de desnivel en 50 m WHEN se calcula F2 THEN da 4,57° (± 0,01) | F2 | automático |
| CA-16 | GIVEN un límite de 8° en un tramo de 50 m WHEN el clic queda 10 m más alto THEN la diferencia de altura se ajusta a 7,03 m (± 0,05); si queda 10 m más bajo, a −7,03 m; si queda 5 m más alto, no cambia | Regla 4, F3 | automático |
| CA-17 | GIVEN un camino de tierra (máximo 15°) WHEN el jugador fija un límite de 10° THEN manda 10°; WHEN fija 20° THEN manda 15° | Caso límite del límite del jugador | automático |
| CA-18 | GIVEN un tramo que se solapa con otro sin nodos comunes WHEN se intenta confirmar THEN no se puede | Caso límite del solape, regla 5 | automático |
| CA-19 | GIVEN un ancho pedido de 1,49 y de 4,01 m en un camino de tierra WHEN se dibuja THEN queda en 1,5 y 4 m; 1,5 y 4 m se aceptan tal cual | Regla 13, caso límite del ancho | automático |
| CA-20 | GIVEN unos datos con `radio_curva_min_m` < `ancho_max_m` / 2, o `umbral_borrado_sendero` ≥ `umbral_sendero`, o `ancho_cauce_m` > `luz_pasarela_max_m`, o `ancho_cauce_m` > `longitud_vado_max_m` WHEN se validan los datos al arrancar THEN la validación falla con un mensaje que nombra el parámetro | Reglas 9 y 13, F4 | automático |
| CA-21 | GIVEN un camino confirmado WHEN se construye en el modo de validación THEN en cada tramo la terraformación termina antes que la superficie | Regla 6 | automático |
| CA-22 | GIVEN un camino confirmado sobre 5 plantas WHEN se construye THEN las 5 se retiran y dejan su producto | Regla 6 | automático |
| CA-23 | GIVEN un tramo en obra WHEN un colono lo recorre THEN su velocidad es la del terreno sin camino | Regla 6 | automático |
| CA-24 | GIVEN 6 travesías al día con `decaimiento_uso_dia` = 0,05 y `umbral_sendero` = 100 WHEN pasan los días THEN el día 34 no hay sendero (uso 99,0) y el día 35 sí (uso 100,07, ± 0,01) | Regla 7, F4 | automático |
| CA-25 | GIVEN 5 travesías al día con los mismos datos WHEN pasan 400 días THEN no hay sendero | F4 | automático |
| CA-26 | GIVEN un sitio con uso 100 y sendero WHEN pasan días sin travesías THEN el día 17 sigue el sendero y el día 18 se borra (uso 39,7) | Regla 7, F4 | automático |
| CA-27 | GIVEN un sitio con sendero cuyo uso alterna entre 99 y 101 durante 10 días WHEN se evalúa THEN el estado no cambia | Regla 7 (histéresis) | automático |
| CA-28 | GIVEN un sitio con agua visible WHEN lo cruzan colonos durante 10 días THEN su uso no crece | Regla 7, caso límite del vado | automático |
| CA-29 | GIVEN la función de Tobler normalizada WHEN se evalúa THEN f(0) = 1,000, f(−0,05) = 1,191 y f(−0,04) y f(−0,06) son menores (± 0,001) | F1 | automático |
| CA-30 | GIVEN un camino de tierra con una subida del 10 % WHEN se calcula la velocidad THEN da 1,06 m/s (± 0,01), y en bajada del 10 % da otro valor (coste distinto en cada sentido) | F1, regla 8 | automático |
| CA-31 | GIVEN una ladera de grava sin camino al 20 % WHEN se calcula la velocidad THEN da 0,54 m/s (± 0,01) | F1 | automático |
| CA-32 | GIVEN un sitio sin camino con 31° de pendiente WHEN se evalúa THEN es intransitable; con 29°, no | F1, regla 8 | automático |
| CA-33 | GIVEN agua de 0,04, 0,5 y 0,501 m WHEN se calcula f_agua THEN da 1, `factor_vado` y 0 | F1, regla 8 | automático |
| CA-34 | GIVEN un camino de tierra y el terreno de limo de al lado, con la misma lluvia de un día que hace que el camino supere `exceso_barro_mm` WHEN se evalúa el barro THEN el camino se embarra antes que el terreno, su velocidad se multiplica por `factor_barro`, y vuelve a seco tras `dias_secado_barro` días sin superarlo | F1, regla 8 | automático |
| CA-35 | GIVEN un camino en rasante fija que cruza el cauce del río WHEN se confirma THEN no se encarga relleno en el cauce: ese tramo es vado o pasarela | Regla 9, caso límite del cauce | automático |
| CA-36 | GIVEN un camino en rasante fija que cruza una rambla seca WHEN se confirma THEN no se encarga relleno en la rambla | Regla 9, caso límite del cauce | automático |
| CA-37 | GIVEN un vado WHEN el agua sube de 0,5 a 0,51 m THEN el tramo pasa a Cortado; WHEN baja a 0,46 m THEN sigue Cortado; WHEN baja a 0,44 m THEN vuelve a Construido | Regla 9, estados (histéresis) | automático |
| CA-38 | GIVEN una pasarela con el tablero a 1 m sobre el lecho WHEN el agua llega a 1 m THEN el tramo pasa a Cortado, y vuelve a Construido al bajar por debajo de 0,95 m | Regla 9, estados | automático |
| CA-39 | GIVEN un colono a mitad de un vado WHEN el vado pasa a Cortado THEN termina de cruzar, y ningún colono empieza a cruzarlo mientras siga Cortado | Caso límite del vado cortado | automático |
| CA-40 | GIVEN pasarelas de 15,0 y 15,01 m WHEN se dibujan THEN la primera es construible y la segunda no; y una altura fuera de `altura_pasarela_min_m`–`altura_pasarela_max_m` no es construible | Regla 9, caso límite de la pasarela | automático |
| CA-40b | GIVEN vados de 15,0 y 15,01 m (`longitud_vado_max_m` = 15) WHEN se dibujan THEN el primero es construible y el segundo no | Regla 9, caso límite del vado | automático |
| CA-40c | GIVEN una pasarela y un vado WHEN un camino nuevo termina sobre el tablero o dentro del vado THEN no es construible y no se crea el nodo | Regla 9, caso límite de la unión sobre un cruce | automático || CA-41 | GIVEN una pasarela sobre el cauce WHEN se simula un mes con la misma semilla THEN el caudal aguas abajo es idéntico con ella y sin ella | Regla 9, interacción con hidrología | automático |
| CA-42 | GIVEN 100 m de camino de tierra de 2 m de ancho sin terraformación y una pasarela de 10 m a 1 m de altura WHEN se calcula F5 THEN el trabajo es 150 h y la madera 2,0 m³ (± 0,01); a 3 m de altura, 170 h y 3,0 m³ | F5 | automático |
| CA-43 | GIVEN un camino de tierra con lluvia abundante (la capacidad de infiltración limita) WHEN se calcula la infiltración THEN es 0,5 veces la del mismo sitio sin camino | Regla 10, hidrología F2 | automático |
| CA-44 | GIVEN un sitio con sendero y lluvia abundante WHEN se calcula la infiltración THEN es 0,7 veces la del mismo sitio sin desgaste; con agua escasa (menos que la capacidad), ambas son iguales al agua disponible | Regla 10, hidrología F2 | automático |
| CA-45 | GIVEN un camino construido WHEN se mueve un nodo THEN solo cambian los dos tramos que tocan el nodo | Regla 11 | automático |
| CA-46 | GIVEN un camino construido WHEN se divide un tramo o se borra un segmento THEN el resto de tramos no cambia | Regla 11 | automático |
| CA-47 | GIVEN un camino de rasante fija construido sobre sitios con uso 80 WHEN se desmantela THEN la superficie desaparece, la terraformación hecha se queda y los sitios muestran sendero | Regla 7, regla 11, caso límite del desmantelado | automático |
| CA-48 | GIVEN un tramo en obra al 50 % WHEN se mueve un nodo y se confirma la edición THEN lo hecho se queda y solo lo pendiente se planifica de nuevo | Regla 11, caso límite de la edición en obra | automático |
| CA-48b | GIVEN un tramo en obra WHEN un camino nuevo se une a él con una T THEN se pide la confirmación de editar un tramo en obra; al aceptarla, lo pendiente de ese tramo se cancela | Regla 11 | automático |
| CA-49 | GIVEN un camino de rasante fija con su propia terraformación WHEN termina la obra THEN el camino no está Borrado en ninguna parte | Regla 12 | automático |
| CA-50 | GIVEN una obra de terraformación ajena con "respetar caminos" que toca un camino WHEN termina THEN el camino conserva posición y altura, el terreno al otro lado no cambia y los taludes quedan del lado de la obra | Regla 12 | automático |
| CA-51 | GIVEN una obra de terraformación ajena sin "respetar caminos" que pisa 4 m de un tramo de 50 m WHEN termina THEN esos 4 m pasan a Borrado, el tramo queda partido en dos con un nodo suelto a cada lado y se emite el aviso | Regla 12, caso límite del borrado | automático |
| CA-52 | GIVEN un tramo de rasante fija a menos de `margen_borde_rio_m` de la entrada del río que necesita terraformación WHEN se dibuja THEN no es construible | Regla 12 | automático |
| CA-53 | GIVEN la semilla 42 y la misma lista de comandos de camino WHEN SimCli se ejecuta dos veces 60 días THEN el hash de la red y del uso de todos los sitios es idéntico | Regla 14 | automático |
| CA-54 | GIVEN una partida con red, uso, barro y un tramo Cortado WHEN se guarda y se carga THEN la red, el uso, el barro y los estados son idénticos | Pendiente de arquitectura (guardado) | automático |
| CA-55 | GIVEN un sendero, un cruce en X y una curva WHEN el usuario revisa la captura THEN el sendero se ve como desgaste con piedras en los bordes, y no hay huecos, solapes ni saltos | Requisitos visuales y sonoros | captura |
| CA-56 | GIVEN un camino de tierra WHEN el usuario revisa la captura THEN tiene bordes irregulares y no parece una banda geométrica | Requisitos visuales y sonoros | captura |
| CA-57 | GIVEN un vado Cortado, una pasarela con pilares y un camino partido por una terraformación WHEN el usuario revisa la captura THEN cada estado se reconoce en el mundo sin abrir ningún panel | Requisitos visuales (estados críticos) | captura |
