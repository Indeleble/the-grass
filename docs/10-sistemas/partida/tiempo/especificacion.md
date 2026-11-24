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
  - docs/10-sistemas/partida/tiempo/revisiones.md
---

# Tiempo de juego

## Resumen
El reloj y el calendario de la partida. Un día de 24 horas dura 4 minutos reales a 1x; a 1x la noche pasa rápido y el trabajo algo más deprisa. Una estación tiene 15 días y un año, 60. El jugador pausa o elige 1x, 5x o 50x, y hay pausa automática cuando aparece un aviso crítico nuevo. Separa el reloj del día (lo que hacen los colonos) del reloj natural (los procesos lentos) y de los eventos: con `factor_calendario`, un año de calendario vale un año natural para las tasas del agua, las plantas y la edad.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP` · Depende de: `Ninguno (débil: colonos/necesidades, interfaz/avisos, partida/opciones-y-mods)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §5 Mundo y escala, Tiempo (D18): "Un día de juego dura 4 minutos reales a velocidad 1 […]; una estación tiene 15 días y un año, 60. Hay pausa y tres velocidades (1x, 5x y 50x)". La pregunta 1 de §10 la cerró el usuario el 2026-11-24.
- §3 Bucle principal: las estaciones estructuran el trabajo del campo y el balance del agua, y el verano es la estación crítica (Estacional); la sucesión ecológica se mide en años de juego, no en días (Largo plazo); los colonos crecen, envejecen y mueren (Generacional).
- §6 Ciclo de vida, y D31 (el tiempo libre como eje de progreso), que exigen que el día del colono se pueda leer.
- Prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`, PROCEED, 2026-11-24): día de 4 min a 1x, estaciones de 15 días, noche acelerada, trabajo algo reducido, edad acoplada al calendario y velocidades del orden de 50x para ver generaciones.

## Visión general
El tiempo es el reloj y el calendario de la partida. Cuenta horas, días, estaciones y años, decide cuánto tiempo real dura cada tramo del día, y deja al jugador pausar y cambiar la velocidad. Es una capa interna: los sistemas que avanzan por paso, por día, por estación o por año leen de él la fecha y reciben sus cambios de día, estación y año. Y es algo que el jugador ve: la luz del día, la estación en el paisaje y la rutina de los colonos.

Tiene dos escalas que deben convivir. A velocidad 1, el día de un colono se sigue de principio a fin: sale de casa, trabaja, come, tiene tiempo libre y vuelve. Los tramos sin interés (la noche, parte del trabajo) pasan más rápido. A las velocidades altas el día corre uniforme y pasan estaciones y años, para que se vean la sucesión ecológica, el balance del agua y las generaciones.

El jugador solo decide si el tiempo corre y a qué velocidad; todo lo demás es automático. Sin este subsistema no hay estaciones, ni verano crítico, ni generaciones.

## Fantasía del jugador
El jugador vive dos ritmos y elige cuál mira (elección del usuario, 2026-11-24).

A velocidad 1 se asoma a la vida de la colonia: ve a los colonos salir de casa al amanecer y echar a andar hacia el campo (el mejor momento del prototipo de D18), comer juntos y volver al anochecer. Es el momento de mirar.

A velocidad alta deja que el valle trabaje: pasan estaciones, el verano aprieta, la ribera se vuelve verde y los niños de la primera generación llegan a adultos. Es el momento de ver lo que sus decisiones han hecho.

Pilares: 5 (una comunidad de generaciones), 1 (procesos con tiempo) y el principio transversal (el estado del mundo se ve en el mundo).

## Diseño detallado
### Reglas
1. **Tiempo de mundo.** Un día de juego son 24 horas, es decir 86.400 s de mundo, sea cual sea su duración real. La hora del día va de las 00:00 hasta justo antes de las 24:00; las 24:00 son ya las 00:00 del día siguiente.
2. **Calendario.** Un año tiene cuatro estaciones (primavera, verano, otoño, invierno) de `dias_por_estacion` días cada una. La fecha es (año, estación, día de la estación, hora). Los años se cuentan desde 1, sin límite. La duración del día y de la noche no cambia con la estación: es una simplificación de esta versión, fuera del MVP (revisión del 2026-11-24).
3. **Inicio.** La partida empieza en el año 1, primavera, día 1, a las `hora_inicio_h`. Que empiece en primavera lo fija hidrología (su regla 16); la hora, tiempo.
   - Antes, durante la generación y el asentamiento del agua, el calendario está **detenido** (estado Detenido): la fecha, la hora, el contador de días naturales y la edad no avanzan. Las tasas lentas del asentamiento sí usan ya `factor_calendario`, para que el agua asentada sea la del mismo régimen que la partida (decisión del usuario, 2026-11-24).
   - Al terminar, la partida queda **En pausa** y el jugador la pone en marcha (elección del usuario, 2026-11-24).
   - El primer día es más corto: de `hora_inicio_h` a las 24:00. Como el contador de días naturales avanza por paso (F2), ese día aplica (24 − `hora_inicio_h`) / 24 días de juego de tasas lentas y de edad: 0,75 × 6,0875 = 4,57 días naturales si empieza a las 6:00 (decisión del usuario, 2026-11-24). Por eso el año 1 suma 365,25 − 0,25 × 6,0875 = 363,73 días naturales, y los demás, 365,25.
   - Los eventos de ese día caen enteros (una tormenta lleva su lámina completa). El pico de crecida nunca empieza el día 1, porque entra en m³/s durante días de juego y en un día parcial no entraría entero (decisión del usuario, 2026-11-24; hidrología, regla 3).
4. **Tres clases de procesos** (elección del usuario, 2026-11-24). Cada especificación dice a qué clase pertenece cada uno de sus procesos y parámetros.
   - **Reloj del día.** Lo que pasa dentro de un día, en tiempo de mundo y sin escalar: andar, trabajar, comer, dormir, el caducado de la comida, la dieta de los últimos días, y el movimiento del agua superficial.
   - **Tasas lentas (reloj natural).** Procesos continuos y lentos: evaporación (ET0), percolación, humedad lateral, acuífero, volumen del río que entra al valle, crecimiento de plantas y cultivos, sucesión, suelo, edad y aprendizaje por años. Se escriben por día natural, con cifras reales y citables, y se aplican multiplicadas por `factor_calendario` (F2): un día de juego equivale a `factor_calendario` días naturales, y un año de calendario, a un año natural.
     - Tiempo da el contador de días naturales, que avanza con cada paso de simulación. Cada sistema aplica sus tasas lentas con su propia cadencia: hidrología, una vez por día de juego, en su paso diario (su F0). Un **paso diario** aplica, por tanto, `factor_calendario` días naturales de golpe; un **paso de simulación**, solo los segundos de mundo que avanza.
   - **Eventos (día de juego).** Cosas que ocurren unas veces por estación o duran unos días. No se escalan: ni su número, ni su duración, ni su cantidad. Su número por estación lo fija su especificación.
     - Las tormentas: cada una es un día de juego con su lámina.
     - El pico de crecida: un volumen de agua propio, en cifras reales, que entra durante `dias_pico_crecida` días de juego. No es un multiplicador del caudal escalado (decisión del usuario, 2026-11-24; su calibración es de hidrología y del spike R-04).
   - **Invariante, por proceso.** Con el mismo forzamiento, el total de una estación de cada tasa lenta aplicada en pasos diarios no se aparta del de la referencia en más de `tolerancia_balance_frac` × máx(|total de referencia|, piso absoluto).
     - **Referencia** (decisión del usuario, 2026-11-24): la misma tasa integrada en subpasos tan finos que partirlos por la mitad cambia el total menos de `tolerancia_balance_frac` / 10. Es la solución convergida, no un esquema concreto: no depende de que los días naturales de un día de juego sean enteros.
     - **Mismo forzamiento:** la misma entrada, y las tormentas en los mismos días. Una tormenta de fracción f de la estación cae en el día de juego ⌊f × `dias_por_estacion`⌋ + 1, calculado con enteros, y la referencia la aplica entera en el instante en que empieza ese día. Es la regla para comparar calendarios distintos; en una partida, hidrología sortea los días de las tormentas con la semilla (su regla 4).
     - El piso absoluto lo fija cada sistema para su magnitud (hidrología, en mm por celda). Cómo lo consigue el juego (solución exacta, subpasos u otra) es de arquitectura (→ ADR).
   - **El valle entero no es invariante.** El agua superficial va con el reloj del día, así que su área mojada y lo que evapora o pierde por el lecho cambian con el caudal por día de juego. Cuánto cambia el valle con `dias_por_estacion` lo mide el spike R-04.
   - El riego, el acarreo de agua y el consumo de los colonos van con el reloj del día, mientras que la demanda de agua de las plantas es una tasa lenta. Cuánto puede mover un colono frente a lo que pide un cultivo es la [PREGUNTA 2].
5. **Edad acoplada al calendario** (prototipo D18). La edad avanza con el contador de días naturales (regla 3, F2): un año por cada año de calendario a partir del año 2. El año 1 es más corto por el primer día parcial, así que la edad va siempre esa parte por detrás del calendario: 0,25 días de juego (1,52 días naturales) si la partida empieza a las 6:00. La edad es de `colonos/ciclo-de-vida`; tiempo solo le da el reloj.
6. **Ritmo del día por franjas, solo a 1x** (elección del usuario, 2026-11-24).
   - Un día dura `duracion_dia_real_s` segundos reales a velocidad 1.
   - A velocidad 1, ese tiempo se reparte entre franjas horarias fijas de `data/`, cada una con un peso (F1). Propuesta: la noche (22–6 h) con peso bajo, que casi no se ve; las dos jornadas de trabajo (7:30–12 y 13:30–17) con peso 0,6, algo reducidas; el resto con peso 1.
   - A las demás velocidades no hay franjas: todas las horas duran lo mismo. Así se abarata la noche a velocidad alta (F4) y la luz no parpadea (requisitos visuales).
   - Las franjas dependen solo de la hora, no de lo que hagan los colonos, y ninguna regla de la simulación las lee: solo cambian cuántos pasos se hacen por segundo real. Se eligen para que coincidan con el horario por defecto que fije `colonos/necesidades`.
   - Cada franja es un intervalo [inicio, fin): contiene su hora de inicio y no la de fin. Sus límites son múltiplos de `paso_mundo_s`, así que un paso nunca cruza el límite de una franja y pertenece a la franja de su hora de inicio.
7. **Velocidades** (elección del usuario, 2026-11-24). Pausa y tres velocidades, 1x, 5x y 50x, una por tecla (`interfaz/camara-y-controles`). Espacio alterna: en Corriendo pausa, y En pausa o En pausa automática reanuda a la velocidad elegida; en Detenido no hace nada. Las teclas de tiempo actúan al pulsarse, no con la repetición de tecla. La velocidad divide el tiempo real que dura un día entero (F3). Con los valores propuestos:
   - a 1x, un día dura 4 min y un año, 4 h;
   - a 50x, un año dura 4,8 min, una generación (de 0 a 16 años) unas 1,3 h, un bosque maduro (20 años) 1,6 h y tres generaciones (unos 50 años), unas 4 h.
   Es lo que pedía el prototipo para que las generaciones (pilar 5) y la sucesión (pilar 1) se vean en una partida.
8. **Pausa.** En pausa no avanza nada de la simulación. La cámara, la selección, la interfaz y las herramientas de trazado siguen funcionando (`interfaz/camara-y-controles`, regla 9; `interfaz/herramientas-de-trazado`, regla 8). Las órdenes dadas en pausa se aplican en el primer paso tras reanudar, en el orden en que se dieron; hasta entonces están **en cola** y la vista las marca así (con `interfaz/herramientas-de-trazado`). "En cola" es una orden ya dada; un plano que aún no se ha confirmado no lo es.
   - Hasta reanudar, el jugador puede retirar una orden en cola (decisión del usuario, 2026-11-24; `interfaz/herramientas-de-trazado`, regla 8). Las demás conservan su orden.
   - Al guardar en pausa, las órdenes en cola se guardan con la partida y, al cargarla, siguen en cola: se aplican en el primer paso tras reanudar (decisión del usuario, 2026-11-24).
9. **Pausa automática** (elección del usuario, 2026-11-24). Si la opción está activa (por defecto sí), el juego se pone en pausa cuando **aparece** un aviso crítico nuevo. Qué avisos son críticos lo decide `interfaz/avisos`.
   - Salta por aparición, identificada por el aviso: un aviso que sigue activo no vuelve a pausar. Solo vuelve a pausar si se resuelve y aparece de nuevo.
   - **Sin bucles** (decisión del usuario, 2026-11-24). `interfaz/avisos` debe dar histéresis a sus avisos críticos, para que un valor que oscila en torno a su umbral no los haga aparecer y desaparecer cada día. Además, un aviso que reaparece menos de `enfriamiento_pausa_auto_dias` días de juego después de la última pausa automática que causó no vuelve a pausar; se muestra igual. A los `enfriamiento_pausa_auto_dias` días justos ya pausa. Ese valor se ajusta con un prototipo.
   - El enfriamiento es de cada aviso, por su identificador: un aviso distinto pausa siempre. Solo lo abre una pausa automática que de verdad ocurre; si en el mismo paso gana Pausar (Estados), no se abre. Es un dato de la presentación: no se guarda, y al cargar no hay ninguno abierto.
   - La pausa se aplica al terminar el paso en que apareció el aviso: después de ese paso no se ejecuta ninguno más, aunque el fotograma tuviera más previstos.
   - **Guarda contra el reflejo** (decisión del usuario, 2026-11-24). Durante `guarda_reanudar_tras_pausa_auto_ms` reales desde que empieza la pausa automática, Espacio y las teclas de velocidad no reanudan; el indicador lo señala. Los clics en los botones sí reanudan, porque son deliberados.
   - Al reanudar, se vuelve a la velocidad elegida.
   - El jugador la desactiva en `partida/opciones-y-mods`.
10. **La velocidad no cambia el resultado.**
    - **El registro de órdenes** guarda solo lo que entra de fuera de la simulación: las órdenes del jugador. Los comandos que emiten los sistemas y los mods en respuesta al estado no se registran, porque al repetir la partida se vuelven a emitir igual; registrarlos los aplicaría dos veces.
    - Un paso de simulación no se parte. Cada orden se sella con el número del **próximo paso que se va a ejecutar**, y se aplica al empezar ese paso: dada con el juego corriendo, en el paso siguiente; dada en pausa, en el primero tras reanudar.
    - Una orden entra en el registro cuando se aplica, con su paso. Una orden en cola que se retira (regla 8) no deja rastro en el registro ni en el estado.
    - Dentro de un paso, las órdenes y los comandos se aplican en un orden total y estable, por origen y número de secuencia, nunca por el orden de llegada (→ ADR).
    - Pausar, reanudar y elegir velocidad no son órdenes de la simulación ni entran en el registro: solo cambian cuándo se ejecutan los pasos.
    - Con la misma semilla y el mismo registro de órdenes, la partida evoluciona igual a cualquier velocidad, con o sin franjas y con pausas en cualquier momento. La pausa no consume pasos ni números aleatorios.
    - En qué paso cae una orden del jugador depende de cuándo la da en tiempo real. Por eso la garantía es sobre el registro de órdenes, no sobre dos partidas jugadas a mano.
    - La simulación avanza en pasos fijos de tiempo de mundo; la velocidad y las franjas solo cambian cuántos pasos se hacen por segundo real (→ ADR).
11. **Velocidad real limitada por el equipo.**
    - Si el equipo no puede mantener la velocidad pedida, el juego va más lento de lo pedido. Nunca se saltan pasos ni cambian los resultados, y el retraso no se recupera con ráfagas de pasos. El calendario avanza por pasos, nunca por el reloj de pared.
    - La **velocidad real** es la pedida multiplicada por la razón entre el tiempo de mundo que ha avanzado y el que tocaba avanzar, en los últimos `ventana_velocidad_real_s` segundos reales en Corriendo. Las dos cantidades se miden en tiempo de mundo continuo, incluida la parte del paso en curso, no contando pasos enteros: a 1x de día hay unos 10 pasos en la ventana, y contar pasos movería la razón un 10 % solo por la fase. Así no cambia por las franjas ni por el redondeo, solo por el equipo.
    - La ventana empieza de cero al cambiar de velocidad, al pausar y al reanudar. Mientras no está llena no se publica un valor nuevo; si el indicador estaba visible, sigue con el texto "midiendo".
    - La interfaz la muestra cuando baja de `umbral_velocidad_real_frac` veces la pedida y la oculta cuando vuelve a superar `umbral_velocidad_real_ocultar_frac`, para que no parpadee.
    - Es un dato de la presentación: no se guarda ni cambia el estado de la simulación.
    - Por lento que vaya el equipo, la cámara y la interfaz siguen respondiendo: los pasos de un fotograma tienen un tope (→ ADR).
    - El objetivo de coste (qué equipo y cuántos colonos deben sostener la velocidad máxima) es la [PREGUNTA 3].
12. **Avisos de calendario.**
    - El día cierra con el paso que termina a las 24:00. Ningún paso cruza la medianoche, porque la duración del paso divide 86.400 s (→ ADR).
    - En ese paso, tiempo anuncia el cambio de día; si coincide, en el mismo paso anuncia también el cambio de estación y el de año, siempre en ese orden: día, estación, año.
    - El anuncio de día lleva la fecha completa del día que se cierra (año, estación y día de la estación). Los de estación y año llevan la saliente y la entrante. La fecha actual ya es la del día nuevo.
    - Los suscriptores usan la fecha del anuncio, no la actual. Al cerrar el último día de primavera, hidrología aplica la ET0 y la tormenta de primavera, no las del verano.
    - Los sistemas con paso diario (hidrología F0, caminos) se enganchan al cambio de día. Lo que un suscriptor quiera cambiar al recibir un anuncio lo envía como comando, y se aplica en el paso siguiente.
    - Si se guarda entre esos dos pasos (por ejemplo, en pausa a las 00:00), el guardado lleva esos comandos pendientes, con su orden, y se aplican en el primer paso tras cargar y reanudar (decisión del usuario, 2026-11-24, quinta revisión).
13. **Lo que el jugador no puede hacer:** retroceder el tiempo, saltar a una fecha, o cambiar la duración del día o de las estaciones durante una partida. Estos dos últimos valores viven en `data/` y los mods pueden cambiarlos antes de empezar.

### Estados y transiciones
La **velocidad elegida** es la última que eligió el jugador. Empieza en 1x en una partida nueva y al cargar una guardada.

| Estado | Qué avanza | Pausar | Reanudar | Elegir velocidad i | Aviso crítico nuevo |
|---|---|---|---|---|---|
| Detenido | Nada del calendario (solo el asentamiento del agua) | Se ignora | Se ignora | Se ignora; la velocidad elegida no cambia | Sin cambio; se muestra |
| Corriendo (a la velocidad elegida) | Todo | → En pausa | Sin cambio | → Corriendo a i | Con la opción activa y fuera del enfriamiento de ese aviso (regla 9) → En pausa automática; si no, sin cambio y se muestra |
| En pausa | Nada de la simulación; la cámara y la interfaz, sí | Sin cambio | → Corriendo a la velocidad elegida | → Corriendo a i | Sin cambio; se muestra |
| En pausa automática | Igual que En pausa | → En pausa | → Corriendo a la velocidad elegida (por teclado, solo pasada la guarda de la regla 9) | → Corriendo a i (por teclado, solo pasada la guarda) | Sin cambio; se muestra |

- **Entradas:** una partida nueva empieza en Detenido, y al terminar el asentamiento pasa a En pausa. Cargar una partida no pasa por Detenido: entra directamente En pausa (caso 10).
- **Espacio** es Pausar en Corriendo y Reanudar en En pausa o En pausa automática; en Detenido se ignora (regla 7).
- **Elegir velocidad i** cambia también la velocidad elegida, salvo en Detenido.
- **Avisos que ya estaban activos** al terminar el asentamiento o al cargar no cuentan como nuevos.
- **Si en el mismo paso** llega Pausar y aparece un aviso crítico nuevo, gana Pausar: el estado es En pausa y el aviso se muestra.

### Interacción con otros sistemas
Pausar, reanudar, elegir velocidad y la pausa automática son acciones del bucle de pasos, no órdenes de la simulación: no entran en el registro (regla 10). Nadie escribe la fecha directamente; solo avanza con los pasos.

| Sistema | Entra al tiempo | Sale del tiempo | Dueño |
|---|---|---|---|
| agua/hidrologia | Petición de reloj detenido durante el asentamiento | Fecha, estación, cambio de día con la fecha cerrada, `factor_calendario`, contador de días naturales | Tiempo (calendario y clases de procesos); hidrología (sus tasas, sus eventos y la clase de cada parámetro) |
| mundo/clima | — | Estación, año, cambios de estación y año, `factor_calendario` | Tiempo (calendario); clima (tipo de año, lluvia) |
| mundo/suelo, ecologia/vegetacion, agricultura/cultivos | — | Reloj natural, estación | Tiempo (calendario); ellos (sus tasas) |
| colonos/necesidades | Horario por defecto (para elegir las franjas) | Hora del día, cambio de día | Necesidades (el horario); tiempo (las franjas) |
| colonos/ciclo-de-vida, colonos/atributos-y-habilidades | — | Reloj natural (edad y aprendizaje por años) | Ellos (la edad y el aprendizaje) |
| logistica/caminos | — | Cambio de día (sus procesos diarios) | Tiempo |
| interfaz/camara-y-controles | Acciones de pausa y velocidad (Espacio, 1, 2, 3) | — | Cámara y controles (teclas); tiempo (lo que hacen) |
| interfaz/herramientas-de-trazado | Comandos dados en pausa | Si está en pausa | Tiempo (el estado de pausa) |
| interfaz/avisos | Aparición de un aviso crítico, con su identificador; avisos con histéresis (regla 9) | — | Avisos (qué es crítico, cuándo aparece y su histéresis); tiempo (la pausa y su enfriamiento) |
| partida/opciones-y-mods | Opción de pausa automática; opción de luz fija; `data/` de los mods | — | Opciones |
| partida/guardado | — | El contador de pasos (del que salen la fecha, la hora y los días naturales), el estado y el calendario de la partida: `hora_inicio_h`, `dias_por_estacion`, `duracion_dia_real_s`, las franjas y `paso_mundo_s` o la versión de la simulación. Todas las órdenes y comandos pendientes, de cualquier origen y en su orden: las órdenes en cola del jugador (regla 8) y los comandos emitidos en el último paso que aún no se han aplicado (regla 12). La velocidad elegida y el enfriamiento de la pausa automática no se guardan (al cargar, 1x y sin enfriamiento) | Guardado |
| Presentación (luz, paisaje, interfaz) | — | Hora y estación como fases continuas, estado, velocidad elegida y real | Tiempo (el dato) |

**Contrato con `agua/hidrologia`** (ya propagado, commit 1fde0ab, y completado en la revisión del 2026-11-24 en sesión independiente):
- el pico de crecida es un evento en cifras reales, no `factor_pico_crecida` × caudal escalado, y nunca empieza el día 1 (su regla 3, F1, F6). Sigue abierta su pregunta 2: si el factor da un aporte extra o el caudal total, y con qué volumen (311.040 o 233.280 m³ en un año normal);
- el asentamiento usa ya `factor_calendario`, y el primer día aplica (24 − `hora_inicio_h`) / 24 días de juego de tasas lentas (su regla 16 y F0; su pregunta abierta 1 sigue abierta);
- el paso diario usa la fecha del anuncio, no la actual (su F0);
- el invariante es por proceso, con la referencia convergida de la regla 4 y su piso absoluto en mm por celda (su regla 17 y su CA-28; el piso es su pregunta abierta 4). El CA-40 de tiempo prueba el mecanismo con un doble; el CA-28 de hidrología, sus procesos reales;
- las restricciones de sus parámetros que usan `dias_por_estacion` (tormentas, días del pico) las valida hidrología, que es su dueña.

## Fórmulas

### F1. Segundos reales por hora de mundo

La fórmula `seg_por_hora` se define como:

`seg_por_hora(h, v) = duracion_dia_real_s × p(h, v) / (v × Σ_f (p(f, v) × horas_f))`

donde `p(f, v)` es el peso de la franja f si v es la primera velocidad (1x), y 1 en otro caso; `p(h, v)` es el de la franja que contiene la hora h. A las demás velocidades, por tanto, Σ = 24 y cada hora dura `duracion_dia_real_s / (24 × v)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| duracion_dia_real_s | float | 60–900 | s reales | data/ | Lo que dura un día entero a 1x |
| v | float | 1–100 | × | data/ (`velocidades`) | Velocidad elegida |
| peso_f | float | 0,02–1 | — | data/ | Peso de cada franja; la franja de mayor peso pesa 1, así que el peso es una razón frente a ella |
| horas_f | float | 0,5–24 | h | data/ | Duración de cada franja; las franjas cubren las 24 h sin solaparse y sus límites son múltiplos de `paso_mundo_s` |
| Σ_f (p(f, v) × horas_f) | float | 0,97–24 | h | calculado | Día ponderado (24 a las velocidades sin franjas) |

