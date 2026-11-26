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
   - La curva da un valor de 0 (noche) a 1 (luz plena), y la luz es `luz_minima_noche + (1 − luz_minima_noche) × valor` (decisión del usuario, 2026-11-26). Así nunca baja de `luz_minima_noche` ni pasa de 1, y subir el suelo no obliga a cambiar la curva.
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
   2. El que se ve nunca pasa del punto de puesta. Si llega con el sol de la hora de día, espera allí, con las sombras largas, hasta que el de la hora se pone (decisión del usuario, 2026-11-24, quinta revisión de tiempo).
   3. Con el sol de la hora de noche, si el que se ve está en el horizonte o por debajo, pasa en ese mismo fotograma al punto de salida, hacia delante y sin tope. Espera allí hasta que sale el de la hora (pregunta 2, decisión del usuario, 2026-11-26). Es la única excepción al tope, y nunca se ve, porque la luz es la de la noche. Orden dentro del fotograma: primero avanza (6.1 y 6.2); después, si se cumple la condición, salta. Así salta en el mismo fotograma en que llega a la puesta o en que se pone el de la hora.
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

### F1. Trayectoria del sol

La fórmula de la trayectoria se define como:

`θ(h) = 15 × (h − salida_sol) mod 360` · `h(θ) = salida_sol + θ / 15` · `θ_puesta = 15 × (puesta_sol − salida_sol)`

y, para el aspecto de las sombras, la dirección en azimut y elevación:
- `azimut(θ) = azimut_salida_grados + θ`, en sentido horario desde el norte de la brújula (`interfaz/camara-y-controles`): levante, sur, poniente;
- de día (θ en [0, θ_puesta)): `elevación(θ) = elevacion_sol_max_grados × sen(180° × θ / θ_puesta)`;
- de noche: `elevación(θ) = −elevacion_sol_max_grados × sen(180° × (θ − θ_puesta) / (360° − θ_puesta))`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h | float | 0–24 | h de mundo | calculado (tiempo) | Hora de la vista |
| salida_sol | hh:mm | 06:00–07:30 | h | data/ | Hora a la que sale el sol, dentro de la rampa del amanecer |
| puesta_sol | hh:mm | 17:00–22:00 | h | data/ | Hora a la que se pone, dentro de la rampa del anochecer |
| azimut_salida_grados | float | 0–360 | ° | data/ | Por dónde sale el sol respecto al norte del mapa |
| elevacion_sol_max_grados | float | 10–90 | ° | data/ | Altura del sol a mediodía y profundidad bajo el horizonte de noche |
| 15 | — | — | °/h | constante universal | 360° en 24 h |

**Rango de salida:** θ_puesta va de 142,5° (07:30 a 17:00) a 240° (06:00 a 22:00). La elevación va de −`elevacion_sol_max_grados` a +`elevacion_sol_max_grados`, y vale 0 justo en la salida y en la puesta. Solo el signo de la elevación (día o noche) entra en las reglas; la forma es aspecto y la ajusta el art-director con captura.
**Ejemplo:** con 06:45 y 19:30, θ_puesta = 191,25°. A las 10:00, θ = 48,75°. Con 55° de máximo, la elevación es 55 × sen(45,9°) = 39,5°; con `azimut_salida_grados` = 90, el azimut es 138,75°, al sureste.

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
| Δt | float | ≥ 0 | s reales | calculado | Tiempo real del fotograma; 0 fuera de Corriendo (regla 8) |
| duracion_dia_real_s | float | 60–900 | s reales | data/ (tiempo) | Lo que dura un día a 1x |
| Σ | float | 0,97–24 | h | calculado (tiempo, F1) | Día ponderado |
| p_f, p_min_día | float | 0,02–1 | — | data/ (tiempo) | Peso de la franja; el más bajo de las franjas de día |

