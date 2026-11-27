---
titulo: Necesidades
sistema: colonos/necesidades
estado: borrador
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/colonist-mood.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
---

# Necesidades

## Resumen
Cada colono tiene cuatro necesidades con nivel (agua, comida, descanso y calor) y una condición (el refugio). El nivel baja con las horas y sube cuando el colono acude a una fuente: bebe en el agua del valle, come de las existencias, duerme en su vivienda y quema leña. Un horario único para toda la colonia reparte el día en dormir, servicios, trabajo y tiempo libre, y es el dueño de la jornada. Una necesidad sin cubrir resta rendimiento en el trabajo y, si se agota mucho tiempo, mata. En el MVP la comida es genérica y el calor es mínimo: quema leña según el frío del clima, deja ceniza y es el sumidero de la leña. El jugador no manda a nadie a comer: crea las condiciones (agua cerca, comida, leña apilada junto a las casas, viviendas) y ve el resultado en el mundo.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (comida genérica y calor mínimo)` · Depende de: `partida/tiempo, produccion/recursos-y-materiales, mundo/clima (fuertes); agua/hidrologia, logistica/almacenamiento (fuertes, para beber y para la leña y la comida); colonos/ciclo-de-vida, colonos/trabajo, colonos/transporte, construccion/edificios, partida/inicio-y-fin (contratos provisionales)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §6 Necesidades y trabajo: «Un colono necesita agua, comida, descanso, refugio y calor […]. El jugador no microgestiona colonos individuales».
- §6 Ánimo, tiempo libre y ocio (D30, D31): ganar tiempo libre es una forma de progreso. Este sistema es el dueño del reparto del día; lo que se hace en el hueco libre es de `colonos/animo` y `colonos/ocio` (README del subsistema; frontera C-10, 2026-11-21).
- Lore 12.2 (prioridad 3, supervivencia) y D35 (leña y carbón vegetal como combustibles): quemar es talar.
- §9: sin microgestión. Criterio del usuario (2026-11-25): se avisa del estado, nunca de la predicción.
- Decisiones del usuario que no se reabren (2026-11-26, revisión de `produccion/recursos-y-materiales`; mapa de sistemas, partes aplazadas): en el MVP hay **comida genérica y calor mínimo**; el calor **quema leña según el frío del clima, deja ceniza y es el sumidero de la leña**; la **variedad de la dieta llega con `colonos/nutricion`** (Vertical slice).
- Borrador de entrada: `colonist-mood.md` (necesidades básicas y su peso en el ánimo). No se adopta de él marcar a un colono «en descanso» (choca con §9; ya lo anota el propio borrador).

## Visión general
Un colono necesita cuatro cosas que se gastan con el tiempo (agua, comida, descanso y calor) y una que se tiene o no (refugio: una plaza en una vivienda). Cada necesidad con nivel va de 0 a 100: baja a un ritmo propio y sube al acudir a su fuente. El colono lo hace solo, según un **horario** común a toda la colonia: duerme de noche en su hogar, trabaja en dos jornadas, y en los huecos entre medias bebe, come, se calienta y tiene tiempo libre. Si una necesidad se queda corta en pleno trabajo, el colono la atiende sin que nadie se lo pida y vuelve a su puesto.

La necesidad de agua se cubre en el agua visible del valle (hidrología); la de comida y la de calor, con lo que hay en los almacenamientos (recursos, almacenamiento); la de descanso, durmiendo; el refugio es la vivienda que dan los edificios. Por eso este sistema no tiene una pantalla de gestión: sus palancas son las de otros sistemas (dónde se apila la leña, cuántas casas hay, si hay un camino hasta el agua).

Sin él, los colonos serían trabajadores que no necesitan nada, la leña no tendría sumidero y el invierno no pesaría. Con él, la geografía de la colonia (distancias entre casa, agua, pila y campo) se vuelve diseño: un colono que pierde una hora en ir a beber produce menos.

## Fantasía del jugador
El jugador no cuida a cada colono: cuida el valle. Su momento de juego (P):

**El primer invierno.** El otoño termina y la pila de leña junto a las casas, que el jugador apiló a partir de las talas del soto, empieza a bajar. Una noche de helada, a 1x, ve a los colonos volver a casa al anochecer, pasar por la pila, y un resplandor pequeño y un montón gris de ceniza que va creciendo a su lado. A mitad de invierno, la pila baja a la mitad. El jugador no recibió ningún aviso de nada: mira la pila y el soto talado y decide dónde cortar más antes de que baje del todo (pilar 1: quemar es talar; pilar 3: la ceniza no desaparece).

Otros momentos que sirven de prueba:
- **La casa lejos del agua.** Los colonos de la ladera caminan diez minutos de juego al arroyo cada mediodía y rinden menos por la tarde. El jugador traza un camino o acerca las viviendas: no da ninguna orden, cambia una condición (pilar 2).
- **El campamento.** Al empezar, los doce duermen al raso. Cada día están algo más cansados. Cuando levanta la primera casa, los ve entrar en ella al anochecer.
- **Cuando algo falla.** Un colono se queda sin comida: aparece su icono de hambre y el juego se detiene un instante (aviso crítico, regla 24). El aviso dice qué pasa ahora, no lo que pasará.

Referencias: Banished (el invierno como examen y la leña como recurso) y Workers & Resources (el horario del trabajador).

## Diseño detallado
### Reglas

**A. Qué son las necesidades**
1. **Cinco necesidades, definidas en `data/`** con un ID de texto estable (D17). Cuatro tienen nivel y una es una condición:
   - **Agua**, **comida**, **descanso** y **calor** (con nivel);
   - **Refugio** (condición: el colono tiene o no una plaza de vivienda, regla 16).
   El código define el comportamiento y `data/` los valores. Un mod puede añadir necesidades con nivel que cubra un recurso o una actividad existentes (→ ADR: cómo declara el mod su fuente).
2. **Nivel.** Cada necesidad con nivel es un número real de 0 a 100 por colono: 100 es cubierta, 0 es agotada. Un colono que nace o empieza la partida tiene todos sus niveles en `nivel_inicial` (100). Un colono muerto no tiene niveles: se congelan y dejan de actualizarse.
3. **Estados por necesidad** (por los umbrales de `data/`, de cada necesidad):
   - **Cubierta**: nivel > `umbral_urgente`;
   - **Urgente**: `umbral_carencia` < nivel ≤ `umbral_urgente`;
   - **En carencia**: 0 < nivel ≤ `umbral_carencia`;
   - **Agotada**: nivel = 0.
   Son etiquetas calculadas del nivel: no se guardan aparte.
4. **Dueño.** Este sistema es dueño de los niveles, del horario, de la jornada y de la asignación de plazas de vivienda. No recibe órdenes del jugador (regla 25).