**Rango de salida** (con `franja_min_real_s` = 1; con su mínimo de 0,5, el de 1x baja a unos 0,07 s por hora):
- **A 1x:** de unos 0,09 s por hora a unos 928 s.
  - El mínimo se da con una franja de peso 0,02 de unas 11 h en un día de 60 s, donde el resto pesa 1: es la más corta que todavía dura `franja_min_real_s` (1 s).
  - El máximo, con una franja de 0,5 h y peso 1 en un día de 900 s, donde el resto pesa 0,02.
- **A otras velocidades:** de 0,025 s (100x, día de 60 s) a casi 37,5 s (una segunda velocidad apenas mayor que 1, día de 900 s); con 5x, 7,5 s.
- **Datos rechazados al validar:** un peso de 0, una franja de menos de 0,5 h de mundo o de menos de `franja_min_real_s` reales a 1x, un límite que no sea múltiplo de `paso_mundo_s`, franjas que no cubran el día y franjas sin ninguna de peso 1.

**Ejemplo a 1x (propuesta):** noche 8 h × 0,06 = 0,48; trabajo 8 h × 0,6 = 4,8; resto 8 h × 1 = 8; Σ = 13,28 h.
- Resto: 240 × 1 / 13,28 = 18,07 s por hora; 144,6 s en total.
- Trabajo: 10,84 s por hora; 86,7 s entre las dos jornadas.
- Noche: 1,084 s por hora; 8,7 s en total.
- Comprobación: 144,6 + 86,7 + 8,7 = 240 s.

