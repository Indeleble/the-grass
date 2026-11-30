---
titulo: Ciclo de luz
sistema: interfaz/ciclo-de-luz
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/revisiones.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/revisiones.md
---

# Ciclo de luz

## Resumen
La luz del valle a lo largo del día: una curva de luz y tono por horas y estaciones, el sol que se ve (que sigue a la hora con un tope de giro, espera en poniente y en levante y nunca está bajo el horizonte siguiendo a la hora), una luz directa que se apaga al acercarse el sol al horizonte, un filtro contra el parpadeo a velocidad alta y la opción de luz fija con su tránsito. Es solo presentación: lee la hora de `partida/tiempo`, y la noche nunca oculta los colonos, el agua ni lo crítico.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `partida/tiempo (débil: partida/opciones-y-mods, interfaz/camara-y-controles, mundo/clima)` · Pilares: `Principio transversal. El estado del mundo se ve en el mundo; Pilar 5. Una comunidad de generaciones`

## Origen en la descripción
- §5 Mundo y escala, Tiempo (D18): «un día de juego dura 4 minutos reales a velocidad 1, con la noche acelerada […] tres velocidades (1x, 5x y 50x)» (el usuario fijó el 2026-11-30 el día en 600 s y cinco velocidades, `partida/tiempo`; la descripción la edita el usuario). La descripción no habla de la luz; este subsistema sale de cumplir ese ritmo a la vista.
- §2, Transversal (pilares): el estado del mundo se ve en el mundo, y ningún estado crítico existe solo en un panel.
- Séptima revisión de `partida/tiempo` (2026-11-25): el usuario sacó de tiempo el bloque del sol y la luz, con sus decisiones de la cuarta a la sexta revisión.

## Contrato con `partida/tiempo`
Tiempo garantiza, y esta especificación respeta:
- tiempo da la hora y la estación como fases continuas, y el estado (Detenido, Corriendo, En pausa, En pausa automática);
- la luz es función solo de la hora de mundo (y del tono de la estación), nunca de la velocidad;
- la noche nunca baja de `luz_minima_noche`, el mismo valor a todas las velocidades;
- la luz no destella más de 3 veces por segundo a ninguna velocidad;
- existe la opción de luz fija (`partida/opciones-y-mods`);
- en pausa la luz queda congelada;
- a las 6:00 (el `hora_inicio_h` más temprano) el mundo ya se ve (caso 14 de tiempo).

## Visión general
El ciclo de luz es la luz del valle a lo largo del día: amanecer, día, anochecer y noche, con el sol que se ve y sus sombras. Es solo presentación: lee de `partida/tiempo` la hora, la estación y el estado efectivo, y nunca cambia la simulación.

El jugador no lo maneja. Lo único que puede hacer es activar la luz fija en las opciones.

Tiene que servir a los dos ritmos de tiempo:
- a 1x, un amanecer y un anochecer que se ven, y sombras que se mueven con la hora;
- a las velocidades altas, días de pocos segundos sin parpadeo y sin sombras que barren la pantalla.

La noche nunca oculta nada: los colonos, el agua y los estados críticos se leen a cualquier hora (principio transversal). Sin este subsistema, el día del colono no se leería en el mundo y la hora solo existiría en el reloj.

## Fantasía del jugador
El jugador nota el ciclo de luz sin manejarlo, salvo la opción de luz fija (elección del usuario, 2026-11-26).

**El día se ve pasar.** A 1x, el amanecer alarga las sombras de las casas y los colonos echan a andar hacia el campo. A mediodía, la luz es plena y las sombras, cortas. Al anochecer, la luz se dora, las sombras se estiran hacia levante y los colonos vuelven. Es el momento de mirar de `partida/tiempo`.

**La luz es el reloj.** El jugador sabe qué hora es por el color de la luz y por las sombras, sin mirar el reloj. A 50x, los días son un pulso suave, no un estroboscopio, y lo que se ve avanzar son las estaciones.

Y la noche no esconde nada: es más oscura y tranquila, pero los colonos, el agua y lo crítico se siguen leyendo.

Pilares: el principio transversal (el estado del mundo se ve en el mundo, absoluto para lo crítico) y el 5 (el día del colono se lee). Referencia: el ciclo de día de Banished, que marca el ritmo sin interrumpir.

## Diseño detallado
### Reglas
**Definiciones.**
- **Hora de la vista:** la hora de mundo como fase continua que da tiempo, interpolada entre pasos cuando hay menos de un paso por fotograma (a 1x de día, de unos 1,3 a 2,2 pasos por segundo según la franja, con el día de 600 s y un paso de 60 s; con el de 240 s eran 3,3 a 5,5), para que la luz y las sombras no avancen a saltos.
- **Trayectoria:** el círculo que recorre el sol en 24 h de mundo, a 15° por hora. Una dirección es un ángulo θ sobre ella.
  - θ = 0 es el **punto de salida**, a la hora `salida_sol` (06:45 con los datos propuestos).
  - θ_puesta = 15 × (`puesta_sol` − `salida_sol`) es el **punto de puesta** (191,25° con 19:30).
  - La hora de una dirección es h(θ) = (`salida_sol` + θ / 15) mod 24.
  - **Día** es θ en [0, θ_puesta); **noche**, el resto. Avanzar es siempre en el sentido de la trayectoria, nunca hacia atrás ni por el camino más corto (decisión del usuario, 2026-11-24, cuarta revisión de tiempo).
- **Sol de la hora:** la dirección θ(hora de la vista). **Sol que se ve:** la dirección que ilumina la escena y proyecta las sombras (decisión del usuario, 2026-11-24).
- **Luz:** la intensidad relativa del conjunto de las fuentes de luz de la escena (luz directa más luz ambiente), como fracción de la de mediodía (1). No es la luminancia de una superficie: una luz direccional sobre lo llano da su intensidad × sen(elevación), y cómo se ve cada superficie lo decide la captura (pregunta 10, decisión del usuario, 2026-11-26). El **objetivo de luz** es lo que pide la regla 4; la **luz que se ve** es el objetivo después del filtro (regla 5). La luz que se ve se reparte entre la **luz directa** del sol que se ve y la **luz ambiente** (cielo, ambiente y niebla) según la regla 13.
- **Coinciden** (el sol que se ve y el de la hora): en el fotograma en que el de la hora alcanza o pasa al que se ve, o el que se ve llega al de la hora, medido sobre la trayectoria en el sentido de avance.

1. **Curva de luz.** Es un dato de presentación: da la luz, el tono y el color del cielo de cada hora, por puntos en hh:mm.
   - Entre dos puntos consecutivos, el valor se interpola de forma lineal, y la curva es cíclica (24:00 es 00:00). El tono y el color del cielo se interpolan de forma lineal en espacio de color lineal.
   - Sus rampas del amanecer y del anochecer caen en franjas de peso 1 de tiempo (06:00–07:30 y 17:00–22:00), para que se vean a 1x. Se valida con las franjas de la partida (Parámetros).
   - La curva da un valor de 0 (noche) a 1 (luz plena), y la luz es `luz_minima_noche + (1 − luz_minima_noche) × valor` (decisión del usuario, 2026-11-26). Así nunca baja de `luz_minima_noche` ni pasa de 1, y subir el suelo no obliga a cambiar la curva.
   - La salida y la puesta del sol (`salida_sol`, `puesta_sol`) son datos de la curva, **estrictamente dentro** de sus rampas, con rangos fijos: 06:00–07:30 la salida y 17:00–22:00 la puesta, sin que ninguna llegue a los extremos (decisión del usuario, 2026-11-26, tras la tercera revisión). Así, el crepúsculo (el valor de la curva en la salida o en la puesta) nunca vale 1, y en los tránsitos nunca hay luz de día con el sol bajo el suelo. `hora_luz_fija` cae dentro del arco de día (entre la salida y la puesta) y donde la curva vale 1, para que la luz fija tenga luz directa.
2. **Tono** (decisión del usuario, 2026-11-26; revisión de diseño del 2026-11-26).
   - **Tono de estación:** uno por estación en `data/`. Se interpola con la fase continua de la estación que da tiempo, sin saltos. Con el valor neutro, no hay tono. La salida y la puesta no cambian con la estación (regla 2 de tiempo).
   - **Tono por hora:** el de la curva (regla 1). Su hora es la misma que la de la luz según el estado (regla 4) y pasa por el mismo filtro (regla 5). Lo mismo vale para el color del cielo de la curva, que sigue a la luz que se ve (regla 13; tercera revisión de diseño, 2026-11-26).
   - **El color del cielo de la curva también está normalizado a luminancia 1** (decisión del usuario, 2026-11-26, tras la tercera revisión): lo oscuro lo pone la luz L, no el color, para que el brillo de la pantalla no cambie sin que lo cuente F4. Se valida como los tonos.
   - Los dos tonos están normalizados para que no cambien la luminancia (luminancia relativa de Rec. 709 en espacio lineal igual a 1, con una tolerancia de ± 0,1 %; pregunta 15, decisión del usuario, 2026-11-26). Un tono que no lo cumple se rechaza al validar. Los dos se combinan multiplicando componente a componente, y el resultado se renormaliza a luminancia 1, porque el producto de dos tonos de luminancia 1 no la conserva (segunda revisión de diseño, 2026-11-26). Por eso no cuentan para los destellos (regla 11). Su saturación roja la revisa la captura de fotosensibilidad (requisitos visuales).
   - El tono es el color de la luz directa, la luz ambiente y el cielo, no un filtro sobre la pantalla: no tiñe lo que se dibuja sin sombreado (regla 10).
