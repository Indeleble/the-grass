---
titulo: Tiempo de juego
sistema: partida/tiempo
estado: borrador
fecha: 2026-11-24
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - prototypes/duracion-del-dia/INFORME.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
---

# Tiempo de juego

## Resumen
El reloj y el calendario de la partida. Un día de 24 horas dura 4 minutos reales a 1x, con la noche acelerada y el trabajo algo reducido; una estación tiene 15 días y un año, 60. El jugador pausa o elige 1x, 5x o 25x, y hay pausa automática ante avisos críticos. Separa el reloj del día (lo que hacen los colonos) del reloj natural: con `factor_calendario`, un año de calendario vale un año natural para el agua, las plantas y la edad.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP` · Depende de: `Ninguno (débil: colonos/necesidades, interfaz/avisos, partida/opciones-y-mods)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §5 Mundo y escala, Tiempo: "Estaciones, años, generaciones. La duración del día y del año y las velocidades se deciden con un prototipo (D18)". Lo cierra la [PREGUNTA 1] de §10.
- §3 Bucle principal: las estaciones estructuran el trabajo del campo y el balance del agua, y el verano es la estación crítica (Estacional); la sucesión ecológica se mide en años de juego, no en días (Largo plazo); los colonos crecen, envejecen y mueren (Generacional).
- §6 Ciclo de vida, y D31 (el tiempo libre como eje de progreso), que exigen que el día del colono se pueda leer.
- Prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`, PROCEED, 2026-11-24): día de 4 min a 1x, estaciones de 15 días, noche acelerada, trabajo algo reducido y edad acoplada al calendario.

## Visión general
El tiempo es el reloj y el calendario de la partida. Cuenta horas, días, estaciones y años, decide cuánto tiempo real dura cada tramo del día, y deja al jugador pausar y cambiar la velocidad. Es una capa interna: los sistemas que avanzan por tick, por día, por estación o por año leen de él la fecha y reciben sus cambios de día, estación y año. Y es algo que el jugador ve: la luz del día, la estación en el paisaje y la rutina de los colonos.

Tiene dos escalas que deben convivir. A velocidad 1, el día de un colono se sigue de principio a fin: sale de casa, trabaja, come, tiene tiempo libre y vuelve. Las acciones pueden acortarse, y los tramos sin interés (la noche, parte del trabajo) pasan más rápido. A las velocidades altas pasan estaciones y años, para que se vean la sucesión ecológica, el balance del agua y las generaciones.

El jugador solo decide si el tiempo corre y a qué velocidad; todo lo demás es automático. Sin este subsistema no hay estaciones, ni verano crítico, ni generaciones.

## Fantasía del jugador
El jugador vive dos ritmos y elige cuál mira (elección del usuario, 2026-11-24).

A velocidad 1 se asoma a la vida de la colonia: ve a los colonos salir de casa al amanecer y echar a andar hacia el campo (el mejor momento del prototipo de D18), comer juntos y volver al anochecer. Es el momento de mirar.

A velocidad alta deja que el valle trabaje: pasan estaciones, el verano aprieta, la ribera se vuelve verde y los niños de la primera generación llegan a adultos. Es el momento de ver lo que sus decisiones han hecho.

Pilares: 5 (una comunidad de generaciones), 1 (procesos con tiempo) y el principio transversal (el estado del mundo se ve en el mundo).

## Diseño detallado
### Reglas
1. **Tiempo de mundo.** Un día de juego son 24 horas, es decir 86.400 s de mundo, sea cual sea su duración real. La hora del día va de 00:00 a 24:00.
2. **Calendario.** Un año tiene cuatro estaciones (primavera, verano, otoño, invierno) de `dias_por_estacion` días cada una. La fecha es (año, estación, día de la estación, hora). Los años se cuentan desde 1, sin límite.
3. **Inicio.** La partida empieza en el año 1, primavera, día 1, a las `hora_inicio_h` (la primavera la fija hidrología en su regla 16). Antes, durante la generación y el asentamiento del agua, el calendario está **detenido**: hidrología puede simular días de asentamiento sin que la fecha avance.
4. **Dos relojes** (elección del usuario, 2026-11-24).
   - El **reloj del día** mide el tiempo de mundo: lo que pasa dentro de un día (andar, trabajar, comer, dormir, el agua que corre, el caducado de la comida, la dieta de los últimos días).
   - El **reloj natural** mide los procesos lentos: balances del agua, crecimiento de plantas y cultivos, sucesión, suelo, edad y aprendizaje por años. Un día de juego equivale a `factor_calendario` días naturales (F2), de modo que un año de calendario equivale a un año natural.
   - Cada especificación dice qué reloj usa cada uno de sus procesos. Las tasas del reloj natural se escriben por día natural, con cifras reales y citables, y cambiar `dias_por_estacion` no cambia los balances anuales.
5. **Edad acoplada al calendario** (prototipo D18). La edad avanza un año por cada año de calendario, con el reloj natural. La edad es de `colonos/ciclo-de-vida`; tiempo solo le da el reloj.
6. **Ritmo del día por franjas** (elección del usuario, 2026-11-24).
   - Un día dura `duracion_dia_real_s` segundos reales a velocidad 1.
   - Ese tiempo se reparte entre franjas horarias fijas de `data/`, cada una con un peso (F1). Propuesta: la noche (22–6 h) con peso bajo, que casi no se ve; las dos jornadas de trabajo (7:30–12 y 13:30–17) con peso 0,6, algo reducidas; el resto con peso 1.
   - Las franjas dependen solo de la hora, no de lo que hagan los colonos. Se eligen para que coincidan con el horario por defecto que fije `colonos/necesidades`.
7. **Velocidades** (elección del usuario, 2026-11-24). Pausa, 1x, 5x y 25x. La velocidad divide el tiempo real que dura todo (F3): a 25x, todo dura 25 veces menos. Con los valores propuestos:
   - a 1x, un día dura 4 min y un año, 4 h;
   - a 25x, un año dura unos 10 min y una generación (de 0 a 16 años), unas 2,6 h.
8. **Pausa.** En pausa no avanza nada de la simulación. La cámara, la selección, la interfaz y las herramientas de trazado siguen funcionando (`interfaz/camara-y-controles`, regla 9; `interfaz/herramientas-de-trazado`, regla 8). Las órdenes dadas en pausa se aplican al reanudar.
9. **Pausa automática** (elección del usuario, 2026-11-24). Si la opción está activa (por defecto sí), cuando salta un aviso crítico el juego se pone en pausa. Qué avisos son críticos lo decide `interfaz/avisos`. Al reanudar, se vuelve a la velocidad que había antes. El jugador la desactiva en `partida/opciones-y-mods`.
10. **La velocidad no cambia el resultado.** Con la misma semilla y las mismas órdenes, la partida evoluciona igual a cualquier velocidad, con cualquier ritmo de franjas y con pausas en cualquier momento. La simulación avanza en pasos fijos de tiempo de mundo; la velocidad y las franjas solo cambian cuántos pasos se hacen por segundo real (→ ADR).
11. **Velocidad real limitada por el equipo.** Si el equipo no puede mantener la velocidad pedida (por ejemplo, de noche a 25x), el juego va más lento de lo pedido. Nunca se saltan pasos ni cambian los resultados, y la interfaz muestra que va más lento.
12. **Avisos de calendario.** Al cerrar cada día (a las 24:00), tiempo anuncia el cambio de día. Si coincide, en el mismo paso anuncia también el cambio de estación y el de año, siempre en ese orden: día, estación, año. Los sistemas con paso diario (hidrología F0, caminos) se enganchan al cambio de día.
13. **Lo que el jugador no puede hacer:** retroceder el tiempo, saltar a una fecha, o cambiar la duración del día o de las estaciones durante una partida. Estos dos últimos valores viven en `data/` y los mods pueden cambiarlos antes de empezar.

### Estados y transiciones
| Estado | Qué avanza | Pasa a |
|---|---|---|
| Detenido | Nada del calendario (solo el asentamiento del agua) | Corriendo a 1x, al terminar la generación y el asentamiento |
| Corriendo (1x, 5x o 25x) | Todo | Otra velocidad (orden del jugador); En pausa (orden del jugador); En pausa automática (aviso crítico con la opción activa) |
| En pausa | Nada de la simulación; la cámara y la interfaz, sí | Corriendo a la velocidad elegida, o a la anterior si solo se reanuda |
| En pausa automática | Igual que En pausa | Corriendo a la velocidad anterior (reanudar) o a otra (elegir velocidad); En pausa (pausar) |

### Interacción con otros sistemas
Las órdenes al tiempo (pausar, reanudar, cambiar de velocidad, pausa automática) son comandos; nadie escribe la fecha directamente.

| Sistema | Entra al tiempo | Sale del tiempo | Dueño |
|---|---|---|---|
| agua/hidrologia | Petición de reloj detenido durante el asentamiento | Fecha, estación, cambio de día, `factor_calendario` | Tiempo (calendario); hidrología (sus tasas y qué reloj usa) |
| mundo/clima | — | Estación, año, cambios de estación y año, `factor_calendario` | Tiempo (calendario); clima (tipo de año, lluvia) |
| mundo/suelo, ecologia/vegetacion, agricultura/cultivos | — | Reloj natural, estación | Tiempo (calendario); ellos (sus tasas) |
| colonos/necesidades | Horario por defecto (para elegir las franjas) | Hora del día, cambio de día | Necesidades (el horario); tiempo (las franjas) |
| colonos/ciclo-de-vida, colonos/atributos-y-habilidades | — | Reloj natural (edad y aprendizaje por años) | Ellos (la edad y el aprendizaje) |
| logistica/caminos | — | Cambio de día (sus procesos diarios) | Tiempo |
| interfaz/camara-y-controles | Acciones de pausa y velocidad (Espacio, 1, 2, 3) | — | Cámara y controles (teclas); tiempo (lo que hacen) |
| interfaz/herramientas-de-trazado | Comandos dados en pausa | Si está en pausa | Tiempo (el estado de pausa) |
| interfaz/avisos | Aviso crítico (comando de pausa automática) | — | Avisos (qué es crítico); tiempo (la pausa) |
| partida/opciones-y-mods | Opción de pausa automática; `data/` de los mods | — | Opciones |
| partida/guardado | — | Fecha, hora, estado y velocidad | Guardado |
| Presentación (luz, paisaje, interfaz) | — | Hora, estación, velocidad pedida y real | Tiempo (el dato) |

**Consecuencia para `agua/hidrologia` (en borrador):** su regla 17 y sus parámetros pasan a usar el reloj natural. Sus tasas por día se quedan como tasas por día natural (ET0, percolación, acuífero) y se multiplican por `factor_calendario`. Así `dias_por_estacion` = 15 no exige recalibrar a mano. Qué hace exactamente con el caudal del río (en m³/s, del reloj del día o del natural) lo decide hidrología. Se aplicará con `/propagate-design-change` cuando esta especificación esté escrita.

## Fórmulas

### F1. Segundos reales por hora de mundo

La fórmula `seg_por_hora` se define como:

`seg_por_hora(h) = duracion_dia_real_s × peso(h) / Σ_f (peso_f × horas_f)`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| duracion_dia_real_s | float | 60–900 | s reales | data/ | Lo que dura un día entero a 1x |
| peso(h) | float | 0,02–1 | — | data/ | Peso de la franja que contiene la hora h |
| peso_f, horas_f | float | 0,02–1; 0–24 | —; h | data/ | Peso y duración en horas de cada franja; las franjas cubren las 24 h sin solaparse |
| Σ_f (peso_f × horas_f) | float | 0,48–24 | h | calculado | Día ponderado |

**Rango de salida:** de unos 0,05 s (franja de peso 0,02 en un día de 60 s donde el resto pesa 1) a unos 1.875 s por hora de mundo (franja de peso 1 en un día de 900 s donde el resto pesa 0,02). Un peso de 0 haría que la franja pasase en tiempo cero, y unas franjas que no cubran el día dejarían horas sin definir; ambas cosas se rechazan al validar.

**Ejemplo (propuesta):** noche 8 h × 0,06 = 0,48; trabajo 8 h × 0,6 = 4,8; resto 8 h × 1 = 8; Σ = 13,28 h.
- Resto: 240 × 1 / 13,28 = 18,1 s por hora.
- Trabajo: 10,8 s por hora, unos 87 s por jornada.
- Noche: 1,08 s por hora, unos 9 s en total.
- Comprobación: 145 + 87 + 9 ≈ 240 s.

### F2. Factor de calendario

La fórmula `factor_calendario` se define como:

`factor_calendario = dias_anio_natural / (4 × dias_por_estacion)`

y de ella se derivan:
- `tasa_por_dia_de_juego = tasa_por_dia_natural × factor_calendario`
- `dias_naturales += dias_de_juego × factor_calendario`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias_anio_natural | float | 365,25 | días | constante universal | Duración del año real |
| dias_por_estacion | int | 5–90 | días | data/ | Días de juego por estación |
| tasa_por_dia_natural | float | según el sistema | unidad/día | data/ (de cada sistema) | Tasa real del proceso lento |

**Rango de salida:** de 1,01 (90 días por estación) a 18,3 (5 días). Con 0 días habría una división por cero, y por eso el mínimo es 5. Por encima de 91 el factor bajaría de 1, lo que no tiene sentido, y por eso el máximo es 90.

**Ejemplo:** 365,25 / (4 × 15) = 6,09. El ET0 de verano de hidrología (7 mm por día natural) aplica 42,6 mm por día de juego, y la estación suma lo mismo que 91 días reales.

### F3. Duración real a una velocidad

La fórmula `duracion_real_s` se define como:

`duracion_real_s = (dias × duracion_dia_real_s) / velocidad`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias | float | ≥ 0 | días de juego | calculado | Intervalo que se mide |
| velocidad | float | 1, 5, 25 | × | data/ (`velocidades`) | Multiplicador elegido. La pausa es un estado, no una velocidad 0 |

**Rango de salida:** de 0 a sin límite; crece con el intervalo.

**Ejemplo:** con 4 min por día y 15 días por estación:

| | 1x | 5x | 25x |
|---|---|---|---|
| Día | 4 min | 48 s | 9,6 s |
| Estación | 1 h | 12 min | 2,4 min |
| Año | 4 h | 48 min | 9,6 min |
| De 0 a 16 años | 64 h | 12,8 h | 2,6 h |
| Vida de 55 años | 220 h | 44 h | 8,8 h |

### F4. Pasos de simulación por segundo real

Sirve para la arquitectura y para la regla 11.

La fórmula `pasos_por_s` se define como:

`pasos_por_s = velocidad × 3600 / (paso_mundo_s × seg_por_hora(h))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| paso_mundo_s | float | lo fija el ADR | s de mundo | calculado (→ ADR) | Tiempo de mundo de un paso de simulación |

