---
titulo: Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/colonist-attributes.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Atributos y habilidades

## Resumen
Cada colono tiene diez atributos, la suma de un innato heredado y de una ganancia por práctica, con declive físico por la edad, y una habilidad base de 0 a 100 por cada categoría de trabajo. La habilidad se gana trabajando, más deprisa cuanto más joven, más dotado y más inteligente es el colono, y se oxida con el desuso. La herencia mezcla los innatos de los padres con parte de lo que practicaron y vuelve hacia la media, para que no suba sin límite. El jugador no actúa sobre el sistema: lo consulta en el panel y en la lista, y nota sus efectos en el trabajo y en las generaciones.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `partida/tiempo (fuerte); colonos/ciclo-de-vida y colonos/trabajo (contratos provisionales, en ciclo)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece`

## Origen en la descripción
- §6 Núcleo de la primera versión (D9): «Atributos, habilidad base, edad y herencia. Los atributos, con herencia parcial de los padres, crecen con la práctica. La habilidad base crece con el trabajo en una categoría».
- §6 Necesidades y trabajo: el colono «se asigna automáticamente al puesto que mejor encaja con sus atributos» y «el jugador no microgestiona colonos individuales».
- §6 Inicio: un grupo de 12 colonos de 16 a 45 años con atributos aleatorios.
- §6 Documentado para después (D9): techo genético, rasgos, especializaciones, educación y afinidades. No entran en esta especificación.
- §3 Generacional y §2, pilar 5: los colonos crecen, aprenden, heredan, envejecen y mueren.
- Borrador de entrada: `colonist-attributes.md` (secciones de núcleo según la trazabilidad) y «Atributo Salud» de `medicine.md`.

## Visión general
Cada colono tiene unos **atributos**, que dicen cómo es (fuerte, diestro, inteligente…), y una **habilidad base** por cada categoría de trabajo, que dice qué sabe hacer (madera, piedra, agricultura…). Los atributos se heredan en parte de los padres, crecen despacio con la práctica y, en el caso de los físicos, declinan con la edad. La habilidad se gana trabajando, más deprisa cuanto más joven, más inteligente y mejor dotado para ese trabajo es el colono, y se oxida cuando deja de practicarla.

Es sobre todo una capa interna. Trabajo lee estos valores para la eficiencia y para asignar a cada colono al puesto que mejor le encaja; los leen también ciclo de vida, salud, investigación y herramientas. El jugador no actúa sobre ellos: los consulta en el panel del colono y nota sus efectos en el mundo, en quién rinde más, en qué colonos envejecen siendo maestros de su oficio y en cómo llega preparada cada generación.

Sin este subsistema los colonos serían intercambiables, y no habría trayectorias ni generaciones que se diferencien (pilar 5).

## Fantasía del jugador
El jugador no forma a nadie a mano: nota los efectos y consulta los valores (elección del usuario, 2026-11-26). Tiene tres momentos (elección del usuario, 2026-11-26):

- **Las condiciones hacen el talento** (pilar 2). El jugador mantiene la producción estable, con zonas que no cambian cada estación y talleres que siguen abiertos, y los colonos se quedan en su oficio y mejoran en él. Con los años, la colonia se vuelve buena en lo que hace: una colonia que vive del campo acaba teniendo campesinos expertos y colonos con gran conocimiento natural.
- **El maestro y el aprendiz** (pilares 5 y 3). Un viejo cantero ya no tiene la fuerza de antes, pero sabe más que nadie. Cuando muere, la cantera rinde menos durante años, hasta que un joven llega a su nivel. La experiencia vale, y perderla tiene consecuencias.
- **El oficio que pasa de generación en generación** (pilar 5). Una hija hereda la destreza de su madre, entra a los 16 en el taller de madera y a los 40 es la mejor carpintera del valle. El jugador ve trayectorias que cruzan generaciones.

Referencias: Banished (los colonos ganan oficio con el tiempo) y la comunidad pequeña en la que cada persona cuenta.

## Diseño detallado
### Reglas
**Atributos**
1. **Lista.** Cada colono tiene diez atributos, definidos en `data/` con un ID de texto estable (elección del usuario, 2026-11-26; B: colonist-attributes §Atributos):
   - físicos: Fuerza, Destreza, Resistencia, Velocidad y Salud;
   - mentales: Inteligencia, Conocimiento natural y Creatividad;
   - sociales: Carisma y Empatía.

   Qué mide cada uno es lo que dicen las tablas del borrador. La Salud es independiente de la Resistencia: mide la robustez ante la enfermedad y la recuperación (B: medicine §Atributo Salud). Están todos desde el MVP, aunque aún no los lea ningún sistema, para que ya se hereden cuando lleguen sus usos.
2. **Escala.** Un atributo va de 1 a 100. Los rangos orientativos del borrador son una guía de lectura, no reglas: 1–20 muy bajo, 21–40 bajo, 41–60 normal, 61–80 notable, 81–100 excepcional y raro (B: §Rangos orientativos). El valor interno no es entero, porque crece en fracciones cada día; el jugador ve la parte entera.
3. **Composición.** Cada atributo tiene dos partes guardadas:
   - el **innato**, fijado al nacer y que no cambia nunca;
   - la **ganancia por práctica**, que empieza en 0 y solo sube.

   El **valor efectivo**, el que leen los demás sistemas, es la suma de las dos multiplicada por el factor de edad del atributo (regla 6) y acotada a 1–100 (F1).
