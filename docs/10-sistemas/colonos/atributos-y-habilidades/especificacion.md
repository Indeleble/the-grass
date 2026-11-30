---
titulo: Atributos y habilidades
sistema: colonos/atributos-y-habilidades
estado: aprobado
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
8. **Categorías** (elección del usuario, 2026-11-26). Cada categoría de trabajo tiene una habilidad base, de 0 a 100. Las categorías viven en `data/` con un ID estable, y cada puesto declara la suya (`colonos/trabajo`). Los **dominios** de `produccion/zonas` agrupan procesos y **no son categorías**: un genérico conserva la categoría y los atributos de su proceso (decisión del usuario, 2026-11-27, modelo de trabajo).
   - En el MVP: Madera, Piedra, Agricultura, Construcción, Logística, Recolección y **Minería**. Recolección es nueva, para `produccion/recoleccion`. **Logística** (porteadores, atributo de referencia Resistencia) y **Agricultura** (`sembrar` y `cosechar`) ya existen: `logistica/transporte` (regla 2) y `agricultura/cultivos` las confirman sin categoría nueva (cambio admin, 2026-11-30); la habilidad de Logística crece con las horas de viaje en curso del porteador (`colonos/trabajo`, regla 15). **Minería** (aplicada el 2026-11-29, propuesta de `produccion/mineria`, aprobada) tiene como atributos principales **Fuerza y Resistencia**.
   - **Artesanía** existe desde `procesos-y-subproductos` (cambio admin, 2026-11-30): atributo principal Fuerza en `trocear_madera` y Resistencia en `compostar`; Resistencia es secundaria en `trocear_madera`, como en la tala. Su habilidad crece con las horas del proceso en curso (`colonos/trabajo`). La propuesta la citaba como «regla 3»; la lista de categorías es la regla 8.
   - Metales, Ganadería, Cocina, Medicina e Investigación se añaden con sus sistemas.
   - Exploración queda fuera (D22).
   - Las especializaciones están aplazadas (D9).
9. **Aprendizaje** (elección del usuario, 2026-11-26). Cada hora trabajada en un puesto hace crecer la habilidad base de su categoría. La velocidad depende de la edad, del atributo principal del puesto y de la Inteligencia, y es menor cerca de 100 (F4, a partir de B: §Curva de aprendizaje por edad). Joven y bien dotado aprende antes; mayor, más despacio. Empezar joven y quedarse en el oficio es el camino normal hacia la maestría: un colono medio que empieza a los 16 llega a 90 o más a los 46, y uno que empieza a los 30 se queda entre 77 y 81 a los 60 (F4, Calibración). Un colono muy dotado puede llegar empezando tarde (con principal e Inteligencia en 80, de 30 a 60 años, llega a 94). Ninguna regla lo prohíbe: sale de la curva (B: §Curva de aprendizaje; revisión del 2026-11-26, decisión del usuario).
10. **Desuso.** Cada día de juego sin práctica en una categoría resta `decaimiento_desuso_por_anio` / 365,25 por cada día natural que suma ese día a su habilidad (propuesta: 1 punto al año). Nunca baja de `suelo_desuso` (propuesta: 5), y si ya estaba por debajo de ese suelo, no baja (F5; B: §Decaimiento por desuso). Un colono que ha dejado de trabajar, como un anciano, pierde habilidad despacio.

**Práctica y tiempo**
11. **Qué es práctica.** Son las horas de mundo que el colono trabaja en un puesto, según `colonos/trabajo`.
    - Se convierten en días naturales de práctica con `jornada_referencia_h`, la jornada completa (propuesta: 8 h), y `factor_calendario` (tiempo, F2). Un día de juego con la jornada completa equivale a `factor_calendario` días naturales de práctica, y un año de calendario a tiempo completo, a un año de práctica.
    - Con una jornada más corta (D31), se aprende menos: es la tensión aceptada entre tiempo libre y oficio (elección del usuario, 2026-11-26). El ocio ligado al oficio podrá sumar práctica cuando exista `colonos/ocio`.
12. **Cadencia.** Las horas se acumulan durante el día, porque son del reloj del día. Las acumula `colonos/trabajo`, que al cerrar el día entrega, por colono, las horas sumadas por (categoría, atributo principal, atributo secundario); las horas del día en curso son estado de trabajo, no de este sistema. El crecimiento y el desuso se aplican una vez al día en el **paso diario interno** (tiempo, regla 12, fase 3), con la edad del contador al cierre del día (tiempo, regla 12, «Contador y fecha dentro del paso»). Su orden en esa fase respecto a ciclo de vida y trabajo es trabajo → atributos → ciclo de vida (pregunta 3, resuelta). Es una tasa lenta (tiempo, regla 4).
    - **Foto del día.** Todos los Δ del paso diario (F2 y F4) se calculan con los valores de antes de aplicar ninguno: innato + ganancia, habilidad y valores efectivos de ese momento, con la edad del cierre. Así el resultado no depende del orden de las entradas.
    - El valor efectivo se puede leer en cualquier momento: el declive se evalúa con la edad que tiene el colono al leerlo, **al leer** (decisión del usuario, 2026-11-26, tras la segunda revisión). La especificación no lo fija durante el día: hacerlo sería una regla de diseño que cambia el hash. Quien lo lee usa la edad con el contador que ve (tiempo, regla 5, y regla 12, «Contador y fecha dentro del paso»): en las fases 1 y 2, la del inicio del paso; en las fases 3 a 6, la del final del paso. Un Fallecido se evalúa con la edad que tenía al morir.
    - **Último día de práctica.** En el paso diario, cada categoría con horas mayores que 0 en la entrega de trabajo guarda como último día de práctica el día que se cierra (la fecha del anuncio; tiempo, regla 12). Solo lo lee la vista (Requisitos de interfaz); F5 no lo usa, así que no tiene orden con ella.
    - **Orden en la fase 3** (resuelto el 2026-11-29; Preguntas abiertas, 3): trabajo → atributos → ciclo de vida → necesidades. Los innatos del recién nacido se calculan al aplicarse `nacer`, y las horas del día de quien muere antes del cierre se descartan.

**Colonos iniciales**
13. **Generación** (elección del usuario, 2026-11-26). Cuántos son y qué edades tienen lo decide `partida/inicio-y-fin` (B: 12 colonos de 16 a 45 años). Este sistema les da:
    - un innato por atributo, sacado con la semilla de una distribución de `data/` (propuesta: media 50 y desviación 15, acotada a 1–100);
    - un **oficio previo**, solo si su edad es mayor que `edad_aprendizaje_pleno_anios`: con esa edad o menos no tiene ninguno (decisión del usuario, 2026-11-26, tras la tercera revisión; así «oficio previo» es siempre «habilidad mayor que 0 sin ningún día de práctica» y no hace falta guardar nada más; la validación exige además `fraccion_jornada_vida_previa` > 0 y `suelo_desuso` > 0). Si lo tiene, son entre `oficios_previos_min` y `oficios_previos_max` categorías (propuesta: 1 y 2), distintas y elegidas con la semilla entre las que llevan en `data/` la marca `oficio_previo` (decisión del usuario, 2026-11-26, tras la segunda revisión; así un mod decide si su categoría puede ser oficio previo). El reparto es **uniforme**: cuántos oficios, por igual entre el mínimo y el máximo; cuáles, por igual entre las categorías marcadas, sin repetir. Su habilidad es la que habría ganado con F4 trabajando `fraccion_jornada_vida_previa` de la jornada (propuesta: 0,5, porque fue una vida de desplazamientos) desde `edad_aprendizaje_pleno_anios` (propuesta: 16 años; también la edad desde la que cuenta la vida previa, decisión del usuario, 2026-11-26, tras la tercera revisión: la misma que calcula F7, sin parámetro nuevo) hasta su edad, repartida a partes iguales entre sus oficios. Un colono de 40 años ya sabe algo.
    - la **ganancia por práctica de esa vida previa** en el atributo de referencia de cada oficio, con la misma fracción y el mismo reparto (F7; revisión del 2026-11-26, decisión del usuario). Los demás atributos empiezan con la ganancia a 0.

**Lo que el jugador no puede hacer:** cambiar atributos o habilidades, elegir qué aprende un colono, mandarlo a formarse ni decidir la herencia. Este sistema no tiene órdenes del jugador ni da avisos: no hay estado crítico, y la regla de los avisos es dar el estado, nunca la predicción.