**B. El reparto del día**
5. **Un horario para toda la colonia** (propuesta, P; el MVP no admite horarios por colono, que sería microgestión). Es una lista de franjas en `data/` que cubre las 24 h sin solaparse (la noche cruza la medianoche, como en `partida/tiempo`, caso 8). Cada franja declara su **actividad** y las necesidades que **cubre**:

   | Franja | Horas | Actividad | Cubre |
   |---|---|---|---|
   | `noche` | 22:00–06:00 | dormir | descanso |
   | `manana` | 06:00–07:30 | servicio | agua, comida, calor |
   | `trabajo_manana` | 07:30–12:00 | trabajo | — |
   | `mediodia` | 12:00–13:30 | servicio | agua, comida |
   | `trabajo_tarde` | 13:30–17:00 | trabajo | — |
   | `tarde` | 17:00–19:00 | libre | agua |
   | `cena` | 19:00–20:00 | servicio | comida, agua |
   | `velada` | 20:00–22:00 | libre | calor |

   - **Dormir:** el colono está en su hogar y recupera descanso.
   - **Servicio:** el colono atiende las necesidades que la franja cubre.
   - **Trabajo:** el colono está disponible para su puesto (`colonos/trabajo`).
   - **Libre:** en el MVP, el colono está en su hogar. Qué hace con ese tiempo es de `colonos/animo` y `colonos/ocio`.
6. **Coherencia con tiempo.** `partida/tiempo` (regla 6) eligió sus franjas de ritmo para que coincidan con este horario. Se exige al validar los datos que cada franja `dormir` y cada franja `trabajo` empiece y acabe en un límite de franja de tiempo, y que todos los límites del horario sean múltiplos de `paso_mundo_s`. Así el ritmo a 1x (0,06 de peso de noche, 0,6 de trabajo) sigue el reparto real del día.
7. **Jornada vigente.** Es la suma de las horas de las franjas `trabajo` del horario: 8 h con el horario propuesto. Es la misma que `jornada_referencia_h` de `colonos/atributos-y-habilidades` (8 h) y el dato con el que trabajo reparte el tiempo de oficio. La jornada no cambia durante la partida en el MVP. Cómo se acorta para ganar tiempo libre (D31) queda aplazado: el MVP trae la jornada fija y, cuando llegue D31, se recortará siempre por el final de una franja de trabajo (decisión del usuario, 2026-11-27; el disparador se decide con ánimo y ocio).
8. **Tiempo libre.** Es la suma de las horas `libre` (4 h con el horario propuesto) más lo que quede de los servicios. Es el hueco que ánimo y ocio llenarán. En el MVP no tiene más efecto que mantener al colono en casa.
9. **Nadie trabaja fuera de las franjas de trabajo.** No hay horas extra ni turnos de noche: el jugador no decide el horario (regla 25).

**C. Cómo se cubre cada necesidad**
10. **Servicio.** En una franja que cubre la necesidad N, un colono con nivel(N) ≤ `umbral_servicio` va a la fuente de N más cercana (regla 12), la usa y vuelve a lo que hacía. Con un nivel mayor no acude: no se pierde tiempo por una carencia pequeña. Si no hay fuente alcanzable, no hace nada especial: no vaga ni se queda parado (el nivel sigue bajando, regla 17).
11. **Urgencia.** En una franja de trabajo, un colono con una necesidad Urgente (nivel ≤ `umbral_urgente`) interrumpe su trabajo para atenderla, si hay una fuente alcanzable, y vuelve a su puesto. Conserva el puesto: no es un cambio de puesto (`colonos/atributos-y-habilidades`, requisito 2) y el tiempo del servicio y del camino no cuenta como hora trabajada. En el sueño no hay urgencia: un colono dormido no se levanta.
12. **Fuente más cercana.** La elige el colono entre las fuentes alcanzables de la necesidad, por el menor coste de camino (`colonos/transporte`; en su defecto, `logistica/caminos`) y, si empatan, por menor identificador. La fuente se reserva al decidir (comandos, regla 21), y si al aplicarse ya no es posible (alguien tomó lo último), el colono vuelve a elegir en el paso siguiente.
13. **Agua.** La fuente es una celda con agua visible de `agua/hidrologia` (estado Con agua o Inundado): el colono acude a su orilla y bebe. El litro que bebe es una extracción de hidrología sobre esa celda (hidrología, regla 12): nunca más de la que hay. Cada día el colono devuelve el agua que ha bebido con un aporte a la celda de su hogar, con este mismo sistema, porque el saldo de hidrología es por sistema (regla 12 de hidrología, W11). El agua que se bebe y vuelve no se pierde (pilar 3). Los pozos y el agua acarreada llegan con `agua/obras-hidraulicas` (decisión del usuario, 2026-11-27); la calidad del agua, con `colonos/salud`.
14. **Comida.** La necesidad es genérica: cualquier recurso con la etiqueta `alimento` la cubre; en el MVP solo existe `comida` (regla 27). La fuente es un almacenamiento con existencias libres de comida. El colono reserva la ración (F2), va al almacenamiento y la consume allí. No hay cocina ni mesa en el MVP (`produccion/cocina`, Vertical slice). La variedad de la dieta (qué comida da qué nutrientes) es de `colonos/nutricion`: este sistema solo cubre el hambre.
15. **Calor mínimo** (decisión del usuario, 2026-11-26).
    - El frío del día es la diferencia entre `temp_confort_c` y la temperatura mínima local del día en el sitio del hogar del colono (reglas 10 y 11 de `mundo/clima`, F7). Sin frío, el calor no baja (F4).
    - El nivel de calor baja con el frío del día y por el hogar (el doble de leña sin refugio, F4).
    - Para recuperarlo, el colono acude a un almacenamiento con leña libre, la reserva y la quema allí (F2). Quemar es un solo comando: sale la leña, consumida por una necesidad, y entra la ceniza (F5).
    - La **ceniza** nace como montón en la celda libre más cercana al punto donde se quema (`produccion/recursos-y-materiales`, regla 9): no cuenta en las existencias y se acumula a la vista. En el MVP no tiene sumidero (el suelo la aprovechará con la tasa de `produccion/procesos-y-subproductos`: `mundo/suelo`, regla 8).
    - Así es como el invierno vacía la pila de leña y obliga a talar (D35, pilar 1).
16. **Descanso y refugio.**
    - El descanso baja mientras el colono está despierto (F1) y sube mientras duerme en su hogar (F2). Si el hogar es una vivienda, recupera a la tasa completa; **al raso** (sin plaza), a una fracción (`factor_descanso_al_raso`).
    - El **hogar** de un colono es el sitio de su vivienda; si no tiene plaza, el **campamento** de la colonia, que da `partida/inicio-y-fin` (decisión del usuario, 2026-11-27: un campamento, un punto del valle).
    - **Plazas de vivienda.** `construccion/edificios` publica las viviendas terminadas con su número de plazas. Este sistema las asigna a los colonos, una por colono: no se desaloja a nadie que ya tenga plaza; cada plaza nueva va al colono sin plaza de menor identificador, con las familias juntas si `colonos/ciclo-de-vida` publica quién es familia de quién (decisión del usuario, 2026-11-27; hasta entonces, por identificador). Si la vivienda se demuele o se anega, sus colonos pasan a sin plaza.
    - El refugio no es una necesidad con nivel: es una condición. Lo que cambia es el descanso (regla 16) y el calor (F4).

**D. Efectos de una necesidad sin cubrir**
17. **Rendimiento.** Un colono con alguna necesidad En carencia o Agotada trabaja con un factor de rendimiento menor que 1 (F3), que trabajo aplica a su eficiencia. No cambia las horas que cuentan como práctica: no hay un castigo en la formación (`colonos/atributos-y-habilidades`, F6).
18. **Agotada.**
    - El descanso agotado impide trabajar: el colono no está disponible para su puesto hasta que su descanso supera `umbral_carencia` (cuando recupera durmiendo).
    - El agua, la comida y el calor agotados no impiden trabajar por sí mismos, pero acumulan **horas de agotamiento** (regla 19).
