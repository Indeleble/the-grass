---
titulo: Trabajo
sistema: colonos/trabajo
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/zone-system.md
  - docs/00-vision/borradores/colonist-attributes.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - ./pruebas.md
---

# Trabajo

## Resumen
Trabajo une a los colonos con los **puestos**: las plazas de trabajo que dan los edificios de las zonas (`produccion/zonas`) y las plazas de los tramos de obra (`construccion/obras`). Es dueño de tres cosas: **quién ocupa cada puesto** (asignación automática al puesto que mejor encaja, con estabilidad), **cuánto rinde** cada colono en él (una sola fórmula de eficiencia: habilidad, atributos y los modificadores que publican otros sistemas) y **cuántas horas trabaja** (las que pasa en su puesto dentro de las franjas de trabajo, que son las que cuentan como práctica). El jugador no asigna a nadie: crea condiciones (edificios, zonas, prioridades, obras) y ve el resultado en el mundo. La eficiencia y la jornada determinan cuánto produce la colonia y, por tanto, cuánto tiempo libre gana (D31).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `produccion/zonas (aprobada: plazas y procesos operativos), construccion/obras (aprobada: puestos de obra), colonos/atributos-y-habilidades (aprobada: valores y práctica), colonos/necesidades (aprobada: horario, disponibilidad y rendimiento), partida/tiempo (aprobada: fases y comandos); contratos provisionales con colonos/ciclo-de-vida, colonos/transporte, produccion/recoleccion y produccion/procesos-y-subproductos; débiles: colonos/animo, produccion/herramientas, construccion/edificios` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 5. Una comunidad de generaciones; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: valor o propuesta de esta especificación, para calibrar con el soak. **Provisional**: contrato con un sistema sin especificación. `[PREGUNTA]`: sin decidir; se repite en «Preguntas abiertas», con opciones y la recomendada. «(decisión del usuario, fecha)»: ya decidido y aquí no se reabre. Las once preguntas de este borrador se cerraron el 2026-11-27 con la opción recomendada de cada una (ver «Preguntas abiertas»); no queda ninguna `[PREGUNTA]` abierta.

## Origen en la descripción
- §6 Necesidades y trabajo: «trabaja en los puestos que generan las zonas. Se asigna automáticamente al puesto que mejor encaja con sus atributos […]. El jugador no microgestiona colonos individuales».
- §3 Día a día: «Los colonos se asignan a los puestos y ejecutan el trabajo […]. El jugador no mueve recursos a mano».
- §4 Edificios: «El tamaño condiciona la capacidad de trabajo» (la capacidad, en `produccion/zonas`; lo que rinde, aquí).
- D31: ganar tiempo libre es una forma de progreso; una buena gestión reduce las horas necesarias. Este sistema es donde la gestión se convierte en horas.
- §9: sin microgestión de colonos individuales. Pilar 2 (corolario: entre una opción por colono y una política por zona, edificio o prioridad, la política) y pilar 5 (el oficio pasa de generación en generación).
- Mapa de sistemas: fila 11, ciclos 5 (ánimo ↔ trabajo) y 11 (atributos ↔ trabajo); orden de diseño 16.
- Borradores: `zone-system.md` (Capacidad de trabajadores, Distribución interna, Capacidad y eficiencia, asignación), `colonist-attributes.md` (Puestos y atributos, Fórmulas de eficiencia, Rotación). La unificación de las fórmulas de eficiencia es la «C13» de la trazabilidad.

**Lo que no se toma del borrador.**
- «Mandar a un colono a una zona» y cualquier reasignación manual (`colonist-mood.md`, «Intervención directa»): choca con §9 y el pilar 2.
- «Coordinador de zona», «profesor», puestos especializados y la fórmula de «especialización» (`colonist-attributes.md`): las especializaciones están aplazadas (D9). El MVP lleva solo la fórmula de «puesto sin especialización».
- «Forzar a un colono a tareas contrarias a sus atributos» y la aversión al trabajo: es ánimo y está aplazado (D9, D30).
- Sliders de reparto entre procesos de una zona (`zone-system.md`): decisión del usuario del 2026-11-27 en zonas (pregunta 5).

## Visión general
Hay colonos y hay puestos. Cada paso, trabajo mira cuáles de los dos están sin pareja y los junta, siempre de la misma manera: el puesto que más importa primero (prioridad), y dentro de cada nivel de prioridad, la pareja colono-puesto de mayor encaje. Un colono que ya tiene puesto lo conserva: solo lo cambia por su cuenta si la mejora es grande y lleva un tiempo en él; si el puesto desaparece, queda libre y se coloca de inmediato.

Durante las franjas de trabajo del horario (`colonos/necesidades`), el colono va a su puesto y trabaja. Cada hora en el puesto hace dos cosas: **produce** (su eficiencia multiplica las horas que recibe el proceso o la obra) y **enseña** (cuenta como práctica para atributos y habilidad). Son cosas independientes: un novato con eficiencia baja produce poco pero aprende igual.

Trabajo no decide qué se produce ni qué se construye (eso es de procesos, recolección y obras), ni cómo es el colono (atributos), ni cuándo trabaja (necesidades), ni cómo llega al sitio (transporte). Es la capa que decide **quién hace qué** y **cuánto vale su hora**.

