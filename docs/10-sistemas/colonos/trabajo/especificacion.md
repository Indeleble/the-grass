---
titulo: Trabajo
sistema: colonos/trabajo
estado: borrador
fecha: 2026-11-28
relacionados:
  - docs/10-sistemas/colonos/ocio/especificacion.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/zone-system.md
  - docs/00-vision/borradores/colonist-attributes.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - ./pruebas.md
---

# Trabajo

## Resumen
Trabajo une a los colonos con los **puestos**. Los puestos salen del modelo de zonas decidido el 2026-11-27 (`produccion/zonas`, propuesta de modelo de trabajo): el **edificio de trabajadores** de una **zona urbana** da su **aforo**; los **edificios de proceso** descuentan del aforo sus **puestos de proceso**; el resto son **genéricos del dominio** de la zona urbana, que trabajan en las **zonas de explotación** asignadas a ella (leñadores en una zona de madera, mineros en una de minería, constructores en una de construcción). Al principio, el **campamento** da genéricos que hacen de todo. A eso se suman los puestos de los tramos de obra (`construccion/obras`). Trabajo es dueño de tres cosas: **quién ocupa cada puesto** (asignación **automática** al puesto que mejor encaja, con estabilidad, y **asignación manual opcional** con cupos y colonos fijados), **cuánto rinde** cada colono en él (una sola fórmula de eficiencia: habilidad, atributos y los modificadores que publican otros sistemas) y **cuántas horas trabaja** (las que pasa en su puesto dentro de las franjas de trabajo de la **jornada de su puesto**, que hereda de su edificio y es la de la colonia por defecto, y que son las que cuentan como práctica). El jugador no necesita asignar a nadie: crea condiciones (zonas, edificios, prioridades, obras) y ve el resultado en el mundo; si quiere, fija cupos o colonos a mano. La eficiencia y la jornada determinan cuánto produce la colonia y, por tanto, cuánto tiempo libre gana (D31).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `produccion/zonas (aprobada: plazas y procesos operativos), construccion/obras (aprobada: puestos de obra), colonos/atributos-y-habilidades (aprobada: valores y práctica), colonos/necesidades (aprobada: horario, disponibilidad y rendimiento), partida/tiempo (aprobada: fases y comandos); contratos provisionales con colonos/ciclo-de-vida, colonos/transporte, produccion/recoleccion y produccion/procesos-y-subproductos; débiles: colonos/animo, produccion/herramientas, construccion/edificios` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 5. Una comunidad de generaciones; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: valor o propuesta de esta especificación, para calibrar con el soak. **Provisional**: contrato con un sistema sin especificación. `[PREGUNTA]`: sin decidir; se repite en «Preguntas abiertas», con opciones y la recomendada. «(decisión del usuario, fecha)»: ya decidido y aquí no se reabre. «(modelo de trabajo, preguntas n)»: decidido por el usuario el 2026-11-27 en la propuesta `produccion/zonas/propuesta-modelo-de-trabajo.md`, cuya sección «Decisiones del usuario (2026-11-27)» manda sobre el resto de esa propuesta.

**Revisión del 2026-11-27 (modelo de trabajo).** Las **once decisiones previas** de este borrador (encaje entre obra y zona, aprendices, orden del cierre del día, referencia de la eficiencia, reparto entre procesos, prioridad estricta, sin aviso de paro, sin desalojo, cambio por prioridad, estabilidad 15 días y 0,25, sitio declarado por el proceso) **se conservan donde no chocan** con el modelo. Cambian: la **regla 3** (plazas → aforo y puestos de proceso o genéricos), la **4** y **F5** (el reparto entre procesos pasa a ser dentro de cada zona de explotación), la **7** (fijados), las **10 y 11** (orden manual → automático; los fijados no cambian solos), la **12** (fijaciones), la **13** (aprendices: los puestos manuales no cuentan), la **14** (ocio), la **15** (sitio), la **17** (motivos), la **21** (orden), la **23** (la asignación manual opcional **invierte** la antigua prohibición de asignar) y la **24** (el aviso de edificio sin explotación). La decisión 7 de ese borrador (ningún aviso de paro) **sigue** para los colonos libres; el aviso nuevo es solo el de un edificio sin zona de explotación o agotada. Se añaden las reglas 25 a 34 (aforo, genéricos, zonas de explotación, campamento, constructores y acarreo, asignación manual). Los huecos que el modelo no cerraba eran las preguntas 12 a 17, cerradas después por el usuario (abajo).

**Segunda ronda (usuario, 2026-11-28).** Cierra las preguntas 12 a 17 (`produccion/zonas/propuesta-modelo-de-trabajo.md`, «Segunda ronda»): **Q1** los genéricos solo hacen la tarea genérica de su dominio, en las zonas de explotación asignadas; no se reparten entre edificios ni llenan los edificios de proceso, que solo tienen sus puestos específicos (cierra la 12); **Q4** un aviso de un tipo con dos motivos, informativo, sin pausa, agrupado por día (cierra la 16); **Q5** en ocio el colono queda a cargo del sistema `colonos/ocio` (en el MVP pasea hasta que tiene que cubrir una necesidad o cumplir su trabajo) y trabajo solo publica que está en ocio y cuándo debe volver (cierra la 13); **Q6** un genérico en ocio **no** cambia de puesto (cierra la 14); **Q7** hay aprendices entre los genéricos (cierra la 15); **Q8** el mínimo de 1 genérico se respeta también con lo manual (cierra la 17). Cambian las reglas 11, 13, 14, 24 a 27 y 31, F5a, F7, los casos 26, 27 y 37 y las preguntas abiertas.

**Ronda sobre ocio (usuario, 2026-11-28; `colonos/ocio`).** (1) **Genéricos:** se confirma que F5a usa `G(u)` de la **zona urbana**, sin reparto por edificio (Q1, opción (a); reglas 26 y 27). (2) **Jornada configurable por edificio (O12):** los edificios (de trabajadores y de proceso) pueden configurar su jornada laboral; el **puesto hereda la jornada de su edificio**, la colonia tiene una **jornada por defecto** y los límites están en `data/` (regla 35); cambian las reglas 11, 15, 20, 23 y la F3, el caso 24 y los criterios que suponían una jornada única (480 pasos, 8 h). (3) **Ocio laboral (O4, O2, O3):** el genérico en ocio **pasea con la caseta de su puesto como punto de vuelta** y no cambia de puesto; un colono libre (sin puesto) también pasea, como ocio general (regla 14). La jornada de la zona urbana de los genéricos queda como `[PREGUNTA 18]`. La otra sesión, en modo admin, aplica a la vez la jornada por edificio en `colonos/necesidades` y `partida/tiempo` y el reparto sin edificio en `produccion/zonas`: este documento se refiere a ellas y no las toca.

## Origen en la descripción
- §6 Necesidades y trabajo: «trabaja en los puestos que generan las zonas. Se asigna automáticamente al puesto que mejor encaja con sus atributos […]. El jugador no microgestiona colonos individuales».
- §3 Día a día: «Los colonos se asignan a los puestos y ejecutan el trabajo […]. El jugador no mueve recursos a mano».
- §4 Edificios: «El tamaño condiciona la capacidad de trabajo» (la capacidad, en `produccion/zonas`; lo que rinde, aquí).
- D31: ganar tiempo libre es una forma de progreso; una buena gestión reduce las horas necesarias. Este sistema es donde la gestión se convierte en horas.
- §9: sin microgestión de colonos individuales. Pilar 2 (corolario: entre una opción por colono y una política por zona, edificio o prioridad, la política) y pilar 5 (el oficio pasa de generación en generación).
- Mapa de sistemas: fila 11, ciclos 5 (ánimo ↔ trabajo) y 11 (atributos ↔ trabajo); orden de diseño 16.
- Borradores: `zone-system.md` (Capacidad de trabajadores, Distribución interna, Capacidad y eficiencia, asignación), `colonist-attributes.md` (Puestos y atributos, Fórmulas de eficiencia, Rotación). La unificación de las fórmulas de eficiencia es la «C13» de la trazabilidad.

**Lo que no se toma del borrador.**
- «Mandar a un colono a una zona» como vía normal de jugar (`colonist-mood.md`, «Intervención directa»): choca con §9 y el pilar 2. **Cambia el 2026-11-27 (modelo de trabajo):** la asignación manual **entra como opción**, nunca obligatoria (reglas 31 a 33). El pilar 2 y el anti-pilar pasan a «sin microgestión **obligatoria**»; el texto de la descripción §6 y §9 no se toca (propuesta 4.8 de la propuesta de modelo de trabajo, solo si el usuario lo pide).
- «Coordinador de zona», «profesor», puestos especializados y la fórmula de «especialización» (`colonist-attributes.md`): las especializaciones están aplazadas (D9). El MVP lleva solo la fórmula de «puesto sin especialización».
- «Forzar a un colono a tareas contrarias a sus atributos» y la aversión al trabajo: es ánimo y está aplazado (D9, D30).
- Sliders de reparto entre procesos de una zona (`zone-system.md`): decisión del usuario del 2026-11-27 en zonas (pregunta 5).

## Visión general
Hay colonos y hay puestos. Cada paso, trabajo mira cuáles de los dos están sin pareja y los junta, siempre de la misma manera: el puesto que más importa primero (prioridad), y dentro de cada nivel de prioridad, la pareja colono-puesto de mayor encaje. Un colono que ya tiene puesto lo conserva: solo lo cambia por su cuenta si la mejora es grande y lleva un tiempo en él; si el puesto desaparece, queda libre y se coloca de inmediato.

Durante las franjas de trabajo de su jornada (la de su edificio; `colonos/necesidades` y regla 35), el colono va a su puesto y trabaja. Cada hora en el puesto hace dos cosas: **produce** (su eficiencia multiplica las horas que recibe el proceso o la obra) y **enseña** (cuenta como práctica para atributos y habilidad). Son cosas independientes: un novato con eficiencia baja produce poco pero aprende igual.

Trabajo no decide qué se produce ni qué se construye (eso es de procesos, recolección y obras), ni cómo es el colono (atributos), ni cuándo trabaja (necesidades), ni cómo llega al sitio (transporte). Es la capa que decide **quién hace qué** y **cuánto vale su hora**. Lo manual (cupos y colonos fijados, reglas 31 a 33) tiene prioridad sobre lo automático, pero el jugador nunca tiene que usarlo para que la colonia trabaje.

**Puesto.** Una plaza concreta de trabajo con: un identificador estable, su origen (un proceso de un edificio de proceso, un genérico de una zona urbana en una zona de explotación, un genérico de construcción o de acarreo, o un tramo de obra), su **categoría de habilidad**, su **atributo principal** y su **atributo secundario** (opcional), su **sitio**, su **nivel de prioridad** (baja, normal o alta) y su orden. El **aforo** de una zona urbana (`produccion/zonas`) **no** es un conjunto de puestos concretos: es el límite de cuántos puestos puede tener la zona (regla 25). «Puesto de obra» de `construccion/obras` y los puestos de zona son lo mismo desde aquí: puestos (decisión del usuario, 2026-11-27, zonas D12).

## Fantasía del jugador
El jugador no gestiona personas: gestiona **lugares y prioridades**. Sus momentos:

- **El primer día de trabajo (P; modelo de trabajo).** Doce colonos duermen al raso, en el campamento, que tiene aforo para todos y genéricos que hacen de todo. El jugador delimita una zona de tala junto al soto, una de recolección sobre la nopalera y encarga una pequeña obra. A la mañana siguiente, a las 07:30, ve a los colonos ir hacia el soto, la nopalera y la obra y ponerse a trabajar. No ha elegido a nadie: los más aptos se han ido solos a lo que mejor encaja. Si quiere más gente trabajando donde le importa, crea condiciones: una caseta de madera junto al soto, más zonas de explotación, una obra con prioridad alta.
- **La primera caseta.** Termina una caseta de 4 × 6 en una zona urbana de madera: el campamento pierde seis plazas y la zona de tala pasa sola a la caseta. Ve a seis leñadores comer a mediodía en ella. Sin ninguna orden.
- **Si quiere controlar.** Abre la zona de madera, pone el cupo de la serrería a 1 o fija a la carpintera más hábil en ella. Nada de eso es necesario: la colonia funciona igual sin tocarlo.
- **La carpintera (pilar 5).** Una joven entra a los 16 en el taller de madera. Al principio rinde la mitad que el viejo maestro; a los 40 es la mejor del valle y nadie la mueve del puesto. El jugador no lo planificó: lo permitió dejando el taller abierto años.
- **El relevo.** Muere el viejo cantero. Su puesto queda vacío un día y lo cubre el colono libre que mejor encaja, que rinde menos. La cantera produce menos durante años, hasta que alguien aprende (P2). Se nota en el ritmo de trabajo y en la pila, no en un aviso.
- **La obra urgente.** Una crecida amenaza el camino. El jugador sube la prioridad de esa obra a «alta»: al día siguiente, algunos colonos de la huerta se han ido a ella. No ha dado ninguna orden a ningún colono: ha cambiado una condición.
- **El valle que ahorra horas (D31).** A medida que la colonia mejora (maestros, mejores edificios, herramientas), cada hora rinde más y la jornada se puede acortar. Esa decisión es de ánimo y ocio, no de este sistema, pero parte de aquí.

Lo que nunca debe sentir: **tener que** arrastrar colonos a puestos, mirar un panel por colono para que funcione, o ver a un colono excelente desperdiciado sin entender por qué. Cada colono dice su puesto y **por qué** está en él (regla 17).

## Diseño detallado
### Reglas

