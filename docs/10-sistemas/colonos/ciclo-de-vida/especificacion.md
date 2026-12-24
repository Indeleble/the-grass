---
titulo: Ciclo de vida
sistema: colonos/ciclo-de-vida
estado: aprobado
fecha: 2026-12-08
relacionados:
  - docs/10-sistemas/colonos/ciclo-de-vida/propuesta-sexo-y-orientacion-2026-12-06.md
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/colonist-attributes.md
  - docs/00-vision/borradores/medicine.md
  - docs/00-vision/borradores/colonist-mood.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/ecologia/vegetacion/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/colonos/trabajo/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/colonos/ciclo-de-vida/pruebas.md
---

# Ciclo de vida

## Resumen
Cada colono nace, crece por cinco etapas (infancia, adolescencia, adultez, madurez y vejez) y muere. La edad es una función del calendario. La muerte llega por dos vías: la privación prolongada que dicta `colonos/necesidades` (determinista) y, desde los 30 años, un riesgo diario que depende de la edad, de la Salud del colono y de si pasa carencias. Antes de esa edad solo se muere por una causa explícita y visible (decisión del usuario, 2026-12-08). La esperanza de vida no es un número: sale de esas condiciones (con los valores propuestos, unos 63 años). Cada colono nace con un sexo (mujer u hombre) y una orientación (heterosexual, homosexual o bisexual). Los adultos sin pareja se emparejan solos, cada uno según su orientación; las parejas de una mujer fértil y un hombre conciben si no pasan carencias y hay sitio para el hijo, y el hijo nace tras una gestación. Por cada difunto se planta un árbol de una especie viable en la zona **Bosque de difuntos**, un tercer tipo de zona que delimita el jugador (decisión del usuario, 2026-11-27); si el árbol muere, el árbol muerto o su tocón dejan ver el sitio y el jugador puede replantarlo. Los bosques funerarios no tienen bonus propio: sus efectos son los de los árboles que viven. El jugador no actúa sobre nadie: crea las condiciones (comida, casas con plazas libres, agua cerca, un bosque de difuntos donde el árbol prospere) y ve el resultado en la colonia y en el paisaje.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `partida/tiempo, colonos/atributos-y-habilidades, colonos/necesidades (fuertes); ecologia/vegetacion (fuerte, para el árbol del difunto); produccion/zonas (fuerte, para la zona Bosque de difuntos: propuesta de tercer tipo de zona, ni urbana ni de explotación); interfaz/avisos (débil); colonos/trabajo, colonos/salud, colonos/animo, partida/inicio-y-fin, partida/guardado (contratos provisionales)` · Pilares: `Pilar 5. Una comunidad de generaciones; Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción
- §6 Ciclo de vida: «Infancia, adolescencia, adultez, madurez, vejez y muerte probabilística. Los niños consumen y no trabajan. Hay nacimientos y emparejamientos. La esperanza de vida es una estadística emergente de las condiciones de la colonia, no un número fijo.»
- §6 Muerte y duelo (D15, D28, D36): un árbol por difunto; bosques funerarios con «algo de ánimo y de ecología»; el árbol se elige entre especies viables para el sitio, puede morir y entonces el sitio queda marcado y se puede replantar. «Quién elige el lugar se decide en la especificación de ciclo de vida» (descripción, D36). **Decidido por el usuario (2026-11-27):** habrá una zona específica, «Bosque de difuntos», que delimita el jugador; el sistema planta en ella (reglas 19 y 20). Es un tercer tipo de zona, ni urbana ni de explotación (modelo de trabajo, pregunta 14).
- §3 Generacional: «Una colonia que no cuida a sus jóvenes puede colapsar». §4 (Fracaso, D4): la única derrota es la extinción.
- §6 Escala (D2): hasta unos cientos de colonos, cada uno con nombre, edad, familia y trayectoria. §6 Inicio: 12 colonos de 16 a 45 años (B).
- §9: sin microgestión de colonos; criterio del usuario (2026-11-25): se avisa del estado, nunca de la predicción.
- Pilares: 5 (la comunidad de generaciones: el individuo con trayectoria), 1 (el árbol vive o muere según el valle; sin bonus plano de los bosques funerarios), 2 (condiciones, no órdenes), 3 (el difunto no desaparece: se vuelve árbol). Pilares, «No cumple» del 1: «un bonus plano de biodiversidad por bosque funerario».
- Borradores de entrada: `colonist-attributes.md` (tabla de etapas de edad, herencia), `medicine.md` (amenazas ambientales: la salud entrega un riesgo), `colonist-mood.md` (ritual del árbol y duelo: son de `colonos/animo`, no de este sistema).
- Contratos recibidos (aprobados con partes provisionales): `colonos/atributos-y-habilidades` (edad que se lee en cualquier momento, edad al morir, nacimiento con dos padres, etapas visibles, ver a los padres, Salud efectiva) y `colonos/necesidades` (comando de muerte por privación, edad en que se deja de ser niño, familia).

## Visión general
Este sistema es la ficha civil y el reloj biológico de cada colono: cuándo nació, quiénes son sus padres, con quién vive, cuántos años tiene, si está vivo y, si no, cuándo y por qué murió. Es dueño de la **edad**, del **nacimiento** y de la **muerte** (mapa de sistemas, ciclos 4 y 10). Atributos es dueño de los valores (qué tan fuerte es un colono de 60 años); necesidades, de si tiene hambre; trabajo, de qué hace. Ciclo de vida solo dice quién existe, cuántos años tiene y cuándo deja de existir.

No tiene procesos por paso: la edad es una función del contador de `partida/tiempo`, y todo lo demás ocurre una vez al día de juego en el paso diario (fase 3) o al aplicarse un comando (fase 1). Es barato aunque haya cientos de colonos a 50x.

El jugador no le da órdenes. Influye al crear condiciones: la pareja concibe si no pasa hambre y hay una plaza libre en su casa; un niño sin comida muere antes; un bosque de difuntos delimitado donde el agua llega deja un bosque que prospera. Sin este sistema los colonos serían trabajadores eternos y no habría generaciones (pilar 5).

## Fantasía del jugador
Tres momentos (P; el usuario los confirma o los cambia al revisar):
- **El primer niño.** Tras unas estaciones, dos de los doce fundadores se han emparejado. Un día, a 1x, ve a un colono pequeño salir de la casa nueva. No hubo aviso: el jugador había dejado una plaza libre y comida de sobra. Sale en la lista de la colonia con sus padres enlazados.
- **El árbol.** El jugador ha delimitado una franja junto al río como Bosque de difuntos. Muere una anciana, la primera: en esa franja aparece una plántula. Años después, ese chopo es el más alto de la orilla y tiene otros cinco a su alrededor. El jugador no eligió ningún árbol ni a quién enterrar donde: delimitó el lugar y acercó el canal. Otro árbol, plantado en un tramo seco de la zona, se secó: queda un tocón gris. El jugador puede replantarlo, o dejarlo.
- **La generación.** A 50x, en un par de horas reales, los hijos de los fundadores son adultos con oficio, los fundadores son ancianos que andan despacio, y la lista de fallecidos tiene sus nombres. La colonia cambió de manos sin que nadie diera una orden.

Referencias: Banished (la población nace de la comida y las casas) y la comunidad pequeña en que cada persona cuenta.

## Diseño detallado
### Reglas

**A. La ficha del colono**
1. **Identidad.** Cada colono tiene un identificador entero estable, creciente y nunca reutilizado (los muertos conservan el suyo), su **sexo** y su **orientación** (regla 12; decisión del usuario, 2026-12-05), un **nombre** (regla 12b; los nombres pueden repetirse), su `contador_nacimiento` (en días naturales, puede ser negativo en los fundadores), sus padres (los dos, o ninguno en los fundadores) y su pareja actual. Sexo, orientación y nombre se fijan al crear la ficha y no cambian nunca. Los tres se guardan en la ficha (decisión del usuario, 2026-12-06, S4). Los hijos de un colono se derivan de los padres de los demás, no se guardan.
2. **Estado vital.** Un colono está **Vivo** o **Fallecido**. Fallecido guarda la fecha de muerte (el contador), la edad con que murió y la causa, y no cambia más: no tiene posición ni actividad, no ocupa plaza, no está en ninguna lista de trabajo y deja de contar en la población. Su ficha, sus padres y sus hijos se conservan siempre (para la herencia: atributos, regla 7 y caso 12; y para ver a los padres: atributos, requisito 9).
3. **Sin cadáver.** El difunto desaparece del mundo en el paso en que se aplica su muerte (este sistema emite el comando de retirada a transporte en ese mismo paso: C-A5); su memoria es el árbol (regla 20). Es una simplificación de esta versión (D15: el ritual es un detalle): no hay entierro ni cuerpos.

**B. La edad y las etapas**
4. **Edad.** `edad = (contador_de_dias_naturales − contador_nacimiento) / 365,25` años (F1). No se guarda: es una función del contador de `partida/tiempo` que se evalúa al leer (tiempo, regla 5). Quien la lee usa el contador que ve: fases 1 y 2, el del inicio del paso; fases 3 a 6, el del final (tiempo, «Contador y fecha dentro del paso»). La de un Fallecido es la edad al morir. Los colonos del año 1 tienen una edad `0,25 días de juego` (1,52 días naturales) por detrás del calendario (tiempo, regla 5): se acepta.
5. **Cinco etapas** (B: `colonist-attributes.md`, tabla de ciclo de vida). Son etiquetas calculadas de la edad, no se guardan:

   | Etapa | Edad (con los valores propuestos) | Qué cambia |
   |---|---|---|
   | Infancia | 0 a menos de `edad_fin_infancia_anios` (14) | No trabaja (`capacidad_laboral` 0). Consume la mitad de agua y comida (necesidades, F1) |
   | Adolescencia | 14 a menos de `edad_fin_adolescencia_anios` (17) | Trabaja con capacidad 0,7 (B: −30 % de eficiencia). Aún no se empareja |
   | Adultez | 17 a menos de `edad_inicio_declive_anios` de atributos (46) | Capacidad plena. Se empareja y tiene hijos |
   | Madurez | 46 a menos de `edad_declive_fuerte_anios` de atributos (56) | Capacidad plena; los atributos físicos empiezan a declinar (atributos, F1) |
   | Vejez | 56 en adelante | Capacidad plena en el sistema; los atributos físicos declinan con fuerza y el riesgo de morir sube (F2) |

   El inicio de la madurez y de la vejez **no se repite aquí**: son `edad_inicio_declive_anios` y `edad_declive_fuerte_anios` de atributos, para que el cuerpo que ve el jugador sea el del declive que sufre (un único dueño del número).
6. **Capacidad laboral.** Cada etapa declara en `data/` su `capacidad_laboral` (0 en la infancia, 0,7 en la adolescencia, 1 en las demás). Este sistema la publica por colono; `colonos/trabajo` la multiplica por su eficiencia y no asigna puesto a quien tiene 0 (requisito a trabajo). Qué tareas son «ligeras» para un adolescente lo decide trabajo. **No hay jubilación**: un colono mayor sigue disponible mientras viva; lo que lo saca de un puesto es el declive de sus atributos, que ya pondera la asignación (atributos, requisito 1).
7. **Edad en que se deja de ser niño.** `edad_fin_infancia_anios` (14) es el dueño único del número que necesidades llama `edad_adulta_anios` (su F1 y su requisito 6): confirma el valor provisional de necesidades. Se propone que necesidades deje de tener el parámetro y lea la etapa (Requisitos para otros sistemas).

**C. La muerte**
8. **Un solo camino.** Toda muerte es el comando `morir(colono, causa)`, que este sistema atiende en la fase 1 de un paso. Lo emiten `colonos/necesidades` (privación, regla 9) y este sistema (sorteo, regla 10, con la causa `natural_causes`); `colonos/salud` lo hará con enfermedad y accidentes. Un mod de código puede emitirlo con su propia causa a cualquier edad. Al aplicarse: el colono pasa a Fallecido con esa fecha, edad y causa; si estaba embarazada, la gestación se pierde; si tenía pareja, esta queda viuda (regla 14); se libera su plaza, su puesto y sus reservas (cada sistema reacciona al evento de muerte: para necesidades, su caso 7); se emite el plantado de su árbol (regla 19); y si era el último colono vivo, la colonia se extingue (regla 23). Si el colono ya es Fallecido, el comando se rechaza sin cambiar nada (error de su emisor, tiempo, regla 10); no da aviso.
9. **Privación** (contrato de necesidades, regla 19). Recibe el comando con la necesidad como causa (`privacion_agua`, `privacion_comida`, `privacion_calor`) y lo aplica. En el MVP es **determinista**: no hay azar en esa muerte (decisión del usuario, 2026-11-27, pregunta 7). Las horas de agotamiento y su umbral son de necesidades.
10. **Riesgo diario de muerte** (la «muerte probabilística» de §6). En el paso diario (fase 3) y en orden de identificador, cada colono Vivo sortea una muerte con la probabilidad `p` de F3, derivada de su **riesgo anual** (F2): una tabla por edad, modulada por su **Salud efectiva** (atributos, F1: contrato de atributos) y por si pasa **carencias** (decisión del usuario, 2026-11-27, pregunta 8), más el riesgo extra que entregue `colonos/salud` (cero en el MVP). **Por debajo de `mortality_free_until_age_years` (30) el riesgo anual es 0** (F2): ningún colono más joven muere en este sorteo, ni con Salud mala, ni con carencias, ni con riesgo extra (decisión del usuario, 2026-12-08). El sorteo usa una tirada derivada de la clave (semilla, colono, día, propósito `muerte`), nunca de un flujo secuencial, así que no depende del orden. Si sale muerte, el sistema emite `morir(colono, natural_causes)`.
11. **La esperanza de vida es emergente.** No hay edad máxima ni esperanza de vida en `data/`: se mide (F8). Cambia con las muertes por privación a cualquier edad; desde los 30, además, con la Salud (herencia y declive) y con las carencias (comida, agua, calor, descanso); y cambiará con enfermedades y accidentes de salud. La interfaz muestra la edad media al morir de los fallecidos (dato pasado), nunca una esperanza proyectada (regla 25).

**D. Parejas y nacimientos**
12. **Sexo y orientación** (decisión del usuario, 2026-12-05; sustituye a la de la pregunta 5). Al crear la ficha de un colono (al nacer o al crear a los fundadores) se fijan:
    - su **sexo**: `mujer` con probabilidad `prob_mujer`, `hombre` en otro caso, por clave (semilla, colono, `sexo`);
    - su **orientación**: `heterosexual`, `homosexual` o `bisexual`, por sorteo ponderado con `pesos_orientacion`, por clave (semilla, colono, `orientacion`), en ese orden.

    El sexo no se hereda ni depende del de los padres; la orientación tampoco. **Solo una mujer puede gestar.** Un hijo necesita una pareja de una mujer y un hombre, los dos fértiles (F6; la fertilidad del hombre, S7). No hay más valores de sexo ni de orientación en el MVP; las listas de valores son cerradas (no son datos).

    **Compatibilidad.** Un colono **admite** a otro si su orientación lo permite: heterosexual, al de otro sexo; homosexual, al del mismo sexo; bisexual, a cualquiera. Dos colonos son **compatibles** si cada uno admite al otro.

    | | Mujer het. | Mujer hom. | Mujer bi. | Hombre het. | Hombre hom. | Hombre bi. |
    |---|---|---|---|---|---|---|
    | **Mujer het.** | no | no | no | sí, con hijos | no | sí, con hijos |
    | **Mujer hom.** | no | sí | sí | no | no | no |
    | **Mujer bi.** | no | sí | sí | sí, con hijos | no | sí, con hijos |
    | **Hombre het.** | sí, con hijos | no | sí, con hijos | no | no | no |
    | **Hombre hom.** | no | no | no | no | sí | sí |
    | **Hombre bi.** | sí, con hijos | no | sí, con hijos | no | sí | sí |
12b. **Nombre.** El nombre sale de una de tres listas de `data/`, únicas para todos los idiomas (decisión del usuario, 2026-12-05, T6 y N1c): `nombres_mujer`, `nombres_hombre` y `nombres_neutros`. Un colono **heterosexual** toma la lista de su sexo; uno **homosexual** o **bisexual**, la neutra (N1d). Se sortea por clave (semilla, colono, `nombre`) sobre la lista que le toca, después de fijar sexo y orientación. Sin apellidos; el hijo no hereda nombre; los nombres pueden repetirse.

    **Consecuencia que se debe conocer:** un nombre de la lista neutra dice al jugador que ese colono no es heterosexual, y uno de las otras dos listas, que lo es. La orientación queda a la vista en el nombre aunque el panel no la muestre (pregunta 5).
13. **Formación de parejas** (sin intervención del jugador; sin afinidad, que D9 aplaza). En el paso diario, tras las muertes (**los sorteados para morir ese día no participan**: no sortean pareja ni son candidatos; C17, decidido por el usuario, 2026-11-29), cada colono Vivo sin pareja, con `edad ≥ edad_pareja_min_anios`, fuera del luto (regla 14) y no emparejado ya ese día, en orden de identificador, sortea con la probabilidad de F4, con la tirada por clave (semilla, colono, día, `pareja`). Si sale, elige pareja entre los colonos disponibles que cumplan: Vivos, sin pareja, con `edad ≥ edad_pareja_min_anios`, fuera del luto, con diferencia de edad ≤ `diferencia_edad_max_anios` sin parentesco impedido (ascendientes, descendientes y hermanos; decisión del usuario, 2026-11-27, pregunta 9) y compatibles con él por orientación (los dos se admiten: regla 12 y tabla de compatibilidad); la elección es una tirada por clave (semilla, colono, día, `pareja_elige`) sobre la lista de candidatos ordenada por identificador (todos los candidatos compatibles pesan lo mismo: pregunta 6; decisión del usuario, 2026-12-06, S6). Una pareja son dos colonos; no hay más de una pareja por colono; no hay separación. Si no hay ningún candidato compatible, no se forma pareja ese día. La orientación decide quién es candidato, no a quién se prefiere (la afinidad sigue aplazada por D9).
    - Un colono puede quedarse **sin pareja toda la vida** por falta de candidatos: sexos descompensados por el azar, o un homosexual sin otro compatible en una colonia pequeña.
    - Una pareja del mismo sexo no se separa y no tiene hijos: un bisexual emparejado con alguien de su sexo no tendrá hijos.
14. **Viudedad.** Si un miembro muere, el otro queda sin pareja y no sortea nueva pareja durante `espera_viudedad_anios` (años). El duelo de ánimo es de `colonos/animo`.
15. **Concepción.** En el paso diario, para cada pareja **de una mujer y un hombre**, los dos Vivos y sin gestación en curso (en orden del identificador menor de la pareja), **la mujer** concibe con la probabilidad de F5 (que usa la fertilidad de la mujer y la del hombre), con la tirada por clave (semilla, gestante, día, `concepcion`), si:
    1. han pasado `espera_posparto_anios` desde su último parto;
    2. ninguna necesidad con nivel de la gestante está En carencia o Agotada (estado al cierre del día, de necesidades);
    3. su hogar puede acoger al hijo: es una vivienda con al menos una plaza libre (de necesidades) o es el campamento con al menos una plaza libre de las `plazas_campamento` (de `partida/inicio-y-fin`) (decisión del usuario, 2026-11-27, pregunta 6; E-A10 de la revisión cruzada: el campamento también tiene tope, para que la carencia no sea el único freno; decisión del usuario, 2026-11-30, pregunta 20; valor 12 en `partida/inicio-y-fin`, provisional hasta el soak). **Sin reserva** (C18, decidido por el usuario, 2026-11-29): la plaza solo se comprueba al concebir; en la gestación no se reserva. Al nacer, necesidades da prioridad al hijo para la plaza libre de sus padres (su requisito 10) y, si no queda ninguna, aplica su regla de colono sin plaza.
    4. **ninguno de los dos** está sorteado para morir ese día (C17; decisión del usuario, 2026-12-06, pregunta 11: simétrica con la mujer): quien muere ese día no concibe.

    Una pareja de dos mujeres o de dos hombres no sortea concepción (decisión del usuario, 2026-12-05, N1b). **C19 queda sin objeto:** en una pareja con hijos solo hay una persona que puede gestar. En esta regla y en las siguientes, «la gestante» es la mujer de la pareja.
    Al concebir, la pareja queda con una gestación que termina en `gestacion_dias_naturales` días naturales (reloj natural: tiempo, regla 4; con los valores propuestos, el parto cae en el cierre del día de juego 46 tras la concepción: 45 × 6,0875 = 273,9375 < 274). No hay efecto sobre el trabajo ni las necesidades durante la gestación en el MVP.
16. **Parto.** El paso diario cuyo contador alcanza el fin de la gestación emite `nacer(hijo, padre, madre, contador)` y deja a la gestante disponible tras `espera_posparto_anios`. Un parto es un hijo (no hay mellizos en el MVP). El `contador_nacimiento` es el del cierre del día que lo emite. **Una gestante sorteada para morir ese día no emite `nacer`** (la gestación se pierde, caso 2; C17). El comando se aplica en la fase 1 del paso siguiente, **y en la fase 1 las muertes del sistema se aplican antes que los nacimientos** (C17); en ese momento este sistema crea la ficha con un identificador nuevo (siguiente entero libre, en el orden de las parejas), **sortea su sexo y su orientación (regla 12), le pone nombre (regla 12b)**, y avisa a atributos, que calcula los innatos (F3 de atributos) en la misma fase 1, antes de que nadie lea al colono (respuesta a la pregunta 3 de atributos, subcaso 1). El hijo nace con los niveles de necesidades en `nivel_inicial` y el hogar de sus padres (necesidades, regla 16 y caso 8). En `nacer(hijo, padre, madre, contador)`, la madre es la gestante y el padre, el hombre de la pareja en el momento de concebir.
17. **Condiciones, no órdenes.** El jugador no puede: emparejar a nadie, impedir ni provocar un embarazo, elegir el nombre, la edad, el sexo ni la orientación de un colono, ni matar o salvar a nadie. Lo que sí influye, de forma indirecta: la comida, el agua y la leña que evitan carencias, las plazas libres en las casas y su cercanía, y todo lo que mejore la Salud (salud, después).

**E. El árbol del difunto** (D15, D28, D36)
18. **El bosque funerario no tiene mecánica propia.** Este sistema planta un árbol por difunto y nada más. Lo que dé de ánimo o de ecología un grupo de esos árboles lo dan los árboles vivos que hay (vegetación: cobertura, sombra, hojarasca; ánimo: lo que lean del paisaje). No hay bonus plano ni contador de «bosque funerario» (pilares, 1, «No cumple»).
19. **Zona «Bosque de difuntos» y plantado al morir** (decisión del usuario, 2026-11-27, pregunta 1; el plantado lo hace el sistema, sin colono: decisión del usuario, 2026-11-27, pregunta 2).
    - **La zona.** El jugador delimita una o varias zonas de tipo **Bosque de difuntos**. Es un **tercer tipo de zona**, ni **urbana** ni **de explotación** (decisión del usuario, 2026-11-27, modelo de trabajo, pregunta 14; sustituye a la propuesta anterior de un tipo sin plazas). Su función la define este sistema: dice *dónde* se plantan los árboles de los difuntos. No tiene aforo, dominio, edificios, subzonas ni pilas (como zona urbana), ni procesos, capacidad, `m2_por_trabajador` ni asignación a zonas urbanas (como zona de explotación), y nunca recibe colonos: no entra en el reparto de `colonos/trabajo`. **No solapa ninguna zona** (decisión del usuario, 2026-11-28, Q3): una celda del Bosque de difuntos no es a la vez de una zona urbana, de una zona de explotación ni de otro Bosque; delimitar o ampliar un Bosque sobre celdas de otra zona (o al revés) se rechaza con un error que las nombra, como en zonas (regla 1). No hay microgestión por difunto (pilar 2): el jugador decide dónde está el bosque, no qué árbol ni para quién. Delimitar, ampliar, reducir o borrar la zona es una orden de zona (`produccion/zonas`, requisito 20: propuesta de tipo de zona nuevo). Los árboles ya plantados son de vegetación y siguen su ciclo aunque la zona se reduzca o se borre (pilar 3).
    - **Plantado.** Al aplicarse una muerte, este sistema elige sitio y especie dentro de las zonas Bosque de difuntos (regla 20, F7) y envía a vegetación el comando `plantar(especie, celda, etiqueta = difunto)` en ese mismo paso (se aplica en la fase 1 del siguiente: el árbol existe a lo sumo un paso después). **Reservar y comprobar** (C16, decidido por el usuario, 2026-11-29): las celdas con un `plantar` emitido y aún sin aplicar **no son candidatas** y `distancia_min_m` se mide también desde sus puntos; en el paso diario siguiente, si no existe ninguna planta nueva con la etiqueta del difunto (en un replantado, la planta anterior, muerta o tocón, no cuenta), el difunto vuelve a pendientes. Sin contratos nuevos con vegetación (aprobada).
    - **Pendientes.** Si no hay ninguna zona Bosque de difuntos, si ninguna tiene una celda libre para plantar (zona llena o sin sitio utilizable), o si vegetación rechaza el comando (celda ocupada por una carrera), el difunto queda en una **lista de árboles pendientes**. El sistema la reintenta en cada paso diario, por identificador de difunto, hasta que se planta: cuando el jugador delimita o amplía una zona, o cuando una celda queda libre (por ejemplo, al talar), los pendientes se plantan en el paso diario siguiente. Mientras tanto no hay árbol y el jugador no recibe ningún aviso (sin predicciones; el estado «pendiente» se ve en la ficha del difunto). **Sin sitio, el árbol queda pendiente** (decisión del usuario, 2026-11-28, Q13): solo espera; no hay respaldo fuera de la zona ni por tiempo.
20. **Sitio y especie** (decisión del usuario, 2026-11-27, preguntas 1 y 3). Las **candidatas** son las celdas libres para plantar (vegetación) de todas las zonas Bosque de difuntos (tercer tipo de zona, regla 19), **juntas**: con varios Bosques, se elige la mejor celda de todos (decisión del usuario, 2026-11-28, Q14; empate: menor índice de celda). Como el Bosque no solapa ninguna zona (Q3), no hay celdas de otras zonas ni edificios o pilas dentro de él. El sitio es la candidata donde la mejor especie funeraria tiene la mayor viabilidad `v` (vegetación, F3; empate: la celda de menor índice). La especie se elige entre las funerarias (la lista de `data/`) con `v ≥ v_min_funeraria` en esa celda, por sorteo ponderado por `v` con una tirada por clave (semilla, difunto, `especie_funeraria`), en orden de identificador de especie. Si ninguna llega al mínimo en la mejor celda, se planta la de mayor `v` en ella: el árbol del difunto **puede morir** (D36; vegetación, regla 17, no mira la viabilidad). No se rechaza ni se evita una zona de baja viabilidad: la delimitó el jugador y el valle decide (sin prohibir ni predecir). Todo es determinista y depende solo de la semilla y del estado.
21. **El sitio se recuerda.** Cada difunto guarda su **sitio funerario**: la celda y el identificador del árbol (vegetación lo expone por la etiqueta del comando). El estado del árbol (vivo, muerto en pie, tocón o desaparecido) es el de vegetación (su regla 13): el árbol muerto o su tocón **marcan el sitio en el mundo**, sin marca de interfaz (pilares, pilar 5; decisión del usuario, 2026-11-26). Cuando el árbol desaparece (pasa `anios_tocon`), el sitio sigue en la ficha del difunto, pero ya no hay nada en el mundo: es la consecuencia de no replantar.
22. **Replantar** (decisión del usuario, 2026-11-27, pregunta 4). El jugador puede ordenar «replantar» sobre el árbol muerto, el tocón o el sitio de un difunto cuyo árbol no vive. La orden es del jugador (entra en el registro de órdenes; tiempo, regla 10), actúa sobre un sitio y no sobre un colono. Se valida al aplicarse: el árbol anterior no está vivo y el difunto es de esta colonia. Se elige especie y celda como en la regla 20 (la celda del sitio anterior es candidata solo si vegetación la da libre para plantar), y se envía `plantar` con la misma etiqueta. Si no hay celda candidata (sin zona o zonas llenas), el difunto pasa a pendiente (regla 19) y la orden no se pierde. El árbol nuevo reemplaza al anterior como árbol del difunto: el sitio apunta al nuevo. Si el árbol está vivo, la orden se rechaza. El tocón o el árbol muerto no se talan: siguen su ciclo de vegetación (regla 13). La planta nueva es la que dice vegetación: una plántula.
23. **Extinción** (D4). Si al aplicarse una muerte no queda ningún colono Vivo, este sistema publica el estado **Colonia extinta**. El último difunto tiene su árbol como los demás (regla 19: el mundo sigue). Qué pasa después (el fin de la partida, qué se muestra) es de `partida/inicio-y-fin`, que lee ese estado. No hay otra condición de derrota.
24. **Fundadores** (los crea `partida/inicio-y-fin`). Este sistema ofrece `crear_colono_inicial(edad)`: crea la ficha de un fundador con la edad dada (su `contador_nacimiento` es `−edad × 365,25`), sin padres ni pareja, con sexo, orientación y nombre fijados como en un nacimiento (reglas 12 y 12b), cada uno por su tirada por clave; atributos le da los innatos (F8 de atributos). La firma `crear_colono_inicial(edad)` no cambia: `partida/inicio-y-fin` no elige sexo ni orientación. Sorteo por fundador y sin forzar nada (decisión del usuario, 2026-12-06, S3). El número y las edades lo decide inicio y fin (B: 12 colonos de 16 a 45). Los fundadores no tienen parentesco entre sí en el MVP (decisión del usuario, 2026-11-27, pregunta 9).
25. **Sin predicciones** (criterio del usuario, 2026-11-25). Este sistema publica lo que ya pasa: edades, parejas, gestaciones en curso (un estado, no una predicción), nacimientos y muertes ya ocurridos, y la edad media al morir. Ningún texto dice cuántos años le quedan a alguien, cuándo nacerá un niño ni cuánto durará la población. El panel del colono muestra «Embarazada» como estado, sin fecha de parto (es el modelo decidido en la pregunta 5, 2026-11-27).
    **Datos que se publican por colono, también de los fallecidos** (Cambio admin 2026-11-30, `panel-del-colono.md`, propuestas 6 y 11): el nombre, el **sexo** (lo necesita la concordancia de los textos: ADR-0027 D5) y la **orientación** (qué enseña la interfaz es la pregunta 5: el panel muestra el sexo y no la orientación, decisión del usuario, 2026-12-06, S5), los **padres** y la **pareja** (los que tuvo, congelados al morir) y un **identificador estable** (el de la ficha, que no cambia ni se reutiliza) que la lista usa para desempatar. El texto de estado y de causa se publica como cadena traducible (clave y parámetros), y ciclo de vida declara en `data/` la **cadencia** (`diaria` o `paso`) de cada dato que lee el panel, sin valores propuestos aquí.
26. **Avisos** (`interfaz/avisos`, regla 7; decisión del usuario, 2026-11-27, pregunta 12). Un solo tipo, de estado: `colono_fallecido`, informativo, sin pausa. Dice que ha muerto un colono (nombre, edad, causa) y su señal en el mundo es la plántula del árbol; si el árbol aún no está (pendiente: sin zona, zona llena o plantado en curso), el aviso lo es igualmente y su punto de vista es el hogar del difunto. Varios en el mismo día se agrupan en uno. No hay avisos de nacimiento, de embarazo, de pareja ni de la muerte de un árbol funerario: se ven en el mundo y en la lista. La extinción no es un aviso de este sistema: es el fin de partida.

### Estados y transiciones
**Colono (vital)**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Vivo | Nació (o es fundador) y no ha muerto | Envejece con el contador; sorteo diario de muerte desde los 30 años (regla 10); puede emparejarse y, si es mujer, gestar | Fallecido, al aplicarse `morir` |
| Fallecido | Se aplicó `morir` | Ficha congelada, sin posición ni plaza; árbol del difunto | — |

**Pareja (por colono Vivo, adulto)**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Sin pareja | Sin pareja y edad ≥ `edad_pareja_min_anios`, fuera del luto | Sortea pareja cada día (F4) | En pareja |
| En pareja | Pareja Viva | Si es de mujer y hombre, concibe si cumple la regla 15 | Viudo, si el otro muere |
| Viudo | Su pareja murió hace menos de `espera_viudedad_anios` | No sortea pareja | Sin pareja, pasado el plazo |

**Gestación (por pareja)**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Sin gestación | Pareja de una mujer y un hombre, Vivos | Concibe si cumple la regla 15 | Gestando |
| Gestando | Concibió | Cuenta días naturales; no cambia nada más | Posparto, al parto; Sin gestación, si la gestante muere |
| Posparto | La gestante parió hace menos de `espera_posparto_anios` (el plazo es de la gestante, reglas 15.1 y 16) | Ella no concibe | Sin gestación |

**Árbol del difunto (por difunto)**

| Estado | Condición | Qué pasa | Pasa a |
|---|---|---|---|
| Pendiente | Muerto, aún sin árbol: no hay zona Bosque de difuntos, está llena, o vegetación rechazó el plantado | Reintento diario de plantar | Plantado |
| Plantado | Hay un árbol vivo | Es de vegetación: crece o muere según el sitio | Muerto o tocón, si muere; Desaparecido |
| Sin árbol vivo | El árbol está muerto en pie, tocón o desaparecido | El mundo lo muestra; el jugador puede replantar (regla 22) | Plantado, al replantar |

### Interacción con otros sistemas
Este sistema es el dueño de la ficha civil: identidad, nacimiento, edad, pareja, gestación, estado vital, causa de muerte y sitio funerario. Nadie la escribe directamente.

| Sistema | Entra a ciclo de vida | Sale de ciclo de vida | Dueño |
|---|---|---|---|
| partida/tiempo | Contador de días naturales, paso diario interno (fase 3), `factor_calendario` (días naturales del día), orden total de comandos | — | Tiempo (el reloj); ciclo de vida (la edad y su uso) |
| colonos/atributos-y-habilidades | Salud efectiva de cada colono (F1) | Edad (al leer), edad al morir, nacimiento con dos padres, evento de muerte | Atributos (los valores); ciclo de vida (edad, nacimiento, muerte) |
| colonos/necesidades | Comando de muerte por privación; estado de cada necesidad al cierre del día; plazas libres y hogar de cada colono | Edad y etapa (infancia), familia, evento de muerte, evento de nacimiento | Necesidades (niveles, plazas); ciclo de vida (edad, familia) |
| ecologia/vegetacion | Viabilidad de una especie en una celda; si una celda está libre para plantar; estado del árbol por identificador | Comando `plantar(especie, celda, etiqueta)` | Vegetación (la planta y su suerte); ciclo de vida (dónde y qué) |
| produccion/zonas (aprobada; el tipo, en su regla 17) | Celdas de las zonas Bosque de difuntos (y sus cambios) | Su función: dónde se plantan los árboles de los difuntos | Zonas: delimitar y guardar la zona. Ciclo de vida: qué se planta en ella |
| colonos/trabajo | — | `capacidad_laboral` por colono; evento de muerte (el puesto queda libre) | Trabajo (puestos, horas); ciclo de vida (la capacidad) |
| colonos/ocio (borrador) | — | Etapa de cada colono (contexto `nino`; su requisito 12), evento de muerte | Ocio (actividades); ciclo de vida (la etapa) |
| colonos/transporte | — | Comando de colocar al nacido en el hogar de sus padres y comando de retirar al difunto (C-A5) | Transporte (posición) |
| colonos/salud | `riesgo_extra_anual` por colono (cero hasta que exista) | Edad, etapa, evento de muerte | Salud (riesgos); ciclo de vida (la muerte) |
| colonos/animo | — | Familia de cada difunto, fecha de muerte, estado del árbol (por vegetación) | Ánimo (duelo, ritual); ciclo de vida (los hechos) |
| partida/inicio-y-fin | Número y edades de los fundadores; reacción a la extinción | `crear_colono_inicial(edad)` (sin cambio de contrato), población (vivos), estado Colonia extinta | Inicio y fin |
| interfaz/avisos | — | `colono_fallecido` | Avisos (gravedad, orden); ciclo de vida (cuándo) |
| interfaz/capas-de-informacion | Orden «replantar» del jugador | Los datos de «Requisitos de interfaz»; además el sexo (y la orientación, según la pregunta 5) | Interfaz |
| interfaz/idioma-y-textos (sin escribir) | — | El sexo de cada colono citado en un texto (concordancia, ADR-0027 D5) | Idioma y textos |
| partida/guardado | — | Ficha (con sexo, orientación y nombre), parejas, gestaciones, árboles, lista de pendientes, siguiente identificador | Guardado |

### Requisitos para otros sistemas
Provisionales: cada sistema los confirma al especificarse (o al propagar).

**A `colonos/trabajo`**
1. No asigna puesto a un colono con `capacidad_laboral` 0 y multiplica la eficiencia por ella.
2. Al morir un colono, su puesto queda libre y la plaza vacía se cubre como cualquier otra.
3. **Orden del paso diario** (decisión del usuario, 2026-11-27, pregunta 10; coincide con trabajo, regla 21): trabajo cierra las horas del día, después atributos (crecimiento y desuso), después ciclo de vida, después necesidades (plazas), por este orden en la fase 3.
4. Las horas de quien muere durante el día se descartan: el colono se congela en el momento de su muerte (decisión del usuario, 2026-11-27, pregunta 10; trabajo, regla 18).

**A `colonos/atributos-y-habilidades`** (confirma su contrato provisional; cambia su pregunta 1 y 3)
5. La edad se lee del contador al leer; la de un Fallecido es la que tenía al morir. Un nacimiento tiene siempre **dos padres conocidos** en el MVP (ahora siempre una mujer y un hombre; atributos no lee el sexo); el caso 13 de atributos (un solo padre) no se da, y queda para mods o ampliaciones.
6. Al aplicarse `nacer` en la fase 1, atributos calcula los innatos del recién nacido con su F3, a partir de los innatos de la madre y del padre (cambio admin 2026-12-17: no se hereda lo practicado), antes de que nadie lea al hijo (subcaso 1 de su pregunta 3).
7. Ver a los padres (su requisito 9): este sistema da los dos padres de cada colono, también fallecidos, y la pareja y los hijos.
8. Etapas visibles (su requisito 8): este sistema define cinco etapas; la vista distingue al menos niño, adulto y anciano por la silueta o la postura (Requisitos visuales).

**A `colonos/necesidades`** (documento aprobado: propuesta para `/propagate-design-change`)
9. `edad_adulta_anios` y `factor_consumo_nino` de necesidades: el límite de la infancia es `edad_fin_infancia_anios` de este sistema (regla 7); el factor del niño sigue siendo de necesidades.
10. Plazas de los recién nacidos (decisión del usuario, 2026-11-27, pregunta 6): con la opción recomendada no hay cambio de reglas, pero necesidades debe dar prioridad al hijo recién nacido para la plaza libre de la vivienda de sus padres cuando asigna plazas («familias juntas», su regla 16).
11. Publica al cierre del día, por colono, el estado de cada necesidad con nivel (ya lo hace) y las plazas libres de cada vivienda; recibe el evento de muerte y de nacimiento (su caso 7 y 8).

**A `ecologia/vegetacion`** (documento aprobado: propuesta)
12. El comando `plantar` lleva una **etiqueta de origen** (el identificador del difunto) que vegetación guarda en la planta, para que este sistema la encuentre al aplicarse; vegetación publica el estado de una planta por identificador, incluido «desaparecida» (reglas 13 y 17).
13. Vegetación da la viabilidad v (F3) de una especie en una celda y si una celda está libre para plantar, para elegir sitio y especie sin plantar (su pregunta 13b: contrato provisional que este sistema cierra).

**A `partida/inicio-y-fin`** (`docs/10-sistemas/partida/inicio-y-fin/especificacion.md`, borrador; Cambio admin 2026-11-29)
14. Crea los fundadores con `crear_colono_inicial(edad)`: 12 colonos de 16 a 45 años (B), sin parentesco ni parejas ni gestaciones de partida (decisión del usuario, 2026-11-27, pregunta 9). El sexo y la orientación los sortea ciclo de vida, por fundador (regla 24). Lee el estado **Colonia extinta** (regla 23) como único fin de partida (D4). **Extinción frente a nacimiento en el mismo paso** (decisión del usuario, 2026-11-29): la extinción es definitiva y el hijo no se crea; si tras aplicar las muertes de la fase 1 no queda ningún colono Vivo, el `nacer` de ese paso se rechaza (caso 4).
15. Lee la población (colonos Vivos) para lo que necesite (por ejemplo, los créditos o el resumen del final); no hay aquí una condición de victoria.

**A `interfaz/avisos`** (documento aprobado: propuesta)
16. Añadir al catálogo `colono_fallecido` (informativo): emisor `colonos/ciclo-de-vida`, regla 26; identidad: el colono; causa: la de la muerte; punto de vista: el sitio del árbol, o el hogar del difunto si aún no hay árbol; señal en el mundo: la plántula del árbol; agrupación por día.

**A `colonos/salud`** (sin especificar)
17. Emite `morir(colono, causa)` solo a través de este sistema; no mata directamente. En el MVP entrega un `riesgo_extra_anual` por colono (tasa por año natural, ≥ 0; vale 0) que se suma al de F2 y que, como el resto del sorteo, no actúa por debajo de `mortality_free_until_age_years`. **Paso futuro** (decisión del usuario, 2026-12-08): cuando se especifique `colonos/salud`, cada enfermedad o accidente se sortea aparte, con su propia causa y a cualquier edad, y `riesgo_extra_anual` desaparece.

**A `colonos/animo`** (sin especificar)
18. Lee la familia de cada difunto, la fecha de muerte y el estado del árbol (de vegetación) para el duelo y el ritual. Los bosques funerarios dan lo que dan los árboles vivos: sin contador propio (regla 18).
**A `partida/guardado`** y **a `colonos/transporte`**
19. Guardado guarda las fichas (con sexo, orientación y nombre), parejas, gestaciones, el siguiente identificador y la lista de árboles pendientes. Este sistema (y `partida/inicio-y-fin` para los colonos iniciales) emite los comandos que colocan al nacido en el hogar de sus padres y que retiran al difunto; transporte los aplica y mantiene al muerto como «Fallecido» (inmóvil) hasta recibir el de retirada, que este sistema emite en el mismo paso de la muerte (C-A5).

**A `produccion/zonas`** (documento aprobado: propuesta para `/propagate-design-change`)
20. Un tipo de zona nuevo, **Bosque de difuntos** (decisión del usuario, 2026-11-27): el jugador la delimita como cualquier zona (se amplía, se reduce, se borra) y su función la define este sistema (regla 19). Sin plazas, sin procesos operativos, sin puestos y sin demanda de colonos: ni entra en el reparto de plazas ni en el trabajo. Puede haber varias. Las celdas de la zona siguen siendo suelo normal para vegetación; solo cambia que este sistema planta en ellas. Zonas publica a este sistema sus celdas y los cambios.

## Fórmulas
Los valores iniciales son propuestas; su lugar es `data/` (Parámetros). `dias_naturales_del_dia` es el que suma el día de juego (tiempo, F2: `factor_calendario`, 6,0875 con 15 días por estación; el primer día, su parte).

### F1. Edad y etapa
`edad = (contador − contador_nacimiento) / 365,25`, en años, con el contador de días naturales que ve quien la lee. La etapa es el tramo de la regla 5 al que pertenece.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| contador | real | ≥ 0 | días naturales | tiempo | Contador de la partida |
| `contador_nacimiento` | real | cualquiera | días naturales | calculado | Del cierre del día del parto; `−edad × 365,25` en los fundadores |
| `edad_fin_infancia_anios` | real | 10–18 | años | data/ | Propuesta: 14 (B; confirma el provisional de necesidades) |
| `edad_fin_adolescencia_anios` | real | `edad_fin_infancia_anios` + 1 a 25 | años | data/ | Propuesta: 17 (B) |

**Rango de salida:** ≥ 0 en los nacidos en la partida; positivo en fundadores.
**Ejemplo:** fundador de 30 años: `contador_nacimiento = −10.957,5`. A los 365,25 días naturales de empezar la partida, tiene 31 años.

### F2. Riesgo anual de muerte
- Si `edad < mortality_free_until_age_years`: `riesgo_anual = 0`.
- En otro caso: `riesgo_anual = tabla_riesgo(edad) × factor_salud × factor_condiciones + riesgo_extra_anual`.

El corte es en seco, sin rampa: con los valores base, a los 29,99 años el riesgo es 0 y a los 30,0 es el de la tabla (decisión del usuario, 2026-12-08).

`tabla_riesgo(edad)` es la interpolación lineal de la tabla `riesgo_por_edad` de `data/`, constante más allá del último punto. Los puntos por debajo del umbral se conservan: no hacen nada con el umbral 30, pero actúan si un dato o un mod lo baja; con un umbral entre dos puntos se usa la interpolación normal.

`factor_salud = clamp(1 + pendiente_riesgo_salud × (salud_referencia − Salud_efectiva) / 100, factor_salud_min, factor_salud_max)`

`factor_condiciones = factor_riesgo_carencia` si, al cierre del día, alguna necesidad con nivel del colono está En carencia o Agotada; 1 en otro caso (decisión del usuario, 2026-11-27, pregunta 8).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `riesgo_por_edad` | tabla | tasa 0–5 por año; edades crecientes desde 0; la última ≥ `mortality_end_min_age_years` y con tasa ≥ `mortality_end_min_rate_per_year` | 1/año natural | data/ | Propuesta: 0 → 0,030; 1 → 0,010; 5 → 0,004; 14 → 0,002; 30 → 0,003; 45 → 0,008; 55 → 0,025; 65 → 0,070; 75 → 0,180; 85 → 0,400; 100 → 1,000 |
| Salud_efectiva | real | 1–100 | puntos | atributos, F1 | De cada colono, con el declive de su edad |
| `salud_referencia` | real | 1–100 | puntos | data/ | Propuesta: 50 (la media de la población; atributos, F3) |
| `pendiente_riesgo_salud` | real | 0–2 | — | data/ | Propuesta: 1 (un 1 % más de riesgo por punto de Salud por debajo de la referencia) |
| `factor_salud_min`, `factor_salud_max` | real | 0,1–1 · 1–5 | — | data/ | Propuesta: 0,5 y 2 |
| `factor_riesgo_carencia` | real | 1–10 | — | data/ | Propuesta: 3 |
| `riesgo_extra_anual` | real | ≥ 0 | 1/año | colonos/salud | Cero en el MVP; se retira al especificar salud (requisito 17) |
| `mortality_free_until_age_years` | real | 0 a la edad del último punto de `riesgo_por_edad` | años | data/ | Base: 30; por debajo no hay sorteo de muerte. 0 lo desactiva |
| `mortality_end_min_age_years` | real | 1–150 | años | data/ | Base: 100; edad mínima del último punto de `riesgo_por_edad` |
| `mortality_end_min_rate_per_year` | real | > 0 y ≤ 5 | 1/año natural | data/ | Base: 1; tasa mínima del último punto de `riesgo_por_edad` |

**Rango de salida:** ≥ 0; sin tope. El tramo final de la tabla (con los valores base, ≥ 1 por año a los 100) hace finita la vida.
**Ejemplo:** 65 años, Salud efectiva 31,5 (innato 50 con declive: atributos, F1), sin carencias: 0,070 × (1 + 18,5/100) × 1 = 0,083 por año. Con hambre: 0,249.

### F3. Probabilidad de morir en un día
`p_muerte = min(1, riesgo_anual × dias_naturales_del_dia / 365,25)`. Muere si la tirada `u` (de [0, 1), por clave) es menor que `p_muerte`.

**Variables:** las de F2 y `dias_naturales_del_dia`.
**Rango de salida:** de 0 a 1.
**Ejemplo:** 30 años, Salud 50, sin carencias: 0,003 × 6,0875 / 365,25 = 0,00005 por día de juego. Un año de calendario (60 días) acumula 0,003: la tasa anual es la de la tabla.

### F4. Formación de pareja
`p_pareja = min(1, tasa_formacion_pareja_anual × dias_naturales_del_dia / 365,25)` por colono sin pareja, elegible, y por día.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `tasa_formacion_pareja_anual` | real | 0–5 | 1/año | data/ | Propuesta: 0,6 |
| `edad_pareja_min_anios` | real | `edad_fin_adolescencia_anios` a 30 | años | data/ | Propuesta: 17 |
| `diferencia_edad_max_anios` | real | 1–60 | años | data/ | Propuesta: 15 |
| `espera_viudedad_anios` | real | 0–10 | años | data/ | Propuesta: 1 |

**Ejemplo:** un adulto sin pareja: 0,6 × 6,0875 / 365,25 = 0,01 por día. Si solo él sortease, la espera media sería de 1,7 años; como también puede elegirlo otro, es menor: con dos candidatos mutuos, la tasa es 1,2 por año y la espera, unos 0,8 años (unos 50 días de juego).

### F5. Concepción
`p_concepcion = min(1, tasa_concepcion_anual × fertilidad_mujer(edad_mujer) × fertilidad_hombre(edad_hombre) × dias_naturales_del_dia / 365,25)` por pareja elegible (regla 15) y por día (decisión del usuario, 2026-12-06, S7: la edad del hombre cuenta). Con la fertilidad de cualquiera de los dos en 0, la pareja no concibe.

`fertilidad_mujer` es la interpolación lineal de la tabla `fertilidad_por_edad` (propuesta: 16 → 0; 18 → 1; 35 → 1; 45 → 0), 0 fuera del rango; `fertilidad_hombre`, la misma interpolación lineal sobre la tabla nueva `fertilidad_hombre_por_edad` (valores propuestos en Parámetros; 0 fuera del rango).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `tasa_concepcion_anual` | real | 0–3 | 1/año | data/ | Propuesta: 0,45 |
| `gestacion_dias_naturales` | real | 200–300 | días naturales | data/ | Propuesta: 274 (unos 9 meses; el parto, en el cierre del día de juego 46) |
| `espera_posparto_anios` | real | 0–3 | años | data/ | Propuesta: 0,5 |
| `fertilidad_hombre_por_edad` | lista de (edad, fertilidad) | edades crecientes; valores 0–1 | — | data/ | Propuesta: 16 → 0; 18 → 1; 50 → 1; 65 → 0 |

(`prob_gestante` sale de esta tabla: pasa a Parámetros como `prob_mujer`.)

**Rango de salida:** de 0 a 1.
**Ejemplo:** una mujer de 25 años y un hombre en edad plena, en una pareja que cumple la regla 15: 0,45 × 6,0875 / 365,25 = 0,0075 por día de juego (con la fertilidad del hombre en 1 las cifras no cambian; con un hombre fuera de su meseta se multiplican por su fertilidad). Ciclo por hijo: gestación 0,75 años + posparto 0,5 + espera media 2,2 = unos **3,5 años**, es decir, 0,29 partos por año y pareja fértil; en una vida fértil de 18 a 40 años, unos 6 hijos.

### F6. Fertilidad
`fertilidad_mujer` es la tabla `fertilidad_por_edad` y `fertilidad_hombre`, la tabla `fertilidad_hombre_por_edad` de F5; las dos con edades crecientes y valores de 0 a 1. Una pareja concibe como máximo una vez al día y la gestante solo tiene una gestación a la vez (regla 15).

### F7. Sitio y especie del árbol del difunto
> **Fuera del MVP** (cambio admin 2026-12-24, «Para MVP solo hierba»): el árbol del difunto se planta cuando entren los árboles. [PREGUNTA] Qué pasa en el MVP con el difunto (¿queda pendiente, como sin sitio, o hay otro recuerdo?): sin decidir.

Sea `Z` el conjunto de celdas de las zonas Bosque de difuntos (regla 19; todas las zonas juntas: Q14):
1. Candidatas: las celdas de `Z` libres para plantar. «Libre para plantar» es lo que exige el comando `plantar` de vegetación: la celda está libre para germinar (vegetación, regla 18) y el punto de plantado queda a `distancia_min_m` o más de cualquier tronco o tocón (vegetación, regla 17). Por eso la celda de un tocón no es candidata hasta que el tocón desaparece.
2. `v_celda = máx sobre las especies funerarias de v(especie, celda)` (vegetación, F3).
3. Sitio: la celda de mayor `v_celda`; empate, la de menor índice. Sin celdas candidatas (no hay zona o está llena): el difunto queda pendiente (regla 19).
4. Especies elegibles en el sitio: las funerarias con `v ≥ v_min_funeraria`. Si hay, se elige una con probabilidad proporcional a su `v` (acumulado en orden de identificador de especie, con la tirada `u` por clave (semilla, difunto, `especie_funeraria`)). Si no hay, la de mayor `v` (empate: menor identificador).

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `v_min_funeraria` | real | 0–1 | — | data/ | Propuesta: 0,5 (provisional; lo confirma el soak con vegetación) |
| `especies_funerarias` | lista de IDs | ≥ 1 | — | data/ | Las especies de árbol de vegetación (por ejemplo, chopo, taray; la lista la confirma vegetación) |

**Rango de salida:** una celda de una zona y una especie de la lista, o «pendiente».
**Ejemplo:** la mejor celda de la zona tiene v 0,9 (chopo) y 0,6 (taray): se elige esa celda; el sorteo reparte chopo 0,9 / 1,5 = 60 % y taray 40 %. Una celda de v 0,95 fuera de toda zona no se considera.

### F8. Esperanza de vida (calibración y consulta de ayer)
Con la Salud efectiva igual a la referencia, sin carencias y con el umbral 30, el riesgo integra una supervivencia: 1 hasta los 30 años, 0,92 a 45, 0,78 a 55, 0,49 a 65, 0,14 a 75, 0,008 a 85. La esperanza de vida al nacer sale de unos **63 años** y a los 16 años quedan unos 47 más. De los que llegan a 16, el 91 % llega a 46 (la maestría de atributos, F4 de atributos). Con el declive de la Salud (atributos, F1) la esperanza baja medio año o un año. Con carencia permanente (×3 desde los 30) la edad media al morir es de unos 53 años: la distancia con una colonia abastecida es de unos 10 años (antes del umbral, unos 17) y la mide el soak antes de decidir si `factor_riesgo_carencia` cambia. Es una calibración de diseño aproximada (trapecios, a mano; 2026-12-08): el soak la mide en una **cohorte** (CA-51), como edad media al morir de sus miembros. En una colonia que crece, la edad media al morir de los fallecidos queda por debajo de esta cifra (hay más jóvenes expuestos), y la interfaz muestra ese dato pasado (regla 25), no la esperanza de vida.

## Casos límite
1. **Si un colono muere en el mismo paso por dos vías** (privación en la fase 1 y riesgo en la fase 3 del paso anterior): el primer `morir` aplicado lo mata; el segundo se rechaza por ya Fallecido, sin cambiar nada.
2. **Si la gestante muere durante la gestación:** la gestación se pierde, no nace nadie, la pareja queda viuda. Si muere el otro miembro, la gestación sigue (la gestante conserva su estado) y nace el hijo, con ambos padres conocidos (uno fallecido).
3. **Si los dos miembros de una pareja mueren el mismo día:** la gestación en curso, si la había, se pierde con la muerte de la gestante. Ninguno entra en pareja nueva.
4. **Si se aplica un nacimiento y la pareja ya no existe o la gestante murió** entre el día en que se emitió `nacer` y su aplicación (un solo paso de diferencia): el comando se rechaza y no nace nadie. Con C17 (2026-11-29) el caso solo ocurre por una muerte ajena al sorteo del día (privación en la fase 1): las muertes se aplican **antes** que los nacimientos en la fase 1, así que `nacer` de una gestante que muere ese paso se rechaza; los sorteados ese día no llegan a emitir `nacer`.
5. **Si no hay celda libre para plantar en las zonas Bosque de difuntos** (no hay zona, o la zona está llena o sin sitio utilizable): el difunto queda en la lista de pendientes y el reintento corre cada paso diario hasta que haya sitio (el jugador delimita o amplía una zona, o se tala). No hay aviso, no se pierde el árbol y no se planta fuera de la zona (Q13: sin sitio, el árbol queda pendiente y no hay respaldo).
6. **Si ninguna especie funeraria es viable en la mejor celda de la zona:** se planta la de mayor viabilidad igualmente y probablemente muere (D36): el difunto tendrá un tocón. El jugador lo ve y decide si crea condiciones (agua) o mueve el bosque, y replanta.
7. **Si el árbol del difunto muere y el jugador no hace nada:** el árbol muerto, luego el tocón, luego nada (vegetación, regla 13: `anios_tocon` = 5). El sitio sigue en la ficha. La orden de replantar vale mientras el difunto no tenga árbol vivo, aunque ya no haya nada en el mundo.
8. **Si el jugador ordena replantar un árbol vivo o un sitio que no es de un difunto:** se rechaza en la validación al aplicarse, como cualquier orden (tiempo, regla 8); el aviso agrupado de órdenes rechazadas es de tiempo.
9. **Si muere el último colono:** estado Colonia extinta; el árbol del último difunto se planta igualmente (regla 19); el fin lo decide inicio y fin (regla 23). Si mueren los dos últimos el mismo día, ambos se aplican en orden de identificador; la extinción se declara al aplicarse el segundo.
10. **Si quedan solo niños:** la colonia no está extinta (D4). Sin tutores (no hay cuidado de niños en el MVP) viven como los demás; sin comida, mueren por privación; al alcanzar la adolescencia trabajan. Llegarán a adultos y se emparejarán si hay candidatos compatibles. Si todos son parientes impedidos entre sí (hermanos), no se forman parejas y la colonia se apaga por vejez: es la consecuencia de la regla 13 con la decisión de la pregunta 9 (2026-11-27). Lo mismo si entre los que quedan no hay ninguna pareja posible de mujer y hombre compatibles.
11. **Si un colono es muy viejo (por encima del último punto de la tabla):** el riesgo se queda en el valor del último punto (≥ 1 por año): con riesgo 1 por año, la probabilidad diaria es 1/60 por día de juego y la de morir dentro del año, 1 − (59/60)^60 ≈ 63 %.
12. **Si hay muchas muertes el mismo día (una hambruna, por ejemplo):** los comandos se aplican por identificador, uno por colono; los árboles se eligen en ese orden, así que el primero elige primero el mejor sitio; las celdas de los `plantar` ya emitidos ese paso no son candidatas para los siguientes (C16). Es determinista. El aviso `colono_fallecido` es uno solo con todos (regla 26).
13. **Si el riesgo es 0 a una edad** (por debajo de `mortality_free_until_age_years`, o porque la tabla vale 0 ahí, que es válido: rango 0–5): el colono no muere por sorteo a esa edad, tenga la Salud, las carencias o el riesgo extra que tenga. Sigue muriendo por privación (regla 9) o por la causa que emita un mod (regla 8).
14. **Si un fundador de 14 a 16 años es adolescente:** trabaja con capacidad 0,7 (regla 6) y aún no se empareja (regla 5); el rango de edades de B (16 a 45) no lo incluye en el MVP.
15. **Si cambia la hora de inicio (`hora_inicio_h`):** el primer día es parcial (tiempo, regla 3); `dias_naturales_del_dia` ya lo recoge: el sorteo de muerte, pareja y concepción del primer día usa la parte del día que cuenta, no un día entero.
16. **Si se carga una partida con un mod que cambia la tabla de riesgo, de fertilidad o las etapas:** los valores nuevos mandan desde la carga (propuesta; → ADR de guardado y mods); las gestaciones en curso conservan su fecha de parto. Un mod que cambie `prob_mujer`, `pesos_orientacion` o las listas de nombres solo afecta a los colonos que se creen después de la carga; los existentes conservan sexo, orientación y nombre (depende de la pregunta 4).
17. **Si un mod añade una etapa o cambia el número de etapas:** las etapas de la regla 5 son una lista de `data/` con identificador, edad de inicio y `capacidad_laboral`. Las de madurez y vejez leen los números de atributos; el mod no puede mover esos dos sin cambiar atributos.
18. **Si el jugador sube el número de plazas libres en una vivienda:** la regla 15 (3) deja de bloquear la concepción para quien vive allí. Es el vínculo con la construcción.
19. **Si una pareja no cumple la regla 15 de forma permanente (por ejemplo, la gestante nunca pasa de la franja fértil, o la pareja es del mismo sexo):** no concibe; no hay evento ni aviso (regla 25).
20. **Estrategias degeneradas.** El jugador no actúa sobre el sistema, así que no puede explotarlo directamente. Las plazas libres vacías «solo para criar» no son una trampa: hace falta construir. La natalidad sin comida lleva a la muerte por privación de los niños (la carencia ya no les sube ningún riesgo antes de los 30; los mata la privación): el mercado de colonos baratos no existe. La población está limitada por la comida, el agua, el calor y las plazas, no por un tope: D2 (hasta unos cientos) lo vigila el soak.
21. **Partidas muy largas:** la ficha de un fallecido crece sin límite durante siglos de juego: el ADR decide cómo se guarda y si se archiva (Pendiente de arquitectura). El identificador entero y la edad son holgados.
22. **Primer día de la partida:** los fundadores están Vivos con su edad; ninguno está emparejado ni gestando. El primer sorteo de pareja es el del primer paso diario.
23. **Si se borra o se reduce una zona Bosque de difuntos con árboles dentro:** los árboles ya plantados siguen (son de vegetación) y los difuntos conservan su sitio y su árbol; solo cambian las candidatas de los siguientes. El replantado de un difunto cuyo árbol muere fuera de toda zona usa las zonas actuales (regla 22).
24. **Si la zona tiene celdas libres pero todas de viabilidad mínima:** se planta igualmente la mejor especie en la mejor celda (caso 6). La zona no se rechaza ni se avisa: el valle decide.
25. **Si el jugador delimita una zona con pendientes en la lista:** se plantan en el paso diario siguiente, por identificador de difunto, hasta que se llenen las celdas libres; los que no caben siguen pendientes (caso 5).
26. **Si hay varias zonas Bosque de difuntos:** el sitio se busca en todas a la vez, la mejor celda de todos (decisión del usuario, 2026-11-28, Q14); una zona sin celdas libres no impide plantar en otra.
27. **Si todos los adultos vivos son del mismo sexo:** no nace nadie más. No hay aviso ni texto que lo anuncie (regla 25). La colonia se apaga por vejez salvo que crezca algún niño del otro sexo.
28. **Si un colono no tiene ningún candidato compatible:** sigue sorteando cada día y no se empareja. No hay aviso.
29. **Si `prob_mujer` vale 0 o 1, o un peso de orientación vale 0:** es válido; con 0 o 1 ninguna pareja tiene hijos. Si los tres pesos valen 0, se rechaza al arrancar.
30. **Si una lista de nombres está vacía:** se rechaza al arrancar, aunque con los pesos dados no vaya a usarse.
31. **Si el hombre de una pareja ya no es fértil (fertilidad 0 por su edad) y la mujer sí:** la pareja no concibe, y tampoco si el hombre aún no lo es. El hombre no sustituye a otro: el colono no cambia de pareja (regla 13, sin separación). La mujer queda sin hijos hasta que enviude y se vuelva a emparejar (luto, regla 13).

## Dependencias

**De qué depende**

| Subsistema | Tipo | Interfaz | Estado |
|---|---|---|---|
| partida/tiempo | Fuerte | Contador de días naturales, paso diario interno (fase 3), fase 1 de comandos, orden total de comandos | Aprobada; nos lista (la edad, regla 5) |
| colonos/atributos-y-habilidades | Fuerte | Salud efectiva; los innatos del recién nacido (F3 de atributos) | Aprobada; contrato provisional que este documento cierra (preguntas 1 y 3 de atributos) |
| colonos/necesidades | Fuerte | Comando de muerte por privación; estado de las necesidades al cierre; plazas libres y hogar | Aprobada; contrato provisional que este documento cierra (regla 19, requisito 6 de necesidades) |
| ecologia/vegetacion | Fuerte (el árbol) | `plantar`, viabilidad, celda libre, estado del árbol | Aprobada; la lista como contrato provisional (su pregunta 13b) |
| produccion/zonas | Fuerte (dónde se planta) | Celdas de las zonas Bosque de difuntos (tercer tipo de zona) | Aprobada; el tercer tipo de zona ya está en su regla 17 (sin solape, Q3) |
| interfaz/avisos | Débil | Un tipo de aviso | Aprobada; hace falta añadirlo al catálogo |
| colonos/trabajo | Débil en el MVP | `capacidad_laboral` | Borrador (la llama `f_edad_trabajo`, provisional). Contrato provisional |
| colonos/salud | Débil | `riesgo_extra_anual` | Sin especificación. Contrato provisional |
| partida/inicio-y-fin | Débil | `crear_colono_inicial`, estado Colonia extinta | Enlaza `partida/inicio-y-fin` (borrador); extinción definitiva frente a nacimiento (regla 14) |

**Qué depende de él**

| Subsistema | Tipo | Qué usa | Lo lista |
|---|---|---|---|
| colonos/atributos-y-habilidades | Fuerte | Edad, edad al morir, nacimiento con dos padres, muerte | Aprobada (su contrato provisional) |
| colonos/necesidades | Fuerte | Edad y etapa (infancia), familia, evento de muerte y nacimiento | Aprobada (su contrato provisional) |
| colonos/trabajo | Fuerte | `capacidad_laboral`, evento de muerte | Borrador (lo lista como `f_edad_trabajo`) |
| colonos/salud | Fuerte | Edad y etapa; evento de muerte | Sin especificación |
| colonos/animo | Fuerte | Familia, muerte, árbol del difunto | Sin especificación |
| colonos/ocio | Débil | Etapa (niño), muerte | Borrador: lo lista |
| colonos/transporte | Débil | Eventos de nacimiento y muerte | Sin especificación |
| partida/inicio-y-fin | Fuerte | Fundadores, extinción | Enlaza `partida/inicio-y-fin` (borrador) |
| interfaz/avisos | Débil | `colono_fallecido` | Aprobada |
| interfaz/capas-de-informacion | Fuerte | Panel del colono, lista, resumen | Sin especificación |
| partida/guardado | Fuerte | Fichas, parejas, gestaciones, pendientes | Sin especificación |
| ecologia/vegetacion | Débil | Quién planta | Aprobada: lo lista (reglas 17 y siguientes) |
| produccion/zonas | Débil | Quién usa la zona Bosque de difuntos | Aprobada: lo lista (su regla 17) |

El mapa de sistemas lista, en su fila 12, atributos, necesidades y tiempo; faltan vegetación, zonas, avisos, salud, trabajo e inicio y fin (propuesta a la principal).

## Parámetros (van a data/)
**Validación al arrancar.** Un valor fuera de rango se rechaza, sin recortarlo, con un mensaje que nombra el parámetro. Además:
- las edades de `etapas` crecen desde 0; `capacidad_laboral` está entre 0 y 1; hay una etapa con capacidad 0 desde la edad 0 (infancia);
- el inicio de la madurez y de la vejez son los de atributos (`edad_inicio_declive_anios`, `edad_declive_fuerte_anios`): no se declaran aquí;
- `riesgo_por_edad` y `fertilidad_por_edad` tienen edades estrictamente crecientes, y la primera es 0 (riesgo) o `≥ 0` (fertilidad);
- la última tasa de `riesgo_por_edad` es ≥ `mortality_end_min_rate_per_year` y su última edad ≥ `mortality_end_min_age_years` (la vida es finita). Los dos mínimos son parámetros de `data/` y un dato o un mod puede bajarlos de 1 y de 100 (decisión del usuario, 2026-12-07);
- `mortality_free_until_age_years` está entre 0 y la edad del último punto de `riesgo_por_edad`; negativo o mayor se rechaza nombrando el parámetro (la vida sigue siendo finita);
- `factor_salud_min` ≤ 1 ≤ `factor_salud_max`;
- `edad_pareja_min_anios` ≥ `edad_fin_adolescencia_anios`;
- `especies_funerarias` existe en la lista de especies de vegetación y tiene al menos una;
- `nombres_mujer`, `nombres_hombre` y `nombres_neutros` no están vacías; `pesos_orientacion` tiene los tres valores, ninguno negativo y alguno mayor que 0;
- `fertilidad_hombre_por_edad` cumple la misma validación que `fertilidad_por_edad`: edades estrictamente crecientes, la primera `≥ 0`, valores de 0 a 1;
- `gestacion_dias_naturales` > 0 y `espera_posparto_anios` ≥ 0.

**Contenido**

| Definición | Campos | Valor inicial propuesto |
|---|---|---|
| `etapas` | `id`, `edad_inicio_anios` (solo infancia, adolescencia y adultez; las otras leen de atributos), `capacidad_laboral` | infancia 0 (0), adolescencia 14 (0,7), adultez 17 (1), madurez (1), vejez (1) |
| `riesgo_por_edad` | lista de (`edad_anios`, `tasa_anual`) | La de F2 |
| `fertilidad_por_edad` | lista de (`edad_anios`, `fertilidad`) | 16 → 0; 18 → 1; 35 → 1; 45 → 0 |
| `nombres_mujer`, `nombres_hombre`, `nombres_neutros` | lista de cadenas cada una | Unas 30 por lista, propuestas por quien escriba `data/` y revisadas por el usuario (decisión del usuario, 2026-12-06, S8) |
| `pesos_orientacion` | `heterosexual`, `homosexual`, `bisexual` | 90, 5 y 5 (decisión del usuario, 2026-12-06, S2) |
| `fertilidad_hombre_por_edad` | lista de (`edad_anios`, `fertilidad`) | 16 → 0; 18 → 1; 50 → 1; 65 → 0 (decisión del usuario, 2026-12-06, pregunta 12: estos valores) |
| `especies_funerarias` | lista de IDs de especie | Árboles de vegetación (chopo, taray…), por confirmar |

**Valores**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `edad_fin_infancia_anios` | 14 | 10–18 | Niños sin trabajar demasiado tiempo | Se trabaja de niño | F1; necesidades (consumo) |
| `edad_fin_adolescencia_anios` | 17 | 15–25 | Capacidad reducida demasiado tiempo | Sin etapa intermedia | F1; `edad_pareja_min_anios` |
| `capacidad_laboral` adolescencia | 0,7 | 0–1 | El adolescente no se nota | Un adolescente no sirve | Trabajo |
| `riesgo_por_edad` | F2 | 0–5 por año | Mortalidad disparada: la colonia se apaga | Nadie muere de viejo: sin generaciones | F3; F8; salud |
| `mortality_free_until_age_years` | 30 | 0 a la edad del último punto de la tabla | Nadie muere de viejo hasta muy tarde: sin generaciones | Vuelve la muerte por azar de niños y jóvenes | F2; F8; `riesgo_por_edad` |
| `mortality_end_min_age_years` | 100 | 1–150 | Se rechazan tablas de riesgo que acaban antes | La tabla puede acabar muy pronto y su última tasa vale para siempre | F2; `riesgo_por_edad` |
| `mortality_end_min_rate_per_year` | 1 | > 0 y ≤ 5 | Se exige una tasa final muy alta: nadie pasa mucho del último punto | Vidas muy largas más allá del último punto | F2; `riesgo_por_edad` |
| `salud_referencia` | 50 | 1–100 | La Salud media aumenta el riesgo de todos | La Salud media lo reduce | F2; atributos F3 |
| `pendiente_riesgo_salud` | 1 | 0–2 | La Salud decide quién muere | La Salud no importa | F2 |
| `factor_salud_min` / `_max` | 0,5 / 2 | 0,1–1 / 1–5 | La Salud decide quién muere | La Salud no importa | F2 |
| `factor_riesgo_carencia` | 3 | 1–10 | La carencia mata a todos antes de la privación | La carencia no importa | F2; necesidades |
| `tasa_formacion_pareja_anual` | 0,6 | 0–5 | Parejas al instante | Nadie se empareja: sin hijos | F4 |
| `edad_pareja_min_anios` | 17 | 17–30 | Empareja tarde | Empareja a adolescentes | F4 |
| `diferencia_edad_max_anios` | 15 | 1–60 | Parejas con grandes diferencias | Pocas parejas posibles | Regla 13 |
| `espera_viudedad_anios` | 1 | 0–10 | Viudos eternos | Sin duelo | Regla 14; ánimo |
| `tasa_concepcion_anual` | 0,45 | 0–3 | Natalidad explosiva | Sin relevo generacional | F5; F8 |
| `gestacion_dias_naturales` | 274 | 200–300 | Hijos muy tarde | Hijos casi inmediatos | Regla 16 |
| `espera_posparto_anios` | 0,5 | 0–3 | Pocos hijos por pareja | Hijos seguidos | Regla 15 |
| `prob_mujer` | 0,5 (decisión del usuario, 2026-12-06, S1) | 0,3–0,7 (válido 0–1) | Faltan hombres: pocas parejas con hijos; con 1, ninguna | Faltan mujeres: lo mismo | Reglas 12, 13 y 15 |
| `pesos_orientacion` | 90 / 5 / 5 (decisión del usuario, 2026-12-06, S2) | heterosexual + bisexual ≥ 60 % | Con mucho peso homosexual, pocas parejas con hijos | Con peso 0, esa orientación no existe | Reglas 12, 12b y 13 |
| `fertilidad_hombre_por_edad` | 16 → 0; 18 → 1; 50 → 1; 65 → 0 (pregunta 12) | meseta de 1 al menos de 18 a 45 años | Meseta larguísima: ninguna diferencia con hoy | Meseta corta: las parejas dejan de concebir por la edad del hombre y baja la natalidad | Reglas 13 y 15; F5; diferencia de edad máxima de la pareja |
| `v_min_funeraria` | 0,5 | 0–1 | Casi ninguna especie elegible: siempre la mejor | Cualquier especie elegible | F7; vegetación |

**Calibración de partida.** Con los valores propuestos, una colonia de 12 fundadores adultos con comida y plazas, con tres parejas fértiles, tiene unos 0,9 partos por año de calendario (0,29 por pareja, F5), pasa de 12 a unos 17 colonos en 10 años de calendario (la primera pareja tarda unos 0,8 años y el primer parto llega hacia los 3,8: unos 1,9 partos por pareja en 10 años, menos unas 0,7 muertes) (unos 48 minutos reales a 50x) y llega al equilibrio por la comida y las plazas, no por un tope. Todo es provisional hasta el soak, con cultivos, recolección y salud (necesidades, pregunta 16).

**Calibración con sexo y orientación (2026-12-06).** El texto anterior supone «tres parejas fértiles» entre los doce fundadores. La cuenta cambia de forma, no mucho de tamaño:
- **Antes:** hasta 6 parejas; cada una tenía a alguien que podía gestar con probabilidad 0,75: unas 4,5 parejas con posible gestante, antes de mirar las edades.
- **Con el cambio** (`prob_mujer` 0,5): las parejas de mujer y hombre son como mucho el menor de los dos grupos; con 12 fundadores, 4,65 de media. Los pesos 90/5/5 lo bajan a algo más de 4. Antes de mirar las edades.
- La natalidad esperada es parecida, pero con más varianza entre partidas (depende del reparto de sexos). **El soak debe volver a medirla** (CA-55, CA-57) y este texto de calibración se reescribe con sus cifras.
- **Efecto de la edad del hombre (S7):** con los valores propuestos, los fundadores de 16 a 45 años tienen fertilidad 1 desde los 18 y 0,5 a los 17 (F5 interpola entre 16 → 0 y 18 → 1; decidido el 2026-12-09), así que casi no cambia la natalidad inicial. Sí cambia en la colonia vieja: una pareja con un hombre de más de 50 años concibe cada vez menos y deja de hacerlo a los 65, aunque la mujer sea fértil (antes solo contaba la mujer).

**Para los modders:** la tabla de riesgo, `mortality_free_until_age_years`, las dos de fertilidad, las etapas, las especies funerarias, las tres listas de nombres, `prob_mujer` y `pesos_orientacion` son datos. Los valores de sexo y de orientación no: son una lista cerrada. Un mod de código puede emitir `morir` (nuevas causas) a través de `TheGrass.ModApi`, sin escribir el estado.

## Requisitos visuales y sonoros
- **La edad se ve** (atributos, requisito 8): al menos niño, adulto y anciano se distinguen por la silueta o la postura, no solo por el color (un cuerpo más pequeño, un cuerpo erguido, un cuerpo algo encorvado y más lento). Los adolescentes y la madurez pueden reutilizar la del adulto en el greybox.
- **El nacimiento se ve:** aparece un colono pequeño en el hogar de sus padres. No hay animación ni marca.
- **La muerte se ve en el árbol:** el colono desaparece del mundo y, a lo sumo un paso después, aparece una plántula en la zona Bosque de difuntos (principio transversal); si no hay zona o está llena, no aparece nada hasta que haya sitio. Es una señal en el mundo; no hay ninguna marca de interfaz sobre los árboles funerarios (decisión del usuario, 2026-11-26). El árbol muerto o el tocón son los de vegetación (su regla 13), y son lo que marca el sitio.
- **Sonido (sin especificar, P):** sin sonido propio en el MVP. El sound-designer podría proponer un sonido suave y ambiental al plantar el árbol; nunca será el único indicador.

## Requisitos de interfaz
Casi todo es consulta. La única acción del jugador es «replantar» (regla 22). Textos de claves de traducción, con plurales, nunca solo por color.

**Panel del colono** (`interfaz/capas-de-informacion`)
- Nombre, **sexo**, edad en años enteros, etapa en texto, estado (Vivo, o Fallecido con la fecha, la edad y la causa).
- Los padres, la pareja y los hijos, enlazados, **también los fallecidos** (atributos, requisito 9).
- Se muestra el sexo y no la orientación (decisión del usuario, 2026-12-06, S5). Los textos sobre un colono concuerdan con su sexo (ADR-0027 D5). Sin diferencia de silueta por sexo en el greybox (S9).
- **Causa de muerte** (decisión del usuario, 2026-12-08). La ficha del difunto y el aviso `colono_fallecido` reciben la causa como parámetro. Los textos van en `data/locale/<lang>/` (ADR-0027), nunca en el código; la forma de la clave la fija la historia. Una muerte por sorteo muestra solo «Causas naturales», aunque una carencia le triplicara el riesgo. Textos:

  | ID de causa | `en` | `es` |
  |---|---|---|
  | `natural_causes` | Natural causes | Causas naturales |
  | `water_deprivation` | Thirst | Sed |
  | `food_deprivation` | Hunger | Hambre |
  | `heat_deprivation` | Cold | Frío |

- «Embarazada», si procede, sin fecha de parto (regla 25; decisión del usuario, 2026-11-27, pregunta 5).
- Si es un difunto, su árbol: el estado (vivo, muerto, tocón, sin árbol, pendiente) y un acceso a él. Es una consulta, no una marca en el mundo.

**Zona «Bosque de difuntos».** Delimitarla es una acción de zona (de `produccion/zonas`, igual que el resto de zonas); aquí solo se consulta: en la ficha de un difunto, «sin árbol: pendiente» es un estado, nunca un aviso ni una predicción.

**Acción «replantar».** Sobre el árbol muerto o el tocón de un difunto (o desde el panel de este), una acción del jugador: se registra como orden, y se aplica con la validación de la regla 22.

**Lista de colonos:** columnas edad, etapa y pareja; filtros por etapa y por estado (también los Fallecidos, que atributos pregunta en su pregunta 6); ordenable y con teclado.

**Resumen de la colonia:** colonos por etapa, nacimientos y muertes de ayer, y la edad media al morir de los fallecidos. Todos son datos pasados: no hay «esperanza de vida» proyectada ni «próximos nacimientos» (regla 25).

📌 Interfaz: el ux-designer debe especificar estas pantallas en `interfaz/capas-de-informacion` antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| `partida/tiempo` | Regla 5: la edad es una función del contador | Reglas 4 y 5; F1 |
| `partida/tiempo` | Regla 12: fases 1 y 3, comandos de la fase 1 siguiente, orden de los pasos diarios | Reglas 8, 10, 16 y 19 |
| `partida/tiempo` | Regla 10: registro de órdenes del jugador; comandos rechazados | Reglas 8 y 22 |
| `colonos/atributos-y-habilidades` | Reglas 6 y 7: declive y herencia; F1: Salud efectiva; requisitos 8 y 9; preguntas 1 y 3 | Reglas 5, 10 y 16; F2 |
| `colonos/necesidades` | Regla 19: comando de muerte por privación; reglas 16 y 21: plazas y fases | Reglas 8, 9 y 15 |
| `colonos/necesidades` | Requisito 6 y F1: `edad_adulta_anios` y `factor_consumo_nino` | Regla 7 |
| `ecologia/vegetacion` | Reglas 13 y 17: muerte de la planta y plantar; F3: viabilidad; pregunta 13b | Reglas 19 a 22; F7 |
| `produccion/zonas` | Delimitar zonas; tercer tipo de zona, ni urbana ni de explotación (propuesta) | Regla 19; requisito 20 |
| `colonos/trabajo` | Regla 18 y 21: cierre del día y orden de la fase 3; horas del día de la muerte descartadas | Requisitos 3 y 4 |
| `interfaz/avisos` | Reglas 2, 3 y 7: gravedad, catálogo, emisores futuros | Regla 26 |
| `docs/00-vision/pilares.md` | Pilar 5 y «No cumple» del pilar 1 (bonus plano) | Reglas 18 a 21 |

## Pendiente de arquitectura (→ ADR)
1. **Tipo numérico y tiradas por clave.** Las tiradas de muerte, pareja, concepción, sexo, orientación, nombre y especie salen de una clave (semilla, colono, día, propósito), no de un flujo secuencial (mismo criterio que atributos, ADR 2). Hace falta un generador por clave determinista y exacto en comparaciones con 1/365,25 días y con tablas. El sorteo de orientación es una elección ponderada exacta, como la de la especie funeraria.
2. **Edad exacta.** `contador − contador_nacimiento` con fracciones de día natural durante siglos; el ADR define el tipo (con el de atributos y tiempo).
3. **Almacenamiento de fichas.** Cientos de vivos y miles de fallecidos tras siglos (casos 21); si se archivan los fallecidos antiguos. La ficha, la pareja y la gestación son estado; la edad no. La ficha gana sexo y orientación (estado, entran en el hash).
4. **Búsqueda de sitio funerario.** Consultas de viabilidad y de celdas libres sobre las celdas de las zonas Bosque de difuntos (coste por muerte y por reintento de pendiente, no por paso); una zona grande con muchas muertes en un día puede pesar: el ADR decide si se mantiene un índice de candidatas ordenado por viabilidad que se invalide al cambiar la zona o plantar. Con la lista de pendientes sin zona, el reintento diario debe ser barato.
5. **Orden entre sistemas en la fase 3** (decidido, 2026-11-27: regla 10 y atributos, pregunta 3): trabajo → atributos → ciclo de vida → necesidades. El ADR lo fija en el orden de procesos.
6. **Estado de una gestación y de un árbol pendiente** en el guardado, y migración si un mod cambia la tabla de riesgo.
7. **Origen de los comandos** `morir` y `nacer`: declarar el origen (sistemas) y la numeración de secuencia por identificador.
8. **Punto de plantado dentro de la celda.** Vegetación planta en una posición, no en una celda: el ADR fija qué posición de la celda elegida usa `plantar` (por ejemplo, el centro) y cómo se comprueba `distancia_min_m` con ella.

## Preguntas abiertas
Las preguntas 1 a 12 están decididas (2026-11-27) y las **13, 14 y 15** (nacidas de la decisión de la pregunta 1) las decidió el usuario el 2026-11-28 en la segunda ronda del modelo de trabajo (Q13, Q14 y Q3); se conservan como registro. La primera `/design-review` (2026-11-28) abrió las **16 a 19** y la revisión cruzada (2026-11-30) la **20**: son las «Decisiones pendientes para el usuario», al final de esta sección; las 16 a 20 están decididas y no queda ninguna abierta.

1. **Decidido por el usuario (2026-11-27): ninguna de las opciones propuestas; habrá una zona específica «Bosque de difuntos».** ¿Quién elige el lugar del árbol del difunto? (D36; reglas 19 y 20)
   - Decisión: el jugador delimita la zona Bosque de difuntos (función de zona que define este sistema, sin microgestión por difunto); los árboles de los difuntos se plantan en ella automáticamente, en el sitio viable según la regla 20 (determinista). Casos: sin zona, zona llena o sin sitio utilizable, el difunto queda pendiente (regla 19); lo que no se deduce está en las preguntas 13 y 14. La propuesta de tipo de zona nuevo a `produccion/zonas` (aprobada) es el requisito 20; el 2026-11-27 el usuario precisó que es un **tercer tipo de zona** (ni urbana ni de explotación). Las preguntas 13, 14 y 15 (solape) se cerraron el 2026-11-28.
   - Opciones que se barajaron: (a) automático según el hogar del difunto; (b) zona funeraria opcional con respaldo automático; (c) el jugador elige cada sitio (descartada por microgestión, pilar 2).
2. **Decidido por el usuario (2026-11-27): (a), el sistema al morir. ¿Quién planta el árbol y cuándo?** (regla 19)
   - **(a, recomendada) El sistema, al morir:** una plántula aparece a lo sumo un paso después; el ritual es de `colonos/animo` más adelante.
   - (b) Un colono lo planta tras caminar al sitio (el ritual del árbol). Exige contratos con trabajo, transporte y ánimo, aún sin especificar.
3. **Decidido por el usuario (2026-11-27): (a), sorteo ponderado. ¿Cómo se elige la especie entre las viables?** (regla 20, F7)
   - **(a, recomendada) Sorteo ponderado por viabilidad** (por clave): variedad en el bosque funerario.
   - (b) La de mayor viabilidad: un monocultivo en cada sitio.
4. **Decidido por el usuario (2026-11-27): (a), el jugador con una orden. ¿Cómo se replanta?** (regla 22)
   - **(a, recomendada) El jugador, con una orden sobre el sitio:** es una condición (pilar 2), no una orden sobre un colono.
   - (b) La colonia replanta sola tras un plazo: el sitio nunca se pierde, pero el jugador pierde el papel.
   - (c) Ambas.
5. **Sin efecto desde el 2026-12-05:** el usuario decide que los colonos tienen sexo (opción b, con orientación); ver regla 12. *(Antes: Decidido por el usuario (2026-11-27): (a), marca `puede_gestar`. ¿Quién puede gestar?)* (regla 12)
   - **(a, recomendada) Una marca `puede_gestar` por colono** (probabilidad 0,5) y una pareja puede tener hijos si alguno puede y es fértil: sin sexo ni género en las reglas.
   - (b) Dos sexos en datos, y la pareja es de uno de cada.
   - (c) Sin gestación: cualquier pareja de adultos tiene hijos (más simple, sin fertilidad por persona).
6. **Decidido por el usuario (2026-11-27): (a), ocupa plaza. ¿Dónde vive un recién nacido?** (regla 15)
   - **(a, recomendada) Ocupa plaza:** se concibe solo si el hogar de la gestante es el campamento o una vivienda con plaza libre; necesidades da prioridad al hijo para esa plaza.
   - (b) Los niños comparten la plaza de un tutor y no ocupan plaza propia (cambio de reglas en necesidades, aprobada).
   - (c) Sin condición de plaza: el recién nacido queda sin plaza y duerme en el campamento (al raso).
7. **Decidido por el usuario (2026-11-27): (a), determinista. ¿Sigue siendo determinista la muerte por privación?** (regla 9; necesidades, pregunta 6)
   - **(a, recomendada) Sí:** la muerte llega a las `horas_agotado_letal` sin azar. Es testable y el comando de necesidades basta.
   - (b) Se convierte en un riesgo ponderado (con las mismas horas como umbral de riesgo máximo).
8. **Decidido por el usuario (2026-11-27): (a), estado al cierre del día. ¿Cómo entra la carencia en el riesgo de muerte?** (F2)
   - **(a, recomendada) Estado al cierre del día:** cualquier necesidad En carencia o Agotada multiplica el riesgo ×3. Sin contratos nuevos.
   - (b) Horas del día en carencia (necesidades las publica). Más preciso, más contratos.
   - (c) Sin efecto en el MVP: solo edad y Salud.
9. **Decidido por el usuario (2026-11-27): (a), ascendientes, descendientes y hermanos. ¿Qué parentescos impiden una pareja? ¿Los fundadores son parientes?** (regla 13; inicio y fin)
   - **(a, recomendada) Ascendientes, descendientes y hermanos (un progenitor en común) no se emparejan;** los fundadores no son parientes entre sí y no empiezan en pareja.
   - (b) Además, primos y tíos: puede dejar sin candidatos a una colonia pequeña.
   - (c) Sin restricción: más simple, y sin efecto en el juego (el techo genético está aplazado).
10. **Decidido por el usuario (2026-11-27): (a), trabajo → atributos → ciclo de vida → necesidades y horas de la muerte descartadas. Orden del paso diario y subcasos de atributos** (pregunta 3 de atributos; requisitos a trabajo, 3 y 4)
    - **(a, recomendada) Trabajo → atributos → ciclo de vida → necesidades;** atributos calcula los innatos del recién nacido al aplicarse `nacer`; las horas de quien muere ese día se descartan (el colono se congela al morir).
    - (b) Las horas del día de la muerte se aplican; el resto igual.
11. **Cambiada el 2026-12-05:** tres listas (mujer, hombre y neutra); ver regla 12b. *(Antes: Decidido por el usuario (2026-11-27): (a), lista corta en `data/`. ¿Nombres?)* (regla 1)
    - **(a, recomendada) Una lista corta en `data/`, sin apellidos y con repetidos permitidos;** el hijo no hereda nombre. Los mods la amplían.
    - (b) Nombre y apellido de familia (el apellido hereda), con más datos.
12. **Decidido por el usuario (2026-11-27): (a), informativo sin pausa. ¿Aviso por cada muerte?** (regla 26)
    - **(a, recomendada) Informativo, sin pausa:** `colono_fallecido`, agrupado por día.
    - (b) Sin aviso: se ve en la lista y en la plántula.
    - (c) Crítico con pausa automática. Choca con el ritmo de una colonia que envejece (50x).
13. **Decidido por el usuario (2026-11-28, Q13): (a), solo esperar; sin sitio, el árbol queda pendiente (reglas 19 y 20; casos 5 y 25).** Pregunta original: ¿qué pasa con el árbol de un difunto mientras no hay sitio en el Bosque de difuntos? Situación: no hay ninguna zona, o la zona está llena o sin celda utilizable. La base ya decidida es que el difunto queda pendiente y se planta cuando haya sitio; falta saber si la espera tiene salida.
    - **(a, recomendada) Solo esperar.** El difunto queda «sin árbol: pendiente» (estado en su ficha, sin aviso ni predicción) hasta que el jugador delimita o amplía una zona, o se libera una celda. Es lo que dijo el usuario (los árboles se plantan *en la zona*), no hay árbol fuera de ella y el jugador siempre decide dónde. Riesgo: un jugador que no sepa que existe la zona no ve árboles; se compensa con el estado en la ficha y en la lista, y con que el tipo de zona aparezca con los demás en la interfaz.
    - (b) Respaldo solo si **no existe ninguna zona**: se planta cerca del hogar del difunto, con la regla antigua (sitio de mayor viabilidad en un radio, que reintroduce `radio_busqueda_funeraria_m`). Con zona llena, espera. Evita el mundo sin árboles al principio, a costa de árboles donde el jugador no los quiso.
    - (c) Respaldo siempre que el difunto lleve más de `dias_espera_funeraria` días pendiente (parámetro nuevo): garantiza el árbol («nada desaparece») aunque el jugador no haga nada, pero diluye la zona.
14. **Decidido por el usuario (2026-11-28, Q14): (a), con varios Bosques, la mejor celda de todos (regla 20, F7; caso 26).** Pregunta original: con varias zonas Bosque de difuntos, ¿dónde se planta?
    - **(a, recomendada) En la celda de mayor viabilidad de todas las zonas juntas** (empate: menor índice): el valle decide qué zona se llena primero; es sencillo y determinista, y premia al jugador que pone el bosque donde llega el agua.
    - (b) En la zona más cercana al hogar del difunto con celda libre, y dentro de ella por viabilidad: reparte los árboles cerca de cada barrio, a costa de plantar en peor sitio y de una consulta de distancia por zona.
    - (c) Las zonas se llenan por orden de creación: previsible, pero ignora la viabilidad.
15. **Decidido por el usuario (2026-11-28, Q3): (b), el Bosque de difuntos no solapa ninguna zona (regla 19). La opción recomendada (a) queda descartada.** Pregunta original: ¿se solapa el Bosque de difuntos con zonas urbanas o de explotación? (regla 19; nacida el 2026-11-27 al decidir que es un tercer tipo de zona; zonas, regla 1, solo prevé el solape entre explotaciones). Hay dos huecos: el solape entre clases y qué celdas cuentan.
    - **(a, recomendada) Solape con zona urbana sí; con zona de explotación, no.** Un bosquete dentro del pueblo es lo natural; las celdas bajo un edificio o una pila no son candidatas (vegetación ya no las da libres para plantar) y no hace falta rechazar nada. Con una zona de explotación no se solapa: un leñador o un recolector no deben talar el árbol de un difunto (el árbol lleva la etiqueta `difunto`; ver la propuesta a recolección en el informe). Una celda del Bosque de difuntos pertenece a un solo Bosque de difuntos.
    - (b) No se solapa con ninguna otra zona: cada celda, un uso. Simple, pero obliga a apartar suelo en el pueblo y el cementerio no puede estar junto a las casas.
    - (c) Se solapa con todo, y los árboles de difuntos quedan fuera de toda tala o recolección por su etiqueta, sin rechazar nada. Máxima libertad; deja a recolección y minería una excepción que mantener.

### Decisiones pendientes para el usuario (primera `/design-review`, 2026-11-28)
Nacen de la revisión; no reabren las preguntas 1 a 15. **Las cuatro están decididas el 2026-11-29 (C16–C19, las recomendadas) y aplicadas en las reglas 13, 15, 16 y 19 y en los casos 4 y 12.**

16. **Decidido por el usuario (2026-11-29): (a), C16: reservar y comprobar.** Plantados en curso: ¿qué celdas puede elegir el siguiente difunto? (regla 19, F7, caso 12). `plantar` se aplica en la fase 1 del paso siguiente, así que la celda elegida sigue libre mientras tanto. Varias muertes del mismo paso (o un pendiente reintentado y una muerte) eligen la misma celda, o celdas a menos de `distancia_min_m`, y vegetación rechaza la segunda (su regla 17). Así el caso 12 («el primero elige el mejor sitio») no se cumple. Además, ningún contrato dice cómo se entera este sistema del rechazo.
    - **(a, recomendada) Reservar y comprobar.** Las celdas con un `plantar` emitido y aún sin aplicar no son candidatas, y `distancia_min_m` se mide también desde sus puntos. En el paso diario siguiente, si no existe ninguna planta con la etiqueta del difunto, el difunto vuelve a pendientes. Sin contratos nuevos con vegetación (aprobada).
    - (b) Vegetación emite un evento de «plantado rechazado» con la etiqueta. Es un cambio a una especificación aprobada, y la reserva de (a) seguiría haciendo falta para el caso 12.
    - (c) Un solo plantado por paso; los demás difuntos quedan pendientes hasta el día siguiente. Simple, pero retrasa los árboles en una hambruna.
17. **Decidido por el usuario (2026-11-29): (a), C17: excluidos el mismo día; las muertes se aplican antes que los nacimientos.** Colonos sorteados para morir que aún no han muerto (reglas 10, 13, 15 y 16, caso 4). La muerte sorteada en la fase 3 se aplica en la fase 1 siguiente, así que durante el resto de la fase 3 ese colono sigue Vivo. Falta decir si puede ser candidato de pareja, concebir o parir, y en qué orden se aplican `morir` y `nacer` cuando caen en la misma fase 1. Ese orden decide si nace el hijo y si la colonia se extingue.
    - **(a, recomendada) Excluidos el mismo día.** Los sorteados para morir ese día no sortean pareja ni son candidatos, no conciben y, si son la gestante, no se emite su `nacer` (la gestación se pierde, como en el caso 2). En la fase 1, las muertes del sistema se aplican antes que los nacimientos. La regla 13 («los que mueren ese día no participan») pasa a decirlo así.
    - (b) Siguen participando hasta que se aplica la muerte; el `nacer` de una gestante muerta se rechaza (caso 4), y una pareja formada con un sorteado queda viuda al paso siguiente. Más simple, pero produce parejas de un día.
18. **Decidido por el usuario (2026-11-29): (a), C18: sin reserva.** ¿Se reserva la plaza libre durante la gestación? (regla 15.3). La plaza solo se mira al concebir; en los 46 días de gestación la puede contar otra pareja o la puede ocupar otro colono.
    - **(a, recomendada) Sin reserva.** La plaza solo se comprueba al concebir. Al nacer, necesidades da prioridad al hijo para la plaza libre de sus padres (requisito 10) y, si no queda ninguna, aplica su regla de colono sin plaza. Sin contratos nuevos.
    - (b) La concepción reserva una plaza de la vivienda hasta el parto. Es un contrato nuevo con necesidades (aprobada).
19. **Sin objeto desde el 2026-12-05** (C19 deja de poder ocurrir: solo la mujer gesta; regla 15). *(Antes: Decidido por el usuario (2026-11-29): (a), C19: la de menor identificador de las que pueden.)* Si los dos miembros pueden gestar, ¿quién concibe cuando la de menor identificador no puede? (regla 15). Por ejemplo, porque está en posparto, en carencia o fuera de la franja fértil.
20. **Decidido por el usuario (2026-11-30): el campamento exige plaza libre para concebir, con `plazas_campamento`** (E-A10, regla 15.3). El parámetro es de `partida/inicio-y-fin` (regla 5; valor 12, provisional hasta el soak, su pregunta abierta 1); este sistema solo lo lee. Sin plaza libre en el campamento, no concibe quien tiene allí su hogar.
    - **(a, recomendada)** De las que pueden gestar y cumplen las condiciones 15.1 y 15.2 con fertilidad mayor que 0, la de menor identificador.
    - (b) Siempre la de menor identificador; si no cumple, la pareja no concibe ese día.

## Cambios posteriores
- **2026-12-08, muerte solo por causas explícitas antes de los 30** (decisión del usuario; `production/informes/cambios-de-diseno/propuesta-2026-12-08-muerte-solo-causas-explicitas.md`, con revisión del systems-designer). Cambian el resumen, las reglas 8, 10 y 11, la tabla de estados, el requisito 17, F2, F8, los casos 13 y 20, los parámetros y su validación (`mortality_free_until_age_years`) y los requisitos de interfaz (textos de la causa). La causa `risk` pasa a `natural_causes`. F3 no cambia. Las cifras están calculadas a mano y las confirma el soak (CA-51, CA-52, CA-100).

## Propuestas de propagación (para la sesión principal)
Nada de esto se ha editado aquí: los documentos afectados están aprobados o son compartidos. Va por `/propagate-design-change`.
1. **`produccion/zonas` (aprobada): tipo de zona nuevo «Bosque de difuntos». Ya aplicada** (revisión del 2026-11-28): zonas lo recoge en su regla 17, sin aforo ni asignación y sin solape (Q3), y lista este sistema. Queda como registro (requisito 20; decisión del usuario, 2026-11-27). Es un **tercer tipo de zona**, ni urbana ni de explotación (decisión del usuario, 2026-11-27: modelo de trabajo, pregunta 14; la propuesta `propuesta-modelo-de-trabajo.md` recomendaba una zona de explotación sin trabajo, y el usuario eligió un tipo aparte). Se delimita, amplía, reduce y borra como el resto de zonas; no tiene aforo, dominio, procesos, capacidad ni puestos (no entra en FM1 a FM5 ni en el reparto de trabajo), puede haber varias y su función la define `colonos/ciclo-de-vida` (regla 19). Cambios que le tocan a zonas: describirlo como tercera clase en el resumen y en las reglas 1 y 14 y 15 nuevas de la propuesta, y su herramienta y su patrón en la capa de zonas. **No solapa ninguna zona** (decisión del usuario, 2026-11-28, Q3): zonas debe rechazar el solape del Bosque con cualquier otra zona, incluido otro Bosque. La propuesta de modelo de trabajo, §5, lo recogía como zona de explotación: pasa a este texto.
2. **`colonos/necesidades` (aprobada):** `edad_adulta_anios` pasa a leer `edad_fin_infancia_anios` (requisito 9); prioridad del recién nacido para la plaza de sus padres (requisito 10); orden de la fase 3 trabajo → atributos → ciclo de vida → necesidades (decisión pregunta 10). Además (revisión del 2026-11-28): sus líneas que dicen que el umbral de privación «se convierte en un riesgo ponderado» contradicen la regla 9 (pregunta 7: determinista), y su caso 8 («la plaza de sus padres») debe alinearse con el requisito 10.
3. **`ecologia/vegetacion` (aprobada):** etiqueta de origen en `plantar`, estado de una planta por identificador, viabilidad y «celda libre para plantar» consultables (requisitos 12 y 13).
4. **`interfaz/avisos` (aprobada):** añadir `colono_fallecido` al catálogo (requisito 16).
5. **`colonos/atributos-y-habilidades` (aprobada):** las horas del día de quien muere se descartan; innatos del recién nacido calculados al aplicarse `nacer` (requisitos 5 a 8; orden de fase 3).
6. **Mapa de sistemas y trazabilidad (índices):** listar zonas, vegetación, avisos, salud, trabajo e inicio y fin como dependencias de la fila de ciclo de vida; el árbol de sistemas, el tipo de zona nuevo de `produccion/zonas`.
7. **`docs/00-vision/descripcion-del-juego.md`:** nada que cambiar; D36 dejaba la decisión de quién elige el lugar a esta especificación y queda decidida aquí (la descripción dice «bosques funerarios»; la zona es coherente).
8. **`colonos/trabajo` (borrador, otra sesión):** su `f_edad_trabajo` («16 años o más; 1») es la `capacidad_laboral` de este sistema (regla 6: 0 hasta los 14, 0,7 hasta los 17, 1 después). Alinear nombre y valores.