**Puesto.** Una plaza concreta de trabajo con: un identificador estable, su origen (una zona y un proceso, o un tramo de obra), su **categoría de habilidad**, su **atributo principal** y su **atributo secundario** (opcional), su **sitio**, su **nivel de prioridad** (baja, normal o alta) y su orden. «Plaza» de `produccion/zonas` y «puesto de obra» de `construccion/obras` son lo mismo desde aquí: puestos (decisión del usuario, 2026-11-27, zonas D12).

## Fantasía del jugador
El jugador no gestiona personas: gestiona **lugares y prioridades**. Sus momentos:

- **El primer día de trabajo (P).** Doce colonos duermen al raso. El jugador delimita una pila y encarga una pequeña obra. A la mañana siguiente, a las 07:30, ve a cuatro colonos ir hacia el sitio y ponerse a trabajar; a los otros ocho, en el campamento, sin nada que hacer. No ha elegido a nadie: los más aptos se han ido solos. Si quiere más gente trabajando, crea condiciones: más obras, un edificio de trabajadores más grande.
- **La carpintera (pilar 5).** Una joven entra a los 16 en el taller de madera. Al principio rinde la mitad que el viejo maestro; a los 40 es la mejor del valle y nadie la mueve del puesto. El jugador no lo planificó: lo permitió dejando el taller abierto años.
- **El relevo.** Muere el viejo cantero. Su puesto queda vacío un día y lo cubre el colono libre que mejor encaja, que rinde menos. La cantera produce menos durante años, hasta que alguien aprende (P2). Se nota en el ritmo de trabajo y en la pila, no en un aviso.
- **La obra urgente.** Una crecida amenaza el camino. El jugador sube la prioridad de esa obra a «alta»: al día siguiente, algunos colonos de la huerta se han ido a ella. No ha dado ninguna orden a ningún colono: ha cambiado una condición.
- **El valle que ahorra horas (D31).** A medida que la colonia mejora (maestros, mejores edificios, herramientas), cada hora rinde más y la jornada se puede acortar. Esa decisión es de ánimo y ocio, no de este sistema, pero parte de aquí.

Lo que nunca debe sentir: tener que arrastrar colonos a puestos, mirar un panel por colono para que funcione, o ver a un colono excelente desperdiciado sin entender por qué. Cada colono dice su puesto y **por qué** está en él (regla 17).

## Diseño detallado
### Reglas

**A. Puestos**
1. **Qué es un puesto.** Un puesto tiene: ID estable; **origen** (zona y proceso, o tramo de obra); **categoría** de habilidad de `colonos/atributos-y-habilidades` (regla 8); **atributo principal** y, si lo hay, **secundario** (practicables, distintos entre sí: atributos, caso 5); **sitio** (las celdas donde hay que estar); **nivel de prioridad** (regla 5); y un **orden** dentro de su origen. Un puesto lo ocupa **como mucho un colono**, y un colono ocupa **como mucho un puesto**.
2. **Puestos de obra** (contrato con `construccion/obras`, regla 4; **confirmado sin cambios**). Obras publica en cada paso un puesto por cada plaza de cada tramo ejecutable, con su categoría y atributos (su tabla `tipos_de_tramo`, que sigue siendo suya), su sitio, el nivel de prioridad de su encargo y su orden. Trabajo asigna colonos y devuelve a obras, por colono asignado, las **horas en el sitio** del paso y su **eficiencia** (F2). Obras no elige colonos. Los tramos de traslado y vaciado no tienen puestos (obras, regla 5).
3. **Puestos de zona** (contrato con `produccion/zonas`, regla 8; **confirmado**). Una zona da `plazas_zona(z)` plazas (zonas, F1), que **no son puestos concretos**. Trabajo las **reparte entre los procesos operativos de la zona** (regla 4) y cada plaza repartida es un puesto con la categoría y los atributos que declara el proceso (zonas, regla 8; atributos, regla 5). Un proceso que no está operativo (zonas, regla 7) no tiene puestos.
4. **Reparto de las plazas de una zona entre sus procesos** (F5; decisión del usuario, 2026-11-27, pregunta 5). Trabajo toma de cada proceso operativo su **nivel de prioridad** (baja, normal, alta: lo define y aplica `produccion/procesos-y-subproductos`, zonas regla 7) y su **demanda**: cuántos colonos puede usar a la vez ahora (la declara el proceso; sin declarar, no hay tope). Se reparten las plazas por niveles, de alta a baja; dentro de un nivel, **por rondas** de un puesto a cada proceso, por orden de ID de proceso, hasta agotar plazas o demanda. Es el «cuello de botella» del borrador (§Distribución interna) en su forma más simple: el reparto sigue la prioridad y la demanda, no un deslizador. Las plazas que sobran porque ningún proceso las pide quedan vacías y no son un fallo.
5. **Prioridad.** Los puestos de obra heredan la prioridad de su encargo (obras, regla 9); los de zona, la del proceso en esa zona (zonas, regla 7). Tres niveles: baja, normal, alta. **El orden entre niveles es estricto** (decisión del usuario, 2026-11-27, pregunta 6): ningún puesto normal se cubre mientras haya un puesto alto vacante que algún colono libre pueda ocupar (regla 9, idoneidad mínima). La prioridad es una condición por obra o por proceso y zona, nunca por colono (pilar 2).
6. **Un puesto retirado** deja de existir cuando su origen lo retira: el edificio se desmantela y termina (zonas, regla 8; obras, regla 10: sigue funcionando hasta que termina), el tramo termina o se cancela, el tramo queda Bajo agua o en pausa por un encargo Bloqueado (obras, reglas 7 y 8), el proceso deja de estar operativo, o el reparto (regla 4) ya no le da ese puesto por haber menos plazas o menos demanda. Si pierde varios, desaparecen **primero los de mayor número de orden** dentro de su proceso o tramo.