4. **Infancia** (elección del usuario, 2026-11-26). Un colono nacido en la colonia recibe al nacer su innato heredado (regla 7). Sus atributos no cambian hasta la primera hora que trabaja; desde entonces crecen con la práctica. El desarrollo en la infancia por el entorno y la educación están aplazados (D9). Cuando lleguen, añadirán ganancia antes de esa edad sin cambiar esta regla.
5. **Crecimiento con la práctica** (elección del usuario, 2026-11-26).
   - Cada hora trabajada en un puesto hace crecer su atributo principal y, más despacio, su secundario. Qué atributos tiene cada puesto lo declara `colonos/trabajo`.
   - Se crece más deprisa con valores bajos y más despacio cerca de 100, y más deprisa cuanto más joven es el colono (F2).
   - La Salud no es atributo de ningún puesto y no crece con la práctica: solo la cambian la herencia y la edad.
   - Un colono que cambia mucho de trabajo reparte su práctica y no profundiza en ningún atributo. No hace falta una regla para eso: sale de las fórmulas (B: §Reglas de desarrollo).
   - Los atributos no se pierden por desuso; solo los cambia la edad.
6. **Declive con la edad** (elección del usuario, 2026-11-26). Fuerza, Velocidad, Resistencia y Salud declinan con la edad: levemente desde `edad_inicio_declive_anios` (propuesta: 46) y claramente desde `edad_declive_fuerte_anios` (propuesta: 56) (B: §Ciclo de vida, tabla). El declive es un factor que depende solo de la edad y no se guarda: si el colono vuelve a una edad menor, por ejemplo en una prueba, el valor vuelve. Los atributos mentales y sociales no declinan y pueden seguir creciendo.
7. **Herencia** (elección del usuario, 2026-11-26). Al nacer, cada innato del hijo se calcula así (F3):
   - se parte de la media de los innatos de los padres, más una fracción `fraccion_practica_heredada` de la media de sus ganancias por práctica en ese momento;
   - ese valor vuelve hacia la `media_poblacion` según `heredabilidad`, que es menor que 1;
   - se suma una variación aleatoria con la semilla.

   El declive por edad de los padres no se hereda. Por la vuelta a la media, una colonia que lleva generaciones en el campo llega a un equilibrio con más Conocimiento natural, pero no sube sin límite (B: §Herencia, con freno).

**Habilidad base**
8. **Categorías** (elección del usuario, 2026-11-26). Cada categoría de trabajo tiene una habilidad base, de 0 a 100. Las categorías viven en `data/` con un ID estable, y cada puesto declara la suya (`colonos/trabajo`).
   - En el MVP: Madera, Piedra, Agricultura, Construcción, Logística y Recolección. Recolección es nueva, para `produccion/recoleccion`.
   - Metales, Artesanía, Ganadería, Cocina, Medicina, Investigación y Minería se añaden con sus sistemas.
   - Exploración queda fuera (D22).
   - Las especializaciones están aplazadas (D9).
9. **Aprendizaje** (elección del usuario, 2026-11-26). Cada hora trabajada en un puesto hace crecer la habilidad base de su categoría. La velocidad depende de la edad, del atributo principal del puesto y de la Inteligencia, y es menor cerca de 100 (F4, a partir de B: §Curva de aprendizaje por edad). Joven y bien dotado aprende antes; mayor, más despacio. Llegar a maestro solo es posible quedándose en el oficio desde joven, y no hay ninguna regla que lo prohíba de otro modo (B: §Curva de aprendizaje).
10. **Desuso.** Un día natural sin práctica en una categoría resta `decaimiento_desuso_por_anio` / 365,25 a su habilidad (propuesta: 1 punto al año). Nunca baja de `suelo_desuso` (propuesta: 5), y si ya estaba por debajo de ese suelo, no baja (F5; B: §Decaimiento por desuso). Un colono que ha dejado de trabajar, como un anciano, pierde habilidad despacio.

**Práctica y tiempo**
11. **Qué es práctica.** Son las horas de mundo que el colono trabaja en un puesto, según `colonos/trabajo`.
    - Se convierten en días naturales de práctica con `jornada_referencia_h`, la jornada completa (propuesta: 8 h), y `factor_calendario` (tiempo, F2). Un día de juego con la jornada completa equivale a `factor_calendario` días naturales de práctica, y un año de calendario a tiempo completo, a un año de práctica.
    - Con una jornada más corta (D31), se aprende menos: es la tensión aceptada entre tiempo libre y oficio (elección del usuario, 2026-11-26). El ocio ligado al oficio podrá sumar práctica cuando exista `colonos/ocio`.
12. **Cadencia.** Las horas se acumulan durante el día, porque son del reloj del día, y el crecimiento y el desuso se aplican una vez al día en el **paso diario interno** (tiempo, regla 12, fase 3), con la edad que hay al cerrar el día. Su orden en esa fase respecto a ciclo de vida y trabajo es la [PREGUNTA 3]. Es una tasa lenta (tiempo, regla 4). El valor efectivo se puede leer en cualquier momento: el declive se evalúa con la edad que tiene el colono al leerlo.

**Colonos iniciales**
13. **Generación** (elección del usuario, 2026-11-26). Cuántos son y qué edades tienen lo decide `partida/inicio-y-fin` (B: 12 colonos de 16 a 45 años). Este sistema les da:
    - un innato por atributo, sacado con la semilla de una distribución de `data/` (propuesta: media 50 y desviación 15, acotada a 1–100), con la ganancia por práctica a 0;
    - un **oficio previo**: entre 1 y 2 categorías del MVP, elegidas con la semilla. Su habilidad es la que habría ganado con F4 trabajando `fraccion_jornada_vida_previa` de la jornada (propuesta: 0,5, porque fue una vida de desplazamientos) desde los 16 años hasta su edad, repartida a partes iguales entre sus oficios. Un colono de 40 años ya sabe algo.

**Lo que el jugador no puede hacer:** cambiar atributos o habilidades, elegir qué aprende un colono, mandarlo a formarse ni decidir la herencia. Este sistema no tiene órdenes del jugador ni da avisos: no hay estado crítico, y la regla de los avisos es dar el estado, nunca la predicción.

### Estados y transiciones
**Colono, respecto a este sistema**