**Rango de salida:** crece con la velocidad y es máximo en la franja de peso más bajo.

**Ejemplo** (con un paso de 60 s de mundo, solo para ilustrar): a 25x, de día 25 × 3600 / (60 × 18,1) = 83 pasos/s; de noche, 1.389 pasos/s. Es 17 veces más. **La noche a 25x es el caso más caro**, y por eso existe la regla 11.

## Casos límite
1. **Si salta un aviso crítico con el juego ya en pausa (manual o automática):** el estado no cambia. El aviso se muestra igual.
2. **Si saltan varios avisos críticos en el mismo paso:** una sola pausa automática; se muestran todos.
3. **Si el jugador cambia de velocidad a mitad de un paso:** el paso termina igual y la nueva velocidad se aplica a los siguientes. El resultado no cambia (regla 10).
4. **Si en el mismo paso cambian el día, la estación y el año:** se anuncian en el orden día, estación, año (regla 12). Los sistemas diarios cierran su día antes de que clima vea la estación nueva.
5. **Si se pausa justo al cruzar las 24:00:** un paso no se parte. Si el paso que cruza la medianoche ya empezó, se completa y el cambio de día queda anunciado antes de pausar.
6. **Si el equipo no mantiene la velocidad pedida, aunque sea 1x:** se aplica la regla 11. El juego va más lento, sin saltar pasos, y la interfaz muestra la velocidad real.
7. **Si una franja cruza la medianoche (la noche, de 22 a 6):** es válida. Al validar, las franjas se recorren cíclicamente y deben sumar exactamente 24 h sin solaparse. Si no, se rechazan con un mensaje que nombra la franja.
8. **Si los colonos tienen tiempo libre dentro de una franja de trabajo** (por ejemplo, cuando D31 reduce sus horas de trabajo): ese ocio pasa al ritmo de la franja (0,6). Se acepta, porque las franjas dependen solo de la hora (regla 6). [PREGUNTA] Se revisa al especificar `colonos/necesidades`: ajustar las franjas en `data/` o aceptar el efecto.
9. **Si se carga una partida guardada:** se carga en pausa, con la fecha y la hora guardadas. Al reanudar va a 1x (propuesta aceptada por el usuario, 2026-11-24).
10. **Si un mod cambia `dias_por_estacion`, `duracion_dia_real_s` o las franjas:** solo afecta a las partidas nuevas. La partida guarda su calendario y, al cargarla, manda el calendario guardado (regla 13; propuesta aceptada por el usuario, 2026-11-24).
11. **Si la partida dura muchísimo (años de 4 o 5 cifras):** el calendario no tiene límite. El tipo del contador es del ADR.
12. **Durante el asentamiento (estado Detenido):** la fecha y la hora se quedan en el año 1, primavera, día 1, a `hora_inicio_h`. Hidrología simula sus días sin anunciar cambios de día al resto.
13. **Si `hora_inicio_h` cae de noche:** no se permite. Su rango es de 5 a 10 h, para que la partida empiece con luz y se vea a los colonos echar a andar.
14. **Si alguien juega siempre a 25x:** no se rompe nada. Los colonos y el valle evolucionan igual (regla 10), y la pausa automática le avisa de lo crítico. Es una forma legítima de jugar.

