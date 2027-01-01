---
titulo: Necesidades
sistema: colonos/necesidades
estado: aprobado
fecha: 2026-12-30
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

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). Cada alimento tiene su valor por kilo y la comida se estropea (reglas 14, 26, 27 y F2). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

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
   **Orden de gravedad** (Cambio admin 2026-11-30, `panel-del-colono.md`, propuesta 4): de más a menos grave, **Agotada > En carencia > Urgente > Cubierta**. Entre las cuatro necesidades con nivel, el orden fijo para desempatar «la necesidad más baja» (gravedad del estado, luego nivel, luego este orden) es el de su declaración en `data/`: agua, comida, descanso, calor. (decisión del usuario, 2026-11-30: orden de desempate agua > comida > descanso > calor, confirmado)
4. **Dueño.** Este sistema es dueño de los niveles, del horario, de la jornada y de la asignación de plazas de vivienda. No recibe órdenes del jugador (regla 25).

**B. El reparto del día**
5. **Un horario por defecto para la colonia** (propuesta, P; el MVP no admite horarios por colono, que sería microgestión; cada edificio puede configurar su jornada, regla 5b: decisión del usuario, 2026-11-28, O12). Es el horario de los colonos sin puesto y la base de la que derivan los de los colonos con puesto. Es una lista de franjas en `data/` que cubre las 24 h sin solaparse (la noche cruza la medianoche, como en `partida/tiempo`, caso 8). Cada franja declara su **actividad** y las necesidades que **cubre**:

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

   Esta tabla es el horario de los **colonos sin puesto y de los niños** (y del campamento). Un colono con puesto en un edificio **sin jornada configurada** (09:00–18:30, regla 5b) tiene las franjas derivadas de la regla 5b con los valores por defecto (8 h de trabajo, `fraccion_jornada_antes_comida` 0,5625):

   | Franja | Horas | Actividad |
   |---|---|---|
   | `dormir` | 23:30–07:30 | dormir |
   | `manana` | 07:30–09:00 | servicio |
   | `trabajo_manana` | 09:00–13:30 | trabajo |
   | `mediodia` | 13:30–15:00 | servicio |
   | `trabajo_tarde` | 15:00–18:30 | trabajo |
   | `tarde` | 18:30–20:30 | libre |
   | `cena` | 20:30–21:30 | servicio |
   | `velada` | 21:30–23:30 | libre |

   (`tarde` absorbe la diferencia: 2 h, como en el horario por defecto; cubren las mismas necesidades que sus homónimas.)

   - **Dormir:** el colono está en su hogar y recupera descanso.
   - **Servicio:** el colono atiende las necesidades que la franja cubre.
   - **Trabajo:** el colono está disponible para su puesto (`colonos/trabajo`).
   - **Libre:** en el MVP, el colono está en su hogar, y sale a servirse si la franja cubre una necesidad suya (`tarde`, `velada`; regla 28). Qué hace con el resto de ese tiempo es de `colonos/animo` y `colonos/ocio`.
5b. **Jornada de un puesto** (decisión del usuario, 2026-11-28, O12; el cambio mínimo sobre el horario único). Cada **edificio de trabajadores** y cada **edificio de proceso** puede configurar su **jornada**: una **hora de inicio** y una **duración** en horas de trabajo (la comida no cuenta). Sin configurar, tiene la **jornada por defecto de edificio**: de 09:00 a 18:30 (`jornada_defecto_inicio` y `jornada_defecto_fin` en `data/`; la comida del mediodía va dentro, así que el trabajo son esas 9,5 h menos la duración de la franja `mediodia`, 1,5 h: 8 h; ajuste del usuario, 2026-11-29). **La jornada tiene un tope de horas** (D-B1, decisión del usuario, 2026-11-30; sustituye al «sin límites» J2 del 2026-11-29): el jugador decide el inicio (múltiplo de `paso_mundo_s`), también de noche o cruzando la medianoche, y la duración hasta `jornada_max_h` horas de trabajo (10 h, provisional; por defecto 8 h de trabajo, provisional). Alargarla no es gratis: sin ánimo ni salud en el MVP, una jornada sin tope daría más producción y práctica sin coste (D31, pilar 2). Una jornada que supera el tope se rechaza al validar. No hay mínimo ni máximo de inicio. `[PREGUNTA: aplicada la recomendada]` el tope y el defecto se miden en horas de trabajo (el intervalo menos la pausa de comida), no en el intervalo (ver «Preguntas abiertas», 24). El jugador la fija en el panel del edificio (no es una orden a un colono: regla 25). La jornada por defecto de edificio no es el horario por defecto de los colonos sin puesto (regla 5), que no cambia.
    - **Franjas de un colono con puesto.** Las deriva este sistema del horario por defecto, siguiendo a la jornada de su puesto. La **duración de trabajo** es el fin menos el inicio menos la duración de `mediodia` (con la jornada por defecto de edificio, 8 h). `trabajo_manana` empieza en el inicio de la jornada y dura `fraccion_jornada_antes_comida` de esa duración (P: 0,5625, redondeado hacia abajo a un múltiplo de `paso_mundo_s`); `mediodia` (comida, con su duración de `data/`) sigue a esa franja; `trabajo_tarde` completa la duración; `manana` (servicio) precede al inicio con su duración por defecto; `dormir` termina donde empieza `manana` y mantiene su duración (el sueño sigue a la jornada: con una jornada de noche, se duerme de día); `cena` y `velada` conservan las suyas, y `tarde` (libre) **absorbe la diferencia** respecto al horario por defecto. Si la jornada es tan larga que `tarde` quedaría negativa, `tarde` y `velada` se reducen a 0 y, si aún no cabe, **se recorta el trabajo por el final de `trabajo_tarde`** hasta que cada día cierre en 24 h: `dormir`, `manana`, `mediodia` y `cena` nunca se recortan (opción más simple coherente con las reglas 9 y 20; el recorte se calcula al aplicar la jornada y no es un error de datos).
    - **Qué puesto manda.** Un puesto de proceso sigue la jornada de su edificio de proceso. Un **genérico** sigue la **jornada de su zona urbana**, compartida por todas sus casetas (decisión del usuario, 2026-11-29, J1; Q1 de `produccion/zonas`: los genéricos son de la zona urbana, no de un edificio; `colonos/trabajo`, regla 35; pregunta 19, resuelta); un genérico en ocio conserva la jornada de su puesto. El campamento y los colonos sin puesto siguen el horario por defecto.
    - **Cuándo rige un cambio.** Un cambio de jornada rige desde el **día siguiente** (comando aplicado en la fase 1; el día en curso sigue con la anterior): no corta ninguna franja ni servicio empezado (regla 28.1). **Excepción** (decisión del usuario, 2026-11-29, J3): quien cambia de puesto a las 00:00 estrena la jornada de su puesto nuevo ese mismo día (orden de la regla 21 de `colonos/trabajo`).
6. **Coherencia con tiempo.** `partida/tiempo` (regla 6) eligió sus franjas de ritmo para que coincidan con el horario **por defecto**; la jornada propia de un edificio no cambia el ritmo (tiempo solo mira la hora del día: sus franjas no dependen de lo que hagan los colonos). Se exige al validar los datos que cada franja `dormir` y cada franja `trabajo` empiece y acabe en un límite de franja de tiempo, y que todos los límites del horario sean múltiplos de `paso_mundo_s`. Así el ritmo a 1x (0,06 de peso de noche, 0,6 de trabajo) sigue el reparto real del día.
7. **Jornada vigente.** La **jornada por defecto** del horario por defecto es la suma de las horas de las franjas `trabajo`: 8 h con el horario propuesto, la misma que `jornada_referencia_h` de `colonos/atributos-y-habilidades` (8 h). La jornada por defecto de un edificio (09:00–18:30, regla 5b) también da 8 h de trabajo (pregunta 22, resuelta). La **jornada vigente de un colono** es la duración de la jornada de su puesto (regla 5b; la por defecto si no la configura o no tiene puesto) y es el dato con el que trabajo reparte el tiempo de oficio; atributos cuenta la práctica por horas trabajadas contra `jornada_referencia_h` (su caso 17: más horas, más práctica; menos, menos). Una jornada configurada solo cambia con un comando del jugador (regla 5b), no durante el día. Cómo se acorta para ganar tiempo libre (D31): en el MVP lo hace el jugador configurando la jornada del edificio por debajo del defecto (hasta el tope `jornada_max_h`, regla 5b; D-B1, 2026-11-30); el disparador automático por ánimo queda para cuando llegue ánimo, y entonces se recortará siempre por el final de una franja de trabajo (decisión del usuario, 2026-11-27). La corrección de D-B1 sustituye a «el MVP trae la jornada fija».
8. **Tiempo libre.** Es la suma de las horas `libre` (4 h con el horario propuesto) más lo que quede de los servicios. Es el hueco que ánimo y ocio llenarán. En el MVP no tiene más efecto que mantener al colono en casa.
9. **Nadie trabaja fuera de las franjas de trabajo de su puesto.** No hay horas extra: el jugador configura la jornada de un edificio, sin rango de inicio y con el tope de duración `jornada_max_h` (regla 5b), pero no el horario por defecto ni el de un colono (regla 25).