| Estado | Qué cambia | Entrada | Salida |
|---|---|---|---|
| Sin trabajar | Nada: atributos fijos y habilidades a 0. Solo el declive por edad, que no le toca en la práctica | Nacer en la colonia | Primera hora trabajada → Activo |
| Activo | Crecimiento en los días con práctica y desuso en los días sin práctica de cada categoría; declive por edad | Primera hora trabajada; los colonos iniciales empiezan aquí | Muerte → Fallecido |
| Fallecido | Nada: los valores se congelan en el momento de la muerte | Muerte (`colonos/ciclo-de-vida`) | — |

Un colono Activo que deja de trabajar, por vejez, enfermedad o falta de puestos, sigue Activo: no aprende, y sus habilidades caen por desuso. Una hora trabajada no lo devuelve a Sin trabajar: no hay vuelta atrás.

**Habilidad base de una categoría**

| Estado | Condición | En el paso diario |
|---|---|---|
| Sin práctica | 0 y nunca practicada | Nada |
| Practicada hoy | Con horas en la categoría ese día | Crece (F4) |
| En desuso | Mayor que 0 y sin horas ese día | Baja (F5) hasta el suelo |
| En el suelo | En desuso y en el mínimo `min(suelo_desuso, valor)` | Nada |

Se pasa de un estado a otro cada día según haya o no horas en la categoría.

### Interacción con otros sistemas
Este sistema es el dueño de los innatos, las ganancias por práctica y las habilidades. Nadie los escribe directamente, y no recibe órdenes del jugador. Los demás leen los valores efectivos.

| Sistema | Entra a atributos | Sale de atributos | Dueño |
|---|---|---|---|
| partida/tiempo | — | Contador de días naturales, `factor_calendario`, cambio de día (fase 3) | Tiempo (el reloj); este sistema (sus tasas) |
| colonos/ciclo-de-vida | Edad de cada colono; nacimiento con sus dos padres; muerte | Valores efectivos (la Salud, para el riesgo de muerte) | Ciclo de vida (edad, nacimiento, muerte); este sistema (los valores) |
| colonos/trabajo | Por colono y día: horas trabajadas por puesto, con su categoría y sus atributos principal y secundario | Valores efectivos y habilidad base por categoría (para la eficiencia y la asignación) | Trabajo (puestos, eficiencia, asignación, B: §Fórmulas de eficiencia); este sistema (los valores) |
| colonos/salud | — | Salud efectiva | Salud (enfermar y recuperarse) |
| progresion/investigacion, produccion/herramientas, colonos/animo | — | Valores efectivos (Inteligencia, Destreza, Carisma…) | Cada uno (sus efectos) |
| partida/inicio-y-fin | Número y edades de los colonos iniciales | Innatos y oficio previo | Inicio (número y edades); este sistema (los valores) |
| partida/guardado | — | Innatos, ganancias, habilidades, último día de práctica de cada categoría y horas del día en curso | Guardado |
| Interfaz (panel del colono, lista) | — | Valores efectivos e innatos | Interfaz |

Contratos provisionales: trabajo, ciclo de vida, salud, inicio y fin no tienen especificación todavía. Lo que este sistema les pide (las horas por puesto con su categoría y atributos, la edad, el nacimiento con dos padres) se marca como provisional y se confirma al especificarlos.

## Fórmulas
Todos los procesos son tasas lentas del reloj natural (tiempo, regla 4) y se aplican en el paso diario interno (regla 12), salvo F1, que se evalúa al leer. Los valores iniciales son propuestas; su lugar es `data/` (ver Parámetros).

### F1. Valor efectivo de un atributo

La fórmula `valor_efectivo` se define como:

`valor_efectivo = clamp((innato + ganancia) × factor_edad_atributo(edad), 1, 100)`

`factor_edad_atributo(edad)` vale 1 para los atributos que no declinan. Para Fuerza, Velocidad, Resistencia y Salud (regla 6):
- si edad < e1: 1;
- si e1 ≤ edad < e2: 1 − `pendiente_leve_por_anio` × (edad − e1);
- si edad ≥ e2: max(`factor_edad_min`, 1 − `pendiente_leve_por_anio` × (e2 − e1) − `pendiente_fuerte_por_anio` × (edad − e2)).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| innato | real | 1–100 | puntos | calculado (F3, F8) | Parte fijada al nacer |
| ganancia | real | 0–(100 − innato) | puntos | calculado (F2) | Parte ganada con la práctica |
| edad | real | 0 o más | años | calculado (`colonos/ciclo-de-vida`) | Edad al leer |
| e1 = `edad_inicio_declive_anios` | real | 35–60 | años | data/ | Inicio del declive leve (propuesta: 46) |
| e2 = `edad_declive_fuerte_anios` | real | e1–75 | años | data/ | Inicio del declive claro (propuesta: 56) |
| `pendiente_leve_por_anio` | real | 0–0,03 | 1/año | data/ | Pérdida por año entre e1 y e2 (propuesta: 0,01) |
| `pendiente_fuerte_por_anio` | real | 0–0,08 | 1/año | data/ | Pérdida por año desde e2 (propuesta: 0,03) |
| `factor_edad_min` | real | 0,1–1 | — | data/ | Suelo del declive (propuesta: 0,3) |

**Rango de salida:** de 1 a 100. Como F2 nunca deja que innato + ganancia pase de 100, el clamp solo actúa por abajo (con innato 1 y factor 0,3 daría 0,3, que se sube a 1). El factor es continuo en e1 y en e2.
**Ejemplo:** Fuerza con innato 55 y ganancia 15 a los 60 años: factor = 1 − 0,01 × 10 − 0,03 × 4 = 0,78, y el valor efectivo es 70 × 0,78 = 54,6, que el jugador ve como 54. A los 46 años sería 70; desde los 76 el factor está en su suelo de 0,3, y el valor es 21.

### F2. Crecimiento de un atributo

La fórmula `Δganancia` se define, por día y por cada puesto en el que el atributo es principal o secundario, como:

`Δganancia = tasa_atributo_por_anio / 365,25 × dias_practica × factor_aprendizaje_edad(edad) × peso_rol × (100 − (innato + ganancia)) / 100`

con