19. **Privación letal** (decisión del usuario, 2026-11-27). Las necesidades que `data/` marca como `letal` (agua, comida y calor) llevan por colono las horas seguidas que lleva agotadas. Si superan `horas_agotado_letal`, este sistema emite a `colonos/ciclo-de-vida` el comando de muerte por privación (con la necesidad como causa). Si el colono sale de Agotada, las horas vuelven a 0. No hay azar: el umbral es determinista hasta que ciclo de vida tenga su riesgo de muerte.
20. **Sin predicciones** (criterio del usuario, 2026-11-25). Este sistema publica lo que ya pasa: niveles, estados, existencias, consumo ya hecho. Ningún texto, panel o aviso dice cuánto durará la comida, la leña o el agua, ni cuándo se agotará algo («para 12 días»). El jugador deduce el ritmo viendo la pila bajar (principio transversal).

**E. Ritmo y orden**
21. **Reloj del día** (`partida/tiempo`, regla 4: «comer, dormir»). Todo lo de este sistema va con el tiempo de mundo sin escalar, no con `factor_calendario`.
    - Los niveles, las actividades y las decisiones de servicio corren en la **fase 2** de cada paso, con la hora del inicio del paso, en el orden de colono por identificador. Cada colono solo escribe lo suyo.
    - Lo que quiera cambiar de otro sistema es un comando: beber (extracción de hidrología), consumir comida o leña y producir ceniza (recursos), y el comando de muerte por privación. Se aplica en la fase 1 del paso siguiente, en el orden total de comandos de `partida/tiempo`, y el nivel sube cuando se aplica con éxito. Si se rechaza, el colono lo reintenta (regla 12).
    - El paso diario interno (**fase 3**) asigna las plazas de vivienda, hace el aporte diario de agua (regla 13) y cierra el consumo del día (F6) para la interfaz. Corre después de la evaluación de Inundado de hidrología.
22. **Determinismo.** Este sistema no usa azar. Con la misma semilla y los mismos comandos da lo mismo, a cualquier velocidad y con pausas en cualquier momento (`partida/tiempo`, regla 10). Los empates se resuelven por identificador.
23. **Consumo y conservación.** Cada litro, kilo o metro cúbico que sale es un comando con su tipo (consumido por una necesidad) y su sistema emisor, y la ceniza entra como producida por un proceso que consume leña (`produccion/recursos-y-materiales`, regla 6). Nada aparece ni desaparece sin un comando (pilar 3).

**F. Avisos y mundo**
24. **Avisos** (`interfaz/avisos`, regla 7): este sistema propone dos tipos, de estado y no de predicción (decisión del usuario, 2026-11-27; ya en el catálogo de `interfaz/avisos`, regla 6):
    - `colono_en_carencia`: crítico. Hay colonos En carencia o Agotados de una necesidad con nivel; su señal en el mundo es un icono con texto sobre cada colono afectado. Con él hay pausa automática (`partida/tiempo`, regla 9).
    - `sin_existencias`: informativo. Hay colonos con la necesidad Urgente y no hay existencias libres del recurso (comida o leña), o no hay agua visible alcanzable. No pausa.

    La tabla completa está en «Requisitos para otros sistemas» (a `interfaz/avisos`). La falta de refugio no da aviso: es el estado inicial de toda partida y se ve en el panel del colono.
25. **Lo que el jugador no puede hacer:** mandar a un colono a comer, beber, dormir o calentarse; cambiar el horario, la jornada o las plazas de vivienda; ni crear o mover comida, leña o agua a mano (Desc §3). Es una consecuencia de §9 y del pilar 2.

**Lo que sí influye, de forma indirecta:** dónde están las viviendas, el agua visible y las pilas, los caminos que las unen, cuánta leña y comida entra en las existencias y el microclima (la vegetación y el agua suben la mínima: pilar 1).

26. **Recursos que define este sistema** (con el esquema de `produccion/recursos-y-materiales`, regla 1; decisión del usuario, 2026-11-27):

    | ID | Unidad | Etiquetas | Atributos | Origen | Destino |
    |---|---|---|---|---|---|
    | `comida` | kg (masa 1) | alimento | — | Cultivos y recolección (sin especificar); existencias iniciales de `partida/inicio-y-fin` | Necesidad de comida |
    | `ceniza` | m³ | enmienda | — | Calor mínimo (F5) | Enmienda del suelo (`mundo/suelo`); sin sumidero en el MVP |

    Ninguno se deteriora en el MVP (recursos, regla 11); el deterioro de la comida llega con `produccion/cocina` y los almacenes cubiertos.

    - **Masa de la ceniza:** 600 kg/m³ (`masa_por_unidad_kg` de `ceniza`), provisional hasta el soak (decisión del usuario, 2026-11-27). La de `comida` es 1 kg por kg.
    - **Ceniza sin almacenamiento ni reserva en el MVP** (aceptado por el usuario, 2026-11-27): ningún tipo de almacenamiento la admite, así que nunca es existencia ni se reserva. Su uso llegará con procesos o el compost.
    - **Avisos nuevos:** `colono_en_carencia` y `sin_existencias` usan la regla 13 general de `interfaz/avisos` (repetición e histéresis), sin cadencia propia (decisión del usuario, 2026-11-27).

27. **Comida genérica.** El MVP no distingue entre alimentos: `comida` cubre el hambre por kilo (F2). Un alimento nuevo, de nutrición o de un mod, con la etiqueta `alimento` también la cubre (con un valor por kilo propio cuando exista nutrición).

### Estados y transiciones
**Una necesidad con nivel, por colono**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Cubierta | nivel > `umbral_urgente` | En franja de servicio que la cubre, acude si nivel ≤ `umbral_servicio` | Urgente, al bajar |
| Urgente | `umbral_carencia` < nivel ≤ `umbral_urgente` | Interrumpe el trabajo para atenderla (regla 11) | Cubierta al servirla; En carencia al bajar |
| En carencia | 0 < nivel ≤ `umbral_carencia` | Rendimiento reducido (F3); cuenta para el aviso `colono_en_carencia` | Urgente o Cubierta al servirla; Agotada al llegar a 0 |
| Agotada | nivel = 0 | Descanso: no trabaja. Agua, comida y calor: acumula horas de agotamiento (regla 19) | En carencia, al servirla |

Un colono puede estar a la vez en distintos estados de distintas necesidades. Los umbrales son por necesidad. No hay histéresis aquí: el nivel sube a saltos al servirlo y la histéresis de los avisos es de `interfaz/avisos` (regla 13).

**Actividad del colono**

| Actividad | Entra | Sale |
|---|---|---|
| Dormir | Franja `dormir`, y el colono llega a su hogar | Termina la franja |
| Trabajo | Franja `trabajo`, con puesto y disponible (`colonos/trabajo`) | Termina la franja; urgencia |
| Servicio | Franja de servicio con una necesidad por atender, o urgencia en trabajo | Necesidad servida, o sin fuente alcanzable |
| Libre | Franja `libre` | Termina la franja; servicio |
| Camino a la fuente o al hogar | El colono decide ir | Llega (lo mueve `colonos/transporte`) |

Un colono que llega tarde a casa (su trabajo está lejos) duerme menos de lo que dura la franja: el descanso solo sube mientras está en su hogar. La distancia entre vivienda y trabajo cuesta descanso.

**Condición de refugio**