**A. Puestos**
1. **Qué es un puesto.** Un puesto tiene: ID estable; **origen** (un proceso de un edificio de proceso; un genérico de una zona urbana en una zona de explotación; un genérico de construcción o de acarreo; o un tramo de obra); **categoría** de habilidad de `colonos/atributos-y-habilidades` (regla 8); **atributo principal** y, si lo hay, **secundario** (practicables, distintos entre sí: atributos, caso 5); **sitio** (las celdas donde hay que estar); **nivel de prioridad** (regla 5); y un **orden** dentro de su origen. Un puesto lo ocupa **como mucho un colono**, y un colono ocupa **como mucho un puesto**.
2. **Puestos de obra** (contrato con `construccion/obras`, regla 4; **confirmado sin cambios**). Obras publica en cada paso un puesto por cada plaza de cada tramo ejecutable, con su categoría y atributos (su tabla `tipos_de_tramo`, que sigue siendo suya), su sitio, el nivel de prioridad de su encargo y su orden. Trabajo asigna colonos y devuelve a obras, por colono asignado, las **horas en el sitio** del paso y su **eficiencia** (F2). Obras no elige colonos. Los tramos de traslado y vaciado no tienen puestos (obras, regla 5).
3. **Puestos de zona** (contrato con `produccion/zonas`; **cambia el 2026-11-27, modelo de trabajo**). Una zona urbana da un **aforo** `aforo(u)` (zonas, FM1: el edificio de trabajadores funcional), que **no son puestos concretos**. Trabajo crea dos clases de puestos dentro de ese aforo: **puestos de proceso** (los que declara cada edificio o subzona de proceso de la zona en `data/`, zonas FM2: categoría y atributos de su proceso, sitio en su edificio) y **puestos genéricos** (regla 26: los que quedan del aforo en una zona con dominio, que trabajan en las zonas de explotación asignadas). Los puestos de proceso **se descuentan del aforo** y nunca suman más que él (regla 25). Un proceso que no está operativo (zonas, regla 7) no tiene puestos.
4. **Reparto entre procesos** (F5; decisión del usuario, 2026-11-27, pregunta 5; **ajustado por el modelo de trabajo**). Cada **edificio de proceso** ofrece sus puestos tal cual (F7: el aforo y el cupo los recortan); no hay reparto dentro de él. El reparto por niveles y rondas de la decisión previa se aplica **dentro de cada zona de explotación** *x*: los puestos genéricos que *x* recibe (regla 27) se reparten entre los **procesos operativos de *x*** (los de su tipo: talar, recoger frutos, picar roca…). Trabajo toma de cada proceso su **nivel de prioridad** (baja, normal, alta: lo define y aplica `produccion/procesos-y-subproductos`, zonas regla 7) y su **demanda** (cuántos colonos puede usar a la vez ahora; la declara el proceso; sin declarar, no hay tope). Se reparte por niveles, de alta a baja; dentro de un nivel, **por rondas** de un puesto a cada proceso, por orden de ID de proceso, hasta agotar puestos o demanda. El reparto sigue la prioridad y la demanda, no un deslizador. Los puestos genéricos que ningún proceso de *x* pide quedan sin destino y su ocupante pasa a **ocio** (regla 14), no es un fallo.
5. **Prioridad.** Los puestos de obra heredan la prioridad de su encargo (obras, regla 9); los puestos de proceso de un edificio, la del proceso en esa zona (zonas, regla 7); los genéricos, el **nivel de su zona de explotación** (zonas, regla 14 nueva: baja, normal, alta; normal por defecto) y, dentro de ella, el del proceso (regla 4). Los genéricos de construcción (regla 29) heredan el nivel del encargo de la obra que cubren. Tres niveles: baja, normal, alta. **El orden entre niveles es estricto** (decisión del usuario, 2026-11-27, pregunta 6): ningún puesto normal se cubre mientras haya un puesto alto vacante que algún colono libre pueda ocupar (regla 9, idoneidad mínima). La prioridad es una condición por obra o por proceso y zona, nunca por colono (pilar 2).
6. **Un puesto retirado** deja de existir cuando su origen lo retira: el edificio se desmantela y termina (zonas, regla 8; obras, regla 10: sigue funcionando hasta que termina), el tramo termina o se cancela, el tramo queda Bajo agua o en pausa por un encargo Bloqueado (obras, reglas 7 y 8), el proceso deja de estar operativo, o el reparto (reglas 4, 25, 26 y 27) ya no le da ese puesto: baja el **aforo** (edificio de trabajadores demolido o Anegado, o el aforo del campamento, regla 30), baja la **capacidad** de la zona de explotación, se borra o se desasigna la zona de explotación, cambia el dominio de la zona urbana (zonas, [PREGUNTA 16] de la propuesta, recomendada) o hay menos demanda. Si pierde varios, desaparecen **primero los de mayor número de orden** dentro de su proceso, de su zona de explotación o de su tramo.

**B. Quién ocupa qué: asignación automática**
7. **Quién es asignable.** Un colono es asignable si está vivo y `colonos/ciclo-de-vida` dice que **puede trabajar** (edad mínima, y más adelante enfermedad: `colonos/salud`). **Provisional**: es el contrato con ciclo de vida (`[PREGUNTA]` de ese sistema; atributos, caso 9: «quién puede trabajar y desde qué edad lo decide ciclo de vida»). **También vale para los colonos fijados a mano** (regla 31): fijar a un niño o a un difunto se rechaza; un fijado que deja de ser asignable pierde el puesto y conserva la fijación (regla 12). Un colono deja de ser asignable por morir, enfermar o por cualquier otra razón que ciclo de vida o salud publiquen; entonces pierde su puesto **sin esperas** (cambio forzado, regla 12).
8. **Idoneidad.** El encaje de un colono con un puesto es su **idoneidad** (F1): una media ponderada de su habilidad base en la categoría del puesto, de su atributo principal y de su atributo secundario, dividida entre una calidad de referencia, de modo que 1 es el colono medio (habilidad 50, atributos 50). La asignación **pondera la habilidad con peso suficiente** para que un maestro con un atributo físico en declive conserve su puesto frente a un joven medio (requisito 1 de atributos, con su cifra: 60 años, habilidad 80 y Fuerza 54,6 frente a 20 años, habilidad 0 y Fuerza 50; F1, ejemplo).
9. **Idoneidad mínima.** Un colono no se asigna a un puesto en el que su idoneidad es menor que `idoneidad_minima` (atributos, caso 10: hay trabajos que un colono «directamente no puede hacer de forma eficiente»; obras, caso 19: no se asigna una plaza a quien no aporta). Un colono sin ningún puesto vacante que le sirva queda sin puesto.
10. **Cubrir vacantes** (inmediato). En cada paso, en la fase 2 (regla 21), trabajo cubre los puestos vacantes con los colonos asignables **sin puesto**, y **solo con ellos** (requisito 2 de atributos: así no hay cambios en cadena). Algoritmo (F4; determinista): se procesan los niveles de prioridad de alta a baja; dentro de un nivel se forman todas las parejas (colono libre, puesto vacante) con idoneidad ≥ `idoneidad_minima`, se ordenan por idoneidad de mayor a menor (empate: menor ID de colono; después, menor ID de puesto) y se confirma la primera, se retira a ese colono y ese puesto, y se repite. Los puestos de obra solo son candidatos **en el orden de obras**: en cada momento solo el primer puesto vacante de la cola de obras de ese nivel (obras, regla 2: «llenando las plazas del primer tramo, después las del siguiente»). Puestos de zona: todos los vacantes de un mismo proceso son intercambiables, así que se evalúan por clase. Entre un puesto de obra y uno de zona del mismo nivel decide el encaje (decisión del usuario, 2026-11-27, pregunta 1). **Con lo manual** (modelo de trabajo): este algoritmo corre **después** de aplicar los colonos fijados y los cupos (regla 34) y solo sobre lo que queda; un colono **excluido** de un destino (regla 32) no es candidato a él. Los puestos genéricos de una zona urbana se evalúan como los demás, por la idoneidad en el proceso que les toca (regla 4); los de construcción y acarreo, como puestos de obra o de acarreo (regla 29), y los del campamento, como los de la zona que cubren (regla 30).
11. **Cambio voluntario** (como mucho una vez al día; requisito 2 de atributos). En el **primer paso de cada día de juego** (00:00, con los colonos durmiendo) trabajo reevalúa a quienes ya tienen puesto. Un colono *c* en el puesto *A* pasa a un puesto *vacante B* si lleva al menos `dias_minimos_en_puesto` días de juego en *A* y se cumple una de dos:
    - *B* tiene **mayor nivel de prioridad** que *A* (la condición cambió: política, no preferencia); o
    - mismo nivel, y la idoneidad en *B* supera la de *A* en más de `umbral_mejora_frac` (F3).

    Las parejas candidatas se ordenan por la mejora (primero el salto de nivel, después la razón de idoneidad, de mayor a menor; empate por ID de colono y de puesto) y se confirman en ese orden, una por colono y una por puesto vacante. **Los puestos que se liberan por estos cambios no se ofrecen hasta el paso siguiente**: sin cadenas. No se desaloja a nadie (decisión del usuario, 2026-11-27, pregunta 8): solo se cambia a puestos vacantes. **La jornada del destino no entra en el encaje ni en el cambio** (O12, P): ni la idoneidad ni el nivel de prioridad dependen de las horas del edificio, y cambiar de puesto a uno de otra jornada no se favorece ni se frena (la jornada del colono cambia desde el primer paso del día siguiente: regla 35). Los valores `dias_minimos_en_puesto` y `umbral_mejora_frac` son los propuestos (decisión del usuario, 2026-11-27, pregunta 10), a calibrar con el soak. El cambio por mayor prioridad de quienes ya trabajan es la segunda condición de arriba (decisión del usuario, 2026-11-27, pregunta 9). Lo que ocupa el hueco que deja el colono lo cubre la regla 10 en ese paso o el siguiente. El cálculo nunca lee el desuso: nadie rota para no perder habilidad (requisito 3 de atributos; CA-31). **Los colonos fijados a mano no hacen cambios voluntarios** (regla 31) y los puestos que ocupan solo se liberan por las vías de la regla 12. **Un genérico en ocio tampoco cambia de puesto** (decisión del usuario, 2026-11-28, Q6): conserva su puesto genérico y no entra en este algoritmo; si el puesto desaparece, es un cambio forzado (regla 12).
12. **Cambio forzado.** Si el puesto de un colono desaparece (regla 6) o el colono deja de ser asignable (regla 7), **pierde el puesto en ese mismo paso** y, si sigue siendo asignable, queda libre y la regla 10 lo coloca en el mismo paso si hay puesto. No espera ni a `dias_minimos_en_puesto` ni a la reevaluación diaria (requisito 2 de atributos). Cuenta como forzado también el colono cuyo tramo queda Bajo agua: obras lo libera y trabajo lo reasigna en el paso siguiente (obras, regla 7). **Con fijaciones** (modelo de trabajo): si el **destino** de un colono fijado desaparece (se demuele el edificio, se borra la zona de explotación, se desasigna de su zona urbana), la fijación **se borra** y el colono vuelve a la asignación automática en ese paso; si el colono deja de ser asignable un tiempo (enfermo), la fijación **se conserva** y vale otra vez cuando pueda trabajar. **Si el aforo o la capacidad bajan** por debajo de lo ocupado, pierden el puesto primero los automáticos de mayor número de orden (regla 6); los fijados que ya no caben quedan «**fijados, sin plaza**»: conservan la fijación, quedan libres para la asignación automática en otro sitio y vuelven solos cuando hay plaza, empezando por el último fijado (decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 5).
13. **Aprendices** (decisión del usuario, 2026-11-27, pregunta 2; resuelve la pregunta 4 de atributos en su forma recomendada; **ajustado por el modelo de trabajo, pregunta 6**). De los puestos **automáticos** de cada proceso (de un edificio de proceso o de una zona de explotación: **hay aprendices también entre los genéricos**, decisión del usuario, 2026-11-28, Q7), los últimos `plazas_aprendiz(n) = ⌊n × fraccion_plazas_aprendiz⌋` (con *n* puestos automáticos del proceso) son **puestos de aprendiz**. **Los puestos ocupados a mano no cuentan:** no entran en *n*, y un colono fijado nunca ocupa un puesto de aprendiz ni «se gradúa» (decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 6; el jugador que fija a un joven decide él). Se cubren con el criterio de **potencial** (F6) y no de idoneidad: gana quien más aprendería en esa categoría hoy (joven, buen atributo principal, buena Inteligencia, poca habilidad). El aprendiz **sale del puesto** («se gradúa») cuando su habilidad en la categoría llega a `habilidad_graduacion`: el puesto queda vacante (y se vuelve a cubrir por potencial) y el graduado queda libre y cubre cualquier vacante por la regla 10, o espera. Los puestos de aprendiz no están en obras. Es una política automática y global de `data/`: el jugador no la elige por zona en el MVP. Con `fraccion_plazas_aprendiz` = 0, no hay aprendices.
14. **Colonos libres y ocio.** Un colono asignable sin puesto no trabaja ni suma horas: en las franjas de trabajo de la jornada por defecto **pasea como ocio general anclado a su hogar** (contexto `sin_puesto` de `colonos/ocio`, regla 3; decisión del usuario, 2026-11-28, O2; sustituye a «sin puesto, en su hogar», necesidades, regla 28, punto 5). No es un aviso (decisión del usuario, 2026-11-27, pregunta 7): se ve en el mundo (colonos paseando a media mañana mientras el resto trabaja) y en el resumen de la colonia. **Ocio** (decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 7; sustituye a «la plaza queda vacía y el colono, libre» de la propuesta): un **genérico** cuya zona urbana no tiene zona de explotación asignada, o cuyas zonas de explotación están agotadas o sin capacidad, **conserva su puesto** y entra en estado de **ocio**: no tiene nada que hacer, no suma horas ni práctica, **no se desasigna** y vuelve a trabajar solo cuando la zona de explotación lo permite (regla 27: el destino se recalcula cada paso, F5a). Solo está en ocio quien **ya tenía** puesto: un colono libre no ocupa una plaza genérica sin destino. El juego **avisa** de que un edificio no tiene zona de explotación o de que se ha acabado (regla 24).
    - **Quién se ocupa del colono en ocio** (decisión del usuario, 2026-11-28, Q5): el sistema `colonos/ocio` (ocio general y laboral; especificado aparte, no aquí). **En el MVP solo pasea**: un algoritmo lo hace pasear hasta que tiene que cubrir una necesidad (necesidades) o cumplir su trabajo. **El genérico en ocio pasea con la caseta de su puesto como punto de vuelta** (su edificio de trabajadores, o el campamento: ocio, regla 7; decisión del usuario, 2026-11-28, O4) y siempre sale a pasear (O8): no se queda dentro. Trabajo solo **publica** por colono si está en ocio, su causa y **cuándo debe volver**: el paso en que su zona urbana vuelve a tener una zona de explotación con capacidad para él o, si es antes, el comienzo de la siguiente franja de trabajo en que tenga destino. Al volver, trabajo emite la intención de ir al sitio (regla 20); no decide cómo ni dónde pasea (contrato **provisional** con `colonos/ocio`).
    - **Un genérico en ocio no cambia de puesto** (Q6, regla 11), tampoco por la jornada de otro edificio (regla 35). Su ocio laboral cae en su franja `trabajo` (la de la jornada de su puesto).

**C. Horas, práctica y rendimiento**
15. **Dónde y cuándo se trabaja.** Un colono con puesto **trabaja** durante un paso si se cumple todo esto: el paso cae en una franja `trabajo` de **la jornada del colono ese día** (la de su puesto: regla 35; con la jornada por defecto, las de `colonos/necesidades`, regla 5); el colono está **disponible** (su descanso no está Agotado y no está atendiendo una necesidad: necesidades, reglas 11, 18 y 28; requisitos 1, 2, 4 y 4b); y está **en el sitio** de su puesto, según `colonos/transporte`. Entonces suma `dt_h` a sus **horas de hoy** en la entrada (categoría, atributo principal, atributo secundario) de su puesto. El camino al puesto, el servicio de una necesidad y la noche **no cuentan** (necesidades, requisito 2). Un colono que interrumpe el trabajo por una necesidad urgente conserva el puesto y su plaza no es un puesto vacío (necesidades, requisito 4). Nadie trabaja fuera de las franjas de trabajo de su jornada: no hay horas extra ni turnos de noche (necesidades, regla 9), y una jornada de edificio nunca incluye la noche ni las franjas de comida (límites de `data/`, regla 35).
    - **Sitio** (decisión del usuario, 2026-11-27, pregunta 11; el contrato con recolección y procesos sigue siendo provisional): el sitio de un puesto de obra son las celdas de trabajo del tramo (obras, regla 4); el de un **puesto de proceso**, su edificio o subzona (su elemento ancla); el de un **genérico**, su **zona de explotación** (el proceso declara el punto concreto dentro de ella: la planta que tala, la celda que pica; el edificio de trabajadores es su comedor y su base, no su sitio). Un puesto sin sitio declarado no es un puesto válido (la validación lo rechaza). Un genérico en ocio no tiene sitio ni suma horas (regla 14).
