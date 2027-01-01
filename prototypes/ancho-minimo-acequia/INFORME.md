<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN. Nada de esto entra en src/. -->
# Prototipo: dibujar acequias de 0,2 a 1 m

2027-01-01 · sesión `r1295-042`, sin usuario delante · historia [obras 042](../../production/stories/obras-hidraulicas/historia-042-prototipo-del-dibujo-de-02-m.md) · sobre el código de `650546242`

## Pregunta
¿Se puede dibujar bien una acequia de 0,2 m sin gastar más memoria? Los criterios se fijaron en la historia, antes de medir.

## Veredicto: PROCEED, decidido por el usuario el 2027-01-01
Con la variante «A con dirección». Las puntas rectas y las paredes casi verticales se aceptan; se pueden mirar más adelante.

- **Sí se puede, con la misma memoria (8 bytes por muestra, cada 0,25 m).** El borde se desvía 13 mm como mucho.
- **La opción A tal como estaba escrita falla.** En puntas y uniones el signo cambia entre muestras y salen espolones de hasta 1 m.
- **La variante «A con dirección» lo arregla.** En vez del hondo, cada muestra guarda hacia dónde va el eje, así que describe un trozo recto de acequia. Los trozos de acequias distintas se unen, nunca se promedian. La opción C no ha hecho falta y no se ha probado.
- **Dos condiciones:** la GPU cabe por poco (2,45 de 2,5 ms) y de lejos con la cámara baja las finas siguen saliendo a trozos (017j).

## Qué mirar
| Captura | Qué enseña |
|---|---|
| [1](capturas/1-rectas-y-arcos-10m.jpg) | Rectas y arcos: hoy, A literal y A con dirección |
| [2](capturas/2-uniones-10m.jpg) | T, cruces, Y y dos juntas; los espolones de la A literal |
| [3](capturas/3-puntas-4m.jpg) | Puntas de cerca |
| [4](capturas/4-camara-alta-40m.jpg) | A 40 m desde arriba |
| [5](capturas/5-camara-baja.jpg) | Cámara baja, a 10 y 40 m |
| [6](capturas/6-comparada-con-la-017e.jpg) | Las de 0,5 y 1 m de la 017e, hoy y con el cambio |

![Uniones](capturas/2-uniones-10m.jpg)

## Resultados
| Criterio | A con dirección | ¿Cumple? |
|---|---|---|
| Sin cortes ni dientes a 10 y 40 m, cámara alta y baja | A 10 m, sin cortes en ninguna. A 40 m desde arriba, continuas. **A 40 m con cámara baja, las de 0,2 y 0,3 m salen a puntos:** ocupan menos de un píxel | En parte (017j) |
| Borde ≤ 3 cm del teórico | Rectas y uniones, ≤ 2 mm; arcos de 2 m, 13 mm. 0 píxeles a más de 3 cm en 22 zonas. A literal: hasta 1.064 mm. Hoy: hasta 402 mm ([datos](resultados/borde.txt)) | Sí |
| Rehacer una tesela ≤ 2 ms | 0,84 ms la peor, con la subida ([datos](resultados/cpu.txt)) | Sí |
| Terreno ≤ 2,5 ms de GPU | 2,45 ms la peor; tabla siguiente | Sí, muy justo |
| De 0,5 y 1 m, nada peor que en la 017e | Igual o mejor a la vista: desaparece el borde moteado de la de 0,5 m a 20° (captura 6) | Sí, a falta del usuario |

**GPU** (RTX 4070 portátil, 1920 × 1080, mediana de 3 pasadas de 150 fotogramas, con sombras; [datos](resultados/gpu.txt)):

| Vista | Hoy | A con dirección |
|---|---|---|
| 150 m, sin zanjas | 0,68 | 0,73 |
| 150 m, zanjas | 1,04 | 1,05 |
| Junto al cruce (la peor de la 017a) | 2,37 | **2,45** |
| A ras | 1,55 | 1,61 |
| Acequias de 0,5 y 1 m cada 4 m: a 40 m / a 10 m / a ras | 1,42 / 1,67 / 1,45 | 1,99 / 2,44 / 2,19 |
| Uniones de la ficha, a 10 m | 1,75 | 2,04 |
| Acequias de 0,2 y 0,3 m y 1 m de hondo, cada 4 m: a 40 m / a 10 m / a ras | — | 1,91 / 2,02 / 1,95 ([datos](resultados/gpu-densas-02-y-03-hondo-1m.txt)) |

**Cómo se ha medido:**
- **Otra sesión compilaba durante el trabajo,** así que la GPU y la CPU se midieron sin la máquina en reposo. No se registró si había una compilación en cada pasada; entre pasadas varían 0,08 ms como mucho. Hay que repetirlas en reposo.
- El borde se mide en una captura cenital sin perspectiva (4,6 a 15,7 mm por píxel), píxel a píxel, contra la distancia exacta al trazo. Con cámara inclinada no se ha medido, solo mirado.
- «Hoy» usa el campo y la lectura de la 017e; comparte con la variante una sola lectura de entrada por píxel, que el juego hace dos veces en las sombras.
- La CPU es código de prototipo optimizado y de un solo hilo; sin optimizar no se ha medido.