## Dependencias

**De qué depende tiempo**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| Ninguno (fuerte) | — | Tiempo es de la capa Base: funciona solo | — |
| colonos/necesidades | Débil | Su horario por defecto sirve para elegir las franjas (regla 6) | Sin especificación; hasta entonces, las franjas propuestas en `data/` |
| interfaz/avisos | Débil | Aviso crítico, que dispara la pausa automática (regla 9) | Sin especificación; sin avisos, no hay pausa automática |
| partida/opciones-y-mods | Débil | Opción de pausa automática (activa por defecto) | Sin especificación |

**Qué depende de tiempo**

| Subsistema | Tipo | Qué usa | Lo lista en su especificación |
|---|---|---|---|
| agua/hidrologia | Fuerte | Fecha, estación, cambio de día, reloj detenido, `factor_calendario` | Sí. **Hay que actualizar su regla 17 y `dias_por_estacion`** |
| mundo/clima | Fuerte | Estación, año, `factor_calendario` | Sin especificación |
| mundo/suelo, ecologia/vegetacion, agricultura/cultivos | Fuerte | Reloj natural, estación | Sin especificación |
| colonos/necesidades | Fuerte | Hora del día, cambio de día | Sin especificación |
| colonos/ciclo-de-vida, colonos/atributos-y-habilidades | Fuerte | Reloj natural | Sin especificación |
| logistica/caminos | Fuerte | Cambio de día (uso, sendero, barro) | **No lo lista** |
| interfaz/camara-y-controles | Débil | Acciones de pausa y velocidades (Espacio, 1, 2, 3) | Sí |
| interfaz/herramientas-de-trazado | Débil | Estado de pausa (trazar en pausa) | **No lo lista** |
| partida/guardado | Fuerte | Fecha, hora, estado y calendario de la partida | Sin especificación |
| Presentación (luz del día, paisaje estacional, reloj en pantalla) | Fuerte | Hora, estación, velocidad pedida y real | — |