**C. Cómo se cubre cada necesidad**
10. **Servicio.** En una franja que cubre la necesidad N (de servicio o libre), un colono con nivel(N) ≤ `umbral_servicio` va a la fuente de N más cercana (regla 12), la usa y vuelve a lo que hacía, con las reglas de transición de la regla 28 (el servicio empezado se termina; varias necesidades por nivel más bajo primero; se repite mientras el nivel siga en el umbral y la franja esté abierta). Con un nivel mayor no acude: no se pierde tiempo por una carencia pequeña. Si no hay fuente alcanzable, no hace nada especial: no vaga ni se queda parado (el nivel sigue bajando, regla 17). El descanso no se sirve así: se duerme en la franja `dormir` y, si se agota, según la regla 18.
11. **Urgencia.** En una franja de trabajo, un colono con una necesidad Urgente (nivel ≤ `umbral_urgente`) de agua, comida o calor interrumpe su trabajo para atenderla, si hay una fuente alcanzable, y vuelve a su puesto. Conserva el puesto: no es un cambio de puesto (`colonos/atributos-y-habilidades`, requisito 2) y el tiempo del servicio y del camino no cuenta como hora trabajada. **El descanso no genera urgencia** (decisión del usuario, 2026-11-27): al raso, el descanso está Urgente en horas de trabajo desde el día 8 y no manda al colono a dormir a media tarde; su único efecto en el día es la carencia (regla 17) y, agotado, la regla 18. En el sueño no hay urgencia: un colono dormido no se levanta.
12. **Fuente más cercana.** La elige el colono entre las fuentes alcanzables de la necesidad, por el menor coste de camino (`colonos/transporte`; en su defecto, `logistica/caminos`) y, si empatan, por menor identificador. Para la comida y el combustible la fuente se reserva al decidir con la cantidad ya fijada (regla 29); el agua no se reserva (regla 13). Si al aplicarse el comando la fuente ya no es posible, el colono vuelve a elegir en el paso siguiente.
    **Excepción: la comida de la jornada** (decisión del usuario, 2026-11-27, modelo de trabajo). En una franja de servicio que cubre la comida y cae entre dos franjas `trabajo` (con el horario propuesto, `mediodia`), un colono **con puesto** come en el **edificio de trabajadores de la zona urbana de su puesto** (el más cercano a su sitio de trabajo si hay varios; empate por identificador), o en el campamento si su puesto es del campamento. La comida sale de la fuente de comida más cercana a ese edificio (normalmente, la pila local de la zona); la reserva y el servicio son los de la regla 29. Un colono sin puesto, o con puesto en una zona sin edificio de trabajadores, sigue esta regla sin excepción. El resto de las comidas (`manana`, `cena`) siguen en el hogar o en la fuente más cercana.
13. **Agua.** La fuente es una celda con agua visible de `agua/hidrologia` (estado Con agua o Inundado): el colono acude a su orilla y bebe. El litro que bebe es una extracción de hidrología sobre esa celda (hidrología, regla 12): nunca más de la que hay. **Agua escasa** (decisión del usuario, 2026-11-27: se adopta la regla de hidrología, aprobada): si varios colonos piden a la vez a la misma celda y no hay para todos, cada uno recibe la misma fracción de lo que pidió, sin depender del orden, y su nivel sube en proporción a lo recibido; si no hay agua, recibe 0 y elige de nuevo en el paso siguiente. El agua no se reserva ni se rechaza. **Saldo diferido** (ADR-0020 D7; hidrología, regla 12): lo recibido se conoce unos pasos de agua después de aplicarse la extracción; el nivel sube entonces y el colono no pide otra vez mientras espera. **El agua bebida sale del valle** (decisión del usuario, 2026-12-24): desaparece de la celda de la que se bebe y no vuelve. No hay aporte diario a la casa. En el saldo de hidrología queda como agua retirada y no devuelta por este sistema, es decir, como salida por consumo, no como pérdida sin explicar (pilar 3). *Idea futura, no es regla: simular la orina de los colonos, que devolvería parte de esa agua.* Los pozos y el agua acarreada llegan con `agua/obras-hidraulicas` (decisión del usuario, 2026-11-27); la calidad del agua, con `colonos/salud`.
14. **Comida.** La necesidad es genérica: cualquier recurso con la etiqueta `alimento` la cubre; son `comida` (grano), `prickly_pear_fruit` y `dried_prickly_pear` (regla 27; las dos tunas, después del MVP). La fuente es un almacenamiento con existencias libres de alimento; en él, el colono toma antes el de vida media más corta. El colono reserva la ración (F2, regla 29: puede ser parcial si queda poco), va al almacenamiento y la consume allí. No hay cocina ni mesa en el MVP (`produccion/cocina`, Vertical slice). La variedad de la dieta (qué comida da qué nutrientes) es de `colonos/nutricion`: este sistema solo cubre el hambre.
15. **Calor mínimo** (decisión del usuario, 2026-11-26).
    - El frío del día es la diferencia entre `temp_confort_c` y la temperatura mínima local del día en el sitio del hogar del colono, que es la de la celda de microclima (8 m) en la que está ese sitio, sin interpolar (reglas 10 y 11 de `mundo/clima`, F7; ADR-0023). Sin frío, el calor no baja (F4).
    - El nivel de calor baja con el frío del día y por el hogar (más leña sin refugio, F4), mientras el colono está despierto. **Mientras duerme en su hogar durante la franja `dormir` el calor no baja** (decisión del usuario, 2026-11-27, «fuego de la noche»): su coste se paga antes de dormir (ver abajo).
    - **Qué lo cubre** (decisión del usuario, 2026-11-27): cualquier recurso con la etiqueta `combustible`, con sus **puntos por unidad** en `data/` (`calor_pts_por_unidad`, F2), como `alimento` con la comida. En el MVP solo existe `lena` (6.000 puntos/m³). Para recuperarlo, el colono acude a un almacenamiento con combustible libre, lo reserva (regla 29) y lo quema allí (F2). Quemar es un solo comando: sale el combustible, consumido por una necesidad, y entra la ceniza (F5).
    - **Fuego de la noche.** En la última franja que cubre el calor antes de una franja `dormir` (la `velada`), la necesidad de calor incluye además lo que el colono perdería durmiendo: `calor_noche_pendiente` = desgaste de calor por hora (F4) × horas de la franja `dormir` siguiente, **calculado una sola vez al empezar la velada** con el `Tmin_hogar` de ese día (no se recalcula durante la franja). La velada sigue gastando calor despierto aparte (F4), así que tras la última quema el nivel puede bajar algo de 100. Cada quema sube primero el nivel hasta 100 y quema el resto del tope por servicio contra ese pendiente, que no sube el nivel (ya está en 100); se repite (regla 28) hasta cubrir ambos o hasta que acabe la franja. En esa franja el colono se sirve de calor si su nivel es ≤ `umbral_servicio` **o** su pendiente es > 0 (regla 10). Con frío 0 el pendiente es 0. Si la franja se acaba sin quemarlo todo, lo que falta no se quema: el calor no baja mientras duerme igualmente. En la velada se ve un resplandor en la casa o en el campamento.
    - La **ceniza** nace como montón en la celda libre más cercana al punto donde se quema (`produccion/recursos-y-materiales`, regla 9): no cuenta en las existencias y se acumula a la vista. En el MVP no tiene sumidero (el suelo la aprovechará con la tasa de `produccion/procesos-y-subproductos`: `mundo/suelo`, regla 8).
    - Así es como el invierno vacía la pila de leña y obliga a talar (D35, pilar 1).
16. **Descanso y refugio.**
    - El descanso baja mientras el colono está despierto (F1) y sube mientras duerme en su hogar (F2). Si el hogar es una vivienda, recupera a la tasa completa; **al raso** (sin plaza), a una fracción (`factor_descanso_al_raso`).
    - El **hogar** de un colono es el sitio de su vivienda; si no tiene plaza, el **campamento** de la colonia, que da `partida/inicio-y-fin` (decisión del usuario, 2026-11-27: un campamento, un punto del valle).
    - **Plazas de vivienda.** `construccion/edificios` publica las viviendas terminadas con su número de plazas. Este sistema las asigna a los colonos, una por colono: no se desaloja a nadie que ya tenga plaza; cada plaza nueva va al colono sin plaza de menor identificador, con las familias juntas si `colonos/ciclo-de-vida` publica quién es familia de quién (decisión del usuario, 2026-11-27; hasta entonces, por identificador). **Prioridad del recién nacido** (decisión del usuario, 2026-11-29, C18): la plaza libre de la vivienda de sus padres va primero al hijo recién nacido, antes que a cualquier otro colono sin plaza; si no queda ninguna, el hijo es un colono sin plaza. Si la vivienda se demuele o se anega, sus colonos pasan a sin plaza.
    - El refugio no es una necesidad con nivel: es una condición. Lo que cambia es el descanso (regla 16) y el calor (F4).

**D. Efectos de una necesidad sin cubrir**
17. **Rendimiento.** Un colono con alguna necesidad En carencia o Agotada trabaja con un factor de rendimiento menor que 1 (F3), que trabajo aplica a su eficiencia. No cambia las horas que cuentan como práctica: no hay un castigo en la formación (`colonos/atributos-y-habilidades`, F6).
18. **Agotada.**
    - El descanso agotado impide trabajar (decisión del usuario, 2026-11-27): el colono no está disponible para su puesto y, en cualquier franja que no sea `dormir`, termina el servicio que tuviera empezado (regla 28), vuelve a su hogar y **duerme hasta que su descanso supera `umbral_carencia`**; entonces retoma lo que le toca en la franja vigente. Mientras tanto no atiende otras necesidades (con los valores propuestos, desde 0 hasta superar 15: 1,2 h con plaza, 15 / 12,5, y 2 h al raso, 15 / 7,5; ver CA-58).
    - El agua, la comida y el calor agotados no impiden trabajar por sí mismos, pero acumulan **horas de agotamiento** (regla 19).
