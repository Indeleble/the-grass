---
titulo: Pruebas — Inicio y fin de la partida
sistema: partida/inicio-y-fin
estado: aprobado
fecha: 2026-12-06
relacionados: [./especificacion.md]
---

# Pruebas — Inicio y fin de la partida

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN semilla «abc» y tamaño 4 km WHEN se crea la partida dos veces con los mismos datos THEN el valle, los 12 fundadores (edades, nombres, atributos) y las existencias son idénticos (mismo hash de estado) | Reglas 1, 4; caso 5 | automático |
| CA-02 | GIVEN la semilla «abc» y la misma con espacios al principio y al final WHEN se crea THEN el resultado es el mismo (la normalización es de generación); con «ABC» el valle es otro | Regla 2 | automático |
| CA-03 | GIVEN semilla vacía o «   » WHEN se intenta crear THEN no se crea ninguna partida, se rechaza con error y no se usa semilla oculta; la pantalla repone una propuesta visible | Regla 2; caso 1 | automático (+ captura de la pantalla) |
| CA-04 | GIVEN la simulación WHEN se revisa el código de creación THEN no usa `DateTime` ni `Random` global; la semilla propuesta al azar se genera solo en `src/Game` | Regla 2; arquitectura | automático (test de arquitectura) |
| CA-05 | GIVEN tamaño 6.000 m en el MVP WHEN se crea THEN se rechaza; con 4.000 m se crea | Regla 3; caso 2 | automático |
| CA-06 | GIVEN datos con `edad_max_fundador` < `edad_min_fundador`, o `dias_comida_inicial` = 0, o `num_colonos_iniciales` = 0 WHEN arranca la validación THEN la partida no se crea y el error nombra el parámetro | Caso 3 | automático |
| CA-07 | GIVEN una creación válida WHEN termina THEN el orden observado es: validación, generación, asentamiento (tiempo Detenido), campamento, fundadores, tiempo En pausa; velocidad elegida 1x | Regla 4 | automático |
| CA-08 | GIVEN un fallo forzado en la generación WHEN se crea THEN el estado vuelve a Sin partida con el error visible y no queda ninguna partida a medias | Caso 4 | automático |
| CA-09 | GIVEN partida recién creada WHEN se lee la fecha THEN es año 1, primavera, día 1, `hora_inicio_h` (06:00), contador de días naturales 0 y tiempo En pausa | Regla 4.6; regla 9 | automático |
| CA-10 | GIVEN una partida creada WHEN se cuentan los colonos Vivos THEN hay exactamente `num_colonos_iniciales` (12), sin padres, sin parejas, sin gestaciones y sin parentesco entre ellos | Regla 8 | automático |
| CA-11 | GIVEN un sorteo con `u = 0`, `u = 0,5` y `u = 0,999999` WHEN se calcula F2 THEN la edad es 16, 31 y 45 | F2 | automático |
| CA-12 | GIVEN 1.000 semillas WHEN se crean los fundadores THEN todas las edades están en [16, 45], los 30 valores aparecen y la media está en torno a 30,5 (tolerancia estadística fijada en el soak) | F2 | automático |
| CA-13 | GIVEN la misma semilla WHEN se crean los fundadores dos veces THEN las edades y el orden (identificadores 1 a 12) coinciden | Regla 8; F2 | automático |
| CA-14 | GIVEN `dias_comida_inicial` = 30, 12 colonos y `consumo_comida_kg_dia` = 1,5 (natural en `data/`; k = 6,0875) WHEN se crea THEN la cantidad natural es 540 kg y el campamento tiene 3.287 kg de comida (× k una sola vez); con 1 colono, 45 naturales (274 en el mundo); con 50, 2.250 (13.696); con k = 1 coinciden; el código no contiene los literales 540 ni 3.287 ni 9,13; el primer día de hambre sigue siendo el 31 (E-B2, decisión del usuario, 2026-11-30) | F1; regla 7 | automático |
| CA-15 | GIVEN la partida recién creada y ninguna fuente de comida WHEN pasan 30 días THEN no hay hambre; el día 31 hay hambre y la colonia muere hacia el día 41 | Regla 7; caso 7 (necesidades regla 15) | soak |
| CA-16 | GIVEN la partida recién creada WHEN se lee la pila de leña del campamento THEN hay 6,09 m³ de leña (`lena_inicial_campamento_m3` = 1 natural × k una sola vez) reservable desde el primer paso, y los ~42,6 m³ en el mundo (`lena_arranque_min_m3` = 7 naturales, × k)  están solo como árboles en pie (no en existencias) | Regla 7 | automático |
| CA-17 | GIVEN la partida creada WHEN se leen los límites de la pila del campamento THEN son 24,4 m³ de leña y 36,5 m³ de madera (4,0 y 6,0 × k; Cambio admin 2026-11-30); con la pila de leña llena los genéricos del campamento dejan de talar (recolección). La pila de leña y madera es una `pila_exterior` de 70 celdas (70 m²; 69,03 m² calculados: 48,8 m³ aparentes de leña a 2,0 más 54,75 de madera a 1,5, entre la altura 1,5), contigua a la celda del punto de inicio y sin cubrirla; su capacidad es 105 m³ aparentes y con leña y madera al límite a la vez no desborda; con un rellano que no admite 7 × 10 celdas la forma compacta de 70 celdas es la misma en dos partidas con la misma semilla | Regla 6 (suelo y colocación) | automático |
| CA-18 | GIVEN la partida creada WHEN se inspecciona el campamento THEN es una zona urbana implícita con aforo 12 (F3), hogar por defecto de todos los colonos y edificio de trabajadores cuyos genéricos hacen todo el dominio asignado | Regla 5; F3 | automático |
| CA-19 | GIVEN `aforo_inicial_campamento` = 10 y 12 fundadores WHEN se valida THEN hay un aviso de validación y los 2 sobrantes quedan sin aforo (no sin refugio) | F3; Parámetros | automático |
| CA-20 | GIVEN la partida creada WHEN se asigna una zona de recolección al campamento antes del día 28 con los 12 recogiendo THEN hay ≥ 828 kg recogidos al día 31 y no hay hambre; asignada el día 30 sí la hay | Regla 7; caso 7 (recolección tabla d) | soak |
| CA-21 | GIVEN el soak con semilla fija WHEN la partida corre el año 1 THEN el primer día aplica 0,75 días de juego de tasas lentas y edad (4,57 días naturales), y el año 1 suma 363,73 días naturales | Regla 9 | automático |
| CA-22 | GIVEN una partida nueva WHEN se simula el año 1 con las semillas del soak THEN el agua nunca falta en el cauce junto al campamento durante el primer año | Regla 9 (hidrología) | soak |
| CA-23 | GIVEN doce fundadores sin ninguna pareja posible de mujer y hombre compatibles (sorteo forzado: los doce del mismo sexo) WHEN se crea THEN se crean igual, sin reajustar el sorteo, y la colonia acaba extinguiéndose por vejez | Caso 6 | automático |
| CA-24 | GIVEN una colonia con un solo colono Vivo WHEN muere THEN ciclo de vida publica Colonia extinta, la partida pasa a Terminada con causa `extincion` y el tiempo a En pausa | Regla 10 | automático |
| CA-25 | GIVEN una colonia con 5 colonos Vivos WHEN mueren 4 THEN la partida sigue En curso (no hay otra condición de fin, ni por población baja ni por recursos) | Regla 10 | automático |
| CA-26 | GIVEN el último colono y una gestante pendiente muertos en el mismo paso, o un hijo que iba a nacer en ese paso WHEN se aplican las muertes THEN hay una sola Colonia extinta, el hijo no se crea y el resumen nombra como último colono al de menor identificador de ese paso | Casos 8 y 9 | automático |
| CA-27 | GIVEN una extinción a 50x WHEN ocurre THEN el tiempo pasa a En pausa en ese paso, sin enfriamiento, y la tecla de espacio no reanuda el avance normal desde la pantalla de final | Caso 11; regla 10 | automático |
| CA-28 | GIVEN una partida Terminada y en pausa WHEN el jugador elige «seguir observando» THEN el tiempo sigue En pausa hasta que el jugador lo reanude (entonces corre sin colonos), el estado sigue Terminada, el resumen no cambia y no hay herramientas que modifiquen el mundo | Regla 11 | automático |
| CA-29 | GIVEN una partida Terminada WHEN se muestra el resumen THEN contiene semilla, tamaño, fecha de extinción, días vividos, máxima población, nacidos, fallecidos y último colono con su edad; coinciden con los estados de la simulación y no hay puntuación | Regla 12 | automático (+ captura de la pantalla) |
| CA-30 | GIVEN una partida Terminada guardada WHEN se carga THEN entra En pausa y Terminada con su resumen | Caso 12; regla 13 | automático (con guardado) |
| CA-31 | GIVEN una partida en curso WHEN el jugador crea una partida nueva THEN se pide confirmación; al rechazarla no cambia nada | Caso 13 | captura |
| CA-32 | GIVEN la pantalla de creación WHEN se abre THEN solo ofrece semilla, tamaño (fijo en 4 km) y Crear; no hay opciones de colonos, recursos ni dureza | Regla 1; requisitos de interfaz | captura |
| CA-34 | GIVEN la partida creada WHEN se leen las pilas del campamento THEN la comida (3.287 kg, 540 × k) está en su propia `pila_exterior` (6 celdas contiguas a la de leña, 8,2 m³ aparentes) y la leña (6,09 m³, 1,0 × k) en la otra `pila_exterior`, la de leña y madera: son dos pilas distintas y la `pila_de_material` solo admite piedra y tierra (decisión del usuario, 2026-11-30); no hay madera ni herramientas ni semillas | Reglas 6 y 7 | automático |
| CA-35 | GIVEN una partida Terminada WHEN el jugador elige «nueva partida» o «salir al menú» THEN el estado pasa a Creando (tras la confirmación de caso 13 si procede) o a Sin partida, respectivamente | Regla 11; tabla de estados | automático |
| CA-36 | GIVEN una partida con mods activos WHEN se guarda THEN el guardado registra semilla, tamaño, mods y versiones | Regla 13 | automático (con guardado) |
| CA-37 | GIVEN una partida en curso, o Terminada sin guardar, WHEN el jugador abre la creación y pulsa «Crear» THEN la confirmación se pide una sola vez, al pulsar «Crear» y no al abrir la creación; desde Terminada sin guardar «Salir al menú» también la pide; con la partida sin cambios (guardado, regla 17) no se pide; la confirmación ofrece «Guardar y crear» o «Guardar y salir» | Caso 13; guardado reglas 17 y 19 | captura |
| CA-38 | GIVEN el resumen del final con 12 fundadores WHEN se leen «nacidos» y «fallecidos» THEN nacidos no cuenta a los fundadores, fallecidos sí, y fundadores + nacidos − fallecidos = 0 | Regla 12 | automático |
| CA-39 | GIVEN `plazas_campamento` = 12 en `data/` y 12 fundadores con hogar en el campamento WHEN ciclo de vida evalúa la concepción de una pareja con hogar en el campamento THEN no hay plaza libre y no concibe aunque la tirada sea 0; con `plazas_campamento` = 13, o con un fundador que pasa a una vivienda, sí; el valor sale de `data/` y el código no contiene el literal 12 como plazas (E-A10; decisión del usuario, 2026-11-30) | Regla 5 (plazas de concepción); ciclo de vida regla 15.3, CA-28 | automático |
| CA-40 | GIVEN datos con `plazas_campamento` < 0 WHEN arranca la validación THEN la partida no se crea y el error nombra el parámetro; con `plazas_campamento` < `num_colonos_iniciales` hay un aviso y la partida se crea | Parámetros (validación) | automático |
| CA-41 | GIVEN una creación válida con 12 fundadores WHEN se crean THEN este sistema emite 12 comandos de colocación en el punto de inicio a `colonos/transporte` (uno por fundador, en orden de identificador) y no modifica ninguna posición por su cuenta; transporte aplica la colocación (C-A5) | Interacción con transporte; regla 8 | automático |
| CA-33 | GIVEN la partida creada WHEN se captura el campamento al amanecer THEN se ven los 12 fundadores, la pila de leña y la comida con su cantidad real, sin marcadores ni avisos de días restantes | Requisitos visuales | captura |

## Cambio admin (2026-12-30): la comida se estropea y el nopal tiene dos caras
Después del MVP: se cubren con las historias de `production/epics/comida-y-nopal.md`. Cifras de papel.

CA-20 no cuenta el deterioro ni el secado: con ellos, el puente pide secar la fruta y tener despensa (`produccion/recoleccion`, F4). Se rehace en la historia que meta el deterioro.