**Lo que sí influye, de forma indirecta:** la estabilidad de las zonas y los talleres, las prioridades y la jornada (de otros sistemas). Son las condiciones en que los colonos se quedan en su oficio y aprenden (pilar 2).

### Estados y transiciones
**Colono, respecto a este sistema**

| Estado | Qué cambia | Entrada | Salida |
|---|---|---|---|
| Sin trabajar | Ganancias y habilidades a 0. Solo el declive por edad, si llega a esa edad sin haber trabajado | Nacer en la colonia | Primera hora trabajada → Activo; muerte → Fallecido |
| Activo | Crecimiento en los días con práctica y desuso en los días sin práctica de cada categoría; declive por edad | Primera hora trabajada; los colonos iniciales empiezan aquí | Muerte → Fallecido |
| Fallecido | Nada: innatos, ganancias y habilidades se congelan en el momento de la muerte, y el valor efectivo se evalúa con la edad que tenía al morir | Muerte (`colonos/ciclo-de-vida`) | — |

Un colono Activo que deja de trabajar, por vejez, enfermedad o falta de puestos, sigue Activo: no aprende, y sus habilidades caen por desuso. Una hora trabajada no lo devuelve a Sin trabajar: no hay vuelta atrás.

Sin trabajar y Activo son etiquetas, no lógica distinta: las fórmulas dan lo mismo en los dos (sin horas, F2 y F4 dan 0, y F5 deja una habilidad de 0 en 0). No hace falta guardarlas.

**Habilidad base de una categoría**

| Estado | Condición | En el paso diario |
|---|---|---|
| Sin práctica | 0 y nunca practicada | Nada |
| Practicada hoy | Con horas en la categoría ese día | Crece (F4) |
| En desuso | Mayor que `suelo_desuso` y sin horas ese día | Baja (F5) hasta el suelo |
| En el suelo | Menor o igual que `suelo_desuso`, sin horas ese día y no está Sin práctica (incluye el 0 de una categoría practicada, posible con `factor_aprendizaje_min` = 0) | Nada |

Se pasa de un estado a otro cada día según haya o no horas en la categoría.

### Interacción con otros sistemas
Este sistema es el dueño de los innatos, las ganancias por práctica y las habilidades. Nadie los escribe directamente, y no recibe órdenes del jugador. Los demás leen los valores efectivos.

| Sistema | Entra a atributos | Sale de atributos | Dueño |
|---|---|---|---|
| partida/tiempo | — | Contador de días naturales, `factor_calendario`, cambio de día (fase 3) | Tiempo (el reloj); este sistema (sus tasas) |
| colonos/ciclo-de-vida | Edad de cada colono; nacimiento con sus dos padres; muerte | Valores efectivos (la Salud, para el riesgo de muerte) | Ciclo de vida (edad, nacimiento, muerte); este sistema (los valores) |
| colonos/trabajo | Al cerrar el día, por colono: horas sumadas por (categoría, atributo principal, atributo secundario). En cualquier momento, si lleva horas hoy en cada categoría (solo para la vista, requisito 10) | Valores efectivos y habilidad base por categoría (para la eficiencia y la asignación); Velocidad efectiva | Trabajo (puestos, horas, eficiencia, asignación, B: §Fórmulas de eficiencia); este sistema (los valores) |
| `colonos/transporte` (desplazamiento de colonos; decisión del usuario, 2026-11-26) | — | Velocidad efectiva (tiempo de viaje y andar visible) | `colonos/transporte` |
| colonos/salud | — | Salud efectiva | Salud (enfermar y recuperarse) |
| progresion/investigacion, produccion/herramientas, colonos/animo | — | Valores efectivos (Inteligencia, Destreza, Carisma…) | Cada uno (sus efectos) |
| partida/inicio-y-fin | Número y edades de los colonos iniciales | Innatos y oficio previo | Inicio (número y edades); este sistema (los valores) |
| partida/guardado | — | Innatos, ganancias, habilidades, último día de práctica de cada categoría, edad al morir de los Fallecidos (si no la guarda ciclo de vida) y las listas de atributos y categorías (caso 19); las horas del día en curso las guarda trabajo | Guardado |
| `interfaz/capas-de-informacion` (panel del colono, lista) | — | Los datos de «Requisitos de interfaz» | `interfaz/capas-de-informacion` |

Contratos provisionales: trabajo, ciclo de vida, salud, inicio y fin no tienen especificación todavía. Lo que este sistema les pide (las horas con su categoría y atributos, la edad, la edad congelada al morir, el nacimiento con dos padres y los requisitos de abajo) se marca como provisional y se confirma al especificarlos.

### Requisitos para otros sistemas
Provisionales (revisión del 2026-11-26, decisión del usuario). La fantasía de este sistema depende de ellos: sin ellos, ni la colonia se vuelve buena en lo que hace ni se nota en el mundo. Cada sistema los confirma o los discute al especificarse ([PREGUNTA 2] y [PREGUNTA 4]; el requisito 7, `colonos/transporte`; los 8 y 9, `colonos/ciclo-de-vida`).

**A `colonos/trabajo`, para que haya oficio y relevo**
1. **La asignación pondera la habilidad base** de la categoría, con peso suficiente para que un maestro con un atributo físico en declive conserve su puesto frente a un joven medio. Cifra de referencia (el ejemplo de F1; decisión del usuario, 2026-11-26, tras la segunda revisión): un colono de 60 años con habilidad 80 y Fuerza efectiva 54,6 conserva un puesto de Fuerza frente a uno de 20 años con habilidad 0 y Fuerza 50.
2. **Estabilidad** (decisión del usuario, 2026-11-26, tras la segunda revisión). Un colono cambia de puesto por su cuenta solo si la mejora supera un umbral **y** lleva un tiempo mínimo en el actual, los dos en `data/` de trabajo. Los cambios forzados (el puesto desaparece o se cierra, el colono no puede seguir en él) no esperan a ninguna de las dos condiciones. El límite de recalcular como mucho una vez al día vale solo para los cambios voluntarios: cubrir una plaza vacía es inmediato, es decir, no espera a ese recálculo diario, y la cubren **solo colonos sin puesto** (decisión del usuario, 2026-11-26, tras la tercera revisión): los que ya trabajan cambian por la vía voluntaria, así que no hay cambios en cadena; en qué paso se cubre lo fija trabajo dentro de la regla 12 de tiempo (los comandos se aplican en el paso siguiente).
3. **Sin rotación degenerada.** Que nadie rote de puesto solo para no perder habilidad por desuso (caso 21) es un criterio de aceptación de trabajo.
4. **Aprendices.** Cómo entran los jóvenes en un oficio en el que ya hay alguien mejor (por ejemplo, una política por zona o edificio, no una orden por colono) es la [PREGUNTA 4].
5. **Puesto y motivo.** Trabajo expone, por colono, su puesto actual y por qué se le asignó, para que el jugador entienda por qué la mejor carpintera trabaja en el campo. Dónde y cómo se muestran lo decide `interfaz/capas-de-informacion`, dueña del panel del colono (cierre de pendientes, 2026-11-26).

**Efectos visibles en el mundo** (el sistema no tiene señales propias; se ve por ellos)
6. **`colonos/trabajo`:** la diferencia de eficiencia entre aprendiz y maestro se ve en el ritmo de trabajo (cadencia de la animación o lo que sale del puesto) y se percibe a la distancia normal de cámara.
7. **Desplazamiento de colonos:** la Velocidad efectiva cambia la velocidad al andar de forma perceptible. Su dueño es `colonos/transporte` (decisión del usuario, 2026-11-26).
8. **`colonos/ciclo-de-vida`:** al menos tres etapas de edad (joven, adulto, anciano) se distinguen por la silueta o la postura, no solo por el color.

En los requisitos 6 y 7, «perceptible» no tiene cifra aquí: el umbral (la diferencia mínima de ritmo o de velocidad que se debe notar) lo fija en su `data/` el sistema dueño al especificarse, y se comprueba por captura con revisión del usuario a la distancia normal de cámara (cierre de pendientes, 2026-11-26).