**Ejemplo a otras velocidades:** a 5x, 2 s por hora (la noche dura 16 s); a 50x, 0,2 s por hora.

### F2. Factor de calendario

La fórmula `factor_calendario` se define como:

`factor_calendario = dias_anio_natural / (4 × dias_por_estacion)`

y de ella se derivan, solo para las tasas lentas (regla 4):
- `tasa_por_dia_de_juego = tasa_por_dia_natural × factor_calendario`
- `dias_naturales = pasos × paso_mundo_s / 86.400 × factor_calendario`, donde `pasos` es el contador de pasos desde el inicio de la partida (sin el asentamiento). Avanza por paso, así que el primer día parcial cuenta su parte (regla 3) y el año 1 suma 363,73 días naturales con inicio a las 6:00.
- Se calcula siempre de una vez desde el contador entero de pasos, nunca sumando un día tras otro. Así no se acumulan errores: `factor_calendario` = 1461 / (16 × `dias_por_estacion`) es un número racional. El tipo con que se representa es del ADR.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias_anio_natural | float | 365,25 | días | constante universal | Duración media del año real (convención del calendario juliano) |
| dias_por_estacion | int | 10–90 | días | data/ | Días de juego por estación |
| tasa_por_dia_natural | float | según el sistema | unidad/día | data/ (de cada sistema) | Tasa real del proceso lento |