**B. Quién ocupa qué: asignación automática**
7. **Quién es asignable.** Un colono es asignable si está vivo y `colonos/ciclo-de-vida` dice que **puede trabajar** (edad mínima, y más adelante enfermedad: `colonos/salud`). **Provisional**: es el contrato con ciclo de vida (`[PREGUNTA]` de ese sistema; atributos, caso 9: «quién puede trabajar y desde qué edad lo decide ciclo de vida»). Un colono deja de ser asignable por morir, enfermar o por cualquier otra razón que ciclo de vida o salud publiquen; entonces pierde su puesto **sin esperas** (cambio forzado, regla 12).
8. **Idoneidad.** El encaje de un colono con un puesto es su **idoneidad** (F1): una media ponderada de su habilidad base en la categoría del puesto, de su atributo principal y de su atributo secundario, dividida entre una calidad de referencia, de modo que 1 es el colono medio (habilidad 50, atributos 50). La asignación **pondera la habilidad con peso suficiente** para que un maestro con un atributo físico en declive conserve su puesto frente a un joven medio (requisito 1 de atributos, con su cifra: 60 años, habilidad 80 y Fuerza 54,6 frente a 20 años, habilidad 0 y Fuerza 50; F1, ejemplo).
9. **Idoneidad mínima.** Un colono no se asigna a un puesto en el que su idoneidad es menor que `idoneidad_minima` (atributos, caso 10: hay trabajos que un colono «directamente no puede hacer de forma eficiente»; obras, caso 19: no se asigna una plaza a quien no aporta). Un colono sin ningún puesto vacante que le sirva queda sin puesto.
10. **Cubrir vacantes** (inmediato). En cada paso, en la fase 2 (regla 21), trabajo cubre los puestos vacantes con los colonos asignables **sin puesto**, y **solo con ellos** (requisito 2 de atributos: así no hay cambios en cadena). Algoritmo (F4; determinista): se procesan los niveles de prioridad de alta a baja; dentro de un nivel se forman todas las parejas (colono libre, puesto vacante) con idoneidad ≥ `idoneidad_minima`, se ordenan por idoneidad de mayor a menor (empate: menor ID de colono; después, menor ID de puesto) y se confirma la primera, se retira a ese colono y ese puesto, y se repite. Los puestos de obra solo son candidatos **en el orden de obras**: en cada momento solo el primer puesto vacante de la cola de obras de ese nivel (obras, regla 2: «llenando las plazas del primer tramo, después las del siguiente»). Puestos de zona: todos los vacantes de un mismo proceso son intercambiables, así que se evalúan por clase. Entre un puesto de obra y uno de zona del mismo nivel decide el encaje (decisión del usuario, 2026-11-27, pregunta 1).
11. **Cambio voluntario** (como mucho una vez al día; requisito 2 de atributos). En el **primer paso de cada día de juego** (00:00, con los colonos durmiendo) trabajo reevalúa a quienes ya tienen puesto. Un colono *c* en el puesto *A* pasa a un puesto *vacante B* si lleva al menos `dias_minimos_en_puesto` días de juego en *A* y se cumple una de dos:
    - *B* tiene **mayor nivel de prioridad** que *A* (la condición cambió: política, no preferencia); o
    - mismo nivel, y la idoneidad en *B* supera la de *A* en más de `umbral_mejora_frac` (F3).

    Las parejas candidatas se ordenan por la mejora (primero el salto de nivel, después la razón de idoneidad, de mayor a menor; empate por ID de colono y de puesto) y se confirman en ese orden, una por colono y una por puesto vacante. **Los puestos que se liberan por estos cambios no se ofrecen hasta el paso siguiente**: sin cadenas. No se desaloja a nadie (decisión del usuario, 2026-11-27, pregunta 8): solo se cambia a puestos vacantes. Los valores `dias_minimos_en_puesto` y `umbral_mejora_frac` son los propuestos (decisión del usuario, 2026-11-27, pregunta 10), a calibrar con el soak. El cambio por mayor prioridad de quienes ya trabajan es la segunda condición de arriba (decisión del usuario, 2026-11-27, pregunta 9). Lo que ocupa el hueco que deja el colono lo cubre la regla 10 en ese paso o el siguiente. El cálculo nunca lee el desuso: nadie rota para no perder habilidad (requisito 3 de atributos; CA-31).