19. **Privación letal** (decisión del usuario, 2026-11-27). Las necesidades que `data/` marca como `letal` (agua, comida y calor) llevan por colono las horas seguidas que lleva agotadas, **contadas en pasos**: al terminar cada paso con el nivel en 0 se suma uno. Si pasan de `horas_agotado_letal` («más de», no «al llegar a»: `pasos × paso_mundo_s > horas_agotado_letal × 3.600`; con 72 h y pasos de 60 s, el paso 4.321), este sistema emite a `colonos/ciclo-de-vida` el comando de muerte por privación (con la necesidad como causa). Si el colono sale de Agotada, las horas vuelven a 0. No hay azar: la muerte por privación es determinista (decisión del usuario, 2026-11-29, pregunta 7 de `colonos/ciclo-de-vida`): el umbral no se convierte en un riesgo.
    - **Nota (2026-12-08, muerte solo por causas explícitas; decisión del usuario).** Por debajo de los 30 años `colonos/ciclo-de-vida` ya no sortea muertes: en el MVP la privación es la **única** causa de muerte de un colono joven (aparte de las que emita un mod). Con esta regla, las horas son «seguidas» y vuelven a 0 al salir de Agotada, así que un reparto que deje a los colonos rozando el agotamiento los mantiene vivos indefinidamente. La regla no cambia; ver Preguntas abiertas, 26.
20. **Sin predicciones** (criterio del usuario, 2026-11-25). Este sistema publica lo que ya pasa: niveles, estados, existencias, consumo ya hecho. Ningún texto, panel o aviso dice cuánto durará la comida, la leña o el agua, ni cuándo se agotará algo («para 12 días»). El jugador deduce el ritmo viendo la pila bajar (principio transversal).

**E. Ritmo y orden**
21. **Reloj del día y flujos × k** (`partida/tiempo`, regla 4; Cambio admin 2026-11-30, tiempo observable, opción C). **Lo visible va con el tiempo de mundo sin escalar:** horas, rutina, niveles de necesidad, duración de los servicios y horas de agotamiento letal. **Lo que el colono saca del mundo va × k**, con k = `factor_calendario` (6,0875; sin parámetro nuevo): cada comando de consumo (agua, comida, leña) retira k veces la cantidad natural de F2 y el nivel sube lo mismo que subiría con la cantidad natural (el nivel es estado, no flujo). La ceniza y el aporte diario de agua (regla 13) escalan igual, para que los balances entre flujos humanos no cambien. Las cantidades no enteras las reparte el acumulador racional de recursos (su regla 6) y el tipo es del ADR.
    - Los niveles, las actividades y las decisiones de servicio corren en la **fase 2** de cada paso, con la hora del inicio del paso, en el orden de colono por identificador. Cada colono solo escribe lo suyo. Los comandos de reserva de un mismo recurso emitidos en el mismo paso se emiten ordenados por nivel de la necesidad (más bajo primero) y, si empatan, por identificador del colono (regla 29); el número de secuencia de `partida/tiempo` (regla 10) sale de ese orden de emisión.
    - Lo que quiera cambiar de otro sistema es un comando: beber (extracción de hidrología), consumir comida o leña y producir ceniza (recursos), y el comando de muerte por privación. Se aplica en la fase 1 del paso siguiente, en el orden total de comandos de `partida/tiempo`, y el nivel sube cuando se aplica con éxito (con el agua, cuando se conoce lo servido, regla 13). Si se rechaza, el colono lo reintenta (regla 12).
    - El paso diario interno (**fase 3**) corre en este orden (decisión del usuario, 2026-11-27 y 2026-11-29; coincide con trabajo y ciclo de vida): trabajo → atributos → ciclo de vida → necesidades. Necesidades asigna las plazas de vivienda y cierra el consumo del día (F6) para la interfaz. Corre después de la evaluación de Inundado de hidrología.
22. **Determinismo.** Este sistema no usa azar. Con la misma semilla y los mismos comandos da lo mismo, a cualquier velocidad y con pausas en cualquier momento (`partida/tiempo`, regla 10). Los empates se resuelven por identificador.
23. **Consumo y conservación.** Cada litro, kilo o metro cúbico que sale es un comando con su tipo (consumido por una necesidad) y su sistema emisor, y la ceniza entra como producida por un proceso que consume leña (`produccion/recursos-y-materiales`, regla 6). **Nota (cambio admin 2026-11-30, propuesta de `procesos-y-subproductos`; no bloquea):** la masa de la leña quemada que no es ceniza se declara como devuelta al mundo en la forma `atmosfera`, para que F4 cuadre por masa con la misma regla que los procesos (1 m³ de leña, 600 kg, deja `ceniza_m3_por_m3_lena` × 600 kg de ceniza y el resto va a `atmosfera`). Nada aparece ni desaparece sin un comando (pilar 3).

**F. Avisos y mundo**
24. **Avisos** (`interfaz/avisos`, regla 7): este sistema propone dos tipos, de estado y no de predicción (decisión del usuario, 2026-11-27; ya en el catálogo de `interfaz/avisos`, regla 6):
    - `colono_en_carencia`: crítico. Hay colonos En carencia o Agotados de una necesidad con nivel; su señal en el mundo es un icono con texto sobre cada colono afectado. Con él hay pausa automática (`partida/tiempo`, regla 9).
    - `sin_existencias`: informativo. Hay colonos con la necesidad Urgente y **no hay fuente alcanzable** (decisión del usuario, 2026-11-27; es lo que dice la tabla de avisos, aprobada): sin existencias libres del recurso (comida o leña), con existencias que nadie puede alcanzar, o sin agua visible alcanzable. No pausa.

    La tabla completa está en «Requisitos para otros sistemas» (a `interfaz/avisos`). La falta de refugio no da aviso: es el estado inicial de toda partida y se ve en el panel del colono.
25. **Lo que el jugador no puede hacer:** mandar a un colono a comer, beber, dormir o calentarse; cambiar el horario por defecto, el horario de un colono o las plazas de vivienda; ni crear o mover comida, leña o agua a mano (Desc §3). Es una consecuencia de §9 y del pilar 2.

**Lo que sí influye, de forma indirecta:** dónde están las viviendas, el agua visible y las pilas, los caminos que las unen, cuánta leña y comida entra en las existencias y el microclima (la vegetación y el agua suben la mínima: pilar 1).

26. **Recursos que define este sistema** (con el esquema de `produccion/recursos-y-materiales`, regla 1; decisión del usuario, 2026-11-27):

    | ID | Unidad | Etiquetas | Atributos | Origen | Destino |
    |---|---|---|---|---|---|
    | `comida` | kg (masa 1) | alimento | — | Cultivos; existencias iniciales de `partida/inicio-y-fin` | Necesidad de comida |
    | `ceniza` | m³ | enmienda | — | Calor mínimo (F5) | Enmienda del suelo (`mundo/suelo`); sin sumidero en el MVP |

    La `ceniza` no se deteriora; la `comida`, sí (recursos, regla 11). **Se estropea como tasa lenta** (por día natural × `factor_calendario`, no por día de juego) para que las existencias, k veces mayores, no caduquen k veces más despacio (Cambio admin 2026-11-30; `[PREGUNTA: aplicada la recomendada — caducidad como tasa lenta]`).

    - **Masa de la ceniza:** 600 kg/m³ (`masa_por_unidad_kg` de `ceniza`), provisional hasta el soak (decisión del usuario, 2026-11-27). La de `comida` es 1 kg por kg.
    - **Ceniza sin almacenamiento ni reserva en el MVP** (aceptado por el usuario, 2026-11-27): ningún tipo de almacenamiento la admite, así que nunca es existencia ni se reserva. Su uso llegará con procesos o el compost.
    - **Avisos nuevos:** `colono_en_carencia` y `sin_existencias` usan la regla 13 general de `interfaz/avisos` (repetición e histéresis), sin cadencia propia (decisión del usuario, 2026-11-27).

27. **Valor por kilo.** Cada alimento declara cuántos puntos de hambre cubre un kilo (F2): grano 32, tuna fresca 32, tuna seca 128 (128 = 32 × 0,8 / 0,2, cifra de papel). Un alimento de nutrición o de un mod declara el suyo.