3. **La luz no depende de la velocidad.** Depende solo de la hora (o, en tránsito, de la dirección del sol que se ve) y de la estación, así que cambiar de velocidad no la hace saltar (caso 19 de tiempo). Esto vale para el objetivo de luz; la luz que se ve pasa por el filtro, cuyo retraso en horas de mundo sí crece con la velocidad (F3). El día cubierto de `mundo/clima` no cambia la luz, solo cómo se reparte (regla 14).
4. **Objetivo de luz según el estado** (Estados y transiciones):
   - en Siguiendo, la curva en la hora de la vista;
   - en Tránsito a la fija y en Tránsito de vuelta, la curva en h(θ del sol que se ve);
   - en Fija, la curva en `hora_luz_fija`.
5. **Filtro** (pregunta 6, decisión del usuario, 2026-11-26). La luz que se ve es siempre el objetivo pasado por un filtro de primer orden, con constante de tiempo `filtro_luz_s` reales (F3). Eso incluye los cambios de estado, que por eso no hacen saltar la luz. Evita que la noche corta de las velocidades altas parpadee; el retraso que introduce es una consecuencia aceptada (F3).
6. **El sol que se ve en Siguiendo.**
   1. Avanza hacia el sol de la hora, como mucho `velocidad_angular_sol_max_grados_s` por segundo real sobre la trayectoria (F2), y nunca lo pasa. Así las sombras no barren la pantalla y ningún cambio de velocidad las hace saltar.
   2. El que se ve nunca pasa del punto de puesta. Si llega con el sol de la hora de día, espera allí, en el horizonte y sin luz directa ni sombras (regla 13), hasta que el de la hora se pone (decisión del usuario, 2026-11-24, quinta revisión de tiempo).
   3. Con el sol de la hora de noche, si el que se ve está en el horizonte o por debajo, pasa en ese mismo fotograma al punto de salida, hacia delante y sin tope. Espera allí, sin avanzar, hasta que sale el de la hora (pregunta 2, decisión del usuario, 2026-11-26). Es la única excepción al tope y a «nunca lo pasa» (6.1), y no se ve: con el sol en el horizonte la luz directa y las sombras son nulas (regla 13), así que el salto no cambia nada en la escena. Orden dentro del fotograma: (a) si se cumple la condición, salta o sigue esperando en el punto de salida, y no avanza; (b) si no, avanza (6.1 y 6.2); (c) tras avanzar, se vuelve a comprobar la condición y, si se cumple, salta. Así salta en el mismo fotograma en que llega a la puesta o en que se pone el de la hora, y la espera en levante no sube por el arco de día aunque θ = 0 sea de día (segunda revisión de diseño, 2026-11-26).
   4. Por tanto, en Siguiendo el sol que se ve nunca está bajo el horizonte. La intensidad y el tono siguen la hora aunque las sombras vayan por detrás. En las esperas de poniente y de levante, la luz que pide la curva la da la luz ambiente (regla 13).
7. **Luz fija** (decisión del usuario, 2026-11-24, sexta revisión de tiempo; preguntas 3 y 6, 2026-11-26).
   - **Activarla** lleva a Tránsito a la fija: el sol que se ve avanza hacia θ(`hora_luz_fija`), con el tope, sin esperas ni saltos y pasando por la noche si hace falta. Al llegar pasa a Fija: el sol y la luz quedan quietos aunque la hora avance. Con el tope propuesto, el tránsito dura como mucho 36 s (360° a 10°/s) y es un único ciclo lento, sin destellos.
   - **Desactivarla** lleva a Tránsito de vuelta: igual, pero hacia el sol de la hora, que se mueve. Termina cuando coinciden (Definiciones) o cuando el de la hora está de noche y el que se ve, en el horizonte o por debajo (incluido el punto de salida, θ = 0; segunda revisión de diseño, 2026-11-26). Entonces pasa a Siguiendo, y la regla 6.3 lo lleva al punto de salida en ese mismo fotograma. Con los datos propuestos (día de 600 s), a 1x dura como mucho unos 38 s (360° a unos 9,4°/s netos; con el día de 240 s eran 42 s y 8,6°/s). Si se desactiva con la hora de noche y el sol que se ve sobre el horizonte, el tránsito recorre el arco de día con su luz aunque la hora sea de madrugada: es el coste aceptado de que el sol avance solo hacia delante (pregunta 11, decisión del usuario, 2026-11-26; caso 19).
   - En los dos tránsitos, la luz es la de la dirección del sol que se ve. Si pasa por la noche, se ve de noche: con el sol que se ve bajo el horizonte no hay luz directa (regla 13), y el objetivo nunca pasa del valor de la curva en la salida o en la puesta (el crepúsculo). Nunca hay luz de día con el sol bajo el suelo (revisión de diseño del 2026-11-26, decisión del usuario).
   - Al terminar el Tránsito de vuelta con la hora de noche y el que se ve en el horizonte o por debajo, el objetivo pasa de la curva en h(θ visto) a la curva en la hora de la vista. Puede dar un escalón de hasta (1 − `luz_minima_noche`) × el mayor valor de la curva en la salida o la puesta (0,45 con la propuesta). El filtro lo suaviza y cuenta en los destellos (F4).
   - **Enfriamiento:** tras un cambio de la opción, otro cambio no se acepta hasta pasados `enfriamiento_luz_fija_s` reales; un cambio en el instante exacto en que termina sí se acepta. Así, pulsar la opción una y otra vez no puede hacer destellar la luz.
8. **Pausa y estados sin pasos.** El sol que se ve y el filtro solo avanzan mientras el estado efectivo de tiempo es Corriendo. En En pausa, En pausa automática y Detenido quedan congelados (contrato con tiempo). La opción de luz fija se puede cambiar en pausa: el estado cambia y el tránsito empieza al reanudar. El enfriamiento cuenta en tiempo real, también en pausa.
9. **Inicio y carga.** Al empezar o cargar una partida, el sol que se ve empieza en el de la hora (si es de noche, en el punto de salida) y el filtro empieza en el objetivo, sin transitorio; también los del tono por hora y del color del cielo (regla 2). Con la luz fija activa, se empieza directamente en Fija, con el sol en θ(`hora_luz_fija`), también en Detenido (decisiones del usuario, 2026-11-26).
   - Si al cargar, el calendario guardado de la partida (su `duracion_dia_real_s` y sus franjas) y el tope actual no pasan la validación de F2, o las rampas de la curva no caen en franjas de peso 1 de ese calendario guardado (regla 1), la partida se carga igual (decisión del usuario, 2026-11-26, tras la tercera revisión: cargar y avisar, como en D5), y un mensaje al cargar lo dice. El mensaje lo muestra `partida/opciones-y-mods`: una frase llana para el jugador (por ejemplo, «Con los datos de luz actuales, el sol puede ir algo por detrás de la hora en esta partida»; la causa puede ser un mod o una versión nueva del juego) y, en el detalle, el tope, la franja y `duracion_dia_real_s` (pregunta 15, decisión del usuario, 2026-11-26). En esa partida, a 1x, el sol que se ve puede ir por detrás del de la hora (decisión del usuario, revisión de diseño del 2026-11-26). Una partida nueva con esos datos no se crea (caso 15).
10. **Legibilidad de noche, por capas** (pregunta 1, decisión del usuario, 2026-11-26; alcance ampliado en la revisión de diseño del 2026-11-26). Los colonos, el agua y los estados críticos se distinguen de noche y con la luz fija (principio transversal: ningún estado crítico se oculta).
    - **Todo lo de interfaz que se dibuja en el mundo** se dibuja sin sombreado: su aspecto no depende de la luz, el tono, la niebla ni la hora. Es un requisito de aspecto; cómo se consigue (pasada aparte, exclusión del procesado u otra) lo decide el ADR de render (pregunta 13, decisión del usuario, 2026-11-26). Eso incluye las marcas de estado y de aviso de todos los sistemas (`interfaz/avisos`; la señal de Cortado de `logistica/caminos`; la marca de tramo bajo agua de `mundo/terraformacion`; las marcas de obra y de plano de `interfaz/herramientas-de-trazado`), la selección y el resalte, el pulso de llegada de la cámara (`interfaz/camara-y-controles`) y las etiquetas del mundo, que llevan contorno o fondo propio para leerse igual sobre una escena clara y sobre una oscura.
    - **Capas de información** (`interfaz/capas-de-informacion`, caso límite 13; propagado 2026-11-30): el relleno de la vista activa, su leyenda y el cuadro del cursor se dibujan con luminosidad propia, sin el sombreado de la luz del día, el tono, la niebla ni la hora: una capa se lee igual a las 6:00 que a las 12:00.
    - **Las marcas de estados críticos se ven siempre encima:** el agua, el terreno, la vegetación y los edificios no las tapan (como en `interfaz/avisos`). Las demás marcas sí quedan tapadas por el terreno, la vegetación y los edificios (decisión del usuario, revisión de diseño del 2026-11-26).
    - **El agua nunca tapa ninguna marca,** crítica o no: una marca bajo la lámina (por ejemplo, la de tramo bajo agua de `mundo/terraformacion`) se lee sobre el agua (pregunta 12, decisión del usuario, 2026-11-26).
    - **La lluvia y las nubes de clima tampoco tapan ninguna marca** (decisión del usuario, 2026-11-26, tras la tercera revisión). Las marcas críticas van encima de las demás, y **la parte de una marca crítica que el terreno, la vegetación o los edificios taparían se dibuja con trazo distinto** (por ejemplo, discontinuo), en todos los sistemas (como en `interfaz/avisos`, marca detrás de una loma), para que se lea que sigue ahí aunque vaya siempre encima. Cómo se dibuja ese trazo lo fija el art-director con captura.
    - **Los estados críticos que son el propio mundo** (el agua turbia de Inundado, `agua/hidrologia`) se distinguen de noche frente a su estado normal; se comprueba con captura (CA-42).
    - Los colonos y el agua se leen gracias a `luz_minima_noche`, que es el suelo de legibilidad y lo fija el art-director con captura sobre el greybox. El agua se distingue del terreno de noche; que refleje el cielo es aspecto, no la garantía.
    - A las 6:00 el mundo se ve porque la noche se ve (pregunta 5, decisión del usuario, 2026-11-26; caso 14 de tiempo).