**Rango de salida:**
- A 1x de día, ω_1x va de 1,38°/s (datos propuestos) a 5,5°/s (día de 60 s). Llega a 166°/s con una franja diurna de peso 0,02, datos que la validación rechaza.
- Sin franjas, `ω_v = 360 × v / duracion_dia_real_s`: a 5x, 7,5°/s; a 50x, 75°/s. Con días de menos de 180 s, el sol que se ve se queda atrás a 5x: es una consecuencia aceptada de los datos.
- Con Δt = 0 el sol queda quieto. Un fotograma largo (un tirón) solo avanza hasta el tope × Δt, sin saltar.

**Ejemplo:** con los datos propuestos, 10 × 240 × 0,6 = 1.440 ≥ 15 × 13,28 = 199,2, así que valida. Con un día de 60 s, 10 × 60 × 0,6 = 360 ≥ 199,2, también. Con un tope de 1: 1 × 240 × 0,6 = 144 < 199,2, y se rechaza.

### F3. Filtro de luz

La fórmula del filtro se define como:

`L_k = L_{k−1} + (O_k − L_{k−1}) × (1 − e^(−Δt / filtro_luz_s))`; con `filtro_luz_s` = 0, `L_k = O_k`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| L_k | float | luz_minima_noche–1 | fracción de la luz de mediodía | calculado | Luz que se ve en el fotograma k |
| O_k | float | luz_minima_noche–1 | fracción de la luz de mediodía | calculado | Objetivo de luz (regla 4) |
| filtro_luz_s | float | 0–1 | s reales | data/ | Constante de tiempo del filtro |
| Δt | float | ≥ 0 | s reales | calculado | 0 fuera de Corriendo, así que la luz queda congelada (regla 8) |

**Rango de salida:** L_k queda siempre entre L_{k−1} y O_k, así que nunca sale de [`luz_minima_noche`, 1]. La forma exponencial hace que el resultado no dependa de los fotogramas por segundo. Al empezar o cargar, L_0 = O_0 (regla 9).
**Ejemplo** (cifras de la séptima revisión de tiempo): a 50x, con un día de 240 s y 0,3 s, una rampa se retrasa como mucho 0,3 s (1,5 h de mundo), la noche llega a casi toda su profundidad y la componente diaria conserva un 93 % de su amplitud. Con 1 s, el desfase sería de unas 3,5 h y la noche llegaría solo al 87 % (88,8 % con la curva que simuló el technical-artist). A 100x con un día de 60 s, la noche solo llega al 31 % de su profundidad: es una consecuencia de esos datos.

### F4. Destellos

La fórmula de los destellos se define como:

`destellos(ventana) = ⌊cambios(ventana) / 2⌋ ≤ 3`, en cada ventana de 1 s real

donde un **cambio** es el paso de un extremo de L al siguiente extremo opuesto, con |ΔL| ≥ 0,1. Los extremos se buscan con esa histéresis: una oscilación menor de 0,1 no crea extremos. Dos destellos no comparten ningún cambio (regla 11).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| L | float | luz_minima_noche–1 | fracción | calculado (F3) | Serie de la luz que se ve, por fotograma |
| 0,1 | — | — | fracción de la luz de mediodía | constante universal (norma WCAG 2.3.1) | Umbral de un cambio |
| 3 | — | — | destellos por segundo | constante universal (norma WCAG 2.3.1) | Máximo |

**Rango de salida:** de 0 a 3 por ventana. Para que se cumpla con cualquier dato válido, la curva de luz sube una sola vez y baja una sola vez por día (validación en Parámetros).
**Ejemplo:** el peor caso de los datos válidos (100x, día de 60 s) da 2 cambios cada 0,6 s: 3,33 cambios y 1,67 destellos por segundo. Un cambio de la opción de luz fija añade como mucho un cambio por cada `enfriamiento_luz_fija_s`; con 1 s, el peor caso sube a 4,33 cambios y 2,17 destellos por segundo.