28. **Reglas del horario** (decisión del usuario, 2026-11-27; propuesta del creative-director):
    1. **Un servicio empezado se termina.** Un colono que ha salido hacia una fuente, o está en ella, cuando cambia la franja, termina el servicio aunque pise la franja siguiente. El tiempo que pisa una franja de trabajo no cuenta como trabajado (requisito 2). Un servicio nuevo no urgente solo empieza si la franja vigente cubre la necesidad.
    2. **Varias necesidades:** se atienden por nivel más bajo primero (empate: por ID de necesidad), encadenadas sin volver al hogar ni al puesto entre una y otra.
    3. **Repetición:** terminado un servicio, se repite mientras el nivel siga en `umbral_servicio` o por debajo y la franja siga abierta en ese momento (el tope por servicio, F2, hace que a veces haga falta más de uno). El fuego de la noche (regla 15) cuenta como nivel pendiente.
    4. **Franja libre que cubre algo** (`tarde`, `velada`): el colono sale a servirse y vuelve a su hogar.
    5. **Destino por actividad:**

       | Actividad | Dónde está el colono |
       |---|---|
       | Dormir | En su hogar (vivienda o campamento) |
       | Servicio | En la fuente de la necesidad que atiende (la comida de la jornada, en el edificio de trabajadores: regla 12); sin nada que atender, en su hogar, como en `libre` (decisión del usuario, 2026-11-27: es tiempo libre y no se pierde trabajo) |
       | Trabajo | En su puesto (`colonos/trabajo`); sin puesto, en su hogar. Un genérico en **ocio** (sin zona de explotación o con la explotación agotada: `produccion/zonas`, regla 8) conserva el puesto y no cambia de puesto, pero no tiene nada que hacer: lo gestiona `colonos/ocio` (en el MVP, pasea; sin ocio especificado, en su hogar, como sin puesto) (decisión del usuario, 2026-11-27 y 2026-11-28) |
       | Libre | En su hogar, salvo para servirse (punto 4) |
       | Descanso agotado fuera de `dormir` | En su hogar, durmiendo (regla 18) |

    6. **Duración:** el servicio dura `duracion_servicio_h` desde la llegada a la fuente. El comando de consumo se emite al llegar; el nivel sube cuando se aplica (regla 21). Al cumplirse la duración, el colono pasa al siguiente servicio o a su destino.
29. **Comida y combustible escasos: servicio parcial** (decisión del usuario, 2026-11-27).
    - **Latencia de un paso.** El colono decide en la fase 2 del paso t y el comando de reserva se aplica en la fase 1 del t + 1 (regla 21).
    - **La cantidad se fija al reservar:** `min(cantidad de F2, existencias libres que quedan)`, contando las reservas ya emitidas en ese mismo paso por colonos de mayor prioridad. Lo que se consume es lo reservado, aunque sea menos que la ración; el nivel sube en proporción.
    - **Prioridad:** nivel más bajo de la necesidad primero; empate por identificador del colono. Es el orden de emisión de los comandos dentro del origen `colonos/necesidades` (de él salen los números de secuencia). Con existencias para uno solo, lo recibe quien está peor.
    - **Sin nada que reservar,** el colono no reserva ni vaga: espera, y vuelve a evaluar cuando cambian las existencias libres o la franja (sin reintentos sin fin).
    - **Liberación:** la reserva se libera si el colono muere o aborta el servicio; un almacenamiento en retirada sigue siendo fuente (almacenamiento, regla 12). Una reserva rechazada por una carrera con otro sistema deja al colono eligiendo de nuevo en el paso siguiente (regla 12).
    - El agua no se reserva (regla 13).

### Estados y transiciones
**Una necesidad con nivel, por colono**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Cubierta | nivel > `umbral_urgente` | En franja de servicio que la cubre, acude si nivel ≤ `umbral_servicio` | Urgente, al bajar |
| Urgente | `umbral_carencia` < nivel ≤ `umbral_urgente` | Interrumpe el trabajo para atenderla (regla 11; el descanso no) | Cubierta al servirla; En carencia al bajar |
| En carencia | 0 < nivel ≤ `umbral_carencia` | Rendimiento reducido (F3); cuenta para el aviso `colono_en_carencia` | Urgente o Cubierta al servirla; Agotada al llegar a 0 |
| Agotada | nivel = 0 | Descanso: no trabaja y vuelve a casa a dormir (regla 18). Agua, comida y calor: acumula horas de agotamiento (regla 19) | En carencia, al servirla |

Un colono puede estar a la vez en distintos estados de distintas necesidades. Los umbrales son por necesidad. No hay histéresis aquí: el nivel sube a saltos al servirlo y la histéresis de los avisos es de `interfaz/avisos` (regla 13).

**Actividad del colono**

| Actividad | Entra | Sale |
|---|---|---|
| Dormir | Franja `dormir`, y el colono llega a su hogar; o descanso agotado fuera de la franja (regla 18) | Termina la franja; o el descanso supera `umbral_carencia` |
| Trabajo | Franja `trabajo`, con puesto y disponible (`colonos/trabajo`) | Termina la franja; urgencia (el servicio empezado se termina, regla 28) |
| Servicio | Franja de servicio o libre con una necesidad por atender, o urgencia en trabajo | Necesidad servida y `duracion_servicio_h` cumplida (se encadena o se repite, regla 28), o sin fuente alcanzable |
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
| produccion/recursos-y-materiales | Existencias libres de alimentos y de `lena`; reservas | Comandos de reservar y consumir (comida, leña); entrada de ceniza; los IDs `comida` y `ceniza` | Recursos (conservación); necesidades (cuánto se consume) |
| mundo/clima | Temperatura mínima local del día en la celda de microclima del sitio del hogar (ADR-0023) | — | Clima (el dato); necesidades (el umbral de confort y el consumo) |
| agua/hidrologia | Agua visible por celda (para elegir fuente) | Comando de extracción al beber; el agua bebida no vuelve (regla 13) | Hidrología (el agua); necesidades (cuánto beben) |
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
4a. Trabajo publica, por colono con puesto, la **zona urbana de su puesto y su sitio de trabajo**, para elegir el comedor de la jornada (regla 12; decisión del usuario, 2026-11-27, modelo de trabajo).
4b. El tiempo de un servicio empezado que pisa una franja de trabajo no cuenta como trabajado (regla 28), y un colono con el descanso agotado deja el puesto y duerme en su hogar hasta superar `umbral_carencia` (regla 18).

**A `colonos/transporte`**
5. Recoge la intención de ir (destino y motivo) de los colonos y los mueve; da el coste de camino a una fuente y avisa de la llegada. Acepta intenciones encadenadas (varias necesidades sin volver al hogar, regla 28).

**A `colonos/ciclo-de-vida`**
6. Recibe el comando de muerte por privación (regla 19) y confirma su causa; da la edad, quién es familia de quién y la etapa de ciclo de vida de cada colono (Infancia hasta `edad_fin_infancia_anios`; F1). Este sistema ya no tiene el parámetro `edad_adulta_anios`: lee la etapa (decisión del usuario, 2026-11-29, propuesta de ciclo de vida).

**A `construccion/edificios`**
7. Publica las viviendas con su número de plazas, su sitio y cuándo se demuelen o se anegan.

**A `partida/inicio-y-fin`** (`docs/10-sistemas/partida/inicio-y-fin/especificacion.md`, borrador; Cambio admin 2026-11-29)
8. Da el campamento de la colonia (un punto) y las existencias iniciales de comida y leña. Comida suficiente para `dias_comida_inicial` días de la colonia entera (decisión del usuario, 2026-11-27). **Leña:** una pila de unos 1 m³ naturales de leña (`lena_inicial_campamento_m3`, provisional, la ajusta el soak; existencia real × k = 6,0875 m³ desde el Cambio admin 2026-11-30) ya almacenada en el campamento, como existencia que se puede reservar y quemar desde el primer día (decisión del usuario, 2026-11-27; los árboles de `lena_arranque_min_m3` de generación son árboles en pie y no cuentan como existencias). Requisito a un sistema sin especificar; incluye que el campamento tenga un almacenamiento donde esté la pila.

**A `logistica/almacenamiento` (aplicado en el documento aprobado, 2026-11-27)**
9. La comida debe poder guardarse en el MVP: `pila_exterior` admite `comida` (decisión del usuario, 2026-11-27). La ceniza no se guarda: queda en montón.
10. La leña y la comida se reservan solo en almacenamientos no marcados como no disponibles; un almacenamiento en retirada sigue siendo fuente.

**A `produccion/recursos-y-materiales` (aplicado en el documento aprobado, regla 12, 2026-11-27)**
11. Añadir `comida` y `ceniza` al catálogo del MVP (regla 26) y la ceniza a la tabla de fuentes y sumideros; quemar leña es un comando que consume y produce a la vez.

**A `mundo/generacion-del-mapa` (aplicado en el documento aprobado, 2026-11-27)**
12. `lena_arranque_min_m3`: la regla ya no fija 5 m³. La calibración de F4 es la leña del año 1 (2,93 / 4,39 m³ con la mínima media; 4,73 / 7,10 con −2 °C, al raso) y el valor vive en generación del mapa (7 m³ **naturales** en `data/`; decisión del usuario, 2026-11-29, R21; con k, ~42,6 m³ en el mundo: Cambio admin 2026-11-30; E-B2: `generacion-del-mapa` debe decir 7, no 42,6).

**A `produccion/recursos-y-materiales` (comprobado contra el documento aprobado, regla 8)**
14. Las reservas de comida y combustible se piden por una cantidad exacta que se fija al reservar, y se liberan si el colono muere o aborta (regla 29); recursos deja al consumidor el orden, la cantidad y la cancelación. `lena` ya tiene la etiqueta `combustible` (regla 12 de recursos); los puntos por unidad (`calor_pts_por_unidad`) son un parámetro de este sistema.

**A `produccion/recoleccion` o `agricultura/cultivos` (sin especificar)**
15. Comida: el consumo de 12 colonos es de unos 109,6 kg por día de juego (1,5 kg naturales × k = 9,13 kg por colono, F6; antes 18 kg) y la comida inicial dura unos 30 días (`dias_comida_inicial` = 30, 3.287 kg = 540 × k; Cambio admin 2026-11-30); hace falta una primera fuente de comida antes del día 31 para que no haya hambre; sin ella, la colonia muere hacia el día 41 (decisión del usuario, 2026-11-27).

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
- **calor:** F4, salvo **0 si duerme en su hogar durante una franja `dormir`** (fuego de la noche, regla 15); el sueño de día por descanso agotado (regla 18) sí gasta calor.