**Rango de salida:** de 1,01 (90 días por estación) a 9,13 (10 días).
- **Mínimo de 10 días** (revisión del 2026-11-24): por debajo, un paso diario aplica más de 9 días naturales de golpe. Para que las tormentas no ocupen la estación, `tormentas_por_estacion` no pasa de la mitad de `dias_por_estacion` (decisión del usuario, 2026-11-24; lo valida hidrología). Con las tormentas que propone hidrología (hasta 7 por estación), eso exige al menos 14 días por estación; un mod que baje a 10 días tiene que bajar también las tormentas.
- **Máximo de 90 días:** desde 92 días el factor bajaría de 1, lo que no tiene sentido, y con 91 sería 1,003. El tope de 90 deja el factor por encima de 1 con un margen redondo.

**Ejemplo:** 365,25 / (4 × 15) = 6,0875. El ET0 de verano de hidrología (7 mm por día natural) aplica 42,6 mm por día de juego, y la estación suma lo mismo que 91,3 días reales. Esos 42,6 mm superan lo que retiene una capa activa de 1 m de grava (40 mm): cómo se aplica sin romper el invariante de la regla 4 es del ADR.

### F3. Duración real a una velocidad

La fórmula `duracion_real_s` se define como:

`duracion_real_s = (dias × duracion_dia_real_s) / velocidad`

Vale para días enteros. Un tramo de menos de un día se calcula con F1, porque a 1x depende de las franjas.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias | int | ≥ 0 | días de juego | calculado | Número de días enteros que se mide |
| velocidad | float | 1–100 | × | data/ (`velocidades`) | Velocidad elegida. La pausa es un estado, no una velocidad 0 |

**Rango de salida:** de 0 a sin límite; crece con el intervalo.

**Ejemplo:** con 4 min por día y 15 días por estación:

| | 1x | 5x | 50x |
|---|---|---|---|
| Día | 4 min | 48 s | 4,8 s |
| Estación | 1 h | 12 min | 72 s |
| Año | 4 h | 48 min | 4,8 min |
| De 0 a 16 años | 64 h | 12,8 h | 1,28 h |
| Bosque maduro (20 años) | 80 h | 16 h | 1,6 h |
| Vida de 55 años | 220 h | 44 h | 4,4 h |

### F4. Pasos de simulación por segundo real

Sirve para la arquitectura y para la regla 11.

La fórmula `pasos_por_s` se define como:

`pasos_por_s = 3600 / (paso_mundo_s × seg_por_hora(h, v))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| paso_mundo_s | float | divisor de 86.400; lo fija el ADR | s de mundo | valor técnico (→ ADR) | Tiempo de mundo de un paso de simulación |

**Rango de salida:** crece con la velocidad. A 1x es máximo en la franja de peso más bajo; a las demás velocidades es constante durante todo el día.

**Ejemplo** (con un paso de 60 s de mundo, solo para ilustrar):
- **1x:** 3,32 pasos/s en las franjas de peso 1, 5,53 en el trabajo y 55,3 de noche.
- **5x:** 30 pasos/s.
- **50x:** 300 pasos/s todo el día. **Es el caso más caro con los valores propuestos.** Sin franjas a velocidad alta, el pico baja más de nueve veces: la noche a 50x con franjas pediría unos 2.770 pasos/s.
- **Peor caso de datos válidos:** con 100x y un día de 60 s, 2.400 pasos/s. A 1x, el máximo es de unos 660 (la franja de 0,09 s por hora de F1).

La validación rechaza los datos cuyo máximo de F4 supere `pasos_por_s_max`. Es el límite técnico que fije el ADR: una constante del juego, igual en todos los equipos, para que unos datos no sean válidos en un equipo y en otro no. Lo que un equipo concreto no sostenga lo cubre la regla 11.

## Casos límite
1. **Si aparece un aviso crítico con el juego ya en pausa (manual o automática):** el estado y la velocidad elegida no cambian. El aviso se muestra igual.
2. **Si aparecen varios avisos críticos en el mismo paso:** una sola pausa automática; se muestran todos.
3. **Si un aviso crítico sigue activo al reanudar:** no vuelve a pausar (regla 9). Solo pausa un aviso que aparece de nuevo, y solo si han pasado al menos `enfriamiento_pausa_auto_dias` días de juego desde la última pausa automática que causó ese mismo aviso.
4. **Si el jugador cambia de velocidad a mitad de un paso:** el paso termina igual y la nueva velocidad se aplica a los siguientes. El resultado no cambia (regla 10).
5. **Si en el mismo paso cambian el día, la estación y el año:** se anuncian en el orden día, estación, año (regla 12). Los sistemas diarios cierran su día con la fecha del anuncio (la estación y el año que se cierran) antes de que clima vea la estación nueva.
6. **Si se pausa durante el último paso del día:** un paso no se parte. Se completa, se anuncia el cambio de día y después queda en pausa.
7. **Si el equipo no mantiene la velocidad pedida, aunque sea 1x:** se aplica la regla 11. El juego va más lento, sin saltar pasos, y la interfaz muestra la velocidad real.
8. **Si una franja cruza la medianoche (la noche, de 22 a 6):** es válida. Al validar, las franjas se recorren cíclicamente y deben sumar exactamente 24 h sin solaparse. Si no, se rechazan con un mensaje que nombra la franja.
9. **Si los colonos tienen tiempo libre dentro de una franja de trabajo** (por ejemplo, cuando D31 reduce sus horas de trabajo): a 1x, ese ocio pasa al ritmo de la franja (0,6). Se acepta, porque las franjas dependen solo de la hora (regla 6). Se revisa al especificar `colonos/necesidades` ([PREGUNTA 1]).
10. **Si se carga una partida guardada:** se carga En pausa, con la fecha y la hora guardadas y la velocidad elegida en 1x (propuesta aceptada por el usuario, 2026-11-24). Los avisos que ya estaban activos al guardar no cuentan como nuevos.
11. **Si un mod cambia `dias_por_estacion`, `duracion_dia_real_s` o las franjas:** solo afecta a las partidas nuevas. La partida guarda su calendario (esos tres valores, y `paso_mundo_s` o la versión de la simulación) y, al cargarla, manda el guardado (regla 13; propuesta aceptada por el usuario, 2026-11-24; decisión del usuario sobre qué se guarda, 2026-11-24). Las `velocidades` no se guardan: solo cambian el ritmo real, y se validan con los datos actuales.
12. **Si la partida dura muchísimo (años de 5 o más cifras):** el calendario no tiene límite de años. Cuánto aguanta el contador depende de `paso_mundo_s` y de `dias_por_estacion` (con 2³¹ pasos de 60 s, hacia el año 24.900 con 15 días por estación y el 4.100 con 90); su tipo es del ADR.
13. **Durante el asentamiento (estado Detenido):** la fecha y la hora se quedan en el año 1, primavera, día 1, a `hora_inicio_h`, y el contador de días naturales en 0. Tiempo no anuncia cambios de día. Hidrología cuenta sus días de asentamiento por su cuenta y dice en su especificación en qué reloj van; sus tasas lentas usan ya `factor_calendario` (regla 3). Las órdenes de tiempo se ignoran.
14. **Si `hora_inicio_h` cae fuera de su rango (6 a 10 h):** se rechaza. El rango no depende de los pesos de las franjas (decisión del usuario, 2026-11-24). La partida empieza al amanecer o con el día ya hecho, y se ve a los colonos echar a andar. La curva de luz debe dejar ver el mundo desde las 6:00 (requisitos visuales).
15. **Si los datos no validan:** la partida no se crea y el error nombra el parámetro o la franja. No hay estado de tiempo para ese caso.
16. **Si alguien juega siempre a 50x:** no se rompe nada. Los colonos y el valle evolucionan igual (regla 10), y la pausa automática le avisa de lo crítico. Es una forma legítima de jugar.
17. **Si un aviso crítico se resuelve y reaparece enseguida** (un valor que oscila en torno a su umbral): primero lo evita la histéresis de `interfaz/avisos`. Si aun así reaparece antes de `enfriamiento_pausa_auto_dias` días de juego, se muestra con la misma prominencia que uno que pausa, con la marca de que no ha pausado (regla 9).
18. **El primer día de la partida:** dura de `hora_inicio_h` a las 24:00 y aplica esa parte del día en tasas lentas y edad: 0,75 días de juego si empieza a las 6:00 (regla 3). Su cierre se anuncia como el de cualquier otro día, con la fecha año 1, primavera, día 1.
19. **Si se cambia de velocidad a 5x de noche:** a 1x la noche dura 8,7 s, y a 5x, 16 s, porque a 5x no hay franjas. Es la consecuencia aceptada de la regla 6. La luz no salta: su valor depende solo de la hora (requisitos visuales).
20. **Si el jugador pulsa Espacio justo cuando salta una pausa automática:** dentro de `guarda_reanudar_tras_pausa_auto_ms`, la tecla no reanuda y el indicador lo señala (regla 9). Pasada la guarda, Espacio reanuda como siempre.

## Dependencias

**De qué depende tiempo**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| Ninguno (fuerte) | — | Tiempo es de la capa Base: funciona solo | — |
| colonos/necesidades | Débil | Su horario por defecto sirve para elegir las franjas (regla 6) | Sin especificación; hasta entonces, las franjas propuestas en `data/` |
| interfaz/avisos | Débil | Aparición de un aviso crítico con su identificador, que dispara la pausa automática (regla 9); histéresis en sus avisos críticos | Sin especificación; sin avisos, no hay pausa automática. Al especificarla debe fijar la histéresis |
| partida/opciones-y-mods | Débil | Opciones de pausa automática (activa por defecto) y de luz fija | Sin especificación |

**Qué depende de tiempo**

| Subsistema | Tipo | Qué usa | Lo lista en su especificación |
|---|---|---|---|
| agua/hidrologia | Fuerte | Fecha, estación, cambio de día con la fecha cerrada, reloj detenido, `factor_calendario`, contador de días naturales, clases de procesos (regla 4) | Sí (contrato en Interacción con otros sistemas) |
| mundo/clima | Fuerte | Estación, año, `factor_calendario` | Sin especificación |
| mundo/suelo, ecologia/vegetacion, agricultura/cultivos | Fuerte | Reloj natural, estación | Sin especificación |
| colonos/necesidades | Fuerte | Hora del día, cambio de día | Sin especificación |
| colonos/ciclo-de-vida, colonos/atributos-y-habilidades | Fuerte | Reloj natural | Sin especificación |
| logistica/caminos | Fuerte | Cambio de día (uso, sendero, barro) | Sí |
| interfaz/camara-y-controles | Débil | Acciones de pausa y velocidades (Espacio, 1, 2, 3) | Sí |
| interfaz/herramientas-de-trazado | Débil | Estado de pausa (trazar en pausa) | Sí |
| partida/guardado | Fuerte | Fecha, hora, estado y calendario de la partida | Sin especificación |
| Presentación (luz del día, paisaje estacional, reloj en pantalla) | Fuerte | Hora, estación, estado, velocidad elegida y real | — |

## Parámetros (van a data/)

Valores de partida del prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`), salvo el peso del trabajo, que es una propuesta, y lo marcado como "revisión del 2026-11-24".