11. **Fotosensibilidad** (pregunta 7, decisión del usuario, 2026-11-26). En ninguna ventana de 1 s real hay más de 3 destellos de la luz que se ve, a ninguna velocidad ni en ningún estado. Un destello son dos cambios opuestos consecutivos (una subida y una bajada, entre extremos), de al menos 0,1 cada uno; dos destellos no comparten ningún cambio (F4). Se adapta del criterio de WCAG 2.3.1, que se define sobre la pantalla: el criterio automático cuenta sobre la luz que se ve, y la captura de fotosensibilidad, sobre la pantalla, es la que decide (requisitos visuales).
12. **Lo que el jugador no puede hacer:** mover la luz ni el sol a mano, ni elegir `hora_luz_fija` en las opciones. La hora se sigue leyendo en el reloj de tiempo. `hora_luz_fija` es un dato que los mods pueden cambiar.
13. **Reparto de la luz** (revisión de diseño del 2026-11-26, decisión del usuario). La luz que se ve L, ya filtrada, se reparte así:
    - **luz directa** = L × `fraccion_luz_directa` × d(e), donde e es la elevación del sol que se ve y d(e) es el factor de luz directa (F1): 0 con el sol en el horizonte o por debajo, sube de forma lineal hasta 1 en `elevacion_luz_directa_min_grados`, y vale 1 por encima; con el día cubierto, 0 (regla 14);
    - **luz ambiente** (cielo, ambiente y niebla) = L − luz directa. De noche, en las esperas de poniente y de levante y con el día cubierto, toda la luz es ambiente.
    - Las sombras las proyecta la luz directa, con su misma intensidad y su misma dirección: con el sol en el horizonte no hay sombras. La dirección de la luz directa, y por tanto la de sus sombras, usa una elevación de al menos `elevacion_sombra_min_grados`, para que no haya sombras paralelas al suelo; con el sol en el horizonte o por debajo, d(e) = 0 y eso no cambia nada visible. El signo de la elevación que usan las reglas no cambia.
    - El cielo, la niebla y la luz ambiente siguen a la luz que se ve y a su tono, con el color de cielo de la curva. Así el cielo de noche es oscuro y el agua lo refleja.
    - Lo que depende de la dirección del sol que se ve (el disco del sol, su halo o su dispersión en la niebla, su brillo en el agua) sigue a la luz directa: con d(e) = 0 o con el día cubierto no se ve. Así el sol que espera en levante de noche no se dibuja, y el salto de la regla 6.3 no se ve (tercera revisión de diseño, 2026-11-26).
    - Todo sale de la luz ya filtrada, así que lo que cuenta F4 es lo que reciben todas las fuentes juntas.
    - **Relieve y cauces sin luz directa** (pregunta 20, resuelta; decisión del usuario, 2026-11-26, tras la tercera revisión). Sin luz directa (día cubierto, esperas de poniente, noche) el relieve y los cauces tienen que leerse igual con la luz ambiente. Es un requisito de aspecto, comprobado con captura (CA-81 y una pasada de día cubierto en CA-42). Se acepta que en la meseta de un día cubierto la hora se lea en el reloj y no en la luz.
14. **Día cubierto** (`mundo/clima`; pregunta 9, decisión del usuario, 2026-11-26). Clima dice si el día de juego está cubierto (los días de tormenta).
    - Con el día cubierto, la luz directa pasa a luz ambiente: luz directa = 0 y luz ambiente = L. No hay sombras del sol. La luz total L no baja: sigue siendo la de la regla 4 pasada por el filtro, así que se respetan `luz_minima_noche`, el filtro (regla 5) y el límite de destellos (regla 11).
    - Vale en todos los estados, también con la luz fija: con la luz fija, un día cubierto se ve cubierto.
    - El sol que se ve sigue su camino (reglas 6 y 7) aunque no dé luz directa; solo cambia el reparto.
    - Sin relámpagos visuales: la tormenta solo suena (trueno; `mundo/clima`).
    - Las nubes y la lluvia las dibuja la presentación de clima; el cielo de la curva sigue a la luz y al tono (regla 13).
    - **Cambio del reparto** (pregunta 16, resuelta; decisión del usuario, 2026-11-26, tras la tercera revisión). Al empezar o acabar un día cubierto con el sol que se ve sobre el horizonte (con la luz fija, o a 50x con el sol por detrás de la hora), la fracción de luz directa pasa por el filtro de la regla 5, sin escalón: la luz directa baja o sube de forma suave, y la luz total no cambia en ningún caso.
    - **Lluvia y nubes frente a las marcas** (decisión del usuario, 2026-11-26, tras la tercera revisión; la misma propagación en `mundo/clima` y en `interfaz/avisos`). La lluvia y las nubes de clima no tapan ninguna marca. Las marcas críticas van encima de las demás y la parte tapada de una marca crítica se dibuja con trazo distinto, en todos los sistemas (regla 10).
    - **Relieve sin luz directa** (pregunta 20, resuelta): con el día cubierto el relieve y los cauces se leen sin luz directa (requisito de la regla 13).

### Estados y transiciones
Estos son los estados de lo que sigue el sol que se ve. La pausa los congela todos (regla 8).

| Estado | Objetivo del sol | Objetivo de luz | Activar luz fija | Desactivar luz fija | Llegar o coincidir |
|---|---|---|---|---|---|
| Siguiendo | Sol de la hora, con esperas y salto (regla 6) | Curva en la hora | → Tránsito a la fija | — | — |
| Tránsito a la fija | θ(`hora_luz_fija`) | Curva en h(θ visto) | — | → Tránsito de vuelta | Llega → Fija |
| Fija | Quieto | Curva en `hora_luz_fija` | — | → Tránsito de vuelta | — |
| Tránsito de vuelta | Sol de la hora | Curva en h(θ visto) | → Tránsito a la fija | — | Coinciden, o la hora de noche con el visto en el horizonte o por debajo → Siguiendo |

- Siguiendo tiene cuatro situaciones visibles, que no son estados: con la hora, por detrás (tope), esperando en poniente y esperando en levante.
- Activar la opción con el sol que se ve ya en θ(`hora_luz_fija`) (± 1e-6°) pasa directamente a Fija, en ese mismo fotograma.
- Pasar de un tránsito al otro no cambia el objetivo de luz: los dos usan la curva en h(θ visto). Solo cambia hacia dónde avanza el sol.
- Al pasar de Tránsito de vuelta a Siguiendo con la hora de noche, el salto de la regla 6.3 se hace en ese mismo fotograma.
- Orden dentro del fotograma (segunda revisión de diseño, 2026-11-26): (1) se aplica el cambio aceptado de la opción; (2) se comprueba llegar, coincidir, terminar o saltar; (3) si el estado no lo impide (Fija, esperas de la regla 6.3), avanza el sol que se ve; (4) se vuelve a comprobar llegar, coincidir, terminar o saltar. Fuera de Corriendo solo se aplica (1): el estado cambia, pero no se comprueba nada ni se mueve el sol hasta reanudar (regla 8; tercera revisión de diseño, 2026-11-26). Así, un Tránsito de vuelta que empieza con el sol esperando en levante y la hora de noche termina antes de subir por el arco de día, y activar la opción en el fotograma en que terminaría el Tránsito de vuelta pasa a Tránsito a la fija sin salto ni escalón.
- Un cambio de la opción dentro del enfriamiento no se acepta y no cambia el estado (regla 7).
- Al empezar o cargar: Siguiendo, o Fija si la opción está activa, también en Detenido (regla 9).

### Interacción con otros sistemas
Todo avanza por fotograma, en tiempo real; nada va por paso de simulación. El ciclo de luz no tiene estado de simulación ni nada que guardar: la opción vive en las opciones.

| Sistema | Entra al ciclo de luz | Sale del ciclo de luz | Dueño |
|---|---|---|---|
| partida/tiempo | Hora y estación como fases continuas; estado efectivo | — | Tiempo (el dato); ciclo de luz (curva, sol, filtro y luz fija) |
| partida/opciones-y-mods | Opción de luz fija | Si la casilla está en enfriamiento y cuánto le queda; el mensaje al cargar (regla 9) | Opciones (la casilla, con el menú que pausa y el mensaje: decididos en su regla 9); ciclo de luz (el enfriamiento y la condición del mensaje) |
| mundo/clima | Si el día de juego está cubierto | — | Clima (el dato); ciclo de luz (el reparto, regla 14) |
| interfaz/avisos, interfaz/herramientas-de-trazado, interfaz/camara-y-controles, logistica/caminos, mundo/terraformacion | — | Garantía: el aspecto de sus marcas no depende de la luz, el tono, la niebla ni la hora; las de estados críticos, siempre encima; el agua, la lluvia y las nubes de clima no tapan ninguna, y la parte tapada de una marca crítica se dibuja con trazo distinto (regla 10) | Ellos (sus marcas) |
| Vista del agua (agua/hidrologia) | — | La luz ambiente y el cielo que refleja el agua; requisito de que el agua turbia de Inundado se distinga de noche (regla 10) | Hidrología (cómo se ve el agua) |
| Presentación (escena) | — | Luz directa y su dirección, luz ambiente, color del cielo y tono (regla 13) | Ciclo de luz |

## Fórmulas

### F1. Trayectoria del sol

La fórmula de la trayectoria se define como:

`θ(h) = 15 × (h − salida_sol) mod 360` · `h(θ) = (salida_sol + θ / 15) mod 24` · `θ_puesta = 15 × (puesta_sol − salida_sol)`