`factor_aprendizaje_edad(edad) = max(factor_aprendizaje_min, (edad_fin_aprendizaje_anios − edad) / (edad_fin_aprendizaje_anios − edad_aprendizaje_pleno_anios))`

que es la curva del borrador, (70 − edad) / 54 (B: §Curva de aprendizaje por edad). Si un atributo es principal o secundario en varios puestos el mismo día, se suman sus Δ en el orden estable de los puestos.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `tasa_atributo_por_anio` | real | 0,5–6 | puntos/año | data/ | Crecimiento en un año de práctica a tiempo completo, con todo el margen hasta 100 libre y factor de edad 1 (propuesta: 2,4) |
| dias_practica | real | 0 a 3 × factor_calendario | días naturales | calculado (F6) | Práctica del día en ese puesto |
| peso_rol | real | 0–1 | — | 1 para el principal (constante de la regla) · data/ para el secundario (`peso_atributo_secundario`) | Principal 1; secundario (propuesta: 0,5) |
| `edad_aprendizaje_pleno_anios` | real | 10–25 | años | data/ | Edad con factor 1 (propuesta: 16) |
| `edad_fin_aprendizaje_anios` | real | `edad_aprendizaje_pleno_anios` + 10 a 100 | años | data/ | Edad en la que el factor llegaría a 0 (propuesta: 70) |
| `factor_aprendizaje_min` | real | 0–0,5 | — | data/ | Suelo del factor (propuesta: 0,05) |

**Rango de salida:** Δ ≥ 0, e innato + ganancia nunca pasa de 100 porque el crecimiento tiende a 0 al acercarse. El factor de edad vale 1,04 a los 14, 1 a los 16, 0,83 a los 25, 0,46 a los 45, 0,28 a los 55 y 0,05 desde los 67,3.
**Calibración:** un colono con innato 50 que trabaja a tiempo completo de los 16 a los 46 llega a unos **70** en su atributo principal (∫ del factor de edad = 21,67 años; 50 × e^(−2,4 × 0,2167) = 29,7 de margen) y a unos **61** en el secundario. Con innato 10, llega a 46: el que parte bajo crece más.
**Ejemplo de un día:** jornada completa (6,0875 días naturales), 25 años (factor 0,833), principal con innato + ganancia de 50: 2,4 / 365,25 × 6,0875 × 0,833 × 1 × 0,5 = **0,0167** puntos.

### F3. Innato heredado

La fórmula `innato_hijo` se define, por atributo, como:

`m = (innato_p1 + innato_p2) / 2 + fraccion_practica_heredada × (ganancia_p1 + ganancia_p2) / 2`

`innato_hijo = clamp(media_poblacion + heredabilidad × (m − media_poblacion) + ruido, 1, 100)`, con `ruido ~ Normal(0, desviacion_herencia)` sacado con la semilla.

Las ganancias de los padres son las del momento del nacimiento; si un padre ha muerto, las de su muerte (estado Fallecido).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| innato_p1, innato_p2, ganancia_p1, ganancia_p2 | real | como en F1 | puntos | calculado | De los padres |
| `media_poblacion` | real | 30–70 | puntos | data/ | Media hacia la que se vuelve (propuesta: 50) |
| `heredabilidad` | real | 0–0,9 | — | data/ | Cuánto se parece el hijo a sus padres (propuesta: 0,5). Menor que 1 para frenar el bucle |
| `fraccion_practica_heredada` | real | 0–1 | — | data/ | Parte de lo practicado que pasa a los hijos (propuesta: 0,5) |
| `desviacion_herencia` | real | 0–25 | puntos | data/ | Variación entre hermanos (propuesta: 14) |

**Rango de salida:** de 1 a 100.
**Por qué 14:** con padres que no se parecen entre sí, la diversidad de la población se estabiliza en D = √(σ² / (1 − h²/2)). Con σ = 14 y h = 0,5, D ≈ 15, la misma que la de los colonos iniciales (F8). Con σ = 10 bajaría a 10,7 y los colonos se irían pareciendo con las generaciones.
**Freno del bucle:** si cada generación practica el mismo oficio y gana G en su atributo hasta tener hijos, la desviación del innato sobre la media tiende a h × f × G / (1 − h) = 0,5 × G con los valores propuestos. Con G ≈ 12 (lo ganado de los 16 a los 30), una colonia que vive del campo se estabiliza hacia **56** de innato en Conocimiento natural, y la mitad de esa subida llega en la primera generación.
**Ejemplo:** madre con innato 70 y ganancia 14, padre con innato 50 y ganancia 0: m = 60 + 0,5 × 7 = 63,5; innato del hijo = 50 + 0,5 × 13,5 + ruido = 56,75 + ruido (desviación 14).

### F4. Aprendizaje de la habilidad base

La fórmula `Δhabilidad` se define, por día y por categoría, sumando los puestos de esa categoría en su orden estable, como (curva saturante, elección del usuario, 2026-11-26):

`Δhabilidad = tasa_habilidad_por_anio / 365,25 × dias_practica × factor_aprendizaje_edad(edad) × (principal_efectivo / 100) × factor_inteligencia × (100 − habilidad) / 100`

con

`factor_inteligencia = factor_int_min + factor_int_rango × inteligencia_efectiva / 100` (B: 0,7 + 0,6 × Inteligencia / 100).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `tasa_habilidad_por_anio` | real | 5–50 | puntos/año | data/ | Aprendizaje en un año a tiempo completo, con todo el margen libre, factor de edad 1, principal 100 e Inteligencia que da factor 1 (propuesta: 21, calibrada con los ejemplos del borrador) |
| dias_practica | real | 0 a 3 × factor_calendario | días naturales | calculado (F6) | Práctica del día en ese puesto |
| factor_aprendizaje_edad | real | `factor_aprendizaje_min`–1,1 | — | calculado (F2) | Curva de edad |
| principal_efectivo | real | 1–100 | puntos | calculado (F1) | Atributo principal del puesto, ese día |
| inteligencia_efectiva | real | 1–100 | puntos | calculado (F1) | — |
| `factor_int_min` | real | 0,3–1 | — | data/ | Propuesta: 0,7 (B) |
| `factor_int_rango` | real | 0–1 | — | data/ | Propuesta: 0,6 (B) |
| habilidad | real | 0–100 | puntos | calculado | Valor antes del día |