`factor_consumo_edad` = `factor_consumo_nino` si la etapa del colono (ciclo de vida) es Infancia, y 1 en otro caso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| nivel | real | 0–100 | puntos | calculado | Nivel del colono en la necesidad |
| `desgaste_h` | real | 0–20 | puntos/h | data/ | Agua: 4. Comida: 2 |
| `descanso_desgaste_h` | real | 0–20 | puntos/h | data/ | Propuesta: 4 (64 puntos en 16 h despierto) |
| `factor_consumo_nino` | real | 0,2–1 | — | data/ | Propuesta: 0,5 (los niños consumen y no trabajan: Desc §6) |
| *(retirado el 2026-11-29)* `edad_adulta_anios` | — | — | — | — | Lo sustituye la etapa Infancia de ciclo de vida (`edad_fin_infancia_anios`, 14) |
| dt_h | real | `paso_mundo_s` / 3.600 | h | tiempo | Con `paso_mundo_s` 60 s: 0,016667 h |

**Rango de salida:** de 0 al nivel anterior; nunca sube.
**Ejemplo:** agua, adulto, 24 h: 100 − 4 × 24 = 4. Un paso de 60 s resta 0,066667.

### F2. Recuperación del nivel al servirse
La fórmula `cantidad` se define, por servicio, como la cantidad de recurso que lleva el nivel a 100, con tope por servicio:

- **agua:** `litros = min(litros_max_bebida, (100 − nivel) / agua_pts_por_l)`;
- **comida:** `kg = min(kg_max_comida × comida_pts_por_kg(comida) / comida_pts_por_kg(alimento), (100 − nivel) / comida_pts_por_kg(alimento))`: `kg_max_comida` se expresa en kg equivalentes de grano;
- **calor:** `m³ = min(m3_max_quema, (100 − nivel + calor_noche_pendiente) / calor_pts_por_unidad)`, con `calor_noche_pendiente` = 0 fuera de la franja previa al sueño (regla 15). El nivel sube `min(100 − nivel, m³ × calor_pts_por_unidad)` y el resto quemado descuenta el pendiente;
- **descanso** (sin recurso): `nivel' = min(100, nivel + descanso_recuperacion_h × factor_refugio_descanso × dt_h)`, solo si duerme en su hogar. `factor_refugio_descanso` = 1 con plaza y `factor_descanso_al_raso` al raso.

**Escala de flujo (Cambio admin 2026-11-30).** Las cantidades de arriba son **naturales** (por servicio); el comando retira `cantidad_comando = k × cantidad`, con k = `factor_calendario`, y los topes por servicio (`litros_max_bebida`, `kg_max_comida`, `m3_max_quema`) siguen siendo naturales: el tope de una ración de comida es 1 kg × k = 6,0875 kg retirados.

El nivel sube cuando se aplica el comando de consumo: `nivel' = min(100, nivel + (cantidad_consumida / k) × pts_por_unidad)`. La cantidad es la reservada, que con existencias escasas puede ser menor (regla 29); con agua escasa, la fracción recibida (regla 13). Así el nivel sube igual que antes y el recurso baja k veces más.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `agua_pts_por_l` | real | 5–100 | puntos/l | data/ | Propuesta: 32 (3 l al día, F6) |
| `comida_pts_por_kg` | real | 5–200 | puntos/kg | data/ | Un valor por alimento: `comida` 32 (1,5 kg de grano al día, F6), `prickly_pear_fruit` 32, `dried_prickly_pear` 128 |
| `calor_pts_por_unidad` (por recurso `combustible`; `lena`) | real | 500–50.000 | puntos/unidad (m³) | data/ | Propuesta: `lena` 6.000 |
| `litros_max_bebida`, `kg_max_comida`, `m3_max_quema` | real | > 0 | l, kg, m³ | data/ | Tope por servicio (propuesta: 1,5 l, 1 kg, 0,01 m³ = 60 puntos) |
| `descanso_recuperacion_h` | real | 1–40 | puntos/h | data/ | Propuesta: 12,5 |
| `factor_descanso_al_raso` | real | 0,3–1 | — | data/ | Propuesta: 0,6 |

**Rango de salida:** el nivel sube hasta 100 como mucho; una cantidad nunca es negativa ni mayor que lo que hay (recursos, regla 3).
**Ejemplo:** comida con nivel 70: 30 / 32 = 0,9375 kg. Con nivel 40: 60 / 32 = 1,875, que el tope deja en 1 kg: sube a 72. Beber con nivel 60: 1,25 l. Calor con nivel 40: 60 / 6.000 = 0,01 m³, justo el tope (sube a 100); con nivel 10: 90 / 6.000 = 0,015, que el tope deja en 0,01 m³ (sube a 70) y obliga a una segunda quema.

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

donde `Tmin_hogar` es la mínima local del día en la celda de microclima del sitio del hogar del colono (clima, F7; ADR-0023), constante todo el día. `factor_calor_al_raso` vale 1 con plaza y su valor de `data/` al raso.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `temp_confort_c` | real | 0–25 | °C | data/ | Por encima de la mínima el colono no pasa frío (propuesta: 10) |
| Tmin_hogar | real | −30–35 | °C | calculado (clima, F7) | Mínima local del día en el hogar |
| `calor_desgaste_por_grado_h` | real | 0–5 | puntos/(°C·h) | data/ | Propuesta: 0,6 |
| `factor_calor_al_raso` | real | 1–3 | — | data/ | Propuesta: 1,5 |

**Rango de salida:** 0 con Tmin_hogar ≥ `temp_confort_c`. Con −5 °C y al raso: 0,6 × 15 × 1,5 = 13,5 puntos/h. Este desgaste solo corre con el colono despierto o fuera de su hogar (F1); el de las horas de sueño se quema en la velada (regla 15), de modo que la leña de un día es la misma que si el calor bajase las 24 h.
**Fuego de la noche:** `calor_noche_pendiente` = `desgaste_calor_h` × horas de la franja `dormir` (8 h). Con 3 °C y plaza: 4,2 × 8 = 33,6 puntos = 0,0056 m³; con −10 °C: 12 × 8 = 96 puntos = 0,016 m³ (dos quemas más, con el tope de 0,01).
**Ejemplo:** Tmin 3 °C con plaza: 0,6 × 7 = 4,2 puntos/h = 100,8 al día, que son 0,0168 m³ naturales de leña por colono y día (100,8 / 6.000) y **0,1023 m³ retirados por día de juego** (× k, regla 21).
**Calibración (leña del año 1, decisión del usuario, 2026-11-29, R21):** todos los días con frío del año de 60 días (la mínima de `mundo/clima`, F3: 28 días de frío, el 1–9 y el 42–60), 12 colonos: con la mínima media, **2,93 m³ con plaza y 4,39 m³ al raso**; con −2 °C de microclima (caso de diseño al raso), **4,73 m³ con plaza y 7,10 m³ al raso**. Cálculo y sensibilidad en F5 de `produccion/recoleccion`. La ceniza es el 2 % (F5): 0,059 m³ y 0,088 m³ con la mínima media. **Con k (Cambio admin 2026-11-30, tiempo observable):** las mismas cifras × 6,0875: **17,8 m³ con plaza y 26,7 m³ al raso** con la mínima media; **28,8 m³ y 43,2 m³** con −2 °C (la ceniza, 0,36–0,86 m³). La leña de un día de 3 °C y plaza por colono es 0,1023 m³. Por eso la leña de arranque pasa de 7 a **~42,6 m³** (7 × k; generación del mapa, R21), la misma cobertura que antes. Las anomalías y las hondonadas frías suben la cifra; por eso `lena_arranque_min_m3` = 7 (hoy, ×k: 42,6) (generación del mapa; sustituye al 5 de la calibración del primer invierno, que contaba 15 días con Tmin constante en 3 °C: 3,02 y 4,54 m³).

### F5. Ceniza
La fórmula `ceniza` se define, por quema, como:

`ceniza_m3 = ceniza_m3_por_m3_lena × lena_quemada_m3`

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `ceniza_m3_por_m3_lena` | real | 0,001–0,1 | — | data/ | Propuesta: 0,02 |

**Rango de salida:** ≥ 0; la leña de un día de 3 °C con plaza (0,0168 m³, en varias quemas) deja 0,000336 m³; una quema de 0,01 m³ (el tope), 0,0002 m³. Es una cantidad exacta (recursos, regla 3; → ADR).

### F6. Consumo del día (calibración y consulta de ayer)
`consumo_dia = k × desgaste_dia / pts_por_unidad`, con el desgaste del día de F1 y F4 y k = `factor_calendario` (regla 21; Cambio admin 2026-11-30). Con los valores propuestos, un adulto consume por **día natural** **3 l** de agua (4 × 24 / 32) y **1,5 kg** de comida (2 × 24 / 32), y por **día de juego** **18,26 l** y **9,13 kg** (× 6,0875); un niño la mitad. Doce colonos: 109,6 kg de comida al día de juego (antes, 18). La comida inicial de 3.287 kg (540 × k) sigue durando 30 días de juego. El consumo ya hecho de ayer, por recurso, es el dato de interfaz (Requisitos de interfaz); el consumo futuro no se calcula ni se muestra (regla 20).

