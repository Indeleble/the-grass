---
titulo: Pruebas — Tiempo de juego
sistema: partida/tiempo
estado: borrador
fecha: 2026-11-24
relacionados: [./especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md]
---

# Pruebas — Tiempo de juego

Valores de referencia: los propuestos en Parámetros (`duracion_dia_real_s` = 240, `dias_por_estacion` = 15, franjas propuestas, velocidades 1 · 5 · 25, `hora_inicio_h` = 6). Los tiempos reales se comprueban con un reloj inyectado, nunca con el reloj del sistema.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN `duracion_dia_real_s` = 240 y, en otra ejecución, 600 WHEN pasa un día de juego THEN en ambas han transcurrido exactamente 86.400 s de mundo | Regla 1 | automático |
| CA-02 | GIVEN la fecha año 1, primavera, día 1, con `dias_por_estacion` = 15 WHEN pasan 60 días de juego THEN la fecha es año 2, primavera, día 1, a la misma hora | Regla 2 | automático |
| CA-03 | GIVEN una partida recién generada WHEN el asentamiento simula 40 días THEN la fecha sigue en año 1, primavera, día 1, 06:00, no se anuncia ningún cambio de día, y al terminar el estado es Corriendo a 1x | Reglas 3; caso 12; estados | automático |
| CA-04 | GIVEN `dias_por_estacion` = 15 WHEN se calcula `factor_calendario` THEN vale 6,0875 (± 0,0001); y una tasa de 7 mm por día natural aplicada durante una estación suma 639,2 mm (± 0,1), lo mismo que con `dias_por_estacion` = 30 | F2; regla 4 | automático |
| CA-05 | GIVEN un colono de 4,0 años WHEN pasan 60 días de juego THEN su edad es 5,0 años (± 1 día natural) | Regla 5; F2 | automático |
| CA-06 | GIVEN las franjas propuestas y 240 s por día WHEN se mide a 1x el tiempo real de cada franja THEN la noche (22–6) dura 8,7 s (± 0,1), la jornada de 7:30 a 12 dura 48,8 s (± 0,2), y la suma de todas las franjas es 240 s (± 0,01) | Regla 6; F1 | automático |
| CA-07 | GIVEN velocidad 25x WHEN pasa un día y, después, una estación THEN duran 9,6 s y 144 s reales (± 1 %) | Regla 7; F3 | automático |
| CA-08 | GIVEN el juego en pausa WHEN pasan 60 s reales THEN el estado de la simulación es idéntico (mismo hash) y la fecha no cambia; la cámara se sigue moviendo | Regla 8 | automático + captura |
| CA-09 | GIVEN velocidad 5x y la pausa automática activa WHEN salta un aviso crítico THEN el estado es En pausa automática; al reanudar, vuelve a 5x. Con la opción desactivada, sigue a 5x | Regla 9; estados | automático |
| CA-10 | GIVEN la misma semilla y las mismas órdenes WHEN se juegan 2 años a 1x, a 25x y con pausas y cambios de velocidad en momentos aleatorios THEN el hash del estado al final de cada día es idéntico en las tres ejecuciones | Regla 10; caso 3 | soak |
| CA-11 | GIVEN un coste de paso inflado artificialmente que impide mantener 25x WHEN se juega un día a 25x THEN el número de pasos ejecutados es el esperado (ninguno saltado), el estado coincide con el de CA-10, y la velocidad real que se publica es menor que 25 | Regla 11; caso 6 | automático |
| CA-12 | GIVEN el último día del invierno WHEN el paso cruza las 24:00 THEN se anuncian, en ese paso y en este orden, el cambio de día, el de estación y el de año | Regla 12; caso 4 | automático |
| CA-13 | GIVEN una partida en curso WHEN se busca una orden para retroceder el tiempo o saltar a una fecha THEN no existe; y un cambio de `dias_por_estacion` en `data/` no se aplica a la partida en curso | Regla 13; caso 10 | automático |
| CA-14 | GIVEN un paso de 60 s de mundo, velocidad 25x y las franjas propuestas WHEN se calcula `pasos_por_s` THEN da 83 (± 1) de día y 1.389 (± 5) de noche | F4 | automático |
| CA-15 | GIVEN velocidad 25x y la pausa automática activa WHEN saltan dos avisos críticos en el mismo paso THEN hay una sola pausa automática y los dos avisos están visibles | Caso 2 | automático |
| CA-16 | GIVEN el juego a 25x WHEN el jugador pausa mientras se ejecuta el paso que cruza las 24:00 THEN el paso se completa, se anuncia el cambio de día y después queda en pausa | Caso 5 | automático |
| CA-17 | GIVEN datos con franjas que suman 23 h, o un peso 0, o `velocidades` = 1 · 25 · 5, o `dias_por_estacion` = 4, o `hora_inicio_h` = 3 WHEN arranca el juego THEN cada caso se rechaza con un mensaje que nombra el parámetro o la franja | Casos 7 y 13; Parámetros (validación) | automático |
| CA-18 | GIVEN una partida guardada el año 3, otoño, día 7, a las 15:20 WHEN se carga THEN el estado es En pausa con esa fecha y hora, y al reanudar va a 1x | Caso 9 | automático |
| CA-19 | GIVEN una partida guardada con `dias_por_estacion` = 15 WHEN se carga con un mod que lo pone en 20 THEN la partida sigue con 15; una partida nueva usa 20 | Caso 10 | automático |
| CA-20 | GIVEN la misma semilla, con `dias_por_estacion` = 15 y, en otra ejecución, 30 WHEN pasa un año de juego THEN la lluvia total y la evaporación total de hidrología en el valle coinciden dentro de la tolerancia que fije su especificación | Regla 4; F2; interacción con agua/hidrologia | soak |
| CA-21 | GIVEN velocidad 25x WHEN pasan varios días THEN la luz no parpadea: la noche se ve como un oscurecimiento breve y leve (revisión del usuario sobre un vídeo o una secuencia de capturas) | Requisitos visuales (velocidades altas) | captura |
| CA-22 | GIVEN la hora 23:00 a 1x WHEN se captura la vista THEN los colonos, el agua y cualquier estado crítico se distinguen | Requisitos visuales (ciclo de luz); principio transversal | captura |
| CA-23 | GIVEN una partida recién empezada WHEN se mira la interfaz THEN el reloj muestra año 1, primavera, "día 1/15" y 06:00, y los controles marcan 1x | Requisitos de interfaz; regla 3 | captura |