12. **Cambio forzado.** Si el puesto de un colono desaparece (regla 6) o el colono deja de ser asignable (regla 7), **pierde el puesto en ese mismo paso** y, si sigue siendo asignable, queda libre y la regla 10 lo coloca en el mismo paso si hay puesto. No espera ni a `dias_minimos_en_puesto` ni a la reevaluación diaria (requisito 2 de atributos). Cuenta como forzado también el colono cuyo tramo queda Bajo agua: obras lo libera y trabajo lo reasigna en el paso siguiente (obras, regla 7).
13. **Aprendices** (decisión del usuario, 2026-11-27, pregunta 2; resuelve la pregunta 4 de atributos en su forma recomendada). De los puestos de cada proceso de una zona, los últimos `plazas_aprendiz(n) = ⌊n × fraccion_plazas_aprendiz⌋` (con *n* puestos del proceso) son **puestos de aprendiz**. Se cubren con el criterio de **potencial** (F6) y no de idoneidad: gana quien más aprendería en esa categoría hoy (joven, buen atributo principal, buena Inteligencia, poca habilidad). El aprendiz **sale del puesto** («se gradúa») cuando su habilidad en la categoría llega a `habilidad_graduacion`: el puesto queda vacante (y se vuelve a cubrir por potencial) y el graduado queda libre y cubre cualquier vacante por la regla 10, o espera. Los puestos de aprendiz no están en obras. Es una política automática y global de `data/`: el jugador no la elige por zona en el MVP. Con `fraccion_plazas_aprendiz` = 0, no hay aprendices.
14. **Colonos libres.** Un colono asignable sin puesto no hace nada especial: está en su hogar en las franjas de trabajo (`colonos/necesidades`, regla 28, punto 5: «sin puesto, en su hogar») y no suma horas. No es un aviso (decisión del usuario, 2026-11-27, pregunta 7): se ve en el mundo (colonos en casa a media mañana) y en el resumen de la colonia.

**C. Horas, práctica y rendimiento**
15. **Dónde y cuándo se trabaja.** Un colono con puesto **trabaja** durante un paso si se cumple todo esto: el paso cae en una franja `trabajo` del horario (`colonos/necesidades`, regla 5); el colono está **disponible** (su descanso no está Agotado y no está atendiendo una necesidad: necesidades, reglas 11, 18 y 28; requisitos 1, 2, 4 y 4b); y está **en el sitio** de su puesto, según `colonos/transporte`. Entonces suma `dt_h` a sus **horas de hoy** en la entrada (categoría, atributo principal, atributo secundario) de su puesto. El camino al puesto, el servicio de una necesidad y la noche **no cuentan** (necesidades, requisito 2). Un colono que interrumpe el trabajo por una necesidad urgente conserva el puesto y su plaza no es un puesto vacío (necesidades, requisito 4). Nadie trabaja fuera de las franjas de trabajo: no hay horas extra ni turnos de noche (necesidades, regla 9).
    - **Sitio** (decisión del usuario, 2026-11-27, pregunta 11; el contrato con recolección y procesos sigue siendo provisional): el sitio de un puesto de obra son las celdas de trabajo del tramo (obras, regla 4); el de un puesto de zona lo declara su proceso (su elemento ancla o su área de recolección). Un puesto sin sitio declarado no es un puesto válido (la validación lo rechaza).
16. **Eficiencia** (F2; unifica la «fórmula de eficiencia» del borrador, C13). La eficiencia de un colono en su puesto es su idoneidad (F1) multiplicada por los **modificadores** que publican otros sistemas: el factor de rendimiento por carencia (necesidades, F3), el modificador de ánimo (`colonos/animo`, mapa ciclo 5), el de herramienta (`produccion/herramientas`), el de edificio (`construccion/edificios`) y el de edad de trabajo (`colonos/ciclo-de-vida`, p. ej. adolescentes: borrador −30 %). Cada modificador está en [`modificador_min`, `modificador_max`] (se acota) y **vale 1 mientras su sistema no exista**. La eficiencia se acota a [0, `eficiencia_max`]. Se entrega:
    - a obras, por colono y tramo, junto a las horas en el sitio (obras, F2);
    - a los procesos de zona, por puesto: `horas_efectivas = horas en el puesto × eficiencia` (F3). **Cuánto produce** una hora efectiva es de recolección y procesos, no de este sistema.
    La eficiencia **no cambia las horas que cuentan como práctica** (necesidades, regla 17; atributos, F6): un colono con sed aprende igual que otro.
