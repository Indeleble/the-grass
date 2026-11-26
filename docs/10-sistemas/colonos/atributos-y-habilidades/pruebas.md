---
titulo: Pruebas — Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md]
---

# Pruebas — Atributos y habilidades

Con los valores propuestos en «Parámetros» de la especificación, salvo que el criterio diga otros. Las cifras salen de las fórmulas F1 a F8.

| ID | Criterio (GIVEN / WHEN / THEN) | Cubre (regla, fórmula o caso límite) | Tipo: automático / captura / soak |
|----|--------------------------------|--------------------------------------|-----------------------------------|
| CA-01 | GIVEN los `data/` propuestos WHEN se crea un colono THEN tiene exactamente los 10 atributos con los IDs de `data/` y una habilidad por cada una de las 6 categorías del MVP | Reglas 1 y 8 | automático |
| CA-02 | GIVEN un valor efectivo de 54,6 WHEN la vista lo lee THEN muestra 54 | Regla 2 | automático |
| CA-03 | GIVEN Fuerza con innato 55 y ganancia 15 WHEN se lee a los 30, 46, 50, 60, 76 y 90 años THEN da 70; 70; 67,2; 54,6; 21; 21 (± 1e-6) | Regla 3, regla 6, F1 | automático |
| CA-04 | GIVEN Inteligencia con innato 55 y ganancia 15 WHEN se lee a los 90 años THEN da 70 | Regla 6 (no declina) | automático |
| CA-05 | GIVEN los parámetros propuestos WHEN se calcula el factor de edad justo antes y justo en e2 (56) THEN los dos valen 0,90 (± 1e-6) | F1 (continuidad) | automático |
| CA-06 | GIVEN Salud con innato 1 y ganancia 0 WHEN se lee a los 90 años THEN da 1 | F1 (clamp por abajo) | automático |
| CA-07 | GIVEN un niño recién nacido que nunca trabaja WHEN pasan 10 años de calendario THEN su innato no cambia y su ganancia sigue en 0 | Regla 4; estado Sin trabajar | automático |
| CA-08 | GIVEN un colono de 25 años, con innato + ganancia de 50 en el principal y en el secundario, que trabaja 8 h en un puesto WHEN se cierra el día THEN la ganancia del principal sube 0,0167 y la del secundario 0,0083 (± 1e-4), y los atributos que no son del puesto no cambian | Regla 5, F2 | automático |
| CA-09 | GIVEN un colono con innato 50 que trabaja la jornada completa en el mismo puesto de los 16 a los 46 años WHEN se simulan esos 30 años de calendario THEN su principal efectivo es 70 ± 1 y su secundario 61 ± 1 | F2 (calibración) | automático |
| CA-10 | GIVEN un atributo con innato 99,9 WHEN el colono trabaja 1.000 días a jornada completa en un puesto con ese principal THEN innato + ganancia nunca pasa de 100 | F2 (tope), caso 1 | automático |
| CA-11 | GIVEN madre con innato 70 y ganancia 14, padre con innato 50 y ganancia 0, y `desviacion_herencia` = 0 WHEN nace un hijo THEN su innato en ese atributo es 56,75 (± 1e-6) | Regla 7, F3 | automático |
| CA-12 | GIVEN la misma semilla y los mismos padres WHEN se repite el nacimiento THEN los innatos son idénticos bit a bit | F3 (determinismo) | automático |
| CA-13 | GIVEN una población inicial de F8 y ruido de 14, sin práctica WHEN se simulan 10 generaciones de 1.000 nacimientos con parejas al azar (semilla fija) THEN la media del innato es 50 ± 1 y la desviación 15 ± 1,5 | F3 (diversidad de equilibrio) | automático |
| CA-14 | GIVEN que cada generación gana G = 12 en un atributo antes de tener hijos, sin ruido WHEN pasan 10 generaciones THEN el innato medio es 55,99 ± 0,1 y nunca pasa de 56 | F3 (freno del bucle) | automático |
| CA-15 | GIVEN un colono de 25 años, con principal 50, Inteligencia 50 y habilidad 0, que trabaja 8 h WHEN se cierra el día THEN la habilidad sube 0,146 ± 0,001 | Regla 9, F4 | automático |
| CA-16 | GIVEN principal e Inteligencia en 50, a jornada completa WHEN se simulan los tramos de 16 a 46, de 30 a 45 y de 40 a 50 años THEN la habilidad es 89,7, 61,2 y 38,5 (± 1,5) | F4 (calibración) | automático |
| CA-17 | GIVEN Inteligencia 1 y después 100 WHEN se calcula `factor_inteligencia` THEN da 0,706 y 1,3 | F4 | automático |
| CA-18 | GIVEN principal 100, Inteligencia 100 y 14 años WHEN se simulan 100 años de práctica THEN la habilidad es menor que 100 y nunca baja | F4 (tope) | automático |
| CA-19 | GIVEN una habilidad de 80 WHEN pasan 5 años de calendario sin ninguna hora en su categoría THEN vale 75 ± 0,01 | Regla 10, F5 | automático |
| CA-20 | GIVEN dos habilidades, de 6 y de 3, sin práctica WHEN pasan 3 años de calendario THEN la primera vale exactamente 5 y la segunda sigue en 3 | F5 (suelo), caso 2 | automático |
| CA-21 | GIVEN 6 h trabajadas con `dias_por_estacion` 15 WHEN se calcula F6 THEN da exactamente 4,565625 días naturales de práctica | Regla 11, F6 | automático |
| CA-22 | GIVEN el primer día de partida con inicio a las 6:00 y un colono que trabaja 8 h en una categoría y no trabaja en otra WHEN se cierra el día THEN la práctica es de 6,0875 días naturales y el desuso de la otra categoría usa 4,565625 | Caso 16 | automático |
| CA-23 | GIVEN un colono que trabaja a mitad del día WHEN corren los pasos anteriores al que cierra las 24:00 THEN sus ganancias y habilidades no cambian, y cambian solo en la fase 3 del paso que cierra el día | Regla 12 | automático |
| CA-24 | GIVEN un colono con Fuerza de principal y habilidad en Madera WHEN se cierra el día THEN el Δ de la habilidad se calcula con la Fuerza efectiva de antes del crecimiento de ese día (comparada con un cálculo de referencia) | Caso 7 (orden) | automático |
| CA-25 | GIVEN un colono que trabaja en dos puestos de Madera, uno con Fuerza y otro con Destreza de principal WHEN se cierra el día THEN la habilidad de Madera sube la suma de los dos Δ, cada uno con su principal | Caso 6 | automático |
| CA-26 | GIVEN la semilla fija WHEN se generan 10.000 innatos con F8 THEN la media es 50 ± 0,5, la desviación 15 ± 0,5, entre el 1,8 % y el 2,8 % pasan de 80, y la misma semilla da los mismos 12 colonos | Regla 13, F8 | automático |
| CA-27 | GIVEN un colono inicial de 40 años, con Fuerza 60 e Inteligencia 50 y un oficio de Madera WHEN se generan sus habilidades THEN Madera vale 69,2 ± 0,5; con dos oficios, 44,5 ± 0,5 en cada uno; con 16 años, 0 | F7 | automático |
| CA-28 | GIVEN un colono que muere WHEN pasa un año y nace un hijo suyo THEN sus valores siguen iguales a los de su muerte y F3 usa esos valores | Estado Fallecido, caso 12 | automático |
| CA-29 | GIVEN un nacimiento con un solo padre conocido y ruido 0 WHEN se calcula el innato THEN el padre que falta cuenta como innato 50 y ganancia 0 | Caso 13 (provisional, [PREGUNTA 1] de la especificación) | automático |
| CA-30 | GIVEN `data/` de trabajo con un puesto que tiene la Salud de principal, o el mismo atributo de principal y secundario WHEN arranca la validación THEN se rechaza con un mensaje que nombra el puesto y el atributo | Caso 5; interacción con `colonos/trabajo` | automático |
| CA-31 | GIVEN `edad_declive_fuerte_anios` menor que `edad_inicio_declive_anios`, o un parámetro fuera de rango WHEN arranca la validación THEN se rechaza, no se recorta, con un mensaje que nombra el parámetro | Parámetros (validación) | automático |
| CA-32 | GIVEN dos partidas con `dias_por_estacion` 15 y 30 WHEN un colono trabaja un año de calendario a jornada completa THEN su habilidad final coincide ± 0,5 | Caso 18; interacción con `partida/tiempo` | automático |
| CA-33 | GIVEN una partida guardada y un mod que añade un atributo WHEN se carga dos veces THEN cada colono vivo tiene el atributo nuevo con ganancia 0 y el mismo innato en las dos cargas | Caso 19 | automático |
| CA-34 | GIVEN la misma semilla y el mismo registro de órdenes WHEN se simulan 50 años con nacimientos, trabajo y muertes THEN el hash de los atributos y habilidades es idéntico entre dos ejecuciones y entre velocidades | Determinismo | soak |
| CA-35 | GIVEN un colono seleccionado WHEN se abre su panel THEN se ven los 10 atributos agrupados, con número entero y barra, el desglose (innato, práctica y edad) al pasar el puntero y las habilidades mayores que 0 ordenadas con su tendencia ↑ o ↓ | Requisitos de interfaz | captura |
| CA-36 | GIVEN una zona con trabajadores WHEN se abre su panel THEN se ve la habilidad de cada trabajador en su categoría y no hay ninguna acción de asignar | Requisitos de interfaz (pilar 2) | captura |
| CA-37 | GIVEN un colono de 14 años y otro de 70 WHEN se calcula el factor de edad THEN da 1,037 y 0,05 | F2 (fronteras), casos 8 y 9 | automático |
