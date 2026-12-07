---
titulo: Pruebas — Transporte de colonos
sistema: colonos/transporte
estado: aprobado
fecha: 2026-11-29
relacionados:
  - docs/10-sistemas/colonos/transporte/especificacion.md
  - docs/10-sistemas/logistica/caminos/pruebas.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/pruebas.md
---

# Pruebas — Transporte de colonos

Los nombres entre comillas invertidas son parámetros de `data/`, con los valores iniciales de la especificación salvo que el criterio diga otros.

**Cómo se prueban.**
- **Automático (fórmula):** F1 a F4 como funciones puras.
- **Automático (doble):** los criterios que necesitan caminos, atributos o emisores usan un doble de `logistica/caminos` (que da φ y transitabilidad por paso), de `colonos/atributos-y-habilidades` (que da V) y de los emisores de intenciones (necesidades, trabajo, ocio, transporte logístico). Hasta que esas especificaciones tengan implementación, el doble solo hace lo que dicen sus especificaciones.
- **Captura:** lo visible, con revisión del usuario.
- **Soak:** determinismo con semilla fija.
- **Tolerancias:** velocidades y tiempos, 1e-6 de su unidad; posiciones, 1e-6 m.
- **Datos de prueba:** celdas de 1 m, `paso_mundo_s` = 60 s, `velocidad_base_m_s` = 1,2, V_ref = 50, `k_vel` = 0,004, `freno_carga_max` = 0,30; φ lo fija el doble.
- **Un caso, una razón** (`.claude/rules/tests.md`): una fila con varios casos de la misma propiedad es un test parametrizado.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo |
|----|--------------------------------|--------------------------------------|------|
| CA-01 | GIVEN V = 50, ρ = 0, f_intencion = 1, φ = 1 WHEN se calcula la velocidad THEN v = 1,2 m/s | F1 | automático (fórmula) |
| CA-02 | GIVEN V = 1, 20, 50, 80 y 100 con φ = 1 WHEN se calcula f_vel THEN valen 0,804, 0,88, 1, 1,12 y 1,2 | F1, regla 4 | automático (fórmula) |
| CA-03 | GIVEN V = 50, φ = 1,25 y ρ = 1 WHEN se calcula la velocidad THEN v = 1,05 m/s; con ρ = 0,5, 1,275 m/s | F1, carga | automático (fórmula) |
| CA-04 | GIVEN un `k_vel` y unos V tales que f_vel saldría de [`f_vel_min`, `f_vel_max`] WHEN se calcula THEN el valor queda acotado a la cota | F1, cotas | automático (fórmula) |
| CA-05 | GIVEN φ = 0 en un paso WHEN se calcula la velocidad THEN v = 0 y el paso no se puede dar | F1, regla 3 | automático (fórmula) |
| CA-06 | GIVEN f_intencion = 0,6 y φ = 0,75 WHEN se calcula con V = 50 THEN v = 0,54 m/s | F1 | automático (fórmula) |
| CA-07 | GIVEN una ruta de 300 pasos de 1 m con φ = 1,25 y V = 50 WHEN se calcula el tiempo THEN T = 200 s; con ρ = 1, 285,714… s | F2 | automático (fórmula) |
| CA-08 | GIVEN el mismo trayecto de CA-07 WHEN se calcula el coste de camino THEN C = 200 s sea cual sea el colono (V = 20 o V = 80) | F4, regla 8 | automático (fórmula) |
| CA-09 | GIVEN un colono con V = 80 y otro con V = 20 en la misma ruta WHEN se calcula T THEN `T = C / (f_vel × f_carga × f_intencion)` en los dos | F4 | automático (fórmula) |
| CA-10 | GIVEN dos rutas posibles, un camino más largo y rápido y un atajo corto y lento, cuyos T difieren en más de un 25 % WHEN se pide la ruta THEN gana la de menor T, y es la misma para V = 20 y V = 80, con y sin carga | Regla 3 (R2) | automático (doble) |
| CA-11 | GIVEN un colono a 90 m de un destino, v = 1,5 m/s y paso de 60 s WHEN se avanza un paso THEN recorre 90 m y llega en ese paso | F3, regla 6 | automático (doble) |
| CA-12 | GIVEN un colono con `fraccion` = 0,5 en un paso de ruta de 1 m a 1,5 m/s WHEN se avanza un paso THEN gasta 0,333… s en terminarlo y el resto, 59,667 s, avanza 89,5 m | F3 | automático (doble) |
| CA-13 | GIVEN un viaje de 100 m a 1,5 m/s WHEN se avanza con `paso_mundo_s` = 60 y con `paso_mundo_s` = 30 THEN la posición tras 60 s de mundo es la misma (90 m) en los dos casos | Regla 5 | automático (doble) |
| CA-14 | GIVEN un viaje con distintos φ por tramo WHEN se avanza en pasos de 60 s THEN el tiempo sobrante dentro del paso se gasta con la velocidad del tramo siguiente, no con la del anterior | F3 | automático (doble) |
| CA-15 | GIVEN un colono ya en el sitio del destino WHEN llega la intención THEN llega en el acto, sin gastar tiempo ni pasos | Regla 2, caso límite | automático (doble) |
| CA-16 | GIVEN un colono con una intención de `ocio` WHEN llega otra de `necesidad` en el mismo paso THEN gana la de necesidad y la de ocio no se recuerda | Regla 2 | automático (doble) |
| CA-17 | GIVEN un colono con una intención de `necesidad` WHEN llega una de `ocio` THEN se descarta sin efecto | Regla 2 | automático (doble) |
| CA-18 | GIVEN un colono con una intención de `trabajo` y otra de `acarreo` en el mismo paso (caso defensivo: trabajo no emite «ir al puesto» a puestos de acarreo) WHEN se aplican THEN se tratan con la misma prioridad y gana la de menor identificador de emisor | Regla 2, C-B4 | automático (doble) |
| CA-19 | GIVEN dos intenciones del mismo motivo WHEN llegan en pasos distintos THEN la nueva sustituye a la anterior y el colono replanifica desde donde está | Regla 2 | automático (doble) |
| CA-20 | GIVEN una secuencia de tres destinos WHEN el colono llega al primero THEN se publica esa llegada y sigue al segundo sin parar, y al llegar al último termina la secuencia | Regla 6 | automático (doble) |
| CA-21 | GIVEN un destino sin ruta WHEN llega la intención THEN el colono no se mueve y se publica `destino_inalcanzable` con colono, destino y emisor | Regla 7 | automático (doble) |
| CA-22 | GIVEN un colono en camino WHEN el doble de caminos corta su ruta y no hay otra THEN se detiene donde está, se publica `destino_inalcanzable` y no se teletransporta | Regla 7 | automático (doble) |
| CA-23 | GIVEN un colono inalcanzable WHEN caminos publica un cambio de transitabilidad que abre una ruta THEN reanuda el viaje en ese paso; y sin cambio, lo reintenta en el reintento diario | Regla 7, estados | automático (doble) |
| CA-24 | GIVEN un colono en camino y un paso que sube de coste (barro) sin cambiar su transitabilidad WHEN se avanza THEN no se replanifica; con un cambio de transitabilidad, sí, desde su posición | Regla 3, Pregunta 6 | automático (doble) |
| CA-25 | GIVEN un colono cruzando una pasarela con factor de agua 1 al entrar WHEN la pasarela pasa a Cortado THEN termina de cruzar con ese factor; y otro colono no empieza a cruzar | Regla 9, caso límite | automático (doble) |
| CA-26 | GIVEN un destino en una celda intransitable con borde transitable WHEN se emite la intención THEN el colono llega a la celda transitable más próxima por coste y se publica la llegada; sin ruta al borde, `destino_inalcanzable` | Caso límite, Pregunta 7 | automático (doble) |
| CA-27 | GIVEN 100 colonos que atraviesan el mismo sitio en un día WHEN se cierra el día THEN se publican 100 travesías para ese sitio, sea cual sea el orden de procesamiento; un comando de colocación no suma | Regla 10 | automático (doble) |
| CA-28 | GIVEN un colono que cumple años a mitad de un viaje con declive de Velocidad WHEN se avanza el paso siguiente THEN usa el valor nuevo de V sin replanificar la ruta | Regla 4, caso límite | automático (doble) |
| CA-29 | GIVEN un colono dentro de un edificio WHEN sale hacia un destino THEN no gasta tiempo en salir y su posición inicial es el punto de entrada del edificio | Regla 1 | automático (doble) |
| CA-30 | GIVEN un comando de colocación (rescate, fundación, nacimiento) WHEN se aplica THEN la posición cambia sin gastar tiempo, la intención vigente se conserva y se replanifica desde el sitio nuevo | Regla 1 | automático (doble) |
| CA-31 | GIVEN un fallecido con intención vigente WHEN pasa un paso THEN no se mueve y su intención se descarta | Caso límite | automático (doble) |
| CA-32 | GIVEN `diferencia_perceptible_velocidad_frac` = 0,10 y `k_vel` = 0,001 WHEN se validan los datos THEN el arranque falla nombrando el parámetro; con 0,004 valida | Parámetros, validación | automático (datos) |
| CA-33 | GIVEN `f_vel_min` > 1 o `f_vel_max` < 1 WHEN se validan los datos THEN falla nombrando el parámetro | Parámetros, validación | automático (datos) |
| CA-34 | GIVEN una intención en un paso k WHEN se procesa THEN se aplica en la fase 1 del paso k + 1 y el colono empieza a andar en la fase 2 de ese paso | Regla 13 | automático (doble) |
| CA-35 | GIVEN la misma semilla y los mismos comandos WHEN se simulan 30 días con 200 colonos con motivos mezclados THEN las posiciones y llegadas son idénticas en dos ejecuciones | Regla 13, determinismo | soak |
| CA-36 | GIVEN dos colonos con Velocidad 20 y 80 en un mismo camino de tierra llano WHEN se captura a la distancia normal de cámara THEN la diferencia de ritmo es perceptible, a juicio del usuario | Regla 11, requisito 7 de atributos | captura (revisión del usuario) |
| CA-37 | GIVEN un colono con carga y otro sin ella WHEN se capturan andando THEN el cargado se ve más lento y con la carga a cuestas | Regla 11 | captura |
| CA-38 | GIVEN un colono seleccionado en camino WHEN se mira el mundo y su ficha THEN no hay ninguna línea ni marca de la ruta futura; la ficha muestra motivo, destino y velocidad con su desglose | Regla 11, requisitos de interfaz | captura |
| CA-39 | GIVEN el día de 600 s a 1x WHEN se graba un trayecto típico (300 m) THEN la velocidad visual es ≈ 216 m/s (1,4 s reales; 21,6 m/s a 0,1x); con el modo adaptativo (N = 4) el colono se ve a ≈ 6 m/s mientras anda, y la simulación da el mismo resultado con y sin él | Pregunta 3 (decidida) | captura (informe para el usuario) |
| CA-40 | GIVEN una ruta de un paso diagonal con celdas de 1 m WHEN se calcula T THEN Lᵢ = √2 m entre la velocidad del paso | F2 | automático (fórmula) |
| CA-41 | GIVEN una secuencia de dos destinos y un cambio de transitabilidad entre ellos WHEN el colono llega al primero THEN la ruta al segundo se calcula como viaje nuevo | Regla 3 | automático (doble) |
| CA-42 | GIVEN un colono llegado a su destino WHEN pasan pasos sin intención nueva THEN no se mueve y no publica más llegadas | Regla 6 | automático (doble) |
| CA-43 | GIVEN `routes_max_per_step` = 2 y 5 colonos con intención nueva en el mismo paso WHEN se procesa THEN se calculan 2 rutas (menores identificadores), los 3 restantes esperan y se calculan en los pasos siguientes (primero los que ya esperaban); ninguna intención se pierde | Regla 15, C-B3 | automático (doble) |
| CA-44 | GIVEN la misma cola de rutas con el mismo estado WHEN se ejecuta dos veces en orden de procesamiento distinto THEN el orden de cálculo y las llegadas son idénticos | Regla 15, regla 13 | automático (doble) |
| CA-45 | GIVEN `routes_max_per_step` = 0 WHEN se validan los datos THEN el arranque falla nombrando el parámetro | Parámetros, validación | automático (datos) |
| CA-46 | GIVEN un colono con carga de riego (`f_intencion` = freno del cántaro) WHEN se calcula la velocidad THEN se aplica como `f_intencion` solo mientras va cargado; sin carga vale 1 | Regla 4, C-B2 | automático (fórmula) |
| CA-47 | GIVEN los datos del panel del colono WHEN se validan los datos THEN cada `cadencia_<dato>` es `diaria` o `paso`, y los textos del panel salen como claves de traducción, no como cadenas fijas | Requisitos de interfaz, propuesta 11 | automático (datos) |
| CA-48 | GIVEN un paso de la fase 2 WHEN corren los procesos de colonos THEN el orden es trabajo → necesidades → colonos/transporte (no necesidades → transporte → trabajo), y trabajo lee la posición del paso anterior | Regla 13, C7 | automático (doble) |
| CA-49 | GIVEN 1.000 colonos vivos (500 con margen ×2) con intención y rutas largas WHEN se ejecuta un paso de 60 s THEN no se pierde ninguna intención (el que no se calcula en este paso se calcula en el siguiente) y el coste por paso cabe en el presupuesto medido en SP-2 | Escala, caso límite de intenciones, C4 | automático (rendimiento, SP-2) |
| CA-50 | GIVEN un colono que llega a su destino en el paso k con 20 s de movimiento sobrantes WHEN empieza a moverse en k + 1 THEN gasta ese crédito en el tramo siguiente (τ = paso_mundo_s + crédito, sin pasar de un paso de tope); GIVEN que en k + 1 no empieza a moverse THEN el crédito se pierde; GIVEN que el comando se rechaza THEN el crédito se conserva; y el crédito entra en el hash y en el guardado | F3 (crédito de tiempo); ADR-0002 D10 (P4) | automático |
| CA-51 | GIVEN un colono con una cadena de tramos más cortos que un paso (10, 20, 50 y 100 m a 1,3 m/s, paso de 60 s) WHEN emite en k los traspasos siguientes con su instante dentro de k + 1 THEN la fase 1 los aplica en orden de instante, la pérdida de tiempo de movimiento es 0 % frente al ideal, y si uno se rechaza los posteriores se descartan y el colono replanifica | F3 (viaje encadenado); ADR-0002 D10 (P13 b); ADR-0003 D4 | automático (doble; medida con SimCli) |
| CA-52 | GIVEN mapas generados con semilla fija y pares de origen y destino de 100 m a 5 km WHEN se compara el T de la ruta devuelta con el de menor tiempo THEN ninguno lo supera en más de un 25 %, y los dos dicen igual si hay ruta o no | Regla 3, F4 (R2); ADR-0014 criterio 5 | automático |
| CA-53 | GIVEN `routes_max_per_step` = 2 y 3 colonos con intención nueva, dos de ellos con rutas muy largas WHEN se procesa el paso THEN se calculan enteras las 2 primeras de la cola, sea cual sea su longitud, y la tercera espera: no hay tope por trabajo ni búsquedas a medias; un tramo de paseo servido por el campo local de la casa no entra en la cola | Regla 15 (R1) | automático (doble) |