Las horas (límites de las franjas y `hora_inicio_h`) se escriben como hh:mm, de 00:00 a 24:00, y se convierten de forma exacta a segundos enteros de mundo (decisión del usuario, 2026-11-24). Un valor con otro formato se rechaza.

Validación al arrancar:
- las franjas cubren las 24 h sin solaparse (recorridas cíclicamente), como intervalos [inicio, fin), y al menos una pesa 1;
- cada franja dura al menos 0,5 h de mundo y al menos `franja_min_real_s` reales a 1x (F1);
- los límites de las franjas y `hora_inicio_h` son múltiplos de `paso_mundo_s`;
- cada peso está entre 0,02 y 1;
- `velocidades` tiene exactamente 3 valores (uno por tecla, según `interfaz/camara-y-controles`), estrictamente crecientes, entre 1 y 100, y el primero es 1;
- el máximo de F4 con estos datos no supera `pasos_por_s_max` (→ ADR);
- `umbral_velocidad_real_frac` < `umbral_velocidad_real_ocultar_frac`.

Las restricciones de otros sistemas que usan `dias_por_estacion` las valida su dueño con el valor de tiempo: hidrología, las de `tormentas_por_estacion` (no más de la mitad) y `dias_pico_crecida` (no más de `dias_por_estacion` − 1, para que el pico no empiece el día 1).

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `duracion_dia_real_s` | 240 | 60–900 | A 1x el día se hace lento; los años no avanzan | No da tiempo a leer el día del colono (rompe la fantasía) | F1, F3, F4; prototipo D18 |
| `dias_por_estacion` | 15 | 10–90 | Años muy largos; las generaciones no se ven | Estaciones que pasan sin notarse; `factor_calendario` alto (muchos días naturales por paso) | F2, F3; hidrología (sus restricciones); clima |
| `franjas_dia` (inicio y fin en hh:mm, peso) | noche 22:00–06:00: 0,06 · 06:00–07:30: 1 · trabajo 07:30–12:00: 0,6 · 12:00–13:30: 1 · trabajo 13:30–17:00: 0,6 · 17:00–22:00: 1 | peso 0,02–1; duración ≥ 0,5 h y ≥ `franja_min_real_s` a 1x; límites múltiplos de `paso_mundo_s` | (peso 1 en todo) Noches largas sin nada que ver a 1x | La franja pasa sin verse; más pasos por segundo a 1x (F4) | F1, F4; necesidades (horario); curva de luz |
| `franja_min_real_s` | 1 (revisión del 2026-11-24) | 0,5–5 | Limita franjas cortas de peso bajo | Franjas que duran un fotograma | F1, validación |
| `velocidades` | 1 · 5 · 50 | de 1 a 100, 3 valores | Coste por paso (F4, regla 11) | Las generaciones no se ven en una partida | F1, F3, F4; cámara y controles |
| `hora_inicio_h` (hh:mm) | 06:00 | 06:00–10:00, múltiplo de `paso_mundo_s` (decisión del usuario, 2026-11-24) | Se pierde el primer amanecer | Empieza de noche | Regla 3, caso 14 |
| `pausa_automatica_por_defecto` | sí | sí / no | — | — | Regla 9; opciones |
| `enfriamiento_pausa_auto_dias` | 2 días de juego (propuesta; se ajusta con un prototipo a 1x y a 50x, decisión del usuario, 2026-11-24): 8 min reales a 1x y 9,6 s a 50x | 0–15 | Un aviso que de verdad vuelve no pausa | Pausas en bucle si avisos no tiene histéresis | Regla 9, caso 17; interfaz/avisos |
| `guarda_reanudar_tras_pausa_auto_ms` | 500 (decisión del usuario, 2026-11-24; se ajusta con un prototipo) | 0–2000 | El jugador cree que la tecla no funciona | El reflejo de pausar reanuda sin ver el aviso | Regla 9, caso 20 |
| `tolerancia_balance_frac` | 0,02 (hipótesis; la mide el spike R-04) | 0,005–0,05 | Los balances dependen de la duración de las estaciones | Exige subpasos caros (→ ADR) | Regla 4 (invariante por proceso); hidrología |
| `ventana_velocidad_real_s` | 3 (revisión del 2026-11-24) | 1–10 | El indicador tarda en reaccionar | El indicador oscila | Regla 11; interfaz |
| `umbral_velocidad_real_frac` | 0,9 (revisión del 2026-11-24) | 0,5–0,98 (menor que el umbral de ocultar) | Avisa por retrasos mínimos | No avisa de retrasos claros | Regla 11; interfaz |
| `umbral_velocidad_real_ocultar_frac` | 0,95 (revisión del 2026-11-24) | mayor que el anterior, hasta 0,99 (con 1 no se ocultaría nunca) | El indicador tarda en irse | El indicador parpadea | Regla 11; interfaz |
| `luz_minima_noche` | Lo fija el art-director con captura; 0,1 como valor de prueba | 0,02–1 (fracción de la luz de mediodía; con 0 no se vería nada) | La noche no se nota | No se distingue nada de noche | Requisitos visuales |
| `velocidad_angular_sol_max_grados_s` | 10 (propuesta; se ajusta con captura a 5x con el sol bajo) | 1,4–90 (sobre la trayectoria del día; por debajo de 1,4 el sol se queda atrás a 1x de día con las franjas propuestas) | Sombras que barren la pantalla a 50x | El sol va muy por detrás de la hora a 5x | Requisitos visuales (decisión del usuario, 2026-11-24) |
| `filtro_luz_s` | 0,3 (revisión del 2026-11-24; se ajusta con captura) | 0–1 | La luz va por detrás de la hora a 50x (con 1 s, unas 3,5 h de mundo) y la noche no llega a toda su profundidad (87 % con 1 s) | La noche corta de 50x parpadea | Requisitos visuales (fotosensibilidad) |

**Parámetros de otros que cambian:** `dias_por_estacion` es de tiempo; hidrología lo enlaza. Sus tasas lentas son por día natural (F2), y sus eventos, por día de juego (regla 4).

**Para los modders:** todos son razonables de cambiar, por ejemplo días más largos o años más cortos. Según el caso 11, solo afectan a las partidas nuevas.

## Requisitos visuales y sonoros

Mientras se use greybox, esto describe qué debe leerse, no el arte final. La vista lee del tiempo la hora, la estación, el estado (Detenido, Corriendo, En pausa, En pausa automática), la velocidad elegida y la real.