## Cómo funciona la variante
| Canal (16 bits) | Qué guarda |
|---|---|
| 1 | Distancia al eje con signo, en 0,1 mm |
| 2 | Dirección del eje (14 bits) y turno de la acequia, de 0 a 3 (2 bits) |
| 3 | Ancho en cm (7 bits), si la punta sigue en otra acequia (1) y cuánto falta para la punta (8) |
| 4 | Solera, en 0,5 mm sobre la más baja de la tesela (esa base va en la tabla de teselas) |

- **Uniones:** las acequias cercanas reciben turnos distintos y las muestras se reparten en grupos de 2 × 2. Así cada casilla conoce hasta cuatro acequias y ninguna se pierde.
- **El hondo no hace falta en el campo:** el talud va de la solera al terreno, que el sombreador ya conoce. Por eso el borde cae siempre en el ancho pedido. Hoy, con 1 m de hondo, una acequia se dibuja hasta 35 cm más ancha por cada lado.
- **Coste:** el primer intento daba 2,78 ms junto al cruce, donde no hay acequias. Bajó a 2,45 con un recorrido aparte para las teselas sin acequias y sin leerlas en las paredes de las zanjas.

## Límites y lo que no se ha probado
- Más de cuatro acequias a menos de unos 0,7 m entre sí: alguna puede salir mal dibujada.
- Un trazo con esquinas vivas (los del juego son curvos), la cinta de agua, y el valle con hierba y caminos.
- El recuento de píxeles sin dibujar (`--dug-gaps` de la 017e) y las sombras en laderas.
- En terreno quebrado, la acequia se corta donde el suelo baja de la solera, igual que hoy.

## Preguntas para el usuario
1. **¿PROCEED con «A con dirección»?** Sí (usuario, 2027-01-01).
2. `[PREGUNTA: aplicada la recomendada: se acepta y se arregla en la 017j]` ¿Valen a puntos las finas a 40 m con la cámara baja?
3. ¿Talud casi vertical en las estrechas y hondas? Con 0,2 m de ancho, el pie entra 6 cm por lado. Se acepta (usuario, 2027-01-01), igual que las puntas rectas.

## Repetirlo
Desde `godot/`: copiar `src/Game/addons/terrain_3d` a `addons/`, `dotnet build -m:1`, importar con `--headless --import` y `sh ../scripts/correr.sh <capturas|borde|cpu|gpu> "0 1 2"` (0 hoy, 1 A literal, 2 A con dirección). Las hojas, con `scripts/hoja.py`.

## Destino
Historias en `production/stories/obras-hidraulicas/`. PROCEED dado el 2027-01-01. Las fichas 043, 045 y 017j ya existen, pero 043 y 045 están escritas para la A literal: la principal tiene que ajustarlas.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| AM1 | Campo con distancia al eje, dirección, turno, ancho, punta y solera: cuatro enteros de 16 bits cada 0,25 m | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5; nota propuesta, sin escribir | obras-hidraulicas | 043, 045 | A |
| AM2 | Turnos de 0 a 3 entre acequias cercanas, repartidos en 2 × 2 | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 | obras-hidraulicas | 043 | A |
| AM3 | El hondo elegido no se publica para el dibujo: sobra ese criterio de la 043 | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 | obras-hidraulicas | 043 | A |
| AM4 | El talud va de la solera al terreno; sustituye a la pendiente fija de 2 (`ditch_bank_slope_ratio`) | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 | obras-hidraulicas | 045 | A |
| AM5 | Para `data/`: pie `mín(0,15 m, 0,3 × ancho)` y avance del rayo de un cuarto del ancho | `docs/40-decisiones/adr-0017-render-del-terreno.md` D5 | obras-hidraulicas | 043, 045 | A |
| AM6 | Un ramal entra en la otra acequia como mucho el radio de esta, para no asomar por el otro lado | `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md`, «Requisitos visuales y sonoros» | obras-hidraulicas | 043 | A |
| AM7 | Recorrido aparte donde no hay acequias; toca `terrain_surface.gdshader`, así que la 045 pasa de 5 archivos y se parte (045a) | `docs/40-decisiones/adr-0017-render-del-terreno.md`, criterio de validación 3 | obras-hidraulicas | 045 | A |
| AM8 | Repetir la GPU en reposo y en el valle: el margen es de 0,05 ms | `docs/40-decisiones/adr-0017-render-del-terreno.md`, criterio de validación 3 | obras-hidraulicas | 045 | A |
| AM9 | Las finas a puntos a 40 m con la cámara baja | `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md`, «Requisitos visuales y sonoros» | obras-hidraulicas | 017j | A |
| AM12 | Puntas rectas y paredes casi verticales aceptadas (usuario, 2027-01-01); se pueden mirar más adelante | `docs/10-sistemas/agua/obras-hidraulicas/especificacion.md`, «Requisitos visuales y sonoros» | obras-hidraulicas | 043, 045 | A |
| AM10 | A literal (con el hondo) | — | obras-hidraulicas | — | D — motivo: espolones de hasta 1 m en puntas y uniones |
| AM11 | C, muestra de 0,125 m; y D, sin relieve | — | obras-hidraulicas | — | D — motivo: no hacen falta; C sin probar |