**A `colonos/ciclo-de-vida`, para que la herencia se lea**
9. **Ver a los padres** (decisión del usuario, 2026-11-26, tras la segunda revisión). Para que el jugador lea «una hija hereda la destreza de su madre» (Fantasía), ciclo de vida da una forma de ver los padres de un colono, también los fallecidos. Es requisito de ciclo de vida, no de este sistema: el panel de atributos no enlaza a la familia.

**A `colonos/trabajo`, para el estado de práctica**
10. **Horas de hoy.** El panel muestra «Practicando» también por las horas del día en curso (Requisitos de interfaz), así que trabajo expone, por colono y categoría, si lleva horas hoy. Son estado de trabajo; este sistema solo las lee para la vista (decisión del usuario, 2026-11-26, tras la segunda revisión).

## Fórmulas
Todos los procesos son tasas lentas del reloj natural (tiempo, regla 4) y se aplican en el paso diario interno (regla 12), salvo F1, que se evalúa al leer. Los valores iniciales son propuestas; su lugar es `data/` (ver Parámetros).

### F1. Valor efectivo de un atributo

La fórmula `valor_efectivo` se define como:

`valor_efectivo = clamp((innato + ganancia) × factor_edad_atributo(edad), 1, 100)`

`factor_edad_atributo(edad)` vale 1 para los atributos que no declinan. Para Fuerza, Velocidad, Resistencia y Salud (regla 6):
- si edad < e1: 1;
- si e1 ≤ edad < e2: max(`factor_edad_min`, 1 − `pendiente_leve_por_anio` × (edad − e1));
- si edad ≥ e2: max(`factor_edad_min`, 1 − `pendiente_leve_por_anio` × (e2 − e1) − `pendiente_fuerte_por_anio` × (edad − e2)).

La edad es la del colono al leer; la de un Fallecido, la que tenía al morir.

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

**Rango de salida:** de 1 a 100. Como F2 nunca deja que innato + ganancia pase de 100, el clamp solo actúa por abajo (con innato 1 y factor 0,3 daría 0,3, que se sube a 1). El factor nunca baja de `factor_edad_min`, también en el tramo leve, y es continuo en e1 y en e2 con cualquier combinación de parámetros dentro de rango (sin el suelo en el tramo leve, con e1 = 35, e2 = 75 y pendiente 0,03 saldría −0,2 antes de e2).
**Ejemplo:** Fuerza con innato 55 y ganancia 15 a los 60 años: factor = 1 − 0,01 × 10 − 0,03 × 4 = 0,78, y el valor efectivo es 70 × 0,78 = 54,6, que el jugador ve como 54. A los 46 años sería 70; desde los 76 el factor está en su suelo de 0,3, y el valor es 21.

### F2. Crecimiento de un atributo

La fórmula `Δganancia` se define, por día y por cada entrada de horas en la que el atributo es principal o secundario, como:

`Δganancia = tasa_atributo_por_anio / 365,25 × dias_practica × factor_aprendizaje_edad(edad) × peso_rol × (100 − (innato + ganancia)) / 100`

con

`factor_aprendizaje_edad(edad) = max(factor_aprendizaje_min, (edad_fin_aprendizaje_anios − edad) / (edad_fin_aprendizaje_anios − edad_aprendizaje_pleno_anios))`

que es la curva del borrador, (70 − edad) / 54 (B: §Curva de aprendizaje por edad). Si un atributo es principal o secundario en varias entradas de horas el mismo día, se suman sus Δ, todos calculados con la foto del día (regla 12): innato + ganancia de antes de aplicar ninguno.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `tasa_atributo_por_anio` | real | 0,5–6 | puntos/año | data/ | Crecimiento en un año de práctica a tiempo completo, con todo el margen hasta 100 libre y factor de edad 1 (propuesta: 2,4) |
| dias_practica | real | 0 a 24 / `jornada_referencia_h` × factor_calendario | días naturales | calculado (F6) | Práctica del día en esa entrada de horas |
| peso_rol | real | 0–1 | — | 1 para el principal (constante de la regla) · data/ para el secundario (`peso_atributo_secundario`) | Principal 1; secundario (propuesta: 0,5) |
| `edad_aprendizaje_pleno_anios` | real | 10–25 | años | data/ | Edad con factor 1 (propuesta: 16) |
| `edad_fin_aprendizaje_anios` | real | `edad_aprendizaje_pleno_anios` + 10 a 100 | años | data/ | Edad en la que el factor llegaría a 0 (propuesta: 70) |
| `factor_aprendizaje_min` | real | 0–0,5 | — | data/ | Suelo del factor (propuesta: 0,05) |

**Rango de salida:** Δ ≥ 0, e innato + ganancia nunca pasa de 100 porque el crecimiento tiende a 0 al acercarse. El factor de edad vale 1,04 a los 14, 1 a los 16, 0,83 a los 25, 0,46 a los 45, 0,28 a los 55 y 0,05 desde los 67,3.
**Calibración:** un colono con innato 50 que trabaja a tiempo completo de los 16 a los 46 llega a unos **70** en su atributo principal (∫ del factor de edad = 21,67 años; 50 × e^(−2,4 × 0,2167) = 29,7 de margen) y a unos **61** en el secundario. Con innato 10, llega a 46,5: el que parte bajo crece más.
**Ejemplo de un día:** jornada completa (6,0875 días naturales), 25 años (factor 0,833), principal con innato + ganancia de 50: 2,4 / 365,25 × 6,0875 × 0,833 × 1 × 0,5 = **0,0167** puntos.

### F3. Innato heredado

La fórmula `innato_hijo` se define, por atributo, como:

`m = (innato_p1 + innato_p2) / 2 + fraccion_practica_heredada × (ganancia_p1 + ganancia_p2) / 2`

`innato_hijo = clamp(media_poblacion + heredabilidad × (m − media_poblacion) + ruido, 1, 100)`, con `ruido ~ Normal(0, desviacion_herencia)` sacado con la semilla.

Las ganancias de los padres son las del momento del nacimiento; si un padre ha muerto, las de su muerte (estado Fallecido). Se usan innatos y ganancias, nunca el valor efectivo: el declive de los padres no se hereda.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| innato_p1, innato_p2, ganancia_p1, ganancia_p2 | real | como en F1 | puntos | calculado | De los padres |
| `media_poblacion` | real | 30–70 | puntos | data/ | Media hacia la que se vuelve (propuesta: 50) |
| `heredabilidad` | real | 0–0,8 | — | data/ | Cuánto se parece el hijo a sus padres (propuesta: 0,7). Menor que 1 para frenar el bucle |
| `fraccion_practica_heredada` | real | 0–1 | — | data/ | Parte de lo practicado que pasa a los hijos (propuesta: 0,3) |
| `desviacion_herencia` | real | 0–25 | puntos | data/ | Variación entre hermanos (propuesta: 13) |

Validación cruzada: `heredabilidad` × `fraccion_practica_heredada` ≤ 0,25 (freno del bucle).

**Rango de salida:** de 1 a 100.
**Por qué 0,7 y 13** (revisión del 2026-11-26, decisión del usuario): la herencia tiene que verse en una familia, no solo en la estadística de la colonia (pilar 5: «una hija hereda la destreza de su madre»). Con h = 0,7, la correlación entre un padre y su hijo es h/2 = 0,35 (con 0,5 era 0,25, y el ruido la tapaba). Con padres que no se parecen entre sí, la diversidad de la población se estabiliza en D = √(σ² / (1 − h²/2)). Con σ = 13 y h = 0,7, D ≈ 15, la misma que la de los colonos iniciales (F8). Con σ = 10 bajaría a 11,5 y los colonos se irían pareciendo con las generaciones.
**Freno del bucle:** si cada generación practica el mismo oficio hasta tener hijos, gana G = (100 − innato) × c en su atributo, con c = 1 − e^(−`tasa_atributo_por_anio` × J / 100) y J la integral del factor de edad de F2 en ese tramo. La desviación del innato sobre la media tiende a
`d = 50 × h × f × c / (1 − h + h × f × c)` (con `media_poblacion` 50).
Con los valores propuestos y el tramo de los 16 a los 30 (J = 12,2, c ≈ 0,254, G ≈ 12,7 al principio), d ≈ 7,5: una colonia que vive del campo se estabiliza hacia **57,5** de innato en Conocimiento natural, y algo más de un tercio de esa subida llega en la primera generación. En el peor caso que permite la validación (h = 0,8, h × f = 0,25) la cota es 77,8, con c → 1; con tasa 6 y el tramo de 16 a 30, unos 70. Notable, pero no excepcional (regla 2).
**Ejemplo:** madre con innato 70 y ganancia 14, padre con innato 50 y ganancia 0: m = 60 + 0,3 × 7 = 62,1; innato del hijo = 50 + 0,7 × 12,1 + ruido = 58,47 + ruido (desviación 13).

