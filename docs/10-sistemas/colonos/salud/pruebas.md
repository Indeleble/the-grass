---
titulo: Pruebas — Salud
sistema: colonos/salud
estado: borrador
fecha: 2026-12-09
relacionados: [./especificacion.md]
---

# Pruebas — Salud

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN un colono sin afecciones WHEN se pregunta su estado THEN es sano y su `health_work_factor` vale 1 | Regla 1; F6 | automático |
| CA-02 | GIVEN un colono con una herida leve y una fiebre grave WHEN se pregunta su estado THEN el estado visible es enfermo (la fiebre, la más grave) y el rendimiento es el de la fiebre | Reglas 1 y 7; F6 | automático |
| CA-03 | GIVEN una herida grave y una fiebre grave del mismo colono WHEN se pregunta su estado THEN manda la de menor ID de texto (`fever…` antes que `wound` por orden ordinal del ID) y el rendimiento usa el mínimo de ambas | Estados (empate); F6 | automático |
| CA-04 | GIVEN el catálogo de datos WHEN arranca el juego THEN carga las seis afecciones con ID de texto estable; un ID repetido, un peso fuera de 0–2 o una probabilidad fuera de rango rechaza esa afección con motivo | Regla 2; caso límite de mods | automático |
| CA-05 | GIVEN una afección con `p_base` 0,001 y todos los factores neutros WHEN se calcula la probabilidad THEN vale 0,001 | F1 | automático |
| CA-06 | GIVEN un hacinamiento de F = 2,25 con peso 1 y `p_base` 0,001 WHEN se calcula la probabilidad THEN vale 0,00225 | F1; F2 (ejemplo) | automático |
| CA-07 | GIVEN factores que superan el tope WHEN se calcula la probabilidad THEN no pasa de `p_max_a` | F1 | automático |
| CA-08 | GIVEN una semilla fija y una colonia de 200 colonos WHEN se simulan 100 días dos veces THEN las afecciones de cada colono y día son idénticas | Regla 13 (azar por clave) | automático |
| CA-09 | GIVEN la misma colonia recorrida en distinto orden de colonos WHEN se simula un día THEN el resultado es el mismo (se sortea con el estado del inicio del día) | Regla 13; caso límite del estado del día | automático |
| CA-10 | GIVEN 3 m² por colono con `m2_min` 8 y `k_hac` 2 WHEN se calcula el factor THEN vale 2,25; con 8 m² o más vale 1 | F2 | automático |
| CA-11 | GIVEN una cobertura de letrina de 1 y `r_letrina` 0,3 WHEN se calcula el factor de higiene THEN vale 0,7; sin letrinas vale 1 (no penaliza) | F2; caso límite sin letrinas | automático |
| CA-12 | GIVEN un colono sin vivienda (campamento) WHEN se calcula el hacinamiento THEN usa `camp_area_per_settler_m2` | Caso límite del campamento | automático |
| CA-13 | GIVEN un leñador con riesgo 0,0002/h que trabajó 8 h WHEN se calcula el accidente THEN la probabilidad es 0,0016; un colono que no trabajó tiene 0 | F3; caso límite sin trabajo | automático |
| CA-14 | GIVEN un colono con `max_active_conditions` afecciones WHEN corre el día THEN no se sortea ninguna aparición nueva ni contagio para él | Regla 1; caso límite del tope | automático |
| CA-15 | GIVEN un colono que ya tiene una fiebre WHEN corre el día THEN no puede contraer otra fiebre | Caso límite de una instancia por tipo | automático |
| CA-16 | GIVEN una afección grave con `p_curar` 0,10 y `p_empeorar` 0,10 WHEN se aplica un remedio (×2 y ×0,5) THEN curar 0,20, empeorar 0,05, persistir 0,75; las tres suman 1 | F4; regla 5 | automático |
| CA-17 | GIVEN una afección sin remedio y con `p_curar` + `p_empeorar` mayor que 1 tras multiplicadores WHEN se calculan THEN `p_empeorar` se acota a `1 − p_curar` | F4 | automático |
| CA-18 | GIVEN una afección en grave `days_untreated_to_critical` días sin remedio WHEN corre el día THEN pasa a crítica sin sorteo | Regla 5 | automático |
| CA-19 | GIVEN una afección leve WHEN corre el día THEN nunca pasa a crítica en un solo día; una crítica nunca baja a leve en un día | Estados (un escalón por día) | automático |
| CA-20 | GIVEN un colono de 20 años con una afección crítica y probabilidad de morir 1 en el sorteo WHEN corre el día THEN se emite `lifecycle.die` con la causa de esa afección y, aplicado, el colono muere con ella; en leve o grave no hay sorteo de muerte | Regla 6; F4 | automático |
| CA-21 | GIVEN un colono con una afección crítica y otro con muerte de otro sistema el mismo día WHEN se aplican los comandos THEN la lista del segundo se descarta y no cuenta como muerte por afección | Caso límite de muerte simultánea | automático |
| CA-22 | GIVEN ciclo de vida sin `riesgo_extra_anual` WHEN se calcula el riesgo de un colono con afecciones THEN el riesgo base no cambia (las afecciones no suman a la tabla de edad) | Regla 6 | automático |
| CA-23 | GIVEN fiebre grave (factor 0,4) y herida leve (0,8) WHEN se calcula el rendimiento THEN `health_work_factor` vale 0,4; en crítica vale 0 | F6; regla 7 | automático |
| CA-24 | GIVEN un colono con una afección tratable y remedio en las existencias WHEN llega su hueco del horario THEN consume una dosis como un servicio indivisible (reserva y consumo juntos o nada) | Regla 8; TR-nec-005 | automático |
| CA-25 | GIVEN un colono con una afección tratable y sin remedio WHEN llega su hueco THEN no consume nada y lo reintenta al día siguiente; un colono sano no pide remedio | Regla 8; casos límite del remedio | automático |
| CA-26 | GIVEN dos contagiosos que comparten 14 h al día la vivienda de un sano, β 0,05 y factores 1 WHEN se calcula el contagio THEN la probabilidad es 0,05 × (14/24 + 14/24) ≈ 0,058; sin contagiosos es 0 | F5; regla 9 | automático |
| CA-27 | GIVEN un edificio de una zona en cuarentena con un contagioso residente WHEN corre el día THEN no sale a trabajar ni a servicios fuera y no contagia fuera, y los sanos del edificio siguen pudiendo contagiarse dentro | Regla 10 | automático |
| CA-28 | GIVEN un puesto de trabajo marcado en cuarentena WHEN corre el día THEN los contagiosos asignados al puesto se quedan en su casa y no contagian en el puesto | Regla 10 (corrección); caso límite | automático |
| CA-29 | GIVEN un edificio marcado por sí mismo y por su zona WHEN se quita una de las marcas THEN sigue en cuarentena hasta quitar la otra; una marca sobre un edificio sin contagiosos no tiene efecto | Casos límite de cuarentena | automático |
| CA-30 | GIVEN `health.set_quarantine` del jugador WHEN se aplica en la fase 1 THEN la marca cambia y un edificio demolido pierde la suya | Regla 10; Estados | automático |
| CA-31 | GIVEN una colonia de 12 colonos con 3 afectados (25 %) y `outbreak_alert_fraction` 0,2 y `outbreak_min_settlers` 5 WHEN corre el día THEN hay un aviso informativo de brote; con 3 colonos vivos no hay aviso | Interacción (avisos); caso límite del mínimo | automático |
| CA-32 | GIVEN un hijo recién nacido WHEN se pregunta su estado THEN es sano y no tiene afecciones | Caso límite del nacimiento | automático |
| CA-33 | GIVEN un mod que declara una afección válida WHEN arranca el juego THEN se incluye en el catálogo y se sortea como las demás; el mod no escribe el estado de salud, solo envía comandos | Reglas 2; ModApi | automático |
| CA-34 | GIVEN una partida guardada con afecciones activas, remedios y cuarentenas WHEN se guarda y se carga THEN el estado y el hash son idénticos | Regla 14; ADR-0012 | automático |
| CA-35 | GIVEN el icono de un colono enfermo WHEN se ve la partida THEN se distingue herido de enfermo sin depender del color, y la gravedad se lee por tamaño o relleno; sin destellos peligrosos | Requisitos visuales | captura |
| CA-36 | GIVEN una colonia de 20 colonos en 3 casas sin letrinas y otra con letrinas y viviendas suficientes WHEN corren 60 días con semilla fija THEN la segunda tiene menos afecciones activas de media que la primera | Reglas 3 y 4; F2 (la fantasía del jugador) | soak |
| CA-37 | GIVEN una colonia de 500 colonos con el 20 % afectado WHEN corren 30 días THEN el coste por día cumple el presupuesto del ADR y la memoria no crece por encima de lo previsto | Pendiente de arquitectura 1 | soak |