## Casos límite
1. **Si no hay fuente alcanzable de comida o leña** (sin existencias libres, o existencias que nadie puede alcanzar): el colono no puede servirse; sigue su rutina y su nivel baja (regla 10). Se dispara `sin_existencias` si el nivel está Urgente (regla 24).
2. **Si no hay agua visible alcanzable:** igual que el anterior para el agua. Una sequía que seca el valle y no deja agua visible acaba en `colono_en_carencia` con agua: es el estado, visto por quien lo vive.
3. **Si dos colonos piden lo último de comida o leña en el mismo paso:** servicio parcial (regla 29): se entrega lo que queda, primero al de nivel más bajo y, si empatan, al de menor identificador; el otro no reserva nada, espera a que cambien las existencias o la franja. Con agua, cada uno recibe la misma fracción (regla 13). Es determinista.
4. **Si la fuente elegida ya no está al llegar** (el almacenamiento se vació por otro sistema, el agua bajó): la reserva o el comando se rechaza (o el agua da 0) y el colono elige otra en el paso siguiente.
5. **Si el hogar queda bajo el agua o desaparece:** el colono queda sin plaza (regla 16) en el paso diario siguiente; mientras, duerme en el campamento si no tiene dónde.
6. **Si un colono llega a su hogar a mitad de la franja de dormir:** solo recupera descanso desde que llega.
7. **Si un colono muere:** sus niveles se congelan, su plaza se libera, y sus reservas pendientes se cancelan (recursos, regla 8).
8. **Si un colono nace:** sus niveles empiezan en `nivel_inicial` (100), y tiene prioridad para la plaza libre de la vivienda de sus padres (regla 16, C18); si no queda ninguna, sin plaza.
9. **Si el colono es un niño:** consume `factor_consumo_nino` de agua y comida (F1); no trabaja, lo decide ciclo de vida. Su frío y su descanso son los de un adulto.
10. **Si un colono tiene el calor Agotado y no hay leña:** acumula horas de agotamiento y muere al pasar `horas_agotado_letal` (regla 19). Con 3 °C y plaza, desde las 06:00 con calor 100, el calor baja solo despierto (el sueño no gasta): llega a 0 en el paso 1.909 (13:49 del día 2) y el comando de muerte se emite 4.320 pasos después, en el paso 6.229 (13:49 del día 5, unas 103,8 h desde el inicio). Sin plaza, desde las 06:00 el calor llega a 0 en el paso 953 (21:53 del día 1) y el comando se emite en el paso 5.273 (21:53 del día 4, unas 87,9 h). Es la consecuencia de que la leña se acabe con frío.
11. **Si la mínima del día baja a −10 °C (frío 20):** el desgaste (F4) sube a 12 puntos/h con plaza y, despierto y sin servirse, el colono llega a 0 en 500 pasos (8 h 20 min). Con el tope de 60 puntos por quema, sirve más de una vez: entre `trabajo_manana` y `velada` no hay franja de calor (12,5 h × 12 = 150 puntos), así que llega al umbral de urgencia antes de acabar el día y la regla 11 lo interrumpe en `trabajo_tarde`; en la velada quema además 96 puntos de noche (regla 15). Sale de las fórmulas y de las reglas 11 y 28, sin regla especial.
12. **Si no hay frío (Tmin ≥ `temp_confort_c`):** el desgaste del calor es 0, el colono no quema leña y no deja ceniza. La leña no es entonces un coste de vivir, solo de calentarse.
13. **Si la franja de servicio es demasiado corta para el camino:** el colono no llega a tiempo; no hay penalización aparte: sigue yendo y termina el servicio empezado al llegar, aunque pise la franja siguiente (regla 28, punto 1).
14. **Si el descanso no se sostiene con plaza:** la validación rechaza los datos (Parámetros). Es solo la desigualdad del descanso (con los valores propuestos, al menos 5,82 h de sueño); no hay otro mínimo (decisión del usuario, 2026-11-27).
15. **Si un mod cambia el horario o el número de colonos:** solo afecta a partidas nuevas. Los umbrales y la jornada que guarda la partida mandan al cargarla (propuesta; → ADR de guardado y mods).
16. **El primer día de la partida** (empieza a `hora_inicio_h`, entre 6 y 10 h): el colono sigue el horario desde esa hora, con los niveles en 100. A las 6:00 empieza en `manana`.
17. **Si el calor no tiene fuente (sin almacenamiento con leña) y no hay frío:** no pasa nada: sin frío no hay necesidad (caso 12).
18. **Si el jugador reduce a cero la leña de las pilas (límite 0, retirar almacenamiento):** un almacenamiento en retirada sigue siendo fuente (almacenamiento, regla 12). Un límite 0 impide que entre leña, no que se consuma la que hay.
19. **Si una necesidad es de un mod y su fuente deja de existir:** el colono no puede servirla, como el caso 1.
20. **Estrategias degeneradas.** Alojar a todos junto al agua y la pila no es una trampa: es diseñar la colonia. Los colonos no ganan nada por estar sin servir: el nivel solo se gasta. El jugador configura la jornada de cada edificio hasta el tope `jornada_max_h` (regla 5b), pero `dormir` y las franjas de servicio mantienen su duración y, si la jornada no cabe en 24 h, es el trabajo el que se recorta: no hay forma de recortar el sueño o las comidas para producir más.
21. **Partidas muy largas:** los niveles están acotados (0–100). La ceniza solo crece, a la vista, sin sumidero en el MVP (0,06 m³ por invierno con 12 colonos; 0,36 m³ con k, regla 21): no se borra (pilar 3). La precisión de las sumas pequeñas es del ADR (tipo numérico determinista).

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Hora, paso, fases 1 a 3, franjas de ritmo | Aprobada; nos lista (horario, regla 6) |
| produccion/recursos-y-materiales | Fuerte | Reservas y consumos de comida y leña; entrada de ceniza | Aprobada; nos lista (leña, comida y ceniza, regla 12) |
| mundo/clima | Fuerte | Mínima local del día en la celda de microclima del sitio del hogar (ADR-0023) | Aprobada; nos lista |
| agua/hidrologia | Fuerte | Agua visible por celda; extracción | Aprobada; nos lista (W11) |
| logistica/almacenamiento | Fuerte | Almacenamientos con comida y leña libres | Aprobada; nos lista (leña; `comida` admitida en `pila_exterior`, regla 2) |
| colonos/ciclo-de-vida | Fuerte | Edad, nacimiento, muerte, familia | Aprobada. Contrato confirmado (muerte por privación y edad adulta: decisiones del usuario, 2026-11-27) |
| colonos/trabajo | Fuerte | Franjas de trabajo, disponibilidad, rendimiento | Aprobada. Contrato confirmado |
| colonos/transporte | Fuerte | Coste de camino, intención de ir, llegada | Aprobada (2026-11-30). Contrato confirmado (decisión del usuario, 2026-11-27; reglas 2, 6 y 8 de transporte: secuencia de destinos, motivo `necesidad`, coste de camino) |
| construccion/edificios | Débil en el MVP (sin ellos, todos al raso) | Viviendas y plazas | Aprobada. Contrato confirmado (asignación de plazas: decisión del usuario, 2026-11-27) |
| partida/inicio-y-fin | Débil | Campamento, existencias iniciales | Aprobada (campamento y existencias iniciales: decisiones del usuario, 2026-11-27; las cantidades naturales de `data/` se convierten con k al crearlas: E-B2) |
| colonos/atributos-y-habilidades | Débil | `jornada_referencia_h` (8 h) | Aprobada: coincide con la jornada vigente |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/trabajo | Fuerte | Franjas de trabajo, disponibilidad, rendimiento | Aprobada (lo lista) |
| colonos/ciclo-de-vida | Fuerte | Comando de muerte por privación; horas de agotamiento | Aprobada (lo lista) |
| colonos/salud | Fuerte | Niveles y estados de las necesidades | Sin especificación (el mapa sí lo lista) |
| colonos/animo | Fuerte | Niveles y estados; el hueco libre | Sin especificación (el mapa sí lo lista) |
| colonos/ocio | Fuerte | El hueco libre | Aprobada (lo lista) |
| colonos/nutricion | Fuerte | La necesidad de comida (qué cubre) y el consumo | Sin especificación; el mapa lo lista con recursos |
| produccion/cocina | Débil | La comida y la franja de servicio | Sin especificación |
| interfaz/avisos | Fuerte | Los dos tipos de aviso | Aprobada: los tiene en su catálogo (regla 6) |
| interfaz/capas-de-informacion | Fuerte | Panel del colono, resumen | Aprobada (`panel-del-colono.md`) |
| partida/guardado | Fuerte | Niveles, horas de agotamiento, plazas | Sin especificación |

El mapa de sistemas ya lista, en la fila 10, todas las dependencias de esta tabla (tiempo, recursos, avisos, generación, atributos, clima, hidrología, almacenamiento, edificios, ciclo de vida, trabajo y transporte).