### F4. Aprendizaje de la habilidad base

La fórmula `Δhabilidad` se define, por día y por categoría, sumando las entradas de horas de esa categoría, todas con la foto del día (regla 12), como (curva saturante, elección del usuario, 2026-11-26):

`Δhabilidad = tasa_habilidad_por_anio / 365,25 × dias_practica × factor_aprendizaje_edad(edad) × (principal_efectivo / 100) × factor_inteligencia × (100 − habilidad) / 100`

con

`factor_inteligencia = factor_int_min + factor_int_rango × inteligencia_efectiva / 100` (B: 0,7 + 0,6 × Inteligencia / 100).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `tasa_habilidad_por_anio` | real | 5–50 | puntos/año | data/ | Aprendizaje en un año a tiempo completo, con todo el margen libre, factor de edad 1, principal 100 y `factor_inteligencia` 1 (propuesta: 21, calibrada con los ejemplos del borrador) |
| dias_practica | real | 0 a 24 / `jornada_referencia_h` × factor_calendario | días naturales | calculado (F6) | Práctica del día en esa entrada de horas |
| factor_aprendizaje_edad | real | `factor_aprendizaje_min` en adelante | — | calculado (F2) | Curva de edad. Pasa de 1 por debajo de `edad_aprendizaje_pleno_anios` (con los valores propuestos, 1,04 a los 14 y 1,11 a los 10); el máximo depende de la edad mínima de trabajo, que fija ciclo de vida |
| principal_efectivo | real | 1–100 | puntos | calculado (F1) | Atributo principal de la entrada, en la foto del día |
| inteligencia_efectiva | real | 1–100 | puntos | calculado (F1) | — |
| `factor_int_min` | real | 0,3–1 | — | data/ | Propuesta: 0,7 (B) |
| `factor_int_rango` | real | 0–1 | — | data/ | Propuesta: 0,6 (B) |
| habilidad | real | 0–100 | puntos | calculado | Valor antes del día |

**Rango de salida:** factor de Inteligencia entre `factor_int_min` + `factor_int_rango` / 100 y `factor_int_min` + `factor_int_rango` (0,706 y 1,3 con los valores propuestos). Con jornada completa y 15 días por estación, Δ va de 0 a unos 0,47 puntos por día de juego (14 años, principal 100, Inteligencia 100, habilidad 0). La habilidad tiende a 100 sin llegar.
**Calibración** (a tiempo completo, desde habilidad 0; B: §Curva de aprendizaje por edad). La columna «fijos» evalúa F4 con el principal y la Inteligencia efectivos fijados en 50, sin aplicar F2: es la calibración de la fórmula. La columna «real» deja crecer el principal con F2 desde un innato de 50, con un principal que no declina (por ejemplo Conocimiento natural) y la Inteligencia en 50; es lo que daría la partida con jornada completa todos los días.
| Colono | Tramo | Borrador | Fijos | Real |
|---|---|---|---|---|
| A | de 16 a 46 | 90 o más | 89,7 | 93,8 |
| B | de 30 a 45 | ~45 | 61,2 | 64,8 |
| C | de 40 a 50 | ~18 | 38,5 | 40,1 |
| D | de 30 a 60 | — | 76,7 | 81,3 |

Con un principal físico, C pierde unos 0,2 por el declive desde los 46. Con la curva saturante, el que empieza tarde se pone al día más deprisa que en los ejemplos del borrador; es la elección del usuario. Un colono con principal e Inteligencia fijos en 80 que empieza a los 16 llega a 98,6 a los 46; si empieza a los 30, a 93,6 a los 60 (regla 9).
**Ejemplo de un día:** jornada completa, 25 años, principal 50, Inteligencia 50, habilidad 0: 21 / 365,25 × 6,0875 × 0,833 × 0,5 × 1 × 1 = **0,146** puntos; unos 8,3 en su primer año.

### F5. Desuso

La fórmula `habilidad'` se define, por día y por categoría sin ninguna hora ese día, como:

`habilidad' = max(min(suelo_desuso, habilidad), habilidad − decaimiento_desuso_por_anio / 365,25 × dias_naturales_del_dia)`

donde `dias_naturales_del_dia` es lo que suma ese día el contador de tiempo (`factor_calendario`; el primer día, su parte: tiempo, regla 3).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `decaimiento_desuso_por_anio` | real | 0–10 | puntos/año | data/ | Propuesta: 1 (B) |
| `suelo_desuso` | real | mayor que 0 hasta 30 | puntos | data/ | Propuesta: 5 (B). Mayor que 0 (regla 13) |
| dias_naturales_del_dia | real | 0–9,13125 | días naturales | tiempo (F2, regla 4) | Días naturales que suma el día |

**Rango de salida:** de `min(suelo_desuso, habilidad)` a la habilidad anterior; nunca sube.
**Ejemplo:** un maestro de 80 que pasa cinco años sin trabajar en su oficio baja a 75.

### F6. Días de práctica

La fórmula `dias_practica` se define, por entrada de horas y día, como:

`dias_practica = horas_trabajadas / jornada_referencia_h × factor_calendario`

Usa `factor_calendario` y no los días que suma el día: una hora de trabajo vale siempre lo mismo, también el primer día parcial (decisión del usuario, 2026-11-26; caso límite 16). El desuso (F5) sí usa los días que suma el día, porque mide el tiempo que pasa. **No se escala dos veces** (Cambio admin 2026-11-30, tiempo observable): `horas_trabajadas` son horas de reloj del puesto, sin la k de las horas efectivas de `colonos/trabajo` (F3); `factor_calendario` entra una sola vez, aquí. Ninguna regla de este sistema cambia.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| horas_trabajadas | real | 0–24 | h de mundo | calculado (`colonos/trabajo`) | Horas del día en esa entrada (categoría, principal, secundario) |
| `jornada_referencia_h` | real | 4–12 | h | data/ | Jornada completa (propuesta: 8, la de las franjas de trabajo de tiempo) |
| factor_calendario | racional | 1,01–9,13125 | días naturales / día de juego | tiempo (F2) | 6,0875 con 15 días por estación |

**Rango de salida:** de 0 a 24 / `jornada_referencia_h` × `factor_calendario`: 3 × `factor_calendario` con jornada de 8 h; con 9,13 de factor (10 días por estación), hasta 27,4; con jornada de 4 h y ese factor, hasta 54,8.
**Ejemplo:** 6 h → 0,75 × 6,0875 = 4,57 días naturales de práctica.

### F7. Oficio previo de los colonos iniciales

La fórmula `habilidad_inicial` se define, para cada uno de los `n_oficios` del colono (de `oficios_previos_min` a `oficios_previos_max`; 1 o 2 con los valores propuestos), como la integral cerrada de F4 desde `edad_aprendizaje_pleno_anios` hasta su edad:

`habilidad_inicial = 100 × (1 − exp(−k × I))`

`k = tasa_habilidad_por_anio × fraccion_jornada_vida_previa / n_oficios × (referencia_efectivo / 100) × factor_inteligencia / 100`

`I = ∫ factor_aprendizaje_edad(t) dt` entre `edad_aprendizaje_pleno_anios` y la edad. Con una edad menor o igual que `edad_aprendizaje_pleno_anios`, el colono no tiene oficio previo (`n_oficios` = 0, regla 13) y F7 no se evalúa; así I > 0 siempre que se evalúa.

`referencia_efectivo` es el **innato** del **atributo de referencia** que cada categoría declara en `data/` (por ejemplo, Madera → Fuerza): una categoría no tiene puesto, así que hace falta uno para el oficio previo. Se usa el innato, sin la ganancia de la vida previa ni el factor de edad, para no aplicar hacia atrás el declive de hoy ni crear una dependencia circular; es una aproximación algo conservadora. Por la misma razón, `factor_inteligencia` se calcula aquí con el innato de Inteligencia. Con `n_oficios` = 0 no se evalúa.

