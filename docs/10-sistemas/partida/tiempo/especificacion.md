---
titulo: Tiempo de juego
sistema: partida/tiempo
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - prototypes/duracion-del-dia/INFORME.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/partida/tiempo/revisiones.md
---

# Tiempo de juego

## Resumen
El reloj y el calendario de la partida. Un día de 24 horas dura 10 minutos reales a 1x (cambio admin, 2026-11-30: antes 4); a 1x la noche pasa rápido y el trabajo algo más deprisa. Una estación tiene 15 días y un año, 60. El jugador pausa o elige 0,1x, 0,25x, 1x, 5x o 50x, y hay pausa automática cuando aparece un aviso crítico nuevo. Separa el reloj del día (lo que se ve de los colonos: horas, rutina, andar y niveles de necesidad, a su ritmo) del reloj natural (los procesos lentos), de los **flujos de la actividad** (lo que los colonos sacan o meten del mundo, ×k con k = `factor_calendario`), de los eventos y de las muestras por día de juego (el tiempo del día de clima): con `factor_calendario`, un año de calendario vale un año natural para las tasas del agua, las plantas y la edad (salvo el año 1, algo más corto porque empieza a `hora_inicio_h`) y también para lo que producen y consumen los colonos. La luz del día la especifica `interfaz/ciclo-de-luz` a partir de la hora que da tiempo.

> **Referencia rápida** — Capa: `Base` · Prioridad: `MVP` · Depende de: `Ninguno (débil: colonos/necesidades, interfaz/avisos, partida/opciones-y-mods)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §5 Mundo y escala, Tiempo (D18): "Un día de juego dura 4 minutos reales a velocidad 1 […]; una estación tiene 15 días y un año, 60. Hay pausa y tres velocidades (1x, 5x y 50x)" (la descripción no se toca; el usuario añadió el 2026-11-30 las velocidades lentas 0,25x y 0,1x, regla 7). La pregunta 1 de §10 la cerró el usuario el 2026-11-24.
- §3 Bucle principal: las estaciones estructuran el trabajo del campo y el balance del agua, y el verano es la estación crítica (Estacional); la sucesión ecológica se mide en años de juego, no en días (Largo plazo); los colonos crecen, envejecen y mueren (Generacional).
- §6 Ciclo de vida, y D31 (el tiempo libre como eje de progreso), que exigen que el día del colono se pueda leer.
- Prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`, PROCEED, 2026-11-24; el día pasó de 4 a 10 min por decisión del usuario del 2026-11-30, tras `prototypes/vida-de-un-colono`; la descripción, §5 D18, dice aún 4 minutos y la edita el usuario): día de 4 min a 1x, estaciones de 15 días, noche acelerada, trabajo algo reducido, edad acoplada al calendario y velocidades del orden de 50x para ver generaciones.

## Visión general
El tiempo es el reloj y el calendario de la partida. Cuenta horas, días, estaciones y años, decide cuánto tiempo real dura cada tramo del día, y deja al jugador pausar y cambiar la velocidad. Es una capa interna: los sistemas que avanzan por paso, por día, por estación o por año leen de él la fecha y reciben sus cambios de día, estación y año. Y es algo que el jugador ve: la luz del día, la estación en el paisaje y la rutina de los colonos.

Además, el día se ve a su ritmo pero cuenta por k días: lo que los colonos producen, consumen, construyen y cargan en un día de juego vale k = `factor_calendario` días de actividad (regla 4), para que colonos y naturaleza vayan al mismo ritmo calendario. El trabajo se ve k veces más deprisa que el andar (decisión del usuario, 2026-11-30, opción C).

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
4. **Cinco clases de procesos** (elección del usuario, 2026-11-24; la cuarta, la muestra por día de juego, por decisión del usuario del 2026-11-26 en la segunda revisión de `mundo/clima`; la quinta, los flujos de la actividad, por decisión del usuario del 2026-11-30, opción C de `propuesta-tiempo-observable.md`, adoptada). Cada especificación dice a qué clase pertenece cada uno de sus procesos y parámetros.
   - **Reloj del día (lo visible).** Lo que se ve dentro de un día, en tiempo de mundo y sin escalar (×1): las horas de la rutina (dormir, comer, ir, volver, el ocio), la velocidad de andar, el nivel de las necesidades dentro del día, las horas de agotamiento letal, la dieta de los últimos días, la luz y el movimiento del agua superficial. **El caducado de la comida sale de esta clase** y pasa a tasa lenta (`[PREGUNTA: aplicada la recomendada — la caducidad pasa a tasa lenta (por día natural × k)]`).
   - **Flujos de la actividad (×k).** Todo lo que la actividad de los colonos saca o mete del mundo y de las existencias: producción (tala, cosecha, minería, excavación), consumo (comida, agua y leña retiradas), avance de obras (horas de trabajo por unidad), carga por viaje, práctica (ya escala hoy) y desgaste por uso. Se escriben con cifras reales por día natural y se aplican multiplicadas por k = `factor_calendario` (F2), sin parámetro nuevo (decisión del usuario, 2026-11-30). **El trabajo se ve a ritmo k (opción C):** cada acto dura 1/k de lo que dura en la realidad (una tala de 1 h dura 9,9 min de mundo), se ve y cambia una sola cosa; el fardo lleva k cargas y la ración retirada vale k raciones. Un factor común conserva los balances entre flujos humanos (producir y consumir, talar y quemar, excavar y cobrar escalan igual) y hace reales los cocientes con la naturaleza. Quedan fuera de k los estados (niveles de necesidad, muerte por frío tras `horas_agotado_letal`, dieta de los últimos días): un colono sin comida sigue muriendo hacia el tercer o cuarto día de juego, abstracción aceptada. Un acto discreto con k no entero (6,0875 = 1461/240) se reparte con un acumulador racional determinista: 6 unidades en la mayoría de los actos y 7 en uno de cada ~11,4; su tipo es del ADR, como F2. Los dueños de cada flujo (necesidades, trabajo, recolección, obras, mineria, terraformacion, edificios, almacenamiento, caminos, hidrología, generación del mapa, inicio-y-fin) reescriben sus cifras por día natural × k; sus especificaciones son de otras sesiones (nota del informe).
   - **Tasas lentas (reloj natural).** Procesos continuos y lentos: evaporación (ET0), percolación, humedad lateral, acuífero, volumen del río que entra al valle, crecimiento de plantas y cultivos, sucesión, suelo, edad y aprendizaje por años. Se escriben por día natural, con cifras reales y citables, y se aplican multiplicadas por `factor_calendario` (F2): un día de juego equivale a `factor_calendario` días naturales, y un año de calendario, a un año natural.
     - Tiempo da el contador de días naturales, que avanza con cada paso de simulación. Cada sistema aplica sus tasas lentas con su propia cadencia: hidrología, la mayoría una vez por día de juego, en su paso diario (su F0). Un **paso diario** aplica la diferencia del contador desde el cierre anterior (el primer día, desde el inicio de la partida, con el contador en 0): `factor_calendario` días naturales de golpe, salvo el primer día, que es parcial (regla 3: 4,565625 con inicio a las 6:00). Un **paso de simulación** aplica solo los segundos de mundo que avanza.
     - Una tasa lenta también puede aplicarse por paso de simulación, escalada por `factor_calendario`. Es el caso de la entrada del río (hidrología F1): entra en cada paso como caudal × `factor_calendario` × `paso_mundo_s`, y el primer día parcial sale solo.
   - **Eventos (día de juego).** Cosas que ocurren unas veces por estación o duran unos días. No se escalan: ni su número, ni su duración, ni su cantidad. Su número por estación lo fija su especificación.
     - Las tormentas (de `mundo/clima`, su regla 4): cada una cae en un día de juego con su lámina, repartida en su duración (1–3 h por ahora), que aplica hidrología.
     - **Excepción a S1 solo para el agua** (decisión del usuario, 2026-11-29; ADR-0001 D6 y D14): durante una tormenta, los subpasos de un paso del mundo pueden repartirse en varios fotogramas para mantener 60 fps. El paso sigue siendo atómico y su resultado, idéntico; se pierde tiempo real (presupuesto de 10 ms de agua por fotograma).
     - El pico de crecida: un volumen de agua propio, en cifras reales, que entra durante `dias_pico_crecida` días de juego. No es un multiplicador del caudal escalado (decisión del usuario, 2026-11-24; su calibración es de hidrología y del spike R-04).
   - **Muestra por día de juego** (decisión del usuario, 2026-11-26). Un valor que se fija una vez por día de juego y vale todo ese día. No es una tasa lenta ni un evento: no se escala con `factor_calendario`, y su persistencia va de un día de juego al siguiente. Es el tiempo del día de `mundo/clima` (temperatura, viento y humedad; sus reglas 6 a 8). Por eso, con otro `dias_por_estacion`, cambian cuántos días naturales dura una racha y cuántos días de una condición (Helada, Calor) tiene una estación, y se acepta; quien cuente esos días los cuenta en días de juego. No entra en el invariante de abajo, que es solo de las tasas lentas.
   - **Invariante de los flujos de la actividad** (nuevo, 2026-11-30): el total anual de cada flujo de actividad no depende de `dias_por_estacion`, como ya pasa con las tasas lentas: un adulto come 1,5 kg × 365,25 = 548 kg al año con cualquier calendario. Un mod que cambie `dias_por_estacion` cambia k, y los totales anuales no se mueven. Con k alto (`dias_por_estacion` = 10, k = 9,13) una tala de 1 h dura 6,6 min de mundo y sigue cabiendo en los pasos de 60 s; ninguna acción debe bajar de un paso (validación de los dueños de cada flujo).
   - **Invariante, por proceso.** Con el mismo forzamiento, el total de una estación de cada tasa lenta aplicada en pasos diarios no se aparta del de la referencia en más de `tolerancia_balance_frac` × máx(|total de referencia|, piso absoluto).
     - **Referencia** (decisión del usuario, 2026-11-24): la misma tasa integrada en subpasos tan finos que partirlos por la mitad cambia el total menos de `tolerancia_balance_frac` / 10. Es la solución convergida, no un esquema concreto: no depende de que los días naturales de un día de juego sean enteros.
     - **Mismo forzamiento:** la misma entrada, y las tormentas en los mismos días. Una tormenta de fracción f de la estación (f racional, 0 ≤ f < 1) cae en el día de juego ⌊f × `dias_por_estacion`⌋ + 1, calculado con enteros, y la referencia la aplica entera en el instante en que empieza ese día. Es la regla para comparar calendarios distintos; en una partida, `mundo/clima` sortea los días de las tormentas con la semilla (su regla 4).
     - El piso absoluto lo fija cada sistema para su magnitud (hidrología, en mm por celda). Cómo lo consigue el juego (solución exacta, subpasos u otra) es de arquitectura (→ ADR).
   - **El valle entero no es invariante.** El agua superficial va con el reloj del día, así que su área mojada y lo que evapora o pierde por el lecho cambian con el caudal por día de juego. Cuánto cambia el valle con `dias_por_estacion` lo mide el spike R-04.
   - El riego, el acarreo de agua y el consumo de los colonos son ahora flujos de la actividad (×k, como la demanda de agua de las plantas, que es una tasa lenta ×k): la pregunta 2 queda resuelta en lo esencial, porque un colono mueve k veces más agua por día de juego y el cociente con la demanda de un cultivo es el real. El reparto fino (cuánta agua mueve un colono por hora) lo fijan `colonos/necesidades` y `agua/riego` con cifras reales por día natural.
5. **Edad acoplada al calendario** (prototipo D18). La edad avanza con el contador de días naturales (regla 3, F2): un año por cada año de calendario a partir del año 2. El año 1 es más corto por el primer día parcial, así que la edad va siempre esa parte por detrás del calendario: 0,25 días de juego (1,52 días naturales) si la partida empieza a las 6:00. La edad no es un proceso con fase: es una función del contador de días naturales que se evalúa al leerla, con el contador que ve quien la lee (regla 12, «Contador y fecha dentro del paso»). Entre pasos sale del contador, como la fecha, así que el colono cumple años tras el paso en que el contador llega a su valor (decisión del usuario, 2026-11-25, undécima revisión). La edad es de `colonos/ciclo-de-vida`; tiempo solo le da el reloj.
6. **Ritmo del día por franjas, solo a 1x** (elección del usuario, 2026-11-24).
   - Un día dura `duracion_dia_real_s` segundos reales a velocidad 1.
   - A velocidad 1, ese tiempo se reparte entre franjas horarias fijas de `data/`, cada una con un peso (F1). Propuesta: la noche (22–6 h) con peso bajo, que casi no se ve; las dos jornadas de trabajo (7:30–12 y 13:30–17) con peso 0,6, algo reducidas; el resto con peso 1.
   - A las demás velocidades no hay franjas: todas las horas duran lo mismo. Así se abarata la noche a velocidad alta (F4) y la luz no parpadea (`interfaz/ciclo-de-luz`).
   - Las franjas dependen solo de la hora, no de lo que hagan los colonos, y ninguna regla de la simulación las lee: solo cambian cuántos pasos se hacen por segundo real. Se eligen para que coincidan con el horario por defecto que fije `colonos/necesidades`. La jornada propia que un edificio puede configurar (`colonos/necesidades`, regla 5b; decisión del usuario, 2026-11-28) no cambia estas franjas: el ritmo sigue el horario por defecto (pregunta 20 de necesidades, recomendada).
   - Cada franja es un intervalo [inicio, fin): contiene su hora de inicio y no la de fin. Sus límites son múltiplos de `paso_mundo_s`, así que un paso nunca cruza el límite de una franja y pertenece a la franja de su hora de inicio.