**Rango de salida:** factor de Inteligencia entre 0,706 y 1,3. Con jornada completa, Δ va de 0 a unos 0,47 puntos por día de juego (14 años, principal 100, Inteligencia 100, habilidad 0). La habilidad tiende a 100 sin llegar.
**Calibración** (atributo principal e Inteligencia en 50, a tiempo completo; B: §Curva de aprendizaje por edad):
| Colono | Tramo | Borrador | Esta fórmula |
|---|---|---|---|
| A | de 16 a 46 | 90 o más | 90 |
| B | de 30 a 45 | ~45 | 61 |
| C | de 40 a 50 | ~18 | 39 |

Con la curva saturante, el que empieza tarde se pone al día más deprisa que en los ejemplos del borrador; es la elección del usuario. Un colono con principal e Inteligencia en 80 que empieza a los 16 llega a 98,6 a los 46.
**Ejemplo de un día:** jornada completa, 25 años, principal 50, Inteligencia 50, habilidad 0: 21 / 365,25 × 6,0875 × 0,833 × 0,5 × 1 × 1 = **0,146** puntos; unos 8,7 en su primer año.

### F5. Desuso

La fórmula `habilidad'` se define, por día y por categoría sin ninguna hora ese día, como:

`habilidad' = max(min(suelo_desuso, habilidad), habilidad − decaimiento_desuso_por_anio / 365,25 × dias_naturales_del_dia)`

donde `dias_naturales_del_dia` es lo que suma ese día el contador de tiempo (`factor_calendario`; el primer día, su parte: tiempo, regla 3).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `decaimiento_desuso_por_anio` | real | 0–10 | puntos/año | data/ | Propuesta: 1 (B) |
| `suelo_desuso` | real | 0–30 | puntos | data/ | Propuesta: 5 (B) |
| dias_naturales_del_dia | real | 0–9,13 | días naturales | tiempo (F2, regla 4) | Días naturales que suma el día |

**Rango de salida:** de `min(suelo_desuso, habilidad)` a la habilidad anterior; nunca sube.
**Ejemplo:** un maestro de 80 que pasa cinco años sin trabajar en su oficio baja a 75.

### F6. Días de práctica

La fórmula `dias_practica` se define, por puesto y día, como:

`dias_practica = horas_trabajadas_puesto / jornada_referencia_h × factor_calendario`

Usa `factor_calendario` y no los días que suma el día: una hora de trabajo vale siempre lo mismo, también el primer día parcial, en el que la jornada cabe entera (decisión del usuario, 2026-11-26; caso límite 16). El desuso (F5) sí usa los días que suma el día, porque mide el tiempo que pasa.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_trabajadas_puesto | real | 0–24 | h de mundo | calculado (`colonos/trabajo`) | Horas del día en ese puesto |
| `jornada_referencia_h` | real | 4–12 | h | data/ | Jornada completa (propuesta: 8, la de las franjas de trabajo de tiempo) |
| factor_calendario | racional | 1,01–9,13 | días naturales / día de juego | tiempo (F2) | 6,0875 con 15 días por estación |

**Rango de salida:** de 0 a 3 × `factor_calendario` (24 h con jornada de 8). Con 9,13 de factor (10 días por estación), hasta 27,4.
**Ejemplo:** 6 h → 0,75 × 6,0875 = 4,57 días naturales de práctica.

### F7. Oficio previo de los colonos iniciales

La fórmula `habilidad_inicial` se define, para cada uno de los `n_oficios` (1 o 2) del colono, como la integral cerrada de F4 desde `edad_aprendizaje_pleno_anios` hasta su edad:

`habilidad_inicial = 100 × (1 − exp(−k × I))`

`k = tasa_habilidad_por_anio × fraccion_jornada_vida_previa / n_oficios × (referencia_efectivo / 100) × factor_inteligencia / 100`

`I = ∫ factor_aprendizaje_edad(t) dt` entre `edad_aprendizaje_pleno_anios` y la edad (0 si es menor).

`referencia_efectivo` es el valor efectivo del **atributo de referencia** que cada categoría declara en `data/` (por ejemplo, Madera → Fuerza): una categoría no tiene puesto, así que hace falta uno para el oficio previo.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `fraccion_jornada_vida_previa` | real | 0–1 | — | data/ | Parte de la jornada que trabajaron antes del valle (propuesta: 0,5) |
| `oficios_previos_min`, `oficios_previos_max` | int | 0–3 | categorías | data/ | Cuántos oficios previos (propuesta: 1 y 2) |
| `atributo_referencia` (por categoría) | ID | uno de los diez | — | data/ | Atributo con que se calcula el oficio previo |
| I | real | 0–21,2 (edades de 16 a 45) | años | calculado | Integral del factor de edad |

**Rango de salida:** de 0 (16 años) a menos de 100.
**Ejemplo:** 40 años, Fuerza 60, Inteligencia 50, un oficio: I = 18,67; k × I = 21 × 0,5 × 0,6 × 1 × 18,67 / 100 = 1,176; habilidad = 100 × (1 − e^(−1,176)) = **69**. Con dos oficios, 44,5 en cada uno.

### F8. Innato de los colonos iniciales

La fórmula `innato_inicial` se define, por colono y atributo, como:

`innato_inicial = clamp(Normal(media_inicial, desviacion_inicial), 1, 100)`, sacado con la semilla.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `media_inicial` | real | 30–70 | puntos | data/ | Propuesta: 50 |
| `desviacion_inicial` | real | 5–25 | puntos | data/ | Propuesta: 15 |