**Ganancia de la vida previa** (revisión del 2026-11-26, decisión del usuario). Es la forma cerrada de F2 con la misma vida. Para cada atributo que es de referencia de al menos uno de los oficios previos del colono:

`ganancia_inicial = (100 − innato) × (1 − exp(−tasa_atributo_por_anio × E × I / 100))`

`E = fraccion_jornada_vida_previa × (número de oficios previos con ese atributo de referencia) / n_oficios`

Solo crece el atributo de referencia, como principal; no hay secundario porque la categoría no tiene puesto. Los demás atributos empiezan con la ganancia a 0.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| `fraccion_jornada_vida_previa` | real | mayor que 0 hasta 1 | — | data/ | Parte de la jornada que trabajaron antes del valle (propuesta: 0,5) |
| `oficios_previos_min`, `oficios_previos_max` | int | 0–3 | categorías | data/ | Cuántos oficios previos (propuesta: 1 y 2) |
| `atributo_referencia` (por categoría) | ID | uno de los diez | — | data/ | Atributo con que se calcula el oficio previo |
| `oficio_previo` (por categoría) | sí o no | — | — | data/ | Si la categoría puede salir como oficio previo (regla 13) |
| I | real | mayor que 0 hasta 21,2 (edades mayores que 16 y hasta 45, con los valores propuestos) | años | calculado | Integral del factor de edad |

**Rango de salida:** mayor que 0 y menor que 100 (con 16 años o menos no se evalúa: sin oficio previo).
**Ejemplo:** 40 años, innato de Fuerza 60, Inteligencia 50, un oficio (Madera): I = 18,67; k × I = 21 × 0,5 × 0,6 × 1 × 18,67 / 100 = 1,176; habilidad = 100 × (1 − e^(−1,176)) = **69**. Con dos oficios, 44,5 en cada uno. Ganancia de Fuerza con un oficio: 40 × (1 − e^(−2,4 × 0,5 × 18,67 / 100)) = 40 × (1 − e^(−0,224)) = **8,0**, y la Fuerza empieza en 68. Con Madera y Piedra (las dos de Fuerza), E = 0,5 y la ganancia es la misma; con Madera y Agricultura, E = 0,25 para Fuerza y la ganancia es 4,2.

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
6. **Si un colono trabaja en dos puestos de la misma categoría el mismo día:** la habilidad suma los Δ de las dos entradas (F4), cada uno con su atributo principal. Un atributo que es principal en una entrada y secundario en otra suma los dos Δ (F2). Todos se calculan con la foto del día, así que el orden no cambia el resultado.
7. **Orden dentro del paso diario:** para cada colono se toma la foto del día (regla 12): innato + ganancia, habilidades y valores efectivos con la edad del contador al cierre del día. Con ella se calculan F4, F5 y F2, y después se aplican. Los colonos se procesan en orden estable de ID; como cada uno solo escribe lo suyo, el orden no cambia el resultado.
8. **Si el colono tiene 67,3 años o más:** el factor de edad está en su suelo, `factor_aprendizaje_min` (0,05), y sigue aprendiendo muy despacio. Con el valor propuesto, nunca es 0.
9. **Si un colono trabaja antes de los 16** (adolescentes, si ciclo de vida y trabajo lo permiten): el factor de edad pasa de 1 (1,04 a los 14 y 1,11 a los 10). No se acota: quién puede trabajar y desde qué edad lo decide `colonos/ciclo-de-vida`.
10. **Si el atributo principal efectivo es muy bajo (1):** el colono aprende al 1 % de la tasa, prácticamente nada. Es lo que dice el borrador: hay trabajos que un colono «directamente no puede hacer de forma eficiente». Evitarlo es tarea de la asignación de trabajo.
11. **Si el declive baja el atributo principal de un colono mayor:** aprende más despacio en los trabajos físicos. Es intencionado: el veterano sabe, pero ya no progresa como el joven.
12. **Si un padre ha muerto antes del nacimiento:** F3 usa sus valores congelados del estado Fallecido.
13. **Si solo se conoce un padre:** el padre que falta cuenta como innato = `media_poblacion` y ganancia 0. Es una propuesta provisional: `colonos/ciclo-de-vida` confirma si este caso puede darse [PREGUNTA 1].
14. **Si el ruido de F3 o de F8 da un valor fuera de 1–100:** se acota (clamp). Con las desviaciones propuestas pasa en torno al 0,1 % de los casos.
15. **Si un colono muere:** pasa a Fallecido y ya no cambia. Sus valores se conservan para la herencia (caso 12) y para lo que la interfaz quiera mostrar de él.
16. **El primer día de la partida:** F6 usa `factor_calendario`, así que una jornada completa da la práctica de un día entero; F5 usa los días que suma ese día (4,57 con inicio a las 6:00) (decisión del usuario, 2026-11-26).
17. **Si un colono trabaja más que la jornada de referencia (por ejemplo, 12 h frente a 8 h):** aprende 1,5 × `factor_calendario` días naturales de práctica (9,13). No se acota: la jornada la decide `colonos/necesidades`, que desde el 2026-11-28 permite que cada edificio configure la suya (su regla 5b); la práctica sigue contando horas trabajadas contra `jornada_referencia_h`, de modo que una jornada de 6 h da 6/8 de la práctica de una de 8 h.
18. **Si un mod cambia `dias_por_estacion`:** F6 y F5 usan `factor_calendario`, así que un año de calendario a tiempo completo sigue siendo un año de práctica y un año de desuso.
19. **Si un mod añade un atributo o una categoría y se carga una partida que no lo tenía** (decisión del usuario, 2026-11-26): cada colono vivo recibe el atributo nuevo con F8, usando la semilla, el ID del colono y el ID del atributo para que sea determinista, con ganancia 0; una categoría nueva empieza en 0. Un Fallecido no lo recibe: si hace falta para F3, cuenta como en el caso 13 (innato `media_poblacion`, ganancia 0). Si el mod quita uno, sus valores se conservan en el guardado y se ignoran mientras falte.
20. **El maestro conserva el puesto y mejora más** (decisión del usuario, 2026-11-26, tras la segunda revisión). Como la asignación pondera la habilidad (requisito 1) y solo se aprende trabajando, el mejor de un oficio se queda en él y sigue mejorando, y los demás no tienen dónde practicar. Es un bucle **intencionado**: es la fantasía del maestro. Su freno no es de este sistema: lo ponen la estabilidad y los aprendices de trabajo (requisitos 2 y 4, [PREGUNTA 4]) y la vejez (regla 6).
21. **Estrategias degeneradas:** el jugador no actúa sobre este sistema, así que no puede explotarlo directamente. La forma legítima de influir es dar estabilidad a la producción, que es la fantasía. Si trabajo permitiera algo degenerado, como rotar puestos solo para que nadie decaiga, el problema es de trabajo, y queda como su criterio de aceptación («Requisitos para otros sistemas», 3).
22. **Partidas muy largas:** todos los valores están acotados (1–100 y 0–100). La precisión de las sumas diarias pequeñas, alrededor de 0,01 por día durante cientos de años, es del ADR (tipo numérico determinista).

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Contador de días naturales, `factor_calendario`, cambio de día y paso diario interno (fase 3 de la regla 12) | Aprobada; nos lista (reloj natural) |
| colonos/ciclo-de-vida | Fuerte | Edad de cada colono, que se lee en cualquier momento, y la que tenía al morir; nacimiento con sus dos padres; muerte | Sin especificación. Contrato provisional [PREGUNTA 1]. Forma un ciclo con este sistema: ciclo de vida es dueño de la edad y del nacimiento, y atributos, de los valores |
| colonos/trabajo | Fuerte para crecer y aprender | Al cerrar el día, por colono: horas sumadas por (categoría, atributo principal, atributo secundario). Sin trabajo, los valores existen y se heredan, pero no crecen | Sin especificación. Contrato provisional [PREGUNTA 2]. Forma un ciclo: trabajo es dueño de las horas y de los puestos, y atributos, de los valores |
| partida/inicio-y-fin | Débil | Número y edades de los colonos iniciales | Sin especificación; hasta entonces, 12 colonos de 16 a 45 años (B) |
| colonos/necesidades | Débil | La jornada por defecto, con la que se calibra `jornada_referencia_h` | Confirmada por el borrador de `colonos/necesidades` (2026-11-27): la jornada por defecto, suma de las franjas `trabajo` del horario por defecto, es 8 h = `jornada_referencia_h`; desde el 2026-11-28 cada edificio puede configurar la suya y la práctica cuenta las horas realmente trabajadas (sin cambio de fórmula) |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/trabajo | Fuerte | Valores efectivos, habilidad base por categoría, la lista de atributos con `practicable` y la lista de categorías. Recibe los requisitos 1 a 6 y 10 de «Requisitos para otros sistemas» | Sin especificación (el mapa sí lo lista) |
| `colonos/transporte` | Fuerte | Velocidad efectiva: tiempo de viaje (es simulación, no solo presentación) y andar visible (requisito 7) | Sin especificación. Es la dueña del desplazamiento de colonos (decisión del usuario, 2026-11-26); `logistica/caminos` define el efecto del terreno y los caminos, y el algoritmo de rutas va a arquitectura |
| colonos/ciclo-de-vida | Fuerte | Salud efectiva (riesgo de muerte); el cálculo de los innatos al nacer (F3). Recibe los requisitos 8 (etapas de edad visibles) y 9 (ver a los padres) | Sin especificación (el mapa sí lo lista) |
| colonos/salud | Fuerte | Salud efectiva (enfermar y recuperarse) | Sin especificación; el mapa no lo lista (propuesta para la principal) |
| progresion/investigacion | Fuerte | Inteligencia (y la habilidad de Investigación cuando exista) | Sin especificación (el mapa sí lo lista) |
| produccion/herramientas | Débil | Destreza del fabricante (B: tools §Atributos del colono) | Sin especificación; el mapa no lo lista (propuesta para la principal) |
| colonos/animo | Débil | Carisma y Empatía, si las usa | Sin especificación |
| partida/guardado | Fuerte | Innatos, ganancias, habilidades, último día de práctica de cada categoría, edad al morir de los Fallecidos (si la guarda ciclo de vida, de ellos) y las listas de atributos y categorías (caso 19). Las horas del día en curso las guarda trabajo | Sin especificación |
| partida/opciones-y-mods | Débil | Las listas de atributos y categorías y los parámetros, que se pueden cambiar con mods (caso 19) | Sin especificación |
| `interfaz/capas-de-informacion` (panel del colono, lista; decisión del usuario, 2026-11-26) | Fuerte | Valores efectivos e innatos, habilidades | Sin especificación |