7. **Velocidades** (elección del usuario, 2026-11-24; ampliada el 2026-11-30). Pausa y cinco velocidades, 0,1x, 0,25x, 1x, 5x y 50x, una por tecla (`interfaz/camara-y-controles`). Las dos lentas (decisión del usuario, 2026-11-30, tras probar `prototypes/vida-de-un-colono`) sirven para observar a los colonos. **1x es la velocidad de referencia**: la única con franjas (regla 6), la de la precisión de reloj de minutos de 10 en 10 y la velocidad elegida al cargar o empezar (CA-36); ya no es «la primera» de la lista. Las lentas no tienen franjas: todas las horas duran lo mismo y la noche no se acelera (`[PREGUNTA: aplicada la recomendada: regla existente de «franjas solo a 1x»; así el colono se observa a ritmo uniforme y la luz no parpadea]`). El atraso, el ciclo de luz y su parpadeo no cambian (se pierde tiempo real, no pasos). Espacio alterna sobre el estado pedido (Estados): en Corriendo pausa, y En pausa o En pausa automática reanuda a la velocidad elegida; en Detenido no hace nada. El botón de pausa no alterna: solo pausa (requisitos de interfaz). Las teclas de tiempo actúan al pulsarse, no con la repetición de tecla. La velocidad divide el tiempo real que dura un día entero (F3). Con los valores propuestos:
   - a 1x, un día dura 10 min y un año, 10 h (con el día de 600 s, decisión del usuario, 2026-11-30; antes 4 min y 4 h);
   - a 0,25x, un día dura 2.400 s (40 min) y a 0,1x, 6.000 s (100 min), sin franjas: cada hora, 100 s y 250 s;
   - a 5x, un año dura 2 h; a 50x, un año dura 12 min, una generación (de 0 a 16 años) unas 3,2 h, un bosque maduro (20 años) 4 h y tres generaciones (unos 50 años), unas 10 h.
   El **modo adaptativo** (`interfaz/camara-y-controles`, regla 21) no es una velocidad: frena el reloj al seguir a un colono que anda para verlo a N veces lo real y vuelve a la velocidad elegida al pararse. Es presentación: solo cambia cuántos pasos se hacen por segundo real, como las franjas (regla 10), y no cambia el resultado. Con k, a 1x un colono se ve a ~216 m/s andando (a 0,1x, ~21,6 m/s) y un trabajo, k veces más deprisa que el andar.
   Es lo que pedía el prototipo para que las generaciones (pilar 5) y la sucesión (pilar 1) se vean en una partida.
8. **Pausa.** En pausa no avanza nada de la simulación. La cámara, la selección, la interfaz y las herramientas de trazado siguen funcionando (`interfaz/camara-y-controles`, regla 9; `interfaz/herramientas-de-trazado`, regla 8). Las órdenes dadas en pausa se aplican en el primer paso tras reanudar, en el orden en que se dieron; hasta entonces están **en cola** y la vista las marca así (con `interfaz/herramientas-de-trazado`). "En cola" es una orden ya dada; un plano que aún no se ha confirmado no lo es.
   - Una orden dada con el juego corriendo que aún no se ha aplicado porque el jugador pausa antes de su paso también queda en cola, con su marca, y se puede retirar.
   - Hasta reanudar, el jugador puede retirar una orden en cola (decisión del usuario, 2026-11-24; `interfaz/herramientas-de-trazado`, regla 8). Retirar quita solo esa orden; las demás conservan su orden (decisión del usuario, 2026-11-25, séptima revisión).
   - **Orden que deja de ser válida** (decisión del usuario, 2026-11-25, séptima revisión). Cada orden se valida otra vez al aplicarse. Si ya no es válida (por ejemplo, un camino que se une a un nodo que una orden anterior de la cola no llegó a crear, o una orden que dependía de una retirada), se rechaza en el paso en que intenta aplicarse (para una orden en cola, el primero tras reanudar), sin cambiar el estado. Entra en el registro con el resultado «rechazada» (regla 10) y da un aviso que la nombra y dice el motivo; si se rechazan varias en el mismo paso, el aviso es uno solo que las agrupa. Ese aviso es informativo: no es crítico ni provoca pausa automática (decisión del usuario, 2026-11-25, octava revisión). Las siguientes de la cola se aplican igual, cada una con su validación.
   - La cola solo contiene órdenes del jugador. Los comandos pendientes de sistemas y mods (regla 12) no se ven en ella ni se pueden retirar.
   - Al guardar en pausa, las órdenes en cola se guardan con la partida y, al cargarla, siguen en cola: se aplican en el primer paso tras reanudar (decisión del usuario, 2026-11-24).
9. **Pausa automática** (elección del usuario, 2026-11-24). Si la opción está activa (por defecto sí), el juego se pone en pausa cuando **aparece** un aviso crítico nuevo. Qué avisos son críticos lo decide `interfaz/avisos`.
   - Salta por aparición, identificada por el aviso: un aviso que sigue activo no vuelve a pausar. Solo vuelve a pausar si se resuelve y aparece de nuevo, o si **escala**: un aviso informativo que pasa a crítico (`interfaz/avisos`, regla 2) cuenta como una aparición para la pausa automática, con el mismo enfriamiento (decisión del usuario, 2026-11-26).
   - **Sin bucles** (decisión del usuario, 2026-11-24). `interfaz/avisos` debe dar histéresis a sus avisos críticos, para que un valor que oscila en torno a su umbral no los haga aparecer y desaparecer cada día. Además, un aviso que reaparece menos de `enfriamiento_pausa_auto_dias` días de juego después de la última pausa automática que causó no vuelve a pausar; se muestra igual. A los `enfriamiento_pausa_auto_dias` días justos ya pausa. Ese valor se ajusta con un prototipo.
   - El enfriamiento es de cada aviso, por su **clave de identidad** (`interfaz/avisos`, regla 4), no por el identificador propio de cada aparición: un aviso que reaparece con la misma clave está en el mismo enfriamiento, y uno con otra clave pausa siempre (decisión del usuario, 2026-11-26). Solo lo abre una pausa automática que de verdad ocurre; si en el mismo paso gana Pausar (Estados), no se abre. Es un dato de la presentación: no se guarda, y al cargar no hay ninguno abierto.
   - La pausa se aplica al terminar el paso en que apareció el aviso: después de ese paso no se ejecuta ninguno más, aunque el fotograma tuviera más previstos. El aviso y la pausa se publican en el fotograma en que termina el tramo real del paso, o, si el paso se ejecuta con atraso, en el de su ejecución (Estados, Definiciones, «Cuándo termina un paso»).
   - Si en el paso en que un aviso aparece en enfriamiento hay pausa automática por otro aviso, el que estaba en enfriamiento se muestra junto a los causantes, sin la marca de que no ha pausado (el juego está en pausa). La marca solo sale cuando en ese paso no hubo pausa automática.
   - **Guarda contra el reflejo** (decisión del usuario, 2026-11-24). La guarda es el intervalo [t_efecto, t_fin) reales:
     - t_efecto es el instante en que termina el tramo del paso que pausa (s_k + d_k, «Cuándo termina un paso»); el fotograma en que la pausa se ve, t_f, es posterior o igual;
     - t_fin = t_efecto + `guarda_reanudar_tras_pausa_auto_ms`; si el paso se publica con atraso (en un fotograma posterior al primero con t ≥ s_k + d_k), t_fin = t_f + `guarda_reanudar_tras_pausa_auto_ms`, para que la guarda no se gaste antes de que la pausa se vea (decisión del usuario, 2026-11-25, decimonovena revisión);
     - cada pulsación se mide con su propio instante, no con el del fotograma que la procesa;
     - excepción: una pulsación procesada en el fotograma t_f en que la pausa se ve cuenta como dentro de la guarda y no reanuda, aunque su instante sea anterior a t_efecto. Así la pausa siempre llega a verse y su enfriamiento se abre (decisión del usuario, 2026-11-25, vigésima revisión, opción a; CA-18d(s)).

     Dentro de la guarda, ninguna acción de teclado que reanude actúa: ni Espacio, ni las teclas de velocidad, ni la activación por teclado de un botón de velocidad (el de pausa no reanuda: requisitos de interfaz). Durante la guarda solo reanuda un clic de puntero en un botón de velocidad, porque es deliberado; pasada la guarda, el teclado reanuda como siempre (propuesta de la séptima revisión). Las teclas que no reanudan (mover la cámara, Ctrl+Tab, aceptar un diálogo) funcionan igual y no cuentan como intento. Si se intenta reanudar por teclado durante la guarda, el indicador lo dice con texto, que se mantiene al menos `aviso_guarda_visible_s` reales.
     - La guarda va por tiempo, no por estado (decisión del usuario, 2026-11-25, decimoquinta revisión): si durante ella el jugador pasa a En pausa con el botón de pausa (clic o activación por teclado, que no reanudan y actúan), la guarda sigue hasta su plazo y el teclado no reanuda antes. Una pausa manual sin pausa automática previa no tiene guarda.
   - Al reanudar, se vuelve a la velocidad elegida.
   - El jugador la desactiva en `partida/opciones-y-mods`.
   - **Menú de opciones** (Cambio admin 2026-11-30, `opciones-y-mods` reglas 2 y 8): abrir el menú de opciones en partida pide **Pausar** (Estados) y cerrarlo **no reanuda** el tiempo: el jugador reanuda con los controles de velocidad. No hay opción de velocidad en el menú: la velocidad se elige solo con los controles del tiempo.
10. **La velocidad no cambia el resultado.**
    - **El registro de órdenes** guarda solo lo que entra de fuera de la simulación: las órdenes del jugador. Los comandos que emiten los sistemas y los mods en respuesta al estado no se registran, porque al repetir la partida se vuelven a emitir igual; registrarlos los aplicaría dos veces.
    - Un paso de simulación no se parte. Cada orden se sella con el número del **próximo paso que se va a ejecutar**, y se aplica al empezar ese paso: dada con el juego corriendo, en el paso siguiente; dada en pausa, en el primero tras reanudar.
    - Una orden entra en el registro cuando se aplica, con su paso y su resultado (aplicada o rechazada, regla 8). Al repetir la partida, una orden rechazada se vuelve a rechazar igual. Una orden en cola que se retira (regla 8) no deja rastro en el registro ni en el estado.
    - Un comando de un sistema o de un mod también se valida al aplicarse. Si ya no es válido (por ejemplo, porque un comando anterior del mismo paso cambió el estado), se rechaza sin cambiar el estado y queda como error de su emisor. No entra en el registro ni da aviso al jugador: al repetir la partida se vuelve a emitir y a rechazar igual (decisión del usuario, 2026-11-25, novena revisión).
    - Dentro de un paso, las órdenes y los comandos se aplican en un orden total y estable: primero por origen, en un orden fijo entre el jugador, los sistemas y los mods, y dentro de cada origen por número de secuencia; nunca por el orden de llegada. Qué orden entre orígenes y cómo se numeran es del ADR.
    - Los mods emiten igual al repetir solo si son deterministas: no leen el reloj del sistema ni un azar global, sino el que les da `TheGrass.ModApi` (→ ADR).
    - Pausar, reanudar y elegir velocidad no son órdenes de la simulación ni entran en el registro: solo cambian cuándo se ejecutan los pasos.
    - Con la misma semilla y el mismo registro de órdenes, la partida evoluciona igual a cualquier velocidad, con o sin franjas y con pausas en cualquier momento. La pausa no consume pasos ni números aleatorios.
    - En qué paso cae una orden del jugador depende de cuándo la da en tiempo real. Por eso la garantía es sobre el registro de órdenes, no sobre dos partidas jugadas a mano.
    - La simulación avanza en pasos fijos de tiempo de mundo; la velocidad y las franjas solo cambian cuántos pasos se hacen por segundo real (→ ADR).