**Rango de salida:** de 1 a 100. Con 50 y 15, un valor pasa de 80 en un 2,3 % de los casos: con 12 colonos y 10 atributos, unos 3 valores excepcionales en toda la colonia, como piden los rangos orientativos (B).
**Ejemplo:** una tirada de +1,2 desviaciones da 68.

## Casos límite
1. **Si innato + ganancia llega a 100:** F2 da 0 y el atributo no sube más. Por el clamp de F1 no puede pasar de 100.
2. **Si la habilidad ya está por debajo de `suelo_desuso` y no se practica:** no baja (F5). Una habilidad de 3 se queda en 3.
3. **Si un colono trabaja en una categoría solo unos minutos un día:** ese día cuenta como practicado, con su Δ proporcional a las horas, y no decae. El jugador no puede provocarlo a propósito, porque no asigna puestos; lo decide `colonos/trabajo`.
4. **Si un puesto no tiene atributo secundario:** solo crece el principal.
5. **Si un puesto declara el mismo atributo como principal y secundario, o declara un atributo no practicable (la Salud):** la validación de `data/` lo rechaza con un mensaje que nombra el puesto y el atributo. La comprobación la hace trabajo con la lista de este sistema (Parámetros: `practicable`).
6. **Si un colono trabaja en dos puestos de la misma categoría el mismo día:** la habilidad suma los Δ de los dos (F4), cada uno con su atributo principal, en el orden estable de los puestos. Un atributo que es principal en uno y secundario en otro suma los dos Δ (F2).
7. **Orden dentro del paso diario:** para cada colono se aplican primero F4 y F5 y después F2. F4 usa los atributos efectivos del inicio del paso diario, antes del crecimiento de ese día, para que el resultado no dependa del orden. Los colonos se procesan en orden estable de ID; como cada uno solo escribe lo suyo, el orden no cambia el resultado.
8. **Si el colono tiene 67,3 años o más:** el factor de edad está en su suelo, `factor_aprendizaje_min` (0,05), y sigue aprendiendo muy despacio. Nunca es 0.
9. **Si un colono trabaja antes de los 16** (adolescentes, si ciclo de vida y trabajo lo permiten): el factor de edad pasa de 1 (1,04 a los 14 y 1,11 a los 10). No se acota: quién puede trabajar y desde qué edad lo decide `colonos/ciclo-de-vida`.
10. **Si el atributo principal efectivo es muy bajo (1):** el colono aprende al 1 % de la tasa, prácticamente nada. Es lo que dice el borrador: hay trabajos que un colono «directamente no puede hacer de forma eficiente». Evitarlo es tarea de la asignación de trabajo.
11. **Si el declive baja el atributo principal de un colono mayor:** aprende más despacio en los trabajos físicos. Es intencionado: el veterano sabe, pero ya no progresa como el joven.
12. **Si un padre ha muerto antes del nacimiento:** F3 usa sus valores congelados del estado Fallecido.
13. **Si solo se conoce un padre:** el padre que falta cuenta como innato = `media_poblacion` y ganancia 0. Es una propuesta provisional: `colonos/ciclo-de-vida` confirma si este caso puede darse [PREGUNTA 1].
14. **Si el ruido de F3 o de F8 da un valor fuera de 1–100:** se acota (clamp). Con las desviaciones propuestas pasa en torno al 0,1 % de los casos.
15. **Si un colono muere:** pasa a Fallecido y ya no cambia. Sus valores se conservan para la herencia (caso 12) y para lo que la interfaz quiera mostrar de él.
16. **El primer día de la partida:** F6 usa `factor_calendario`, así que una jornada completa da la práctica de un día entero; F5 usa los días que suma ese día (4,57 con inicio a las 6:00) (decisión del usuario, 2026-11-26).
17. **Si un colono trabaja más que la jornada de referencia (12 h):** aprende 1,5 días de práctica. No se acota: la jornada la decide `colonos/necesidades`.
18. **Si un mod cambia `dias_por_estacion`:** F6 y F5 usan `factor_calendario`, así que un año de calendario a tiempo completo sigue siendo un año de práctica y un año de desuso.
19. **Si un mod añade un atributo o una categoría y se carga una partida que no lo tenía** (decisión del usuario, 2026-11-26): cada colono vivo recibe el atributo nuevo con F8, usando la semilla y el ID del atributo para que sea determinista, con ganancia 0; una categoría nueva empieza en 0. Si el mod quita uno, sus valores se conservan en el guardado y se ignoran mientras falte.
20. **Estrategias degeneradas:** el jugador no actúa sobre este sistema, así que no puede explotarlo directamente. La forma legítima de influir es dar estabilidad a la producción, que es la fantasía. Si trabajo permitiera algo degenerado, como rotar puestos solo para que nadie decaiga, el problema es de trabajo.
21. **Partidas muy largas:** todos los valores están acotados (1–100 y 0–100). La precisión de las sumas diarias pequeñas, alrededor de 0,01 por día durante cientos de años, es del ADR (tipo numérico determinista).

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Contador de días naturales, `factor_calendario`, cambio de día y paso diario interno (fase 3 de la regla 12) | Aprobada; nos lista (reloj natural) |
| colonos/ciclo-de-vida | Fuerte | Edad de cada colono, que se lee en cualquier momento; nacimiento con sus dos padres; muerte | Sin especificación. Contrato provisional. Forma un ciclo con este sistema: ciclo de vida es dueño de la edad y del nacimiento, y atributos, de los valores |
| colonos/trabajo | Fuerte para crecer y aprender | Por colono y día: horas por puesto, con su categoría y sus atributos principal y secundario. Sin trabajo, los valores existen y se heredan, pero no crecen | Sin especificación. Contrato provisional [PREGUNTA 2]. Forma un ciclo: trabajo es dueño de las horas y de los puestos, y atributos, de los valores |
| partida/inicio-y-fin | Débil | Número y edades de los colonos iniciales | Sin especificación; hasta entonces, 12 colonos de 16 a 45 años (B) |
| colonos/necesidades | Débil | La jornada por defecto, con la que se calibra `jornada_referencia_h` | Sin especificación; hasta entonces, las 8 h de las franjas de trabajo de tiempo |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/trabajo | Fuerte | Valores efectivos, habilidad base por categoría, la lista de atributos con `practicable` y la lista de categorías | Sin especificación (el mapa sí lo lista) |
| colonos/ciclo-de-vida | Fuerte | Salud efectiva (riesgo de muerte); el cálculo de los innatos al nacer (F3) | Sin especificación (el mapa sí lo lista) |
| colonos/salud | Fuerte | Salud efectiva (enfermar y recuperarse) | Sin especificación; el mapa no lo lista (propuesta para la principal) |
| progresion/investigacion | Fuerte | Inteligencia (y la habilidad de Investigación cuando exista) | Sin especificación (el mapa sí lo lista) |
| produccion/herramientas | Débil | Destreza del fabricante (B: tools §Atributos del colono) | Sin especificación; el mapa no lo lista (propuesta para la principal) |
| colonos/animo | Débil | Carisma y Empatía, si las usa | Sin especificación |
| partida/guardado | Fuerte | Innatos, ganancias, habilidades, último día de práctica de cada categoría, horas del día en curso y las listas de atributos y categorías (caso 19) | Sin especificación |
| partida/opciones-y-mods | Débil | Las listas de atributos y categorías y los parámetros, que se pueden cambiar con mods (caso 19) | Sin especificación |
| Interfaz (panel del colono, lista) | Fuerte | Valores efectivos e innatos, habilidades | Sin especificación |