## Parámetros (van a data/)

**Validación al arrancar.** Un valor fuera de rango se rechaza, no se recorta, con un mensaje que nombra el parámetro (como en tiempo). Además:
- los IDs de atributos y de categorías son únicos;
- `edad_declive_fuerte_anios` ≥ `edad_inicio_declive_anios`;
- `edad_fin_aprendizaje_anios` ≥ `edad_aprendizaje_pleno_anios` + 10;
- `oficios_previos_min` ≤ `oficios_previos_max` ≤ número de categorías con `oficio_previo` = sí;
- `heredabilidad` × `fraccion_practica_heredada` ≤ 0,25 (freno del bucle, F3);
- el `atributo_referencia` de cada categoría existe y es practicable;
- `fraccion_jornada_vida_previa` > 0 y `suelo_desuso` > 0, para que un oficio previo tenga siempre habilidad mayor que 0 (decisión del usuario, 2026-11-26, tras la tercera revisión);
- hay al menos un atributo practicable.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `atributos` | `id`, `grupo` (físico, mental o social), `practicable` (sí o no), `declina_con_edad` (sí o no) | Los diez de la regla 1. Practicables: todos menos la Salud. Declinan: Fuerza, Velocidad, Resistencia y Salud |
| `categorias_habilidad` | `id`, `atributo_referencia`, `oficio_previo` (sí o no: si puede ser oficio previo de un colono inicial; regla 13) | madera → Fuerza; piedra → Fuerza; agricultura → Conocimiento natural; construccion → Fuerza; logistica → Resistencia; recoleccion → Conocimiento natural. Las seis con `oficio_previo` = sí, como hasta ahora (propuesta) |

**Valores**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `edad_inicio_declive_anios` | 46 | 35–60 | Veteranos sin declive: la vejez no se nota | Colonos de 40 años débiles | F1; ciclo de vida |
| `edad_declive_fuerte_anios` | 56 | `edad_inicio_declive_anios`–75 | Como arriba | Declive brusco temprano | F1 |
| `pendiente_leve_por_anio` | 0,01 | 0–0,03 | Madurez demasiado dura | Sin declive leve | F1 |
| `pendiente_fuerte_por_anio` | 0,03 | 0–0,08 | Ancianos inútiles en pocos años | La vejez no se nota | F1; salud (Salud que declina) |
| `factor_edad_min` | 0,3 | 0,1–1 | El declive nunca es claro (con 1, no hay declive y las dos pendientes no hacen nada) | Ancianos con Salud mínima: mortalidad disparada | F1; ciclo de vida |
| `tasa_atributo_por_anio` | 2,4 | 0,5–6 | Todos llegan a 90 o más: los innatos dejan de importar | La práctica no se nota | F2; F3 (lo que se hereda) |
| `peso_atributo_secundario` | 0,5 | 0–1 | El secundario crece como el principal | El secundario no crece | F2 |
| `edad_aprendizaje_pleno_anios` | 16 | 10–25 | — | — | F2, F4, F7 |
| `edad_fin_aprendizaje_anios` | 70 | `edad_aprendizaje_pleno_anios` + 10 a 100 | La edad apenas frena: los tardíos alcanzan a los jóvenes | Solo aprenden los muy jóvenes | F2, F4, F7 |
| `factor_aprendizaje_min` | 0,05 | 0–0,5 | Los ancianos aprenden casi como adultos | Los ancianos no aprenden nada | F2, F4 |
| `media_poblacion` | 50 | 30–70 | Colonias de superdotados | Colonias débiles | F3; caso 13 |
| `heredabilidad` | 0,7 | 0–0,8 | Bucle lento y fuerte: las familias se alejan mucho de la media | Los hijos no se parecen a los padres (rompe el pilar 5) | F3; validación con `fraccion_practica_heredada`; `desviacion_herencia` (diversidad de equilibrio) |
| `fraccion_practica_heredada` | 0,3 | 0–1 | El oficio de la colonia empuja mucho a los hijos | La práctica no se hereda (se pierde B: §Herencia) | F3; `heredabilidad` (producto ≤ 0,25); `tasa_atributo_por_anio` |
| `desviacion_herencia` | 13 | 0–25 | Hermanos muy distintos, muchos extremos acotados | La colonia se homogeneiza | F3; F8 (diversidad de equilibrio); `heredabilidad` |
| `tasa_habilidad_por_anio` | 21 | 5–50 | Todos llegan a maestros: la edad deja de importar | Nadie llega a maestro en una vida | F4, F7 |
| `factor_int_min` | 0,7 | 0,3–1 | La Inteligencia apenas importa | Los poco inteligentes no aprenden | F4 |
| `factor_int_rango` | 0,6 | 0–1 | La Inteligencia domina el aprendizaje | La Inteligencia no importa | F4 |
| `decaimiento_desuso_por_anio` | 1 | 0–10 | Perder un maestro un par de años lo arruina | El desuso no se nota | F5 |
| `suelo_desuso` | 5 | mayor que 0 hasta 30 | Un desuso eterno no se nota | — (0 no se admite: el oficio previo quedaría con habilidad 0) | F5; regla 13 |
| `jornada_referencia_h` | 8 | 4–12 | Se aprende poco por hora | Se aprende mucho por hora | F6; necesidades (horario); tiempo (franjas) |
| `fraccion_jornada_vida_previa` | 0,5 | mayor que 0 hasta 1 | Colonos iniciales casi maestros y con atributos ya crecidos | Adultos con oficios casi sin práctica (0 no se admite) | F7 (habilidad y ganancia de la vida previa) |
| `oficios_previos_min` / `oficios_previos_max` | 1 / 2 | 0–3 | Oficios repartidos y poco profundos | Colonos sin oficio previo | F7 |
| `media_inicial` | 50 | 30–70 | Inicio demasiado fácil | Inicio demasiado duro | F8 |
| `desviacion_inicial` | 15 | 5–25 | Colonos extremos | Colonos casi iguales (rompe el pilar 5) | F8; `desviacion_herencia` |