11. **Velocidad real limitada por el equipo.**
    - Si el equipo no puede mantener la velocidad efectiva (Estados), el juego va más lento. Nunca se saltan pasos ni cambian los resultados: lo que se puede perder es tiempo real, no pasos. El atraso se recupera en ráfagas de pasos solo hasta el tope por fotograma («Cuándo termina un paso»); el atraso que el tope no permite recuperar se pierde (decisión del usuario, 2026-11-25, decimoséptima revisión): el reloj de pasos salta sin ejecutar pasos, y el paso siguiente es el mismo que habría sido. También se pierde el tiempo real de los pasos pendientes cuando se pausa o se cambia de velocidad con atraso («Acciones con atraso»). La secuencia de pasos y sus resultados son, por tanto, los mismos en cualquier equipo (comprobado el 2026-11-25; Preguntas abiertas, 5). El calendario avanza por pasos, nunca por el reloj de pared.
    - La **velocidad real** es la efectiva multiplicada por la razón entre el tiempo de mundo que ha avanzado y el que tocaba avanzar, en los últimos `ventana_velocidad_real_s` segundos reales en Corriendo. «Tocaba avanzar» es el tiempo de mundo que F1 asigna a ese mismo tiempo real a la velocidad efectiva, integrando las franjas: sin F1, a 1x la noche marcaría unas 9 veces el promedio del día y el trabajo 0,92, y CA-21c fallaría. El atraso perdido cuenta como no avanzado. Las dos cantidades se miden en tiempo de mundo continuo, incluida la parte del paso en curso, no contando pasos enteros: a 1x de día hay unos 10 pasos en la ventana, y contar pasos movería la razón un 10 % solo por la fase. Así no cambia por las franjas ni por el redondeo, solo por el equipo. La velocidad real publicada nunca supera la efectiva: es el mínimo entre la medida y la efectiva, así que si una ráfaga de recuperación del atraso hace que la medida pase de la efectiva, se publica la efectiva; mientras la medida siga por debajo, se publica la medida (decisión del usuario, 2026-11-25).
    - **Tiempo de mundo avanzado** en un instante t: el del reloj de pasos menos lo pendiente. Sin pasos pendientes, el del inicio del paso cuyo tramo contiene t más la fracción (t − s_k) / d_k de `paso_mundo_s`; con pasos pendientes, el del inicio del primero sin ejecutar. Se mide así, no con la hora publicada, para que el retraso de publicación (hasta un fotograma) no mueva la razón en los cambios de franja.
    - La ventana empieza de cero cuando cambia el estado efectivo: al cambiar de velocidad, al pausar y al reanudar, en el fotograma en que la acción hace efecto (Estados, Definiciones, «Cuándo termina un paso»). Una acción pedida que se anula no la reinicia. En pausa no se muestra la velocidad real. Al reanudar o cambiar de velocidad, mientras la ventana no está llena no se publica un valor nuevo; si el indicador estaba visible antes, muestra el texto "midiendo".
    - La interfaz la muestra cuando baja de `umbral_velocidad_real_frac` veces la efectiva y la oculta cuando vuelve a superar `umbral_velocidad_real_ocultar_frac`, para que no parpadee.
    - Es un dato de la presentación: no se guarda ni cambia el estado de la simulación.
    - Por lento que vaya el equipo, la cámara y la interfaz siguen respondiendo: los pasos de un fotograma tienen un tope (→ ADR).
    - **Latencia acotada.** Un paso no se parte, así que pausar o cambiar de velocidad tarda hasta un paso en notarse. Por eso un paso no puede durar más de `paso_real_max_s` reales a ninguna velocidad: la validación rechaza los datos en que `seg_por_hora` (F1) × `paso_mundo_s` / 3.600 lo supera (con los valores propuestos y un paso de 60 s, a 1x como mucho 0,753 s; con un día de 900 s, una franja de peso 1 de 0,5 h y el resto a peso 0,02, 15,5 s, que se rechaza). Se compara de forma exacta, sin error de redondeo: `duracion_dia_real_s` × peso × `paso_mundo_s` ≤ `paso_real_max_s` × Σ × 3.600.
      - Con las franjas propuestas (Σ = 13,28 h), un paso de 60 s y `paso_real_max_s` = 1, el día más largo que valida es de 796,8 s, no 900; con todas las franjas a peso 1, 900 s dan 0,625 s y valen.
      - Limita también al ADR: con el día de 600 s y las franjas propuestas, a 1x `paso_mundo_s` no puede pasar de unos 79,7 s (3.600 × `paso_real_max_s` × 13,28 / 600); a 0,1x, de 14,4 s (a 0,25x, de 36 s). Como además divide 1.800 (Pendiente de arquitectura), como mucho 12 s con `paso_real_max_s` = 1 (con el día de 240 s eran 36 s por la misma razón). Con un paso de 60 s, a 1x el paso dura 0,753 s reales en las franjas de peso 1 y la validación lo rechaza solo a 0,25x (1,667 s) y a 0,1x (4,167 s). `[PREGUNTA: aplicada la recomendada — la validación comprueba la latencia en todas las velocidades; lo fija el ADR del bucle de pasos, que elegirá `paso_mundo_s` ≤ 12 s o subirá `paso_real_max_s` a ≥ 4,167 (rango 0,5–2 hoy), o exceptuará las velocidades lentas, que no se usan para avanzar el calendario]`
    - El objetivo de coste (qué equipo y cuántos colonos deben sostener la velocidad máxima) es la [PREGUNTA 3].
12. **Avisos de calendario.**
    - El día cierra con el paso que termina a las 24:00. Ningún paso cruza la medianoche, porque la duración del paso divide 86.400 s (→ ADR).
    - En ese paso, tiempo anuncia el cambio de día; si coincide, en el mismo paso anuncia también el cambio de estación y el de año, siempre en ese orden: día, estación, año.
    - El anuncio de día lleva la fecha completa del día que se cierra (año, estación y día de la estación) y los días naturales que ha sumado ese día (la diferencia del contador desde el cierre anterior, regla 4). Los de estación y año llevan la saliente y la entrante.
    - **Fases del paso** (decisión del usuario, 2026-11-25, séptima revisión). Cada paso k sigue este orden:
      1. Se aplican las órdenes y los comandos pendientes, en el orden total de la regla 10.
      2. Corren los **procesos por paso** (andar, agua superficial, entrada del río…) con la fecha y la hora del **inicio** del paso, en un orden fijo que declaran las especificaciones de sus sistemas, igual que en la fase 3 (octava revisión). El último es el rescate por paso de caminos, que ve los cambios de la fase 1 y del agua de ese paso (decisión del usuario, 2026-11-25, octava revisión).
      3. Si el paso termina a las 24:00, tiempo anuncia los cambios y corren los **pasos diarios internos**: los procesos que la especificación de un sistema de la simulación declara diarios (hidrología F0; el uso, el decaimiento, el sendero, el barro y el reintento diario del rescate de caminos…). También son pasos diarios internos las reacciones de los sistemas de la simulación al cambio de estación o de año (suelo, vegetación, cultivos, el reinicio por estación del aviso de Cortado y del de isla del agua de caminos, que borra su lista de islas del agua avisadas; el reinicio por estación del registro de inundaciones avisadas de `interfaz/avisos`, que corre después de la evaluación de Inundado de hidrología del paso que cierra la estación, con la estación de la fecha del inicio del paso…), salvo clima (fase 5) (decisión del usuario, 2026-11-25, novena revisión). Corren en un orden fijo que declaran sus especificaciones (hidrología antes que caminos, porque el barro usa la humedad del día; caminos, Estados y transiciones, «Cadencias»), con la fecha del anuncio. **Orden de los sistemas del suelo y las plantas** (decisión del usuario, 2026-11-27; `mundo/suelo` y `ecologia/vegetacion`): hidrología → suelo → vegetación → cultivos. Suelo lee la humedad que acaba de cerrar hidrología y la cobertura y el aporte de materia orgánica que vegetación cerró el día anterior (un día de retraso en lo que suelo lee de vegetación); vegetación lee la fertilidad que acaba de cerrar suelo y la humedad de hidrología; cultivos corre después de vegetación. Caminos no se ordena con ellos. Cada uno ve lo que han escrito los anteriores de esta fase. Como el contador de pasos ya cuenta el paso k (ver «Contador y fecha dentro del paso»), el anuncio y los pasos diarios internos ven los días naturales hasta las 24:00 (4,565625 el primer día con inicio a las 6:00), aunque la fecha actual no cambie hasta la fase 5 (decisión del usuario, 2026-11-25, novena revisión).
      4. Después corren los **suscriptores externos**: los mods de código y cualquier otro que reaccione a un anuncio sin ser un paso diario interno. Leen el estado ya cerrado y no lo escriben: lo que quieran cambiar lo envían como comando. Corren en un orden estable por su identificador, no por el orden de carga. Si en el paso hay varios anuncios, se entregan por anuncio: primero el de día a todos sus suscriptores, por identificador; después el de estación y después el de año, igual (decisión del usuario, 2026-11-25, novena revisión). Los que no son mods emiten con el origen de los sistemas (regla 10).
      5. Avanza el reloj: la fecha y la hora actuales pasan a las del final del paso; si el paso cierra el día, al día nuevo, a las 00:00. Si el paso cierra el día, clima cambia en esta misma fase, a la vez que la fecha y en el orden de su regla 15: pasa a la estación y al año nuevos, si cambian (decisión del usuario, 2026-11-25, octava revisión); sortea el tipo de año y las tormentas, si empieza un año o una estación; sortea el tiempo regional del día nuevo, y calcula la foto del microclima del día nuevo con lo que cerraron los pasos diarios internos de la fase 3 (`mundo/clima`, regla 15; propagación del 2026-11-26). Clima cambia así cada día, no solo con la estación y el año, y ninguno de esos cambios es un paso diario interno. Clima no tiene procesos por paso: dentro del día no cambia. Clima es el único sistema que cambia en esta fase.
      6. Se evalúan los avisos críticos del paso (regla 9).
    - **Contador y fecha dentro del paso** (decisión del usuario, 2026-11-25, décima revisión). La regla es la misma en todos los pasos, cierren el día o no:
      - el contador de pasos suma el paso k al terminar la fase 2;
      - la fecha y la hora que leen las fases 1 a 4 son las del inicio del paso; la fase 5 las avanza;
      - por tanto, los días naturales que leen las fases 1 y 2 son los del inicio del paso, y los que leen las fases 3, 4, 5 y 6, los del final del paso;
      - entre dos pasos, la fecha, la hora y los días naturales salen todos del contador, sin desfase;
      - un proceso por paso no calcula lo que le toca como diferencia del contador desde su último uso, porque en la fase 2 el contador aún no cuenta el paso k: aplica los segundos de mundo del paso (regla 4). La diferencia del contador es solo de los pasos diarios internos, en la fase 3.
    - En las fases 2 y 3, cada proceso escribe solo el estado que su especificación declara como suyo. Lo que quiera cambiar de otro sistema lo envía como comando. La posición de un colono es de `colonos/transporte` (regla 1): `logistica/caminos` (rescate), `partida/inicio-y-fin` (fundadores) y `colonos/ciclo-de-vida` (nacimientos) la cambian enviándole un comando de colocación (C-A11, revisión cruzada 2026-11-30).
    - **Todo comando emitido en el paso k**, en cualquier fase y por cualquier origen, se aplica en la fase 1 del paso k + 1.
    - **Crédito de tiempo (C2, admin 2026-11-30; decisión del usuario):** lo que se retrasa un paso es el efecto en el mundo, no el tiempo del colono. Un colono que acaba un tramo de movimiento dentro del paso k conserva el tiempo de movimiento que le sobró del paso y lo gasta en el tramo siguiente, que empieza cuando el comando se aplica en la fase 1 del paso k + 1. Así un viaje corto no pierde tiempo por la granularidad del paso (con 10 m a 1,3 m/s, +0 % frente a +56 % a 12 s sin crédito); el retraso del efecto es de media paso/2 y como mucho un paso (`docs/30-investigacion/spike-bucle-entidades.md`, M9 y M10). No hay excepción para operaciones de un único dueño: no hace falta.
    - Por tanto, ningún proceso de las fases 1 a 4 ve la fecha nueva ni el clima nuevo (estación, año, tiempo del día y microclima) dentro del paso que cierra el día; la fase 6 (avisos) ya los ve. Los suscriptores externos de la fase 4 ven la fecha y el clima del día que se cierra. Al cerrar el último día de primavera, hidrología aplica la ET0 y la tormenta de primavera, y el último paso del día lleva el caudal de primavera (caso 5).
    - **Paso diario diferido** (C3, admin 2026-11-30; el usuario aceptó la recomendada): un paso diario interno que lee una foto del agua que llega R pasos después de la simulación (la lámina del núcleo del agua; ADR-0001, ADR-0002) no puede evaluarla en la fase 3 del paso que cierra el día. Los estados diarios del día d se evalúan en el paso R del día d + 1, en la fase 3 de ese paso, con la foto del último paso del día d y la fecha del anuncio del día d. Solo los pasos diarios que lo declaran así en su especificación (hoy, el paso diario de hidrología: estados, tramos cortados y días sin lámina, `agua/hidrologia`, F0) son diferidos; el resto corre en la fase 3 del paso que cierra el día. La numeración de fases de ADR-0001 se reinterpreta como subfases de la fase 2 (C1).
    - Si se guarda entre dos pasos cualesquiera (por ejemplo, en pausa a las 00:00 o a mitad del día), el guardado lleva la cola entera de comandos pendientes, de cualquier fase y origen, con su orden, y se aplican en el primer paso tras cargar y reanudar (decisión del usuario, 2026-11-24, quinta revisión; ampliada en la octava).
13. **Lo que el jugador no puede hacer:** retroceder el tiempo, saltar a una fecha, o cambiar la duración del día o de las estaciones durante una partida. Estos dos últimos valores viven en `data/` y los mods pueden cambiarlos antes de empezar.