## Parámetros (van a data/)

Valores de partida del prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`), salvo el peso del trabajo, que es una propuesta.

Validación al arrancar:
- las franjas cubren las 24 h sin solaparse (recorridas cíclicamente);
- cada peso está entre 0,02 y 1;
- `velocidades` tiene exactamente 3 valores (uno por tecla, según `interfaz/camara-y-controles`), estrictamente crecientes, y el primero es 1;
- las restricciones de hidrología que usan `dias_por_estacion` (`dias_pico_crecida` y `tormentas_por_estacion` no pueden pasar de él) se mantienen.

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `duracion_dia_real_s` | 240 | 60–900 | A 1x el día se hace lento; los años no avanzan ni a 25x | No da tiempo a leer el día del colono (rompe la fantasía) | F1, F3; prototipo D18 |
| `dias_por_estacion` | 15 | 5–90 | Años muy largos; las generaciones no se ven | Estaciones que pasan sin notarse; `factor_calendario` alto (tasas diarias grandes) | F2, F3; hidrología (sus restricciones); clima |
| `franjas_dia` (inicio_h, fin_h, peso) | noche 22–6: 0,06 · 6–7:30: 1 · trabajo 7:30–12: 0,6 · 12–13:30: 1 · trabajo 13:30–17: 0,6 · 17–22: 1 | peso 0,02–1 | (peso 1 en todo) Noches largas sin nada que ver | La franja pasa sin verse; más pasos por segundo (F4) | F1, F4; necesidades (horario) |
| `velocidades` | 1 · 5 · 25 | de 1 a 100, 3 valores | Coste por paso (F4, regla 11) | Las generaciones no se ven en una partida | F3, F4; cámara y controles |
| `hora_inicio_h` | 6 | 5–10 | Se pierde el primer amanecer | Empieza de noche | Regla 3, caso 13 |
| `pausa_automatica_por_defecto` | sí | sí / no | — | — | Regla 9; opciones |

**Parámetros de otros que cambian:** `dias_por_estacion` pasa de hidrología a tiempo. Hidrología lo enlazará en lugar de definirlo, y sus tasas pasarán a ser por día natural (F2).

**Para los modders:** todos son razonables de cambiar, por ejemplo días más largos o años más cortos. Según el caso 10, solo afectan a las partidas nuevas.

## Requisitos visuales y sonoros

Mientras se use greybox, esto describe qué debe leerse, no el arte final. La vista lee del tiempo la hora, la estación, la velocidad pedida y la real, y si está en pausa.

- **Ciclo de luz.** La luz sigue la hora: amanecer y anochecer graduales, y una noche más oscura pero legible. Los colonos, el agua y los estados críticos se distinguen de noche (principio transversal: ningún estado crítico se oculta). La curva de luz es un dato de presentación.
- **Velocidades altas.** A 25x, la noche dura menos de medio segundo real. Para que no parpadee, a velocidades mayores que 1x el cambio de luz se suaviza: la noche se ve como un oscurecimiento breve y leve. Es una medida de comodidad y de accesibilidad (fotosensibilidad).
- **Estación.** El paisaje cambia con la estación (suelo, vegetación, cultivos, caudal). El dato es de tiempo, pero cómo se ve lo deciden suelo, vegetación, cultivos e hidrología en sus especificaciones.
- **Pausa.** El mundo se queda quieto y se nota que está en pausa (por ejemplo, un velo leve o un marco). La cámara se sigue moviendo.
- **Sonido.** El ambiente sigue la hora y la estación: aves al amanecer, insectos de noche, viento en invierno. Lo especifica el sound-designer en audio. En pausa, el ambiente se atenúa. El cambio de estación puede llevar una señal sonora suave que nunca interrumpa.
- **Coste.** El ciclo de luz es una variación continua de la iluminación global, sin coste por objeto.

## Requisitos de interfaz
- **Reloj y calendario siempre visibles:** año, estación, día de la estación ("día 3/15") y hora.
- **Controles de velocidad:** botones de pausa, 1x, 5x y 25x, con el activo marcado, y sus teclas (Espacio, 1, 2, 3; `interfaz/camara-y-controles`).
- **Velocidad real:** si el juego va más lento de lo pedido (regla 11), se indica junto a los controles.
- **Pausa automática:** el indicador de pausa dice qué aviso la causó y lleva a él. Reanudar vuelve a la velocidad anterior.
- **Opciones:** la casilla de pausa automática en `partida/opciones-y-mods`.

📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia | Regla 16 (inicio en primavera, asentamiento con calendario detenido); regla 17 (86.400 s por día, mismo resultado a cualquier velocidad); F0 (paso diario); `dias_por_estacion` y sus restricciones; ET0 de verano (ejemplo de F2) | Reglas 3, 4, 10 y 12; F2; Parámetros |
| interfaz/camara-y-controles (aprobada) | Regla 9 (cámara en pausa); Espacio y las teclas 1, 2 y 3 | Reglas 7 y 8; Interfaz |
| interfaz/herramientas-de-trazado | Regla 8 (trazar en pausa) | Regla 8 |
| logistica/caminos | Procesos una vez por día de juego | Regla 12 |
| prototypes/duracion-del-dia/INFORME.md | Valores de partida y decisiones del prototipo de D18 | Origen; reglas 5 a 7; Parámetros |

## Pendiente de arquitectura (→ ADR)
- **Paso fijo de simulación:** cuánto tiempo de mundo avanza cada paso (`paso_mundo_s`) y cómo la velocidad y las franjas se traducen en pasos por segundo real (F4). La partida debe dar el mismo resultado a cualquier velocidad y con pausas en cualquier momento (regla 10).
- **Cuando el equipo no llega (regla 11):** presupuesto por fotograma, cálculo de la velocidad real y coste de la noche a 25x (F4, unas 17 veces el de día).
- **Representación del tiempo:** contador del calendario sin límite práctico (caso 11) y aritmética del tiempo sin errores acumulados de coma flotante, para el determinismo.
- **Repetición:** si la pausa y la velocidad entran en el flujo de comandos de la repetición o se quedan fuera, ya que no cambian el resultado. En qué paso se aplican los comandos dados en pausa (lo comparte con `interfaz/herramientas-de-trazado`).
- **Vista:** interpolación entre pasos a cualquier velocidad, y luz suavizada a velocidades altas.
- **Guardado:** el calendario de la partida se guarda con ella y manda al cargar (caso 10).

## Preguntas abiertas
1. **[PREGUNTA] Ocio dentro de una franja de trabajo** (Casos límite, 8). Cuando D31 reduzca las horas de trabajo, el ocio que caiga en una franja de trabajo pasará al ritmo de esa franja. Opciones: ajustar las franjas en `data/` o aceptar el efecto. Se decide al especificar `colonos/necesidades`.

**Acción pendiente (no es una pregunta):** actualizar `agua/hidrologia`. Su regla 17 pasa a usar el reloj natural, sus tasas pasan a ser por día natural multiplicadas por `factor_calendario`, y `dias_por_estacion` (ahora 15) pasa a enlazarse desde tiempo. También hay que añadir `partida/tiempo` a las dependencias de `logistica/caminos` y de `interfaz/herramientas-de-trazado`.