16. **Eficiencia** (F2; unifica la «fórmula de eficiencia» del borrador, C13). La eficiencia de un colono en su puesto es su idoneidad (F1) multiplicada por los **modificadores** que publican otros sistemas: el factor de rendimiento por carencia (necesidades, F3), el modificador de ánimo (`colonos/animo`, mapa ciclo 5), el de herramienta (`produccion/herramientas`), el de edificio (`construccion/edificios`) y el de edad de trabajo (`colonos/ciclo-de-vida`, p. ej. adolescentes: borrador −30 %). Cada modificador está en [`modificador_min`, `modificador_max`] (se acota) y **vale 1 mientras su sistema no exista**. La eficiencia se acota a [0, `eficiencia_max`]. Se entrega:
    - a obras, por colono y tramo, junto a las horas en el sitio (obras, F2);
    - a los procesos de zona, por puesto: `horas_efectivas = horas en el puesto × eficiencia` (F3). **Cuánto produce** una hora efectiva es de recolección y procesos, no de este sistema.
    La eficiencia **no cambia las horas que cuentan como práctica** (necesidades, regla 17; atributos, F6): un colono con sed aprende igual que otro.
17. **Puesto y motivo** (requisito 5 de atributos). Trabajo expone, por colono: su puesto actual (origen, categoría, atributos, sitio), el **motivo** de la asignación (`cubre_vacante`, `mejora_de_encaje`, `mayor_prioridad`, `aprendiz`, y, con lo manual, `asignado_a_mano` y `cupo`) o, si no tiene puesto, la razón (`sin_vacantes`, `sin_encaje`: hay vacantes pero ninguna con idoneidad ≥ `idoneidad_minima`, `no_asignable`: ciclo de vida o salud lo dicen, `fijado_sin_plaza`: fijado a mano pero sin plaza, `excluido`: el jugador lo ha quitado de los destinos que quedaban); si tiene puesto en **ocio**, su estado y la causa (`sin_zona_de_explotacion`, `explotacion_agotada`, `capacidad_cero`); su idoneidad y su eficiencia actuales con el desglose de F2; y los días que lleva en el puesto. Es consulta: dónde y cómo se muestra es de la interfaz.
18. **Horas de hoy y entrega al cierre** (contrato con atributos, regla 12 y requisito 10; **confirmado**). Trabajo acumula por colono las horas del día en curso por entrada (categoría, principal, secundario): solo las de la regla 15 (fuera de las franjas de trabajo no se acumula nada). En el **paso diario interno** (fase 3, regla 21) trabajo **cierra el día**: congela esa lista como «horas del día cerrado» (ordenada por ID de categoría, después de atributo principal y de secundario) y la pone a disposición de atributos, y pone a cero las horas de hoy. Atributos las lee en su paso diario, que corre **después** del cierre de trabajo (decisión del usuario, 2026-11-27, pregunta 3). **Las horas del día de un colono que muere antes del cierre se descartan**: la muerte se aplica en la fase 1 y el colono queda congelado (no entra en la entrega). Mientras tanto, trabajo expone «¿lleva horas hoy en esta categoría?» (para el estado «Practicando» de atributos, requisito 10).
19. **Lo que no hace trabajo.** No crea ni destruye recursos, no mueve a nadie (da la intención de ir al sitio: regla 20) y no escribe atributos ni habilidades (solo les entrega horas). Cómo se produce con las horas lo decide el proceso; cuánto avanza una obra, obras.
20. **Ir al puesto** (contrato provisional con `colonos/transporte`; necesidades, requisito 5). Al empezar cada franja `trabajo` de su jornada y cuando un colono vuelve de un servicio, trabajo emite a transporte la intención de ir al **sitio** de su puesto, con el motivo «trabajo». Cuándo llega y cuánto tarda lo decide transporte; trabajo solo cuenta las horas en el sitio.

**D. Ritmo y determinismo**
21. **Fases** (`partida/tiempo`, regla 12). Trabajo corre así:
    - **Fase 2, cada paso**, en este orden relativo: después de necesidades (que fija disponibilidad y servicios) y de transporte (que fija la posición); antes de obras (que publica puestos antes que trabajo asigne y avanza después con las horas de trabajo) y de los procesos de recolección y producción (que leen las horas efectivas). Trabajo hace (modelo de trabajo; el orden de la propuesta M22): (0) si es el primer paso del día, fijar la **jornada del día** de cada colono según el puesto que tiene entonces (regla 35); (1) leer los puestos de obra, el aforo de cada zona urbana y del campamento, los puestos de proceso y las capacidades de las zonas de explotación, y retirar lo que desaparece; (2) cambios forzados (regla 12); (3) si es el primer paso del día, cambios voluntarios (regla 11), **sin mover a los fijados**; (4) **fijados, cupos y reparto automático** (regla 34: reparto del aforo F7, de genéricos entre zonas de explotación F5); (5) cubrir vacantes (regla 10); (6) fijar quién trabaja este paso y sus horas y eficiencia (reglas 15 y 16); (7) emitir las intenciones de ir (regla 20). El orden exacto entre sistemas de la fase 2 lo declara el ADR del orden de procesos.
    - **Fase 3, paso diario interno**, el cierre del día (regla 18), **el primero entre los sistemas de colonos**. Orden fijado (decisión del usuario, 2026-11-27, pregunta 3; igual que `colonos/ciclo-de-vida`, regla 10 y requisito 3): **trabajo → atributos → ciclo de vida → necesidades**. Antes de atributos, que lee sus horas; antes de ciclo de vida (nacimientos y muertes) y de necesidades (plazas).
    - Lo que trabajo quiere cambiar de otro sistema (la intención de ir) es un comando, que se aplica en la fase 1 del paso siguiente. Las asignaciones y las horas son estado propio.
22. **Determinismo y velocidad.** Trabajo no usa azar. Todas las listas y empates van por ID: colonos, puestos, procesos, tramos, zonas. El resultado depende solo de los pasos, no de la velocidad ni de las pausas (`partida/tiempo`, regla 10).
23. **Lo que el jugador puede y no puede hacer** (sustituye a la antigua prohibición de asignar; decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 12 de zonas y sección de decisiones). Por defecto **todo es automático** y no necesita tocar nada (sin microgestión **obligatoria**: pilar 2 y anti-pilar, revisados). **Puede**, si quiere, fijar **cupos** y **colonos concretos** (asignar, reasignar, quitar) con las reglas 31 a 33. **Puede**, además, **configurar la jornada de un edificio** (regla 35: una condición del edificio, entre las que permite `data/`; decisión del usuario, 2026-11-28, O12). **No puede:** fijar el horario de la colonia ni la jornada de un colono suelto, hacer trabajar a nadie fuera de las franjas de trabajo, reservar un puesto de aprendiz para alguien (regla 13), ni mover o crear recursos. Sigue cambiando condiciones: prioridades de obras, procesos y zonas de explotación, tamaño y número de edificios, zonas y obras. Un mod de código envía los mismos comandos que el jugador.
24. **Avisos.** Trabajo **no tiene avisos propios sobre colonos** en el MVP: plazas vacías, colonos sin puesto o una obra «sin colonos» no son estados críticos y se ven en el mundo (la marca de obra «sin colonos» es de obras; decisión del usuario, 2026-11-27, pregunta 7). **Excepción nueva** (decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 7): trabajo publica, por zona urbana con dominio, los estados `sin_zona_de_explotacion` (sin zona de explotación asignada) y `explotacion_agotada` (asignada, pero sin contenido o capacidad), y el juego **avisa**: es un **aviso de estado, nunca de predicción**. Es propuesta a `interfaz/avisos` (aprobada; se hace por `/propagate-design-change`). **Forma** (decisión del usuario, 2026-11-28, Q4): **un solo tipo de aviso con dos motivos** (sin zona de explotación, agotada), **informativo, sin pausa y agrupado por día**; se emite al entrar en el estado, nunca antes (sin predicción).

**E. Aforo, genéricos y zonas de explotación** (modelo de trabajo, decidido el 2026-11-27; `produccion/zonas`, propuesta de modelo de trabajo, reglas M1 a M25 y fórmulas FM1 a FM6, a las que remite esta sección para lo que es de zonas)
25. **Aforo y puestos de proceso** (decisión del usuario, 2026-11-27). El **aforo** de una zona urbana *u* es la suma del de sus edificios de trabajadores funcionales (zonas, FM1): el número total de trabajadores, genéricos y no genéricos, que *u* puede emplear. Cada edificio de proceso (y subzona de proceso que lo declare) ofrece sus **puestos de proceso** (zonas, FM2: los de `data/`, recortados por el cupo manual, regla 33) y **se descuentan del aforo**: los puestos de proceso ocupados nunca suman más que el aforo. Sin edificio de trabajadores no hay aforo, y un edificio de proceso solo no emplea a nadie (estado *Sin aforo*). **Aforo escaso** (decisión del usuario, 2026-11-27, pregunta 13): si los puestos de proceso ofrecidos y los genéricos que piden las explotaciones no caben, se reparte el aforo **por nivel de prioridad** (el del proceso del edificio; el de las zonas de explotación para los genéricos) y, **en empate, primero el proceso**; pero **siempre queda como mínimo 1 genérico** en una zona con dominio y con aforo ≥ 1 (F7). **El mínimo se respeta también con lo manual** (decisión del usuario, 2026-11-28, Q8): un cupo de un edificio de proceso se recorta para dejar 1 genérico, sin borrar el valor, y el último colono fijado en un edificio de proceso que ocuparía ese genérico queda «fijado, sin plaza»; un fijado como genérico no choca con el mínimo.
26. **Genéricos del dominio** (decisión del usuario, 2026-11-27). En una zona urbana **con dominio**, `G(u) = aforo(u) − proceso_ocupados(u)` (F7): las plazas de **genéricos**. Un genérico **no es un comodín**: hace el trabajo del **dominio** de su zona urbana (caseta en zona de madera: leñadores; de minería: mineros; de construcción: constructores, regla 29; de logística: porteadores, regla 29). Cada puesto genérico conserva la **categoría de habilidad y los atributos de su proceso** (talar: Madera; picar roca: Minería…): el dominio agrupa procesos, la categoría es del puesto (modelo de trabajo, pregunta 19, recomendada; atributos no cambia). Los genéricos son **plazas**; cuántos **trabajan** lo decide la regla 27. **Solo hacen la tarea genérica de su dominio** (decisión del usuario, 2026-11-28, Q1): no se reparten entre los edificios de la zona ni llenan los **edificios de proceso**, que solo tienen sus **puestos específicos** (un genérico nunca cubre un puesto de proceso vacante; lo cubre un colono libre por la regla 10, o queda vacante). Los genéricos son de la zona urbana, no de un edificio de trabajadores concreto: no hay reparto de `G(u)` entre edificios (cierra la antigua pregunta 12). **Confirmado el 2026-11-28 (ronda sobre ocio): F5a usa `G(u)` de la zona urbana, sin reparto por edificio** (Q1, opción (a)); lo único que sigue siendo por edificio es la jornada (regla 35).
27. **Genéricos y zonas de explotación** (decisión del usuario, 2026-11-27, preguntas 7, 10 y 12). Una **zona de explotación** *x* (tala, recolección, extracción, cultivo…) se asigna **siempre a mano** a uno o varios **edificios de trabajadores** cuya zona urbana tiene el dominio que la explota, o al campamento (regla 30); el botón «crear zona» de un edificio de trabajadores crea una zona ya asignada a él, y después se pueden quitar o añadir otros edificios. Las zonas de explotación **no se solapan nunca**. Los genéricos de una zona urbana *u* trabajan en las zonas de explotación asignadas a **cualquiera de sus edificios de trabajadores** (Q1: sin reparto de genéricos entre edificios), hasta la **capacidad** `cap(x)` de cada una (zonas, FM4: la menor entre el tamaño y el contenido, fijado al empezar cada franja de trabajo y al cambiar la zona). Varios edificios asignados a una misma *x* **suman** trabajadores hasta `cap(x)`. El reparto entre las zonas de explotación va por **nivel de prioridad** de cada *x* (baja, normal, alta; normal por defecto) y rondas (F5). Los genéricos de una zona urbana que no tienen **zona de explotación asignada, o cuyas zonas están agotadas o a capacidad completa, quedan en ocio** (regla 14) y **conservan su puesto**: no se desasignan. Lo que producen nace donde se produce y su destino son los almacenamientos locales de **su zona urbana** (zonas, M14).
28. **Zonas sin dominio y cambio de dominio** (modelo de trabajo, preguntas 4, 15 y 16, recomendadas). En una zona urbana **sin dominio** (vivienda, almacenamiento, social, genérica) el edificio de trabajadores da aforo **solo** para los puestos de proceso: `G = 0`. Un edificio de proceso de **otro dominio** dentro de una zona se **permite**: descuenta sus puestos del aforo como cualquier otro y sus puestos son de su propio proceso y categoría; el dominio solo decide qué hacen los genéricos. Si cambia el dominio de una zona urbana con trabajadores, sus genéricos **pierden el puesto en ese paso** (cambio forzado, regla 12) y las zonas de explotación incompatibles se desasignan (zonas); los puestos de proceso no cambian.
29. **Constructores y acarreo** (modelo de trabajo, preguntas 1 y 2, recomendadas: 1 a y 2 b). Los genéricos de una zona urbana de **dominio construcción** son **constructores**: sus puestos son los **puestos de obra** de todo el mapa (regla 2), por el orden y la prioridad de obras, **sin asignar obras a zonas**; cada tramo conserva su categoría (Madera, Piedra, Construcción: obras, regla 6). Los genéricos del **campamento** (regla 30) también construyen mientras tengan aforo. Un puesto de obra solo es candidato si hay una plaza de constructor libre (una zona de construcción o el campamento: se toma la de la zona de construcción de menor ID; si no hay, la del campamento). Las plazas de construcción y del campamento **no se reparten por un orden fijo** entre explotación, obras y acarreo: lo hace la cobertura (regla 10), por nivel de prioridad y, en empate, por encaje (decisión previa, pregunta 1); las plazas del campamento solo limitan cuántos puestos de cada clase puede cubrir a la vez. **Acarreo, mixto:** los genéricos de cada dominio llevan **lo suyo** desde su zona de explotación a la pila local de su zona urbana (es parte de su proceso: recolección regla 8, minería regla 9; trabajo no lo separa); los **porteadores** (genéricos del dominio logística) mueven entre almacenamientos, a las obras y los montones sin zona, con puestos de acarreo que publica `logistica/transporte` (**provisional**: sin especificación); el campamento acarrea de todo mientras tenga aforo. Una zona de construcción o de logística sin obras o sin acarreo que hacer deja a sus genéricos en ocio (regla 14).
30. **Campamento inicial** (decisión del usuario, 2026-11-27; modelo de trabajo, pregunta 3 b). El campamento de `partida/inicio-y-fin` funciona como una **zona urbana implícita sin edificios**, con: un **aforo** propio `aforo_campamento` (F8); **genéricos que hacen de todo** (los procesos de cualquier zona de explotación asignada a él, los puestos de obra y el acarreo), que **no ocupan puestos de proceso** de edificios; el campamento como **comedor** de sus genéricos en la jornada y su pila inicial como almacenamiento local. Su **aforo baja al crecer el de las zonas con dominio**: cada caseta que se termina le quita plazas y, si se anega o se demuele, las devuelve (F8). Cuando baja por debajo de los ocupados, pierden el puesto primero los de mayor número de orden (regla 6) y quedan libres para cubrir los puestos de las zonas nuevas en el mismo paso (regla 12). Un genérico del campamento sin nada que hacer está en ocio como los demás.
31. **Asignación manual: colonos fijados** (decisión del usuario, 2026-11-27; modelo de trabajo M16). El jugador **puede**, si quiere, **asignar** un colono a un destino (un puesto de un edificio de proceso, o una zona de explotación desde una zona urbana, o un genérico de una zona urbana), **reasignarlo** a otro o **quitarlo**. Un colono asignado a mano queda **fijado**: la asignación automática no lo mueve (ni por cambio voluntario ni por graduación de aprendiz: regla 13). Un fijado ocupa una plaza del aforo y de la capacidad; **debe ser asignable** (regla 7), pero **no se le exige `idoneidad_minima`** (regla 9; es la decisión del jugador y su eficiencia baja lo refleja). Si no cabe, regla 12 («fijados, sin plaza»; pregunta 5, recomendada). Un fijado en una zona de explotación cuenta como genérico de la zona urbana desde la que se fija, sin imputarse a un edificio (Q1). Las fijaciones se pueden quitar: vuelve la asignación automática en ese destino.
32. **Quitar y exclusiones** (modelo de trabajo, pregunta 17, recomendada). «Quitar» a un colono de un destino crea una **exclusión (colono, destino)** que dura hasta que el jugador la quite: la asignación automática no lo vuelve a poner ahí. Se ve en el panel del destino y en la ficha del colono.
33. **Cupos** (modelo de trabajo M16). El jugador puede fijar **cuántos trabajadores van a un edificio de proceso** (de 0 a sus puestos) o **cuántos genéricos de una zona urbana van a cada zona de explotación** asignada (de 0 a su capacidad). Un cupo no se cambia solo: se **recorta** a lo posible en cada momento (aforo, capacidad, colonos) **sin borrar** el valor, y vuelve a aplicarse entero cuando es posible. Lo que el cupo no cubre lo reparte la asignación automática.
34. **Prioridad de lo manual sobre lo automático** (modelo de trabajo M17). En cada paso, trabajo aplica en este orden: (1) los **colonos fijados**, en el orden en que se fijaron y después por ID; (2) los **cupos**, por ID de destino; (3) el **reparto automático** de lo que queda (F7, F5 y la regla 10). Lo manual **nunca rompe un límite físico o de aforo** (regla 31); y una fijación o cupo no cambia por sí solo, solo cuando el jugador lo cambia o por las vías de la regla 12.