**De otros:** `factor_calendario` y `dias_por_estacion` son de tiempo y aquí se enlazan. Qué atributos tiene cada puesto y a qué categoría pertenece es de `colonos/trabajo`.

**Para los modders:** todo es razonable de cambiar. Añadir atributos y categorías es el caso más natural, y lo cubre el caso 19.

## Requisitos visuales y sonoros
Sin señales propias en el mundo ni sonido (elección del usuario, 2026-11-26). No es un estado crítico, así que el principio transversal es aquí de preferencia, y el sistema se ve en el mundo por sus efectos. Son requisitos para sus dueños («Requisitos para otros sistemas», 6 a 8):
- el ritmo de trabajo de un maestro frente al de un aprendiz (lo dibuja `colonos/trabajo` con la eficiencia);
- el andar más lento de un anciano (Velocidad efectiva, que lee `colonos/transporte`);
- la edad visible de los colonos (`colonos/ciclo-de-vida`).

Así se lee también la muerte de un maestro: el árbol del difunto (ciclo de vida) y, después, un ritmo más lento en su puesto.

## Requisitos de interfaz
Todo es consulta: el jugador no tiene acciones en este sistema y no hay avisos (regla «Lo que el jugador no puede hacer»).

**Panel del colono** (al seleccionarlo; B: colonist-attributes §Visibilidad, colonist-mood §Panel de colono)
- Los diez atributos agrupados en físicos, mentales y sociales, con su valor efectivo en número entero (la parte entera) y una barra. Nunca solo por color.
- Al pasar el puntero o con el foco del teclado, un desglose en **partes enteras** que siempre suma el valor que se muestra (decisión del usuario, 2026-11-26, tras la segunda revisión), con i el innato y g la ganancia:
  - innato: ⌊i⌋;
  - práctica: ⌊i + g⌋ − ⌊i⌋;
  - edad: lo que falta hasta el valor mostrado, ⌊valor efectivo⌋ − ⌊i + g⌋ (0 o negativo). Por ejemplo, Fuerza 55 + 15 a los 60 años (54,6, se ve 54): «55 innato, +15 práctica, −16 por la edad».
  
  Si el clamp de F1 sube el valor a 1 (es el único lado en que actúa), la edad sale por la misma diferencia y el desglose dice «mínimo» (por ejemplo, Salud con innato 3 a los 90 años: 0,9 sube a 1, «3 innato, 0 práctica, −2 por la edad, mínimo»). Explica la trayectoria del colono como el desglose del ánimo.

  El número, la barra y el desglose de un atributo salen de una sola lectura del valor efectivo, porque se evalúa al leer (regla 12). Efecto aceptado de las partes enteras (consecuencia de la decisión del usuario del 2026-11-26): cerca de un entero, el término de la edad o el de la práctica puede mostrar ±1 por un efecto real mucho menor, o 0 por uno de casi 1 (con innato + ganancia 70,0 y factor 0,9999, «−1 por la edad»).
- Las habilidades base que se han practicado alguna vez o que son de oficio previo (regla 13), de mayor a menor, con número y barra, y su estado en texto (revisión del 2026-11-26 y decisiones del usuario tras la segunda revisión). Es estado, no predicción, y no necesita ventana ni depende del color ni de un glifo:
  - **«Practicando»** si tiene horas hoy en la categoría (dato de trabajo, requisito 10) o las tuvo el último día cerrado; vale también cuando las tuvo el último día cerrado aunque hoy aún no tenga ninguna (lectura confirmada por el usuario, 2026-11-26);
  - si no, **«Sin practicar desde hace N días»**, con N el número de días de juego cerrados sin horas desde el último día con práctica. A partir de un año de calendario sin practicar (4 × `dias_por_estacion` días de juego), **«Sin practicar desde ‹estación› del año A»**, con la estación y el año A del último día con práctica.
  - **Oficio previo de los colonos iniciales** (regla 13). Tienen habilidad mayor que 0 sin ningún día de práctica en la partida: ese es el criterio, y no hace falta guardar una lista de oficios previos (decisión del usuario, 2026-11-26, tras la tercera revisión; un colono de 16 años o menos no tiene ninguno). Hasta su primera práctica en esa categoría, el estado es **«Oficio previo»**; si sigue sin practicar cuando ya se ha cerrado algún día de la partida, **«Oficio previo · sin practicar desde hace N días»**, con N contado desde el inicio de la partida y, a partir de un año, «Oficio previo · sin practicar desde ‹estación› del año A», con la estación y el año del inicio de la partida (lectura confirmada por el usuario, 2026-11-26). Con la primera práctica pasa a «Practicando», como cualquier otra. El panel no dice que se practicó algo que no ha pasado en la partida.
- Estados vacíos: un colono que nunca ha trabajado y no tiene oficio previo muestra «Aún no ha trabajado» en lugar de habilidades. Un colono inicial con oficio previo muestra sus habilidades de oficio previo, aunque no haya trabajado en la partida. El panel reconoce el oficio previo por «habilidad mayor que 0 sin ningún día de práctica» (pregunta 8, resuelta).
- **Fallecido** (pregunta 9, resuelta; decisión del usuario, 2026-11-26): el panel no muestra estado de práctica, y todo queda congelado en el momento de la muerte. Las habilidades se muestran con su valor y su barra.
- Nunca solo por color, tampoco en habilidades ni en la lista. Los nombres visibles de atributos y categorías salen de claves de traducción, no del ID de `data/` (también los que añade un mod). Los textos de estado también, con sus formas de plural («hace 1 día», «hace 3 días»).

**Vista de lista** (MVP; B: §Vista de lista): todos los colonos como filas, ordenables por cualquier atributo o habilidad (también con el teclado) y filtrables por categoría o por rango de valor. Las columnas de estado y rol son de otros sistemas. Sirve para responder preguntas de la colonia («¿quién sabe de piedra?», «¿hay relevo?»), no para asignar. La vista agregada por oficio queda **aplazada a Alpha** (el MVP lo cubre con esta lista y sus filtros). Los **fallecidos sí se consultan en la lista** (filtro de estado), con sus habilidades congeladas (Cambio admin 2026-11-30, `panel-del-colono.md`; pregunta 6 cerrada). Atributos publica los textos de habilidad y estado como cadenas traducibles y declara en `data/` la **cadencia** (`diaria` o `paso`) de cada dato que lee el panel, sin valores propuestos aquí (propuesta 11).

**Panel de zona** (elección del usuario, 2026-11-26): muestra quién trabaja en la zona y su habilidad en la categoría de cada puesto, solo como consulta. No sirve para asignar: el jugador no asigna (pilar 2). Corrige el «para ayudar al jugador a decidir asignaciones» del borrador. Este sistema solo da el dato (la habilidad por categoría). El panel de zona es de `produccion/zonas`; `interfaz/capas-de-informacion` solo lo presenta (pregunta 7, resuelta por el usuario el 2026-11-27).

**Aplazado:** la vista de tarjetas (B: §Vista de tarjetas), al vertical slice (elección del usuario, 2026-11-26). La afinidad y la familia del panel del borrador son de ánimo (aplazada por D9) y de ciclo de vida.

**Datos que lee la vista:** valores efectivos, innatos, ganancias, factor de edad de cada atributo, habilidades por categoría, el **último día de práctica de cada categoría** (vacío en el oficio previo hasta su primera práctica), si hay horas hoy en cada categoría (de trabajo) y la fecha de inicio de la partida (de tiempo). El último día de práctica es estado de este sistema que existe solo para el estado de práctica en texto, y se guarda; el desuso no lo usa (F5 diaria es su única forma; decisión del usuario, 2026-11-26, tras la segunda revisión).

