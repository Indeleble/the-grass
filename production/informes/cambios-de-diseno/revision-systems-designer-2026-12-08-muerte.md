---
titulo: Revisión del systems-designer — sin muerte por azar antes de los 30 años
sistema: colonos
estado: borrador
fecha: 2026-12-08
relacionados:
  - production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md
  - docs/10-sistemas/colonos/ciclo-de-vida/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - data/settlers/lifecycle/lifecycle.jsonc
---

# Revisión del systems-designer: muerte solo por causas explícitas antes de los 30

**Veredicto: APPROVE WITH CHANGES.** El umbral es sano para el balance. Los cambios que pido son de criterios de prueba y de texto. No hace falta tocar la tabla.

Cálculo a mano con trapecios sobre `mortality_by_age`, Salud 50 y sorteos diarios (el agente no tenía shell: ninguna cifra se ha ejecutado con código). Reproduce las cifras de la propuesta: supervivencia a los 30 de 0,891, edad media al morir de 57,4 hoy y de 63,1 con el umbral.

## 1. Umbral de 30, crecimiento, esperanza y maestría

- **Cuántas muertes se quitan.** Hoy mueren 109 de cada 1.000 nacidos antes de los 30, 72 de ellos antes de los 14. Entre los fundadores (12, de 16 a 45 años) se esperan unas 0,5 muertes por decenio, y el umbral solo quita unas 0,15. En una colonia que tiene unos 30 hijos en 100 años (CA-55) se pierden unas 3 muertes infantiles por siglo. **El cambio en número es pequeño. En la vivencia es grande:** desaparece la muerte infantil por azar.
- **Crecimiento.** Una mujer que nace sobrevive de media durante su edad fértil (18 a 45) un 87 % hoy y un 97 % con el umbral, así que la reproducción neta sube un 11 %. Con unos 6 hijos por mujer (F5) y una generación de unos 28 años, el crecimiento sin límites pasa de un 3,4 % a un 3,8 % al año. Lo que manda son las plazas y la comida (caso 20), no la mortalidad: el bucle positivo (más vivos, más hijos) sigue frenado por la regla 15 (no se concibe con carencia ni sin plaza libre). Este bucle no deja de tener freno.
- **Esperanza de vida (de 57,4 a 63,1).** Es razonable para una colonia sin mortalidad infantil. La esperanza a los 30 no cambia (unos 33 años más).
- **Maestría.** De los que llegan a 16, llegan a 46 hoy el 88 % y con el umbral el 91 %: es un efecto marginal en atributos.
- **Lo que más cambia, y la propuesta no lo destaca: la distancia entre vivir bien y vivir con carencia.** Con carencia permanente la edad media al morir pasa de 40,5 a 53,2. La distancia entre una colonia abastecida y una que vive con carencia baja de 16,9 a 9,9 años, y eso debilita la señal de que la esperanza de vida sale de las condiciones (regla 11). Bajo los 30, el factor de carencia ×3 y el de Salud dejan de tener efecto.

## 2. Corte en seco a los 30

**Aceptable, y lo recomiendo.** El salto de la tasa anual es de 0 a 0,003, que es lo mismo que la tabla vale hoy a los 29,9: el corte no se ve en ninguna estadística. En una colonia de 300 colonos se esperan unas 0,015 muertes al año justo después de cumplir los 30. El caso extremo, con Salud 1 y carencia, salta de 0 a 0,0134.

La alternativa mínima sería una rampa lineal de 25 a 30, con `riesgo × (edad − 25) / 5`. Reintroduce un 0,7 % de muertes por azar entre los 25 y los 30, que es justo lo que el usuario ha descartado. Además añade un parámetro (`mortality_ramp_years`, que valdría 0 por defecto). **No la recomiendo.**

## 3. ¿Retocar la tabla desde los 30?

**No hace falta ahora. Conviene esperar a la historia 026 y al soak.** La tabla desde los 30 da unas cifras de supervivencia coherentes (49 % a los 65, 0,8 % a los 85). Que los puntos de 0, 1, 5 y 14 años queden sin efecto con el umbral 30 es correcto, siempre que lo diga el comentario del `.jsonc`. Lo único que podría pedir un retoque es la distancia con la carencia del punto 1 (pregunta P2).

## 4. MVP sin necesidades: nadie menor de 30 puede morir