**F. Jornada del puesto** (decisión del usuario, 2026-11-28, O12; sustituye a la jornada única)
35. **El puesto hereda la jornada de su edificio.** Los **edificios** (de trabajadores y de proceso) pueden **configurar su jornada laboral** (las franjas `trabajo` de quienes trabajan en ellos y, por tanto, sus horas), eligiendo una de las **jornadas permitidas** en `data/`. Si no la configuran, tienen la **jornada por defecto de la colonia** (el horario de `colonos/necesidades`, regla 5: `trabajo_manana` 07:30–12:00 y `trabajo_tarde` 13:30–17:00, 8 h).
    - **Quién tiene qué jornada.** Un puesto de **proceso** hereda la de su **edificio de proceso**. Un puesto **genérico** hereda la de su zona urbana (`[PREGUNTA 18]`: es de la zona urbana, no de un edificio: Q1). Un puesto de **obra** y un puesto de **acarreo** no tienen edificio: heredan la de la colonia por defecto, salvo que obras o transporte declaren otra (provisional). Los del **campamento**, la de la colonia por defecto. Un colono **sin puesto** y un **niño** tienen la jornada por defecto (`colonos/ocio`, regla 3).
    - **Qué cambia en el resto.** Las horas de hoy y la práctica (regla 18) son las de la jornada de cada colono; cuántas horas trabaja al día es el tiempo de sus franjas `trabajo`. El tiempo libre de cada colono es el resto del día fuera del sueño, los servicios y esas franjas (`colonos/ocio`, regla 25).
    - **Límites** (en `data/`, validados al arrancar): el conjunto de **jornadas permitidas** (cada una, una lista de franjas `trabajo` con inicio y fin), con un mínimo y un máximo de horas de trabajo al día (P: de 4 a 8 h en el MVP; la visión completa podría ampliar el máximo), sin solaparse con la noche ni con las franjas de comida, y con la jornada por defecto entre ellas. Estos valores y la jornada por defecto son de `colonos/necesidades` y `partida/tiempo` (otra sesión); trabajo solo los enlaza.
    - **Cuándo cambia.** Una jornada nueva de un edificio rige desde el **primer paso del día siguiente** (00:00, con los colonos durmiendo): cada colono fija su **jornada del día** en ese paso (la de su puesto de entonces). Un cambio forzado de puesto a mitad de día (regla 12) no cambia la jornada de ese día; la del puesto nuevo rige al día siguiente. Así no hay horas partidas ni franjas que se muevan con el colono dentro.
    - **Lo que no cambia.** La idoneidad, la eficiencia, los puestos y la asignación no dependen de la jornada (regla 11). La jornada **no escribe** el horario de la colonia: cada sistema lee la jornada del colono (necesidades, tiempo y ocio).

### Estados y transiciones
**Colono, respecto a trabajo**

| Estado | Condición | Efecto | Pasa a |
|---|---|---|---|
| No asignable | Muerto, o ciclo de vida o salud dicen que no puede trabajar | Sin puesto; no suma horas | Libre, cuando puede trabajar |
| Libre | Asignable sin puesto | Pasea como ocio general (`sin_puesto`) en las franjas de trabajo de la jornada por defecto | Con puesto, al cubrirse una vacante (regla 10) o por una fijación (regla 31) |
| Con puesto | Ocupa un puesto | Va al sitio y trabaja en franjas de trabajo | Libre (puesto retirado, graduación de aprendiz); Con puesto en otro puesto (cambio voluntario); No asignable |

Dentro de *Con puesto*, lo que hace en cada paso (derivado, no se guarda): **En camino** (va al sitio), **Trabajando** (en el sitio, disponible, franja de trabajo de su jornada), **Atendiendo necesidad** (servicio o urgencia: conserva el puesto), **Fuera de franja** (noche: en su hogar; servicio: en la fuente; libre: paseando, `colonos/ocio`), **En ocio** (genérico sin zona de explotación, o con la explotación agotada: conserva el puesto, no suma horas, no cambia de puesto, y queda a cargo de `colonos/ocio`, que en el MVP lo hace pasear con la caseta de su puesto como punto de vuelta; regla 14). Además, un colono puede estar **fijado** (a mano, regla 31): es una marca que se guarda; si no cabe, «fijado, sin plaza».

**Puesto**

| Estado | Condición | Pasa a |
|---|---|---|
| Vacante | Existe y nadie lo ocupa | Ocupado (regla 10 u 11); Retirado |
| Ocupado | Un colono lo ocupa | Vacante (el colono pierde el puesto o cambia); Retirado |
| Retirado | Su origen ya no lo da (regla 6) | — (deja de existir) |

**Entrada de horas del día:** vive desde la primera hora del día en esa (categoría, principal, secundario) hasta el cierre (regla 18).

### Interacción con otros sistemas
Trabajo es dueño de las asignaciones, las horas del día, la eficiencia y el reparto de plazas. Nadie escribe estos valores directamente.

| Sistema | Entra a trabajo | Sale de trabajo | Dueño |
|---|---|---|---|
| produccion/zonas (aprobada; modelo de trabajo, propuesta pendiente de propagar) | Aforo por zona urbana (FM1), puestos de proceso (FM2), capacidad de cada zona de explotación (FM4), asignaciones de zonas de explotación a edificios de trabajadores, dominio de cada zona urbana, `aforo_inicial_campamento`; procesos operativos y su estado | Quién ocupa cada puesto (para los paneles de zona urbana y de zona de explotación); puestos de proceso ocupados, genéricos trabajando, en ocio y sin trabajo; la zona urbana del puesto y su sitio (para el comedor: necesidades, regla 12) | Zonas: aforo, capacidad, asignación de zonas de explotación y dominio. Trabajo: quién ocupa qué y las asignaciones manuales |
| construccion/edificios (borrador) | Si un edificio de trabajadores es funcional; puestos de proceso por tipo de edificio; **la jornada configurada de cada edificio de trabajadores y de proceso** (O12) | La jornada de cada puesto, para necesidades y ocio (regla 35) | Edificios: función `trabajadores` y `proceso` y la configuración de su jornada. Trabajo: qué jornada tiene cada puesto |
| construccion/obras (aprobada) | Puestos de obra por paso (categoría, atributos, sitio, prioridad, orden) | Por colono y tramo: horas en el sitio y eficiencia | Obras: cuántas plazas y en qué orden. Trabajo: a quién y cuánto rinde |
| colonos/atributos-y-habilidades (aprobada) | Valores efectivos, habilidad por categoría, la lista de atributos con `practicable`, categorías, `factor_aprendizaje_edad` | Al cierre del día, por colono: horas por (categoría, principal, secundario); si lleva horas hoy por categoría | Atributos: los valores. Trabajo: las horas |
| colonos/necesidades (aprobada; jornada por edificio en cambio por otra sesión en modo admin) | Jornada por defecto y franjas de trabajo; disponibilidad por colono; factor de rendimiento por carencia; si atiende una necesidad | Quién tiene puesto y su sitio; horas trabajadas; **la jornada de cada puesto** | Necesidades: horario, disponibilidad, rendimiento. Trabajo: puestos, horas y qué jornada tiene cada puesto |
| colonos/ciclo-de-vida (**provisional**) | Si el colono puede trabajar; modificador de edad de trabajo; muerte | Nada nuevo | Ciclo de vida |
| colonos/transporte (**provisional**) | Si el colono está en el sitio, por paso; coste de camino | Intención de ir al sitio | Transporte: movimiento |
| produccion/recoleccion, produccion/procesos-y-subproductos (**provisional**) | Por proceso: categoría, atributo principal y secundario, sitio, demanda, prioridad por zona | Horas efectivas por puesto y paso | Procesos: producir y prioridad. Trabajo: quién y cuánto rinde |
| colonos/animo, produccion/herramientas, construccion/edificios (sin especificación) | Modificadores de eficiencia | — | Cada uno |
| interfaz/capas-de-informacion, panel de zona | — | Datos de «Requisitos de interfaz» | Interfaz |
| partida/tiempo (aprobada) | Fases del paso, orden de comandos | — | Tiempo |
| partida/guardado | — | Asignaciones, días en puesto, motivos, horas de hoy y las del día cerrado | Guardado |

### Contratos provisionales que cumple
Trabajo **confirma** o **ajusta** lo que dejaron las especificaciones aprobadas. Todo lo que implica cambiar un documento aprobado va como **propuesta** (no se edita aquí).

| Origen | Requisito | Aquí | Veredicto |
|---|---|---|---|
| atributos, req. 1 | Asignación pondera la habilidad (cifra de 60 años) | Regla 8, F1 | Confirmado (CA-06) |
| atributos, req. 2 | Estabilidad: umbral y tiempo mínimo; forzados sin espera; una reevaluación al día; vacantes solo por colonos sin puesto | Reglas 10 a 12 | Confirmado |
| atributos, req. 3 | Sin rotación degenerada | Regla 11, CA-31 | Confirmado como criterio de aceptación |
| atributos, req. 4 y pregunta 4 | Aprendices | Regla 13 | Decidido (2026-11-27, pregunta 2); cierra la pregunta 4 de atributos |
| atributos, req. 5 | Puesto y motivo | Regla 17 | Confirmado |
| atributos, req. 6 | Ritmo de trabajo visible por eficiencia | Requisitos visuales | Confirmado |
| atributos, req. 10 | Horas de hoy por categoría | Regla 18 | Confirmado |
| atributos, regla 12 y pregunta 3 | Entrega al cierre y orden en la fase 3 (trabajo → atributos → ciclo de vida → necesidades; horas del día de la muerte, descartadas) | Reglas 18 y 21 | Decidido (2026-11-27, pregunta 3); coincide con ciclo de vida, regla 10 |
| atributos, regla 5 y caso 5 | Atributos del puesto practicables y distintos | Parámetros (validación) | Confirmado |
| obras, regla 4 | Puestos de obra; horas en el sitio y eficiencia | Regla 2 | Confirmado sin cambios |
| obras, regla 6 y tabla | Categoría y atributos por tipo de tramo | Regla 2 | Confirmado: la tabla sigue siendo de obras |
| obras, regla 9 / caso 19 | Prioridad de obra; no asignar plaza a quien no aporta | Reglas 5 y 9 | Confirmado |
| obras, pregunta 1 | Trabajo decide el reparto entre obras y puestos de zonas | Regla 10 | Decidido (2026-11-27, pregunta 1): decide el encaje |
| zonas, regla 8 | Plaza vs puesto; asignación solos; reparto entre procesos; unificar | Reglas 1, 3 y 4 | **Cambiado por el modelo de trabajo (2026-11-27)**: plaza → aforo; puestos de proceso o genéricos; reparto entre procesos dentro de cada zona de explotación; la asignación «solos» admite lo manual (reglas 31 a 34) |
| zonas, regla 13 | El jugador no asigna colonos | Regla 23 | **Cambiado (propuesta 4.1 de zonas)**: asignación manual opcional; pendiente de propagar a la regla aprobada |
| zonas, regla 12 | Panel: quién ocupa cada plaza y con qué habilidad | Regla 17; Interfaz | Confirmado, ahora por zona urbana y por zona de explotación |
| zonas (propuesta de modelo de trabajo) | Aforo, genéricos, capacidad de explotación, campamento, constructores, acarreo, asignación manual | Reglas 25 a 34; F5, F7, F8 | Recogido; los huecos 12 a 17 los cerró el usuario el 2026-11-28 |
| necesidades, regla 12 (propuesta 4.2) | Comedor de la jornada en el edificio de trabajadores | Regla 17 y Referencias | Trabajo publica la zona urbana del puesto y su sitio |
| necesidades, requisitos 1 a 4b | Solo en franjas; el servicio conserva el puesto; rendimiento; plaza vacía; descanso agotado | Reglas 15 y 16 | Confirmado |
| necesidades, regla 28, punto 5 | Sin puesto, en su hogar | Regla 14 | **Cambiado (2026-11-28, O2)**: sin puesto, pasea como ocio general; es un cambio de necesidades (requisito 3 de ocio, por la otra sesión en modo admin) |
| necesidades, regla 5 y reglas 7, 9 (jornada única de 8 h) | Horario y jornada de la colonia | Regla 35, F3 | **Ajustado (2026-11-28, O12)**: jornada por defecto + jornada configurable por edificio; cambia la otra sesión en modo admin; trabajo la enlaza |
| ocio, regla 25 y requisitos 5 y 6 | Jornada del puesto; ocio laboral | Reglas 14 y 35 | Aplicado (2026-11-28) |
| mapa, ciclo 5 | Ánimo publica un modificador de eficiencia | Regla 16 | Confirmado (valor 1 hasta que exista) |