| Estado | Condición | Efecto |
|---|---|---|
| Con plaza | Tiene una vivienda asignada | Descanso a tasa completa; calor con `factor_calor_al_raso` = 1 |
| Al raso | Sin plaza | Descanso a `factor_descanso_al_raso`; calor con `factor_calor_al_raso` (F4) |

### Interacción con otros sistemas
Este sistema es dueño de los niveles, del horario, de la jornada, de las plazas y de la ceniza. Nadie escribe los niveles directamente.

| Sistema | Entra a necesidades | Sale de necesidades | Dueño |
|---|---|---|---|
| partida/tiempo | Hora del día, paso, cambio de día (fase 3), franjas de ritmo | El horario (para que las franjas coincidan, regla 6) | Tiempo (el reloj); necesidades (el horario) |
| produccion/recursos-y-materiales | Existencias de `comida` y `lena` libres; reservas | Comandos de reservar y consumir (comida, leña); entrada de ceniza; los IDs `comida` y `ceniza` | Recursos (conservación); necesidades (cuánto se consume) |
| mundo/clima | Temperatura mínima local del día en el sitio del hogar | — | Clima (el dato); necesidades (el umbral de confort y el consumo) |
| agua/hidrologia | Agua visible por celda (para elegir fuente) | Comando de extracción al beber; aporte diario del agua bebida | Hidrología (el agua); necesidades (cuánto beben) |
| logistica/almacenamiento | Almacenamientos con comida y leña libres; dónde están | Reservas y consumos (a través de recursos); dónde se pide que haya leña y comida | Almacenamiento (el hueco y los límites); necesidades (quién consume) |
| colonos/atributos-y-habilidades | — (jornada de referencia, `jornada_referencia_h`) | La jornada vigente (regla 7) | Atributos (la tasa por hora); necesidades (la jornada) |
| colonos/trabajo | Qué colonos tienen puesto; horas trabajadas | Franjas de trabajo; disponibilidad por colono; factor de rendimiento; si el colono está atendiendo una necesidad | Trabajo (puestos, horas, eficiencia); necesidades (disponibilidad y rendimiento) |
| colonos/ciclo-de-vida | Edad de cada colono; nacimientos; muerte; quién es familia | Comando de muerte por privación; horas de agotamiento | Ciclo de vida (edad, nacimiento, muerte) |
| colonos/transporte | Coste de camino; posición; si el colono llegó | Intención de ir (destino y motivo) | Transporte (el movimiento); necesidades (la intención) |
| construccion/edificios | Viviendas terminadas, su número de plazas y su sitio | Asignación de colonos a plazas | Edificios (la vivienda); necesidades (la asignación) |
| partida/inicio-y-fin | Campamento; existencias iniciales de comida y leña | — | Inicio y fin |
| mundo/suelo | — | La ceniza como enmienda (su ficha es de suelo) | Suelo |
| interfaz/avisos | — | Los dos tipos de aviso de la regla 24 | Avisos (gravedad, orden); necesidades (cuándo) |
| interfaz/capas-de-informacion (panel del colono) | — | Los datos de «Requisitos de interfaz» | Interfaz |
| colonos/animo, colonos/salud, colonos/nutricion, colonos/ocio (después) | — | Niveles y estados; el hueco libre | Cada uno |
| partida/guardado | — | Niveles, horas de agotamiento, plazas | Guardado |

### Requisitos para otros sistemas
Provisionales: cada sistema los confirma al especificarse.

**A `colonos/trabajo`**
1. Solo asigna trabajo dentro de las franjas `trabajo` del horario y mientras el colono esté disponible (regla 18).
2. Un colono que atiende una necesidad urgente conserva su puesto; el tiempo del servicio y del camino no cuenta como hora trabajada.
3. Multiplica la eficiencia por el factor de rendimiento (F3).
4. La plaza vacía que deja un colono que atiende una necesidad no es un puesto sin cubrir.

**A `colonos/transporte`**
5. Recoge la intención de ir (destino y motivo) de los colonos y los mueve; da el coste de camino a una fuente y avisa de la llegada.

**A `colonos/ciclo-de-vida`**
6. Recibe el comando de muerte por privación (regla 19) y confirma su causa; da la edad, quién es familia de quién y la edad en que un colono deja de ser niño (`edad_adulta_anios`, F1).

**A `construccion/edificios`**
7. Publica las viviendas con su número de plazas, su sitio y cuándo se demuelen o se anegan.

**A `partida/inicio-y-fin`**
8. Da el campamento de la colonia (un punto) y las existencias iniciales de comida y leña. Comida suficiente para `dias_comida_inicial` días de la colonia entera (decisión del usuario, 2026-11-27).

**A `logistica/almacenamiento` (aplicado en el documento aprobado, 2026-11-27)**
9. La comida debe poder guardarse en el MVP: `pila_exterior` admite `comida` (decisión del usuario, 2026-11-27). La ceniza no se guarda: queda en montón.
10. La leña y la comida se reservan solo en almacenamientos no marcados como no disponibles; un almacenamiento en retirada sigue siendo fuente.

**A `produccion/recursos-y-materiales` (aplicado en el documento aprobado, regla 12, 2026-11-27)**
11. Añadir `comida` y `ceniza` al catálogo del MVP (regla 26) y la ceniza a la tabla de fuentes y sumideros; quemar leña es un comando que consume y produce a la vez.

**A `mundo/generacion-del-mapa` (aplicado en el documento aprobado, 2026-11-27)**
12. `lena_arranque_min_m3` provisional 3: con los valores propuestos, el primer invierno de 12 colonos pide 3,0 m³ con todos alojados y 4,5 m³ al raso (F4, calibración). Decisión del usuario, 2026-11-27: 5 (ya en generación del mapa, Parámetros).

**A `interfaz/avisos` (aplicado en el documento aprobado, 2026-11-27)** — en su catálogo (reglas 6 y 7):

| ID | Emisor y regla | Clase | Gravedad | Identidad | Causa · lo que señala | Punto de vista | Señal en el mundo |
|---|---|---|---|---|---|---|---|
| `colono_en_carencia` | `colonos/necesidades`, regla 24: algún colono En carencia o Agotado de una necesidad con nivel | Estado | **Crítico** | La necesidad (agua, comida, descanso o calor) | Ninguna (o el agua, si falta el agua visible) · los colonos afectados | El colono de menor identificador; repetida, recorre los demás | Icono sobre cada colono con el texto «sed», «hambre», «agotamiento» o «frío»; nunca solo por color |
| `sin_existencias` | `colonos/necesidades`, regla 24: algún colono con la necesidad Urgente y sin fuente alcanzable | Estado | Informativo | El recurso (comida, leña) o el agua | Ninguna · el recurso y cuántos colonos lo necesitan | El almacenamiento con más capacidad para ese recurso (o, sin él, el hogar del colono afectado de menor identificador) | Ninguna: el aviso es el único rastro; la pila vacía se ve en el mundo |

**A `interfaz/capas-de-informacion` y `interfaz/camara-y-controles`**
13. Panel del colono, lista y resumen de la colonia (Requisitos de interfaz). Todo es consulta.

## Fórmulas
Los valores iniciales son propuestas; su lugar es `data/` (Parámetros). `dt` es la duración del paso (`paso_mundo_s` en horas).

### F1. Desgaste del nivel
La fórmula `nivel'` se define, por paso y por necesidad con nivel, como:

`nivel' = max(0, nivel − desgaste_efectivo × dt_h)`