17. **Puesto y motivo** (requisito 5 de atributos). Trabajo expone, por colono: su puesto actual (origen, categoría, atributos, sitio), el **motivo** de la asignación (`cubre_vacante`, `mejora_de_encaje`, `mayor_prioridad`, `aprendiz`) o, si no tiene puesto, la razón (`sin_vacantes`, `sin_encaje`: hay vacantes pero ninguna con idoneidad ≥ `idoneidad_minima`, `no_asignable`: ciclo de vida o salud lo dicen); su idoneidad y su eficiencia actuales con el desglose de F2; y los días que lleva en el puesto. Es consulta: dónde y cómo se muestra es de la interfaz.
18. **Horas de hoy y entrega al cierre** (contrato con atributos, regla 12 y requisito 10; **confirmado**). Trabajo acumula por colono las horas del día en curso por entrada (categoría, principal, secundario): solo las de la regla 15 (fuera de las franjas de trabajo no se acumula nada). En el **paso diario interno** (fase 3, regla 21) trabajo **cierra el día**: congela esa lista como «horas del día cerrado» (ordenada por ID de categoría, después de atributo principal y de secundario) y la pone a disposición de atributos, y pone a cero las horas de hoy. Atributos las lee en su paso diario, que corre **después** del cierre de trabajo (decisión del usuario, 2026-11-27, pregunta 3). **Las horas del día de un colono que muere antes del cierre se descartan**: la muerte se aplica en la fase 1 y el colono queda congelado (no entra en la entrega). Mientras tanto, trabajo expone «¿lleva horas hoy en esta categoría?» (para el estado «Practicando» de atributos, requisito 10).
19. **Lo que no hace trabajo.** No crea ni destruye recursos, no mueve a nadie (da la intención de ir al sitio: regla 20) y no escribe atributos ni habilidades (solo les entrega horas). Cómo se produce con las horas lo decide el proceso; cuánto avanza una obra, obras.
20. **Ir al puesto** (contrato provisional con `colonos/transporte`; necesidades, requisito 5). Al empezar cada franja `trabajo` y cuando un colono vuelve de un servicio, trabajo emite a transporte la intención de ir al **sitio** de su puesto, con el motivo «trabajo». Cuándo llega y cuánto tarda lo decide transporte; trabajo solo cuenta las horas en el sitio.

**D. Ritmo y determinismo**
21. **Fases** (`partida/tiempo`, regla 12). Trabajo corre así:
    - **Fase 2, cada paso**, en este orden relativo: después de necesidades (que fija disponibilidad y servicios) y de transporte (que fija la posición); antes de obras (que publica puestos antes que trabajo asigne y avanza después con las horas de trabajo) y de los procesos de recolección y producción (que leen las horas efectivas). Trabajo hace: (1) leer los puestos publicados y retirar los que desaparecen; (2) cambios forzados (regla 12); (3) si es el primer paso del día, cambios voluntarios (regla 11); (4) cubrir vacantes (regla 10); (5) fijar quién trabaja este paso y sus horas y eficiencia (reglas 15 y 16); (6) emitir las intenciones de ir (regla 20). El orden exacto entre sistemas de la fase 2 lo declara el ADR del orden de procesos.
    - **Fase 3, paso diario interno**, el cierre del día (regla 18), **el primero entre los sistemas de colonos**. Orden fijado (decisión del usuario, 2026-11-27, pregunta 3; igual que `colonos/ciclo-de-vida`, regla 10 y requisito 3): **trabajo → atributos → ciclo de vida → necesidades**. Antes de atributos, que lee sus horas; antes de ciclo de vida (nacimientos y muertes) y de necesidades (plazas).
    - Lo que trabajo quiere cambiar de otro sistema (la intención de ir) es un comando, que se aplica en la fase 1 del paso siguiente. Las asignaciones y las horas son estado propio.
22. **Determinismo y velocidad.** Trabajo no usa azar. Todas las listas y empates van por ID: colonos, puestos, procesos, tramos, zonas. El resultado depende solo de los pasos, no de la velocidad ni de las pausas (`partida/tiempo`, regla 10).
23. **Lo que el jugador no puede hacer:** asignar un colono a un puesto, a una zona o a una obra; cambiar de puesto a un colono; reservar un puesto para alguien; fijar el horario o la jornada; ni repartir colonos entre los procesos de una zona (pilar 2; §9). Sí puede cambiar condiciones: prioridades de obras y de procesos (de obras y de procesos), tamaño y número de edificios, zonas, y obras.
24. **Avisos.** Trabajo **no tiene avisos propios** en el MVP. Plazas vacías, colonos sin puesto o una obra «sin colonos» no son estados críticos y se ven en el mundo (la marca de obra «sin colonos» es de obras). (Decisión del usuario, 2026-11-27, pregunta 7.)

### Estados y transiciones
**Colono, respecto a trabajo**

| Estado | Condición | Efecto | Pasa a |
|---|---|---|---|
| No asignable | Muerto, o ciclo de vida o salud dicen que no puede trabajar | Sin puesto; no suma horas | Libre, cuando puede trabajar |
| Libre | Asignable sin puesto | En su hogar en franjas de trabajo | Con puesto, al cubrirse una vacante (regla 10) |
| Con puesto | Ocupa un puesto | Va al sitio y trabaja en franjas de trabajo | Libre (puesto retirado, graduación de aprendiz); Con puesto en otro puesto (cambio voluntario); No asignable |