## Fórmulas
Los valores iniciales son propuestas (P); su lugar es `data/` (Parámetros). `dt_h` es la duración del paso en horas (`paso_mundo_s` / 3.600).

### F1. Idoneidad de un colono para un puesto
`calidad = peso_habilidad × H + peso_principal × P + peso_secundario × S`
`idoneidad = calidad / calidad_referencia`

con *H* la habilidad base del colono en la categoría del puesto (0–100), *P* y *S* sus valores efectivos en el atributo principal y secundario (1–100; atributos, F1). **Sin atributo secundario** el peso del secundario pasa al principal (`peso_principal + peso_secundario`).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `peso_habilidad` | real | 0–1 | — | data/ | Peso de la habilidad (propuesta: 0,60; del borrador, «puesto sin especialización») |
| `peso_principal` | real | 0–1 | — | data/ | Propuesta: 0,25 |
| `peso_secundario` | real | 0–1 | — | data/ | Propuesta: 0,15 |
| `calidad_referencia` | real | 10–100 | puntos | data/ | La calidad del colono medio de referencia (propuesta: 50) |
| H, P, S | real | 0–100; 1–100; 1–100 | puntos | atributos | Valores en el momento de evaluar |

**Validación:** los tres pesos suman exactamente 1; `peso_habilidad` ≥ `peso_principal` ≥ `peso_secundario` (la habilidad pesa más: requisito 1 de atributos).
**Rango de salida:** de `(0,25 × 1 + 0,15 × 1) / 50` = 0,008 (sin habilidad y con atributos 1) a 2 (todo en 100).
**Ejemplos (valores propuestos):**
- Colono medio (H 50, P 50, S 50): 50 / 50 = **1,00**.
- Novato (H 0, P 50, S 50): 20 / 50 = **0,40**.
- Maestro (H 90, P 70, S 60): 80,5 / 50 = **1,61**.
- Requisito 1 de atributos: veterano de 60 años (H 80, P 54,6, S 50): 69,15 / 50 = **1,383**; joven de 20 años (H 0, P 50, S 50): **0,40**. El veterano gana el puesto con diferencia (3,5 veces).
- Sin secundario, H 50, P 50: (0,60 × 50 + 0,40 × 50) / 50 = 1,00.

**Nota de balance.** Con habilidad 0 el colono medio arranca en 0,40: la maestría se nota (de 0,40 a 1,6 en una vida de oficio), pero las horas de obra y de proceso deben calibrarse sabiendo que, al empezar, el rendimiento medio está cerca de 0,4 a 0,6 (decisión del usuario, 2026-11-27, pregunta 4: se mantiene `calidad_referencia` = 50).

### F2. Eficiencia de un colono en su puesto
`eficiencia = clamp(idoneidad × f_carencia × f_animo × f_herramienta × f_edificio × f_edad_trabajo, 0, eficiencia_max)`

con cada factor acotado antes a [`modificador_min`, `modificador_max`] y valiendo **1** si su sistema no existe o no publica nada. `f_carencia` es el factor de rendimiento de necesidades (F3 de necesidades: 0,6 a 1).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `f_carencia` | real | 0,6–1 con los valores actuales | — | necesidades (F3) | Peor de los factores por carencia |
| `f_animo` | real | `modificador_min`–`modificador_max` | — | colonos/animo (**provisional**) | 1 hasta que exista |
| `f_herramienta` | real | ídem | — | produccion/herramientas | 1 hasta que exista |
| `f_edificio` | real | ídem | — | construccion/edificios | 1 hasta que exista |
| `f_edad_trabajo` | real | ídem | — | colonos/ciclo-de-vida (**provisional**) | 1 para un adulto |
| `modificador_min`, `modificador_max` | real | 0–1; 1–3 | — | data/ | Cotas de cada modificador (propuesta: 0,5 y 1,5) |
| `eficiencia_max` | real | 1–10 | — | data/ | Tope (propuesta: 3) |

**Rango de salida:** de 0 a `eficiencia_max`. Con los factores a 1, es la idoneidad (0,008 a 2).
**Ejemplos:** idoneidad 1,00 con sed (0,6): **0,60**. Idoneidad 1,00 × 0,6 × 1,2 (ánimo) × 1,1 (herramienta): **0,792**. Idoneidad 2,00 × 1,5 × 1,5: 4,5, que el tope deja en **3,00**.

### F3. Horas efectivas de un paso
`horas_efectivas(c, paso) = horas_en_puesto(c, paso) × eficiencia(c)`, con `horas_en_puesto` = `dt_h` si el colono trabaja ese paso (regla 15) y 0 en otro caso.

**Rango de salida:** de 0 a `dt_h` × `eficiencia_max`. **Ejemplo (paso de 60 s):** eficiencia 0,6 → 0,010 h. Un día completo sin interrupciones con la jornada por defecto: 8 h en el puesto, a eficiencia 0,40: 3,2 horas efectivas (de referencia) y 8 de práctica. Con una jornada de edificio de 6 h (O12), 6 h en el puesto: 2,4 horas efectivas y 6 de práctica; la eficiencia no cambia, solo las horas.

### F4. Cobertura de vacantes y cambio voluntario
**Cubrir vacantes** (regla 10): en cada nivel de prioridad, parejas (c, p) con *c* libre, *p* vacante (de obra: solo la cabeza de la cola), `idoneidad(c, p) ≥ idoneidad_minima`, ordenadas por idoneidad descendente y, en empate, ID de colono y de puesto ascendentes; se confirma la primera y se repite sin ese colono y ese puesto. Para los puestos de aprendiz, la clave de orden es el **potencial** (F6) en lugar de la idoneidad.

**Cambio voluntario** (regla 11): *c* con puesto *A* pasa a *B* vacante si `días_en_puesto(c) ≥ dias_minimos_en_puesto` y:
`nivel(B) > nivel(A)`, o `nivel(B) = nivel(A)` y `idoneidad(c, B) > idoneidad(c, A) × (1 + umbral_mejora_frac)`.

Los puestos de aprendiz no son destino de un cambio voluntario y su ocupante no se mueve voluntariamente (regla 13). Los colonos **fijados** no entran en ninguno de los dos algoritmos: se aplican antes (regla 34) y no cambian voluntariamente (regla 11).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `idoneidad_minima` | real | 0–0,5 | — | data/ | Por debajo, no se asigna (propuesta: 0,1) |
| `umbral_mejora_frac` | real | 0–1 | — | data/ | Mejora relativa mínima (propuesta: 0,25) |
| `dias_minimos_en_puesto` | entero | 0–60 | días de juego | data/ | Tiempo mínimo en el puesto actual (propuesta: 15, una estación) |
| `días_en_puesto` | entero | ≥ 0 | días de juego | calculado | Índice del día actual − índice del día de la asignación |

**Rango de salida:** una asignación; el resultado no depende del orden en que se procesen los colonos.
**Ejemplo:** *c* con idoneidad 1,00 en *A* y 1,30 en *B* vacante, 20 días en *A*: 1,30 > 1,25 → se cambia. Con 1,25 no (la mejora no *supera* el umbral); con 1,30 y 10 días, no (tiempo mínimo).

### F5. Reparto de los genéricos entre zonas de explotación y de los puestos de una zona de explotación entre sus procesos
**F5a. Genéricos entre zonas de explotación** (FM5 de la propuesta de modelo de trabajo; por **zona urbana**, sin reparto entre edificios: Q1, 2026-11-28). Entradas: para cada zona urbana *u* (o el campamento), `G_rest(u)` = sus genéricos menos los ya colocados por fijaciones y cupos (regla 34); para cada zona de explotación *x*, `cap_rest(x)` = `cap(x)` menos lo ocupado por fijaciones y cupos, su nivel de prioridad y las zonas urbanas a las que sirve (las de los edificios de trabajadores a los que está asignada).
1. Para cada nivel de prioridad de las zonas de explotación, de alta a baja:
2. **Ronda**: para cada *x* del nivel por ID, y para cada *u* a la que sirve *x*, por ID: si `G_rest(u) > 0` y `cap_rest(x) > 0`, se crea un puesto genérico (*u*, *x*) y se resta uno a cada lado.
3. Se repiten rondas hasta que una no cree ningún puesto; entonces se pasa al nivel siguiente.
4. Lo que queda de `G_rest(u)` son genéricos **en ocio** (regla 14: conservan el puesto).

**F5b. Puestos de una zona de explotación entre sus procesos** (la F5 de la decisión previa, pregunta 5, ahora dentro de cada *x*). Para una zona de explotación *x* con *N* = `Σ_u puestos(u, x)` puestos genéricos y procesos operativos *p* con nivel *n(p)* y demanda *d(p)* (∞ si no la declara):
1. Para cada nivel de alta a baja, mientras *N* > 0: ronda tras ronda, cada proceso del nivel, por ID ascendente, recibe un puesto si `puestos(p) < d(p)` y *N* > 0; se acaba el nivel cuando una ronda no reparte nada.
2. Lo que queda de *N* tras el último nivel son puestos genéricos sin proceso: sus ocupantes pasan a ocio.

**Rango de salida:** `Σ_x puestos(u, x) ≤ G(u)`; `Σ_u puestos(u, x) ≤ cap(x)`; `Σ puestos(p) ≤ N` y `puestos(p) ≤ d(p)`.
**Ejemplos de F5b (6 puestos):** `recoger_fruta` (alta, demanda 6) y `talar` (normal, demanda 6) en una misma *x* (tipos compatibles en datos): 6 y 0. Ambos normales, demanda 6: 3 y 3; con 5 puestos, 3 y 2. Ambos normales, el segundo con demanda 1: 1 y 5. Un solo proceso con demanda 2: 2 puestos y 4 genéricos en ocio.
**Ejemplo 1 de F5a: dos zonas urbanas sobre un soto.** Zonas de madera *A* (G = 8) y *B* (G = 6), cuyos edificios de trabajadores tienen asignada la zona de tala *x1* (cap 10, normal). Rondas: A, B, A, B… → tras 5 rondas, A 5 y B 5, *x1* llena. Quedan 3 genéricos de A y 1 de B **en ocio**.
**Ejemplo 2: una zona urbana con dos explotaciones.** *A* (G = 8) sirve a *x1* (cap 10) y *x2* (cap 4), ambas normales; *B* (G = 6) solo a *x1*. Ronda 1: *x1* ← A, *x1* ← B, *x2* ← A (A 6, B 5); ronda 2 (A 4, B 4); ronda 3 (A 2, B 3); ronda 4: *x2* se llena con 4 (A 0, B 2); rondas 5 y 6: *x1* ← B hasta B 0. Resultado: *x1* = A 4 + B 6; *x2* = A 4. Nadie en ocio.
**Ejemplo 3: cupo manual.** Como el 2, con cupo (*A* → *x2*) = 1: primero el cupo (*x2* recibe 1 de A, `G_rest(A)` = 7; *x2* sale de las rondas); rondas sobre *x1*: tras 5 rondas, A 5 y B 5. Resultado: *x1* = A 5 + B 5; *x2* = A 1; 2 genéricos de A y 1 de B en ocio. El cupo ha bajado *x2* de 4 a 1: es lo que pidió el jugador.
**Ejemplo 4: prioridad.** A (G = 8) con *x1* (cap 10, normal) y *x2* (cap 4, alta): primero el nivel alto, *x2* ← 4; después *x1* ← 4.

### F6. Potencial de aprendizaje (puestos de aprendiz)
`potencial(c, k) = factor_aprendizaje_edad(edad) × (P / 100) × factor_inteligencia × (100 − H) / 100`

con los mismos factores que `Δhabilidad` de atributos (F4), sin la tasa ni los días de práctica: es la **velocidad relativa a la que aprendería** el colono en esa categoría hoy. `plazas_aprendiz(n) = ⌊n × fraccion_plazas_aprendiz⌋` (aritmética exacta: ADR).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `fraccion_plazas_aprendiz` | real | 0–0,5 | — | data/ | Parte de los puestos de un proceso que son de aprendiz (propuesta: 0,25; con 4 puestos, 1) |
| `habilidad_graduacion` | real | 10–80 | puntos | data/ | Habilidad a la que el aprendiz sale del puesto (propuesta: 40) |

**Ejemplo (valores propuestos):** joven de 18 años, P 50, Inteligencia 50, H 0: (70 − 18)/54 × 0,5 × 1,0 × 1,0 = **0,481**. Adulto de 40 años, P 60, Inteligencia 50, H 30: (70 − 40)/54 × 0,6 × 1,0 × 0,7 = **0,233**. En un puesto de aprendiz entra el joven; en uno normal entraría el adulto (idoneidad 0,81 frente a 0,40). Los puestos ocupados a mano no cuentan en *n* (regla 13).

### F7. Reparto del aforo de una zona urbana y genéricos
Entradas: `aforo(u)` (zonas, FM1); para cada edificio de proceso *e* de *u*, `ofrecidos(e) = min(puestos_proceso(e), cupo(e))` (cupo si lo hay: regla 33) y su nivel *n(e)* (el del proceso); `pedido_gen(u, m)` = suma de `cap(x)` de las zonas de explotación de nivel *m* asignadas a edificios de trabajadores de *u* (sin explotaciones, 0).
1. **Reserva:** si *u* tiene dominio y `aforo(u) ≥ 1`, se reserva 1 genérico: `disponible = aforo(u) − 1` (decisión del usuario, 2026-11-27, pregunta 13: «siempre queda como mínimo 1 genérico»). Sin dominio, `disponible = aforo(u)` y no hay genéricos (regla 28).
2. Para cada nivel *m*, de alta a baja, mientras `disponible > 0`: primero los **procesos** de ese nivel, por rondas de un puesto a cada edificio por ID hasta `ofrecidos(e)`; después los **genéricos** de ese nivel, hasta `pedido_gen(u, m)` (en empate de nivel, el proceso primero).
3. `concedidos_proceso(e)` es lo que se llevó cada edificio; los puestos de proceso **ocupados** nunca superan lo concedido. Un puesto de proceso vacante **no** lo cubre un genérico (Q1); solo lo cubre un colono libre (regla 10).
   **Con lo manual** (Q8): el cupo `cupo(e)` ya está recortado por esta reserva, y un fijado en un edificio de proceso que ocuparía el último genérico queda «fijado, sin plaza» (regla 12).
4. **Genéricos:** `G(u) = aforo(u) − proceso_ocupados(u)` (con dominio); `G(u) ≥ 1` por la reserva. Los genéricos son plazas: cuántos trabajan lo decide F5a.

**Rango de salida:** `proceso_ocupados(u) ≤ aforo(u) − 1` con dominio; `G(u) + proceso_ocupados(u) = aforo(u)`.

| Zona (con dominio, salvo indicación) | Aforo | Qué hay | Puestos de proceso | Genéricos |
|---|---|---|---|---|
| Madera, caseta de 10 | 10 | nada más | 0 | **10** (leñadores) |
| Madera, caseta de 10 y serrería de 2 puestos, ocupados | 10 | serrería | 2 | **8** (+ 2 serradores) |
| Ídem, con un solo serrador apto (puesto vacante) | 10 | serrería | 1 ocupado | **9** |
| Ídem, con cupo de serrería = 0 | 10 | serrería | 0 | **10** |
| Caseta de 10 y tres talleres de 4 puestos, todo normal | 10 | 3 talleres | 9 (3 + 3 + 3, por rondas) | **1** (el mínimo) |
| Ídem con una explotación de nivel alto de capacidad 20 | 10 | 3 talleres | 0 | **10** |
| Serrería sin caseta | 0 | serrería | 0 (*Sin aforo*) | **0** |
| Zona sin dominio, aforo 4 y un taller de 4 puestos | 4 | taller | 4 | **0** |