## Parámetros (van a data/)

**Validación al arrancar.** Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro (como en tiempo). Además:
- los IDs de atributos y de categorías son únicos;
- `edad_declive_fuerte_anios` ≥ `edad_inicio_declive_anios`;
- `edad_fin_aprendizaje_anios` ≥ `edad_aprendizaje_pleno_anios` + 10;
- `oficios_previos_min` ≤ `oficios_previos_max`;
- el `atributo_referencia` de cada categoría existe y es practicable;
- hay al menos un atributo practicable.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `atributos` | `id`, `grupo` (físico, mental o social), `practicable` (sí o no), `declina_con_edad` (sí o no) | Los diez de la regla 1. Practicables: todos menos la Salud. Declinan: Fuerza, Velocidad, Resistencia y Salud |
| `categorias_habilidad` | `id`, `atributo_referencia` | madera → Fuerza; piedra → Fuerza; agricultura → Conocimiento natural; construccion → Fuerza; logistica → Resistencia; recoleccion → Conocimiento natural |

**Valores**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `edad_inicio_declive_anios` | 46 | 35–60 | Veteranos sin declive: la vejez no se nota | Colonos de 40 años débiles | F1; ciclo de vida |
| `edad_declive_fuerte_anios` | 56 | `edad_inicio_declive_anios`–75 | Como arriba | Declive brusco temprano | F1 |
| `pendiente_leve_por_anio` | 0,01 | 0–0,03 | Madurez demasiado dura | Sin declive leve | F1 |
| `pendiente_fuerte_por_anio` | 0,03 | 0–0,08 | Ancianos inútiles en pocos años | La vejez no se nota | F1; salud (Salud que declina) |
| `factor_edad_min` | 0,3 | 0,1–1 | El declive nunca es claro | Ancianos con Salud mínima: mortalidad disparada | F1; ciclo de vida |
| `tasa_atributo_por_anio` | 2,4 | 0,5–6 | Todos llegan a 90 o más: los innatos dejan de importar | La práctica no se nota | F2; F3 (lo que se hereda) |
| `peso_atributo_secundario` | 0,5 | 0–1 | El secundario crece como el principal | El secundario no crece | F2 |
| `edad_aprendizaje_pleno_anios` | 16 | 10–25 | — | — | F2, F4, F7 |
| `edad_fin_aprendizaje_anios` | 70 | `edad_aprendizaje_pleno_anios` + 10 a 100 | La edad apenas frena: los tardíos alcanzan a los jóvenes | Solo aprenden los muy jóvenes | F2, F4, F7 |
| `factor_aprendizaje_min` | 0,05 | 0–0,5 | Los ancianos aprenden casi como adultos | Los ancianos no aprenden nada | F2, F4 |
| `media_poblacion` | 50 | 30–70 | Colonias de superdotados | Colonias débiles | F3; caso 13 |
| `heredabilidad` | 0,5 | 0–0,9 | Bucle lento y fuerte: las familias se alejan mucho de la media | Los hijos no se parecen a los padres (rompe el pilar 5) | F3 |
| `fraccion_practica_heredada` | 0,5 | 0–1 | El oficio de la colonia empuja mucho a los hijos | La práctica no se hereda (se pierde B: §Herencia) | F3; `tasa_atributo_por_anio` |
| `desviacion_herencia` | 14 | 0–25 | Hermanos muy distintos, muchos extremos acotados | La colonia se homogeneiza | F3; F8 (diversidad de equilibrio) |
| `tasa_habilidad_por_anio` | 21 | 5–50 | Todos llegan a maestros: la edad deja de importar | Nadie llega a maestro en una vida | F4, F7 |
| `factor_int_min` | 0,7 | 0,3–1 | La Inteligencia apenas importa | Los poco inteligentes no aprenden | F4 |
| `factor_int_rango` | 0,6 | 0–1 | La Inteligencia domina el aprendizaje | La Inteligencia no importa | F4 |
| `decaimiento_desuso_por_anio` | 1 | 0–10 | Perder un maestro un par de años lo arruina | El desuso no se nota | F5 |
| `suelo_desuso` | 5 | 0–30 | Un desuso eterno no se nota | — | F5 |
| `jornada_referencia_h` | 8 | 4–12 | Se aprende poco por hora | Se aprende mucho por hora | F6; necesidades (horario); tiempo (franjas) |
| `fraccion_jornada_vida_previa` | 0,5 | 0–1 | Colonos iniciales casi maestros | Adultos sin oficio | F7 |
| `oficios_previos_min` / `oficios_previos_max` | 1 / 2 | 0–3 | Oficios repartidos y poco profundos | Colonos sin oficio previo | F7 |
| `media_inicial` | 50 | 30–70 | Inicio demasiado fácil | Inicio demasiado duro | F8 |
| `desviacion_inicial` | 15 | 5–25 | Colonos extremos | Colonos casi iguales (rompe el pilar 5) | F8; `desviacion_herencia` |