## Casos límite
1. **Si se pasa de 1x a 50x de día:** la luz sigue a la hora, filtrada, sin saltar (regla 3). El sol que se ve se queda atrás y gira a `velocidad_angular_sol_max_grados_s`. Al volver a 1x o 5x alcanza la hora girando a ese tope, sin saltar.
2. **Si a 50x el sol que se ve llega a poniente con la hora de día (ya de otro día):** espera en el punto de puesta hasta que la hora se pone. Entonces salta al punto de salida y espera a que la hora salga (reglas 6.2 y 6.3). Las sombras dan una vuelta lenta, de unos 20 s, mientras la luz sigue los días de 4,8 s.
3. **Si se juega a 100x con un día de 60 s:** la hora gira 10° por fotograma. El sol que se ve espera en levante, así que nunca está bajo el horizonte con la hora de día (pregunta 2). La noche solo llega al 31 % de su profundidad (F3) y salen 1,67 destellos por segundo (F4).
4. **Si se pausa a mitad de un tránsito:** el sol y la luz quedan congelados. Al reanudar, el tránsito sigue desde donde estaba (regla 8).
5. **Si se activa o se desactiva la luz fija en pausa:** cambia el estado, pero nada se mueve hasta reanudar (regla 8).
6. **Si se desactiva la luz fija con el sol que se ve en la noche y la hora de día** (activarla a las 14:00 a 1x y desactivarla a los 12 s): el sol que se ve está en θ ≈ 229°, de noche, y la hora en las 14:40. En el tránsito de vuelta, la luz es la de la noche y después la del amanecer mientras el sol da la vuelta, unos 29 s, hasta coincidir con la hora. Es el coste aceptado de avanzar solo hacia delante: nunca hay luz de día con el sol bajo el suelo (pregunta 3).
7. **Si se desactiva con el sol que se ve por delante de la hora** (en Fija a las 10:00 y la hora a las 08:00): da la vuelta, unos 330° a unos 8,6° por segundo netos, en unos 38 s, pasando por una noche.
8. **Si se pulsa la opción una y otra vez:** solo se acepta un cambio por cada `enfriamiento_luz_fija_s`. El resto no hace nada, y la casilla lo dice (Requisitos de interfaz).
9. **Si se desactiva la luz fija a 50x:** la hora (75° por segundo) alcanza al sol que se ve en menos de 6 s, o los dos quedan de noche antes. Entonces pasa a Siguiendo.
10. **Si se carga con la luz fija activa:** empieza en Fija, sin tránsito (regla 9). Al cargar no hay ningún enfriamiento abierto.
11. **En Detenido (generación y asentamiento del valle):** la luz y el sol son los de `hora_inicio_h`, quietos. A las 06:00 se ve gracias al suelo de legibilidad (regla 10).
12. **Si hay un tirón** (un fotograma de 2 s, por ejemplo): el sol avanza como mucho tope × Δt y el filtro se acerca al objetivo (F2, F3). Es un solo cambio, así que no da un destello.
13. **Si el equipo no llega a la velocidad** (regla 11 de tiempo): la hora avanza más despacio, nunca a saltos, porque lo que se pierde es tiempo real y no pasos. La luz sigue a la hora sin saltar.
14. **Si `filtro_luz_s` = 0:** no hay filtro y la luz es la de la curva. Los destellos siguen por debajo del límite (F4); el parpadeo a 50x se juzga con captura.
15. **Si los datos no validan** (una curva con más de una subida o bajada al día, `hora_luz_fija` en una rampa, un tope por debajo de F2, la salida o la puesta fuera de sus rampas): la partida no se crea y el error nombra el parámetro, como en tiempo (su caso 15).
16. **Si el sol que se ve llega a la puesta en el mismo fotograma en que se pone la hora:** salta en ese fotograma, por el orden de la regla 6.3.

## Dependencias

**De qué depende el ciclo de luz**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Hora y estación como fases continuas; estado efectivo; `duracion_dia_real_s`, franjas y Σ (para F2) | Aprobada; la lista |
| partida/opciones-y-mods | Débil (sin ella, todo funciona salvo la luz fija) | Opción de luz fija; enfriamiento de la casilla | Sin especificación; al especificarla debe listarla |
| interfaz/camara-y-controles | Débil | Norte de la brújula, para el azimut (F1) | Aprobada; no hace falta que la liste |

**Qué depende del ciclo de luz**