con `desgaste_efectivo`:
- **agua y comida:** `desgaste_h × factor_consumo_edad`, siempre;
- **descanso:** `descanso_desgaste_h` si el colono está despierto; 0 si duerme en su hogar;
- **calor:** F4.

`factor_consumo_edad` = `factor_consumo_nino` si edad < `edad_adulta_anios`, y 1 en otro caso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| nivel | real | 0–100 | puntos | calculado | Nivel del colono en la necesidad |
| `desgaste_h` | real | 0–20 | puntos/h | data/ | Agua: 4. Comida: 2 |
| `descanso_desgaste_h` | real | 0–20 | puntos/h | data/ | Propuesta: 4 (64 puntos en 16 h despierto) |
| `factor_consumo_nino` | real | 0,2–1 | — | data/ | Propuesta: 0,5 (los niños consumen y no trabajan: Desc §6) |
| `edad_adulta_anios` | real | 10–18 | años | data/ | Propuesta: 14 (provisional; la confirma ciclo de vida) |
| dt_h | real | `paso_mundo_s` / 3.600 | h | tiempo | Con `paso_mundo_s` 60 s: 0,016667 h |

**Rango de salida:** de 0 al nivel anterior; nunca sube.
**Ejemplo:** agua, adulto, 24 h: 100 − 4 × 24 = 4. Un paso de 60 s resta 0,066667.

### F2. Recuperación del nivel al servirse
La fórmula `cantidad` se define, por servicio, como la cantidad de recurso que lleva el nivel a 100, con tope por servicio:

- **agua:** `litros = min(litros_max_bebida, (100 − nivel) / agua_pts_por_l)`;
- **comida:** `kg = min(kg_max_comida, (100 − nivel) / comida_pts_por_kg)`;
- **calor:** `m³ = min(m3_max_quema, (100 − nivel) / calor_pts_por_m3_lena)`;
- **descanso** (sin recurso): `nivel' = min(100, nivel + descanso_recuperacion_h × factor_refugio_descanso × dt_h)`, solo si duerme en su hogar. `factor_refugio_descanso` = 1 con plaza y `factor_descanso_al_raso` al raso.