**De otros:** `factor_calendario` y `dias_por_estacion` son de tiempo y aquí se enlazan. Qué atributos tiene cada puesto y a qué categoría pertenece es de `colonos/trabajo`.

**Para los modders:** todo es razonable de cambiar. Añadir atributos y categorías es el caso más natural, y lo cubre el caso 19.

## Requisitos visuales y sonoros
Sin señales propias en el mundo ni sonido (elección del usuario, 2026-11-26). No es un estado crítico, así que el principio transversal es aquí de preferencia, y el sistema se ve en el mundo por sus efectos:
- el ritmo de trabajo de un maestro frente al de un aprendiz (lo dibuja `colonos/trabajo` con la eficiencia);
- el andar más lento de un anciano (Velocidad efectiva, que leen trabajo y el desplazamiento);
- la edad visible de los colonos (`colonos/ciclo-de-vida`).

## Requisitos de interfaz
Todo es consulta: el jugador no tiene acciones en este sistema y no hay avisos (regla «Lo que el jugador no puede hacer»).

**Panel del colono** (al seleccionarlo; B: colonist-attributes §Visibilidad, colonist-mood §Panel de colono)
- Los diez atributos agrupados en físicos, mentales y sociales, con su valor efectivo en número entero y una barra. Nunca solo por color.
- Al pasar el puntero, un desglose: innato, ganancia por práctica y efecto de la edad (por ejemplo «−12 por la edad»). Explica la trayectoria del colono como el desglose del ánimo.
- Las habilidades base mayores que 0, de mayor a menor, con número y barra, y una marca de tendencia: ↑ si se ha practicado en la ventana reciente, ↓ si está en desuso y por encima de su suelo, sin marca si está en el suelo. Es estado, no predicción. La ventana la fija la interfaz.

**Vista de lista** (MVP; B: §Vista de lista): todos los colonos como filas, ordenables por cualquier atributo o habilidad y filtrables por categoría o por rango de valor. Las columnas de estado y rol son de otros sistemas.

**Panel de zona** (elección del usuario, 2026-11-26): muestra quién trabaja en la zona y su habilidad en la categoría de cada puesto, solo como consulta. No sirve para asignar: el jugador no asigna (pilar 2). Corrige el «para ayudar al jugador a decidir asignaciones» del borrador.

**Aplazado:** la vista de tarjetas (B: §Vista de tarjetas), al vertical slice (elección del usuario, 2026-11-26). La afinidad y la familia del panel del borrador son de ánimo (aplazada por D9) y de ciclo de vida.

**Datos que lee la vista:** valores efectivos, innatos, ganancias, factor de edad de cada atributo, habilidades por categoría y el **último día de práctica de cada categoría**. Este último es estado de este sistema que solo existe para la tendencia, y se guarda.

📌 Interfaz: el ux-designer debe especificar las pantallas en `docs/10-sistemas/interfaz/` antes de las historias. Hoy no hay ningún subsistema de interfaz dueño del panel del colono ni de la lista de colonos (propuesta para la principal).

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `partida/tiempo` | Regla 4: el aprendizaje y la edad son tasas lentas del reloj natural | Reglas 11 y 12 |
| `partida/tiempo` | Regla 12, fase 3: el paso diario interno, con los días naturales hasta las 24:00 | Regla 12; caso 7 |
| `partida/tiempo` | F2: `factor_calendario` (6,0875 con 15 días por estación) | F5, F6; casos 16 y 18 |
| `partida/tiempo` | Regla 3: el primer día parcial | F5; caso 16 |
| `partida/tiempo` | Regla 5: la edad como función del contador, que se lee en cualquier momento | F1; regla 12 |
| `partida/tiempo` | Franjas de trabajo (8 h) | `jornada_referencia_h` |

## Pendiente de arquitectura (→ ADR)
1. **Tipo numérico determinista** para valores reales con sumas diarias pequeñas, del orden de 0,01, durante cientos de años, y para `exp` en F7 (caso 21).
2. **Azar con semilla.** Hace falta un flujo propio del sistema para las normales de F3 y F8, con orden estable de tiradas (colonos por ID y atributos por su orden en `data/`), y una tirada derivada de la semilla y el ID del atributo para los atributos que añade un mod (caso 19).
3. **Almacenamiento** de cientos de colonos × 10 atributos × N categorías, y si el valor efectivo se calcula al leerlo o se guarda en caché (F1 depende de la edad, que se evalúa al leer). Va con el ADR del ECS.
4. **Validación cruzada de `data/`:** trabajo comprueba sus puestos contra la lista de atributos practicables de este sistema (caso 5). Hay que decidir en qué orden se validan los datos de varios sistemas.

## Preguntas abiertas
1. **[PREGUNTA]** Contrato con `colonos/ciclo-de-vida`: la edad que se lee en cualquier momento, el nacimiento con dos padres y si puede darse un solo padre (caso 13; propuesta: el que falta cuenta como `media_poblacion` con ganancia 0). Se confirma al especificar ciclo de vida.
2. **[PREGUNTA]** Contrato con `colonos/trabajo`: las horas por colono, puesto y día, los atributos principal y secundario de cada puesto y su categoría, y la validación de que son practicables (caso 5). Se confirma al especificar trabajo.
3. **[PREGUNTA]** Orden del paso diario de este sistema en la fase 3 de tiempo respecto a ciclo de vida (nacimientos y muertes) y a trabajo. Propuesta: después de que trabajo cierre las horas del día y antes de los nacimientos, para que un recién nacido herede las ganancias de sus padres con el día ya aplicado.
