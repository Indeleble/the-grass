---
titulo: Ciclo de luz
sistema: interfaz/ciclo-de-luz
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/revisiones.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md
---

# Ciclo de luz

## Resumen
[Por diseñar]

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP` · Depende de: `[Por diseñar]` · Pilares: `[Por diseñar]`

## Origen en la descripción
[Por diseñar]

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
- **Hora de la vista:** la hora de mundo como fase continua que da tiempo, interpolada entre pasos cuando hay menos de un paso por fotograma (a 1x de día, unos 3,3 pasos por segundo), para que la luz y las sombras no avancen a saltos.
- **Trayectoria:** el círculo que recorre el sol en 24 h de mundo, a 15° por hora. Una dirección es un ángulo θ sobre ella.
  - θ = 0 es el **punto de salida**, a la hora `salida_sol` (06:45 con los datos propuestos).
  - θ_puesta = 15 × (`puesta_sol` − `salida_sol`) es el **punto de puesta** (191,25° con 19:30).
  - La hora de una dirección es h(θ) = `salida_sol` + θ / 15.
  - **Día** es θ en [0, θ_puesta); **noche**, el resto. Avanzar es siempre en el sentido de la trayectoria, nunca hacia atrás ni por el camino más corto (decisión del usuario, 2026-11-24, cuarta revisión de tiempo).
- **Sol de la hora:** la dirección θ(hora de la vista). **Sol que se ve:** la dirección que ilumina la escena y proyecta las sombras (decisión del usuario, 2026-11-24).
- **Luz:** la luminancia relativa de la escena, como fracción de la de mediodía (1). El **objetivo de luz** es lo que pide la regla 4; la **luz que se ve** es el objetivo después del filtro (regla 5).

1. **Curva de luz.** Es un dato de presentación: da la luz y el tono de cada hora, por puntos en hh:mm.
   - Sus rampas del amanecer y del anochecer caen en franjas de peso 1 de tiempo (06:00–07:30 y 17:00–22:00), para que se vean a 1x.
   - Nunca baja de `luz_minima_noche` ni pasa de 1.
   - La salida y la puesta del sol (`salida_sol`, `puesta_sol`) son datos de la curva, dentro de sus rampas.
2. **Tono de estación** (decisión del usuario, 2026-11-26). Un tono por estación en `data/`, normalizado para que no cambie la luminancia (no cuenta para los destellos). Se interpola con la fase continua de la estación que da tiempo, sin saltos. Con el valor neutro, no hay tono. La salida y la puesta no cambian con la estación (regla 2 de tiempo).
3. **La luz no depende de la velocidad.** Depende solo de la hora (o, en tránsito, de la dirección del sol que se ve) y de la estación, así que cambiar de velocidad no la hace saltar (caso 19 de tiempo).
4. **Objetivo de luz según el estado** (Estados y transiciones):
   - en Siguiendo, la curva en la hora de la vista;
   - en Tránsito a la fija y en Tránsito de vuelta, la curva en h(θ del sol que se ve);
   - en Fija, la curva en `hora_luz_fija`.
5. **Filtro** (pregunta 6, decisión del usuario, 2026-11-26). La luz que se ve es siempre el objetivo pasado por un filtro de primer orden, con constante de tiempo `filtro_luz_s` reales (F3). Eso incluye los cambios de estado, que por eso no hacen saltar la luz. Evita que la noche corta de las velocidades altas parpadee; el retraso que introduce es una consecuencia aceptada (F3).
6. **El sol que se ve en Siguiendo.**
   1. Avanza hacia el sol de la hora, como mucho `velocidad_angular_sol_max_grados_s` por segundo real sobre la trayectoria (F2), y nunca lo pasa. Así las sombras no barren la pantalla y ningún cambio de velocidad las hace saltar.
   2. Mientras el sol de la hora está de día, el que se ve nunca pasa del punto de puesta. Si llega antes, espera allí, con las sombras largas, hasta que el de la hora se pone (decisión del usuario, 2026-11-24, quinta revisión de tiempo).
   3. Con el sol de la hora de noche, si el que se ve está en el horizonte o por debajo, pasa en ese mismo fotograma al punto de salida, hacia delante y sin tope. Espera allí hasta que sale el de la hora (pregunta 2, decisión del usuario, 2026-11-26). Es la única excepción al tope, y nunca se ve, porque la luz es la de la noche.
   4. Por tanto, en Siguiendo el sol que se ve nunca está bajo el horizonte. La intensidad y el tono siguen la hora aunque las sombras vayan por detrás.
7. **Luz fija** (decisión del usuario, 2026-11-24, sexta revisión de tiempo; preguntas 3 y 6, 2026-11-26).
   - **Activarla** lleva a Tránsito a la fija: el sol que se ve avanza hacia θ(`hora_luz_fija`), con el tope, sin esperas ni saltos y pasando por la noche si hace falta. Al llegar pasa a Fija: el sol y la luz quedan quietos aunque la hora avance. Con el tope propuesto, el tránsito dura como mucho unos 36 s y es un único ciclo lento, sin destellos.
   - **Desactivarla** lleva a Tránsito de vuelta: igual, pero hacia el sol de la hora, que se mueve. Termina cuando coinciden (el que se ve llega al de la hora o el de la hora lo alcanza) o cuando los dos están de noche, con el que se ve en el horizonte o por debajo. Entonces pasa a Siguiendo, y la regla 6.3 lo lleva al punto de salida.
   - En los dos tránsitos, la luz es la de la dirección del sol que se ve. Si pasa por la noche, se ve de noche, así que nunca hay luz de día con el sol bajo el suelo.
   - **Enfriamiento:** tras un cambio de la opción, otro cambio no se acepta hasta pasados `enfriamiento_luz_fija_s` reales. Así, pulsar la opción una y otra vez no puede hacer destellar la luz.
8. **Pausa y estados sin pasos.** El sol que se ve y el filtro solo avanzan mientras el estado efectivo de tiempo es Corriendo. En En pausa, En pausa automática y Detenido quedan congelados (contrato con tiempo). La opción de luz fija se puede cambiar en pausa: el estado cambia y el tránsito empieza al reanudar. El enfriamiento cuenta en tiempo real, también en pausa.
9. **Inicio y carga.** Al empezar o cargar una partida, el sol que se ve empieza en el de la hora (si es de noche, en el punto de salida) y el filtro empieza en el objetivo, sin transitorio. Con la luz fija activa, se empieza directamente en Fija, con el sol en θ(`hora_luz_fija`) (decisión del usuario, 2026-11-26).
10. **Legibilidad de noche, por capas** (pregunta 1, decisión del usuario, 2026-11-26). Los colonos, el agua y los estados críticos se distinguen de noche y con la luz fija (principio transversal: ningún estado crítico se oculta).
    - Las marcas de estado y los avisos (`interfaz/avisos`, `interfaz/herramientas-de-trazado`) se dibujan sin sombreado: la luz y el tono no les afectan.
    - Los colonos y el agua se leen gracias a `luz_minima_noche`, que es el suelo de legibilidad y lo fija el art-director con captura sobre el greybox. El agua refleja el cielo.
    - A las 6:00 el mundo se ve porque la noche se ve (pregunta 5, decisión del usuario, 2026-11-26; caso 14 de tiempo).
11. **Fotosensibilidad** (pregunta 7, decisión del usuario, 2026-11-26). En ninguna ventana de 1 s real hay más de 3 destellos de la luz que se ve, a ninguna velocidad ni en ningún estado. Un destello son dos cambios opuestos consecutivos (una subida y una bajada, entre extremos), de al menos 0,1 cada uno; dos destellos no comparten ningún cambio (F4). Se adapta del criterio de WCAG 2.3.1, que se define sobre la pantalla.
12. **Lo que el jugador no puede hacer:** mover la luz ni el sol a mano, ni elegir `hora_luz_fija` en las opciones. La hora se sigue leyendo en el reloj de tiempo. `hora_luz_fija` es un dato que los mods pueden cambiar.

### Estados y transiciones
Estos son los estados de lo que sigue el sol que se ve. La pausa los congela todos (regla 8).

| Estado | Objetivo del sol | Objetivo de luz | Activar luz fija | Desactivar luz fija | Llegar o coincidir |
|---|---|---|---|---|---|
| Siguiendo | Sol de la hora, con esperas y salto (regla 6) | Curva en la hora | → Tránsito a la fija | — | — |
| Tránsito a la fija | θ(`hora_luz_fija`) | Curva en h(θ visto) | — | → Tránsito de vuelta | Llega → Fija |
| Fija | Quieto | Curva en `hora_luz_fija` | — | → Tránsito de vuelta | — |
| Tránsito de vuelta | Sol de la hora | Curva en h(θ visto) | → Tránsito a la fija | — | Coinciden, o los dos de noche con el visto en el horizonte o por debajo → Siguiendo |

- Siguiendo tiene cuatro situaciones visibles, que no son estados: con la hora, por detrás (tope), esperando en poniente y esperando en levante.
- Activar la opción con el sol que se ve ya en θ(`hora_luz_fija`) pasa directamente a Fija.
- Un cambio de la opción dentro del enfriamiento no se acepta y no cambia el estado (regla 7).
- Al empezar o cargar: Siguiendo, o Fija si la opción está activa (regla 9).

### Interacción con otros sistemas
Todo avanza por fotograma, en tiempo real; nada va por paso de simulación. El ciclo de luz no tiene estado de simulación ni nada que guardar: la opción vive en las opciones.

| Sistema | Entra al ciclo de luz | Sale del ciclo de luz | Dueño |
|---|---|---|---|
| partida/tiempo | Hora y estación como fases continuas; estado efectivo | — | Tiempo (el dato); ciclo de luz (curva, sol, filtro y luz fija) |
| partida/opciones-y-mods | Opción de luz fija | Si la casilla está en enfriamiento y cuánto le queda | Opciones (la casilla); ciclo de luz (el enfriamiento) |
| interfaz/avisos, interfaz/herramientas-de-trazado | — | Garantía: la luz y el tono no afectan a sus marcas, que se dibujan sin sombreado | Ellos (sus marcas) |
| Vista del agua (agua/hidrologia) | — | La luz y el cielo que refleja el agua | Hidrología (cómo se ve el agua) |
| Presentación (escena) | — | Luz que se ve, tono y dirección del sol que se ve | Ciclo de luz |

## Fórmulas
[Por diseñar]

## Casos límite
[Por diseñar]

## Dependencias
[Por diseñar]

## Parámetros (van a data/)
[Por diseñar]

## Requisitos visuales y sonoros
[Por diseñar]

## Requisitos de interfaz
[Por diseñar]

## Referencias cruzadas
[Por diseñar]

## Pendiente de arquitectura (→ ADR)
[Por diseñar]

## Preguntas abiertas
Ninguna abierta. Las ocho preguntas del material trasladado se cerraron con el usuario el 2026-11-26:
1. ~~Contraste de noche~~ (antes pregunta 4 de tiempo; CA-42). **Por capas:** las marcas y los avisos críticos se dibujan sin sombreado, así que la luz no les afecta; los colonos y el agua se leen gracias a un suelo de legibilidad (`luz_minima_noche`, fijado con captura sobre el greybox), y el agua refleja el cielo. Se comprueba con capturas a la hora más oscura, a 1x y a 50x, revisadas por el usuario.
2. ~~Sol bajo el suelo con datos rápidos~~. **Esperar en levante:** en el salto nocturno, el sol que se ve va al punto de salida (elevación 0) y espera allí hasta que sale el de la hora. Siguiendo a la hora, el sol que se ve nunca está bajo el horizonte.
3. ~~Desactivar la luz fija a mitad del tránsito~~. **Tránsito de vuelta:** al desactivarla, el sol que se ve sigue en tránsito, hacia delante y con el tope, con la luz de su dirección, hasta que coincide con el de la hora. El cambio de lo que sigue la luz pasa por el filtro, y la opción tiene un enfriamiento (`enfriamiento_luz_fija_s`).
4. ~~Tope del sol con días cortos~~. **Validación derivada:** se rechazan los datos en los que el tope es menor que la velocidad máxima de la hora a 1x entre la salida y la puesta.
5. ~~Luz a las 6:00 frente a `luz_minima_noche`~~. **Suelo de legibilidad:** el mínimo del rango de `luz_minima_noche` es el suelo de legibilidad que fija el art-director con captura, y la curva nunca baja de `luz_minima_noche`. A las 6:00 el mundo se ve porque la noche se ve.
6. ~~Curva de referencia y luz filtrada en la luz fija~~. **Salida a las 06:45 y puesta a las 19:30** con los datos propuestos (los puntos medios de las rampas), con 15° de trayectoria por hora. **La luz siempre pasa por el filtro**, también en el tránsito; la regla «nunca luz de día con el sol bajo el suelo» se comprueba sobre el objetivo de luz, antes del filtro.
7. ~~Cómo se cuentan los destellos~~. **Pares disjuntos y umbral global:** un destello son dos cambios opuestos consecutivos, sin compartir ninguno con otro destello, de al menos el 10 % de la luz de mediodía cada uno (como WCAG 2.3.1).
8. ~~Presupuesto de coste~~. **Aplazado con límites:** el umbral en ms va al spike de render (R-06) y al ADR, con el equipo de referencia (pregunta 3 de tiempo). La especificación fija qué se puede degradar y qué no.

---

## Material trasladado de tiempo (se vacía al redactar)

> Bloque de la séptima revisión de `partida/tiempo` (2026-11-25), tal cual. Cada punto se lleva a su sección con las decisiones del 2026-11-26, y el bloque se quita al final, tras revisar la cobertura con el usuario.

### Trasladado de tiempo (requisitos visuales, versión de la sexta revisión)

- **Ciclo de luz.**
  - La luz es función solo de la hora de mundo (y del tono de la estación), nunca de la velocidad, así que cambiar de velocidad no la hace saltar.
  - Amanecer y anochecer graduales, y una noche más oscura pero legible, que nunca baja de `luz_minima_noche`. Ese único valor sirve a todas las velocidades.
  - La curva de luz es un dato de presentación. Con las franjas propuestas, las rampas del amanecer y del anochecer caen en franjas de peso 1 (6–7:30 y 17–22), para que se vean a 1x. A las 6:00 el mundo ya se ve (caso 14 de tiempo).
  - Los colonos, el agua y los estados críticos se distinguen de noche (principio transversal: ningún estado crítico se oculta). Con qué contraste es la [PREGUNTA 1].
  - La vista lee la hora como una fase continua y la interpola entre pasos cuando hay menos de un paso por fotograma (a 1x de día, unos 3,3 pasos por segundo), para que la luz y las sombras no avancen a saltos.
- **Velocidades altas.** A velocidades mayores que 1x no hay franjas, así que la noche ocupa un tercio del día. A 50x el día dura 4,8 s, y la noche, 1,6 s; el amanecer, 0,3 s.
  - Para que la noche corta no parpadee, la vista filtra en el tiempo los cambios de luz con un filtro de primer orden, de constante de tiempo `filtro_luz_s` reales. El filtro va siempre por detrás de la hora: a 50x, con 0,3 s, la luz se retrasa de 1 a 1,5 h de mundo (como mucho 0,3 s en una rampa), la noche llega a casi toda su profundidad y la componente diaria de la luz conserva un 93 % de su amplitud. Es una consecuencia aceptada; con 1 s el desfase del ciclo sería de unas 3,5 h y la noche solo llegaría a un 87 % de su profundidad (88,8 % con la curva que simuló el technical-artist en la séptima revisión). Estas cifras son para 50x con un día de 240 s; con datos más rápidos (100x y un día de 60 s) el filtro aplana más la noche (31 % de profundidad, séptima revisión).
  - En pausa, la luz queda congelada (el filtro no sigue avanzando). Al empezar o cargar una partida, el filtro arranca en el valor de la curva, sin transitorio.
- **El sol** (decisión del usuario, 2026-11-24). Hay dos direcciones: la **del sol de la hora** y la **del sol que se ve**. La del sol que se ve **sigue** a la de la hora, sin girar nunca más deprisa que `velocidad_angular_sol_max_grados_s`. El tope se mide sobre la trayectoria del día: 360° en 24 h de mundo, es decir 15° por hora. Así las sombras no barren la pantalla y ningún cambio de velocidad las hace saltar.
  - El sol que se ve avanza solo hacia delante, por la trayectoria del día, nunca hacia atrás ni por el camino más corto (decisión del usuario, 2026-11-24, cuarta revisión).
  - Cuando el sol de la hora está bajo el horizonte (elevación < 0) y el que se ve está en él o por debajo (elevación ≤ 0), no hay tope: el que se ve pasa directamente a la dirección de la hora, en ese mismo fotograma y siempre hacia delante por la trayectoria (decisión del usuario, 2026-11-24, sexta revisión). Ese salto nunca se ve y es la única excepción al tope. A 1x de noche (13,8° por segundo) el sol no se queda atrás, y al amanecer sale donde toca.
  - **Mientras el sol de la hora está sobre el horizonte, el que se ve no baja de él** (decisión del usuario, 2026-11-24, quinta revisión). Si llega antes al horizonte de poniente, espera allí, con las sombras largas, hasta que el de la hora se pone, y entonces salta. Así nunca hay luz de día con el sol bajo el suelo.
  - Con los valores propuestos, a 1x de día (como mucho 1,4° por segundo) y a 5x (7,5°) el sol va con la hora. A 50x (75°) se queda atrás y avanza a 10° por segundo. La intensidad y el tono siguen la hora, aunque las sombras vayan por detrás. Cuando el sol que se ve llega al horizonte, espera al de la hora si hace falta y, con los dos abajo, lo alcanza. Al volver a 1x o 5x alcanza la hora girando a ese tope, sin saltar.
  - Las horas a las que el sol cruza el horizonte las fija la curva de luz, que es un dato de presentación, dentro de sus rampas (6–7:30 y 17–22).
  - Con `duracion_dia_real_s` por debajo de 180 s, el sol también se queda atrás a 5x. Es una consecuencia de los datos.
  - **Luz fija** (decisión del usuario, 2026-11-24, sexta revisión). Al activarla, el objetivo del sol que se ve deja de ser el sol de la hora y pasa a ser la dirección de `hora_luz_fija`, quieta. El sol que se ve avanza hacia ella solo hacia delante y con el tope. Mientras avanza, la luz no sigue a la hora sino al sol que se ve: es la de la curva en la hora que corresponde a su dirección. Si pasa por la noche, se ve de noche, así que nunca hay luz de día con el sol bajo el suelo; por eso no espera en poniente. Al llegar, el sol y la luz se quedan quietos. Con el tope propuesto, el tránsito dura como mucho unos 36 s (una vuelta a 10° por segundo) y es un único ciclo lento, sin destellos. Al desactivarla, el objetivo vuelve a ser el sol de la hora, con las reglas de arriba.
- **Fotosensibilidad.** La luz no destella más de 3 veces por segundo a ninguna velocidad (adaptado del criterio de destellos de WCAG 2.3.1, que se define sobre la pantalla). Un destello es un par de cambios opuestos de la luminancia relativa de la escena (una subida y una bajada) de al menos un 10 % de su máximo cada uno, entre extremos consecutivos. La opción de luz fija (`partida/opciones-y-mods`) deja constante la luz de `hora_luz_fija`, con el sol quieto, tras el tránsito descrito en «El sol»; la hora se sigue leyendo en el reloj.
- **Coste.** El ciclo de luz es una variación de la iluminación global. Las sombras de una luz que se mueve, y la iluminación global dinámica si la hay, tienen un coste por fotograma que medirá el ADR de render.

### Parámetros trasladados (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `luz_minima_noche` | Lo fija el art-director con captura; 0,1 como valor de prueba | 0,02–0,9 (fracción de la luz de mediodía; con 0 no se vería nada y con 1 no habría noche) | La noche no se nota | No se distingue nada de noche | Ciclo de luz; [PREGUNTA 5] |
| `hora_luz_fija` (hh:mm) | 10:00 (sexta revisión de tiempo) | dentro de la luz plena de la curva (con la propuesta, 07:30–17:00) | Sombras largas de tarde | Luz de amanecer | Luz fija |
| `velocidad_angular_sol_max_grados_s` | 10 (propuesta; se ajusta con captura a 5x con el sol bajo) | 1,4–90 (sobre la trayectoria del día; por debajo de 1,4 el sol se queda atrás a 1x de día con las franjas propuestas) | Sombras que barren la pantalla a 50x | El sol va muy por detrás de la hora a 5x | El sol (decisión del usuario, 2026-11-24); [PREGUNTA 4] |
| `filtro_luz_s` | 0,3 (revisión del 2026-11-24; se ajusta con captura) | 0–1 (0 es sin filtro: la luz es la de la curva) | La luz va por detrás de la hora a 50x (con 1 s, unas 3,5 h de mundo) y la noche no llega a toda su profundidad | La noche corta de 50x parpadea | Fotosensibilidad |

Validación trasladada: `hora_luz_fija` en hh:mm, convertida a segundos enteros de mundo, y dentro de la luz plena de la curva, fuera de sus rampas.