📌 Interfaz: el ux-designer debe especificar estas pantallas en `interfaz/capas-de-informacion`, dueña del panel y de la lista de colonos (decisión del usuario, 2026-11-26), antes de las historias.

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
1. **Tipo numérico determinista** para valores reales con sumas diarias pequeñas durante cientos de años (caso 22), para `exp` en F7 y para las funciones que piden las normales de F3, F8 y el caso 19 (logaritmo, raíz, coseno o una tabla inversa). F7 solo se usa al empezar la partida, así que su `exp` se puede tabular o implementar de forma propia. Cifra para el ADR: el Δ más pequeño de F2 con los valores propuestos es del orden de 1e-5 por día (factor de edad 0,05, secundario, poco margen), así que el tipo debe resolver 1e-7 o menos con valores cercanos a 100; un `float` de 32 bits (unos 7,6e-6 a 70) no basta.
2. **Azar con semilla.** Las normales de F3 y F8 y las del caso 19. Propuesta de la revisión del 2026-11-26: cada tirada se deriva de una clave (semilla, ID del colono, ID del atributo, propósito) en vez de un flujo secuencial, para que no dependa del orden de los nacimientos dentro de la fase 3 ni se desplace si un mod añade un atributo. Lo mismo para el sorteo de los oficios previos de la regla 13 (cuántos, un entero entre el mínimo y el máximo; y cuáles, una muestra sin repetir): por clave (semilla, ID del colono, propósito), sobre las categorías marcadas en un orden fijo de ID, no en el orden de carga de los datos (tercera revisión).
3. **Almacenamiento** de cientos de colonos × 10 atributos × N categorías, y cómo se implementa que el valor efectivo se evalúe al leer (F1 depende de la edad en ese momento; regla 12). Una caché solo vale si da exactamente lo mismo que evaluar al leer: fijar el valor durante el día sería diseño y cambiaría el hash, y queda descartado (decisión del usuario, 2026-11-26, tras la segunda revisión). Va con el ADR del ECS. Datos para el ADR (tercera revisión): el paso diario es O(colonos × (entradas + categorías)), despreciable; evaluar F1 al leer en cada paso, unos millones de evaluaciones por día con cientos de colonos, también. Lo que crece sin límite son los Fallecidos (atributos y habilidades de cada uno), que quedan fuera del paso diario. Cómo se guarda el último día de práctica (índice de día de juego desde el inicio o fecha) también es de este ADR.
4. ~~Desuso en forma cerrada~~. Retirado (decisión del usuario, 2026-11-26, tras la segunda revisión): F5 aplicada cada día es la única forma del desuso, y el último día de práctica sirve solo para la vista.
5. **Validación cruzada de `data/`:** trabajo comprueba sus puestos contra la lista de atributos practicables de este sistema (caso 5). Hay que decidir en qué orden se validan los datos de varios sistemas.

## Preguntas abiertas
Las preguntas 1 a 3 están **aplazadas de forma explícita** por el usuario (revisión del 2026-11-26): dependen de especificaciones que no existen y no impiden aprobar esta. Cuando se especifiquen ciclo de vida y trabajo, se confirman o se cambian, y esta especificación se revalida por `/propagate-design-change`. Las 4, 6 y 7 son de otras especificaciones y no cambian reglas ni fórmulas de esta. La 8 y la 9 son de la tercera revisión y las resolvió el usuario el 2026-11-26 (aplicadas en la sesión aplicar-rev3).

Segunda revisión (2026-11-26, sesión atributos-rev2): el usuario eligió la opción recomendada en las once decisiones, con los desempates del creative-director (aplicadas en la sesión aplicar-rev2; registro en `revisiones.md`): desglose en partes enteras; «Oficio previo» en el panel; N en días de juego y, desde un año, «desde ‹estación› del año A»; «Practicando» con las horas de hoy; valor efectivo al leer; sin desuso en forma cerrada; estabilidad con umbral y tiempo mínimo salvo los cambios forzados; cifras del requisito 1; marca `oficio_previo` en `data/` con reparto uniforme; ver a los padres como requisito de ciclo de vida; y el bucle del maestro, intencionado (caso 20).

1. **[PREGUNTA] (aplazada a `colonos/ciclo-de-vida`)** Contrato con ciclo de vida: la edad que se lee en cualquier momento, la edad congelada al morir, el nacimiento con dos padres y si puede darse un solo padre (caso 13; propuesta: el que falta cuenta como `media_poblacion` con ganancia 0).
2. **[PREGUNTA] (aplazada a `colonos/trabajo`)** Contrato con trabajo: las horas por colono y día sumadas por (categoría, principal, secundario), los atributos de cada puesto y su categoría, la validación de que son practicables (caso 5), los requisitos 1 a 3, 5 y 6 de «Requisitos para otros sistemas» (el 1 y el 2 ya con cifras y condiciones; decisiones del usuario, 2026-11-26, tras la segunda revisión) y el 10 (horas de hoy por categoría, para la vista).
3. **Resuelta (aprobación de ciclo de vida y trabajo, 2026-11-29)** Orden del paso diario en la fase 3: **trabajo → atributos → ciclo de vida → necesidades** (después de que trabajo cierre las horas del día y antes de nacimientos y muertes: un recién nacido hereda las ganancias de sus padres con el día ya aplicado y quien muere ese día conserva lo que aprendió). Subcasos, según las especificaciones de ciclo de vida y trabajo:
   - los innatos del recién nacido se calculan con F3 **al aplicarse el comando `nacer`** de ciclo de vida (este sistema da la fórmula; ciclo de vida lo invoca);
   - las horas del día de un colono que muere antes del cierre **se descartan**;
   - trabajo pone a cero las horas del día al entregarlas (su regla 21), antes de este paso.
4. **[PREGUNTA] (para `colonos/trabajo`; decisión del usuario de dejarla abierta, 2026-11-26)** Aprendices: cómo entran los jóvenes en un oficio en el que ya hay alguien mejor. Propuesta: una política por zona o edificio (por ejemplo, una fracción de plazas para jóvenes, o puntuar el potencial con el factor de edad de F2), nunca una orden por colono (corolario del pilar 2).
5. **Resuelta (usuario, 2026-11-26).** El dueño del desplazamiento de colonos, que lee la Velocidad efectiva para el tiempo de viaje y el andar visible (requisito 7), es un subsistema nuevo: `colonos/transporte`.
6. **Resuelta (Cambio admin 2026-11-30, `panel-del-colono.md`, decisiones del usuario 5 y 10): vista por oficio aplazada a Alpha; los fallecidos sí se consultan en la lista, con habilidades congeladas.** Planteamiento original (para `interfaz/capas-de-informacion`, dueña del panel y de la lista de colonos por decisión del usuario, 2026-11-26): ¿Una vista agregada por oficio (colonos por tramo de nivel y edad del mejor de cada categoría) para leer el relevo sin mirar colono por colono? ¿Se pueden consultar los fallecidos en la lista, con su oficio y su habilidad, para unir la muerte de un maestro con lo que pierde la colonia?
7. **Resuelta (usuario, 2026-11-27, opción recomendada): dueño del panel de zona** (Requisitos de interfaz; CA-36): el panel de zona es de `produccion/zonas`; `interfaz/capas-de-informacion` solo lo presenta. No cambia reglas ni fórmulas de esta especificación; CA-36 pasa a depender de `produccion/zonas`. Ya no es pregunta abierta. Planteamiento original (cierre de pendientes, 2026-11-26): `interfaz/capas-de-informacion`, como el panel y la lista de colonos, o `produccion/zonas`, dueño de las zonas.

8. **Resuelta (usuario, 2026-11-26).** Opción (a): con 16 años o menos (`edad_aprendizaje_pleno_anios`) un colono inicial no tiene oficio previo; se valida `fraccion_jornada_vida_previa` > 0 y `suelo_desuso` > 0, de modo que «oficio previo» es «habilidad mayor que 0 sin ningún día de práctica» y no se guarda nada más. Ajusta la regla 13, F7, los Parámetros, CA-27 y CA-67.
9. **Resuelta (usuario, 2026-11-26).** Opción (a): un Fallecido no muestra estado de práctica, con todo congelado en el momento de la muerte.

Subcaso de la PREGUNTA 2 (requisito 2), resuelto por el usuario el 2026-11-26: una plaza vacía solo la cubren colonos sin puesto, que se anota como requisito para `colonos/trabajo` (decisión 3 de la tercera revisión). La regla 13 cuenta la vida previa desde `edad_aprendizaje_pleno_anios` (decisión 4, aplicada).

Lecturas confirmadas por el usuario (2026-11-26, cierre de pendientes): el oficio previo cuenta su «desde ‹estación› del año A» desde el inicio de la partida; «Practicando» vale también cuando hubo horas el último día cerrado aunque hoy aún no haya ninguna (Requisitos de interfaz).