Dentro de *Con puesto*, lo que hace en cada paso (derivado, no se guarda): **En camino** (va al sitio), **Trabajando** (en el sitio, disponible, franja de trabajo), **Atendiendo necesidad** (servicio o urgencia: conserva el puesto), **Fuera de franja** (noche, servicio, libre: en su hogar).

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
| produccion/zonas (aprobada) | Plazas totales por zona; procesos operativos y su estado | Quién ocupa cada plaza (para el panel de zona); puestos ocupados y vacíos por proceso | Zonas: plazas y procesos operativos. Trabajo: quién las ocupa |
| construccion/obras (aprobada) | Puestos de obra por paso (categoría, atributos, sitio, prioridad, orden) | Por colono y tramo: horas en el sitio y eficiencia | Obras: cuántas plazas y en qué orden. Trabajo: a quién y cuánto rinde |
| colonos/atributos-y-habilidades (aprobada) | Valores efectivos, habilidad por categoría, la lista de atributos con `practicable`, categorías, `factor_aprendizaje_edad` | Al cierre del día, por colono: horas por (categoría, principal, secundario); si lleva horas hoy por categoría | Atributos: los valores. Trabajo: las horas |
| colonos/necesidades (aprobada) | Franjas de trabajo; disponibilidad por colono; factor de rendimiento por carencia; si atiende una necesidad | Quién tiene puesto y su sitio; horas trabajadas | Necesidades: horario, disponibilidad, rendimiento. Trabajo: puestos y horas |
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
| zonas, regla 8 | Plaza vs puesto; asignación solos; reparto entre procesos; unificar | Reglas 1, 3 y 4 | Confirmado; el reparto, decidido (2026-11-27, pregunta 5) |
| zonas, regla 12 | Panel: quién ocupa cada plaza y con qué habilidad | Regla 17; Interfaz | Confirmado |
| necesidades, requisitos 1 a 4b | Solo en franjas; el servicio conserva el puesto; rendimiento; plaza vacía; descanso agotado | Reglas 15 y 16 | Confirmado |
| necesidades, regla 28, punto 5 | Sin puesto, en su hogar | Regla 14 | Confirmado |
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

**Rango de salida:** de 0 a `dt_h` × `eficiencia_max`. **Ejemplo (paso de 60 s):** eficiencia 0,6 → 0,010 h. Un día completo sin interrupciones: 8 h en el puesto, a eficiencia 0,40: 3,2 horas efectivas (de referencia) y 8 de práctica.

### F4. Cobertura de vacantes y cambio voluntario
**Cubrir vacantes** (regla 10): en cada nivel de prioridad, parejas (c, p) con *c* libre, *p* vacante (de obra: solo la cabeza de la cola), `idoneidad(c, p) ≥ idoneidad_minima`, ordenadas por idoneidad descendente y, en empate, ID de colono y de puesto ascendentes; se confirma la primera y se repite sin ese colono y ese puesto. Para los puestos de aprendiz, la clave de orden es el **potencial** (F6) en lugar de la idoneidad.

**Cambio voluntario** (regla 11): *c* con puesto *A* pasa a *B* vacante si `días_en_puesto(c) ≥ dias_minimos_en_puesto` y:
`nivel(B) > nivel(A)`, o `nivel(B) = nivel(A)` y `idoneidad(c, B) > idoneidad(c, A) × (1 + umbral_mejora_frac)`.

Los puestos de aprendiz no son destino de un cambio voluntario y su ocupante no se mueve voluntariamente (regla 13).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `idoneidad_minima` | real | 0–0,5 | — | data/ | Por debajo, no se asigna (propuesta: 0,1) |
| `umbral_mejora_frac` | real | 0–1 | — | data/ | Mejora relativa mínima (propuesta: 0,25) |
| `dias_minimos_en_puesto` | entero | 0–60 | días de juego | data/ | Tiempo mínimo en el puesto actual (propuesta: 15, una estación) |
| `días_en_puesto` | entero | ≥ 0 | días de juego | calculado | Índice del día actual − índice del día de la asignación |

**Rango de salida:** una asignación; el resultado no depende del orden en que se procesen los colonos.
**Ejemplo:** *c* con idoneidad 1,00 en *A* y 1,30 en *B* vacante, 20 días en *A*: 1,30 > 1,25 → se cambia. Con 1,25 no (la mejora no *supera* el umbral); con 1,30 y 10 días, no (tiempo mínimo).

### F5. Reparto de las plazas de una zona entre sus procesos
Para una zona *z* con `plazas_zona(z)` = *N* y procesos operativos *p* con nivel *n(p)* y demanda *d(p)* (∞ si no la declara):
1. Para cada nivel de alta a baja, mientras *N* > 0: ronda tras ronda, cada proceso del nivel, por ID ascendente, recibe un puesto si `puestos(p) < d(p)` y *N* > 0; se acaba el nivel cuando una ronda no reparte nada.
2. Lo que queda de *N* tras el último nivel son plazas vacías sin proceso.

**Rango de salida:** `Σ puestos(p) ≤ N` y `puestos(p) ≤ d(p)`.
**Ejemplos (6 plazas):** `talar` (alta, demanda 6) y `cortar` (normal, demanda 6): talar 6, cortar 0. Ambos normales, demanda 6: 3 y 3; con 5 plazas, talar 3 y cortar 2. Ambos normales, cortar con demanda 1: cortar 1, talar 5. Un solo proceso con demanda 2: 2 puestos y 4 plazas sin proceso.

### F6. Potencial de aprendizaje (puestos de aprendiz)
`potencial(c, k) = factor_aprendizaje_edad(edad) × (P / 100) × factor_inteligencia × (100 − H) / 100`

con los mismos factores que `Δhabilidad` de atributos (F4), sin la tasa ni los días de práctica: es la **velocidad relativa a la que aprendería** el colono en esa categoría hoy. `plazas_aprendiz(n) = ⌊n × fraccion_plazas_aprendiz⌋` (aritmética exacta: ADR).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `fraccion_plazas_aprendiz` | real | 0–0,5 | — | data/ | Parte de los puestos de un proceso que son de aprendiz (propuesta: 0,25; con 4 puestos, 1) |
| `habilidad_graduacion` | real | 10–80 | puntos | data/ | Habilidad a la que el aprendiz sale del puesto (propuesta: 40) |

