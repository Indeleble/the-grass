---
titulo: Ciclo de luz
sistema: interfaz/ciclo-de-luz
estado: borrador
fecha: 2026-11-25
relacionados:
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/partida/tiempo/revisiones.md
  - docs/00-vision/pilares.md
---

# Ciclo de luz

> **Material trasladado, pendiente de `/design-system`.** Este documento nace en la séptima revisión de `partida/tiempo` (2026-11-25, decisión del usuario): el bloque del sol y de la luz sale de tiempo porque, tras tres revisiones con decisiones del usuario, seguía abriendo contradicciones. El texto de «Trasladado de tiempo» es el de tiempo tal cual, con las decisiones del usuario de la cuarta, quinta y sexta revisión. No está completo ni revisado: le faltan las secciones de la plantilla, y sus contradicciones están en Preguntas abiertas.

## Contrato con `partida/tiempo`
Tiempo garantiza, y esta especificación respeta:
- tiempo da la hora y la estación como fases continuas, y el estado (Detenido, Corriendo, En pausa, En pausa automática);
- la luz es función solo de la hora de mundo (y del tono de la estación), nunca de la velocidad;
- la noche nunca baja de `luz_minima_noche`, el mismo valor a todas las velocidades;
- la luz no destella más de 3 veces por segundo a ninguna velocidad;
- existe la opción de luz fija (`partida/opciones-y-mods`);
- en pausa la luz queda congelada;
- a las 6:00 (el `hora_inicio_h` más temprano) el mundo ya se ve (caso 14 de tiempo).

## Trasladado de tiempo (requisitos visuales, versión de la sexta revisión)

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

## Parámetros trasladados (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `luz_minima_noche` | Lo fija el art-director con captura; 0,1 como valor de prueba | 0,02–0,9 (fracción de la luz de mediodía; con 0 no se vería nada y con 1 no habría noche) | La noche no se nota | No se distingue nada de noche | Ciclo de luz; [PREGUNTA 5] |
| `hora_luz_fija` (hh:mm) | 10:00 (sexta revisión de tiempo) | dentro de la luz plena de la curva (con la propuesta, 07:30–17:00) | Sombras largas de tarde | Luz de amanecer | Luz fija |
| `velocidad_angular_sol_max_grados_s` | 10 (propuesta; se ajusta con captura a 5x con el sol bajo) | 1,4–90 (sobre la trayectoria del día; por debajo de 1,4 el sol se queda atrás a 1x de día con las franjas propuestas) | Sombras que barren la pantalla a 50x | El sol va muy por detrás de la hora a 5x | El sol (decisión del usuario, 2026-11-24); [PREGUNTA 4] |
| `filtro_luz_s` | 0,3 (revisión del 2026-11-24; se ajusta con captura) | 0–1 (0 es sin filtro: la luz es la de la curva) | La luz va por detrás de la hora a 50x (con 1 s, unas 3,5 h de mundo) y la noche no llega a toda su profundidad | La noche corta de 50x parpadea | Fotosensibilidad |

Validación trasladada: `hora_luz_fija` en hh:mm, convertida a segundos enteros de mundo, y dentro de la luz plena de la curva, fuera de sus rampas.

## Preguntas abiertas
1. **[PREGUNTA] Contraste de noche** (antes pregunta 4 de tiempo; CA-42). Cómo se distinguen de noche los colonos, el agua y los estados críticos: con un contraste mínimo de luminancia, con contornos o siluetas, o con luz propia (linternas, emisión). Un 3:1 como el de WCAG no es medible tal cual en una escena 3D, porque depende del color de los objetos más que de la luz. Se decide con el art-director sobre el greybox, con capturas revisadas por el usuario (decisión del usuario, 2026-11-24).
2. **[PREGUNTA] Sol bajo el suelo con datos rápidos** (séptima revisión de tiempo, technical-artist). Con 100x y un día de 60 s, datos válidos en tiempo, el salto nocturno deja el sol que se ve hasta 10° bajo el horizonte al amanecer y la noche (0,2 s) vuelve antes de que suba: unos 18 s de cada 80 días con luz de día y el sol bajo el suelo, contra la regla «nunca hay luz de día con el sol bajo el suelo». Opciones: que el salto nunca deje el sol que se ve por debajo del horizonte cuando la hora está por salir (saltar a máx(hora, salida)); o restringir los datos. A 50x pasa lo mismo durante 0,1–0,25 s cada amanecer.
3. **[PREGUNTA] Desactivar la luz fija a mitad del tránsito** (séptima revisión). Si se desactiva con el sol que se ve en la noche y la hora de día, ninguna regla lo sube: 15 s de luz de día con el sol bajo el suelo (activar a las 14:00 a 1x y desactivar a los 12 s). Si se desactiva con el sol por delante de la hora, espera en poniente 83–98 s con luz de día. Pulsar la opción repetidamente puede superar 3 destellos por segundo. Falta la regla de la desactivación y si la opción tiene enfriamiento.
4. **[PREGUNTA] Tope del sol con días cortos** (sexta y séptima revisión). El mínimo de 1,4°/s solo vale con un día de 240 s: el general es 15 × Σ / (`duracion_dia_real_s` × peso de la franja diurna más lenta), 5,5°/s con un día de 60 s. Falta una validación derivada o un rango que dependa de los datos de tiempo.
5. **[PREGUNTA] Luz a las 6:00 frente a `luz_minima_noche`** (sexta y séptima revisión). A las 6:00 empieza la rampa y la luz vale `luz_minima_noche`; con 0,02 «a las 6:00 el mundo ya se ve» no se cumple. Falta un suelo o una validación contra `hora_inicio_h`.
6. **[PREGUNTA] Curva de referencia y luz filtrada en la luz fija** (séptima revisión, qa-tester). Los criterios necesitan las horas de salida y puesta del sol y la relación hora-ángulo (propuesta del qa-tester: 06:45 y 19:30, puntos medios de las rampas). Durante el tránsito de la luz fija, ¿la luz pasa por el filtro? Con filtro, la desviación frente a la curva llega al 13–18 %.
7. **[PREGUNTA] Cómo se cuentan los destellos** (séptima revisión). Con pares solapados, a 100x y día de 60 s salen 3,3 por segundo (máximo 4 por ventana); con pares disjuntos, 1,67. La definición debe fijar uno. Y «10 % de su máximo»: ¿máximo global o de la ventana?
8. **[PREGUNTA] Presupuesto de coste** (séptima revisión, technical-artist). Un sol que gira impide cachear las sombras; con luz fija o con el sol quieto sí se podría. Falta el umbral de coste para el ADR de render.