### F8. Aforo del campamento
`aforo_campamento = max(0, aforo_inicial_campamento − Σ_u con dominio aforo(u))`, con `aforo(u)` de zonas urbanas con dominio y edificios de trabajadores funcionales (decisión del usuario, 2026-11-27: el aforo baja al crecer las zonas con dominio; modelo de trabajo, pregunta 3 b). `aforo_inicial_campamento` es de `partida/inicio-y-fin` (P: 12, los colonos iniciales).

| Momento | Σ aforo de zonas con dominio | Aforo del campamento |
|---|---|---|
| Día 1 | 0 | 12 |
| Caseta de madera de 4 × 4 terminada (aforo 4) | 4 | 8 |
| + caseta de construcción de 4 × 6 (aforo 6) | 10 | 2 |
| + caseta de minería de 4 × 4 (aforo 4) | 14 | 0 |
| Se anega la caseta de minería | 10 | 2 |

## Casos límite

**Asignación**
1. **Más colonos libres que puestos:** los sobrantes quedan sin puesto y pasean como ocio general (`sin_puesto`), sin penalización ni aviso (reglas 14 y 24). Es la señal de que hacen falta edificios, zonas de explotación u obras (el aforo es el límite de quién trabaja: regla 25).
2. **Más puestos que colonos libres:** los puestos de menor nivel de prioridad quedan vacantes. Si hay un puesto alto vacante y todos los colonos tienen puestos bajos, la reevaluación del primer paso del día mueve a algunos por mayor prioridad (regla 11), una vez cumplido `dias_minimos_en_puesto`.
3. **Si ningún colono libre llega a `idoneidad_minima` para un puesto:** el puesto queda vacante y los colonos con `sin_encaje` (regla 17). Con los valores propuestos, solo pasa con atributos casi en el mínimo.
4. **Dos colonos con la misma idoneidad para un puesto:** gana el de menor ID; después, el puesto de menor ID (regla 10). Es determinista.
5. **El algoritmo de cobertura no es óptimo** (es voraz por parejas): puede dejar a un colono en un puesto que no es el mejor global. Es aceptado: es sencillo, determinista y barato, y la estabilidad (regla 11) corrige las diferencias grandes con los días.
6. **El mejor carpintero está en el campo:** se cambia solo si hay una vacante en carpintería, lleva el tiempo mínimo y la mejora supera el umbral; el puesto que deja lo cubre un libre. No se desaloja a quien está en carpintería (pregunta 8, decidida).
7. **Un colono con puesto en proceso Detenido por el productor** (sin hueco, por ejemplo): conserva el puesto; el proceso lo decide (zonas, regla 7). Trabajo no lo reasigna por eso.
8. **Si un proceso deja de ser operativo** (se desmantela su ancla): sus puestos se retiran y sus ocupantes, en ese paso, quedan libres y cubren otros puestos (regla 12).
9. **Cambio de prioridad de un proceso o de una obra:** actúa en el paso siguiente sobre el reparto (regla 4) y sobre el orden de cobertura. Los colonos que ya trabajan solo se mueven en la reevaluación diaria si el nivel del destino es mayor y han cumplido el tiempo mínimo. Es una condición, no una orden: el cambio no cancela el trabajo en curso.
10. **La obra termina o se cancela con colonos dentro:** sus puestos desaparecen (regla 6); los colonos quedan libres y cubren otros puestos en el mismo paso (obras, regla 8).
11. **Tramo Bajo agua con colonos dentro:** obras los libera en el paso siguiente; trabajo los reasigna (regla 12). El tramo, al salir del agua, vuelve a ser ejecutable y publica sus puestos.
12. **Los puestos de una zona con el edificio en desmantelamiento:** siguen existiendo hasta que termina (zonas, caso de obras 10); entonces desaparecen (regla 6). Si es el edificio de trabajadores, baja el aforo (regla 25) y los genéricos pierden puesto primero por número de orden (regla 6).
13. **El colono muere o deja de ser asignable a mitad del día:** pierde el puesto en el mismo paso. Si muere, sus horas de hoy se **descartan** (decisión del usuario, 2026-11-27, pregunta 3): no se entregan a atributos en el cierre. Si solo deja de ser asignable (y sigue vivo), sus horas de hoy sí se entregan: practicó de verdad.
14. **Un colono nace:** no tiene puesto hasta que ciclo de vida diga que puede trabajar; entonces es libre. Sus primeras horas son su primera práctica (atributos, regla 4).
15. **Partida sin colonos asignables** (extinción): las obras y las zonas se quedan paradas; trabajo no hace nada ni avisa (obras, caso 16).
16. **Se guarda y se carga a media jornada:** las asignaciones, los días en puesto, los motivos y las horas de hoy se restauran (obras, caso 15); la intención de ir se emite en el primer paso. También se restauran las fijaciones, los cupos, las exclusiones y las asignaciones de zonas de explotación a edificios (regla 31 a 33); el aforo, los genéricos y la capacidad **se recalculan** al leerse y no se guardan, salvo el contenido de cada zona de explotación, que se fija al empezar cada franja (zonas, M11).

**Horas y rendimiento**
17. **Un colono atiende una necesidad urgente en pleno trabajo:** no suma horas durante el servicio y el camino; vuelve y las suma de nuevo; conserva el puesto (necesidades, reglas 11 y 28). El proceso o el tramo recibe menos horas, sin más.
18. **Descanso agotado:** no suma horas, deja de estar disponible y duerme en su hogar (necesidades, regla 18); conserva el puesto.
19. **Un colono llega tarde al sitio** (su puesto está lejos): las horas que tarda en llegar no cuentan; el descanso que se pierde por llegar tarde a casa es de necesidades. La distancia entre casa y puesto cuesta horas y descanso: el jugador la mejora con caminos o viviendas (necesidades, Fantasía). Con las zonas de explotación lejos de su edificio, el viaje también cuesta horas y la comida de la jornada obliga a volver al edificio de trabajadores (riesgo R5 de la propuesta).
20. **Dos puestos el mismo día** (un cambio forzado a mitad de día): trabaja en los dos; trabajo entrega dos entradas, ordenadas por ID de categoría; atributos las suma (atributos, caso 6).
21. **Rotación para evitar el desuso:** no hay incentivo ni regla que lo permita: el cálculo no lee el desuso y los cambios exigen mejora y tiempo (regla 11). Es criterio de aceptación (CA-31).
22. **Eficiencia 0:** posible solo con un factor de mod cuyo mínimo sea 0 (no con los valores propuestos). El colono ocupa el puesto sin aportar; la validación rechaza `modificador_min` = 0 (Parámetros).
23. **Si un mod cambia categorías, atributos o tipos de puesto:** las asignaciones guardadas con un puesto desconocido quedan libres en el primer paso (lo decide el ADR de guardado y mods).
24. **Si cambian las franjas de trabajo** (mod, solo partidas nuevas): las horas siguen siendo las de las franjas vigentes (necesidades, caso 15). **Si un edificio cambia su jornada** (O12): rige desde el primer paso del día siguiente; ese día, sus colonos conservan la jornada anterior y no se parte ninguna franja (regla 35). Una jornada que `data/` no permite se rechaza al validar.
25. **Pausa y velocidad:** no cambian el resultado (`partida/tiempo`, regla 10).
26. **Un colono en ocio:** no suma horas ni práctica; conserva el puesto; **no cambia de puesto** (regla 11); lo gestiona `colonos/ocio` (en el MVP pasea, siempre, con la caseta de su puesto como punto de vuelta, hasta que debe cubrir una necesidad o cumplir su trabajo: regla 14); come en el edificio de trabajadores de su zona en la jornada como cualquier colono con puesto (necesidades, regla 12 propuesta). Trabajo solo publica que está en ocio, su causa y cuándo debe volver.

**Aforo, genéricos y zonas de explotación** (modelo de trabajo)
27. **Zona urbana sin zona de explotación asignada a ninguno de sus edificios de trabajadores:** sus genéricos están en **ocio** y conservan el puesto; el panel y el aviso de estado (un tipo, dos motivos, agrupado por día) lo dicen (reglas 14 y 24). Al asignarle una zona de explotación con capacidad, vuelven a trabajar en ese mismo paso.
28. **Zona de explotación agotada** (contenido 0: todo en rebrote, sin fruta fuera de ventana): `cap(x) = 0`; los genéricos pasan a ocio sin desasignarse. Como el contenido se fija por franja (zonas, M11), el cambio llega con la franja siguiente.
29. **Aforo escaso y genéricos:** con tres talleres de 4 puestos en una zona de aforo 10 y todo en nivel normal, los procesos se llevan 9 y queda 1 genérico (F7); si la explotación es de nivel alto, los genéricos se llevan el aforo y los talleres no tienen puestos.
30. **Un serrador apto aparece cuando todos los puestos de proceso estaban vacantes:** sube `proceso_ocupados` y baja `G(u)` en 1; pierde su puesto el genérico de mayor número de orden (cambio forzado, regla 12) y cubre otro puesto el mismo paso. Es el vaivén de la propuesta (R4); se mide en el soak (cambios forzados por colono y año).
31. **Un edificio de proceso solo, sin edificio de trabajadores:** estado *Sin aforo*; no emplea a nadie. **Un edificio de proceso de otro dominio:** se permite y descuenta del aforo (regla 28).
32. **Zona urbana sin dominio con edificio de trabajadores:** da aforo solo a los puestos de proceso; G = 0 (regla 28).
33. **Cambio de dominio con trabajadores:** los genéricos pierden el puesto en ese paso y las zonas de explotación incompatibles se desasignan (regla 28).
34. **El aforo del campamento baja a 0** al terminar las casetas (F8): sus genéricos pierden el puesto por orden y cubren puestos de las zonas nuevas el mismo paso; si no hay puestos, quedan libres y pasean como ocio general (regla 14). Si una caseta se anega, el campamento recupera plazas y vuelve a emplear mientras dure.
35. **Colono fijado en un destino que desaparece:** la fijación se borra y vuelve a la asignación automática en ese paso. **Fijado que enferma:** conserva la fijación (regla 12).
36. **Aforo o capacidad bajan por debajo de los fijados:** los que no caben quedan «fijados, sin plaza», empezando por el último fijado, libres para lo automático; vuelven solos cuando hay plaza (regla 12).
37. **Cupo mayor que lo posible:** se recorta sin borrar el valor y se aplica entero cuando es posible (regla 33). **Cupo de 0** a un edificio de proceso: sus puestos de proceso quedan vacíos y el aforo vuelve a los genéricos (F7). **El mínimo de 1 genérico también rige con lo manual** (Q8): un cupo que lo rompería se recorta sin borrar el valor, y el último fijado en un edificio de proceso que lo rompería queda «fijado, sin plaza».
38. **Colono quitado a mano:** la exclusión dura hasta que el jugador la quite (regla 32); si el destino queda sin candidatos por exclusiones, queda vacante.
39. **Fijar a un joven en un puesto de aprendiz:** no se puede: los fijados no ocupan puestos de aprendiz ni se gradúan (regla 13). Un fijado en un puesto normal sigue fijado al llegar a `habilidad_graduacion`.
40. **Constructores sin obras** (o logística sin acarreo): sus genéricos están en ocio, no se redistribuyen (regla 29). Con un campamento con aforo, este también construye mientras lo tenga.
41. **Dos zonas de explotación no se solapan** (decisión del usuario, 2026-11-27): no hay conflicto de celdas entre ellas; una explotación sobre celdas de edificios o pilas no cuenta esas celdas mientras estén ocupadas (zonas, M3).

**Jornada por edificio** (O12)
42. **Jornadas distintas en una misma zona urbana** (dos edificios con jornada diferente, o un edificio de proceso de jornada corta en una zona de jornada larga): cada puesto de proceso tiene la jornada de su edificio; los genéricos, la de su zona urbana (`[PREGUNTA 18]`). Un colono que cambia de puesto (voluntario, 00:00) estrena la jornada de su puesto nuevo en ese mismo paso; uno forzado a media jornada, al día siguiente (regla 35). No hay reglas de aforo por jornada: el aforo y los puestos no dependen de las horas.
43. **Jornada corta y práctica:** menos horas de puesto son menos horas de práctica (regla 18) y menos horas efectivas (F3), a la misma eficiencia. Es el coste de ganar tiempo libre (D31): lo ve el jugador en la producción, no en un aviso.
44. **Un puesto de obra o de acarreo** no tiene jornada de edificio: el colono que lo ocupa conserva la jornada de su día (regla 35); si es genérico de una zona de construcción, la de su zona urbana.
45. **El genérico en ocio laboral y la jornada:** su ocio ocurre en las franjas `trabajo` de su propia jornada; fuera de ellas es tiempo libre normal, sin distinción. No cambia de puesto por la jornada de otro edificio (regla 14).


**Economía** (fuentes y sumideros)
- **Trabajo no es fuente ni sumidero de recursos.** Crea **horas efectivas** (no es un recurso) y práctica. Su salida es la eficiencia y, con ella, cuánto producen la colonia y las obras.
- **Estrategias que se miran:**
  - *Muchos edificios grandes «por si acaso»:* plazas vacías sin coste de trabajo, pero cada edificio cuesta su obra (zonas, Economía).
  - *Prioridad alta en todo:* no cambia nada, porque es un orden relativo (regla 5).
  - *Cambiar prioridades cada día para mover colonos:* el tiempo mínimo y el umbral (regla 11) frenan el vaivén; cada cambio de puesto es un día sin práctica de oficio y sin producción mientras el colono se desplaza.
  - *El maestro que nunca deja su puesto:* es el bucle intencionado de atributos (caso 20); lo frenan los aprendices (regla 13) y la vejez.
  - *Aforo grande «por si acaso»:* sin zonas de explotación, los genéricos están en ocio sin producir; el campamento pierde aforo al crecer las zonas con dominio (F8), así que no hay refugio permanente.
  - *Fijar a todos a mano:* funciona, pero es opcional y no rinde más que el reparto automático (misma eficiencia); el riesgo (R1 de la propuesta: que lo manual se vuelva lo eficaz) se vigila en el playtest, y una colonia sin ningún ajuste manual debe funcionar.
  - *Todos a las obras y nadie al campo:* con el mismo nivel decide el encaje y puede dejar sin cubrir un proceso crítico (pregunta 1, decidida: decide el encaje); la palanca del jugador es la prioridad del proceso (regla 5), no una orden.
- **Métricas de salud para el soak:** por día, colonos con puesto, libres y no asignables; puestos de zona y de obra vacantes y ocupados; eficiencia media por categoría (y mínima, máxima); horas trabajadas por día, por categoría y por jornada (O12); colonos libres y genéricos en ocio paseando; cambios voluntarios y forzados por colono y año (objetivo: los voluntarios, cercanos a 0 en una colonia estable); colonos con `sin_encaje`; **genéricos trabajando, en ocio y fijados; cambios forzados por aforo o capacidad por colono y año; aforo del campamento por día**; hash de asignaciones (con fijaciones, cupos y exclusiones) idéntico entre dos ejecuciones.