| Subsistema | Tipo | Qué usa | Lo lista en su especificación |
|---|---|---|---|
| interfaz/avisos | Débil | Garantía de noche: sus marcas se dibujan sin sombreado y se ven de noche y con la luz fija (regla 10) | Sí (borrador) |
| interfaz/herramientas-de-trazado | Débil | La misma garantía para sus marcas de obra y de plano | No (aprobada): propuesta en el informe de la sesión, para que diga que sus marcas se dibujan sin sombreado |
| agua/hidrologia (su vista) | Débil | La luz y el cielo que refleja su lámina | No (aprobada); encaja con su «lámina con reflejo», sin cambios |
| Presentación (paisaje, colonos) | Fuerte | Luz que se ve, tono y dirección del sol que se ve | — |

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `luz_minima_noche` | 0,1 (provisional) | 0,1–0,9, provisional: el mínimo es el suelo de legibilidad, que fija el art-director con captura (preguntas 1 y 5). Fracción de la luz de mediodía | La noche no se nota | No se distingue nada de noche; a las 6:00 no se ve | Reglas 1 y 10; F3 |
| `curva_luz` (puntos hh:mm → valor 0–1 y tono) | 00:00–06:00: 0 · 06:00–07:30: de 0 a 1 · 07:30–17:00: 1 · 17:00–22:00: de 1 a 0 · 22:00–24:00: 0. Los tonos los propone el art-director | Una subida y una bajada al día; algún tramo a 1 | — | — | Reglas 1 y 4; F4 |
| `salida_sol` (hh:mm) | 06:45 (pregunta 6) | Dentro de la rampa de subida | El sol sale con el día ya hecho | El sol sale de noche | F1, F2 |
| `puesta_sol` (hh:mm) | 19:30 (pregunta 6) | Dentro de la rampa de bajada | Hay sol con la luz ya de noche | Se pone en plena luz | F1, F2 |
| `azimut_salida_grados` | 90 (levante, al este) | 0–360 | — | — | F1 |
| `elevacion_sol_max_grados` | 55 (propuesta; la ajusta el art-director con captura) | 10–90 | Sombras cortas todo el día; el relieve se lee peor | Sombras muy largas; el terreno se ve oscuro | F1 |
| `tono_estacion` (uno por estación) | Neutro hasta la captura | Normalizado: no cambia la luminancia | — | — | Regla 2 |
| `hora_luz_fija` (hh:mm) | 10:00 (sexta revisión de tiempo) | Dentro de la luz plena de la curva (con la propuesta, 07:30–17:00) | Sombras largas de tarde | Luz de amanecer | Regla 7 |
| `velocidad_angular_sol_max_grados_s` | 10 (se ajusta con captura a 5x con el sol bajo) | 1–90, y la validación de F2 | Sombras que barren la pantalla a 50x | El sol va muy por detrás de la hora a 5x | Regla 6; F2 |
| `filtro_luz_s` | 0,3 (revisión del 2026-11-24; se ajusta con captura) | 0–1 (0 es sin filtro) | La luz va por detrás de la hora a 50x (con 1 s, unas 3,5 h de mundo) y la noche no llega a toda su profundidad | La noche corta de 50x parpadea | Regla 5; F3, F4 |
| `enfriamiento_luz_fija_s` | 1 (pregunta 3) | 0,5–5 (con menos de 0,5, el peor caso de F4 pasa de 3 destellos por segundo) | La opción parece que no responde | Pulsarla seguido podría hacer destellar la luz | Regla 7; F4 |

Validación al arrancar:
- las horas (`salida_sol`, `puesta_sol`, `hora_luz_fija` y los puntos de la curva) se escriben en hh:mm y se convierten a segundos enteros de mundo;
- la curva tiene valores de 0 a 1, algún tramo a 1, y una sola subida y una sola bajada al día (F4);
- `salida_sol` y `puesta_sol` caen dentro de sus rampas, y `hora_luz_fija`, en la luz plena (valor 1), fuera de las rampas;
- el tope cumple la validación de F2 con los datos de tiempo de la partida.

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro (caso 15).

**Para los modders:** todos son razonables de cambiar. Son de presentación: ninguno cambia la simulación.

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