### Estados y transiciones
**Definiciones** (decisión del usuario, 2026-11-25, decimocuarta revisión). El resto del documento usa estas palabras solo en este sentido:
- **Estado efectivo:** el estado de la tabla (Detenido, Corriendo, En pausa, En pausa automática) y, en Corriendo, la **velocidad efectiva**, la de los pasos. Fuera de Corriendo no hay velocidad efectiva: no hay pasos. Pausar y Elegir velocidad dados corriendo, y el aviso crítico nuevo, lo cambian al terminar el paso en curso (regla 11, latencia acotada; regla 9); si al procesar Pausar o Elegir velocidad hay pasos pendientes, en el fotograma de la acción («Acciones con atraso»). Las demás transiciones de la tabla lo cambian en el fotograma de la acción, porque no hay paso en curso.
- **Estado pedido:** el estado efectivo más lo que el jugador ha pedido y aún no ha hecho efecto. Fuera de esa espera, los dos coinciden. Todas las acciones de pausa y velocidad, por cualquier entrada, se aplican con la tabla sobre el estado pedido (nota «Estado pedido», abajo). La **velocidad pedida** es la del estado pedido cuando es Corriendo.
- **Velocidad elegida:** la del último Elegir velocidad aceptado. Cambia en el fotograma en que la acción se acepta, aunque aún no haya hecho efecto; no cambia en Detenido ni con una tecla que la guarda de la regla 9 bloquea. Es la velocidad a la que se reanuda. Empieza en 1x en una partida nueva y al cargar una guardada.
- **Al terminar el paso en curso,** el estado efectivo pasa a ser el pedido, salvo que en ese paso aparezca un aviso crítico nuevo que pausa (notas «Si en el mismo paso», abajo).
- **Cuándo termina un paso** (decisión del usuario, 2026-11-25, decimoquinta revisión; reloj de pasos, decimosexta revisión). Cada paso ocupa un tramo del reloj inyectado. Los pasos siguen un **reloj de pasos** que no espera a los fotogramas: el paso k empieza en el instante s_k, dura d_k (lo que da F1 con la velocidad efectiva y la hora de s_k) y s_{k+1} = s_k + d_k. El paso k se ejecuta en el primer fotograma con t ≥ s_k, y su resultado (la hora del final del paso, sus avisos, la pausa automática y el paso de lo pedido a efectivo) se publica en el primer fotograma con t ≥ s_k + d_k que no sea anterior al de su ejecución: aunque el bucle lo haya calculado antes, no se publica antes de s_k + d_k; y si se ejecuta con atraso, después de ese instante, se publica en el mismo fotograma en que se ejecuta. Ese fotograma (t_f) es el de efecto visible de las reglas 9 y 11 (la ventana de velocidad real empieza en él). La guarda de la regla 9 mide desde el instante s_k + d_k (t_efecto), porque una pulsación entre ese instante y el fotograma es posterior a la pausa, aunque se procese en el fotograma que la muestra; si el paso se publica con atraso, la guarda se alarga hasta t_f + guarda (regla 9). Con 50x y fotogramas de 16,7 ms, un fotograma ejecuta y publica varios pasos (CA-16): si el paso k+1 esperara al fotograma en que se publica el k, habría un paso por fotograma, unos 10x en lugar de 50x.
  - **Inicio del reloj de pasos.** El reloj no corre fuera de Corriendo. Cuando el estado efectivo pasa a Corriendo desde En pausa o En pausa automática (también la primera vez y tras cargar), el primer paso empieza en el instante del fotograma en que la acción hace efecto: s_k = t(f). La pausa no deja pasos pendientes ni atraso (regla 10: la pausa no consume pasos). Un cambio de velocidad corriendo sin pasos pendientes no reinicia el reloj: el paso siguiente empieza en s_k + d_k, con su d de la velocidad nueva. Con pasos pendientes, sí («Acciones con atraso»).
  - **Atraso que el tope no permite** (regla 11, decisión del usuario, 2026-11-25, decimoséptima revisión; aclarada al cerrar la pregunta 5). Si al empezar un fotograma hay N pasos pendientes (con s ≤ t y sin ejecutar), desde el k, y el tope de pasos por fotograma (→ ADR) permite T < N, se pierde el tiempo real de los N − T primeros tramos, no sus pasos: el paso k toma el instante en que empezaba el tramo N − T + 1 (s_k pasa a ser el antiguo s_{k+N−T}), el reloj sigue desde ahí con s_{j+1} = s_j + d_j, y el siguiente paso que se ejecuta sigue siendo el k. Los que caben se ejecutan en la ráfaga de este fotograma, hasta el tope.
  - **Acciones con atraso** (decisión del usuario, 2026-11-25, decimonovena revisión). Si al procesar una acción hay pasos pendientes, la acción es «en el mismo paso» que el último paso ya ejecutado, no que el del tramo que contiene t: Pausar y Elegir velocidad hacen efecto tras ese paso, y los pendientes no se ejecutan antes del efecto; su tiempo real se pierde como el que no cabe en el tope. Como hay pendientes, el tramo del último ejecutado ya terminó y ese paso ya está publicado (a más tardar en este fotograma, antes de procesar las acciones), así que el efecto es en el fotograma de la acción: ese es su t_f (reglas 9 y 11). Elegir velocidad reinicia entonces el reloj de pasos: el primero de los pendientes, que sigue siendo el siguiente que se ejecuta, empieza en s = t(f) de ese fotograma, con su d de la velocidad nueva. Sin pasos pendientes, el último ejecutado es el del tramo que contiene t (se ejecuta en el primer fotograma con t ≥ s_k), así que la regla es la misma que la de «Orden dentro de un fotograma» y la latencia es siempre de un paso como mucho (regla 11).
- **Orden dentro de un fotograma:** primero se ejecutan los pasos que tocan (con s ≤ t, hasta el tope; una pausa automática corta la ráfaga), después se publican los pasos cuyo tramo ha terminado o que se han ejecutado con atraso, y por último se procesan las acciones de ese fotograma. Así, «pasos pendientes» al procesar una acción son los que tocaban y no cupieron. Sin pasos pendientes, una acción procesada en un fotograma con s_k ≤ t < s_k + d_k es «en el mismo paso» que el k para las notas de abajo (con pasos pendientes, «Acciones con atraso», arriba) (t es el instante del fotograma en que se procesa, no el de la pulsación; la guarda de la regla 9 sí usa el de la pulsación): actúa sobre el estado pedido, y el cambio que pide hace efecto en la publicación de ese paso (la pausa, a su fin).

| Quién lo lee | Qué lee |
|---|---|
| El bucle de pasos, el reloj (su precisión, requisitos de interfaz), el texto de estado del indicador (Pausa, Pausa automática, Corriendo a i), la velocidad real y su ventana (regla 11), la luz congelada en pausa, el ambiente sonoro en pausa y la cola de órdenes (regla 8) | El estado efectivo y la velocidad efectiva |
| Los botones de tiempo y la marca de lo pedido, incluido el texto de lo pedido del indicador («Pausando…», «Cambiando a i…») (requisitos de interfaz) | El estado pedido, la velocidad pedida y la velocidad elegida |
| Reanudar (tabla; regla 9) | La velocidad elegida |

| Estado | Qué avanza | Pausar | Reanudar | Elegir velocidad i | Aviso crítico nuevo |
|---|---|---|---|---|---|
| Detenido | Nada del calendario (solo el asentamiento del agua) | Se ignora | Se ignora | Se ignora; la velocidad elegida no cambia | Sin cambio; se muestra |
| Corriendo (a la velocidad efectiva) | Todo | → En pausa | Sin cambio | → Corriendo a i | Con la opción activa y fuera del enfriamiento de ese aviso (regla 9) → En pausa automática; si no, sin cambio y se muestra |
| En pausa | Nada de la simulación; la cámara y la interfaz, sí | Sin cambio | → Corriendo a la velocidad elegida (si se llegó desde En pausa automática, por teclado solo pasada su guarda; regla 9) | → Corriendo a i (ídem) | Sin cambio; se muestra |
| En pausa automática | Igual que En pausa | → En pausa | → Corriendo a la velocidad elegida (por teclado, solo pasada la guarda de la regla 9) | → Corriendo a i (por teclado, solo pasada la guarda) | Sin cambio; se muestra |

- **Entradas:** una partida nueva empieza en Detenido, y al terminar el asentamiento pasa a En pausa. Cargar una partida no pasa por Detenido: entra directamente En pausa (caso 10).
- **Espacio**, sobre el estado pedido, es Pausar en Corriendo y Reanudar en En pausa o En pausa automática; en Detenido se ignora (regla 7).
- **Estado pedido** (decisión del usuario, 2026-11-25, duodécima revisión). Pausar y Elegir velocidad dados corriendo hacen efecto al terminar el paso en curso (Definiciones). Hasta entonces, todas las acciones de pausa y velocidad, por cualquier entrada (Espacio, las teclas de velocidad, un clic en un botón o su activación por teclado), actúan sobre el estado pedido, no sobre el efectivo (decisión del usuario, 2026-11-25, decimotercera revisión): Espacio pulsado dos veces antes de que la pausa haga efecto la anula, y la partida sigue corriendo, sin pausa ni cambio del reloj; Pausar y después Elegir velocidad i deja la partida Corriendo a i; Elegir velocidad i y después Pausar deja la partida En pausa con la velocidad elegida i. El botón de pausa es siempre Pausar, nunca Reanudar (requisitos de interfaz): sobre una pausa pedida no hace nada. Una pausa anulada no cuenta como Pausar en las notas de abajo. Lo pedido se marca en los botones desde el fotograma de la acción (requisitos de interfaz).
- **Elegir velocidad i** cambia también la velocidad elegida, salvo en Detenido y cuando la guarda de la regla 9 la bloquea (Definiciones). Si i ya es la velocidad efectiva y no hay nada pedido, el estado efectivo no cambia y la ventana de velocidad real no se reinicia (regla 11).
- **Avisos que ya estaban activos** al terminar el asentamiento o al cargar no cuentan como nuevos.
- **Si en el mismo paso** llega Pausar y aparece un aviso crítico nuevo, gana Pausar: el estado es En pausa y el aviso se muestra.
- **Si en el mismo paso** hay pedido Corriendo a i (Elegir velocidad dada corriendo, o una pausa anulada) y aparece un aviso crítico nuevo que pausa (regla 9), gana la pausa automática: el estado es En pausa automática, que abre el enfriamiento del aviso (regla 9), y la velocidad elegida sigue en i (Definiciones), así que al reanudar va a i (decisión del usuario, 2026-11-25, decimotercera revisión).
- **Pausar en En pausa automática** pasa a En pausa, pero el indicador sigue diciendo qué aviso causó la pausa automática hasta que el jugador lo visita o reanuda (requisitos de interfaz).

### Interacción con otros sistemas
Pausar, reanudar, elegir velocidad y la pausa automática son acciones del bucle de pasos, no órdenes de la simulación: no entran en el registro (regla 10). Nadie escribe la fecha directamente; solo avanza con los pasos.

| Sistema | Entra al tiempo | Sale del tiempo | Dueño |
|---|---|---|---|
| agua/hidrologia | Petición de reloj detenido durante el asentamiento | Fecha, estación, cambio de día con la fecha cerrada, `factor_calendario`, contador de días naturales | Tiempo (calendario y clases de procesos); hidrología (sus tasas, el pico de crecida y la clase de cada parámetro); las tormentas son de `mundo/clima` |
| mundo/clima | — | Fecha, estación, año, cambio de día y cambios de estación y año; `dias_por_estacion`. Clima cambia en la fase 5 de la regla 12, a la vez que la fecha, en cada paso que cierra el día (estación y año nuevos, sorteos, tiempo regional del día nuevo y foto del microclima); no tiene procesos por paso | Tiempo (calendario y fases); clima (tipo de año, tormentas, tiempo del día y microclima) |
| mundo/suelo (borrador), ecologia/vegetacion (borrador), agricultura/cultivos | — | Reloj natural, estación; cambios de estación y año (sus reacciones son pasos diarios internos, fase 3 de la regla 12), en el orden hidrología → suelo → vegetación → cultivos, con un día de retraso en lo que suelo lee de vegetación (regla 12) | Tiempo (calendario y fases); ellos (sus tasas y su orden relativo) |
| colonos/necesidades | Horario por defecto (para elegir las franjas) | Hora del día, cambio de día | Necesidades (el horario); tiempo (las franjas) |
| colonos/ciclo-de-vida, colonos/atributos-y-habilidades | — | Reloj natural (edad y aprendizaje por años) | Ellos (la edad y el aprendizaje) |
| produccion/recursos-y-materiales | — | Orden de los comandos y fases del paso (entradas, salidas y reservas); día de juego, para el deterioro cuando exista | Tiempo (el orden y las fases); recursos (sus existencias) |
| logistica/caminos | Orden de su paso diario: después del de hidrología (su «Cadencias»); el rescate por paso, último de la fase 2 | Fecha del inicio del paso (procesos por paso y rescate, fase 2); cambio de día y de estación (sus procesos diarios, el reintento del rescate y el reinicio por estación de los avisos de Cortado y de isla del agua, fase 3 de la regla 12) | Tiempo (las fases); caminos (sus procesos y su orden) |
| interfaz/camara-y-controles | Acciones de pausa y velocidad (Espacio, 1 a 5) | — | Cámara y controles (teclas); tiempo (lo que hacen) |
| interfaz/herramientas-de-trazado | Comandos dados en pausa; retirar una orden en cola | Si el estado efectivo es de pausa (con la pausa solo pedida, una orden se sella para el paso siguiente y no queda en cola hasta que la pausa hace efecto; regla 8); órdenes rechazadas al aplicarse, con su motivo (regla 8) | Tiempo (el estado de pausa y la cola); trazado (qué se valida y cómo se retira) |
| interfaz/avisos | Aparición o escalada a crítico de un aviso, con su clave de identidad; avisos con histéresis (regla 9) | Aviso de orden rechazada (regla 8); avisos que no pausaron, para su historial | Avisos (qué es crítico, cuándo aparece, su histéresis y el historial de avisos críticos); tiempo (la pausa y su enfriamiento) |
| interfaz/ciclo-de-luz | — | Hora y estación como fases continuas, estado efectivo (para congelar la luz en pausa) | Tiempo (el dato); ciclo de luz (la curva, el sol, el filtro y la luz fija) |
| partida/opciones-y-mods | Opción de pausa automática; opción de luz fija; `data/` de los mods | — | Opciones |
| partida/guardado | — | El contador de pasos (del que salen, entre pasos, la fecha, la hora y los días naturales; regla 12), el estado y el calendario de la partida: `hora_inicio_h`, `dias_por_estacion`, `duracion_dia_real_s`, las franjas y `paso_mundo_s` o la versión de la simulación. Todas las órdenes y comandos pendientes, de cualquier origen y en su orden: las órdenes en cola del jugador (regla 8) y los comandos emitidos en cualquier fase del último paso que aún no se han aplicado (regla 12). Además, lo que hace falta para el mismo hash al cargar: los mods y sus versiones, una huella de los `data/` de la partida, el azar y las secuencias, y el estado de cada sistema y mod (qué exactamente, → ADR y `partida/guardado`). La velocidad elegida y el enfriamiento de la pausa automática no se guardan (al cargar, 1x y sin enfriamiento) | Guardado |
| Presentación (paisaje, interfaz) | — | Hora y estación como fases continuas; estado efectivo y pedido; velocidad efectiva, elegida y real (Estados, Definiciones) | Tiempo (el dato) |

**Contrato con `agua/hidrologia`** (ya propagado, commit 1fde0ab, y completado en la revisión del 2026-11-24 en sesión independiente):
- el pico de crecida es un evento en cifras reales, no `factor_pico_crecida` × caudal escalado, y nunca empieza el día 1 (su regla 3, F1, F6). Sigue abierta su pregunta 2: si el factor da un aporte extra o el caudal total, y con qué volumen (311.040 o 233.280 m³ en un año normal);
- el asentamiento usa ya `factor_calendario`, y el primer día aplica (24 − `hora_inicio_h`) / 24 días de juego de tasas lentas (su regla 16 y F0; su pregunta abierta 1 sigue abierta);
- el paso diario usa la fecha del anuncio, no la actual (su F0);
- el invariante es por proceso, con la referencia convergida de la regla 4 y su piso absoluto en mm por celda (su regla 17 y su CA-28; el piso es su pregunta abierta 4). El CA-40 de tiempo prueba el mecanismo con un doble; el CA-28 de hidrología, sus procesos reales;
- las restricciones de sus parámetros que usan `dias_por_estacion` las valida su dueño: los días del pico, hidrología; las tormentas, `mundo/clima`, que es su dueño desde el 2026-11-26 (hidrología la comprueba también).