El nivel sube cuando se aplica el comando de consumo: `nivel' = min(100, nivel + cantidad_consumida × pts_por_unidad)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `agua_pts_por_l` | real | 5–100 | puntos/l | data/ | Propuesta: 32 (3 l al día, F6) |
| `comida_pts_por_kg` | real | 5–100 | puntos/kg | data/ | Propuesta: 32 (1,5 kg al día, F6) |
| `calor_pts_por_m3_lena` | real | 500–50.000 | puntos/m³ | data/ | Propuesta: 6.000 |
| `litros_max_bebida`, `kg_max_comida`, `m3_max_quema` | real | > 0 | l, kg, m³ | data/ | Tope por servicio (propuesta: 1,5 l, 1 kg, 0,02 m³) |
| `descanso_recuperacion_h` | real | 1–40 | puntos/h | data/ | Propuesta: 12,5 |
| `factor_descanso_al_raso` | real | 0,3–1 | — | data/ | Propuesta: 0,6 |

**Rango de salida:** el nivel sube hasta 100 como mucho; una cantidad nunca es negativa ni mayor que lo que hay (recursos, regla 3).
**Ejemplo:** comida con nivel 70: 30 / 32 = 0,9375 kg. Con nivel 40: 60 / 32 = 1,875, que el tope deja en 1 kg: sube a 72. Beber con nivel 60: 1,25 l.

### F3. Rendimiento por carencia
La fórmula `factor_rendimiento` se define, por colono, como el peor de los factores de sus necesidades:

`factor_rendimiento = min sobre n de f_n`, con `f_n = factor_carencia_n` si nivel_n ≤ `umbral_carencia_n`, y 1 en otro caso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `factor_carencia_n` | real | 0–1 | — | data/ | Agua y comida: 0,6. Descanso y calor: 0,7 |
| `umbral_carencia_n` | real | 1–50 | puntos | data/ | Propuesta: 15 en todas |

**Rango de salida:** de `min(factor_carencia_n)` a 1. Se usa el peor y no el producto para que acumular carencias no hunda el rendimiento hasta 0.
**Ejemplo:** agua con nivel 15, comida con 10, descanso con 5: min(0,6; 0,6; 0,7) = 0,6.

### F4. Frío y desgaste del calor
La fórmula `desgaste_calor` se define, por colono y día, como:

`frio_c = max(0, temp_confort_c − Tmin_hogar)`

`desgaste_calor_h = calor_desgaste_por_grado_h × frio_c × factor_calor_al_raso`

donde `Tmin_hogar` es la mínima local del día en el sitio del hogar del colono (clima, F7), constante todo el día. `factor_calor_al_raso` vale 1 con plaza y su valor de `data/` al raso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `temp_confort_c` | real | 0–25 | °C | data/ | Por encima de la mínima el colono no pasa frío (propuesta: 10) |
| Tmin_hogar | real | −30–35 | °C | calculado (clima, F7) | Mínima local del día en el hogar |
| `calor_desgaste_por_grado_h` | real | 0–5 | puntos/(°C·h) | data/ | Propuesta: 0,6 |
| `factor_calor_al_raso` | real | 1–3 | — | data/ | Propuesta: 1,5 |

**Rango de salida:** 0 con Tmin_hogar ≥ `temp_confort_c`. Con −5 °C y al raso: 0,6 × 15 × 1,5 = 13,5 puntos/h.
**Ejemplo:** Tmin 3 °C con plaza: 0,6 × 7 = 4,2 puntos/h = 100,8 al día, que son 0,0168 m³ de leña por colono y día (100,8 / 6.000).
**Calibración (primer invierno, 15 días, Tmin constante en 3 °C):** 12 colonos con plaza: 12 × 15 × 0,0168 = **3,024 m³**; al raso (× 1,5): **4,536 m³**. La ceniza es el 2 % (F5): 0,060 m³ y 0,091 m³. Con la mínima del centro del invierno de `mundo/clima` (3 °C; clima, F3), las anomalías y las hondonadas frías suben la cifra; por eso `lena_arranque_min_m3` = 5 (decisión del usuario, 2026-11-27).

### F5. Ceniza
La fórmula `ceniza` se define, por quema, como:

`ceniza_m3 = ceniza_m3_por_m3_lena × lena_quemada_m3`

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `ceniza_m3_por_m3_lena` | real | 0,001–0,1 | — | data/ | Propuesta: 0,02 |

**Rango de salida:** ≥ 0; la leña de un día de 3 °C con plaza (0,0168 m³, en varias quemas) deja 0,000336 m³; una quema de 0,015 m³, 0,0003 m³. Es una cantidad exacta (recursos, regla 3; → ADR).

### F6. Consumo del día (calibración y consulta de ayer)
`consumo_dia = desgaste_dia / pts_por_unidad`, con el desgaste del día de F1 y F4. Con los valores propuestos, un adulto consume **3 l** de agua (4 × 24 / 32) y **1,5 kg** de comida (2 × 24 / 32) al día, y un niño la mitad. El consumo ya hecho de ayer, por recurso, es el dato de interfaz (Requisitos de interfaz); el consumo futuro no se calcula ni se muestra (regla 20).

## Casos límite
1. **Si no hay existencias de comida o leña libres:** el colono no puede servirse; sigue su rutina y su nivel baja (regla 10). Se dispara `sin_existencias` si el nivel está Urgente (regla 24).
2. **Si no hay agua visible alcanzable:** igual que el anterior para el agua. Una sequía que seca el valle y no deja agua visible acaba en `colono_en_carencia` con agua: es el estado, visto por quien lo vive.
3. **Si dos colonos piden lo último de un recurso en el mismo paso:** gana el de menor identificador en el orden de comandos; el otro se rechaza sin cambios y elige de nuevo (regla 12). Es determinista.
4. **Si la fuente elegida ya no está al llegar** (el almacenamiento se vació, el agua bajó): el comando se rechaza y el colono elige otra en el paso siguiente.
5. **Si el hogar queda bajo el agua o desaparece:** el colono queda sin plaza (regla 16) en el paso diario siguiente; mientras, duerme en el campamento si no tiene dónde.
6. **Si un colono llega a su hogar a mitad de la franja de dormir:** solo recupera descanso desde que llega.
7. **Si un colono muere:** sus niveles se congelan, su plaza se libera, y sus reservas pendientes se cancelan (recursos, regla 8).
8. **Si un colono nace:** sus niveles empiezan en `nivel_inicial` (100), y nace con la plaza de sus padres si ciclo de vida publica la familia; si no, sin plaza.
9. **Si el colono es un niño:** consume `factor_consumo_nino` de agua y comida (F1); no trabaja, lo decide ciclo de vida. Su frío y su descanso son los de un adulto.
10. **Si un colono tiene el calor Agotado y no hay leña:** acumula horas de agotamiento y muere al pasar `horas_agotado_letal` (regla 19). Con 3 °C y plaza, el calor pasa de 100 a 0 en 23,8 h y la muerte llega hacia las 96 h, unos 4 días; sin plaza, el calor llega a 0 en 15,9 h y la muerte hacia las 88 h. Es la consecuencia de que la leña se acabe con frío.
11. **Si la mínima del día baja a −10 °C (frío 20):** el desgaste (F4) sube a 12 puntos/h con plaza y el colono se queda a 0 en unas 8 h si no se sirve; sirve más de una vez al día porque el nivel baja del umbral de servicio y luego del de urgencia (reglas 10 y 11). Sale de la fórmula, sin regla especial.
12. **Si no hay frío (Tmin ≥ `temp_confort_c`):** el desgaste del calor es 0, el colono no quema leña y no deja ceniza. La leña no es entonces un coste de vivir, solo de calentarse.
13. **Si la franja de servicio es demasiado corta para el camino:** el colono no llega a tiempo; no hay penalización aparte: sigue yendo y atiende la necesidad al llegar o en la siguiente franja.
14. **Si el horario deja menos de 8 h de sueño o el descanso no se sostiene con plaza:** la validación rechaza los datos (Parámetros).
15. **Si un mod cambia el horario o el número de colonos:** solo afecta a partidas nuevas. Los umbrales y la jornada que guarda la partida mandan al cargarla (propuesta; → ADR de guardado y mods).
16. **El primer día de la partida** (empieza a `hora_inicio_h`, entre 6 y 10 h): el colono sigue el horario desde esa hora, con los niveles en 100. A las 6:00 empieza en `manana`.
17. **Si el calor no tiene fuente (sin almacenamiento con leña) y no hay frío:** no pasa nada: sin frío no hay necesidad (caso 12).
18. **Si el jugador reduce a cero la leña de las pilas (límite 0, retirar almacenamiento):** un almacenamiento en retirada sigue siendo fuente (almacenamiento, regla 12). Un límite 0 impide que entre leña, no que se consuma la que hay.
19. **Si una necesidad es de un mod y su fuente deja de existir:** el colono no puede servirla, como el caso 1.
20. **Estrategias degeneradas.** Alojar a todos junto al agua y la pila no es una trampa: es diseñar la colonia. Los colonos no ganan nada por estar sin servir: el nivel solo se gasta. El horario es único y el jugador no lo toca, así que no hay forma de recortar el sueño o las comidas para producir más.
21. **Partidas muy largas:** los niveles están acotados (0–100). La ceniza solo crece, a la vista, sin sumidero en el MVP (0,06 m³ por invierno con 12 colonos): no se borra (pilar 3). La precisión de las sumas pequeñas es del ADR (tipo numérico determinista).

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Hora, paso, fases 1 a 3, franjas de ritmo | Aprobada; nos lista (horario, regla 6) |
| produccion/recursos-y-materiales | Fuerte | Reservas y consumos de comida y leña; entrada de ceniza | Aprobada; nos lista (leña, comida y ceniza, regla 12) |
| mundo/clima | Fuerte | Mínima local del día en el sitio del hogar | Aprobada; nos lista |
| agua/hidrologia | Fuerte | Agua visible por celda; extracción y aporte | Aprobada; nos lista (W11) |
| logistica/almacenamiento | Fuerte | Almacenamientos con comida y leña libres | Aprobada; nos lista (leña; `comida` admitida en `pila_exterior`, regla 2) |
| colonos/ciclo-de-vida | Fuerte | Edad, nacimiento, muerte, familia | Sin especificación. Contrato provisional (muerte por privación y edad adulta: decisiones del usuario, 2026-11-27) |
| colonos/trabajo | Fuerte | Franjas de trabajo, disponibilidad, rendimiento | Sin especificación. Contrato provisional |
| colonos/transporte | Fuerte | Coste de camino, intención de ir, llegada | Sin especificación. Contrato provisional (decisión del usuario, 2026-11-27) |
| construccion/edificios | Débil en el MVP (sin ellos, todos al raso) | Viviendas y plazas | Sin especificación. Contrato provisional (asignación de plazas: decisión del usuario, 2026-11-27) |
| partida/inicio-y-fin | Débil | Campamento, existencias iniciales | Sin especificación (campamento y existencias iniciales: decisiones del usuario, 2026-11-27) |
| colonos/atributos-y-habilidades | Débil | `jornada_referencia_h` (8 h) | Aprobada: coincide con la jornada vigente |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/trabajo | Fuerte | Franjas de trabajo, disponibilidad, rendimiento | Sin especificación (el mapa sí lo lista: «necesidades») |
| colonos/ciclo-de-vida | Fuerte | Comando de muerte por privación; horas de agotamiento | Sin especificación (el mapa sí lo lista) |
| colonos/salud | Fuerte | Niveles y estados de las necesidades | Sin especificación (el mapa sí lo lista) |
| colonos/animo | Fuerte | Niveles y estados; el hueco libre | Sin especificación (el mapa sí lo lista) |
| colonos/ocio | Fuerte | El hueco libre | Sin especificación (el mapa sí lo lista) |
| colonos/nutricion | Fuerte | La necesidad de comida (qué cubre) y el consumo | Sin especificación; el mapa lo lista con recursos |
| produccion/cocina | Débil | La comida y la franja de servicio | Sin especificación |
| interfaz/avisos | Fuerte | Los dos tipos de aviso | Aprobada: los tiene en su catálogo (regla 6) |
| interfaz/capas-de-informacion | Fuerte | Panel del colono, resumen | Sin especificación |
| partida/guardado | Fuerte | Niveles, horas de agotamiento, plazas | Sin especificación |

El mapa de sistemas ya lista, en la fila 10, todas las dependencias de esta tabla (tiempo, recursos, avisos, generación, atributos, clima, hidrología, almacenamiento, edificios, ciclo de vida, trabajo y transporte).

## Parámetros (van a data/)
**Validación al arrancar.** Un valor fuera de rango se rechaza, sin recortarlo, con un mensaje que nombra el parámetro y la franja. Además:
- el horario cubre las 24 h, sin solapes ni huecos, con las franjas recorridas de forma cíclica (la noche cruza la medianoche);
- cada franja declara una actividad de la lista cerrada (dormir, servicio, trabajo, libre) y solo cubre necesidades que existen;
- hay al menos una franja `dormir` y su duración, por `descanso_recuperacion_h`, sostiene el descanso con plaza: `descanso_recuperacion_h × horas_dormir ≥ descanso_desgaste_h × (24 − horas_dormir)`;
- cada franja `dormir` y `trabajo` coincide en sus límites con una franja de tiempo (regla 6); todos los límites son múltiplos de `paso_mundo_s`;
- `umbral_carencia` < `umbral_urgente` ≤ `umbral_servicio` ≤ 100 en cada necesidad;
- toda necesidad cubierta por una franja tiene una fuente definida (un recurso con la etiqueta de uso, el agua o el descanso);
- una necesidad `letal` declara `horas_agotado_letal` > 0;
- `comida` y `ceniza` cumplen la validación de recursos.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `necesidades` | `id`, `tipo` (nivel o condición), `desgaste_h`, `umbral_servicio`, `umbral_urgente`, `umbral_carencia`, `factor_carencia`, `letal`, `horas_agotado_letal`, fuente (recurso o actividad) | agua, comida, descanso y calor, con refugio como condición |
| `horario` | lista de franjas: `id`, `inicio`, `fin`, `actividad`, `cubre` | La tabla de la regla 5 |

**Valores**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `desgaste_h` agua / comida | 4 / 2 | 0–20 | Colonos que pasan el día yendo a beber | Las necesidades no pesan | F1; horario |
| `descanso_desgaste_h` | 4 | 0–20 | El colono llega agotado al anochecer | El sueño no se necesita | F1; F2; horario |
| `descanso_recuperacion_h` | 12,5 | 1–40 | Dormir no cuesta nada | Nadie descansa: carencia general | F2; validación del horario |
| `factor_descanso_al_raso` | 0,6 | 0,3–1 | El refugio no importa | Los doce colapsan antes de la primera casa | F2; refugio |
| `agua_pts_por_l`, `comida_pts_por_kg` | 32 / 32 | 5–100 | Consumo mínimo, sin tensión de producción | Consumo disparado | F2; F6 |
| `calor_pts_por_m3_lena` | 6.000 | 500–50.000 | La leña casi no pesa | El invierno vacía la pila en días | F2; F4 |
| `temp_confort_c` | 10 | 0–25 | Se quema leña todo el año | Solo hay calor en los inviernos más duros | F4; clima |
| `calor_desgaste_por_grado_h` | 0,6 | 0–5 | Cada helada es una crisis | El frío no se nota | F4 |
| `factor_calor_al_raso` | 1,5 | 1–3 | Vivir al raso es imposible | El refugio no se nota | F4 |
| `umbral_servicio` | 90 | 50–100 | Viajes por cualquier diferencia | Los colonos esperan a estar mal | Regla 10 |
| `umbral_urgente` | 30 | 10–60 | El trabajo se interrumpe a cada rato | El colono llega a la carencia sin atender | Regla 11 |
| `umbral_carencia` | 15 | 1–50 | Rinden mal casi siempre | El rendimiento no cae hasta casi 0 | F3; avisos |
| `factor_carencia` agua / comida / descanso / calor | 0,6 / 0,6 / 0,7 / 0,7 | 0–1 | La carencia no se nota | Un colono en carencia no produce | F3 |
| `horas_agotado_letal` agua / comida / calor | 72 / 192 / 72 (descanso: no letal) | > 0 | La privación no mata | Un descuido mata a todos | Regla 19; ciclo de vida |
| `ceniza_m3_por_m3_lena` | 0,02 | 0,001–0,1 | La ceniza invade | Sin ceniza | F5; suelo |
| `masa_por_unidad_kg` de `ceniza` (kg/m³) | 600 (provisional hasta el soak) | 400–900 | Transportar ceniza pesa demasiado | Acarrear ceniza sale gratis | F2 de recursos; transporte |
| `litros_max_bebida`, `kg_max_comida`, `m3_max_quema` | 1,5 / 1 / 0,02 | > 0 | Un solo viaje cubre un día | Muchos viajes pequeños | F2 |
| `factor_consumo_nino`, `edad_adulta_anios` | 0,5 / 14 | 0,2–1 / 10–18 | Los niños no pesan | Los niños comen como adultos | F1 |
| `nivel_inicial` | 100 | 50–100 | — | Empiezan con hambre | Regla 2 |
| `duracion_servicio_h` agua / comida / calor | 0,1 / 0,3 / 0,25 | 0,02–1 | Los servicios devoran el día | Ningún coste por servir | Reglas 10 y 11 |
| `dias_comida_inicial` (para inicio y fin) | 30 | 5–120 | Sin presión de producir comida al principio | Hambre al empezar | Existencias iniciales (decisión del usuario, 2026-11-27) |

**Calibración de partida.** Con los valores propuestos, a 1x, un adulto necesita 1,5 kg de comida y 3 l de agua al día, y un colono con plaza gasta 0,0168 m³ de leña por día de 3 °C. El soak ajusta las cifras con las de cultivos y recolección, cuando existan.

**Para los modders:** el horario, los umbrales y las necesidades son datos. Un mod que añada una necesidad con nivel declara su fuente (recurso o actividad); el comportamiento lo pone este sistema.

## Requisitos visuales y sonoros
- **El día se ve en los colonos** (principio transversal): salen de casa a la mañana, beben en la orilla, comen donde está la comida, vuelven al anochecer y duermen en su vivienda. Al raso se ve a los colonos tumbados junto al campamento (no hay interior de casa en el MVP).
- **La pila de leña es el calendario del invierno**: baja con el frío, con colonos que se detienen a su lado y un resplandor pequeño mientras queman. La ceniza se ve como un montón gris junto a ella.
- **Carencia:** icono con texto sobre el colono («sed», «hambre», «agotamiento», «frío»), a cualquier distancia y de noche; nunca solo por color ni por forma. Es el estado crítico del aviso `colono_en_carencia`: la señal es del mundo, no del panel (principio transversal).
- **Rendimiento reducido:** el ritmo de trabajo del colono en carencia es más lento (lo dibuja `colonos/trabajo`).
- **Sonido (sin especificar, P):** crepitar de la leña al quemarla (sonido de entorno, nunca el único indicador). El sound-designer lo fija más adelante.

## Requisitos de interfaz
Todo es consulta; el jugador no tiene acciones en este sistema. Textos de claves de traducción, con plurales («1 colono», «3 colonos»), nunca solo por color.

**Panel del colono** (`interfaz/capas-de-informacion`):
- Las cuatro necesidades con nivel: número entero, barra y estado en texto (Cubierta, Urgente, En carencia, Agotada). El refugio: «Vivienda» con el edificio, o «Al raso».
- La actividad actual en texto («Trabajando», «Durmiendo», «Yendo a beber», «Comiendo»…) y el hogar.
- La temperatura mínima local de hoy en su hogar (el frío que lo afecta), de clima, solo hoy.
- Sin ninguna proyección: no hay «tiempo hasta» ni «se agotará» (regla 20).

**Lista de colonos:** una columna con la necesidad más baja y su estado, ordenable y filtrable por necesidad (también con el teclado).

**Resumen de la colonia** (`interfaz/capas-de-informacion`): existencias de comida y leña (de recursos), colonos sin plaza, colonos en carencia por necesidad, y el consumo de ayer de agua, comida y leña. No hay «días de comida».

📌 Interfaz: el ux-designer debe especificar estas pantallas en `interfaz/capas-de-informacion` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `partida/tiempo` | Regla 4: comer y dormir son reloj del día | Regla 21 |
| `partida/tiempo` | Regla 6: franjas de ritmo coherentes con el horario | Regla 6 |
| `partida/tiempo` | Regla 12: fases 1 a 3 | Regla 21 |
| `partida/tiempo` | Regla 9: pausa automática por aviso crítico | Regla 24 |
| `partida/tiempo` | Caso 9 y pregunta 1 (resuelta): tiempo libre dentro de una franja de trabajo | Regla 7 |
| `produccion/recursos-y-materiales` | Reglas 3, 6, 7, 8 y 9: unidades, conservación, reservas, nacimiento de lo nuevo | Reglas 12 a 15, 23 y 26 |
| `produccion/recursos-y-materiales` | Mapa de fuentes y sumideros: leña, ceniza | Regla 15 |
| `mundo/clima` | Reglas 10, 11 y 14: foto diaria local; F7 | F4 |
| `agua/hidrologia` | Regla 12 y W11: extracción y aporte por sistema | Regla 13 |
| `logistica/almacenamiento` | Reglas 4, 5, 12 y 14: leña y comida reservables; en retirada | Reglas 14 y 15; casos 1 y 18 |
| `colonos/atributos-y-habilidades` | `jornada_referencia_h`; caso 17 | Regla 7 |
| `interfaz/avisos` | Reglas 2, 3 y 7: gravedad, catálogo, avisos futuros | Regla 24 |
| `mundo/suelo` | Regla 8: ceniza como enmienda | Regla 15 |

## Pendiente de arquitectura (→ ADR)
1. **Tipo numérico determinista** para los niveles y las cantidades pequeñas (0,000336 m³ de ceniza, 0,0168 m³ de leña), con sumas por paso durante cientos de años. Va con el de atributos y recursos (cantidades exactas).
2. **Coste por paso** de N colonos × 4 necesidades + decisión de servicio en cada paso, a 50x (300 pasos/s con los valores de tiempo). Datos para el ADR: O(N) por paso; la elección de fuente más cercana es el coste real y es de transporte.
3. **Elección de la fuente más cercana** y su reparto cuando muchos colonos piden lo mismo: una estructura espacial por recurso (→ ADR con transporte).
4. **Orden de los comandos de un servicio** (reservar, consumir, producir ceniza) como una sola operación indivisible de recursos (recursos, regla 14).
5. **Guardado:** niveles, horas de agotamiento, plazas y el estado de servicio en curso; cómo se serializa la lista de necesidades de un mod.
6. **Validación cruzada del horario con las franjas de tiempo** (regla 6): en qué orden se validan los datos de los dos sistemas.

## Preguntas abiertas
Todas resueltas por el usuario el 2026-11-27 (la recomendación).

1. **Resuelta (usuario, 2026-11-27): cómo se acorta la jornada** (D31; es también la pregunta 1 de `partida/tiempo`, ya aplicada allí, caso 9). El MVP trae la jornada fija (8 h, regla 7). Cuando llegue D31, se recorta siempre por el final de una franja de trabajo (nunca por el principio) y tiempo acepta el ritmo de esa hora libre (peso 0,6, su caso 9); el disparador se decide con ánimo y ocio.
2. **Resuelta (usuario, 2026-11-27): dónde duermen al empezar.** `partida/inicio-y-fin` da un campamento (un punto del valle) y los doce duermen al raso con `factor_descanso_al_raso` = 0,6 (el séptimo anochecer llegan a carencia: CA-18).
3. **Resuelta (usuario, 2026-11-27): asignación de plazas de vivienda.** Estable: nadie con plaza la pierde; cada plaza nueva va al colono sin plaza de menor identificador, con las familias juntas si ciclo de vida publica quién es familia de quién. Una vivienda por colono; hasta entonces, por identificador.
4. **Resuelta (usuario, 2026-11-27): dónde se guarda la comida en el MVP.** `pila_exterior` admite `comida` (sin tope por defecto); no se crea un tipo nuevo ahora. Es un cambio a `logistica/almacenamiento` (aprobada), ya aplicado (su regla 2).
5. **Resuelta (usuario, 2026-11-27): quién define `comida` y `ceniza`.** Esta especificación, como mínimos (regla 26); `colonos/nutricion` añade alimentos con la etiqueta `alimento`. La ceniza no se guarda en el MVP (queda en montón).
6. **Resuelta (usuario, 2026-11-27): muerte por privación.** Este sistema emite el comando de muerte al superar `horas_agotado_letal` (determinista, sin azar); cuando ciclo de vida tenga su riesgo, el umbral se convierte en un riesgo ponderado sin cambiar las horas.
7. **Resuelta (usuario, 2026-11-27): fuente de agua en el MVP.** El agua visible del valle (Con agua o Inundado), sin calidad; pozos y agua acarreada con `agua/obras-hidraulicas`; calidad con `colonos/salud`; el colono devuelve el agua con un aporte diario a su hogar (W11).
8. **Resuelta (usuario, 2026-11-27): qué temperatura mide el frío.** La mínima local del día en el sitio del hogar (una lectura por colono y día, F4).
9. **Resuelta (usuario, 2026-11-27): `lena_arranque_min_m3` de generación.** Subirlo de 3 a 5. Es un cambio de `mundo/generacion-del-mapa` (aprobada), ya aplicado (Parámetros).
10. **Resuelta (usuario, 2026-11-27): niños y edad adulta.** `edad_adulta_anios` = 14 y `factor_consumo_nino` = 0,5, provisionales hasta que ciclo de vida los confirme.
11. **Resuelta (usuario, 2026-11-27): avisos de la regla 24.** Adoptar `colono_en_carencia` (crítico, icono con texto) y `sin_existencias` (informativo), ya añadidos al catálogo de `interfaz/avisos` (aprobada). Sin aviso de falta de refugio.
12. **Resuelta (usuario, 2026-11-27): quién mueve al colono hacia la fuente.** Este sistema emite la intención (destino y motivo); `colonos/transporte` la ejecuta; trabajo cede al colono mientras dure. Contrato provisional.
13. **Resuelta (usuario, 2026-11-27): existencias iniciales.** `partida/inicio-y-fin` da comida para `dias_comida_inicial` = 30 días de la colonia (540 kg con 12 colonos) y la leña de arranque de generación; el soak lo calibra.
14. **Resuelta (usuario, 2026-11-27): trabajo extra y descanso.** Nada en el MVP: el descanso baja igual trabajando que no (F1); si el trabajo duro hubiera de cansar más, entra con `colonos/animo`.
15. **Resuelta (usuario, 2026-11-27): consumo de ayer en el resumen.** Se muestra (dato pasado); el consumo de hoy y los días que quedan, no (regla 20).
16. **Resuelta (usuario, 2026-11-27): calibración conjunta de niveles y horas letales.** Se calibran con el soak cuando existan cultivos, recolección y ciclo de vida, revisando si la muerte por frío o por sed llega demasiado deprisa.