## Parámetros (van a data/)
**Validación al arrancar.** Un valor fuera de rango se rechaza, sin recortarlo, con un mensaje que nombra el parámetro y la franja. Además:
- el horario cubre las 24 h, sin solapes ni huecos, con las franjas recorridas de forma cíclica (la noche cruza la medianoche);
- cada franja declara una actividad de la lista cerrada (dormir, servicio, trabajo, libre) y solo cubre necesidades que existen;
- hay al menos una franja `dormir` y su duración, por `descanso_recuperacion_h`, sostiene el descanso con plaza: `descanso_recuperacion_h × horas_dormir ≥ descanso_desgaste_h × (24 − horas_dormir)` (con los valores propuestos, `horas_dormir` ≥ 5,82 h; es la única condición sobre el sueño);
- `duracion_servicio_h` es múltiplo de `paso_mundo_s`;
- la duración de trabajo de toda jornada configurada está en (0, `jornada_max_h`] y `jornada_defecto_fin − jornada_defecto_inicio − duración de mediodia` ≤ `jornada_max_h` (D-B1);
- todo recurso con la etiqueta `combustible` declara `calor_pts_por_unidad` > 0;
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
| `jornada_defecto_inicio` / `jornada_defecto_fin` | 09:00 / 18:30 | múltiplos de `paso_mundo_s`; fin − inicio (módulo 24 h) > duración de `mediodia` | Jornada que come la tarde | Jornada que casi no produce | Regla 5b; F6 de atributos |
| `jornada_max_h` | 10 (horas de trabajo; provisional; defecto de 8 h, también provisional) | 8–12 | La jornada larga sale gratis (D31, pilar 2) | No hay jornada de producción | Regla 5b; validación de la jornada; `colonos/trabajo`, regla 35 |
| `fraccion_jornada_antes_comida` | 0,5625 (4,5 de 8 h) | 0,25–0,75 | La comida llega al final de la jornada | La comida llega al principio | Regla 5b |
| `factor_descanso_al_raso` | 0,6 | 0,3–1 | El refugio no importa | Los doce colapsan antes de la primera casa | F2; refugio |
| `agua_pts_por_l`, `comida_pts_por_kg` (por alimento) | 32 / 32 (grano y tuna fresca); tuna seca 128, fuera del rango, que pasa a 5–200 | 5–100 | Consumo mínimo, sin tensión de producción | Consumo disparado | F2; F6 |
| `calor_pts_por_unidad` de `lena` | 6.000 | 500–50.000 | La leña casi no pesa | El invierno vacía la pila en días | F2; F4 |
| `lena_inicial_campamento_m3` (para inicio y fin) | 1 (**natural**, provisional; lo ajusta el soak; `partida/inicio-y-fin` la convierte al mundo con k una sola vez al crear la existencia: 6,09 m³; E-B2) | > 0 | Sin presión de talar al empezar | Muertes por frío los primeros días | Requisito 8; F4 |
| `temp_confort_c` | 10 | 0–25 | Se quema leña todo el año | Solo hay calor en los inviernos más duros | F4; clima |
| `calor_desgaste_por_grado_h` | 0,6 | 0–5 | Cada helada es una crisis | El frío no se nota | F4 |
| `factor_calor_al_raso` | 1,5 | 1–3 | Vivir al raso es imposible | El refugio no se nota | F4 |
| `umbral_servicio` | 90 | 50–100 | Viajes por cualquier diferencia | Los colonos esperan a estar mal | Regla 10 |
| `umbral_urgente` | 30 | 10–60 | El trabajo se interrumpe a cada rato | El colono llega a la carencia sin atender | Regla 11 |
| `umbral_carencia` | 15 | 1–50 | Rinden mal casi siempre | El rendimiento no cae hasta casi 0 | F3; avisos |
| `factor_carencia` agua / comida / descanso / calor | 0,6 / 0,6 / 0,7 / 0,7 | 0–1 | La carencia no se nota | Un colono en carencia no produce | F3 |
| `horas_agotado_letal` agua / comida / calor | 72 / 192 / 72 (descanso: no letal); mata con «más de», contado en pasos | > 0 | La privación no mata | Un descuido mata a todos | Regla 19; ciclo de vida |
| `ceniza_m3_por_m3_lena` | 0,02 | 0,001–0,1 | La ceniza invade | Sin ceniza | F5; suelo |
| `masa_por_unidad_kg` de `ceniza` (kg/m³) | 600 (provisional hasta el soak) | 400–900 | Transportar ceniza pesa demasiado | Acarrear ceniza sale gratis | F2 de recursos; transporte |
| `litros_max_bebida`, `kg_max_comida`, `m3_max_quema` | 1,5 / 1 / 0,01 | > 0 | Un solo viaje cubre un día | Muchos viajes pequeños | F2 |
| `factor_consumo_nino` | 0,5 | 0,2–1 | Los niños no pesan | Los niños comen como adultos | F1 (el límite de la infancia es de ciclo de vida) |
| `nivel_inicial` | 100 | 50–100 | — | Empiezan con hambre | Regla 2 |
| `duracion_servicio_h` agua / comida / calor | 0,1 / 0,3 / 0,25 | 0,02–1 | Los servicios devoran el día | Ningún coste por servir | Reglas 10 y 11 |
| `dias_comida_inicial` (para inicio y fin) | 30 | 5–120 | Sin presión de producir comida al principio | Hambre al empezar | Existencias iniciales (decisión del usuario, 2026-11-27) |

**Unidades de `data/` y k** (E-B2, decisión del usuario, 2026-11-30): todo valor de este documento está en **unidades naturales** (por día natural, por servicio, por ración). `k` (`factor_calendario`) se aplica **solo** al retirar del mundo o al avanzar la simulación (el comando retira `k × cantidad`: F2; el desgaste y el consumo del día de juego son ×k) y, una vez, al crear las existencias iniciales a partir de una cantidad natural (`lena_inicial_campamento_m3`, `dias_comida_inicial`). Nunca se guarda en `data/` un valor ya multiplicado por k; los números con k de este documento (6,09 m³, 9,13 kg, 42,6 m³, 3.287 kg) son lo que **ve el mundo**, no lo que dice `data/`. Si un valor lleva k en el mundo, se escribe con sufijo `_mundo` solo en los informes, nunca en `data/`.

**Calibración de partida.** Con los valores propuestos, un adulto necesita 1,5 kg de comida y 3 l de agua por día natural, y un colono con plaza gasta 0,0168 m³ de leña por día de 3 °C; el mundo los retira × k (regla 21): 9,13 kg, 18,26 l y 0,1023 m³ por día de juego (Cambio admin 2026-11-30). El soak ajusta las cifras con las de cultivos y recolección, cuando existan.

**Para los modders:** el horario, los umbrales y las necesidades son datos. Un mod que añada una necesidad con nivel declara su fuente (recurso o actividad); el comportamiento lo pone este sistema.

## Requisitos visuales y sonoros
- **A mediodía, los trabajadores se ven entrar en su edificio de trabajadores y salir de él** (comedor de la jornada, regla 12); el viaje al comedor va en la franja de comida (`mediodia`) y no cuenta como horas del puesto (decisión del usuario, 2026-11-28, Q10); un genérico en ocio lo gestiona `colonos/ocio` (en el MVP, pasea).
- **El día se ve en los colonos** (principio transversal): salen de casa a la mañana, beben en la orilla, comen donde está la comida, vuelven al anochecer y duermen en su vivienda. Al raso se ve a los colonos tumbados junto al campamento (no hay interior de casa en el MVP).
- **La pila de leña es el calendario del invierno**: baja con el frío, con colonos que se detienen a su lado y un resplandor pequeño mientras queman. En la velada, el fuego de la noche (regla 15) se ve como un resplandor en la casa o en el campamento. La ceniza se ve como un montón gris junto a ella.
- **Carencia:** icono con texto sobre el colono («sed», «hambre», «agotamiento», «frío»), a cualquier distancia y de noche; nunca solo por color ni por forma. Es el estado crítico del aviso `colono_en_carencia`: la señal es del mundo, no del panel (principio transversal).
- **Rendimiento reducido:** el ritmo de trabajo del colono en carencia es más lento (lo dibuja `colonos/trabajo`).
- **Sonido (sin especificar, P):** crepitar de la leña al quemarla (sonido de entorno, nunca el único indicador). El sound-designer lo fija más adelante.

## Requisitos de interfaz
Todo es consulta; el jugador no tiene acciones en este sistema. Textos de claves de traducción, con plurales («1 colono», «3 colonos»), nunca solo por color.

**Panel del colono** (`interfaz/capas-de-informacion`):
- Las cuatro necesidades con nivel: número entero, barra y estado en texto (Cubierta, Urgente, En carencia, Agotada). El refugio: «Vivienda» con el edificio, o «Al raso».
- La actividad actual en texto («Trabajando», «Durmiendo», «Yendo a beber», «Comiendo»…) y el hogar.
- La temperatura mínima local de hoy en su hogar (el frío que lo afecta), de clima, solo hoy: es el valor del día ya publicado por clima (el que pesa hoy en el frío), rotulado «Mínima de hoy», no una previsión de la noche; clima la muestra desde `hora_muestra_minima` y el panel no la enseña antes (Cambio admin 2026-11-30, propuesta 10).
- Sin ninguna proyección: no hay «tiempo hasta» ni «se agotará» (regla 20).

**Lista de colonos:** una columna con la necesidad más baja y su estado, ordenable y filtrable por necesidad (también con el teclado).

**Resumen de la colonia** (`interfaz/capas-de-informacion`): existencias de comida y leña (de recursos), colonos sin plaza, colonos en carencia por necesidad, y el consumo de ayer de agua, comida y leña. No hay «días de comida». «Colonos sin plaza» es **sin plaza de vivienda** (condición de refugio, regla 16; los que duermen «al raso»); no cuenta otras plazas, como las de trabajo (Cambio admin 2026-11-30, propuesta 4).