**Ejemplo (valores propuestos):** joven de 18 años, P 50, Inteligencia 50, H 0: (70 − 18)/54 × 0,5 × 1,0 × 1,0 = **0,481**. Adulto de 40 años, P 60, Inteligencia 50, H 30: (70 − 40)/54 × 0,6 × 1,0 × 0,7 = **0,233**. En un puesto de aprendiz entra el joven; en uno normal entraría el adulto (idoneidad 0,81 frente a 0,40).

## Casos límite

**Asignación**
1. **Más colonos libres que puestos:** los sobrantes quedan sin puesto en su hogar, sin penalización ni aviso (reglas 14 y 24). Es la señal de que hacen falta edificios o obras.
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
12. **Los puestos de una zona con el edificio en desmantelamiento:** siguen existiendo hasta que termina (zonas, caso de obras 10); entonces desaparecen (regla 6).
13. **El colono muere o deja de ser asignable a mitad del día:** pierde el puesto en el mismo paso. Si muere, sus horas de hoy se **descartan** (decisión del usuario, 2026-11-27, pregunta 3): no se entregan a atributos en el cierre. Si solo deja de ser asignable (y sigue vivo), sus horas de hoy sí se entregan: practicó de verdad.
14. **Un colono nace:** no tiene puesto hasta que ciclo de vida diga que puede trabajar; entonces es libre. Sus primeras horas son su primera práctica (atributos, regla 4).
15. **Partida sin colonos asignables** (extinción): las obras y las zonas se quedan paradas; trabajo no hace nada ni avisa (obras, caso 16).
16. **Se guarda y se carga a media jornada:** las asignaciones, los días en puesto, los motivos y las horas de hoy se restauran (obras, caso 15); la intención de ir se emite en el primer paso.

**Horas y rendimiento**
17. **Un colono atiende una necesidad urgente en pleno trabajo:** no suma horas durante el servicio y el camino; vuelve y las suma de nuevo; conserva el puesto (necesidades, reglas 11 y 28). El proceso o el tramo recibe menos horas, sin más.
18. **Descanso agotado:** no suma horas, deja de estar disponible y duerme en su hogar (necesidades, regla 18); conserva el puesto.
19. **Un colono llega tarde al sitio** (su puesto está lejos): las horas que tarda en llegar no cuentan; el descanso que se pierde por llegar tarde a casa es de necesidades. La distancia entre casa y puesto cuesta horas y descanso: el jugador la mejora con caminos o viviendas (necesidades, Fantasía).
20. **Dos puestos el mismo día** (un cambio forzado a mitad de día): trabaja en los dos; trabajo entrega dos entradas, ordenadas por ID de categoría; atributos las suma (atributos, caso 6).
21. **Rotación para evitar el desuso:** no hay incentivo ni regla que lo permita: el cálculo no lee el desuso y los cambios exigen mejora y tiempo (regla 11). Es criterio de aceptación (CA-31).
22. **Eficiencia 0:** posible solo con un factor de mod cuyo mínimo sea 0 (no con los valores propuestos). El colono ocupa el puesto sin aportar; la validación rechaza `modificador_min` = 0 (Parámetros).
23. **Si un mod cambia categorías, atributos o tipos de puesto:** las asignaciones guardadas con un puesto desconocido quedan libres en el primer paso (lo decide el ADR de guardado y mods).
24. **Si cambian las franjas de trabajo** (mod, solo partidas nuevas): las horas siguen siendo las de las franjas vigentes (necesidades, caso 15).
25. **Pausa y velocidad:** no cambian el resultado (`partida/tiempo`, regla 10).

**Economía** (fuentes y sumideros)
- **Trabajo no es fuente ni sumidero de recursos.** Crea **horas efectivas** (no es un recurso) y práctica. Su salida es la eficiencia y, con ella, cuánto producen la colonia y las obras.
- **Estrategias que se miran:**
  - *Muchos edificios grandes «por si acaso»:* plazas vacías sin coste de trabajo, pero cada edificio cuesta su obra (zonas, Economía).
  - *Prioridad alta en todo:* no cambia nada, porque es un orden relativo (regla 5).
  - *Cambiar prioridades cada día para mover colonos:* el tiempo mínimo y el umbral (regla 11) frenan el vaivén; cada cambio de puesto es un día sin práctica de oficio y sin producción mientras el colono se desplaza.
  - *El maestro que nunca deja su puesto:* es el bucle intencionado de atributos (caso 20); lo frenan los aprendices (regla 13) y la vejez.
  - *Todos a las obras y nadie al campo:* con el mismo nivel decide el encaje y puede dejar sin cubrir un proceso crítico (pregunta 1, decidida: decide el encaje); la palanca del jugador es la prioridad del proceso (regla 5), no una orden.
- **Métricas de salud para el soak:** por día, colonos con puesto, libres y no asignables; puestos de zona y de obra vacantes y ocupados; eficiencia media por categoría (y mínima, máxima); horas trabajadas por día y por categoría; cambios voluntarios y forzados por colono y año (objetivo: los voluntarios, cercanos a 0 en una colonia estable); colonos con `sin_encaje`; hash de asignaciones idéntico entre dos ejecuciones.