## Dependencias
**Trabajo depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| produccion/zonas (aprobada; modelo de trabajo pendiente de propagar) | Fuerte | Aforo por zona urbana y por campamento, puestos de proceso, dominio, zonas de explotación (capacidad, nivel, asignación a edificios) y procesos operativos con su estado | Mientras no se propague, el arnés fija esos datos |
| construccion/edificios (borrador) | Débil | Edificio de trabajadores funcional; edificio de proceso y sus puestos | Datos de prueba |
| construccion/obras (aprobada) | Fuerte | Puestos de obra | — |
| colonos/atributos-y-habilidades (aprobada) | Fuerte | Valores efectivos, habilidad, listas de atributos practicables y categorías | — |
| colonos/necesidades (aprobada) | Fuerte | Franjas de trabajo, disponibilidad, rendimiento por carencia | — |
| partida/tiempo (aprobada) | Fuerte | Fases del paso, comandos, día de juego | — |
| colonos/ciclo-de-vida | Fuerte (quién puede trabajar) | Si el colono puede trabajar; modificador de edad de trabajo | Provisional: puede trabajar = vivo y con 16 años o más; modificador 1 |
| colonos/transporte | Fuerte | En el sitio por paso; ir al sitio | Provisional: el colono llega al sitio en el mismo paso en que se le manda (arnés) |
| produccion/recoleccion, produccion/procesos-y-subproductos | Fuerte | Categoría, atributos, sitio, demanda y prioridad de cada proceso; recepción de horas efectivas | Procesos de prueba |
| colonos/animo, produccion/herramientas, construccion/edificios | Débil | Modificadores de eficiencia | Valen 1 |
| partida/inicio-y-fin (borrador) | Fuerte | El campamento como zona urbana implícita y su `aforo_inicial_campamento` | Provisional: 12 (P) |
| logistica/transporte (sin especificación) | Fuerte | Puestos de acarreo de los porteadores | Provisional: ninguno (los genéricos de logística quedan en ocio) |
| interfaz/avisos (aprobada) | Débil | Un aviso de estado, con dos motivos (sin zona de explotación, agotada), informativo, sin pausa, agrupado por día | Propuesta (regla 24) |
| colonos/ocio (borrador) | Débil | Trabajo publica qué colonos están en ocio, su causa, cuándo deben volver y la jornada de su puesto; ocio decide qué hacen (en el MVP, pasear, con la caseta como punto de vuelta) | Provisional: el colono en ocio no hace nada especial (arnés) |
| interfaz/capas-de-informacion | Débil | Presenta los datos | — |

**Dependen de trabajo:**

| Sistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/atributos-y-habilidades | Fuerte | Horas por (categoría, principal, secundario) al cierre | Sí (contrato provisional, ahora confirmado) |
| construccion/obras | Fuerte | Asignación, horas en el sitio, eficiencia | Sí (regla 4) |
| produccion/zonas | Fuerte | Quién ocupa cada puesto; reparto del aforo, de genéricos y entre procesos; asignación manual | Sí (regla 8; reglas 13 a 16 de la propuesta, pendientes de propagar) |
| construccion/edificios, produccion/recoleccion, produccion/mineria | Fuerte | Aforo y puestos de proceso por edificio; genéricos de los procesos de explotación; constructores | Lo listarán al propagar el modelo |
| colonos/necesidades | Fuerte | Qué colonos tienen puesto y su sitio; horas trabajadas | Sí (requisitos A) |
| colonos/transporte | Fuerte | Destino y motivo de ir al puesto | Tendrá que listarlo |
| produccion/recoleccion, produccion/procesos-y-subproductos, agricultura/* | Fuerte | Horas efectivas | Tendrán que listarlo |
| colonos/animo, produccion/herramientas | Débil | Publican un modificador; leen la eficiencia | Tendrán que listarlo |
| progresion/investigacion | Fuerte | Puestos de investigación, cuando existan | Tendrá que listarlo |

## Parámetros (van a data/)
La carpeta o el fichero concreto los fija el ADR del esquema de datos. Todos los valores son propuestas (P).

**Validación al arrancar** (se rechaza, no se recorta, con un mensaje que nombra el parámetro): `peso_habilidad` + `peso_principal` + `peso_secundario` = 1 y `peso_habilidad` ≥ `peso_principal` ≥ `peso_secundario`; `modificador_min` > 0; `modificador_min` ≤ 1 ≤ `modificador_max`; `eficiencia_max` ≥ 1; cada puesto declarado (de zona, de obra o de un mod) con una categoría que existe, un atributo principal practicable (atributos, `practicable`), un secundario distinto y practicable (o ninguno) y un sitio; `fraccion_plazas_aprendiz` entre 0 y 0,5; `habilidad_graduacion` > 0. **Aviso**, no error: una categoría con ningún puesto declarado.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `peso_habilidad` | 0,60 | 0,34–0,80 | Los atributos no importan: se asigna solo por habilidad | La experiencia no pesa: el maestro pierde puestos (rompe atributos, req. 1) | F1; atributos F4 |
| `peso_principal` | 0,25 | 0,10–0,40 | El atributo domina | El atributo no cuenta | F1 |
| `peso_secundario` | 0,15 | 0–0,30 | El secundario pesa como el principal | Sin efecto del secundario | F1 |
| `calidad_referencia` | 50 | 30–70 | Todos arrancan por debajo de 1: obras muy lentas | Todos por encima de 1: obras muy rápidas | F1; `horas_*` de terraformación y caminos |
| `eficiencia_max` | 3 | 1,5–5 | Un colono con muchos modificadores rinde más que una brigada | Los maestros no se distinguen | F2 |
| `modificador_min`, `modificador_max` | 0,5 y 1,5 | 0,3–0,9 y 1,1–2 | Un modificador domina la eficiencia | Los modificadores no se notan | F2 |
| `idoneidad_minima` | 0,1 | 0–0,5 | Hay colonos que nunca encuentran puesto | Se asigna a quien no aporta | Regla 9; atributos, caso 10 |
| `umbral_mejora_frac` | 0,25 | 0,1–0,6 | Nadie cambia nunca por encaje | Vaivén de puestos | Regla 11 |
| `dias_minimos_en_puesto` | 15 (días de juego, una estación) | 5–60 | Los cambios por prioridad tardan demasiado | Cambios constantes | Regla 11 |
| `fraccion_plazas_aprendiz` | 0,25 | 0–0,5 | La colonia pierde mucha producción por formar | Los jóvenes no entran en oficios con maestro | Regla 13; ciclo de vida |
| `habilidad_graduacion` | 40 | 20–70 | El aprendiz ocupa el puesto demasiado tiempo | Los aprendices se gradúan sin saber | Regla 13; atributos F4 |
| `niveles_de_prioridad` | 3 (baja, normal, alta) | — | Microgestión (obras ya fija 3) | — | Regla 5; obras regla 9; zonas regla 7 |

**Validación de la jornada** (regla 35): la jornada de cada edificio es una de las permitidas; sus horas de trabajo están entre el mínimo y el máximo de `data/` (P: 4 y 8 h en el MVP); no se solapa con la noche ni con las franjas de comida; la jornada por defecto es una de las permitidas. Se rechaza, no se recorta.

**De otros (se enlazan y no se duplican):** la **jornada por defecto**, las **jornadas permitidas** y sus límites (de necesidades y tiempo; otra sesión), `jornada_referencia_h`, las franjas de trabajo y los umbrales de carencia (necesidades); `factor_calendario` (tiempo); `tasa_habilidad_por_anio`, `factor_int_min`, `factor_int_rango` y `edad_aprendizaje_pleno_anios` (atributos); `m2_por_plaza`, `m2_por_trabajador` por tipo de explotación, `recolectores_por_planta`, la lista de dominios y tipos de explotación y los `puestos_proceso` por tipo de edificio (zonas, M25); `aforo_inicial_campamento` (inicio y fin; P: 12); `m2_por_colono_en_obra` y la tabla `tipos_de_tramo` (obras). Trabajo no añade ningún número de diseño nuevo para el modelo de zonas: el mínimo de 1 genérico y los niveles de prioridad son los de la decisión del usuario y de `niveles_de_prioridad`.

**Para el modder:** puede declarar puestos nuevos (categoría, atributos, sitio) con sus procesos o tipos de tramo, dominios y tipos de explotación, y ajustar los pesos y umbrales. Un mod de código **envía los mismos comandos que el jugador**, incluidos los de asignación manual (reglas 31 a 33): no escribe el estado directamente.

## Requisitos visuales y sonoros
- **El trabajo se ve en el mundo, no en un panel** (principio transversal). Un colono con puesto va a su sitio y trabaja con una animación cuya **cadencia sigue la eficiencia** (requisito 6 de atributos): el aprendiz y el maestro se distinguen a la distancia normal de cámara. Un colono sin puesto pasea en horas de trabajo (ocio general). Un genérico en ocio pasea junto a su caseta. Colonos de edificios con jornada distinta salen y entran del trabajo a horas distintas. Un colono que atiende una necesidad va y vuelve (necesidades).
- **Sin marca persistente de «puesto»** sobre el colono ni sobre el edificio: el estado se ve en quién trabaja dónde. La marca «sin colonos» de una obra es de obras.
- **Greybox:** colonos con la animación de trabajo y de estar parado; sin assets propios.
- **Presupuesto:** cientos de colonos con asignación y eficiencia sin caída de rendimiento (ver «Pendiente de arquitectura»).
- **Sonido:** ninguno propio; el de herramientas y del trabajo es de los procesos y de obras.

## Requisitos de interfaz
Casi todo es consulta. Las **únicas acciones** del jugador en este sistema son opcionales: la asignación manual (cupos, colonos fijados, exclusiones; reglas 31 a 33) y la **jornada del edificio** (regla 35: elegir entre las jornadas permitidas, en el panel del edificio, con la hora en que rige), en una sección **plegada** de los paneles y en la ficha del colono («fijar aquí», «quitar»). Nunca hacen falta para que la colonia funcione (regla 23). El panel concreto (decidido: dos paneles, pregunta 8 de la propuesta, recomendada) lo especifica el ux-designer.
- **Panel del colono** (de `interfaz/capas-de-informacion`; datos de trabajo): puesto actual (origen, categoría, sitio), **motivo** de la asignación o la razón de no tener puesto (regla 17), días en el puesto, idoneidad y eficiencia con el desglose de F2 (cada factor con su causa en texto: «sed ×0,6»; nunca solo color), horas de hoy y la **jornada de su puesto** (sus horas de trabajo y su tiempo libre, en texto).
- **Panel de zona urbana** (de `produccion/zonas`, regla 12): su dominio, el **aforo** y su desglose (puestos de proceso ocupados, genéricos trabajando por zona de explotación, genéricos en ocio), sus zonas de explotación asignadas, **quién ocupa cada puesto** con su habilidad en la categoría (el dato es de atributos) y, plegada, la asignación manual.
- **Panel de zona de explotación:** tipo, prioridad, capacidad con sus dos límites (tamaño y contenido), edificios asignados, trabajadores de cada uno y el reparto entre procesos con su demanda; asignación manual plegada.
- **Lista de colonos:** columna de puesto (origen y categoría) ordenable y filtrable; «sin puesto», «en ocio», «fijado» y «fijado, sin plaza» como valores. Sirve para preguntar («¿quién no tiene puesto?»); asignar es opcional y va en el panel de zona o en la ficha del colono.
- **Estado, no aviso:** colonos en casa a media mañana (aforo que sobra o falta de explotación), un soto sin hachas (capacidad 0) y una caseta vacía a mediodía se leen en el mundo y en los paneles; el único aviso es el de la regla 24.
- **Resumen de la colonia:** colonos con puesto, libres y no asignables; puestos vacantes. Son estados, nunca predicciones (principio transversal).
- **Ficha de obra:** colonos asignados por tramo (obras; el dato es de trabajo).

📌 Interfaz: el ux-designer debe especificar estos paneles en `docs/10-sistemas/interfaz/` junto con el panel del colono de atributos y necesidades, antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| produccion/zonas | Reglas 7 y 8 (procesos operativos, plazas, reparto, «plaza» vs «puesto»), regla 12 (panel), F1 y F2 | Reglas 1, 3 a 6; Interacción |
| produccion/zonas/propuesta-modelo-de-trabajo.md | Decisiones del usuario (2026-11-27); M1 a M25; FM1 a FM6; §5 (impacto en este borrador) | Reglas 3 a 5, 14, 23 a 34; F5, F7, F8 |
| colonos/necesidades | Regla 12 (propuesta 4.2): comedor de la jornada en el edificio de trabajadores; trabajo publica la zona urbana del puesto y su sitio | Reglas 15 y 17 |
| construccion/obras | Regla 2 (orden de cola), regla 4 (contrato), regla 6 y tabla de tipos de tramo, regla 9 (prioridad), reglas 7 y 8 (agua, cancelar), casos 15, 16 y 19, F2 | Reglas 2, 5, 6, 9, 12 |
| colonos/atributos-y-habilidades | Reglas 5, 8, 9, 11 y 12; F1, F4 y F6; casos 5, 6, 9 y 10; requisitos 1 a 6 y 10; preguntas 2, 3 y 4 | Reglas 8, 11, 13, 17, 18; F1, F6; Contratos |
| colonos/necesidades | Reglas 5, 7, 9, 11, 17, 18, 28; F3; requisitos A1 a A4b | Reglas 15, 16, 20, 21 |
| partida/tiempo | Reglas 4, 10 y 12 (fases, comandos, contador); regla 6 (franjas) | Regla 21 |
| docs/00-vision/borradores/zone-system.md | Capacidad, distribución interna, asignación | Origen; Reglas 3 a 4 |
| docs/00-vision/borradores/colonist-attributes.md | Puestos y atributos, fórmula de eficiencia | Origen; F1 |

## Pendiente de arquitectura (→ ADR)
- **Coste de la asignación a escala.** Cobertura voraz por parejas (F4) con cientos de colonos y miles de puestos (las obras publican plazas por tramo): cómo evitar recorrer todas las parejas en cada paso (clases de puestos intercambiables, cola de obras, solo el primer tramo ejecutable, caché de idoneidad por categoría que se invalide al cerrar el día). Un caché solo vale si da exactamente lo mismo que evaluar al momento (atributos, ADR 3).
- **Aritmética exacta** de las horas del día y de la eficiencia (suma de horas fraccionarias en pasos de 60 s a lo largo de años; el avance de obras exige unidades exactas: obras, caso 13) y de `⌊n × fraccion⌋`.
- **Orden de los procesos de la fase 2 y de la fase 3** entre sistemas de colonos (necesidades, transporte, trabajo, obras, procesos; trabajo antes que atributos y ciclo de vida) y quién publica qué en cada punto.
- **Representación** de puestos (retirada, identidad estable entre pasos, numeración), de la asignación y de las horas de hoy en el ECS; guardado de asignaciones y horas; mods que cambian puestos.
- **Contrato con transporte**: cómo se sabe que el colono está «en el sitio» en cada paso y cómo se encadena con los servicios de necesidades.
- **Coste de FM5/F5a y F7:** recorren pares (edificio, zona de explotación) por rondas; con cientos de zonas sigue siendo barato si no se recalculan capacidades cada paso (el contenido se fija por franja). Aforo, genéricos y capacidad se calculan al leerse y no se guardan.
- **Guardado** de fijaciones, cupos y exclusiones con identificadores estables de colono y de destino, y de las asignaciones de zonas de explotación a edificios.
- **Orden de la fase 2** (reglas 21 y 34) dentro del ADR del orden de procesos.

## Preguntas abiertas
Las **once** primeras están **decididas** (2026-11-27, la opción recomendada en cada una; se conservan las opciones como registro) y **siguen en pie** salvo donde la revisión del modelo de trabajo las cambia (ver «Revisión del 2026-11-27» al principio). Las **decisiones del modelo de trabajo** (las 19 de la propuesta, con las recomendadas salvo las 7, 10, 12, 13 y 14) están aplicadas en las reglas 3 a 5, 13, 14, 23 a 34: entre ellas, 1 a, 2 b, 3 b, 4 b, 5 a, 6 a, 8 a, 9 a, 11 a, 15 a, 16 a, 17 a, 18 b y 19 a (zonas: ver la propuesta). Las preguntas 12 a 17, de este borrador, quedaron **decididas el 2026-11-28** (segunda ronda del usuario: Q1, Q5, Q6, Q7, Q4 y Q8); tras la **ronda sobre ocio del 2026-11-28** (jornada por edificio, O12) queda **una `[PREGUNTA]` abierta**: la **18** (jornada de los genéricos).

1. **Decidido por el usuario (2026-11-27): (a), decide el encaje. Obras y zonas en el mismo nivel de prioridad (regla 10).** Cuando un puesto de obra y uno de zona compiten por el mismo colono libre y tienen el mismo nivel de prioridad:
   - (a) **Decide el encaje** (idoneidad): el colono va al puesto donde más rinde. *Recomendada*: es la lectura literal de §6 («al puesto que mejor encaja»); el jugador tiene la prioridad como palanca. Riesgo: una obra grande puede vaciar la huerta; la defensa es poner «alta» al proceso crítico.
   - (b) Intercalar zona y obra, uno de cada, empezando por zona.
   - (c) Una cuota fija de colonos para obras (`cuota_obras_frac`), el resto para zonas.
   - Resuelve la pregunta 1 de obras (su contrato).
2. **Decidido por el usuario (2026-11-27): (a), fracción de puestos de aprendiz. Aprendices (regla 13; pregunta 4 de atributos).** Cómo entran los jóvenes en un oficio donde ya hay un maestro:
   - (a) **Una fracción de los puestos de cada proceso (`fraccion_plazas_aprendiz` = 0,25) son de aprendiz**, cubiertos por potencial; el aprendiz sale al llegar a `habilidad_graduacion`. *Recomendada*: política automática global de `data/`; da relevo sin orden por colono. Coste: una cuarta parte de los puestos se cubre con menor rendimiento.
   - (b) Sin mecanismo: el relevo solo llega por vacantes (muerte o vejez), como en el bucle del maestro de atributos (caso 20).
   - (c) Una política por zona que elige el jugador (0 %, 25 %, 50 % de aprendices).
3. **Decidido por el usuario (2026-11-27): orden trabajo → atributos → ciclo de vida → necesidades y (a), las horas del día de la muerte se descartan. Orden del paso diario en la fase 3 y subcasos (regla 18; pregunta 3 de atributos).** Orden: **trabajo cierra las horas → atributos las aplica → ciclo de vida (nacimientos y muertes) → necesidades (plazas)**. Sobre las horas del día de un colono que muere antes del cierre (la muerte se aplica en la fase 1 de un paso; atributos congela al Fallecido):
   - (a) **Se descartan** (a lo sumo un día de práctica; no cambia atributos). *Recomendada*.
   - (b) Se aplican en su último cierre (obliga a atributos a procesar a un Fallecido: cambio en un documento aprobado).
   Y quién escribe los innatos del recién nacido (atributos o ciclo de vida) queda para esos dos sistemas.
4. **Decidido por el usuario (2026-11-27): (a), mantener 50. Referencia de la eficiencia (F1).** Con `calidad_referencia` = 50 un novato (habilidad 0, atributos 50) rinde 0,40 y un maestro, 1,6:
   - (a) **Mantener 50**: la maestría se nota y las horas de obras y procesos se calibran en el soak para un arranque de 0,4 a 0,6. *Recomendada*.
   - (b) Bajar a 20 (el novato rinde 1,0 y el maestro 4,0, mucho más que `eficiencia_max`).
   - (c) Bajar el peso de la habilidad (por ejemplo 0,40 / 0,35 / 0,25): el novato rinde 0,53 y la maestría pesa menos.
5. **Decidido por el usuario (2026-11-27): (a), niveles y rondas. Reparto de plazas entre procesos de una zona (regla 4, F5).** Zonas deja el reparto a trabajo «según prioridades y cuellos de botella»:
   - (a) **Por niveles de prioridad y rondas entre procesos del mismo nivel**, con la demanda que declara cada proceso. *Recomendada*: sin deslizadores, determinista y simple.
   - (b) Proporcional a la demanda de cada proceso.
   - (c) Trabajo calcula el cuello de botella leyendo existencias (más acoplado a procesos).
6. **Decidido por el usuario (2026-11-27): (a), estricta por niveles. Prioridad estricta o ponderada (regla 5).**
   - (a) **Estricta por niveles**: alta siempre antes que normal, y normal antes que baja. *Recomendada*: predecible y fácil de leer.
   - (b) Ponderada: la prioridad multiplica la idoneidad (por ejemplo ×1,5 alta, ×0,5 baja) y a veces gana el encaje.
7. **Decidido por el usuario (2026-11-27): (a), ningún aviso. Aviso de paro (regla 24).** ¿Un aviso informativo «hay colonos sin puesto»?
   - (a) **Ninguno**: se ve en el mundo y en el resumen. *Recomendada* (zonas ya dijo que las plazas vacías no avisan).
   - (b) Un aviso informativo con el número de colonos libres.
8. **Decidido por el usuario (2026-11-27): (a), no se desaloja. Desalojar a un colono peor (regla 11).** ¿Puede un colono mucho más apto sustituir a otro en un puesto ocupado?
   - (a) **No**: solo se cambia a puestos vacantes. *Recomendada*: estabilidad; cada cambio es un solo movimiento.
   - (b) Sí, con el umbral y el tiempo mínimo, intercambiando a los dos.
9. **Decidido por el usuario (2026-11-27): (a), se mueven en la reevaluación diaria. Cambio por prioridad de quienes ya trabajan (regla 11).** Si el jugador sube la prioridad de un proceso o de una obra:
   - (a) **Se mueven colonos de puestos de menor nivel en la reevaluación diaria**, tras el tiempo mínimo. *Recomendada*: la condición se cumple sin esperar a que haya vacantes.
   - (b) Solo se cubren con libres; nadie cambia por prioridad.
10. **Decidido por el usuario (2026-11-27): (a), 15 días y 0,25. Estabilidad: valores iniciales.** ¿`dias_minimos_en_puesto` = 15 (una estación) y `umbral_mejora_frac` = 0,25?
    - (a) **Esos valores**, calibrados con el soak. *Recomendada*.
    - (b) Más largos (30 días y 0,5): más estabilidad, menos reacción.
11. **Decidido por el usuario (2026-11-27): (a), el proceso declara el sitio. «En el sitio» de un puesto de zona (regla 15).** Dónde debe estar un colono para sumar horas:
    - (a) **El proceso declara el sitio** (su edificio o su área de recolección); trabajo lo pide a recolección y procesos. *Recomendada*: coherente con zonas (el ancla del proceso).
    - (b) Cualquier celda de la zona del puesto.
    - Es un requisito a `produccion/recoleccion` y `produccion/procesos-y-subproductos`. **Ajuste del modelo de trabajo:** el sitio de un genérico es su zona de explotación (regla 15).
12. **Decidido por el usuario (2026-11-28, Q1): los genéricos solo hacen la tarea genérica de su dominio, en las zonas de explotación asignadas; no se reparten entre edificios ni llenan los edificios de proceso, que solo tienen sus puestos específicos. Sustituye a las tres opciones: no hay reparto de genéricos por edificio; `G(u)` es de la zona urbana (reglas 26 y 27; F5a).** Pregunta original: ¿cómo se reparten los genéricos de una zona urbana entre sus edificios de trabajadores? Una zona de explotación se asigna **a edificios de trabajadores** (decisión del usuario, 2026-11-27, pregunta 12), pero el aforo, los puestos de proceso y los genéricos son de la **zona urbana** (FM1 y FM3 de la propuesta); hay que decir cuántos genéricos «pertenecen» a cada edificio.
    - **(a, recomendada) Por rondas, hasta el aforo de cada edificio:** `G(u)` se reparte de uno en uno entre los edificios de trabajadores de *u* por ID, sin pasar el aforo de cada uno (FM1); los fijados se imputan al primer edificio con plaza (regla 31). Es determinista y sencillo; el efecto es repartir parejo.
    - (b) **Proporcional al aforo** de cada edificio, con redondeo por ID. Más fiel a «un edificio grande, más gente», pero con redondeos que mover.
    - (c) Los puestos de proceso **se descuentan de un edificio concreto** (el más cercano al proceso, o el de menor ID), y el resto de cada edificio son sus genéricos. Más físico, pero rompe «aforo de la zona» (M5 y FM3 son por zona).
13. **Decidido por el usuario (2026-11-28, Q5): en ocio el colono queda a cargo del sistema nuevo `colonos/ocio`; en el MVP pasea hasta que tiene que cubrir una necesidad o cumplir su trabajo; trabajo solo publica que está en ocio y cuándo debe volver. Sustituye a las tres opciones (regla 14; caso 26).** Pregunta original: ¿dónde está un colono en ocio durante las franjas de trabajo?
    - **(a, recomendada) En su hogar**, como un colono sin puesto (necesidades, regla 28, punto 5). No necesita regla nueva en necesidades; el colono sigue comiendo en el edificio de trabajadores a mediodía por tener puesto.
    - (b) En el **edificio de trabajadores** de su zona (su base y su comedor): se ve que la caseta está llena y los genéricos esperan. Hace falta una regla nueva en necesidades (dónde está) y en transporte.
    - (c) Cerca de su zona de explotación, sin trabajar: ruido visual, sin ganancia.
14. **Decidido por el usuario (2026-11-28, Q6): (b), un genérico en ocio no cambia de puesto (regla 11). La opción recomendada (a) queda descartada.** Pregunta original: ¿un genérico en ocio puede cambiar de puesto? Conserva el puesto (decisión del usuario), pero ¿se mueve voluntariamente a una vacante mejor?
    - **(a, recomendada) Sí, con las reglas normales de cambio voluntario**: su puesto cuenta como de nivel **bajo** (no hace nada) y, tras `dias_minimos_en_puesto`, pasa a una vacante de nivel mayor o de mejor encaje. Sigue siendo política, no orden, y evita que un colono apto se pudra en ocio cuando hay trabajo en otra zona.
    - (b) No: solo lo mueven los cambios forzados o el jugador (a mano). Más fiel a «no se desasigna», pero deja colonos parados con trabajo disponible.
    - (c) Sí, sin tiempo mínimo, en cuanto haya vacante: el vaivén lo frena el umbral de mejora (0,25). Reacciona más rápido, con más cambios por año.
15. **Decidido por el usuario (2026-11-28, Q7): (a), hay aprendices entre los genéricos (regla 13).** Pregunta original: ¿hay puestos de aprendiz entre los genéricos? La decisión (los puestos manuales no cuentan) cubre lo manual; falta saber si los genéricos de una zona de explotación tienen puestos de aprendiz.
    - **(a, recomendada) Sí**, con `plazas_aprendiz(n)` sobre los puestos automáticos de cada proceso de la zona de explotación (F5b): el oficio pasa de generación en generación también en la tala o la cantera (pilar 5).
    - (b) Solo los puestos de proceso de edificios (serrería, taller). Más simple, pero el relevo del leñador o del minero depende solo de vacantes.
    - (c) Ninguno en el MVP (`fraccion_plazas_aprendiz` = 0 para genéricos). Sin pilar 5 en el trabajo de campo.
16. **Decidido por el usuario (2026-11-28, Q4): un aviso de un tipo con dos motivos (sin zona de explotación, agotada), informativo, sin pausa, agrupado por día (regla 24). Matiza la opción (a): se agrupa por día, no por zona urbana ni por edificio.** Pregunta original: la forma del aviso de edificio sin zona de explotación o agotada.
    - **(a, recomendada) Informativo, sin pausa, agrupado por zona urbana y por día:** `explotacion_sin_zona` y `explotacion_agotada`, uno por edificio de trabajadores, que se emite al **entrar** en el estado (no antes, sin predicción) y vuelve a emitirse solo si el estado se repite tras haberlo salido. Su punto de vista es el edificio.
    - (b) Crítico, con pausa automática: choca con colonias con muchas zonas a 50x.
    - (c) Un solo aviso para todos los edificios de la colonia por día. Menos ruido, pero menos útil.
17. **Decidido por el usuario (2026-11-28, Q8): el mínimo de 1 genérico se respeta también con lo manual; aplicado como la opción (a) (regla 25; F7).** Pregunta original: ¿el mínimo de 1 genérico vale también para lo manual? La decisión «siempre queda como mínimo 1 genérico» no dice si los cupos y los fijados lo respetan.
    - **(a, recomendada) Sí para los cupos** (un cupo de proceso se recorta para dejar 1 genérico, sin borrar el valor) **y para los fijados en un edificio de proceso** (el último fijado queda «fijado, sin plaza»): el mínimo es una decisión del usuario sobre el aforo escaso y no se rompe con lo manual. Un fijado como genérico no choca con él.
    - (b) Sí para el reparto automático, pero **lo manual lo puede dejar en 0** (el jugador decide): máxima libertad, y una zona sin genéricos que se ve en el panel.
    - (c) Solo para el reparto automático y los cupos; los fijados siempre se respetan (la fijación es tuya y puede dejar la zona sin genéricos).
18. **[PREGUNTA 18] ¿Qué jornada tienen los genéricos de una zona urbana?** (regla 35; O12 + Q1). El usuario decidió que el puesto hereda la jornada de su **edificio**, pero los genéricos son de la **zona urbana** y no de un edificio de trabajadores concreto (Q1, confirmado): una zona con varias casetas de jornadas distintas no dice de cuál es cada genérico.
    - **(a, recomendada) La jornada es de la zona urbana:** todos los edificios de trabajadores de una misma zona urbana comparten jornada (se configura en cualquiera de ellos y vale para la zona); los edificios de proceso tienen la suya propia. Coherente con Q1 (sin reparto por edificio), sin colonos con jornadas distintas dentro de un mismo reparto F5a, y fácil de leer en el panel de zona urbana.
    - (b) La del edificio de trabajadores de **menor ID** de la zona urbana (determinista, pero oculto: una caseta manda sobre las demás sin que se vea).
    - (c) La del edificio de trabajadores al que está asignada la zona de explotación en la que trabaja el genérico; si hay varios, la de menor ID. Más «físico», pero rompe Q1 en la práctica: el genérico pasaría a depender de su edificio y F5a tendría que repartir por jornada.
    - Mientras no se decida, el arnés usa la jornada por defecto de la colonia para los genéricos.