- **El riesgo existe, pero es de calendario, no de diseño.** Los menores de 30 morían muy poco por azar (unas 3 muertes por siglo), así que la tensión no venía de ahí. La tensión del MVP viene de la privación: comida inicial hasta el día 31 y muerte hacia el día 41. Sin la épica N4, esa tensión no existe a ninguna edad, porque con la tabla de los 30 en adelante solo se muere de viejo.
- **No hay estrategia dominante nueva.** El jugador no elige edades ni actúa sobre el ciclo de vida (regla 17).
- **Hallazgo que hereda necesidades, no este cambio.** Las horas letales son «seguidas» y vuelven a 0 en cuanto el colono sale de Agotada (necesidades, regla 19). Ahora esa es la única muerte posible por debajo de los 30, así que un reparto que deje a los colonos rozando el agotamiento sin llegar a 192 h seguidas (o 72 h) los mantiene vivos indefinidamente. Lo dejo como nota para cuando se revise necesidades; no bloquea esta propuesta.
- **Mitigación mínima dentro del MVP:** que N4 (privación) sea requisito antes de cerrar el soak de 026 y de cualquier prueba de juego que mida la tensión. CA-56 y CA-99 ya dependen de ella. Además, dejar escrito en la historia 026 que una corrida sin necesidades no sirve para valorar el balance.

## 5. Pilares y §6

No se rompe ninguno. La muerte sigue siendo probabilística desde los 30, la esperanza de vida sigue saliendo de las condiciones (con menos peso, punto 1) y el pilar 5 sale reforzado: más generaciones a la vez y cada muerte joven tiene un porqué. La regla 17 («ni matar ni salvar») no cambia.

## 6. Criterios de prueba

Son comprobables CA-95 (el valor esperado de 0,003 × 1,49 × 3 es **0,01341**), CA-96, CA-97 (0,030, 0,007 y 0,002375, comprobados), CA-98, CA-07, CA-11, CA-56 y CA-59. CA-51 también: los rangos rodean el valor calculado (92,1 %, 48,5 %, 0,8 % y 63,1), y en una cohorte de 10.000 el error de la media ronda ±0,15 años.

**Necesitan cambios:**

- **CA-52.** «Se vuelve a medir» no se puede comprobar. El declive de la Salud actúa sobre todo por encima de los 30, así que se puede mantener el rango de 0,3 a 1,5 años. El rango de 51 a 55 años para la carencia permanente está bien (calculado: 53,2).
- **CA-55.** Mantener «al menos 30 hijos» como suelo: el cambio solo aumenta la natalidad, así que el suelo no baja.
- **CA-100.** Concretar el arranque: el mismo de CA-55 (12 fundadores, semilla 7, todo de sobra). Comprobar además que toda muerte de menos de 30 años tiene una causa de privación o de mod, y que toda muerte de `natural_causes` tiene 30 años o más.
- **CA-96.** Falta el caso complementario: un colono de 30 años con `riesgo_extra_anual` 100 muere ese día (p = 1). Sin él, un umbral que lo anulara todo pasaría el test.
- **CA-99.** Añadirlo a la lista de criterios pendientes de la línea 19 de `pruebas.md`. Añadir la interacción con mods: CA-62 con un colono de 20 años aplica la causa del mod.
- **Falta en la propuesta, apartado f.** Hay que reescribir el caso 20, porque hoy dice que «la carencia triplica [el] riesgo» de los niños y eso deja de ser cierto. También el caso 13 (riesgo 0 por debajo del umbral) y en F8 las cifras de 88 % a 91 % y de 56–57 a unos 63 años.

## Cambios pedidos

1. CA-52 con rango numérico, de 0,3 a 1,5 años.
2. CA-55 con suelo de 30 hijos.
3. CA-100 con el arranque de CA-55 y la comprobación de las causas.
4. CA-96 con su caso complementario a los 30 años.
5. CA-95 con el valor 0,01341.
6. CA-99 en la lista de pendientes, más el caso del mod con un colono joven.
7. Casos 13 y 20 y F8 reescritos. Comentario en el `.jsonc` sobre los puntos que quedan por debajo del umbral.
8. La historia 026 mide y publica la distancia de edad media al morir entre una colonia abastecida y una con carencia permanente, y no se cierra sin N4.

## Preguntas abiertas para el usuario

- **P1. Esperanza de 63 años.** Aceptarla (recomendada: se queda en 63 y el soak la confirma) o volver a unos 57 (se escala la tabla de los 30 en adelante).
- **P2. Distancia entre vivir bien y vivir con carencia (de 16,9 a 9,9 años).** Medir antes de decidir (recomendada: se mide en el soak de 026 y se decide con el dato) o subir ahora `deprivation_risk_factor` de 3 a unos 5.
- **P3. Rampa antes de los 30.** Sin rampa (recomendada) o con rampa (parámetro `mortality_ramp_years`, que valdría 0 por defecto).
- **P4. La causa de una enfermedad cuando llegue `colonos/salud` (N5).** Su propia causa a cualquier edad (recomendada: cada riesgo de salud se sortea aparte con su propia causa y `riesgo_extra_anual` desaparece, así la misma enfermedad no sale como «Enfermedad» a los 25 años y como «Causas naturales» a los 35) o como está ahora.