## Dependencias
**Trabajo depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| produccion/zonas (aprobada) | Fuerte | Plazas por zona y procesos operativos con su estado | — |
| construccion/obras (aprobada) | Fuerte | Puestos de obra | — |
| colonos/atributos-y-habilidades (aprobada) | Fuerte | Valores efectivos, habilidad, listas de atributos practicables y categorías | — |
| colonos/necesidades (aprobada) | Fuerte | Franjas de trabajo, disponibilidad, rendimiento por carencia | — |
| partida/tiempo (aprobada) | Fuerte | Fases del paso, comandos, día de juego | — |
| colonos/ciclo-de-vida | Fuerte (quién puede trabajar) | Si el colono puede trabajar; modificador de edad de trabajo | Provisional: puede trabajar = vivo y con 16 años o más; modificador 1 |
| colonos/transporte | Fuerte | En el sitio por paso; ir al sitio | Provisional: el colono llega al sitio en el mismo paso en que se le manda (arnés) |
| produccion/recoleccion, produccion/procesos-y-subproductos | Fuerte | Categoría, atributos, sitio, demanda y prioridad de cada proceso; recepción de horas efectivas | Procesos de prueba |
| colonos/animo, produccion/herramientas, construccion/edificios | Débil | Modificadores de eficiencia | Valen 1 |
| interfaz/capas-de-informacion | Débil | Presenta los datos | — |

**Dependen de trabajo:**

| Sistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/atributos-y-habilidades | Fuerte | Horas por (categoría, principal, secundario) al cierre | Sí (contrato provisional, ahora confirmado) |
| construccion/obras | Fuerte | Asignación, horas en el sitio, eficiencia | Sí (regla 4) |
| produccion/zonas | Fuerte | Quién ocupa cada plaza; reparto entre procesos | Sí (regla 8) |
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

**De otros (se enlazan y no se duplican):** `jornada_referencia_h`, las franjas de trabajo y los umbrales de carencia (necesidades); `factor_calendario` (tiempo); `tasa_habilidad_por_anio`, `factor_int_min`, `factor_int_rango` y `edad_aprendizaje_pleno_anios` (atributos); `m2_por_plaza` (zonas); `m2_por_colono_en_obra` y la tabla `tipos_de_tramo` (obras).

**Para el modder:** puede declarar puestos nuevos (categoría, atributos, sitio) con sus procesos o tipos de tramo, y ajustar los pesos y umbrales. No puede asignar colonos: un mod de código envía los mismos comandos que el jugador.

## Requisitos visuales y sonoros
- **El trabajo se ve en el mundo, no en un panel** (principio transversal). Un colono con puesto va a su sitio y trabaja con una animación cuya **cadencia sigue la eficiencia** (requisito 6 de atributos): el aprendiz y el maestro se distinguen a la distancia normal de cámara. Un colono sin puesto está en su hogar en horas de trabajo. Un colono que atiende una necesidad va y vuelve (necesidades).
- **Sin marca persistente de «puesto»** sobre el colono ni sobre el edificio: el estado se ve en quién trabaja dónde. La marca «sin colonos» de una obra es de obras.
- **Greybox:** colonos con la animación de trabajo y de estar parado; sin assets propios.
- **Presupuesto:** cientos de colonos con asignación y eficiencia sin caída de rendimiento (ver «Pendiente de arquitectura»).
- **Sonido:** ninguno propio; el de herramientas y del trabajo es de los procesos y de obras.

## Requisitos de interfaz
Todo es consulta; el jugador no tiene acciones en este sistema (regla 23).
- **Panel del colono** (de `interfaz/capas-de-informacion`; datos de trabajo): puesto actual (origen, categoría, sitio), **motivo** de la asignación o la razón de no tener puesto (regla 17), días en el puesto, idoneidad y eficiencia con el desglose de F2 (cada factor con su causa en texto: «sed ×0,6»; nunca solo color), horas de hoy.
- **Panel de zona** (de `produccion/zonas`, regla 12): plazas totales y ocupadas, **quién las ocupa** con su habilidad en la categoría (el dato es de atributos) y el reparto entre procesos con sus puestos y su demanda. Nunca asigna.
- **Lista de colonos:** columna de puesto (origen y categoría) ordenable y filtrable; «sin puesto» como valor. Sirve para preguntar («¿quién no tiene puesto?»), no para asignar.
- **Resumen de la colonia:** colonos con puesto, libres y no asignables; puestos vacantes. Son estados, nunca predicciones (principio transversal).
- **Ficha de obra:** colonos asignados por tramo (obras; el dato es de trabajo).

📌 Interfaz: el ux-designer debe especificar estos paneles en `docs/10-sistemas/interfaz/` junto con el panel del colono de atributos y necesidades, antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| produccion/zonas | Reglas 7 y 8 (procesos operativos, plazas, reparto, «plaza» vs «puesto»), regla 12 (panel), F1 y F2 | Reglas 1, 3 a 6; Interacción |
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

## Preguntas abiertas
Ninguna queda abierta. El 2026-11-27 el usuario eligió la opción recomendada (a) en las once; se conservan las opciones como registro de lo decidido.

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
    - Es un requisito a `produccion/recoleccion` y `produccion/procesos-y-subproductos`.