## Fórmulas

### F1. Segundos reales por hora de mundo

La fórmula `seg_por_hora` se define como:

`seg_por_hora(h, v) = duracion_dia_real_s × p(h, v) / (v × Σ_f (p(f, v) × horas_f))`

donde `p(f, v)` es el peso de la franja f si v es la velocidad de referencia (1x), y 1 en otro caso; `p(h, v)` es el de la franja que contiene la hora h. A las demás velocidades (también las lentas, 0,25x y 0,1x), por tanto, Σ = 24 y cada hora dura `duracion_dia_real_s / (24 × v)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| duracion_dia_real_s | float | 60–900 | s reales | data/ | Lo que dura un día entero a 1x |
| v | float | 0,1–100 | × | data/ (`velocidades`) | Uno de los valores de `velocidades`: en la validación, cada uno; en el bucle de pasos, la velocidad efectiva (Estados, Definiciones), así que el paso en curso no cambia de ritmo al pulsar (caso 4) |
| peso_f | float | 0,02–1 | — | data/ | Peso de cada franja; la franja de mayor peso pesa 1, así que el peso es una razón frente a ella |
| horas_f | float | 0,5–24 | h | data/ | Duración de cada franja; las franjas cubren las 24 h sin solaparse y sus límites son múltiplos de `paso_mundo_s` |
| Σ_f (p(f, v) × horas_f) | float | 0,97–24 | h | calculado | Día ponderado (24 a las velocidades sin franjas). La latencia acotada (regla 11) sube el mínimo que valida a `duracion_dia_real_s` × `paso_mundo_s` / (`paso_real_max_s` × 3.600): 7,5 h con un día de 900 s, un paso de 60 s y `paso_real_max_s` = 2 |

**Rango de salida** (con `franja_min_real_s` = 1; con su mínimo de 0,5, el de 1x baja a unos 0,07 s por hora):
- **A 1x:** de unos 0,09 s por hora a unos 928 s.
  - El mínimo se da con una franja de peso 0,02 de unas 11 h en un día de 60 s, donde el resto pesa 1: es la más corta que todavía dura `franja_min_real_s` (1 s).
  - El máximo, con una franja de 0,5 h y peso 1 en un día de 900 s, donde el resto pesa 0,02. Ese máximo lo rechaza la latencia acotada (regla 11): el máximo que valida es 3.600 × `paso_real_max_s` / `paso_mundo_s`, 60 s por hora con un paso de 60 s y `paso_real_max_s` = 1.
- **A otras velocidades:** de 0,025 s (100x, día de 60 s) a 375 s (0,1x, día de 900 s); con 5x, 7,5 s; con 0,25x y 0,1x y un día de 600 s, 100 s y 250 s (con 240 s, 40 s y 100 s).
  - La latencia acotada (regla 11) también vale a velocidades lentas: un paso dura `paso_mundo_s` × `duracion_dia_real_s` / (86.400 × v) s reales, así que a 0,1x con día de 600 s y un paso de 60 s dura 4,167 s (con 240 s, 1,667 s), más que `paso_real_max_s` = 1. `[PREGUNTA: aplicada la recomendada: la validación comprueba la latencia en todas las velocidades, sin excepción; con los datos propuestos (día de 600 s) exige un paso de mundo ≤ 12 s (divisor de 1.800 y de 86.400) o `paso_real_max_s` ≥ 4,167 (con 240 s: ≤ 36 s o ≥ 1,667); lo fija el ADR del bucle de pasos al elegir `paso_mundo_s`]`
- **Datos rechazados al validar:** un peso de 0, una franja de menos de 0,5 h de mundo o de menos de `franja_min_real_s` reales a 1x, un límite que no sea múltiplo de `paso_mundo_s`, franjas que no cubran el día, franjas sin ninguna de peso 1, un paso de más de `paso_real_max_s` reales (regla 11) y un máximo de F4 por encima de `pasos_por_s_max`.

**Ejemplo a 1x (propuesta):** noche 8 h × 0,06 = 0,48; trabajo 8 h × 0,6 = 4,8; resto 8 h × 1 = 8; Σ = 13,28 h.
- Resto: 600 × 1 / 13,28 = 45,18 s por hora; 361,4 s en total.
- Trabajo: 27,11 s por hora; 216,9 s entre las dos jornadas.
- Noche: 2,711 s por hora; 21,7 s en total.
- Comprobación: 361,4 + 216,9 + 21,7 = 600 s (con el día de 240 s eran 18,07, 10,84 y 1,084 s por hora).

**Ejemplo a otras velocidades:** a 5x, 5 s por hora (la noche dura 40 s); a 50x, 0,5 s por hora; a 0,25x, 100 s por hora (la noche dura 800 s); a 0,1x, 250 s por hora (2.000 s).

**Velocidad visible de andar** (1,5 m/s de mundo; k no la cambia): a 1x, 216 m/s uniforme (120 m/s en la franja de peso 1 y 199 m/s en la de trabajo, con franjas); a 0,1x, 21,6 m/s. Un acto de trabajo de 1 h de mundo dura 1/k de hora, así que a 1x se ve a ritmo k: una tala de 1 h dura 9,9 min de mundo y 27,11 s / 6,0875 = 4,45 s reales en la franja de trabajo; a 5x, 0,9 s.

### F2. Factor de calendario

La fórmula `factor_calendario` se define como:

`factor_calendario = dias_anio_natural / (4 × dias_por_estacion)`

y de ella se derivan, solo para las tasas lentas (regla 4):
- `tasa_por_dia_de_juego = tasa_por_dia_natural × factor_calendario`
- `dias_naturales = pasos × paso_mundo_s / 86.400 × factor_calendario`, donde `pasos` es el contador de pasos desde el inicio de la partida (sin el asentamiento). Avanza por paso, así que el primer día parcial cuenta su parte (regla 3) y el año 1 suma 363,73 días naturales con inicio a las 6:00.
- Dentro de un paso, qué valor del contador ve cada fase lo dice la regla 12 («Contador y fecha dentro del paso»).
- Se calcula siempre de una vez desde el contador entero de pasos, nunca sumando un día tras otro. Así no se acumulan errores: `factor_calendario` = 1461 / (16 × `dias_por_estacion`) es un número racional. El tipo con que se representa es del ADR.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| dias_anio_natural | racional (1461/4) | 365,25 | días | constante universal | Duración media del año real (convención del calendario juliano) |
| dias_por_estacion | int | 10–90 | días | data/ | Días de juego por estación |
| tasa_por_dia_natural | float | según el sistema | unidad/día | data/ (de cada sistema) | Tasa real del proceso lento |

**Rango de salida:** de 1,01 (90 días por estación) a 9,13 (10 días).
- **Mínimo de 10 días** (revisión del 2026-11-24): por debajo, un paso diario aplica más de 9 días naturales de golpe. Para que las tormentas no ocupen la estación, `tormentas_por_estacion` no pasa de la mitad de `dias_por_estacion` (decisión del usuario, 2026-11-24; lo valida `mundo/clima`, su dueño, y también hidrología). Con las tormentas que propone clima (hasta 7 por estación), eso exige al menos 14 días por estación; un mod que baje a 10 días tiene que bajar también las tormentas.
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
| velocidad | float | 0,1–100 | × | data/ (`velocidades`) | Uno de los valores de `velocidades`, el de la velocidad efectiva (Estados, Definiciones). La pausa es un estado, no una velocidad 0 |

**Rango de salida:** de 0 a sin límite; crece con el intervalo.

**Ejemplo:** con 10 min por día (600 s; antes 4 min) y 15 días por estación:

| | 0,1x | 0,25x | 1x | 5x | 50x |
|---|---|---|---|---|---|
| Día | 100 min | 40 min | 10 min | 120 s | 12 s |
| Estación | 25 h | 10 h | 2,5 h | 30 min | 3 min |
| Año | 100 h | 40 h | 10 h | 2 h | 12 min |
| De 0 a 16 años | 1.600 h | 640 h | 160 h | 32 h | 3,2 h |
| Bosque maduro (20 años) | 2.000 h | 800 h | 200 h | 40 h | 4 h |
| Vida de 55 años | 5.500 h | 2.200 h | 550 h | 110 h | 11 h |

Las dos velocidades lentas son para mirar, no para avanzar el calendario.

### F4. Pasos de simulación por segundo real

Sirve para la arquitectura y para la regla 11.

La fórmula `pasos_por_s` se define como:

`pasos_por_s = 3600 / (paso_mundo_s × seg_por_hora(h, v))`

con v como en F1: en el bucle de pasos, la velocidad efectiva; en la validación, cada valor de `velocidades`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| paso_mundo_s | float | divisor de 86.400; lo fija el ADR | s de mundo | valor técnico (→ ADR) | Tiempo de mundo de un paso de simulación |

**Rango de salida:** crece con la velocidad. A 1x es máximo en la franja de peso más bajo; a las demás velocidades es constante durante todo el día.

**Ejemplo** (con un paso de 60 s de mundo, solo para ilustrar):
- **1x:** 1,33 pasos/s en las franjas de peso 1, 2,21 en el trabajo y 22,1 de noche (con el día de 240 s: 3,32, 5,53 y 55,3).
- **0,25x:** 0,6 pasos/s todo el día; **0,1x:** 0,24 pasos/s. Bajan con la velocidad y no suben el máximo de F4 (que sigue en 50x), pero el paso dura más tiempo real (regla 11, latencia).
- **5x:** 12 pasos/s.
- **50x:** 120 pasos/s todo el día (antes 300): **el día de 600 s abarata la velocidad máxima 2,5 veces.** Sin franjas a velocidad alta, el pico baja más de nueve veces: la noche a 50x con franjas pediría unos 1.108 pasos/s.
- **Peor caso de datos válidos:** con 100x y un día de 60 s, 2.400 pasos/s. A 1x, el máximo es de unos 660 con `franja_min_real_s` = 1 (la franja de 0,09 s por hora de F1) y de unos 852 con su mínimo de 0,5.
- **Mínimo:** a 0,1x (0,24 pasos/s con los valores propuestos); a 1x, en la franja de peso más alto; la regla 11 (latencia acotada) lo limita a 1 / `paso_real_max_s` pasos por segundo o más.

La validación rechaza los datos cuyo máximo de F4 supere `pasos_por_s_max`. Es el límite técnico que fije el ADR: una constante del juego, igual en todos los equipos, para que unos datos no sean válidos en un equipo y en otro no. Lo que un equipo concreto no sostenga lo cubre la regla 11.

## Casos límite
1. **Si aparece un aviso crítico con el juego ya en pausa (manual o automática):** el estado y la velocidad elegida no cambian. El aviso se muestra igual. En pausa no corre la simulación, así que solo ocurre con un aviso que no sale de un paso de simulación; el del mismo paso que una pausa manual lo cubre la nota de Estados.
2. **Si aparecen varios avisos críticos en el mismo paso:** una sola pausa automática; se muestran todos.
3. **Si un aviso crítico sigue activo al reanudar:** no vuelve a pausar (regla 9). Solo pausa un aviso que aparece de nuevo, y solo si han pasado al menos `enfriamiento_pausa_auto_dias` días de juego desde la última pausa automática que causó ese mismo aviso.
4. **Si el jugador cambia de velocidad a mitad de un paso:** el paso termina igual y la nueva velocidad se aplica a los siguientes. El resultado no cambia (regla 10).
5. **Si en el mismo paso cambian el día, la estación y el año:** se anuncian en el orden día, estación, año (regla 12). Los pasos diarios internos cierran su día con la fecha del anuncio (la estación y el año que se cierran), en su orden fijo; los suscriptores externos lo leen ya cerrado, con la fecha y el clima de la estación que se cierra; y en la fase 5 la fecha actual y clima pasan a la estación y al año nuevos a la vez.
6. **Si se pausa durante el último paso del día:** un paso no se parte. Se completa, se anuncia el cambio de día y después queda en pausa.
7. **Si el equipo no mantiene la velocidad efectiva, aunque sea 1x:** se aplica la regla 11. El juego va más lento, sin saltar pasos, y la interfaz muestra la velocidad real.
8. **Si una franja cruza la medianoche (la noche, de 22 a 6):** es válida. Al validar, las franjas se recorren cíclicamente y deben sumar exactamente 24 h sin solaparse. Si no, se rechazan con un mensaje que nombra la franja.
9. **Si los colonos tienen tiempo libre dentro de una franja de trabajo** (por ejemplo, cuando D31 reduce sus horas de trabajo): a 1x, ese ocio pasa al ritmo de la franja (0,6). Se acepta, porque las franjas dependen solo de la hora (regla 6). En el MVP la jornada es fija (8 h) y este caso no se da; con D31, la jornada se recorta siempre por el final de una franja de trabajo, y el ocio de esa hora pasa al ritmo de la franja (0,6) (decisión del usuario, 2026-11-27; pregunta 1 de `colonos/necesidades`).
10. **Si se carga una partida guardada:** se carga En pausa, con la fecha y la hora guardadas y la velocidad elegida en 1x (propuesta aceptada por el usuario, 2026-11-24). Los avisos que ya estaban activos al guardar no cuentan como nuevos.
11. **Si un mod cambia `dias_por_estacion`, `duracion_dia_real_s` o las franjas:** solo afecta a las partidas nuevas. La partida guarda su calendario (esos tres valores, y `paso_mundo_s` o la versión de la simulación) y, al cargarla, manda el guardado (regla 13; propuesta aceptada por el usuario, 2026-11-24; decisión del usuario sobre qué se guarda, 2026-11-24). Las `velocidades` no se guardan: solo cambian el ritmo real, y se validan con los datos actuales.
12. **Si la partida dura muchísimo (años de 5 o más cifras):** el calendario no tiene límite de años. Cuánto aguanta el contador depende de `paso_mundo_s` y de `dias_por_estacion` (con 2³¹ pasos de 60 s, hacia el año 24.900 con 15 días por estación y el 4.100 con 90); su tipo es del ADR.
13. **Durante el asentamiento (estado Detenido):** la fecha y la hora se quedan en el año 1, primavera, día 1, a `hora_inicio_h`, y el contador de días naturales en 0. Tiempo no anuncia cambios de día. Hidrología cuenta sus días de asentamiento por su cuenta y dice en su especificación en qué reloj van; sus tasas lentas usan ya `factor_calendario` (regla 3). Las órdenes de tiempo se ignoran.
14. **Si `hora_inicio_h` cae fuera de su rango (6 a 10 h):** se rechaza. El rango no depende de los pesos de las franjas (decisión del usuario, 2026-11-24). La partida empieza al amanecer o con el día ya hecho, y se ve a los colonos echar a andar. La curva de luz debe dejar ver el mundo desde las 6:00: es un requisito para `interfaz/ciclo-de-luz`.
15. **Si los datos no validan:** la partida no se crea y el error nombra el parámetro o la franja (requisitos de interfaz). No hay estado de tiempo para ese caso.
16. **Si alguien juega siempre a 50x:** no se rompe nada. Los colonos y el valle evolucionan igual (regla 10), y la pausa automática le avisa de lo crítico. Es una forma legítima de jugar.
17. **Si un aviso crítico se resuelve y reaparece enseguida** (un valor que oscila en torno a su umbral): primero lo evita la histéresis de `interfaz/avisos`. Si aun así reaparece antes de `enfriamiento_pausa_auto_dias` días de juego desde la última pausa automática que causó, se muestra con la misma prominencia que uno que pausa, con la marca de que no ha pausado, salvo que otro aviso pause en ese paso (regla 9). Queda en el historial de avisos críticos de `interfaz/avisos`, aunque se resuelva antes de que el jugador lo mire.
18. **El primer día de la partida:** dura de `hora_inicio_h` a las 24:00 y aplica esa parte del día en tasas lentas y edad: 0,75 días de juego si empieza a las 6:00 (regla 3). Su cierre se anuncia como el de cualquier otro día, con la fecha año 1, primavera, día 1.
19. **Si se cambia de velocidad a 5x de noche:** a 1x la noche dura 8,7 s, y a 5x, 16 s, porque a 5x no hay franjas. Es la consecuencia aceptada de la regla 6. La luz no salta: su valor depende solo de la hora (requisitos visuales; `interfaz/ciclo-de-luz`).
20. **Si el jugador pulsa Espacio justo cuando salta una pausa automática:** dentro de `guarda_reanudar_tras_pausa_auto_ms`, ninguna acción de teclado que reanude actúa y el indicador lo señala (regla 9); las demás teclas funcionan. Pasada la guarda, Espacio reanuda como siempre.

## Dependencias

**De qué depende tiempo**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| Ninguno (fuerte) | — | Tiempo es de la capa Base: funciona solo | — |
| colonos/necesidades | Débil | Su horario por defecto sirve para elegir las franjas (regla 6) | Borrador (`colonos/necesidades`, regla 6): las franjas `dormir` y `trabajo` de su horario empiezan y acaban en un límite de las franjas de tiempo y todos sus límites son múltiplos de `paso_mundo_s`; se valida con los datos de los dos sistemas (cambio aprobado por el usuario, 2026-11-27). Sus horas coinciden con las propuestas en `data/` |
| interfaz/avisos | Débil | Aparición o escalada a crítico de un aviso, con su clave de identidad, que dispara la pausa automática (regla 9); histéresis en sus avisos críticos; historial de avisos críticos (caso 17) | Especificada (borrador, 2026-11-26): fija la histéresis y el historial (sus reglas 13 y 20). Sin avisos, no hay pausa automática |
| partida/opciones-y-mods | Débil | Opciones de pausa automática (activa por defecto) y de luz fija | Sin especificación |

**Qué depende de tiempo**

| Subsistema | Tipo | Qué usa | Lo lista en su especificación |
|---|---|---|---|
| agua/hidrologia | Fuerte | Fecha, estación, cambio de día con la fecha cerrada, reloj detenido, `factor_calendario`, contador de días naturales, clases de procesos (regla 4) | Sí (contrato en Interacción con otros sistemas) |
| mundo/clima | Fuerte | Fecha, estación, año y sus cambios, `dias_por_estacion`; cambia cada día en la fase 5 de la regla 12 (también la estación y el año), sin procesos por paso; el tiempo del día es una muestra por día de juego (regla 4) | Sí (borrador, 2026-11-26) |
| mundo/suelo (borrador), ecologia/vegetacion (borrador) | Fuerte | Reloj natural, estación; reaccionan al cambio de estación en la fase 3; orden hidrología → suelo → vegetación → cultivos (regla 12) | Especificados en borrador |
| agricultura/cultivos | Fuerte | Reloj natural, estación; reacciona al cambio de estación en la fase 3, después de vegetación | Sin especificación |
| colonos/necesidades | Fuerte | Hora del día, cambio de día | `colonos/necesidades/especificacion.md` (borrador) |
| colonos/ciclo-de-vida | Fuerte | Reloj natural | Sin especificación |
| colonos/atributos-y-habilidades | Fuerte | Contador de días naturales, `factor_calendario`, cambio de día y paso diario interno (fase 3 de la regla 12) | Sí (borrador, 2026-11-26) |
| produccion/recursos-y-materiales | Débil | Orden de los comandos y fases del paso, en los que caen las entradas, las salidas y las reservas; día de juego, para el deterioro cuando exista | Sí (borrador, 2026-11-26) |
| interfaz/avisos | Fuerte | Fecha, tiempo de mundo y estado efectivo; aviso de orden rechazada (regla 8); pausa automática (regla 9) | Sí (borrador, 2026-11-26) |
| logistica/caminos | Fuerte | Fecha del inicio del paso (rescate por paso, último de la fase 2); cambio de día y de estación (uso, decaimiento, sendero, barro, reintento del rescate y reinicio por estación de los avisos de Cortado y de isla del agua, fase 3) | Sí |
| interfaz/camara-y-controles | Débil | Acciones de pausa y velocidades (Espacio, 1 a 5) | Sí |
| interfaz/herramientas-de-trazado | Débil | Estado efectivo de pausa (trazar en pausa) | Sí |
| partida/guardado | Fuerte | Fecha, hora, estado y calendario de la partida; cola de órdenes y comandos pendientes | Sin especificación. Decide si se puede guardar en Detenido |
| interfaz/ciclo-de-luz | Fuerte | Hora, estación y estado efectivo (luz del día, sol, luz fija) | Especificada (borrador, 2026-11-26): recoge el material trasladado desde tiempo en la séptima revisión y cumple el contrato de requisitos visuales |
| Presentación (paisaje estacional, reloj en pantalla) | Fuerte | Hora, estación, estado efectivo y pedido, velocidad efectiva, elegida y real | — |

## Parámetros (van a data/)

Valores de partida del prototipo de D18 (`prototypes/duracion-del-dia/INFORME.md`), salvo el peso del trabajo, que es una propuesta, y lo marcado como "revisión del 2026-11-24".

Las horas (límites de las franjas y `hora_inicio_h`) se escriben como hh:mm, de 00:00 a 24:00, y se convierten de forma exacta a segundos enteros de mundo (decisión del usuario, 2026-11-24). Un valor con otro formato se rechaza.

Validación al arrancar:
- las franjas cubren las 24 h sin solaparse (recorridas cíclicamente), como intervalos [inicio, fin), y al menos una pesa 1;
- cada franja dura al menos 0,5 h de mundo y al menos `franja_min_real_s` reales a 1x (F1);
- los límites de las franjas y `hora_inicio_h` son múltiplos de `paso_mundo_s`;
- cada peso está entre 0,02 y 1;
- `velocidades` tiene exactamente 5 valores (uno por tecla, según `interfaz/camara-y-controles`), estrictamente crecientes, entre 0,1 y 100, y contiene el 1 (la velocidad de referencia, la única con franjas);
- el máximo de F4 con estos datos no supera `pasos_por_s_max` (→ ADR); si lo supera, el mensaje nombra `pasos_por_s_max`, `velocidades` (la velocidad en que se da el máximo) y, a 1x, la franja;
- ningún paso dura más de `paso_real_max_s` reales (regla 11, latencia acotada); si alguno lo supera, el mensaje nombra `paso_real_max_s` y la franja;
- `umbral_velocidad_real_ocultar_frac` − `umbral_velocidad_real_frac` ≥ 0,03, para que la histéresis supere el ruido de medida de la velocidad real (± 0,02, CA-21c). El 0,03 es una constante de validación, no de balance: es ese ruido más un margen de 0,01;
- todo decimal de `data/` de tiempo (duraciones como `duracion_dia_real_s` y `paso_real_max_s`, pesos, fracciones y velocidades) se lee como decimal exacto en milésimas, y la validación (latencia, F4, umbrales, separaciones) compara sin coma flotante, para que una frontera exacta (0,9 y 0,93; un paso de 0,5 s justos) se acepte siempre.

Las restricciones de otros sistemas que usan `dias_por_estacion` las valida su dueño con el valor de tiempo: `mundo/clima`, la de `tormentas_por_estacion` (no más de la mitad; hidrología la comprueba también), e hidrología, la de `dias_pico_crecida` (no más de `dias_por_estacion` − 1, para que el pico no empiece el día 1).

Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `duracion_dia_real_s` | 600 (decisión del usuario, 2026-11-30; antes 240) | 60–900 (dentro del rango, la latencia acotada y `pasos_por_s_max` pueden rechazar una combinación: con las franjas propuestas, un paso de 60 s y `paso_real_max_s` = 1, como mucho 796,8 s; con 60 s y un paso de 60 s, el máximo de F4 a 50x es 1.200 pasos/s) | A 1x el día se hace lento; los años no avanzan | No da tiempo a leer el día del colono (rompe la fantasía) | F1, F3, F4; regla 11; prototipo D18 |
| `dias_por_estacion` | 15 | 10–90 | Años muy largos; las generaciones no se ven | Estaciones que pasan sin notarse; `factor_calendario` alto (muchos días naturales por paso) | F2, F3; hidrología (sus restricciones); clima |
| `franjas_dia` (inicio y fin en hh:mm, peso) | noche 22:00–06:00: 0,06 · 06:00–07:30: 1 · trabajo 07:30–12:00: 0,6 · 12:00–13:30: 1 · trabajo 13:30–17:00: 0,6 · 17:00–22:00: 1 | peso 0,02–1; duración ≥ 0,5 h y ≥ `franja_min_real_s` a 1x; límites múltiplos de `paso_mundo_s` | (peso 1 en todo) Noches largas sin nada que ver a 1x | La franja pasa sin verse; más pasos por segundo a 1x (F4) | F1, F4; necesidades (horario); curva de luz |
| `franja_min_real_s` | 1 (revisión del 2026-11-24) | 0,5–5 | Limita franjas cortas de peso bajo | Franjas que duran un fotograma | F1, validación |
| `velocidades` | 0,1 · 0,25 · 1 · 5 · 50 (las dos lentas, decisión del usuario 2026-11-30) | de 0,1 a 100, 5 valores, con el 1 | Coste por paso (F4, regla 11) | Las generaciones no se ven en una partida | F1, F3, F4; cámara y controles |
| `hora_inicio_h` (hh:mm) | 06:00 | 06:00–10:00, múltiplo de `paso_mundo_s` (decisión del usuario, 2026-11-24) | Se pierde el primer amanecer | Empieza de noche | Regla 3, caso 14 |
| `pausa_automatica_por_defecto` | sí | sí / no | — | — | Regla 9; opciones |
| `enfriamiento_pausa_auto_dias` | 2 días de juego (propuesta; se ajusta con un prototipo a 1x y a 50x, decisión del usuario, 2026-11-24): 8 min reales a 1x y 9,6 s a 50x | 0–15 | Un aviso que de verdad vuelve no pausa | Pausas en bucle si avisos no tiene histéresis | Regla 9, caso 17; interfaz/avisos |
| `guarda_reanudar_tras_pausa_auto_ms` | 500 (decisión del usuario, 2026-11-24; se ajusta con un prototipo) | 0–2000 | El jugador cree que la tecla no funciona | El reflejo de pausar reanuda sin ver el aviso | Regla 9, caso 20 |
| `tolerancia_balance_frac` | 0,02 (hipótesis; la mide el spike R-04) | 0,005–0,05 | Los balances dependen de la duración de las estaciones | Exige subpasos caros (→ ADR) | Regla 4 (invariante por proceso); hidrología |
| `ventana_velocidad_real_s` | 3 (revisión del 2026-11-24) | 1–10 | El indicador tarda en reaccionar | El indicador oscila | Regla 11; interfaz |
| `umbral_velocidad_real_frac` | 0,9 (revisión del 2026-11-24) | 0,5–0,95, y al menos 0,03 por debajo del umbral de ocultar (sexta revisión) | Avisa por retrasos mínimos | No avisa de retrasos claros | Regla 11; interfaz |
| `umbral_velocidad_real_ocultar_frac` | 0,95 (revisión del 2026-11-24) | al menos 0,03 por encima del anterior, hasta 0,99 (con 1 no se ocultaría nunca) | El indicador tarda en irse | El indicador parpadea | Regla 11; interfaz |
| `paso_real_max_s` | 1 (propuesta de la séptima revisión) | 0,5–2 (octava revisión: por debajo de 0,301 s se rechazarían las franjas propuestas con un paso de 60 s) | Pausar tarda en notarse | Rechaza días largos a 1x con franjas de peso alto cortas | Regla 11 (latencia acotada); F1, F4 |
| `aviso_guarda_visible_s` | 2 (propuesta de la séptima revisión; se ajusta con el prototipo de la guarda) | 1–5 | El texto tapa el indicador | No da tiempo a leer por qué la tecla no reanudó | Regla 9 (guarda); interfaz |

Los parámetros de la luz (`luz_minima_noche`, `hora_luz_fija`, `velocidad_angular_sol_max_grados_s` y `filtro_luz_s`) pasaron a `interfaz/ciclo-de-luz` en la séptima revisión (decisión del usuario, 2026-11-25).

**Parámetros de otros que cambian:** `dias_por_estacion` es de tiempo; hidrología lo enlaza. Sus tasas lentas son por día natural (F2), y sus eventos, por día de juego (regla 4).

**Para los modders:** todos son razonables de cambiar, por ejemplo días más largos o años más cortos. Según el caso 11, solo afectan a las partidas nuevas.

## Requisitos visuales y sonoros

Mientras se use greybox, esto describe qué debe leerse, no el arte final. La vista lee del tiempo la hora, la estación, el estado efectivo y el pedido (Detenido, Corriendo, En pausa, En pausa automática), y la velocidad efectiva, la elegida y la real (Estados, Definiciones).

- **Ciclo de luz** (trasladado a `interfaz/ciclo-de-luz` en la séptima revisión; decisión del usuario, 2026-11-25). Tiempo solo fija el contrato:
  - la luz es función solo de la hora de mundo (y del tono de la estación), nunca de la velocidad, así que cambiar de velocidad no la hace saltar;
  - la noche nunca baja de un mínimo, el mismo a todas las velocidades, y los colonos, el agua y los estados críticos se distinguen de noche (principio transversal);
  - la luz no destella más de 3 veces por segundo a ninguna velocidad (fotosensibilidad);
  - hay una opción de luz fija (`partida/opciones-y-mods`) que deja la luz constante; la hora se sigue leyendo en el reloj, con la precisión de cada velocidad (requisitos de interfaz): a la tercera velocidad (50x) el reloj solo da el día y la estación, y la hora exacta se lee en pausa (decisión del usuario, 2026-11-25, novena revisión; un indicador de fase del día a 50x queda como mejora para la interfaz);
  - a las 6:00 el mundo ya se ve (caso 14);
  - en pausa la luz queda congelada.
  
  Tiempo da la hora y la estación como fases continuas; la vista las interpola entre pasos cuando hay menos de un paso por fotograma (a 1x de día, unos 3,3 pasos por segundo). La curva, el sol, el filtro y la luz fija los especifica `interfaz/ciclo-de-luz`.
- **Velocidades altas.** A velocidades mayores que 1x no hay franjas, así que la noche ocupa un tercio del día. A 50x el día dura 4,8 s, y la noche, 1,6 s; el amanecer, 0,3 s. Cómo se evita el parpadeo lo decide `interfaz/ciclo-de-luz`, dentro del contrato.
- **Estación.** El paisaje cambia con la estación (suelo, vegetación, cultivos, caudal). El dato es de tiempo, pero cómo se ve lo deciden suelo, vegetación, cultivos e hidrología en sus especificaciones. El tono de la luz puede variar con la estación sin mover el amanecer (regla 2).
- **Pausa.** El mundo se queda quieto y la luz, congelada. Se nota que está en pausa con un texto ("Pausa" o "Pausa automática"), no solo con un velo o un marco. La cámara se sigue moviendo. Las órdenes dadas en pausa se ven como "en cola" hasta reanudar (regla 8).
- **Sonido.** El ambiente sigue la hora y la estación: aves al amanecer, insectos de noche, viento en invierno. Lo especifica el sound-designer en audio. En pausa (estado efectivo), el ambiente se atenúa. El cambio de estación puede llevar una señal sonora suave que nunca interrumpa.
- **Coste.** El del ciclo de luz y sus sombras lo trata `interfaz/ciclo-de-luz` con el ADR de render.

## Requisitos de interfaz
- **Reloj y calendario siempre visibles:** año, estación (con texto, no solo color), día de la estación ("día 3/15") y hora. El año puede tener 6 cifras o más (caso 12). Los nombres de las estaciones y el formato de la hora son traducibles. La precisión del reloj depende solo del estado efectivo y de la velocidad efectiva (Estados, Definiciones), no de la franja ni de lo pedido (decisión del usuario, 2026-11-25, decimocuarta revisión), para que el formato no cambie a mitad del día (decisión del usuario, 2026-11-25, octava revisión; se ajusta con captura):
  - a las velocidades menores o iguales que 1x (0,1x, 0,25x y 1x), minutos de 10 en 10; a 5x, la hora entera; a 50x, solo el día y la estación (en general: minutos hasta 1x, hora entera por encima de 1x y hasta 5x, día y estación por encima; `[PREGUNTA: aplicada la recomendada: las lentas muestran los minutos como 1x]`);
  - la hora se trunca, no se redondea (14:59 se muestra 14:50 a 1x y 14 h a 5x);
  - el texto del reloj no cambia más de 2 veces por segundo real: entre dos cambios pasan al menos 0,5 s reales (decisión del usuario, 2026-11-25, decimoquinta revisión). Si la hora avanza más deprisa (a 1x de noche), se muestra el último valor al refrescar;
  - en pausa, el reloj muestra los minutos a cualquier velocidad. Al reanudar vuelve a la precisión de la velocidad: 14:47 en pausa pasa a 14:40 a 1x. Es el truncado, no un retroceso del tiempo;
  - los cambios de precisión por pausar, reanudar, elegir velocidad (también corriendo) y la pausa automática no cuentan para el límite de 2 cambios por segundo (decisión del usuario, 2026-11-25, undécima y duodécima revisión);
  - ese cambio se ve en el fotograma en que la acción hace efecto, no en el de la tecla. Pausar y elegir velocidad corriendo hacen efecto al terminar el paso en curso (regla 11, caso 6; con pasos pendientes, en el fotograma de la acción, tras el último paso ejecutado: Estados, «Acciones con atraso»), así que el reloj muestra ya la hora del final de ese paso, sin un cambio intermedio: pausar a mitad del paso de 14:47 a 14:48 muestra 14:48. El reloj y el indicador de estado pasan al nuevo estado efectivo en ese mismo fotograma (decisión del usuario, 2026-11-25, duodécima revisión); antes, el indicador muestra lo pedido (viñeta siguiente), así que cambia dos veces: al pulsar y al hacer efecto;
  - mientras la acción está pedida y aún no ha hecho efecto (Estados, «estado pedido»), los botones la marcan desde el fotograma de la acción: el de pausa o el de la velocidad pedida (Definiciones) se resalta y el indicador dice «Pausando…» o «Cambiando a 50x…» (con la etiqueta de `velocidades`; textos traducibles, distintos de los del estado efectivo), para que el jugador sepa que se ha recogido y no la repita (decisión del usuario, 2026-11-25, decimotercera y decimocuarta revisión). Si se anula, la marca desaparece en el fotograma de la anulación. Al hacer efecto, los botones pasan a marcar el estado efectivo, a la vez que el reloj y el indicador. Si en ese paso gana la pausa automática (Estados), en el fotograma en que hace efecto la marca de lo pedido desaparece, el indicador dice «Pausa automática» con su causa, y el botón de la velocidad elegida queda marcado como la velocidad a la que se reanuda;
  - un cambio exento reinicia el plazo: el siguiente cambio normal espera al menos 0,5 s reales desde él, para que el reloj no parpadee al reanudar de noche a 1x (decisión del usuario, 2026-11-25, duodécima revisión).
- **Controles de velocidad:** botones de pausa y de las cinco velocidades, con sus etiquetas leídas de `velocidades`. Marcan el estado pedido y la velocidad elegida (Estados, Definiciones), con la marca de lo pedido mientras no hace efecto (viñeta de arriba), y muestran sus teclas (Espacio, 1 a 5; `interfaz/camara-y-controles`). En pausa, los botones de velocidad dicen que reanudan a esa velocidad. El botón de pausa solo pausa, no alterna como Espacio: es Pausar en todos los estados (tabla de estados), así que En pausa, o con la pausa ya pedida, no hace nada, y en En pausa automática pasa a En pausa. Se reanuda con Espacio o con un botón de velocidad (decisión del usuario, 2026-11-25, decimocuarta revisión). Para que no parezca roto, en pausa su ayuda dice con texto cómo reanudar («Reanudar: Espacio o un botón de velocidad», con las teclas leídas de la asignación), y un clic en él En pausa muestra ese mismo texto un momento (propuesta de la decimoquinta revisión; se ajusta con captura). La marca del estado efectivo, la de lo pedido y la de la velocidad elegida se distinguen por forma o texto, no solo por color.
- **Jerarquía:** junto a los controles pueden coincidir el estado, la causa de la pausa automática, la guarda, las órdenes en cola, la velocidad real y el último aviso. Primero se ven el estado y la causa; lo demás es secundario y se puede plegar.
- **Velocidad real:** si baja del umbral (regla 11), se indica junto a los controles con texto y número, también a 1x (por ejemplo, "37x de 50x" o "0,8x de 1x"), actualizado como mucho dos veces por segundo. En pausa no se muestra.
- **Pausa automática:** el indicador dice qué aviso la causó (o cuántos, si fueron varios) y tiene su propia acción, que lleva la vista al aviso causante; si fueron varios, los recorre solo a ellos y, tras el último, vuelve al primero (decisión del usuario, 2026-11-24, quinta revisión; el ciclo, 2026-11-25, décima revisión). Su tecla es Ctrl+Tab (decisión del usuario, 2026-11-25; pendiente de aplicar en `interfaz/camara-y-controles`, que está aprobada). Tab sigue siendo el recorrido general de avisos, que no cambia. Si el jugador pulsa Pausar en En pausa automática, el indicador sigue nombrando la causa. Durante la guarda de la regla 9, si se intenta reanudar por teclado, un texto dice que la pausa acaba de saltar y que hay que esperar o hacer clic; se mantiene al menos `aviso_guarda_visible_s`. Reanudar vuelve a la velocidad elegida. El indicador enlaza con la opción para desactivar la pausa automática.
- **Tras reanudar:** el último aviso que causó una pausa automática queda accesible junto a los controles hasta que el jugador lo visita o hay otra pausa automática. Si ya se ha resuelto, lo dice.
- **Órdenes en cola:** en pausa (estado efectivo), junto al indicador, el número de órdenes en cola ("3 órdenes en cola"), con texto. Al abrirlo se ve la lista, una línea de texto por orden y en el orden en que se aplicarán; desde la lista o desde el plano se puede retirar una (regla 8). Solo cuenta órdenes del jugador. Con teclado se retira con Supr sobre el plano en cola, o con Ctrl+Mayús+Z si es el último confirmado (`interfaz/herramientas-de-trazado`, regla 8; decisión del usuario, 2026-11-25).
- **Orden rechazada:** una orden rechazada (regla 8; para las que estaban en cola, en el primer paso tras reanudar) da un aviso informativo, que no pausa, que la nombra, dice el motivo y lleva la vista a su sitio. Si se rechazan varias en el mismo paso, un solo aviso las agrupa: su acción lleva la vista a la primera en orden de aplicación (el orden total de la regla 10, que vale también para las dadas corriendo, que nunca estuvieron en cola) y, repetida, recorre las demás y tras la última vuelve a la primera, como el indicador de la pausa automática con sus causantes; su lista enlaza a cada una (decisión del usuario, 2026-11-25, novena y décima revisión). La agrupación es por paso: rechazos en pasos distintos dan avisos distintos, aunque caigan en el mismo fotograma. Cuánto sigue visible el aviso y si queda en un historial lo decide `interfaz/avisos`.
- **Detenido:** mientras se genera y asienta el valle, la pantalla dice con texto que se está preparando, y los controles de tiempo se ven deshabilitados. Si el jugador pulsa Espacio o una velocidad, un texto breve dice que el valle aún se está preparando.
- **Datos no válidos (caso 15):** la partida no se crea; una pantalla dice con texto qué parámetro o franja falla y por qué, y el jugador vuelve a la pantalla desde la que creó la partida.
- **Inicio:** al terminar el asentamiento, la partida está En pausa y el indicador dice cómo empezar, con la tecla asignada.
- **Carga:** al cargar, el indicador dice que la partida está En pausa a 1x, cuántas órdenes hay en cola si hay alguna y cuántos avisos críticos están activos.
- **Opciones:** las casillas de pausa automática y de luz fija en `partida/opciones-y-mods`.

📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| agua/hidrologia | Regla 3 (pico de crecida, nunca el día 1); regla 16 (inicio en primavera, asentamiento con calendario detenido); regla 17 (86.400 s por día, la clase de cada proceso, mismo resultado a cualquier velocidad); F0 (paso diario); F1 (caudal y pico); `dias_por_estacion` y sus restricciones; ET0 de verano y retención de la grava (ejemplo de F2); tormentas y pico de crecida (eventos); CA-28 (invariante) | Reglas 3, 4, 10 y 12; F2; Parámetros |
| mundo/clima (borrador) | Regla 4 (tormentas, eventos); reglas 6 a 8 (tiempo del día, muestra por día de juego); regla 15 (todo cambia en la fase 5, cada día: estación y año, sorteos, tiempo del día y microclima; sin procesos por paso); regla 16 (antes de la partida) | Regla 12; Interacción |
| interfaz/camara-y-controles (aprobada) | Regla 9 (cámara en pausa); Espacio y las teclas 1, 2 y 3 | Reglas 7 y 8; Interfaz |
| interfaz/herramientas-de-trazado | Regla 8 (trazar en pausa, órdenes en cola, retirar) | Regla 8; Interfaz |
| interfaz/ciclo-de-luz | Curva de luz, sol, filtro y luz fija (trasladados de tiempo) | Requisitos visuales; caso 14 |
| logistica/caminos | Procesos una vez por día de juego; el barro, tras la humedad del suelo de hidrología, y el orden (su «Cadencias»); el rescate por paso y su reintento diario (su regla 8, «Rescate»); Cortado y Construido (su regla 9, «Paso cortado», y su «Cadencias»); el reinicio por estación de los avisos de Cortado y de isla del agua (su «Cadencias»; regla 16) | Regla 12 (fases 2 y 3) |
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
- **Cuando el equipo no llega (regla 11):** presupuesto por fotograma, tope de pasos por fotograma (es una garantía: la cámara y la interfaz siguen respondiendo) y cálculo de la velocidad real en la presentación, en tiempo de mundo continuo. `pasos_por_s_max` acota pasos por segundo, no el coste de cada paso: un mod con más colonos pasa la validación y puede ir más lento (regla 11). El criterio real es el coste por segundo de mundo, que mide el spike de rendimiento antes de elegir `paso_mundo_s` (pregunta 3).
- **Paso diario pesado:** el paso que cierra el día corre todos los pasos diarios internos y los suscriptores externos (regla 12, fases 3 y 4) y no se parte. A 50x llega cada 4,8 s reales; si tarda más que un fotograma, la imagen se para. Opciones: (a) aceptarlo con un presupuesto; (b) simulación en su propio hilo, con la presentación siguiendo, sin cambiar el resultado; (c) repartir el trabajo diario en varios pasos con estado doble, sin romper el caso 5.
- **Representación del tiempo:**
  - contador de pasos (propuesta: 64 bits con signo; el tipo lo decide el ADR, caso 12), del que se derivan, entre pasos, la hora, la fecha y los días naturales; dentro del paso, las fases 1 a 4 leen la fecha y la hora del inicio del paso y el contador suma el paso k al terminar la fase 2 (regla 12, «Contador y fecha dentro del paso»). En las fases 3 y 4 la fecha, por tanto, no se deriva del contador, que ya cuenta k: el ADR decide cómo se obtiene (valor guardado o contador − 1). El ADR declara el año límite (caso 12);
  - días naturales calculados de una vez desde ese contador, con aritmética exacta o racional (F2), nunca acumulando coma flotante. `pasos × paso_mundo_s × 1461` desborda 64 bits con signo hacia 2⁶³ / (60 × 1461) ≈ 1,05·10¹⁴ pasos con un paso de 60 s (unos 1.200 millones de años con 15 días por estación): el ADR decide si basta o si reduce la fracción;
  - `dias_anio_natural` es una constante del código (1461/4), no un dato;
  - franjas y horas validadas en segundos enteros; fracciones de la validación en milésimas enteras.
- **Órdenes y repetición:**
  - registro de las órdenes del jugador, cada una sellada con el próximo paso a ejecutar y registrada al aplicarse con su resultado; cola de órdenes en pausa de la que se pueden retirar (reglas 8 y 10);
  - cola única con orden total por origen y número de secuencia, para las órdenes del jugador y los comandos de sistemas y mods, que no se registran; el orden entre orígenes; los números de secuencia salen del orden de emisión determinista, nunca de hilos;
  - las fases del paso (regla 12) y cómo se garantiza que un paso diario interno solo escribe su estado y que un suscriptor externo solo lee;
  - el orden estable de los suscriptores externos, incluidos los mods de código, por un identificador estable y no por el orden de carga;
  - el orden fijo de los procesos por paso (fase 2) y de los pasos diarios internos (fase 3), que declaran las especificaciones de los sistemas, y cómo se reúne en una sola lista (propuesta de la novena revisión: orden parcial declarado por cada sistema, desempate estable por identificador y error de validación si hay un ciclo);
  - la validación de los comandos de sistemas y mods al aplicarse y dónde queda el error de su emisor (regla 10);
  - `TheGrass.ModApi` da a los mods un azar derivado de la semilla y no les expone el reloj del sistema ni un azar global; qué pasa al cargar una partida con otra lista o versión de mods.
  El paso en que se aplican los comandos dados en pausa lo comparte con `interfaz/herramientas-de-trazado`.
- **Vista:** hora y estación como fases continuas e interpolación entre pasos cuando hay menos de un paso por fotograma. La luz y el sol, con `interfaz/ciclo-de-luz`.
- **Guardado:** el contador de pasos y el calendario de la partida (`hora_inicio_h`, `dias_por_estacion`, `duracion_dia_real_s`, las franjas y `paso_mundo_s` o la versión de la simulación) se guardan con ella y mandan al cargar (caso 11). También se guarda la cola entera de órdenes y comandos pendientes, de cualquier origen y con su orden (reglas 8 y 12). Para obtener el mismo hash al cargar hace falta además: el estado del azar (o una derivación sin estado por semilla, sistema y fecha), los contadores de secuencia, el estado interno de cada sistema y mod (con un gancho de guardado en `ModApi`), una huella de los `data/` de la partida y la lista de mods con sus versiones.
- **Datos para mods:** `paso_mundo_s` y `pasos_por_s_max` se exponen en `TheGrass.ModApi`, con versión, para que un modder sepa qué datos validan.

## Preguntas abiertas
0. **[PREGUNTA: aplicadas las recomendadas] Velocidades lentas (cambio admin, 2026-11-30).** (a) Teclas 1 a 5 en el orden de la lista (3 = 1x); (b) las lentas sin franjas, regla existente de «franjas solo a 1x»; (c) reloj con minutos a ≤ 1x; (d) latencia acotada validada también a 0,1x: con el día de 240 s exigía `paso_mundo_s` ≤ 36 s o `paso_real_max_s` ≥ 1,667; con el de 600 s (2026-11-30) exige `paso_mundo_s` ≤ 12 s (14,4 s a 0,1x, 36 s a 0,25x; divisor de 1.800) o `paso_real_max_s` ≥ 4,167 (→ ADR del bucle de pasos). La descripción del juego (§5 D18, «tres velocidades») queda desalineada: la edita el usuario.
1. **Resuelta (usuario, 2026-11-27, opción recomendada): ocio dentro de una franja de trabajo** (caso 9). La jornada es fija en el MVP; con D31, la jornada se recorta siempre por el final de una franja de trabajo (nunca por el principio) y el ocio de esa hora pasa al ritmo de la franja (peso 0,6), que se acepta. Hay además validación cruzada del horario de `colonos/necesidades` con las franjas de tiempo (Dependencias). Ya no es pregunta abierta. Planteamiento original: cuando D31 reduzca las horas de trabajo, el ocio que caiga en una franja de trabajo pasará, a 1x, al ritmo de esa franja; opciones: ajustar las franjas en `data/` o aceptar el efecto (aplazada por el usuario el 2026-11-24).
2. **[PREGUNTA: aplicada la recomendada — acarreo y riego son flujos de la actividad ×k] Agua que mueven los colonos frente a la demanda de las plantas** (regla 4). Antes, el riego y el acarreo iban con el reloj del día y la demanda de las plantas, una tasa lenta, era unas 6 veces mayor por día de juego. Con el cambio del 2026-11-30 (opción C) el acarreo y el riego se multiplican por k igual que la demanda, y el cociente es el real. Queda por fijar con cifras reales cuánto agua mueve un colono por hora y si el verano crítico se gestiona: `colonos/necesidades` y `agua/riego`, con el economy-designer. Aplazada por el usuario (2026-11-24) hasta esas especificaciones; no bloquea esta.
3. **[PREGUNTA] Objetivo de coste** (regla 11). Qué equipo de referencia y cuántos colonos activos deben sostener la velocidad máxima. Aplazada por el usuario (2026-11-24) hasta el spike de rendimiento.
4. *Trasladada a `interfaz/ciclo-de-luz` (su pregunta 1) en la séptima revisión:* contraste de noche.
5. ~~Atraso que el tope no permite (regla 11)~~. **Cerrada el 2026-11-25, sin cambiar la garantía de hash.** Lo que se pierde es tiempo real, no pasos: el calendario avanza solo con los pasos ejecutados, y el reloj de pasos salta sin ejecutar ninguno, así que la secuencia de pasos es la misma en cualquier equipo. CA-20 y CA-21 comparan el hash por tiempo de mundo (mitad y final de cada día), que no cambia. La regla 10, CA-20 y CA-21 quedan como están; la regla 11 aclara que lo perdido es tiempo real. La opción (a) que el usuario había elegido (retirar la garantía de hash) queda sin efecto por esta comprobación, con su aceptación (2026-11-25). Planteamiento original, para el registro: la decisión confirmada (el atraso se recupera dentro del tope; lo que el tope no permite se pierde) hace que el tiempo de mundo perdido dependa de los fotogramas, es decir, del equipo. Eso choca con tres puntos del propio documento: la regla 10 (la misma evolución a cualquier velocidad, con el mismo registro), CA-20 (la ejecución con coste inflado debe dar el mismo hash) y CA-21 (ningún paso saltado y el mismo hash con coste inflado, y con el atraso creciendo sin tope). Opciones: (a) mantener la pérdida y retirar la garantía de hash cuando hay atraso: la regla 10, CA-20 y CA-21 se reescriben, y el registro no reproduce las partidas con atraso; (b) el reloj de pasos espera al equipo: no se pierde tiempo de mundo, el juego va más lento y el hash se mantiene, con lo que se reabre la decisión del 2026-11-25. Hasta decidirlo, el documento no puede pasar a aprobado.

**Acciones pendientes (no son preguntas):**
- Duodécima a vigésima revisión (2026-11-25): **aplicado en modo admin el 2026-11-26** en `interfaz/camara-y-controles` (aprobada), con la guarda alargada con atraso y el efecto en el fotograma de la acción con pasos pendientes. Recoge:
  - Espacio, las teclas 1-3 y los botones de tiempo actúan sobre el estado pedido (Estados: Definiciones y nota «Estado pedido»). Espacio alterna sobre lo pedido: dos pulsaciones antes de que la pausa haga efecto la anulan (su regla 19, fila Global).
  - Las teclas 1-3 cambian la velocidad elegida al aceptarse, salvo en Detenido y durante la guarda (Definiciones).
  - El botón de pausa solo pausa, no alterna; se reanuda con Espacio o con un botón de velocidad (requisitos de interfaz, controles de velocidad). Su activación por teclado no cuenta como intento de reanudar durante la guarda, y pasar a En pausa con él no termina la guarda, que va por tiempo (regla 9, decimoquinta revisión).
  - Los botones marcan lo pedido desde el fotograma de la acción, con «Pausando…» o «Cambiando a 50x…» en el indicador (requisitos de interfaz).
  - Con una velocidad pedida y un aviso crítico nuevo en el mismo paso gana la pausa automática (Estados).
  - Verificación: CA-18d, CA-18g y CA-43d(e8)-(e12) de tiempo.
- Novena revisión (2026-11-25):
  - `logistica/caminos` y `colonos` (sin especificación): declarar quién escribe la posición de un colono al rescatarlo, porque cada proceso de las fases 2 y 3 escribe solo su estado (regla 12).
  - **Resuelto el 2026-11-26** en `interfaz/ciclo-de-luz` (borrador; requisitos de interfaz, «Sin indicador propio en pantalla»): a 50x la hora exacta se lee en pausa, y el indicador de fase del día a 50x queda como mejora de interfaz.
  - `interfaz/avisos` (borrador, 2026-11-26): vida y historial del aviso informativo de orden rechazada.
  - Aplicado en `agua/hidrologia`, `logistica/caminos` e `interfaz/herramientas-de-trazado` (informe `impacto-2026-11-25-partida-tiempo-revision-9.md`).
- Octava revisión (2026-11-25), propagada el mismo día (informe `impacto-2026-11-25-partida-tiempo-revision-8.md`):
  - Aplicado en `logistica/caminos`: el rescate por paso es el último proceso de la fase 2 y su reintento diario va en la fase 3; «tick» pasa a «paso».
  - Aplicado en `agua/hidrologia`: sus procesos por paso en la fase 2 (extracciones, agua superficial, instantánea); los cambios del paso diario se ven en el paso siguiente.
  - Aplicado en `interfaz/herramientas-de-trazado`: el aviso de orden rechazada es informativo y agrupado.
  - **Aplicado en modo admin el 2026-11-26**, en `interfaz/camara-y-controles`: el texto de la guarda reformulado en el informe de la octava sustituye al de la séptima («ni Intro o Espacio sobre un botón con foco» chocaba con su regla 15, campo con foco, y con su «Pendiente de arquitectura»).
  - **Aplicado** en `mundo/clima` (borrador, 2026-11-26; su regla 15): su cambio de estación y de año va en la fase 5, no como paso diario interno.
- Séptima revisión (2026-11-25), propagada el mismo día (informe `impacto-2026-11-25-partida-tiempo-revision-7.md`):
  - **Aplicado en modo admin el 2026-11-26**, en `interfaz/camara-y-controles` (aprobada): Ctrl+Tab lleva la vista al aviso que causó la pausa automática; la guarda bloquea también Intro y Espacio sobre un botón con foco; Supr retira un plano en cola seleccionado; Ctrl+Mayús+Z retira el último plano confirmado si está en cola. El texto está redactado en el informe.
  - Aplicado en `interfaz/herramientas-de-trazado`: retirar con Supr y Ctrl+Mayús+Z, y el plano de una orden rechazada vuelve a estar sin confirmar, con el motivo.
  - Aplicado en `logistica/caminos` y `agua/hidrologia`: sus procesos diarios son pasos internos de la fase 3, primero hidrología y después caminos.
  - Aplicado en `mapa-de-sistemas.md`: fila 48, `interfaz/ciclo-de-luz`.
  - En `agua/hidrologia`, el significado de `factor_pico_crecida` quedó cerrado (decisión W1, 2026-11-25) y CA-05b sigue su F1; de su pregunta 2 solo queda el valor del pico, que da el spike R-04.
  - **Resuelto el 2026-11-26** en `interfaz/ciclo-de-luz`: redactada con `/design-system` (borrador completo, sesión luz-ds), con sus preguntas 1 a 8 cerradas por el usuario.
- Aplicado en modo admin el 2026-11-24 en `interfaz/camara-y-controles` (aprobada): Espacio alterna pausar y reanudar, las teclas actúan al pulsarse y respetan la guarda, y las teclas de velocidad ya no son provisionales (informe `impacto-2026-11-24-camara-y-controles-tiempo.md`).
- En `interfaz/herramientas-de-trazado` ya se llaman "en cola" las órdenes confirmadas en pausa, y se pueden retirar hasta reanudar (su regla 8; su pregunta 2 se cerró el 2026-11-24).
- En hidrología siguen abiertas solo sus preguntas 2 (valor del pico de crecida), 4 (piso absoluto del invariante), 5 (lectura del hilo de agua a distancia) y 6 (clase de la lámina permanente y evaporación libre); las demás están cerradas (comprobado el 2026-11-26). La 2 y la 4 van al spike R-04.