y, para el aspecto de las sombras, la dirección en azimut y elevación:
- `azimut(θ) = (azimut_salida_grados + θ) mod 360`, en sentido horario desde el norte de la brújula (`interfaz/camara-y-controles`): levante, sur, poniente;
- de día (θ en [0, θ_puesta)): `elevación(θ) = elevacion_sol_max_grados × sen(180° × θ / θ_puesta)`;
- de noche: `elevación(θ) = −elevacion_sol_max_grados × sen(180° × (θ − θ_puesta) / (360° − θ_puesta))`;
- factor de luz directa (regla 13): `d(e) = clamp(e / elevacion_luz_directa_min_grados, 0, 1)`;
- elevación de la dirección de la luz directa y de sus sombras: `max(e, elevacion_sombra_min_grados)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h | float | 0–24 | h de mundo | calculado (tiempo) | Hora de la vista |
| salida_sol | hh:mm | de 06:00 a 07:30, sin incluir los extremos | h | data/ | Hora a la que sale el sol, estrictamente dentro de la rampa del amanecer (rango fijo) |
| puesta_sol | hh:mm | de 17:00 a 22:00, sin incluir los extremos | h | data/ | Hora a la que se pone, estrictamente dentro de la rampa del anochecer (rango fijo) |
| azimut_salida_grados | float | 0–360 | ° | data/ | Por dónde sale el sol respecto al norte del mapa |
| elevacion_sol_max_grados | float | 10–90 | ° | data/ | Altura del sol a mediodía y profundidad bajo el horizonte de noche |
| e | float | −90–90 | ° | calculado | Elevación del sol que se ve |
| elevacion_luz_directa_min_grados | float | 1–30 | ° | data/ | Elevación a la que la luz directa llega a su valor pleno |
| elevacion_sombra_min_grados | float | 1–15 | ° | data/ | Elevación mínima de la dirección de las sombras |
| 15 | — | — | °/h | constante universal | 360° en 24 h |

**Rango de salida:** θ_puesta va de algo más de 142,5° (salida cerca de 07:30 y puesta cerca de 17:00) a algo menos de 240° (salida cerca de 06:00 y puesta cerca de 22:00); los extremos no se alcanzan porque la salida y la puesta quedan estrictamente dentro de sus rampas. La elevación va de −`elevacion_sol_max_grados` a +`elevacion_sol_max_grados`, y vale 0 justo en la salida y en la puesta. d(e) va de 0 a 1 y es 0 con e ≤ 0. Solo el signo de la elevación (día o noche) entra en las reglas de seguimiento; la forma, d(e) y la elevación de sombra son aspecto y los ajusta el art-director con captura.
**Ejemplo:** con 06:45 y 19:30, θ_puesta = 191,25°. A las 10:00, θ = 48,75°. Con 55° de máximo, la elevación es 55 × sen(45,9°) = 39,5°; con `azimut_salida_grados` = 90, el azimut es 138,75°, al sureste; con 10° de `elevacion_luz_directa_min_grados`, d = 1. En la espera de poniente, e = 0, d = 0 y no hay sombras. A las 02:00, θ = 288,75° y h(θ) = 02:00 (no 26:00).

### F2. Tope del sol y su validación

La fórmula del tope se define como:

`Δθ_max = velocidad_angular_sol_max_grados_s × Δt` (por fotograma, sobre la trayectoria)

y la velocidad de la hora a 1x en la franja f de tiempo (de su F1) como:

`ω_1x(f) = 15 × Σ / (duracion_dia_real_s × p_f)`

**Validación** (pregunta 4, decisión del usuario, 2026-11-26): se rechazan los datos en los que

`velocidad_angular_sol_max_grados_s × duracion_dia_real_s × p_min_día < 15 × Σ`

donde p_min_día es el peso más bajo entre las franjas que se solapan con [`salida_sol`, `puesta_sol`). Se compara de forma exacta, en milésimas, como en tiempo. El mensaje nombra el tope, la franja y `duracion_dia_real_s`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| velocidad_angular_sol_max_grados_s | float | 1–90 | °/s | data/ | Tope de giro del sol que se ve |
| Δt | float | 0–`delta_fotograma_max_s` | s reales | calculado | Tiempo real del fotograma, acotado: min(tiempo real, `delta_fotograma_max_s`); 0 fuera de Corriendo (regla 8) |
| delta_fotograma_max_s | float | 0,05–0,25 | s reales | data/ | Tope del tiempo de fotograma que usan el seguidor del sol y el filtro (pregunta 14, decisión del usuario, 2026-11-26). Su mínimo es al menos 1 / los fps mínimos que fije el ADR de render (por ejemplo, 0,05, a 20 fps), para que no se recorten todos los fotogramas (pregunta 18, decisión del usuario, 2026-11-26, tras la tercera revisión) |
| duracion_dia_real_s | float | 60–900 | s reales | data/ (tiempo) | Lo que dura un día a 1x |
| Σ | float | 0,97–24 | h | calculado (tiempo, F1) | Día ponderado |
| p_f, p_min_día | float | 0,02–1 | — | data/ (tiempo) | Peso de la franja; el más bajo de las franjas de día |

**Rango de salida:**
- A 1x de día, el máximo de ω_1x es 0,553°/s con los datos propuestos (día de 600 s; con 240 s era 1,38°/s) y 5,5°/s con un día de 60 s y las mismas franjas. Con franjas diurnas de peso muy bajo crece mucho más, y la validación rechaza esos datos salvo que el tope la cubra (por ejemplo, 90 × 900 × 0,02 = 1.620 ≥ 15 × Σ).
- Sin franjas, `ω_v = 360 × v / duracion_dia_real_s`: con el día de 600 s, a 5x, 3°/s (por debajo del tope de 10°/s: el sol ya no se queda atrás a 5x) y a 50x, 30°/s (con 240 s eran 7,5 y 75°/s). Con días de menos de 180 s, el sol que se ve se queda atrás a 5x: es una consecuencia aceptada de los datos.
- Con Δt = 0 el sol queda quieto. Un fotograma largo (un tirón) cuenta como `delta_fotograma_max_s`, así que el sol avanza como mucho tope × `delta_fotograma_max_s` (con la propuesta y el tope de 90°/s, 9°), sin saltar; tras el tirón alcanza la hora girando con el tope.

**Ejemplo:** con los datos propuestos, 10 × 600 × 0,6 = 3.600 ≥ 15 × 13,28 = 199,2, así que valida. Con un día de 60 s, 10 × 60 × 0,6 = 360 ≥ 199,2, también. Con un tope de 1: 1 × 600 × 0,6 = 360 ≥ 199,2 y ahora valida (con 240 s, 144, se rechazaba); con un tope de 0,5: 0,5 × 600 × 0,6 = 180 < 199,2, y se rechaza.

### F3. Filtro de luz

La fórmula del filtro se define como:

`L_k = L_{k−1} + (O_k − L_{k−1}) × (1 − e^(−Δt / filtro_luz_s))`; con `filtro_luz_s` = 0, `L_k = O_k`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| L_k | float | luz_minima_noche–1 | fracción de la luz de mediodía | calculado | Luz que se ve en el fotograma k |
| O_k | float | luz_minima_noche–1 | fracción de la luz de mediodía | calculado | Objetivo de luz (regla 4) |
| filtro_luz_s | float | 0–1 | s reales | data/ | Constante de tiempo del filtro |
| Δt | float | 0–`delta_fotograma_max_s` | s reales | calculado | El mismo Δt acotado de F2; 0 fuera de Corriendo, así que la luz queda congelada (regla 8) |

**Rango de salida:** L_k queda siempre entre L_{k−1} y O_k, así que nunca sale de [`luz_minima_noche`, 1]. Con el objetivo constante, la forma exponencial hace que el resultado no dependa de los fotogramas por segundo. Con el objetivo en rampa depende poco: el retraso crece en torno a medio fotograma (entre 30 y 144 fps, en la rampa de 50x, unos 0,04 de luz). Al empezar o cargar, L_0 = O_0 (regla 9). El tono por hora pasa por el mismo filtro (regla 2).
**Ejemplo** (cifras de la séptima revisión de tiempo, con el día de 240 s): a 50x, con un día de 240 s y 0,3 s, una rampa se retrasa como mucho 0,3 s (1,5 h de mundo), la noche llega a casi toda su profundidad y la componente diaria conserva un 93 % de su amplitud. Con 1 s, el desfase sería de unas 3,5 h y la noche llegaría solo al 87 % (88,8 % con la curva que simuló el technical-artist). **Con el día de 600 s** (2026-11-30), a 50x un día dura 12 s y 1 s real son 2 h de mundo: con 0,3 s, el retraso máximo es 0,3 s (0,6 h) y la componente diaria, de periodo 12 s, conserva un 98,8 % (1/√(1 + (2π × 0,3 / 12)²)); con 1 s, el desfase es de unas 1,8 h y conserva un 88,6 %. La noche dura 4 s reales a 50x (antes 1,6 s). El porcentaje de noche con la curva real hay que recalcularlo con el technical-artist (CA-52). A 100x con un día de 60 s, la luz queda entre unos 0,38 y 0,75: la noche solo llega al 69 % de su profundidad, (1 − L_mín) / (1 − `luz_minima_noche`) (la definición de CA-52), y la amplitud diaria es un 41 % de la completa. Es una consecuencia de esos datos.

### F4. Destellos

La fórmula de los destellos se define como:

`destellos(ventana) = ⌊cambios(ventana) / 2⌋ ≤ 3`, en cada ventana de 1 s real

donde un **cambio** es el paso de un extremo de L al siguiente extremo opuesto, con |ΔL| ≥ 0,1. Los extremos se buscan con esa histéresis: una oscilación menor de 0,1 no crea extremos. Dos destellos no comparten ningún cambio (regla 11). Las ventanas son [t, t + 1 s) para todo t, y un cambio cuenta en la ventana que contiene el instante en que termina (su extremo final). Si un extremo es una meseta (por ejemplo, con `filtro_luz_s` = 0), su instante es el de la primera muestra que lo alcanza.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| L | float | luz_minima_noche–1 | fracción | calculado (F3) | Serie de la luz que se ve, por fotograma |
| 0,1 | — | — | fracción de la luz de mediodía | constante universal (norma WCAG 2.3.1) | Umbral de un cambio |
| 3 | — | — | destellos por segundo | constante universal (norma WCAG 2.3.1) | Máximo |

**Rango de salida:** de 0 a 3 por ventana. Para que se cumpla con cualquier dato válido, la curva de luz sube una sola vez y baja una sola vez por día (validación en Parámetros).
**Ejemplo:** el peor caso de los datos válidos (100x, día de 60 s) da 2 cambios cada 0,6 s: 3,33 cambios por segundo de media y hasta 4 en una ventana, es decir, 2 destellos. Un cambio aceptado de la opción de luz fija puede dar un escalón del objetivo:
- al pasar de Siguiendo a Tránsito a la fija con el sol por detrás;
- al activarla con el sol esperando en levante (de 0,1 a 0,55 con la propuesta) o en poniente (hasta −0,45);
- al activarla con el sol que se ve ya en θ(`hora_luz_fija`) y la hora de noche, que pasa directamente a Fija (hasta +0,9 a 50x);
- al terminar el Tránsito de vuelta con la hora de noche y el que se ve en el horizonte o por debajo (hasta 0,45).

Un escalón a mitad de una rampa puede añadir hasta dos cambios, no uno. Pasar de un tránsito al otro no da escalón (Estados). Por eso el límite no sale de una cuenta cerrada: lo comprueba CA-41f con escenarios que fuerzan escalones, y el mínimo de 0,5 s del enfriamiento es un margen, no el resultado de esta cuenta.

## Casos límite
1. **Si se pasa de 1x a 50x de día:** la luz sigue a la hora, filtrada, sin saltar (regla 3). El sol que se ve se queda atrás y gira a `velocidad_angular_sol_max_grados_s`. Al volver a 1x o 5x alcanza la hora girando a ese tope, sin saltar, salvo si en ese momento espera en poniente con la hora de día: entonces sigue esperando hasta que la hora se pone (regla 6.2).
2. **Si a 50x el sol que se ve llega a poniente con la hora de día (ya de otro día):** espera en el punto de puesta hasta que la hora se pone. Entonces salta al punto de salida y espera a que la hora salga (reglas 6.2 y 6.3). Las sombras dan una vuelta lenta, de entre 19,1 y 31,1 s (19,1 s de giro más las esperas, que suman menos de un día de 12 s; en régimen, con los datos propuestos y el día de 600 s, 24 s, porque llega a poniente con la hora ya de noche, a las 20:57 del día siguiente, y solo espera en levante unos 4,9 s; con 240 s eran 19,1–23,9 s y 19,2 s), mientras la luz sigue los días de 12 s (antes 4,8 s). En las esperas el sol está en el horizonte: no hay luz directa ni sombras, y la luz que pide la curva es ambiente (regla 13), así que no hay sombras rasantes con luz plena.
3. **Si se juega a 100x con un día de 60 s:** la hora gira 10° por fotograma. El sol que se ve espera en levante, así que nunca está bajo el horizonte con la hora de día (pregunta 2). La noche solo llega al 69 % de su profundidad (F3) y salen 1,67 destellos por segundo (F4).
4. **Si se pausa a mitad de un tránsito:** el sol y la luz quedan congelados. Al reanudar, el tránsito sigue desde donde estaba (regla 8).
5. **Si se activa o se desactiva la luz fija en pausa:** cambia el estado, pero nada se mueve hasta reanudar (regla 8).
6. **Si se desactiva la luz fija con el sol que se ve en la noche y la hora de día** (activarla a las 14:00 a 1x y desactivarla a los 12 s): el sol que se ve está en θ = 228,75°, de noche, y la hora en las 14:27 (con el día de 600 s; con 240 s, las 15:06). En el tránsito de vuelta, la luz es la de la noche y después la del amanecer mientras el sol da la vuelta, unos 26 s (antes 29 s), hasta coincidir con la hora. Entre las 06:00 y las 06:45 de su dirección, el objetivo sube hasta el valor de la salida (crepúsculo) sin luz directa. Es el coste aceptado de avanzar solo hacia delante: nunca hay luz de día con el sol bajo el suelo (pregunta 3; regla 7).
7. **Si se desactiva con el sol que se ve por delante de la hora** (en Fija a las 10:00 y la hora a las 08:00): da la vuelta, unos 330° a unos 9,4° por segundo netos, en unos 35 s (antes 8,6°/s y 38 s), pasando por una noche.
8. **Si se pulsa la opción una y otra vez:** solo se acepta un cambio por cada `enfriamiento_luz_fija_s`. El resto no hace nada, y la casilla lo dice (Requisitos de interfaz).
9. **Si se desactiva la luz fija a 50x:** la hora (30° por segundo con el día de 600 s; 75° con 240 s) alcanza al sol que se ve en menos de 18 s (antes 6 s: 360° / (30 − 10)°/s), o antes queda de noche con el que se ve en el horizonte o por debajo. Entonces pasa a Siguiendo.
10. **Si se carga con la luz fija activa:** empieza en Fija, sin tránsito (regla 9). Al cargar no hay ningún enfriamiento abierto.
11. **En Detenido (generación y asentamiento del valle):** la luz y el sol son los de `hora_inicio_h` (el sol en el punto de salida si es de noche) o, con la luz fija activa, los de `hora_luz_fija`; quietos en los dos casos (regla 9). A las 06:00 se ve gracias al suelo de legibilidad (regla 10).
12. **Si hay un tirón** (un fotograma de 2 s, por ejemplo): cuenta como `delta_fotograma_max_s` (0,1 s con la propuesta). El sol avanza como mucho tope × 0,1 s (1° con el tope propuesto, 9° con el de 90°/s) y el filtro se acerca al objetivo lo que corresponde a 0,1 s (F2, F3). Es un solo cambio, así que no da un destello. Después, el sol y la luz alcanzan a la hora con el tope y el filtro.
13. **Si el equipo no llega a la velocidad** (regla 11 de tiempo): la hora avanza más despacio, nunca a saltos, porque lo que se pierde es tiempo real y no pasos. La luz sigue a la hora sin saltar.
14. **Si `filtro_luz_s` = 0:** no hay filtro y la luz es la de la curva. Los destellos siguen por debajo del límite (F4); el parpadeo a 50x se juzga con captura.
15. **Si los datos no validan** (una curva con más de una subida o bajada al día, `hora_luz_fija` en una rampa, un tope por debajo de F2, la salida o la puesta fuera de sus rampas): la partida no se crea y el error nombra el parámetro, como en tiempo (su caso 15).
16. **Si el sol que se ve llega a la puesta en el mismo fotograma en que se pone la hora:** salta en ese fotograma, por el orden de la regla 6.3.
17. **Si se carga una partida cuyo calendario guardado, con el tope actual, no pasa F2, o con unas rampas que no caen en franjas de peso 1 de ese calendario** (por ejemplo, tras cambiar un mod de luz): se carga igual, con un mensaje al cargar que nombra el tope, la franja y `duracion_dia_real_s`. A 1x, el sol que se ve puede ir por detrás del de la hora; la luz sigue a la hora igual (regla 9).
18. **Si se cambia la opción en pausa:** el estado cambia, nada se mueve, y la casilla dice «se aplica al reanudar» hasta que se reanuda (regla 8; requisitos de interfaz). El menú de opciones **sí** pausa el juego (`partida/opciones-y-mods`, regla 2; decisión del usuario, 2026-11-30; cambio admin): abrirlo pide Pausar y cerrarlo no reanuda, así que todo cambio hecho desde él es un cambio en pausa.
19. **Si se activa la luz fija de madrugada y se desactiva enseguida** (a las 02:00 a 1x, con el sol esperando en levante, desactivándola a 1 s): el sol que se ve está unos 10° sobre el horizonte y la hora sigue de noche, así que el Tránsito de vuelta no termina. Recorre el arco de día con la luz de su dirección (unos 18 s de luz de día mientras la hora pasa de la madrugada al amanecer) y, con el día de 600 s, el tránsito termina cuando el sol llega a la puesta a los 18 s con la hora aún de noche (06:11): pasa a Siguiendo y salta al punto de salida (regla 6.3); con 240 s la hora ya era de día y seguía hasta coincidir, a los 37 s. Como mucho, unos 38 s (regla 7; antes 42 s). Es el coste aceptado de que el sol avance solo hacia delante (pregunta 11, decisión del usuario, 2026-11-26).
20. **Si el día es cubierto** (`mundo/clima`): no hay luz directa ni sombras; la luz total es la misma que sin cubierto, también de noche, con la luz fija y en los tránsitos (regla 14). Sin relámpagos visuales. Si el día cubierto empieza o acaba con el sol sobre el horizonte, la luz directa sube o baja pasando por el filtro, sin escalón (regla 14).
21. **Si se vuelve a 1x durante la espera en poniente con la hora de día** (decisión del usuario, 2026-11-26, tras la tercera revisión; pregunta 6 de la revisión): el sol que se ve se queda esperando en el punto de puesta hasta que se pone la hora, y puede pasar hasta unos 432 s (7,2 min; con el día de 240 s eran 173 s: el tiempo real de 06:45 a 19:30 a 1x se multiplica por 2,5) sin luz directa ni sombras. `[PREGUNTA: aplicada la recomendada — se acepta y se documenta; si en captura resulta demasiado largo, se pasa a 5x o se reabre la regla 6.2]`. Se acepta y se documenta; saltar también a levante reabriría la quinta revisión de `partida/tiempo`.

## Dependencias

**De qué depende el ciclo de luz**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Hora y estación como fases continuas; estado efectivo; `duracion_dia_real_s`, franjas y Σ (para F2) | Aprobada; la lista |
| partida/opciones-y-mods | Débil (sin ella, todo funciona salvo la luz fija) | Opción de luz fija; enfriamiento de la casilla | Especificada (aprobada): la lista en su regla 9 (casilla «Luz fija», textos y mensaje al cargar) |
| interfaz/camara-y-controles | Débil | Norte de la brújula, para el azimut (F1) | Aprobada; la lista en el otro sentido (abajo) |
| mundo/clima | Débil (sin ella, ningún día es cubierto) | Si el día de juego está cubierto (regla 14) | Borrador; la lista entre sus dependientes |

**Qué depende del ciclo de luz**

| Subsistema | Tipo | Qué usa | Lo lista en su especificación |
|---|---|---|---|
| interfaz/avisos | Débil | Garantía de noche: sus marcas se dibujan sin sombreado y se ven de noche y con la luz fija; las críticas, siempre encima; el agua no tapa ninguna (regla 10) | Sí (borrador; ampliación recogida en la propagación del 2026-11-26, `58dfaad`; «el agua no tapa ninguna» recogido al aplicar las decisiones de la segunda revisión) |
| interfaz/herramientas-de-trazado | Débil | La misma garantía para sus marcas de obra y de plano | Sí (aprobada; ampliación sin niebla ni procesado recogida el 2026-11-26, `10aae60`). «El agua no tapa ninguna» y «nadie llega» no crítica, propagados el 2026-11-26 (`dd9fa95`, tercera revisión) |
| interfaz/camara-y-controles | Débil | La garantía para el pulso de llegada, la selección y el resalte (regla 10) | Sí (aprobada; propagación del 2026-11-26, `6aa1f37`). «El agua no tapa ninguna», propagado el 2026-11-26 (`e00987c`, tercera revisión) |
| logistica/caminos | Débil | La garantía para la señal de Cortado, crítica y siempre encima, y para sus marcas de obra, sin sombreado y con oclusión (regla 10) | Sí (aprobada; propagación del 2026-11-26, `e7175fd`). «El agua no tapa ninguna», ni la señal de Cortado ni sus marcas de obra, propagado el 2026-11-26 (`7474076`, tercera revisión) |
| mundo/terraformacion | Débil | La garantía para la marca de tramo bajo agua (regla 10) | Sí (aprobada; propagación del 2026-11-26, `8be3228`). La garantía cubre ya todas sus marcas de obra (esperando tierra o material, obra parada, Bloqueado, escalón abierto), propagado el 2026-11-26 (`e9e0aa8`, tercera revisión) |
| agua/hidrologia (su vista) | Débil | La luz ambiente y el cielo que refleja su lámina; que el agua se distinga del terreno de noche y que el agua turbia de Inundado se distinga de noche de la normal (regla 10) | Sí (aprobada; propagación del 2026-11-26, `ee58488`); el reflejo es aspecto |
| Presentación (paisaje, colonos) | Fuerte | Luz que se ve, tono y dirección del sol que se ve | — |

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `luz_minima_noche` | 0,1 (provisional) | 0,1–0,9, provisional: el mínimo es el suelo de legibilidad, que fija el art-director con captura (preguntas 1 y 5). Fracción de la luz de mediodía | La noche no se nota | No se distingue nada de noche; a las 6:00 no se ve | Reglas 1 y 10; F3 |
| `curva_luz` (puntos hh:mm → valor 0–1, tono y color del cielo; lineal y cíclica) | 00:00–06:00: 0 · 06:00–07:30: de 0 a 1 · 07:30–17:00: 1 · 17:00–22:00: de 1 a 0 · 22:00–24:00: 0. Los tonos los propone el art-director | Una subida y una bajada al día; algún tramo a 1 | — | — | Reglas 1 y 4; F4 |
| `salida_sol` (hh:mm) | 06:45 (pregunta 6) | Estrictamente dentro de la rampa de subida (de 06:00 a 07:30, sin los extremos) | El sol sale con el día ya hecho | El sol sale de noche | F1, F2 |
| `puesta_sol` (hh:mm) | 19:30 (pregunta 6) | Estrictamente dentro de la rampa de bajada (de 17:00 a 22:00, sin los extremos) | Hay sol con la luz ya de noche | Se pone en plena luz | F1, F2 |
| `azimut_salida_grados` | 90 (levante, al este) | 0–360 | — | — | F1 |
| `elevacion_sol_max_grados` | 55 (propuesta; la ajusta el art-director con captura) | 10–90 | Sombras cortas todo el día; el relieve se lee peor | Sombras muy largas; el terreno se ve oscuro | F1 |
| `elevacion_luz_directa_min_grados` | 10 (provisional; lo ajusta el art-director con captura) | 1–30 | La luz directa tarda en llegar: mañanas y tardes planas, sin relieve | El salto de la regla 6.3 y las sombras rasantes se notan | Reglas 6.3 y 13; F1 |
| `fraccion_luz_directa` | 0,6 (provisional; la ajusta el art-director con captura) | 0,2–0,9 | Sombras muy duras: lo que queda en sombra se lee mal | Sin sombras visibles; el relieve y la hora no se leen | Regla 13 |
| `elevacion_sombra_min_grados` | 5 (provisional; lo ajusta el art-director con captura) | 1–15 | Las sombras del amanecer y del anochecer no se alargan | Sombras paralelas al suelo, cortadas o con defectos | Regla 13; F1 |
| `tono_estacion` (uno por estación) | Neutro hasta la captura | Normalizado: no cambia la luminancia | — | — | Regla 2 |
| `hora_luz_fija` (hh:mm) | 10:00 (sexta revisión de tiempo) | Dentro del arco de día (entre `salida_sol` y `puesta_sol`) y de la luz plena de la curva (con la propuesta, 07:30–17:00) | Sombras largas de tarde | Luz de amanecer | Regla 7 |
| `velocidad_angular_sol_max_grados_s` | 10 (se ajusta con captura a 5x con el sol bajo) | 1–90, y la validación de F2 | Sombras que barren la pantalla a 50x | El sol va muy por detrás de la hora a 5x | Regla 6; F2 |
| `filtro_luz_s` | 0,3 (revisión del 2026-11-24; se ajusta con captura) | 0–1 (0 es sin filtro) | La luz va por detrás de la hora a 50x (con 1 s, unas 1,8 h de mundo con el día de 600 s; 3,5 h con 240 s) y la noche no llega a toda su profundidad | La noche corta de 50x parpadea | Regla 5; F3, F4 |
| `delta_fotograma_max_s` | 0,1 (provisional; se ajusta con captura y en el ADR de render) | 0,05–0,25 (el mínimo, 1 / los fps mínimos del ADR de render, se confirma en ese ADR) | Un tirón gira el sol y mueve la luz de golpe | Con pocos fotogramas por segundo, el sol y la luz se quedan atrás (con menos de 0,05, a 30 fps se recortarían todos los fotogramas) | F2, F3; caso 12 |
| `enfriamiento_luz_fija_s` | 1 (pregunta 3) | 0,5–5 (el mínimo es un margen que comprueba CA-41f; ver F4) | La opción parece que no responde | Pulsarla seguido podría hacer destellar la luz | Regla 7; F4 |

Validación al arrancar:
- las horas (`salida_sol`, `puesta_sol`, `hora_luz_fija` y los puntos de la curva) se escriben en hh:mm y se convierten a segundos enteros de mundo;
- la curva tiene puntos ordenados que cubren de 00:00 a 24:00, valores de 0 a 1, algún tramo a 1, y una sola subida y una sola bajada al día (F4);
- las rampas de la curva caen en franjas de peso 1 de tiempo (regla 1);
- los tonos (por hora y por estación) y el color del cielo de la curva tienen luminancia 1 ± 0,1 % (regla 2), y hay un tono por estación;
- `elevacion_luz_directa_min_grados` < `elevacion_sol_max_grados` y `elevacion_sombra_min_grados` < `elevacion_sol_max_grados`, para que la luz directa llegue a su valor pleno y la elevación de sombra no sea la misma todo el día (pregunta 14, decisión del usuario, 2026-11-26);
- `salida_sol` y `puesta_sol` caen estrictamente dentro de las rampas de `curva_luz` (rangos fijos, 06:00–07:30 y 17:00–22:00, sin los extremos), y `hora_luz_fija`, dentro del arco de día y donde la curva vale 1 (con la propuesta, 07:30–17:00, extremos incluidos) (pregunta 17, decisión del usuario, 2026-11-26, tras la tercera revisión);
- `delta_fotograma_max_s` ≥ 1 / los fps mínimos del ADR de render (pregunta 18);
- el tope cumple la validación de F2 con los datos de tiempo de la partida nueva. Al cargar, la validación de F2 con el calendario guardado no impide la carga (regla 9, caso 17).

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro (caso 15).

**Para los modders:** todos son razonables de cambiar. Son de presentación: ninguno cambia la simulación.

## Requisitos visuales y sonoros
Mientras se use greybox, esto describe qué debe leerse, no el arte final.

- **Lo que necesita la vista:** de tiempo, la hora y la estación como fases continuas y el estado efectivo; de las opciones, la luz fija.
- **Noche legible** (regla 10):
  - el art-director fija `luz_minima_noche` con capturas sobre el greybox a la hora más oscura, a 1x y a 50x, con colonos, agua, un estado crítico, un tramo Cortado y un sitio Inundado en el encuadre; las prepara el art-director y las aprueba el usuario con una lista sí/no por elemento;
  - el agua se distingue del terreno de noche; además refleja el cielo nocturno, que sigue a la luz (regla 13);
  - el aspecto de lo de interfaz que se dibuja en el mundo no depende de la luz, el tono, la niebla ni la hora; las marcas de estados críticos, siempre encima, y el agua no tapa ninguna marca (regla 10);
  - las etiquetas del mundo llevan contorno o fondo propio.
- **Exposición fija** (propuesta aceptada por el usuario, 2026-11-26): la cámara no adapta la exposición a la luz, y el resplandor (glow) tampoco se adapta. Si se adaptaran, la noche se aclararía sola y la exposición podría oscilar y destellar. El resplandor se quita, o su umbral se sube por encima de la luz máxima, para que no pueda difuminarse sobre las marcas y no haga falta que CA-42b excluya una franja de su tamaño (decisión del usuario, 2026-11-26, tras la tercera revisión).
- **Luz directa, ambiente y cielo** (regla 13): la luz directa se apaga al acercarse el sol al horizonte, así que el salto de la regla 6.3 y las esperas no se ven. El cielo, la niebla y el ambiente siguen a la luz y al tono.
- **Sombras:** las proyecta la luz directa del sol que se ve. Son largas al amanecer y al anochecer y cortas a mediodía, y se desvanecen con el sol en el horizonte. A 50x dan una vuelta lenta (caso 2). El titileo de las sombras al girar el sol lo resuelve el ADR de render; no se escalona la dirección de la luz, que chocaría con la interpolación de la hora de la vista (decisión del usuario, 2026-11-26, tras la tercera revisión).
- **Capturas del amanecer y de la llegada a poniente** (decisión del usuario, 2026-11-26, tras la tercera revisión): a 50x, para ver que el amanecer gana luz de forma legible (con lo llano más oscuro cuando aparece la luz directa, el amanecer no gana luz durante unos 13 s). El art-director ajusta con ellas `d(e)` y `fraccion_luz_directa`; no se revisa la decisión de qué es L.
- **Relieve y cauces sin luz directa** (regla 13): comprobado con captura en día cubierto y en la espera de poniente.
- **Día cubierto** (regla 14): sin luz directa ni sombras del sol, con la misma luz total; se ve igual con la luz fija. Sin relámpagos. Las nubes y la lluvia son de la presentación de clima.
- **Tono:** el de la curva por horas (por ejemplo, dorado al anochecer) y el de la estación (regla 2), como color de la luz y del cielo, no como filtro de pantalla. Los propone el art-director con captura, que comprueba también que las marcas (por ejemplo, iconos amarillos o naranjas) se siguen distinguiendo con el dorado del anochecer y con cada tono de estación.
- **Fotosensibilidad:** además del criterio automático (F4), el contador de F4 se aplica a la luminancia relativa de cada fotograma de una captura a 50x, que mide la pantalla de verdad y es el que decide. Se usa la luminancia relativa de la pantalla con un umbral absoluto de 0,1, como WCAG 2.3.1, y se mide también en una rejilla de cuartos de pantalla, no solo con la media global (decisión del usuario, 2026-11-26, tras la tercera revisión). El usuario la revisa además: sin destellos, sin sombras que barren la pantalla, sin destellos rojos saturados, y el día y la noche se distinguen.
- **Coste** (pregunta 8, decisión del usuario, 2026-11-26). El ciclo de luz es una variación de la iluminación global; el umbral en ms lo fijan el spike R-06 y el ADR de render.
  - Se puede degradar sin romper el diseño: reutilizar las sombras con el sol quieto (Fija, esperas en poniente y levante, pausa), actualizarlas con menos frecuencia mientras el giro por fotograma esté por debajo de un umbral visual, quitar las sombras de los colonos y la vegetación a distancia, y prescindir de la iluminación global dinámica.
  - No se puede degradar: el tope del sol, la curva, el filtro ni la legibilidad nocturna.
- **Sonido:** el ciclo de luz no suena. El ambiente sigue la hora y la estación, no la luz (`partida/tiempo`; lo especifica el sound-designer), así que con la luz fija los pájaros del amanecer suenan al amanecer de la hora.

## Requisitos de interfaz
- **Casilla de luz fija,** en `partida/opciones-y-mods`. Su ayuda dice con texto que la luz se queda a la hora de `hora_luz_fija`, con el valor de los datos (con la propuesta, «La luz se queda a las 10:00; la hora sigue en el reloj»; un mod puede cambiarla, regla 12) y que el sol llega a ella poco a poco, y puede pasar por una noche hasta llegar. Dice también que los colonos siguen el reloj, no la luz (pregunta 15, decisión del usuario, 2026-11-26). Con la propuesta: «La luz se queda a las 10:00. El sol llega poco a poco y puede pasar por una noche. La hora sigue en el reloj, y los colonos siguen la hora.»
- **El menú de opciones pausa: sí** (`partida/opciones-y-mods`, regla 2; decisión del usuario, 2026-11-30; cerrarlo no reanuda). La ayuda anticipa el tránsito: el cambio se ve al reanudar.
- **Enfriamiento:** mientras dura, la casilla no se deshabilita (para no mover el foco del teclado o del mando): ignora la pulsación y muestra un texto breve («un momento») durante todo el enfriamiento, no solo al pulsar y no solo con un color (pregunta 15, decisión del usuario, 2026-11-26).
- **Textos de la casilla** (los fija `partida/opciones-y-mods`, regla 9; decisión del usuario, 2026-11-26, tras la tercera revisión, cerrados el 2026-11-30): la casilla se llama «Luz fija», desactivada por defecto, y muestra su estado actual; «un momento» (con el tiempo que queda) y «se aplica al reanudar» se muestran a la vez cuando coinciden el enfriamiento y un cambio en pausa; y «se aplica al cargar» en el menú principal, donde no hay partida en marcha.
- **Mensaje al cargar** (regla 9): lo muestra `partida/opciones-y-mods` (su regla 9) cuando ciclo de luz publica que la luz empieza fija o sin tránsito: una frase llana («La luz empieza en su sitio; el sol no hace tránsito») con un detalle técnico plegado, sin avisos ni órdenes. El texto exacto lo fija el ux-designer (decisión del usuario, 2026-11-30). Si el ajuste del jugador y la partida discrepan, gana el ajuste (opciones, caso 13).
- **Cambio en pausa:** mientras haya un cambio de la opción sin aplicar por estar en pausa, la casilla muestra con texto «se aplica al reanudar» (regla 8; caso 18).
- **Sin indicador propio en pantalla.** La luz es la indicación de la hora, y el reloj de tiempo da la hora exacta. Con la luz fija a 50x, la hora exacta se lee en pausa (decisión del usuario en tiempo, 2026-11-25, novena revisión). Un indicador de fase del día a 50x queda como mejora de interfaz.

📌 Interfaz: la casilla está especificada en `partida/opciones-y-mods` (regla 9), su dueña (Interacción); el ux-designer fija el texto exacto del mensaje al cargar.

## Referencias cruzadas
| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| partida/tiempo (aprobada) | Contrato (requisitos visuales); F1 (`seg_por_hora`); regla 2 (la salida y la puesta no cambian con la estación); regla 11 (atraso); estados efectivos; casos 14, 15 y 19 | Contrato; reglas 3 y 8 a 10; F2; casos 1, 11, 13 y 15 |
| interfaz/avisos (borrador) | Reglas 14 a 16 (marcas) y sus requisitos visuales (se ven de noche, no más de 3 destellos por segundo) | Regla 10; Dependencias |
| interfaz/herramientas-de-trazado (aprobada) | Sus marcas de obra y de plano | Regla 10 |
| mundo/clima (borrador) | Día cubierto en los días de tormenta; sin relámpagos visuales | Regla 14; caso 20 |
| interfaz/camara-y-controles (aprobada) | Norte de la brújula; pulso de llegada | F1; regla 10 |
| agua/hidrologia (aprobada) | Lámina con reflejo; agua turbia de Inundado | Reglas 10 y 13 |
| logistica/caminos (aprobada) | Señal de Cortado | Regla 10 |
| mundo/terraformacion (aprobada) | Marca de tramo bajo agua, que se lee sobre el agua (su CA-38b) | Regla 10 |
| docs/00-vision/pilares.md y production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md | Principio transversal; sin marcas persistentes (la noche no añade marcas al mundo) | Fantasía; regla 10 |

## Pendiente de arquitectura (→ ADR)
- **Render** (spike R-06 y ADR de render): coste de las sombras de un sol que gira; reutilizarlas con el sol quieto y su frecuencia de actualización; iluminación global dinámica, sí o no; el umbral en ms y el equipo de referencia (pregunta 3 de tiempo).
- **Sombras direccionales:** si se pueden reutilizar con el sol quieto o se vuelven a dibujar cada fotograma y al mover la cámara; el titileo de las cascadas mientras el sol gira (lo resuelve el ADR de render; decisión del usuario, 2026-11-26, tras la tercera revisión); la distancia de sombra frente a la vista de 8 km y el zum estratégico; las sombras de miles de colonos y de la vegetación (MultiMesh) a distancia.
- **Reparto de la luz** (regla 13): cómo se reparten la luz directa, el ambiente, el cielo y la niebla en el entorno de render; el coste de actualizar la radiancia del cielo cada fotograma y su efecto en el reflejo del agua.
- **Marcas sin sombreado:** cómo se cumple el requisito de aspecto de la regla 10 (material, pasada aparte o exclusión de la niebla y del procesado de pantalla) y su orden de dibujo; las críticas sin oclusión; ninguna marca tapada por el agua.
- **Día cubierto** (regla 14): cómo pasa la luz directa al ambiente en el entorno de render.
- **Exposición fija** en el entorno de render, con el resplandor sin adaptación.
- **Dónde vive la lógica:** la curva, el seguidor del sol, el filtro y el recuento de destellos son lógica pura que se prueba con el reloj inyectado y sin render (CA-41). Dónde vive dentro de `src/Game`.
- **Datos de presentación:** cómo se leen y se validan en `data/`, incluida la validación de F2, que necesita los datos de tiempo de la partida.
- **Interpolación de la hora** entre pasos (compartida con `partida/tiempo`).
- **Viabilidad no comprobada contra la documentación de Godot** (luz direccional, sombras, entorno): se apunta para la arquitectura.

## Preguntas abiertas
0. **[PREGUNTA: aplicada la recomendada — se acepta la espera en poniente de hasta 432 s a 1x con el día de 600 s]** (caso 21; cambio admin 2026-11-30). Hay que juzgarla en captura; el porcentaje de noche a 50x (F3) se recalcula con el technical-artist.

Ninguna otra abierta: las 16 a 20 de la tercera revisión las resolvió el usuario el 2026-11-26 con la opción recomendada (aplicadas en la sesión aplicar-rev3, junto con las decisiones 6 a 12 de la tercera revisión, que no eran preguntas: espera en poniente a 1x, cargar y avisar con rampas sin peso 1, captura de fotosensibilidad en cuartos de pantalla, lluvia y nubes que no tapan marcas, textos de la casilla, capturas del amanecer y render); las 9 a 15 de la segunda revisión se resolvieron el 2026-11-26. Las ocho preguntas del material trasladado se cerraron con el usuario el 2026-11-26:
1. ~~Contraste de noche~~ (antes pregunta 4 de tiempo; CA-42). **Por capas:** las marcas y los avisos críticos se dibujan sin sombreado, así que la luz no les afecta; los colonos y el agua se leen gracias a un suelo de legibilidad (`luz_minima_noche`, fijado con captura sobre el greybox), y el agua refleja el cielo. Se comprueba con capturas a la hora más oscura, a 1x y a 50x, revisadas por el usuario.
2. ~~Sol bajo el suelo con datos rápidos~~. **Esperar en levante:** en el salto nocturno, el sol que se ve va al punto de salida (elevación 0) y espera allí hasta que sale el de la hora. Siguiendo a la hora, el sol que se ve nunca está bajo el horizonte.
3. ~~Desactivar la luz fija a mitad del tránsito~~. **Tránsito de vuelta:** al desactivarla, el sol que se ve sigue en tránsito, hacia delante y con el tope, con la luz de su dirección, hasta que coincide con el de la hora. El cambio de lo que sigue la luz pasa por el filtro, y la opción tiene un enfriamiento (`enfriamiento_luz_fija_s`).
4. ~~Tope del sol con días cortos~~. **Validación derivada:** se rechazan los datos en los que el tope es menor que la velocidad máxima de la hora a 1x entre la salida y la puesta.
5. ~~Luz a las 6:00 frente a `luz_minima_noche`~~. **Suelo de legibilidad:** el mínimo del rango de `luz_minima_noche` es el suelo de legibilidad que fija el art-director con captura, y la curva nunca baja de `luz_minima_noche`. A las 6:00 el mundo se ve porque la noche se ve.
6. ~~Curva de referencia y luz filtrada en la luz fija~~. **Salida a las 06:45 y puesta a las 19:30** con los datos propuestos (los puntos medios de las rampas), con 15° de trayectoria por hora. **La luz siempre pasa por el filtro**, también en el tránsito; la regla «nunca luz de día con el sol bajo el suelo» se comprueba sobre el objetivo de luz, antes del filtro.
7. ~~Cómo se cuentan los destellos~~. **Pares disjuntos y umbral global:** un destello son dos cambios opuestos consecutivos, sin compartir ninguno con otro destello, de al menos el 10 % de la luz de mediodía cada uno (como WCAG 2.3.1).
8. ~~Presupuesto de coste~~. **Aplazado con límites:** el umbral en ms va al spike de render (R-06) y al ADR, con el equipo de referencia (pregunta 3 de tiempo). La especificación fija qué se puede degradar y qué no.

Revisión de pilares al cierre (2026-11-26): un hallazgo menor, aceptado por el usuario. Al desactivar la luz fija a 1x, el tránsito de vuelta puede durar hasta unos 42 s y pasar por una noche en plena tarde (casos 6 y 7); es el precio de que el sol avance solo hacia delante.

Revisión de diseño (2026-11-26, sesión luz-rev; registro en `revisiones.md`). Decisiones del usuario:
- D1. **Luz directa atenuada cerca del horizonte:** la luz directa y sus sombras se apagan al acercarse el sol al horizonte, y la luz de la curva pasa al ambiente y al cielo (regla 13). Con el sol bajo el horizonte se permite el crepúsculo, pero no la luz directa (regla 7). No mueve la salida ni la puesta de la pregunta 6.
- D2. **Regla 10 ampliada** a todas las señales críticas del mundo y a todo lo de interfaz que se dibuja en él.
- D3. **Las marcas críticas, siempre encima;** las demás, con oclusión.
- D4. **Fija también en Detenido** si la luz fija está activa (regla 9, caso 11).
- D5. **Cargar y avisar** si el calendario guardado no pasa F2 con el tope actual (regla 9, caso 17).

Segunda revisión de diseño (2026-11-26, sesión luz-rev2; registro en `revisiones.md`): NEEDS REVISION. Las preguntas 9 a 15 las resolvió el usuario el 2026-11-26 con la opción recomendada en todas (aplicadas en la sesión aplicar-rev2):
9. ~~Día cubierto de `mundo/clima`~~. **Resuelta (usuario, 2026-11-26):** con el día cubierto, la luz directa pasa a ambiente, sin sombras y sin bajar la luz total; respeta `luz_minima_noche`, el filtro y el límite de destellos; también con la luz fija; sin relámpagos visuales (regla 14). Es la misma decisión que la 3(a) de clima.
10. ~~Qué es L~~. **Resuelta (usuario, 2026-11-26):** L es la intensidad de las fuentes, y la captura decide cómo se ve cada superficie (Definiciones).
11. ~~Tránsito de vuelta de noche con el sol ya sobre el horizonte~~. **Resuelta (usuario, 2026-11-26):** se acepta como coste de que el sol avance solo hacia delante (regla 7, caso 19).
12. ~~El agua frente a las marcas no críticas~~. **Resuelta (usuario, 2026-11-26):** el agua nunca tapa ninguna marca (regla 10); se propaga a `interfaz/avisos`.
13. ~~«Sin niebla ni procesado de pantalla»~~. **Resuelta (usuario, 2026-11-26):** es un requisito de aspecto; el cómo va al ADR; CA-42b compara solo el interior de la máscara, sin los bordes (regla 10).
14. ~~Rangos cruzados de F1 y tirones con tope alto~~. **Resuelta (usuario, 2026-11-26):** se valida que las elevaciones mínimas de luz directa y de sombra queden por debajo de la máxima, y se acota el tiempo de fotograma (`delta_fotograma_max_s`, F2).
15. ~~Interfaz~~. **Resuelta (usuario, 2026-11-26):** si el menú pausa lo decide `partida/opciones-y-mods` y la ayuda anticipa el tránsito; el mensaje al cargar lo muestra opciones-y-mods con una frase llana; la ayuda dice que los colonos siguen el reloj; «un momento» todo el enfriamiento; luminancia de los tonos con ± 0,1 % (requisitos de interfaz; regla 2).

Abierta tras aplicar las decisiones:
16. **Resuelta (usuario, 2026-11-26).** Cambio del reparto al empezar o acabar un día cubierto con el sol que se ve sobre el horizonte: opción (a), la fracción de luz directa pasa por el filtro, sin escalón (regla 14).

Tercera revisión de diseño (2026-11-26, sesión luz-rev3; registro en `revisiones.md`): NEEDS REVISION. Abiertas para el usuario:

17. **Resuelta (usuario, 2026-11-26)**, opción (a): rangos fijos 06:00–07:30 y 17:00–22:00, salida y puesta estrictamente dentro de las rampas, `hora_luz_fija` dentro del arco de día (regla 1, F1, Parámetros). Enunciado original: **Salida y puesta con datos extremos** (regla 1, regla 7, F1, validación): con `salida_sol` = 07:30 o `puesta_sol` = 17:00, que hoy validan, el crepúsculo vale 1 y en los tránsitos hay luz de día con el sol bajo el suelo; con `hora_luz_fija` = 07:30 la luz fija queda sin luz directa. Y no está claro si sus rangos son fijos o dependen de la curva. Recomendada: rangos fijos (06:00–07:30 y 17:00–22:00) que las rampas contienen, salida y puesta estrictamente dentro de las rampas y `hora_luz_fija` dentro del arco de día.
18. **Resuelta (usuario, 2026-11-26)**, opción (a): mínimo de 0,05 s, o 1 / los fps mínimos del ADR de render (F2, Parámetros). Enunciado original: **Mínimo de `delta_fotograma_max_s`** (F2, F3, Parámetros): con 0,02 s, a 30 fps se recortan todos los fotogramas, el sol gira al 60 % del tope y la validación de F2 deja de garantizar nada. Recomendada: mínimo igual o mayor que 1 / los fps mínimos que fije el ADR de render (por ejemplo, 0,05).
19. **Resuelta (usuario, 2026-11-26)**, opción (a): el color del cielo se normaliza a luminancia 1 (regla 2, validación). Enunciado original: **Luminancia del color del cielo** (reglas 1 y 13, F4): no está normalizado, así que puede cambiar la luminancia de la pantalla sin que F4 lo cuente. Recomendada: normalizarlo a luminancia 1, como los tonos, y que lo oscuro lo ponga L.
20. **Resuelta (usuario, 2026-11-26)**, opción (a): requisito de que el relieve y los cauces se leen sin luz directa, con captura (regla 13). Enunciado original: **Relieve sin luz directa** (regla 14 y esperas de poniente): con el día cubierto, o al esperar en poniente con L alta, toda la luz es ambiente y el relieve no se lee (la fila de `fraccion_luz_directa` ya lo da como riesgo). Recomendada: requisito «el relieve y los cauces se leen sin luz directa», comprobado con captura (CA-81 y una pasada cubierta de CA-42), y aceptar que en la meseta de un día cubierto la hora se lea en el reloj.