- **Ciclo de luz.**
  - La luz es función solo de la hora de mundo (y del tono de la estación), nunca de la velocidad, así que cambiar de velocidad no la hace saltar.
  - Amanecer y anochecer graduales, y una noche más oscura pero legible, que nunca baja de `luz_minima_noche`. Ese único valor sirve a todas las velocidades.
  - La curva de luz es un dato de presentación. Con las franjas propuestas, las rampas del amanecer y del anochecer caen en franjas de peso 1 (6–7:30 y 17–22), para que se vean a 1x. A las 6:00 el mundo ya se ve (caso 14).
  - Los colonos, el agua y los estados críticos se distinguen de noche (principio transversal: ningún estado crítico se oculta). Con qué contraste es la [PREGUNTA 4].
  - La vista lee la hora como una fase continua y la interpola entre pasos cuando hay menos de un paso por fotograma (a 1x de día, unos 3,3 pasos por segundo), para que la luz y las sombras no avancen a saltos.
- **Velocidades altas.** A velocidades mayores que 1x no hay franjas, así que la noche ocupa un tercio del día. A 50x el día dura 4,8 s, y la noche, 1,6 s; el amanecer, 0,3 s.
  - Para que la noche corta no parpadee, la vista filtra en el tiempo los cambios de luz con un filtro de primer orden, de constante de tiempo `filtro_luz_s` reales. El filtro va siempre por detrás de la hora: a 50x, con 0,3 s, la luz se retrasa de 1 a 1,5 h de mundo (como mucho 0,3 s en una rampa), la noche llega a casi toda su profundidad y la componente diaria de la luz conserva un 93 % de su amplitud. Es una consecuencia aceptada; con 1 s el desfase del ciclo sería de unas 3,5 h y la noche solo llegaría a un 87 % de su profundidad. Estas cifras son para 50x con un día de 240 s; con datos más rápidos (100x y un día de 60 s) el filtro aplana más la noche.
  - En pausa, la luz queda congelada (el filtro no sigue avanzando). Al empezar o cargar una partida, el filtro arranca en el valor de la curva, sin transitorio.
- **El sol** (decisión del usuario, 2026-11-24). Hay dos direcciones: la **del sol de la hora** y la **del sol que se ve**. La del sol que se ve **sigue** a la de la hora, sin girar nunca más deprisa que `velocidad_angular_sol_max_grados_s`. El tope se mide sobre la trayectoria del día: 360° en 24 h de mundo, es decir 15° por hora. Así las sombras no barren la pantalla y ningún cambio de velocidad las hace saltar.
  - El sol que se ve avanza solo hacia delante, por la trayectoria del día, nunca hacia atrás ni por el camino más corto (decisión del usuario, 2026-11-24, cuarta revisión).
  - Solo cuando los dos soles están bajo el horizonte no hay tope: el que se ve pasa directamente a la dirección de la hora. Ese salto nunca se ve, y es la única excepción a avanzar solo hacia delante: bajo el horizonte puede retroceder unos grados. A 1x de noche (13,8° por segundo) el sol no se queda atrás, y al amanecer sale donde toca.
  - **Mientras el sol de la hora está sobre el horizonte, el que se ve no baja de él** (decisión del usuario, 2026-11-24, quinta revisión). Si llega antes al horizonte de poniente, espera allí, con las sombras largas, hasta que el de la hora se pone, y entonces salta. Así nunca hay luz de día con el sol bajo el suelo.
  - Con los valores propuestos, a 1x de día (como mucho 1,4° por segundo) y a 5x (7,5°) el sol va con la hora. A 50x (75°) se queda atrás y avanza a 10° por segundo. La intensidad y el tono siguen la hora, aunque las sombras vayan por detrás. Cuando el sol que se ve llega al horizonte, espera al de la hora si hace falta y, con los dos abajo, lo alcanza. Al volver a 1x o 5x alcanza la hora girando a ese tope, sin saltar.
  - Las horas a las que el sol cruza el horizonte las fija la curva de luz, que es un dato de presentación, dentro de sus rampas (6–7:30 y 17–22).
  - Con `duracion_dia_real_s` por debajo de 180 s, el sol también se queda atrás a 5x. Es una consecuencia de los datos.
  - La opción de luz fija lleva el sol, con el mismo tope, a la dirección de media mañana y lo deja quieto.
- **Fotosensibilidad.** La luz no destella más de 3 veces por segundo a ninguna velocidad (adaptado del criterio de destellos de WCAG 2.3.1, que se define sobre la pantalla). Un destello es un par de cambios opuestos de la luminancia relativa de la escena (una subida y una bajada) de al menos un 10 % de su máximo cada uno, entre extremos consecutivos. La opción de luz fija (`partida/opciones-y-mods`) deja la luz de media mañana constante, con el sol quieto; la hora se sigue leyendo en el reloj.
- **Estación.** El paisaje cambia con la estación (suelo, vegetación, cultivos, caudal). El dato es de tiempo, pero cómo se ve lo deciden suelo, vegetación, cultivos e hidrología en sus especificaciones. El tono de la luz puede variar con la estación sin mover el amanecer (regla 2).
- **Pausa.** El mundo se queda quieto y la luz, congelada. Se nota que está en pausa con un texto ("Pausa" o "Pausa automática"), no solo con un velo o un marco. La cámara se sigue moviendo. Las órdenes dadas en pausa se ven como "en cola" hasta reanudar (regla 8).
- **Sonido.** El ambiente sigue la hora y la estación: aves al amanecer, insectos de noche, viento en invierno. Lo especifica el sound-designer en audio. En pausa, el ambiente se atenúa. El cambio de estación puede llevar una señal sonora suave que nunca interrumpa.
- **Coste.** El ciclo de luz es una variación de la iluminación global. Las sombras de una luz que se mueve, y la iluminación global dinámica si la hay, tienen un coste por fotograma que medirá el ADR de render.

## Requisitos de interfaz
- **Reloj y calendario siempre visibles:** año, estación (con texto, no solo color), día de la estación ("día 3/15") y hora. El año puede tener 6 cifras o más (caso 12). Los nombres de las estaciones y el formato de la hora son traducibles. Donde los minutos son ilegibles (a velocidades altas, y a 1x en las franjas aceleradas, como la noche), el reloj puede mostrar solo la hora entera.
- **Controles de velocidad:** botones de pausa y de las tres velocidades, con sus etiquetas leídas de `velocidades`. Marcan la velocidad elegida y el estado, y llevan sus teclas (Espacio, 1, 2, 3; `interfaz/camara-y-controles`). En pausa, los botones de velocidad dicen que reanudan a esa velocidad.
- **Velocidad real:** si baja del umbral (regla 11), se indica junto a los controles con texto y número (por ejemplo, "37x de 50x"), actualizado como mucho dos veces por segundo.
- **Pausa automática:** el indicador dice qué aviso la causó (o cuántos, si fueron varios) y tiene su propia acción, que lleva la vista al aviso causante; si fueron varios, los recorre solo a ellos (decisión del usuario, 2026-11-24, quinta revisión). Tab sigue siendo el recorrido general de avisos de `interfaz/camara-y-controles`, que no cambia. Durante la guarda de la regla 9, si se pulsa Espacio o una velocidad, el indicador lo señala. Reanudar vuelve a la velocidad elegida.
- **Tras reanudar:** el último aviso que causó una pausa automática queda accesible junto a los controles hasta que el jugador lo visita o hay otra pausa automática. Si ya se ha resuelto, lo dice.
- **Órdenes en cola:** en pausa, junto al indicador, el número de órdenes en cola ("3 órdenes en cola"), con texto. Desde ahí o desde el plano se puede retirar una (regla 8).
- **Detenido:** mientras se genera y asienta el valle, la pantalla dice con texto que se está preparando, y los controles de tiempo se ven deshabilitados.
- **Inicio:** al terminar el asentamiento, la partida está En pausa y el indicador dice cómo empezar, con la tecla asignada.
- **Carga:** al cargar, el indicador dice que la partida está En pausa a 1x.
- **Opciones:** las casillas de pausa automática y de luz fija en `partida/opciones-y-mods`.

📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia | Regla 3 (pico de crecida, nunca el día 1); regla 16 (inicio en primavera, asentamiento con calendario detenido); regla 17 (86.400 s por día, tres clases de procesos, mismo resultado a cualquier velocidad); F0 (paso diario); F1 (caudal y pico); `dias_por_estacion` y sus restricciones; ET0 de verano y retención de la grava (ejemplo de F2); tormentas y pico de crecida (eventos); CA-28 (invariante) | Reglas 3, 4, 10 y 12; F2; Parámetros |
| interfaz/camara-y-controles (aprobada) | Regla 9 (cámara en pausa); Espacio y las teclas 1, 2 y 3 | Reglas 7 y 8; Interfaz |
| interfaz/herramientas-de-trazado | Regla 8 (trazar en pausa) | Regla 8 |
| logistica/caminos | Procesos una vez por día de juego | Regla 12 |
| prototypes/duracion-del-dia/INFORME.md | Valores de partida y decisiones del prototipo de D18; velocidades del orden de 50x | Origen; reglas 5 a 7; Parámetros |

## Pendiente de arquitectura (→ ADR)
- **Paso fijo de simulación:**
  - cuánto tiempo de mundo avanza cada paso (`paso_mundo_s`, divisor de 86.400 y de 1.800, para que las franjas por defecto, en medias horas, sean válidas);
  - cómo la velocidad y las franjas se traducen en pasos por segundo real (F4);
  - el límite `pasos_por_s_max` de la validación, como constante del juego (F4).
  La partida debe dar el mismo resultado a cualquier velocidad y con pausas en cualquier momento, con el mismo registro de órdenes (regla 10).
- **Tasas de varios días naturales en un paso diario:** cómo se aplican (solución exacta, subpasos u otra) para acercarse a la referencia convergida de la regla 4 dentro de la tolerancia. Un paso explícito no basta: con `factor_calendario` 6 a 9, el cubo de suelo de grava se vacía por evaporación y deja la percolación en 0 (CA-40). Lo comparte con hidrología y el spike R-04, que mide también el valle entero y la hipótesis de `tolerancia_balance_frac`.
- **Bucle de pasos y presentación:**
  - quién ejecuta los pasos y la pausa (la simulación o la presentación) y cómo la simulación emite el aviso crítico de un paso concreto;
  - cortar el lote de pasos del fotograma en el paso en que aparece un aviso crítico (regla 9);
  - la opción de pausa automática la lee la presentación, para que la simulación no dependa de opciones de interfaz.
- **Cuando el equipo no llega (regla 11):** presupuesto por fotograma, tope de pasos por fotograma (es una garantía: la cámara y la interfaz siguen respondiendo) y cálculo de la velocidad real en la presentación, en tiempo de mundo continuo. `pasos_por_s_max` acota pasos por segundo, no el coste de cada paso: un mod con más colonos pasa la validación y puede ir más lento (regla 11).
- **Representación del tiempo:**
  - contador de pasos sin límite práctico (caso 12), del que se derivan la hora, la fecha y los días naturales;
  - días naturales calculados de una vez desde ese contador, con aritmética exacta o racional (F2), nunca acumulando coma flotante;
  - franjas y horas validadas en segundos enteros.
- **Órdenes y repetición:**
  - registro de las órdenes del jugador, cada una sellada con el próximo paso a ejecutar y registrada al aplicarse; cola de órdenes en pausa de la que se pueden retirar (reglas 8 y 10);
  - cola única con orden total por origen y número de secuencia, para las órdenes del jugador y los comandos de sistemas y mods, que no se registran;
  - el orden estable de los suscriptores a los anuncios de calendario, incluidos los mods de código, por un identificador estable y no por el orden de carga;
  - los comandos emitidos durante un anuncio se aplican en el paso siguiente (regla 12).
  El paso en que se aplican los comandos dados en pausa lo comparte con `interfaz/herramientas-de-trazado`.
- **Vista:** hora y estación como fases continuas, interpolación entre pasos cuando hay menos de un paso por fotograma, curva de luz con su filtro, seguidor del sol con su tope (sobre acimut y elevación, a ajustar con captura) y coste de las sombras y de la iluminación global.
- **Guardado:** el contador de pasos y el calendario de la partida (`hora_inicio_h`, `dias_por_estacion`, `duracion_dia_real_s`, las franjas y `paso_mundo_s` o la versión de la simulación) se guardan con ella y mandan al cargar (caso 11). También se guarda la cola entera de órdenes y comandos pendientes, de cualquier origen y con su orden (reglas 8 y 12).
- **Datos para mods:** `paso_mundo_s` y `pasos_por_s_max` se exponen en `TheGrass.ModApi`, con versión, para que un modder sepa qué datos validan.

## Preguntas abiertas
1. **[PREGUNTA] Ocio dentro de una franja de trabajo** (caso 9). Cuando D31 reduzca las horas de trabajo, el ocio que caiga en una franja de trabajo pasará, a 1x, al ritmo de esa franja. Opciones: ajustar las franjas en `data/` o aceptar el efecto. Se decide al especificar `colonos/necesidades`. **Aplazada por el usuario (2026-11-24)** hasta esa especificación; no bloquea esta.
2. **[PREGUNTA] Agua que mueven los colonos frente a la demanda de las plantas** (regla 4). El riego y el acarreo van con el reloj del día, y la demanda de las plantas es una tasa lenta (unas 6 veces mayor por día de juego con 15 días por estación). Hay que decidir cuánto agua puede mover un colono en un día de juego para que el verano crítico se pueda gestionar. Se decide en `colonos/necesidades` y `agua/riego`, con el economy-designer. **Aplazada por el usuario (2026-11-24)** hasta esas especificaciones; no bloquea esta.
3. **[PREGUNTA] Objetivo de coste** (regla 11). Qué equipo de referencia y cuántos colonos activos deben sostener la velocidad máxima. Aplazada por el usuario (2026-11-24) hasta el spike de rendimiento.
4. **[PREGUNTA] Contraste de noche** (requisitos visuales; CA-42). Cómo se distinguen de noche los colonos, el agua y los estados críticos: con un contraste mínimo de luminancia, con contornos o siluetas, o con luz propia (linternas, emisión). Un 3:1 como el de WCAG no es medible tal cual en una escena 3D, porque depende del color de los objetos más que de la luz. Se decide con el art-director sobre el greybox, con capturas revisadas por el usuario (decisión del usuario, 2026-11-24).

**Acciones pendientes (no son preguntas):**
- Aplicado en modo admin el 2026-11-24 en `interfaz/camara-y-controles` (aprobada): Espacio alterna pausar y reanudar, las teclas actúan al pulsarse y respetan la guarda, y las teclas de velocidad ya no son provisionales (informe `impacto-2026-11-24-camara-y-controles-tiempo.md`).
- En `interfaz/herramientas-de-trazado` ya se llaman "en cola" las órdenes confirmadas en pausa, y se pueden retirar hasta reanudar (su regla 8; su pregunta 2 se cerró el 2026-11-24).
- En hidrología siguen abiertas sus preguntas 1 a 5. La 2 (qué significa `factor_pico_crecida` y cómo se compone el pico con el caudal base) y la 5 (clase de la lámina permanente y de la evaporación libre) son clasificaciones que puede decidir el usuario antes del spike R-04; la 4 (piso) y la calibración van al spike.