**Cadencia y textos** (Cambio admin 2026-11-30, `panel-del-colono.md`, propuesta 11): necesidades declara en `data/` la **cadencia** (`diaria` o `paso`) de cada dato que lee el panel (niveles, estado, hogar, actividad) y publica el texto de actividad, de estado y de sus causas como **cadenas traducibles** (claves de traducción), no como texto fijo. La cadencia es de lectura de la interfaz y no cambia cuándo calcula este sistema; sus valores se fijan al implementar.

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
| `agua/hidrologia` | Regla 12 y W11: extracción por sistema (lo bebido no se aporta) | Regla 13 |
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
Las 16 primeras, resueltas por el usuario el 2026-11-27 (la recomendación). La primera revisión (D1 a D11) también la resolvió el usuario el 2026-11-27, con la recomendación en todas y aplicada en el texto (ver `revisiones.md`). Las preguntas 17 y 18, derivadas de esas decisiones, las resolvió el usuario el 2026-11-27 (abajo). Las preguntas 19 y 20, derivadas de la jornada por edificio (2026-11-28), quedaron resueltas el 2026-11-29 (J1 y la recomendada).

26. **[PREGUNTA] Abierta (2026-12-08), para cuando se revise esta especificación: ¿deben las horas letales seguir siendo «seguidas»?** (regla 19). Desde que la privación es la única muerte posible antes de los 30 (`colonos/ciclo-de-vida`), salir un momento de Agotada pone las horas a 0 y una carencia crónica no mata a un joven. Hasta que se decida, la regla 19 vale como está.

25. **Resuelta (decisión del usuario, 2026-12-03): agua bebida por un colono que muere antes de conocerse lo servido** (regla 13; ADR-0020 D7). Confirmada la recomendada: el agua servida se aporta igualmente en el primer paso diario posterior, a la celda del hogar que tenía. **Sustituida el 2026-12-24** (decisión del usuario): lo bebido no vuelve (regla 13).

19. **Resuelta (usuario, 2026-11-29, J1): jornada de un genérico** (regla 5b). La jornada es de la **zona urbana**, compartida por sus casetas (edificios de trabajadores); los genéricos la heredan. Sustituye a las opciones (a) y (c) anteriores (la del edificio asignado a la explotación; la de la caseta más cercana).
20. **Resuelta (aplicada la recomendada, 2026-11-29): ritmo de tiempo con jornadas propias** (regla 6). El ritmo (pesos de las franjas) solo sigue el horario por defecto; el día de un edificio con otra jornada no lo cambia (tiempo no mira a los colonos y las franjas dependen solo de la hora).
23. **Decisión del usuario, 2026-11-30: orden fijo de desempate de las necesidades** (regla 3): agua > comida > descanso > calor, en el orden de declaración de `data/`. Confirmada la recomendada aplicada en el cambio admin anterior.
24. **[PREGUNTA: aplicada la recomendada] Tope de jornada en horas de trabajo** (D-B1, regla 5b). El usuario decidió el tope y el defecto (10 h y 8 h, provisionales) sin decir si se miden sobre el intervalo o las horas de trabajo; se aplican a las horas de trabajo (el intervalo menos la pausa de comida), con lo que la jornada por defecto 09:00–18:30 sigue valiendo. Alternativa: medirlos sobre el intervalo (10 h = 8,5 h de trabajo).
22. **Resuelta (usuario, 2026-11-29): horas de trabajo de la jornada por defecto de edificio** (regla 5b, J2). Jornada por defecto 09:00–18:30: con la comida de `mediodia` (1,5 h) dentro quedan 8 h de trabajo, igual que `jornada_referencia_h` de atributos (que no cambia).
21. **Propuesta para el borrador de `colonos/trabajo` (no se toca desde aquí):** su regla «solo asigna trabajo dentro de las franjas `trabajo` del horario» pasa a «dentro de las franjas `trabajo` del puesto» (regla 5b).

17. **Aplazada (decisión del usuario, 2026-11-27): varios combustibles.** D6 declara la etiqueta `combustible` con puntos por unidad; en el MVP solo hay `lena`. Qué combustible usa el colono si hay varios se decide cuando se especifique el carbón vegetal (D35); no cambia ninguna regla del MVP.
18. **Resuelta (usuario, 2026-11-27): destino en una franja de servicio sin nada que atender.** En su hogar, como en `libre` (regla 28.5): es tiempo libre y no se pierde trabajo.

1. **Resuelta (usuario, 2026-11-27): cómo se acorta la jornada** (D31; es también la pregunta 1 de `partida/tiempo`, ya aplicada allí, caso 9). El MVP trae la jornada fija (8 h, regla 7). Cuando llegue D31, se recorta siempre por el final de una franja de trabajo (nunca por el principio) y tiempo acepta el ritmo de esa hora libre (peso 0,6, su caso 9); el disparador se decide con ánimo y ocio.
2. **Resuelta (usuario, 2026-11-27): dónde duermen al empezar.** `partida/inicio-y-fin` da un campamento (un punto del valle) y los doce duermen al raso con `factor_descanso_al_raso` = 0,6 (el séptimo anochecer llegan a carencia: CA-18).
3. **Resuelta (usuario, 2026-11-27): asignación de plazas de vivienda.** Estable: nadie con plaza la pierde; cada plaza nueva va al colono sin plaza de menor identificador, con las familias juntas si ciclo de vida publica quién es familia de quién. Una vivienda por colono; hasta entonces, por identificador.
4. **Resuelta (usuario, 2026-11-27): dónde se guarda la comida en el MVP.** `pila_exterior` admite `comida` (sin tope por defecto); no se crea un tipo nuevo ahora. Es un cambio a `logistica/almacenamiento` (aprobada), ya aplicado (su regla 2).
5. **Resuelta (usuario, 2026-11-27): quién define `comida` y `ceniza`.** Esta especificación, como mínimos (regla 26); `colonos/nutricion` añade alimentos con la etiqueta `alimento`. La ceniza no se guarda en el MVP (queda en montón).
6. **Resuelta (usuario, 2026-11-27; confirmada el 2026-11-29): muerte por privación.** Este sistema emite el comando de muerte al superar `horas_agotado_letal` (determinista, sin azar). No se convierte en un riesgo ponderado.
7. **Resuelta (usuario, 2026-11-27): fuente de agua en el MVP.** El agua visible del valle (Con agua o Inundado), sin calidad; pozos y agua acarreada con `agua/obras-hidraulicas`; calidad con `colonos/salud`; el colono devuelve el agua con un aporte diario a su hogar (W11). **La devolución se sustituye el 2026-12-24** (decisión del usuario): el agua bebida desaparece del origen y no vuelve (regla 13).
8. **Resuelta (usuario, 2026-11-27): qué temperatura mide el frío.** La mínima local del día en el sitio del hogar (una lectura por colono y día, F4).
9. **Resuelta (usuario, 2026-11-27): `lena_arranque_min_m3` de generación.** Subirlo de 3 a 5. Es un cambio de `mundo/generacion-del-mapa` (aprobada), ya aplicado (Parámetros).
10. **Resuelta (usuario, 2026-11-27): niños y edad adulta.** `factor_consumo_nino` = 0,5; el límite de la infancia (14) lo confirmó ciclo de vida como `edad_fin_infancia_anios` y necesidades lo lee de la etapa (2026-11-29).
11. **Resuelta (usuario, 2026-11-27): avisos de la regla 24.** Adoptar `colono_en_carencia` (crítico, icono con texto) y `sin_existencias` (informativo), ya añadidos al catálogo de `interfaz/avisos` (aprobada). Sin aviso de falta de refugio.
12. **Resuelta (usuario, 2026-11-27): quién mueve al colono hacia la fuente.** Este sistema emite la intención (destino y motivo); `colonos/transporte` la ejecuta; trabajo cede al colono mientras dure. Contrato confirmado por `colonos/transporte` (2026-11-30): la intención de necesidad sustituye a la vigente y no se recuerda, quien la emitió la reemite.
13. **Resuelta (usuario, 2026-11-27): existencias iniciales.** `partida/inicio-y-fin` da comida para `dias_comida_inicial` = 30 días de la colonia (540 kg con 12 colonos; 3.287 kg desde el Cambio admin 2026-11-30, × k) y la leña de arranque de generación; el soak lo calibra.
14. **Resuelta (usuario, 2026-11-27): trabajo extra y descanso.** Nada en el MVP: el descanso baja igual trabajando que no (F1); si el trabajo duro hubiera de cansar más, entra con `colonos/animo`.
15. **Resuelta (usuario, 2026-11-27): consumo de ayer en el resumen.** Se muestra (dato pasado); el consumo de hoy y los días que quedan, no (regla 20).
16. **Resuelta (usuario, 2026-11-27): calibración conjunta de niveles y horas letales.** Se calibran con el soak cuando existan cultivos, recolección y ciclo de vida, revisando si la muerte por frío o por sed llega demasiado deprisa.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — el orden «antes lo que antes se estropea» se aplica dentro del almacenamiento elegido; la fuente sigue siendo la más cercana (regla 12)]` La propuesta también decía «fruta fresca, fruta seca y grano, en ese orden» sin hablar de almacenamientos.
- `[PREGUNTA: aplicada la recomendada — una ración es de un solo alimento; si queda poco, es parcial (regla 29)]` No está decidido si una ración mezcla alimentos.
- `[PREGUNTA: aplicada la recomendada — el rango seguro de `comida_pts_por_kg` sube a 5–200]` La tuna seca (128) queda fuera del rango 5–100 de F2.
