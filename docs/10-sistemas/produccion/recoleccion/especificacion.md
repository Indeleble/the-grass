---
titulo: Recolección
sistema: produccion/recoleccion
estado: aprobado
fecha: 2026-11-29
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, ./pruebas.md]
---

# Recolección

## Resumen
**Recolección** es el trabajo de sacar del mundo lo que ya está en él: en el MVP, **talar** plantas (madera, leña y residuo vegetal) y **recoger frutos** (comida). El jugador no manda recolectores: dibuja una **zona de explotación** (de `tala` o de `recoleccion`: otra capa del mapa, no una subzona) y la asigna a mano a **edificios de trabajadores** de zonas urbanas de su dominio (madera, recolección) o al campamento; los **genéricos** de esas zonas urbanas (leñadores, recolectores) salen a esa zona de explotación, eligen solos qué planta atender, y llevan o dejan lo recogido donde las reglas de recursos y almacenamiento mandan. (Modelo de trabajo, decidido por el usuario el 2026-11-27: `produccion/zonas/propuesta-modelo-de-trabajo.md`.) Recolección es **fuente** de recursos (entrada «extraída del mundo», recursos regla 6a): no los inventa, los saca de plantas que vegetación simula, y lo que saca lo paga el árbol o el arbusto (tala) o se repone cada año (fruta).

Esta especificación define los tipos de recolección, el área de recolección, qué plantas se eligen, cuánto trabajo cuesta, cómo se reparte la salida y cuándo para. También responde con números al **requisito clave de `colonos/necesidades`**: en el MVP no hay otra fuente de comida, la comida inicial (540 kg) dura hasta el día 31 y sin una primera fuente la colonia muere hacia el día 41. **Conclusión (detalle en F4, regla 12 y `pruebas.md`):** con lo aprobado hoy, la recolección **no puede cubrirlo**, porque ninguna planta da comida; con dos propuestas concretas (una cosecha de tunas del nopal en vegetación y una nopalera de arranque en generación) **sí cubre el puente del primer año** y unos tres años con la población de arranque; **no cubre la comida sostenida** de una colonia que crece, que es de `agricultura/cultivos`. **Con el modelo de trabajo (2026-11-27) el campamento inicial emplea a los 12 colonos desde el día 1, así que la recolección ya no espera al primer edificio de trabajo**: el camino crítico del día 31 deja de pasar por un edificio y pasa por dibujar y asignar la zona de explotación a tiempo (F4, F4b).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa (aprobada), ecologia/vegetacion (aprobada), produccion/zonas (aprobada, con el modelo de zonas urbanas y de explotación ya incorporado), produccion/recursos-y-materiales (aprobada), logistica/almacenamiento (aprobada), colonos/trabajo (borrador)` · Contrato con: `colonos/necesidades (aprobada), mundo/terraformacion (aprobada: comparte horas_retirar_planta), colonos/atributos-y-habilidades (aprobada), logistica/transporte y colonos/transporte (sin especificación), construccion/edificios (borrador), colonos/ciclo-de-vida (borrador), colonos/ocio (borrador), agricultura/cultivos (sin especificación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: propuesta de esta especificación, para revisar con atención. **Provisional**: contrato con un sistema que aún no tiene especificación aprobada (trabajo y edificios, en borrador; transporte y cultivos, sin especificación). **Citas a zonas:** las marcas `M<n>` y `FM<n>` remiten a la numeración de `produccion/zonas/propuesta-modelo-de-trabajo.md`; en `produccion/zonas/especificacion.md` (aprobada, que ya recoge el modelo) equivalen a: FM1–FM6 → F1–F6 de zonas; M3, M11, M13 y M14 → regla 14; M12 → regla 15; M16 → regla 13; M19 → regla 16; M8–M10 → reglas 7, 8 y 10 (primera revisión, 2026-11-28). `[PREGUNTA]`: sin decidir; todas se repiten en «Preguntas abiertas», con opciones y la recomendada. «(decisión del usuario, fecha)»: ya decidido en otro documento y aquí no se reabre. Las preguntas 1 a 18 las decidió el usuario el 2026-11-27 (las recomendadas, salvo la 13); las menciones «pregunta N» del texto remiten a esas decisiones, ya cerradas. **`(M)`**: ajuste del rediseño del modelo de trabajo (2026-11-27), decidido por el usuario en `produccion/zonas/propuesta-modelo-de-trabajo.md` (sus preguntas 1–19 con la recomendada, salvo las 7, 10, 12, 13 y 14 que cambió). Las preguntas nuevas de este rediseño son la 19 y la 20, cerradas por el usuario el 2026-11-28 (segunda ronda: Q2 y Q10). Esta especificación **no edita** `data/`: los valores son propuestas.

## Origen en la descripción
- §3 Día a día: «Los colonos se asignan a los puestos y ejecutan el trabajo […]. El jugador no mueve recursos a mano.» §4 Zonas y producción: «El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene.» §4 Zonas y producción: «El almacenamiento es local y global.»
- §6 Necesidades y trabajo: un colono necesita comida y calor y trabaja en los puestos que generan las zonas; no se microgestiona.
- §4 Flora y fauna (D10, D23, D24): flora mediterránea semiárida con el nopal naturalizado, «alimento, forraje, agua y setos» (D23); las especies húmedas solo donde el ecosistema las merece.
- §7 Punto de partida: piedra, madera, fibras; D35: la leña sale de talar, y «quemar es talar»; D33: lo que nadie recoge se acumula donde se produce.
- Pilar 3 («los recursos naturales se regeneran cuando corresponde»: Lore 12.1.7) y su anti-pilar «sin recursos que aparezcan sin origen ni ciclos»; pilar 2 (corolario: política por zona, no orden por colono); pilar 1 (talar el soto cambia el valle); principio transversal («se avisa del estado, no de la predicción»; «las marcas de trabajo son de la obra»).
- Mapa de sistemas, fila 16: `produccion/recoleccion`, Núcleo, MVP, depende de generación, vegetación, zonas y trabajo. Requisito de necesidades (decisión del usuario, 2026-11-27, su pregunta 15): ~18 kg/día para 12 colonos; primera fuente antes del día 31; sin ella, la colonia muere hacia el día 41. README del subsistema: «tala, canteras, arcilla, chatarra y recolección silvestre, y cómo se regeneran los recursos naturales cuando corresponde» (**las canteras y la arcilla salen de aquí por decisión del usuario, 2026-11-27**: ver la frontera con minería).
- Requisitos que otros dejan a recolección: zonas («Requisitos que deja a otros sistemas»), recursos (reglas 9 y 10: `horas_retirar_planta` compartido), vegetación (talar), terraformación (regla 13), almacenamiento (regla 5: el productor decide si para sin hueco), generación (regla 8: las xerófilas no se talan en el MVP).

**Lo que queda fuera del MVP** (todo con motivo; cada punto no decidido es una pregunta):
- **Caza y pesca** (D29): dependen de fauna (`ecologia/fauna`, Alpha). Sin fauna no hay qué cazar.
- **Canteras, arcilla y grava: no son de recolección ni de terraformación.** Decisión del usuario (2026-11-27, pregunta 13): tendrán su **propio sistema completo, `produccion/mineria`** (con su dominio tecnológico, zonas, edificios, etc.), que se especifica en otra sesión. Recolección no define ningún tipo `extraer`, ni sobre roca ni sobre arcilla.

**Frontera recolección / minería.** **Recolección = lo que crece en la superficie y lo suelto** (plantas: tala y frutos; más adelante caza, pesca, chatarra suelta de ruinas y recogida de lo que yace en el suelo sin excavar). **Minería = lo del subsuelo** (extraer roca, arcilla, grava, arena y minerales de la columna de estratos, con excavación). Lo que hoy hace terraformación al cambiar el terreno (nivelar, excavar y apilar su material como acopio) sigue siendo suyo; la minería es la extracción **productiva y continua** de ese material como actividad económica. Los límites finos (quién saca el material de un desmonte de terraformación y si minería puede sustituirlo) son de la especificación de minería y se piden como propuesta a terraformación (Propuestas).
- **Chatarra:** viene de las ruinas (`progresion/ruinas`, Vertical slice).
- **Recoger leña muerta sin talar:** vegetación la dejó fuera del MVP (su regla 5) y no simula leña caída. Pregunta 12.
- **Plantas útiles distintas del nopal** (fibras, hierbas medicinales, junco): sin recursos definidos (recursos, «Inventario de los borradores»). El esquema de tipos de recolección los admite sin cambios.

## Visión general
Recolección es un **productor** en el sentido de zonas: declara tipos de proceso (`talar`, `recoger_frutos`) y dos **tipos de explotación** (`tala`, de dominio madera, y `recoleccion`, de dominio recolección). Cada tipo de recolección es un dato: qué plantas son su objetivo, qué comando manda a vegetación (`talar`, `cosechar`), cuánto trabajo cuesta, a qué categoría de habilidad pertenece y cómo sale lo recogido.

El ciclo, sin decisiones del jugador salvo la zona de explotación y a quién se asigna (M):

1. El jugador delimita una **zona urbana** (zonas) de dominio madera o recolección con un **edificio de trabajadores** y una pila, y dibuja una **zona de explotación** de `tala` o de `recoleccion` sobre las plantas que quiere aprovechar, que **asigna a mano** a ese edificio (el botón «crear zona» del edificio la crea ya asignada; edificios, regla 8). Al empezar, sin edificio, puede asignarla al **campamento**, cuyos 12 genéricos hacen de todo (zonas, M19). **El campamento cuenta como un edificio de trabajadores** (decidido por el usuario, 2026-11-28, Q2): se le asigna una zona de explotación a mano como a cualquier edificio de trabajadores y tiene su botón «crear zona».
2. Cuando el proceso está **operativo** y hay genéricos repartidos a esa zona de explotación (zonas, FM5), el colono asignado por `colonos/trabajo` elige la planta elegible más conveniente de la zona de explotación, la reserva y va hasta ella.
3. **Talar:** trabaja `horas_retirar_planta`; la planta entrega lo que dice vegetación (F11) y queda como cepa, tocón o muerta según vegetación. Lo que sale nace como montón en su celda.
4. **Recoger frutos:** recoge kilos de los frutos maduros que tiene la planta, sin dañarla, y lleva la carga a la pila local de **su zona urbana** (la del trabajador, no la de la zona de explotación, que no tiene pilas).
5. Si la pila no tiene hueco, el proceso **para** en esa zona urbana (nada se tira ni se amontona sin fin); el jugador decide subiendo el límite, ampliando la pila o poniendo otra.
6. Un genérico sin zona de explotación asignada, o con la explotación agotada, entra en **ocio** (no tiene nada que hacer) pero **no se desasigna** de su puesto ni cambia a otro puesto (decidido por el usuario, 2026-11-28, Q6). El ocio lo gestiona `colonos/ocio` (ocio general y laboral); **en el MVP los colonos en ocio pasean** hasta que tienen que cubrir una necesidad o cumplir su trabajo (Q5). Un genérico solo hace la tarea genérica de su dominio (el leñador, `talar` en zonas de tala; el recolector, `recoger_frutos` en zonas de recolección) y no ocupa edificios (Q1). El juego avisa de que el edificio no tiene zona de explotación o de que se ha acabado (aviso de estado, nunca predicción: regla 16).

Recolección no extrae nada del subsuelo (canteras, arcilla, grava: `produccion/mineria`, sistema propio). Recolección no calcula qué crece ni cuánto da una planta: eso es de vegetación. No decide quién trabaja ni cuánto rinde un colono: eso es de `colonos/trabajo` y `colonos/atributos-y-habilidades`. No lleva las mercancías sueltas: eso es de `logistica/transporte`.

## Fantasía del jugador
La del que pone un cesto junto al nopal. Dibuja una zona de recolección sobre la nopalera junto al campamento, la asigna al campamento (o a su primera caseta de recolección), y en verano ve a colonos ir y venir con cestas, los nopales perder sus tunas rojas y la comida subir en la pila. Dibuja otra, de tala, sobre el soto del arroyo y ve caer los chopos uno a uno, las cepas brotar al año siguiente, la leña crecer y el soto aclararse. Si se pasa, el soto se queda en tocones y lo ve en el paisaje, no en un aviso.

Lo que nunca debe sentir: que tiene que asignar colonos a plantas o a cestas (pilar 2: asignar una zona de explotación a un edificio es una condición, no una orden sobre un colono); que el juego le avisa de que «la comida se acabará» (principio transversal: se avisa de lo que pasa, no de lo que podría pasar; el aviso crítico es el del hambre de necesidades); que un cesto vuelto a casa tira fruta o madera sin destino (pilar 3).

## Diseño detallado

### Reglas

1. **Qué es recolección** (P).
   - Sacar del mundo recursos que **ya están** en él, con un trabajo de colonos y sin consumir otro recurso. En el MVP, de las **plantas** de vegetación.
   - Es **fuente** en el sentido de recursos (regla 6a, «extraído del mundo por el sistema dueño de ese cambio»): la entrada la emite recolección con su tipo y su sistema (recursos, regla 6). La planta es la que cambia (vegetación): la tala la deja cepa, tocón o muerta; la cosecha de fruta no la daña.
   - Recolección **no escribe** en vegetación ni en las existencias: emite comandos (`talar`, `cosechar`) y entradas, y vegetación y recursos los aplican en la fase 1 del paso siguiente (regla 14).
2. **Tipos de recolección** (`data/`).
   - Cada tipo declara: un ID de texto estable; un nombre visible; su **objetivo** (las especies y el estado de planta que le sirven); el **comando** que envía a vegetación; los **recursos** que da (los fija vegetación, F11 y F1 de aquí); su **categoría de habilidad** y su **atributo principal y secundario** (`colonos/atributos-y-habilidades`, regla 8; zonas, regla 8); su **trabajo** (regla 7); su **modo de salida** (regla 8: `monton` o `carga`); y el recurso por el que **para** si no hay hueco (regla 9).
   - **MVP: dos tipos.**

     | ID | Objetivo | Comando | Da | Trabajo | Salida | Categoría (P) |
     |---|---|---|---|---|---|---|
     | `talar` | Plantas vivas o muertas en pie de las especies talables (regla 4) | `talar` (vegetación, regla 21) | madera, leña y residuo vegetal (vegetación, F11) | `horas_retirar_planta` por planta (compartido con terraformación) | `monton` | Madera; principal Fuerza, secundario Resistencia (pregunta 14) |
     | `recoger_frutos` | Plantas con frutos maduros de las especies con cosecha (regla 5) | `cosechar` (vegetación, F1 de aquí) | `comida` (kg) | `rend_frutos_kg_h` kg por hora (F2) | `carga` | Recolección; principal Conocimiento natural, secundario Destreza (pregunta 14) |

   - Un mod puede añadir tipos (otra planta, otro recurso) con el mismo esquema. Un tipo sin objetivo, sin recurso que dar o con un comando que no existe se rechaza al arrancar (Parámetros).
3. **Zonas de explotación de recolección** (M; sustituye al `area_recoleccion`, que ya no es una subzona; zonas, reglas 14 y 15 propuestas).
   - Hay **dos tipos de explotación**: `tala` (dominio madera; proceso `talar`) y `recoleccion` (dominio recolección; proceso `recoger_frutos`). Una zona de explotación es de **un solo tipo**: la casilla por tipo de recolección y la pregunta 6 («tipos activos por defecto») dejan de existir, porque cada tipo es una zona. Dónde se quiere talar y dónde recoger frutos son dos zonas distintas.
   - Es **otra capa** del mapa (zonas, M3): una celda puede estar a la vez en una zona urbana y en una zona de explotación; **no lleva edificios, subzonas ni pilas** y sus celdas bajo un edificio o una pila no cuentan mientras estén ocupadas (decisión del usuario, pregunta 11 del modelo, recomendada: exclusión derivada).
   - **Las zonas de explotación no se solapan nunca** (decisión del usuario, pregunta 10 del modelo): una celda está como mucho en una. Consecuencia: una `tala` y una `recoleccion` no pueden compartir celdas; sobre un terreno con chopos y nopales, el jugador las separa en el espacio. Delimitar o ampliar una zona que pisa otra se rechaza nombrándola.
   - **Asignación a mano, siempre** (decisión del usuario, pregunta 12): una zona de explotación se asigna a uno o varios **edificios de trabajadores** de zonas urbanas cuyo **dominio** la explota (`tala` a zonas de madera; `recoleccion` a zonas de recolección), o al campamento, que cuenta como edificio de trabajadores y es un destino de asignación manual más, sin ningún automatismo (decidido por el usuario, 2026-11-28, Q2). El botón «crear zona» del edificio de trabajadores abre la herramienta de zonas de explotación con tipo y edificio fijados y el jugador dibuja la zona (Q9). **El botón del campamento** (que no tiene dominio, así que no hay tipo fijado) **ofrece elegir `tala`, `recoleccion` o `cultivo`** y fija solo el edificio (decidido por el usuario, 2026-11-29, R27 (a); la tercera opción, de `agricultura/cultivos`, pregunta 13, 2026-11-30); se pueden quitar o añadir otros edificios después. Una zona sin asignar no se trabaja.
   - **Sin obra de preparación y sin material**: delimitarla es una condición, no una construcción. Cuenta desde que se delimita.
   - **Sin restricción física propia** (principio transversal: el juego valida la física, no el estado del agua): puede incluir celdas con agua, pendiente, camino, montones o cualquier otra cosa. Lo que no se pueda hacer allí lo decide la física: una planta bajo agua profunda no es alcanzable (regla 6); el trabajo espera, como en cualquier obra (`logistica/caminos`, reglas 6 y 9). **No tiene que estar dentro de la zona urbana ni cerca**: lo que cuesta la distancia es el viaje (regla 7), no una regla.
   - **Capacidad** (zonas, FM4): el máximo de trabajadores a la vez es el **menor** de su límite de tamaño, `floor(superficie útil / m2_por_trabajador[tipo])`, y de su límite de contenido: para `tala`, un leñador por planta elegible; para `recoleccion`, `recolectores_por_planta` por planta con fruta disponible (F1). El contenido se cuenta al empezar cada franja de trabajo y al cambiar la zona (zonas, M11), no con cada planta talada o cosechada a media franja. Lo que se agota durante la franja deja al trabajador sin objetivo (regla 6).
   - **Trabajadores:** los **genéricos** de las zonas urbanas asignadas (leñadores en una zona de madera, recolectores en una de recolección) o del campamento, repartidos con zonas, FM5. Un colono solo recoge dentro de las zonas de explotación asignadas a su zona urbana. Sin zona de explotación asignada o agotada, el genérico está en **ocio** y no se desasigna ni cambia de puesto (regla 10). Los genéricos **solo** hacen la tarea genérica de su dominio y no llenan edificios (Q1).
   - `superficie_minima_m2` del tipo: 4 (P, como la pila); solo al delimitar. `m2_por_trabajador[tala]` = 300 y `m2_por_trabajador[recoleccion]` = 100 (P, de zonas, FM4).
4. **Qué plantas se talan** (P).
   - Solo las de las **especies talables** de `data/` (MVP: `chopo`, `sauce`, `taray`, las que dan madera y leña). Las xerófilas (`retama`, `romero`, `tomillo`), el `nopal`, el `junco` y la herbácea **no se talan** en el MVP (generación, regla 8; decisión del usuario, 2026-11-25). Pregunta 7.
   - Una planta es **elegible** para talar si: está en una zona de explotación de `tala` asignada a la zona urbana del colono y no cubierta por un edificio ni una pila; está viva con S ≥ `s_base` o muerta en pie (no un tocón: vegetación, regla 21, no talar un tocón); no está reservada por otro colono ni tiene una obra de retirada encargada; y **su rendimiento esperado** (F11 de vegetación: madera + leña) **≥ `rendimiento_min_tala_m3`** (P: 0,05 m³). Es un umbral de sentido común: una planta que no da apenas nada y le cuesta vigor a la cepa (`dano_tala`) no se tala. Pregunta 8.
   - **Tocón:** no se tala. Retirarlo es de terraformación.
   - **Árboles de difuntos** (decidido por el usuario, 2026-11-29, R22 (a)): la elegibilidad **excluye toda planta con la etiqueta de origen `difunto`** (`colonos/ciclo-de-vida`), viva, muerta en pie o tocón, aunque su especie sea talable (`chopo`, `taray`) y aunque el Bosque de difuntos se reduzca o se borre y el árbol quede fuera. No depende del solape con las zonas de explotación. CA-62.
   - Talar es la misma acción que retirar con otro dueño (recursos, regla 10; vegetación, regla 21): da lo mismo (F11) y cuesta el mismo trabajo (`horas_retirar_planta`). **Diferencia de vegetación:** talar deja cepa o tocón y rebrota; retirar hace desaparecer la planta con su raíz.
5. **Frutos: lo que da una planta** (P; **propuesta a vegetación**, que hoy no define ningún alimento).
   - Vegetación declara por especie (en `data/` de especies) los datos de la cosecha: `comida_kg_adulta` (kg de fruta de una adulta plena en una temporada; 0 si la especie no tiene cosecha), `s_fructifica_min`, la ventana (`estacion_fruto`, `dia_inicio_fruto`, `dias_ventana`) y `dias_maduracion`. En el MVP solo el **`nopal`** (las tunas) tiene cosecha (D23: «alimento»).
   - Una planta **fructifica** cuando S ≥ `s_fructifica_min` (viva, no tocón ni muerta). La fruta madura **de forma gradual** desde `dia_inicio_fruto` durante `dias_maduracion` días (F1). Recolección puede coger lo maduro desde el primer día; no hay que esperar a que esté todo.
   - **Cosechar no daña la planta** y no cambia su vigor, su tamaño ni su dispersión: la fruta se repone cada ventana (el MVP no simula la fruta como estado salvo `cosechado_p`, un contador por planta que vuelve a 0 al empezar la ventana). Pregunta 9.
   - **La fruta que nadie coge** se cae y se pudre al terminar la ventana: su masa se queda en el suelo como materia orgánica de la celda de la planta, a través de vegetación (propuesta a vegetación: un aporte a F10). Nunca desaparece sin destino (pilar 3) y nunca llega a ser `comida` (no fue extraída). Pregunta 10.
   - Fuera de la ventana no hay fruta: el proceso `recoger_frutos` está *Detenido por el productor* (motivo «nada que recoger»). Es el estado de ahora, no una predicción.
6. **Elección del objetivo y reserva** (P; determinista, sin azar).
   - El genérico que trabaja un proceso elige, entre las plantas elegibles de la **zona de explotación** a la que zonas (FM5) lo ha repartido (de su tipo y asignada a su zona urbana), la que **minimiza la distancia en línea recta a su pila local de destino** (la pila de la regla 9, de su zona urbana), y si empatan, la de menor identificador. Es el criterio que menos acarreo causa (pregunta 17). Para `recoger_frutos`, la planta debe tener fruta disponible (F1) al elegirla.
   - **Reserva:** una planta la atiende **un solo colono a la vez** (talar) o varios, cada uno con su parte (frutos: la reserva es de kilos, no de planta). La reserva se libera al terminar, al cancelarse el trabajo o si la planta deja de ser elegible.
   - **Alcanzable:** una planta con agua profunda encima o cuya ruta es intransitable (`logistica/caminos`, regla 8) no es elegible; si deja de serlo durante el trabajo, este espera (como una obra bajo agua) y no se pierde.
   - **Sin planta elegible:** el proceso está *Detenido por el productor* (motivo «nada que recoger»). **Agotar la zona a media franja** (decidido por el usuario, 2026-11-29, R26 (a)): los genéricos quedan **sin objetivo hasta el recuento de la franja siguiente** (regla 3; zonas, regla 14) y pasan a ocio solo si entonces la capacidad es 0 (regla 10).
7. **Trabajo, rendimiento y habilidad** (Provisional: `colonos/trabajo`).
   - Recolección declara cuánto trabajo cuesta cada unidad y **trabajo** da las horas: cada paso, `colonos/trabajo` entrega a cada colono de un puesto las horas de mundo trabajadas y su **eficiencia** `ef` (1 = colono de referencia; la fórmula de la habilidad y los atributos es de trabajo, borrador `§Fórmulas de eficiencia`). El trabajo efectivo es `horas × ef`.
   - **Talar:** una planta cuesta `horas_retirar_planta` de trabajo efectivo (F2). Al completarlo se emite el comando `talar`.
   - **Frutos:** `rend_frutos_kg_h` kg de fruta por hora de trabajo efectivo (F2), hasta la carga (regla 8).
   - **El viaje** (ir a la planta y volver a la pila) lo hace el colono andando a su Velocidad efectiva (`colonos/transporte`) y **cuenta como horas del puesto** (el colono está trabajando) (pregunta 15). El tiempo de viaje lo calcula `colonos/transporte`; recolección solo lo pide. Como la zona de explotación puede estar lejos de la zona urbana (regla 3), D de F2 puede ser de cientos de metros; el viaje al **comedor de la jornada** (el edificio de trabajadores, o el campamento) a mediodía es otra cosa: **no cuenta como horas del puesto** (decidido por el usuario, 2026-11-28, Q10; regla 10).
   - **Práctica:** las horas de talar suman a la categoría Madera y las de frutos a Recolección (atributos, regla 8). Recolección no calcula habilidad: solo declara la categoría y los atributos (pregunta 14).
8. **Destino de lo recogido** (P; resuelve la frontera con zonas, regla 10, y almacenamiento, regla 4; pregunta 4). **(M)** El destino son los almacenamientos locales de la **zona urbana del trabajador** (o la pila del campamento), nunca de la zona de explotación, que no tiene pilas (zonas, M14). Si dos zonas urbanas explotan la misma zona de explotación, cada genérico lleva lo suyo a su zona.
   - Cada tipo declara su **modo de salida**:
     - `monton` (**talar**): lo que da la planta (madera, leña, residuo) **nace como montón en la celda de la planta** (recursos, regla 9, que cita «la leña de una planta talada»). Una tala da más masa de la que un colono carga (un chopo: 0,2 m³ de leña = 120 kg), así que el acarreo hasta la pila es de `logistica/transporte` (los montones valen un nivel por debajo de baja: almacenamiento, regla 6).
     - `carga` (**frutos**): lo que recoge **nace en la carga del colono**, en tránsito hacia el almacenamiento local de la zona con hueco (la cuarta manera de recursos, regla 9). La carga tiene un máximo `carga_max_kg` (Provisional: lo define `logistica/transporte` o `colonos/transporte`; aquí se usa 20 kg). Cuando se llena, o no queda fruta elegible, el colono va a la pila y la **deposita** (llegada con sitio apartado: almacenamiento, regla 10). Lo que no cabe al llegar (la pila se llenó) lo deja como **montón en la celda de la pila más cercana libre**, nunca lo tira (recursos, regla 9).
   - **Qué pila:** entre los locales de la zona con hueco para el recurso, la de mayor prioridad; si empatan, la más cercana en línea recta a la celda de la planta (frutos) o de la que parte (la regla 4 de almacenamiento); si empatan, la de menor identificador. Es el orden de almacenamiento sin cambios.
   - **No se declara la zona para nacer en la pila.** Zonas (regla 10) y almacenamiento (regla 4) dicen que lo que produce una zona nace en su pila local. Para una **recolección en zonas de explotación lejanas** eso haría aparecer la madera o la fruta en la pila sin que nadie la lleve, contra «lo nuevo nace en su sitio» (recursos, regla 9). Recolección usa la zona urbana del trabajador **solo para elegir el destino** (qué pilas, qué hueco) y la salida de la regla 8. (El modelo de trabajo propuesto confirma este ajuste: zonas, regla 10 propuesta.) Es un ajuste de interpretación que se propone a zonas y a almacenamiento (Propuestas).
   - **Nada se pierde:** si la zona no tiene pila con hueco, lo recogido (de carga) queda como montón donde el colono está al llenarse el cesto; el proceso, sin embargo, para antes por la regla 9.
9. **Parada por falta de hueco** (P; almacenamiento, regla 5: «lo decide el productor»; zonas, regla 7).
   - `talar` y `recoger_frutos` están **demandados por el stock**: se ponen *Detenido por el productor* (motivo «sin hueco») **para cada zona urbana** (los genéricos de una zona sin hueco paran y los de otra con hueco siguen: zonas, M14) cuando **ningún almacenamiento local de la zona urbana del trabajador tiene hueco** para el recurso principal del tipo: para talar, ni para la `leña` ni para la `madera` (basta con que quede hueco para una de las dos; el residuo vegetal no cuenta: su límite por defecto en la pila es 0; almacenamiento, pregunta 1) y, para frutos, para la `comida`. **Hueco** es el de almacenamiento (F3 de almacenamiento: contando lo reservado, comprometido y el sitio apartado para lo que ya va de camino), **menos lo ya talado o recogido por trabajadores de esa zona urbana y aún no llevado**: la leña y la madera de montones nacidos de su trabajo cuentan como ocupando el hueco hasta que llegan, para no talar el soto entero antes de que el transportista lleve el primer tronco. **Decidido por el usuario (2026-11-29), R25 (a):** lo pendiente **deja de contar en cuanto almacenamiento aparta su sitio** (desde entonces ya está en F3 de almacenamiento: no se cuenta dos veces) y **solo cuenta mientras exista en la zona urbana una pila que admita ese recurso (límite > 0)**: un montón que nunca llegará (madera por encima del límite, residuo con límite 0) no ocupa hueco para siempre. Cómo se lleva la cuenta es del ADR.
   - **Una zona urbana sin pila** no tiene hueco: el proceso para para sus genéricos. Esto es una decisión de recolección: zonas (regla 7) deja que el productor decida si exige tener dónde guardar, y zonas (CA-22) sigue valiendo para lo que se produzca sin pila por otras vías. Pregunta 5. Sin esta regla, una zona de tala sobre el soto vaciaría el soto: 12 colonos talan unas 96 plantas al día. **El campamento sí tiene pila** (la pila inicial de comida y leña, zonas, M19).
   - **Límites por defecto de la pila del campamento** (decidido por el usuario, 2026-11-29, R24 (a)): `partida/inicio-y-fin` da a la pila del campamento un **límite inicial de leña y otro de madera**, para que el regulador de esta regla no esté apagado el día 1 (sin ellos, 12 genéricos talan los 25 chopos de arranque en unos tres días). Valores propuestos, a calibrar con el soak: leña `limite_lena_campamento_m3` = 4,0 m³ y madera `limite_madera_campamento_m3` = 6,0 m³ (cálculo en F5 y «Propagaciones»). Es un valor inicial: el jugador lo sube o lo baja como cualquier límite.
   - **El límite de stock de la pila** (almacenamiento, regla 5) es, por tanto, el regulador del jugador: no hay un parámetro de «cuánto talar» en recolección. Pilar 2 (límites de stock, §3).
   - Reanuda en cuanto vuelve a haber hueco (consumo de leña, ampliar la pila, subir el límite, otra pila): es estado, sin aviso.
10. **Procesos de explotación** (M; zonas, reglas 7 y 8 y modelo de trabajo, M8 a M12; Provisional hasta `procesos-y-subproductos`).
    - **Sin elemento ancla.** `talar` y `recoger_frutos` son procesos de **explotación**: su sitio es su zona de explotación (zonas, regla 7 propuesta), no un edificio ni una subzona. Están operativos para una zona urbana *u* cuando *u* tiene aforo (o es el campamento con aforo), una zona de explotación de su tipo asignada con capacidad ≥ 1 y su productor no los detiene.
    - **Trabajadores:** **genéricos** de dominio (leñadores, recolectores) = aforo − puestos de proceso ocupados (zonas, FM3), repartidos a las zonas de explotación con FM5; los puestos de proceso (serrería, etc.) los define `procesos-y-subproductos` y no son de recolección; los edificios de proceso solo tienen a sus trabajadores específicos, nunca genéricos (decidido por el usuario, 2026-11-28, Q1). Un edificio de trabajadores en una zona urbana sin dominio no da genéricos (modelo, pregunta 15).
    - **Estados** (zonas, regla 7): *Sin zona asignada* (ninguna zona de explotación de su tipo asignada al edificio) → *Sin aforo* → *Capacidad 0* (`cap(x)` = 0) → *Detenido por el productor* (con su motivo: «sin hueco» o «nada que recoger») u *Operativo*.
    - **Ocio** (decisión del usuario, pregunta 7 del modelo): un genérico sin zona de explotación asignada, o con la explotación agotada (capacidad 0, o todas las zonas llenas), **no tiene nada que hacer**: está en ocio, fuera de casa (`colonos/ocio`, regla 8), pero **no se desasigna** de su puesto ni cambia a otro (Q6, 2026-11-28). El ocio es de `colonos/ocio` (ocio general y laboral); en el MVP el colono en ocio **pasea** hasta que tiene que cubrir una necesidad o cumplir su trabajo (Q5). El juego **avisa** de que un edificio de trabajadores no tiene zona de explotación o de que se ha acabado (`edificio_sin_explotacion` de `interfaz/avisos`, aprobada, emitido por zonas; regla 16): es un aviso de **estado** con dos motivos, informativo, sin pausa y agrupado por día, nunca de predicción (Q4).
    - **Viaje al comedor** (decidido por el usuario, 2026-11-28, Q10): el viaje al edificio de trabajadores (o al campamento) en la franja de servicio de mediodía **no cuenta como horas del puesto**: es tiempo propio del colono dentro de esa franja (12:00–13:30). Las horas de F2 y F4b no incluyen este viaje.
    - **Prioridades:** cada zona de explotación tiene prioridad baja, normal o alta (zonas, M13) y ordena el reparto de genéricos (FM5); entre `talar` y `recoger_frutos` de una misma zona urbana manda la prioridad de sus zonas de explotación. **Valor por defecto: normal.**
    - **Implicación para el primer alimento** (F4, F4b, regla 12): **ya no pasa por un edificio de trabajo.** El campamento emplea a sus genéricos desde el día 1 (zonas, M19), así que basta dibujar y asignar la zona de recolección al campamento antes de la fecha de F4b. El primer edificio de trabajadores solo hace falta para **sustituir** el empleo del campamento a medida que su aforo se descuenta (zonas, FM6). Pregunta 11 de la versión anterior: queda superada por este modelo.
11. **Regeneración y consecuencias** (pilar 3; Lore 12.1.7, 12.1.8).
    - **Tala:** el soto es un recurso renovable por **rebrote** (vegetación, regla 14 y F11): talar cada año rinde menos que esperar y acaba con la cepa (`dano_tala`); un turno de 2 a 5 años rinde 1,9 a 2,7 veces más por año que esperar a la adulta (vegetación, F11). Recolección **no añade ni quita** nada de eso: tala lo que hay, cuando el hueco lo pide. La consecuencia (suelo desnudo, erosión, humedad local) es de la simulación de vegetación, suelo e hidrología.
    - **Fruta:** se repone cada ventana mientras la planta viva fructifique (S ≥ `s_fructifica_min`); no hay agotamiento por cosechar (regla 5). La **sobrecosecha** no existe en el MVP: es una simplificación explícita (pregunta 9).
    - **Residuo vegetal** de la tala: nace como montón (regla 8) con límite 0 en la pila por defecto; se pudre en el suelo (recursos, regla 9) y vuelve al suelo. Más adelante, compost (procesos).
    - **Plantas muertas** (talar una muerta en pie): da lo que le queda (F11) y pasa a tocón; no cuesta vigor.
12. **Comida: el requisito de necesidades** (cuantificado en F4, F5 y `pruebas.md`).
    - **Escala del tiempo observable (Cambio admin 2026-11-30, opción C).** Lo que el colono saca del mundo va × k (k = `factor_calendario` = 6,0875): consumo, carga por viaje y horas efectivas de trabajo (`colonos/trabajo`, F3); la naturaleza (rendimiento del nopal, rebrote) no escala. Las cifras de abajo son **en kg y m³ del mundo ya × k**. Los plazos en días de juego **no cambian** (todo lo humano escala igual); lo que cambia es el cociente con la naturaleza: hace falta k veces más nopales y k veces más chopos de arranque. Las unidades naturales (por día natural) se reducen dividiendo por k.
    - **Necesidad:** 12 colonos × 9,13 kg/día de juego (1,5 kg naturales × k) = 109,6 kg/día (`colonos/necesidades`, F6; antes 18 kg). Comida inicial 3.287 kg (540 × k) = 30 días: el stock se agota al final del **día 30**; el **primer día de hambre es el 31**. El año de 60 días (15 por estación, empezando en primavera) pone el verano en los días 16–30 y el otoño y el invierno después.
    - **Lo que aportan hoy las especificaciones aprobadas: 0 kg.** Ninguna planta de vegetación da comida (el nopal da 0,1 m³ de residuo vegetal); la comida de recursos nace de «cultivos y recolección (sin especificar)». La recolección **no cubre el requisito con lo aprobado.**
    - **Condiciones con las que sí lo cubre** (propuestas, preguntas 1 a 3): (a) vegetación define la cosecha de tunas del nopal (regla 5; `comida_kg_adulta` = 6 kg); (b) generación coloca una **nopalera de arranque** de al menos `nopalera_plantas_min` nopales adultos junto al inicio (Propuestas); (c) **(M)** hay genéricos trabajando la zona de recolección a tiempo: con el campamento, 12 genéricos desde el día 1, basta asignarle la zona antes del día 28 si todos recogen (`ef` = 1; antes del 26 con `ef` = 0,5) y antes del 26 si el reparto con la tala los deja en 6 (F4b); con una caseta de recolección de 4 de aforo, antes del día 24 (`ef` = 1) y del 17 (`ef` = 0,5), como antes; (d) hay una zona de explotación de `recoleccion` asignada con capacidad (contenido > 0 desde el día 16) y una pila con hueco en la zona urbana del trabajador (o el campamento).
    - **Qué cubre:** el puente del día 31 al 76 (la fruta del segundo verano) con 5.040 kg (828 × k); con **974 nopales** de 6 kg (160 × k; recalculado el 2026-11-30 para mantener el colchón de diseño), 5.844 kg al año: margen del 16 % el primer año, y la colonia de 12 aguanta unos **tres años** (consumo 6.574,5 kg/año frente a 5.844 kg/año: el déficit de 730,5 kg/año agota las reservas hacia el año 4). Con los 160 nopales de antes, el stock (960 kg a final de la ventana) duraría 8,8 días y el hambre llegaría hacia el día 39: no se aplican, `[PREGUNTA: aplicada la recomendada — más nopales de arranque, no un k menor]`. Con cualquier crecimiento de población, antes.
    - **Frontera de la plantación** (`agricultura/cultivos`, regla 11 y propuesta 3, 2026-11-30): el nopal **plantado** en una zona `cultivo` no se recolecta desde una zona `recoleccion`: lo cosecha esa zona `cultivo`, con **F1 y F2 de recolección** (fruta y carga); la fruta del nopal plantado para por falta de hueco, como recolección, y los anuales no paran. El nopal silvestre sigue siendo de aquí.
    - **Qué no cubre:** la comida sostenida. Lo deja como **requisito a `agricultura/cultivos`** (Requisitos que deja a otros sistemas). Y si la zona se asigna tarde (o el aforo del campamento ya se ha descontado por casetas en otros dominios), o el nopal rinde menos de lo propuesto, el puente falla (F4, F4b, tabla de sensibilidad en `pruebas.md`). **Balance del arranque (R6 del modelo de trabajo):** el campamento quita del camino crítico el primer edificio de trabajo; el puente es **más fácil** que antes (de 7 días de trabajo con 4 plazas a 3 con 12 genéricos, con `ef` = 1). `aforo_inicial_campamento` es la palanca.
    - **Qué no puede hacer recolección** por sí sola: acelerar la primera cosecha antes de que la fruta madure ni suplir la primavera (día 1–15, sin fruta). La fruta no se guarda en un almacén que la deteriore en el MVP (recursos, regla 11: ningún recurso se deteriora).
13. **Leña para el calor** (cuantificado en F5 y `pruebas.md`).
    - **Necesidad: la leña del año 1, no solo la del invierno** (decidido por el usuario, 2026-11-29, R21 (a)). Con `temp_confort_c` = 10 °C (necesidades, F4) hace frío los días 1 a 9 (primavera) y 42 a 60 (final del otoño e invierno): **28 de 60 días**. Con la mínima regional de clima (F3, centros 9 / 19 / 12 / 3 °C; mínima de 6,2 °C el día 1) y 12 colonos: **2,93 m³ con vivienda y 4,39 m³ al raso en el año 1** (F5), de los cuales 0,56 y 0,84 m³ se queman en la primavera y el resto desde el día 42. Es la mínima media: el microclima del sitio del hogar (clima, F7: un llano desnudo y sin viento puede estar hasta 3,3 °C por debajo) la baja y sube la cifra (tabla de sensibilidad en F5): con −2 °C, 4,73 m³ con vivienda y 7,10 al raso.
    - **Existencias iniciales:** 6,09 m³ de leña en el campamento (`lena_inicial_campamento_m3` 1 × k) y, en las plantas de arranque, `lena_arranque_min_m3` de leña **en pie** (generación, V21; 7 m³ desde R21, **~42,6 m³ con k**, unos 213 chopos de 0,2 m³), que solo es combustible una vez talada. Las cifras de leña de abajo (F5) son las de antes × k.
    - **Cuándo se acaba el metro cúbico inicial:** el día 1 consume 0,11 m³ (con vivienda) o 0,16 (al raso), pero el frío de primavera termina el día 9; con la mínima media, el metro dura **hasta el día 48 con vivienda y el 45 al raso**. Con el microclima de −2 °C se acaba el día 8 (con vivienda) o el 5 (al raso); con −4 °C, el 5 y el 4. **La primera tala entra en el camino crítico de la primera semana** en cuanto el sitio del hogar es más frío que la media.
    - **Lo que hay que talar:** `⌈(leña del año 1 × k − 6,09) / 0,2⌉`: **59 plantas con vivienda y 104 al raso** con la mínima media; **114 y 186** con −2 °C; 181 y 287 con −4 °C (leña de un chopo adulto: 0,2 m³; antes 10, 17, 19, 31, 30 y 47). Una hora natural de trabajo por planta (`horas_retirar_planta` = 1), que con k son 9,9 min de reloj, y el acarreo de 7.050 a 22.280 kg de leña (recursos, 600 kg/m³) en el caso de −2 °C. En días de juego del leñador, el esfuerzo es el de antes.
    - **Conclusión:** la leña del año 1 **está cubierta con la mínima media** (10 y 17 de los 25 chopos de arranque), **no lo está** con 5 m³ en pie si el hogar está 2 °C por debajo de la media y sin vivienda (31 chopos > 25). Por eso se propone a generación `lena_arranque_min_m3` = 7 (35 chopos; F5). Con las 12 plazas de genéricos del campamento en primavera (la fruta no empieza hasta el día 16) caben 96 h/día: ni la tala del día 1 ni el reparto 6/6 de F4b son un problema en la primera quincena; **(M) pero** la tala exige una zona de explotación de `tala` asignada desde el día 1 (al campamento o a una caseta de madera, sin solape con la de frutos), genéricos con aforo y una pila con hueco (la del campamento, con el límite por defecto de la regla 9, R24); ya no exige un edificio de trabajo. La madera de esos mismos chopos (0,4 m³ cada uno) sale de paso: 17 plantas dan 6,8 m³ y 31, 12,4 m³ (el mínimo de V16 es 6 m³; los 25 chopos de arranque suman 10 m³, y con 35, 14 m³). Es la tensión de D35, visible en el paisaje. Del año 2 en adelante la leña sale del rebrote de las cepas (vegetación, F11): su balance sostenido no se calcula aquí [PREGUNTA: aplicada la recomendada, al soak].
14. **Ritmo y determinismo.**
    - Recolección **no avanza por tick ni por día**: el trabajo avanza con las horas que entrega `colonos/trabajo` en la fase de trabajo de cada paso; la fruta madura (F1) se calcula **a partir de la fecha** al leerse, sin guardarse. Los comandos (`talar`, `cosechar`, entradas de recursos) se emiten en el paso *k* y se aplican en la fase 1 del paso *k* + 1 (recursos, regla 14; `partida/tiempo`, regla 12). Un comando que ya no es posible (la planta ya no existe, otra obra la retiró en el mismo paso) se rechaza sin cambios y el trabajo se libera (Casos límite).
    - **Sin azar:** recolección no usa números aleatorios. La elección de planta (regla 6) y el destino (regla 8) son deterministas, con empates por identificador. A cualquier velocidad el resultado es el mismo: el trabajo es por horas de mundo y no por tiempo real (`partida/tiempo`).
    - Las listas (plantas elegibles, áreas, pilas) se ordenan por identificador.
15. **Lo que el jugador no puede hacer:** elegir qué planta se tala o se recoge; mandar cosechar «ya»; crear o mover comida o leña a mano (Desc §3; recursos, regla 13). Actúa con zonas urbanas, zonas de explotación (y a qué edificios de trabajadores se asignan), edificios, pilas, límites y prioridades. **(M)** Asignar colonos concretos a una zona de explotación o fijar cupos es asignación manual **opcional** de zonas y trabajo (sin microgestión obligatoria, pilar 2 revisado): recolección no la define ni la exige, y la colonia funciona sin ella.
16. **Avisos y estados** (principio transversal).
    - Recolección **no tiene avisos propios**. El hambre y el frío tienen su aviso crítico en necesidades (`colono_en_carencia`): ocurre cuando ya pasa, y el estado del mundo lo muestra antes (la pila de comida baja, el campo de nopales sin tunas).
    - **(M) Aviso de estado de ocio** (decisión del usuario, pregunta 7 del modelo): el juego avisa de que un edificio de trabajadores **no tiene zona de explotación** asignada o de que **se ha acabado** (la zona sin capacidad). Es un estado que ya ocurre (genéricos en ocio), no una predicción. Es el aviso `edificio_sin_explotacion` de `interfaz/avisos` (aprobada; lo emite zonas, regla 8; recolección solo publica el estado del proceso) y no es crítico.
    - El panel de la zona urbana y el de la zona de explotación (zonas, regla 12 y 14 propuestas) dicen el estado de cada proceso y qué le falta, incluido el motivo «sin hueco» o «nada que recoger». Ninguno dice lo que podría pasar (por ejemplo, **no** «la comida se acabará en N días» ni «no habrá fruta suficiente»).

### Estados y transiciones
Recolección **no tiene estados propios de zona**: el estado de un proceso lo deriva zonas (regla 10). Lo que sí tiene estado es la **tarea** de un colono sobre una planta (derivada, no se guarda más allá de la reserva y las horas hechas):

| Estado de la tarea | Significado | Pasa a | Cuando |
|---|---|---|---|
| Sin objetivo | El colono del puesto no tiene planta elegida | Yendo | Hay planta elegible, hueco y colono libre (regla 6) |
| Yendo | Anda hacia la planta (reservada) | Trabajando | Llega a la planta |
| | | Sin objetivo | Pierde la reserva (planta no elegible, bajo agua o retirada por una obra) |
| Trabajando | Acumula trabajo efectivo (regla 7) | Entregando | Talar: completa `horas_retirar_planta`. Frutos: la carga se llena o no queda fruta |
| Entregando | Frutos: lleva la carga a la pila (regla 8). Talar: no hay entrega (montón) | Sin objetivo | Deposita (o deja un montón si la pila se llenó) |
| En espera | La planta o la ruta está bajo agua (regla 6) | Yendo o Trabajando | El agua baja del criterio de lámina |
| En ocio (M) | El genérico no tiene zona de explotación asignada, o está agotada o llena; conserva su puesto | Sin objetivo | Hay zona asignada con capacidad y planta elegible (zonas, FM5) |

La **fruta de una planta** en una temporada: *Sin fruta* (fuera de la ventana o S < `s_fructifica_min`) → *Madurando* (desde `dia_inicio_fruto`, F1) → *Madura* (tras `dias_maduracion`) → *Caída* (al cerrar la ventana: se pudre y su masa pasa al suelo, regla 5). Cada kilo cosechado resta de lo disponible (`cosechado_p`).

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Recolección no escribe en vegetación, en las existencias ni en zonas.

| Sistema | Recolección recibe | Recolección da | Dueño de la interfaz |
|---|---|---|---|
| ecologia/vegetacion (aprobada) | Plantas, su especie, estado, tamaño S, vigor σ, posición; lo que da talar (F11); **(propuesta)** los datos de cosecha por especie y la fecha de la ventana | Comandos `talar` y `cosechar` (planta, kilos); **(propuesta)** `cosechado_p` por planta | Vegetación: lo que hay y lo que da; recolección: cuándo y quién |
| produccion/zonas (aprobada; modelo de trabajo propuesto) | Zona urbana del colono y su dominio, aforo, genéricos, zonas de explotación asignadas y su capacidad (FM4), reparto FM5, campamento, estados de proceso | Los tipos de explotación `tala` y `recoleccion` (con su contenido), procesos `talar` y `recoger_frutos` con su estado «detenido por el productor» | Zonas: dónde y con qué se puede; recolección: producir y parar |
| produccion/recursos-y-materiales (aprobada) | Catálogo (`madera`, `lena`, `residuos_vegetales`, `comida`), masas | Entradas «extraído» (tipo 6a) con su sistema emisor | Recursos |
| logistica/almacenamiento (aprobada) | Hueco, prioridad y distancia de las pilas locales; sitio apartado | Peticiones de sitio apartado para las cargas de frutos; el recurso principal por el que para | Almacenamiento: huecos y orden; recolección: destino de lo recogido |
| mundo/terraformacion (aprobada) | `horas_retirar_planta`; aviso de plantas retiradas por una obra | Nada (comparte el parámetro) | Terraformación (el parámetro); recolección lo usa para talar |
| mundo/generacion-del-mapa (aprobada) | Plantas de arranque y dispersas; **(propuesta)** nopalera de arranque | Requisitos de arranque (Propuestas) | Generación |
| colonos/necesidades (aprobada) | La necesidad de comida y de leña (el requisito clave) | La comida y la leña, vía almacenamiento | Necesidades: cuánto y cuándo; recolección: cuánto hay |
| colonos/atributos-y-habilidades (aprobada) | Categorías de habilidad, atributos | Categoría y atributos de cada tipo (Provisional) | Atributos |
| colonos/trabajo (borrador) | Genéricos repartidos a cada zona de explotación, horas y eficiencia por colono | Trabajo disponible por proceso operativo (plantas elegibles, distancias), contenido de cada zona de explotación | Trabajo: asignación y reparto; recolección: el trabajo que hay |
| colonos/transporte, logistica/transporte (sin especificación) | Tiempo de viaje; `carga_max_kg`; acarreo de montones | Montones sueltos nacidos (de la tala) | Transporte |
| construccion/edificios (borrador) | Edificio de trabajadores funcional (aforo, comedor, botón «crear zona») | Nada: recolección ya no tiene elemento ancla de edificio | Edificios |
| interfaz/avisos (aprobada) | — | El estado del proceso que alimenta `edificio_sin_explotacion` (ya existe; lo emite zonas): edificio de trabajadores sin zona de explotación o agotada (regla 16) | Avisos |
| agricultura/cultivos (aprobada, 2026-11-30) | Plantación de nopal (zona `cultivo`, F1 y F2 de recolección) | El requisito de la comida sostenida (Requisitos) | Cultivos |
| interfaz/herramientas-de-trazado (extensión) | Comandos del jugador (zonas de explotación, asignación) | Estado de la zona de explotación y de los procesos | Interfaz |
| partida/tiempo (aprobada) | Fecha, estación, orden de comandos y fases | — | Tiempo |

### Propuestas a otros sistemas
Todas son **propuestas** (los documentos son aprobados o ajenos: las aplica la sesión principal con `/propagate-design-change`, y no se editan desde aquí).

| A | Propuesta | Motivo |
|---|---|---|
| ecologia/vegetacion (aprobada) | Añadir a la lista de especies los datos de **cosecha** (regla 5): `comida_kg_adulta`, `s_fructifica_min`, `estacion_fruto`, `dia_inicio_fruto`, `dias_ventana`, `dias_maduracion`; en el MVP, solo el `nopal` (propuesta: 6 kg, 0,5, verano, día 1, 15, 8). Añadir `cosechado_p` al estado de la planta (se pone a 0 al empezar la ventana) y el comando `cosechar` (kg). Añadir la fruta no cosechada a F10 (aporte de materia orgánica al cerrar la ventana). Quitar el 0 de la «recogida de leña muerta» del MVP solo si se decide (pregunta 12) | Ninguna planta da comida hoy: sin esto, la recolección no aporta ni un kilo y el requisito de necesidades no se cumple |
| mundo/generacion-del-mapa (aprobada) | Una **nopalera de arranque** como conjunto propio, como la ribera (su regla 8): `nopalera_plantas_min` nopales adultos (edad ≥ la que da S ≥ `s_madurez`, es decir 5 a 40 años) dentro de `nopalera_radio_m` del punto de inicio, solo en celdas viables para el nopal, sin contar para `plantas_arranque_max` ni la densidad de arranque; validación V22: `nopalera_plantas_min` × `comida_kg_adulta` ≥ `comida_puente_min_kg` (F4) | El nopal (D23) no está en la vegetación de arranque ni en las xerófilas dispersas de hoy |
| logistica/almacenamiento (aprobada) | Declarar `volumen_apilado_m3_por_unidad` de la `comida` (m³ aparentes por kg; propuesta 0,0025). Hoy `pila_exterior` admite `comida` (decisión N4 de necesidades) y la validación de almacenamiento rechaza un recurso admisible sin ese factor. Confirmar que lo recolectado se coloca según su regla 4 **sin nacer en la pila** (regla 8) | Hueco para 5.040 kg de fruta con k (≈ 12,6 m³ aparentes; antes 828 kg, 2,1 m³) |
| produccion/zonas (aprobada) | Aclarar en la regla 10 que «declara su zona al producir» sirve para **elegir el destino** y que, si el productor tiene un modo de salida propio (carga o montón), la mercancía no nace en el local; el productor puede además exigir hueco (regla 9). **(M)** El modelo de trabajo entero (zonas urbanas y de explotación, aforo, genéricos, campamento) ya está propuesto en `propuesta-modelo-de-trabajo.md`, §4.1 | Resuelve la regla 8 de aquí |
| construccion/edificios | **(M)** Ya cubierto: el edificio mínimo de 4 plazas es el `edificio_de_trabajadores` (aforo 4); recolección no lo necesita como ancla. Pide el botón «crear zona» (de tala o de recolección según el dominio) | Modelo de trabajo |
| interfaz/avisos | **(M)** Ya cubierto: `edificio_sin_explotacion` (aprobada) con sus dos motivos, «sin zona de explotación» y «zona agotada» (no crítico, no predictivo) | Decisión del usuario, pregunta 7 del modelo |
| produccion/zonas | **(M)** Los tipos de explotación `tala` y `recoleccion` con su dominio, su `m2_por_trabajador` y el recuento de contenido (M11); la asignación al campamento como edificio de trabajadores (Q2, 2026-11-28) y la regla 10 («declara la zona urbana del trabajador») | Modelo de trabajo, §4.1 |
| colonos/trabajo | Todo lo de la regla 7 y regla 10 (eficiencia, horas, prioridades por defecto); el reparto de genéricos (FM5) | Contrato provisional |
| docs/10-sistemas/produccion/README.md y mapa-de-sistemas.md (sesión principal) | Quitar «canteras, arcilla» de la descripción de `recoleccion` y crear la fila de `produccion/mineria` (canteras, arcilla, grava; dominio tecnológico propio; depende de zonas, edificios, recursos, terraformación y generación) | Decisión del usuario, 2026-11-27 (pregunta 13) |
| mundo/terraformacion (aprobada) | Aclarar la frontera: terraformación cambia el terreno y gestiona el material de sus propios encargos; la extracción productiva de roca, arcilla y grava es de `produccion/mineria`. Revisar la regla 11 y el reparto de `tierra`/`piedra` por si minería comparte acopios | Evita doble dueño del material del subsuelo |
| produccion/recursos-y-materiales (aprobada) | Su regla 12 y el inventario dicen que `tierra` y `piedra` las saca terraformación: añadir minería como emisora de entradas «extraído» (6a) | Mismo motivo |

### Propagaciones de las decisiones del 2026-11-29 (R21, R24, R27)
Propuestas numéricas; ningún documento aprobado se edita desde aquí. Cálculo y tabla de sensibilidad en F5. **Estado (segunda revisión, 2026-11-29):** ya aplicadas por la principal las de `colonos/necesidades` (calibración del año 1, regla 12) y `mundo/generacion-del-mapa` (`lena_arranque_min_m3` = 7); siguen pendientes las de `partida/inicio-y-fin` (límites de la pila del campamento) e `interfaz/avisos` (tercer motivo).

| A | Propuesta | Motivo |
|---|---|---|
| colonos/necesidades (aprobada) | En la calibración de F4, sustituir «primer invierno, 15 días, Tmin constante en 3 °C» por la leña del **año 1** (todos los días con frío, la mínima de clima F3): con la mínima media, 12 colonos gastan **2,93 m³ con plaza y 4,39 al raso** (no 3,02 y 4,54), con 28 días de frío (1–9 y 42–60); con −2 °C de microclima, 4,73 y 7,10. El primer día gasta 0,11 m³ (plaza) y 0,16 (al raso), y el metro inicial dura hasta el día 48 / 45 (media) o 8 / 5 (−2 °C). Corregir la regla 12 de sus preguntas (`lena_arranque_min_m3`: 7, no 5) | La calibración solo contaba el invierno (R21) |
| mundo/generacion-del-mapa (aprobada) | `lena_arranque_min_m3` de 5 a **7 m³** (35 chopos de 0,2 m³; V21): cubre el año 1 al raso con −2 °C de microclima (31 talas) con un 13 % de margen. Revisar `plantas_arranque_max` (≥ 35 chopos más el resto) y que `madera_arranque_min_m3` (V16, 6 m³) siga siendo un mínimo: 35 chopos dan 14 m³ de madera. Con 5 m³ solo se cubre la mínima media (10 y 17 talas) | R21 |
| partida/inicio-y-fin | Límites por defecto de la pila del campamento (R24): `limite_lena_campamento_m3` = **4,0** y `limite_madera_campamento_m3` = **6,0**; mantener `lena_inicial_campamento_m3` = 1 (subirlo no evita la tala del día 1 con −2 °C: se acaba el 5 u 8) | R24; sin límites, 12 genéricos talan los 25 chopos en unos tres días |
| interfaz/avisos (aprobada) | Un tercer motivo de `edificio_sin_explotacion`: «zona de explotación sin trabajadores» (la zona asignada solo al campamento, cuyo aforo baja por casetas de otro dominio, pasa a *Sin aforo*): es estado, no predicción | R27 |

### Requisitos que deja a otros sistemas
| A | Requisito |
|---|---|
| agricultura/cultivos | **La comida sostenida.** Aportar, desde el año 2, al menos el déficit de la recolección: con la nopalera mínima (160 plantas, 960 kg/año) y 12 colonos, 120 kg/año, creciente con la población; y cubrir **109,6 kg/día de juego** (1,5 kg × k por adulto; antes 18 kg; la nopalera mínima pasa a 974 plantas, 5.844 kg/año, déficit 730 kg/año) de forma continua cuando la fruta silvestre se agote o no baste. La recolección solo es el puente del primer año |
| colonos/trabajo | Asignar solos los colonos libres al aforo (zonas, regla 8) y repartir los genéricos entre zonas de explotación (zonas, FM5, con prioridades y cuellos de botella); dejarlos en **ocio** sin desasignarlos si no hay zona o está agotada; la fórmula de eficiencia `ef`; contar el viaje como horas del puesto (pregunta 15); publicar quién ocupa cada puesto |
| colonos/transporte, logistica/transporte | `carga_max_kg` (kg que lleva un colono); tiempo de viaje entre dos celdas para un colono; llevar los montones de la tala a la pila con hueco (almacenamiento, regla 6) |
| construccion/edificios | Ver Propuestas |
| produccion/procesos-y-subproductos | Prioridades baja, normal, alta; el compost podrá usar el residuo vegetal y la fruta caída |
| produccion/mineria (por especificar, otra sesión) | Todo lo del subsuelo (canteras, arcilla, grava): sistema propio con su dominio tecnológico, zonas y edificios. Recolección no la prevé ni la bloquea; el esquema de tipos de recolección (regla 2) no debe reutilizarse para ello |
| ecologia/fauna (futuro) | Caza y pesca como tipos de recolección con el mismo esquema (regla 2) |
| progresion/ruinas (futuro) | Chatarra y piedra labrada como tipos de recolección |

## Fórmulas

### F1. Fruta madura de una planta
`C_p = comida_kg_adulta[e] × g_f × σ` con `g_f = mín(S, s_madurez) / s_madurez` si S ≥ `s_fructifica_min` y la planta está viva, y `g_f = 0` si no. 
`maduro(d) = C_p × mín(1, k / dias_maduracion)` con `k = d − dia_inicio_fruto + 1` (días de juego) si `1 ≤ k ≤ dias_ventana`, y 0 fuera de la ventana. 
`disponible(d) = máx(0, maduro(d) − cosechado_p)`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `comida_kg_adulta[e]` | float | ≥ 0 | kg/temporada | data/ (vegetación, propuesta) | Fruta de una adulta plena; 0 = sin cosecha |
| S, `s_madurez`, σ | float | 0–1 | — | vegetación | Tamaño, madurez y vigor (F6 y F5 de vegetación) |
| `s_fructifica_min` | float | 0–`s_madurez` | — | data/ (propuesta) | Tamaño mínimo para dar fruta |
| `dia_inicio_fruto`, `dias_ventana`, `dias_maduracion` | int | ≥ 1 | días de juego | data/ (propuesta) | La ventana y lo que tarda en madurar toda la fruta |
| `cosechado_p` | float | 0 – `C_p` | kg | calculado | Lo ya cosechado esta temporada |

**Rango de salida:** 0 a `comida_kg_adulta`. Una adulta que nunca se cosechó, con σ = 1, da exactamente `comida_kg_adulta` al final de la maduración. La aritmética es exacta (recursos, regla 3): kg en enteros o racionales (→ ADR).
**Ejemplo (valores propuestos):** nopal adulto (S ≥ 0,9, σ = 1), 6 kg, `dias_maduracion` 8: el día 1 de la ventana hay 0,75 kg maduros; el día 4, 3 kg; del día 8 al 15, 6 kg. Un nopal joven con S = 0,45 (g_f = 0,5) da 3 kg. Un nopal con S = 0,4 (< `s_fructifica_min` = 0,5) no da nada.

### F2. Horas por kilo de fruta y por planta talada
`h_kg = 1 / (rend_frutos_kg_h × ef) + 2 × D / (v × 3600 × carga_max_kg)` (horas por kg, con D en metros, v en m/s y la carga en kg); `h_planta = horas_retirar_planta / ef` (horas por planta talada).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `rend_frutos_kg_h` | float | 1–12 | kg/h | data/ | Recogida de tunas con espinas por hora de un colono de referencia (P: 4) |
| `ef` | float | > 0 | — | colonos/trabajo | Eficiencia del colono (1 = referencia) |
| D | float | ≥ 0 | m | calculado | Distancia en línea recta de la planta a la pila (regla 6) |
| v | float | > 0 | m/s | colonos/transporte | Velocidad efectiva (en llano de grava, ≈ 1,08 m/s: `logistica/caminos`, 1,2 × 0,9) |
| `carga_max_kg` | float | > 0 | kg | colonos/transporte (provisional: 20) | Lo que lleva un colono |
| `horas_retirar_planta` | float | 0,1–8 | h | data/ (terraformación) | 1 (compartido) |

**Escala (Cambio admin 2026-11-30, opción C):** `h_kg` y `h_planta` son horas de trabajo **naturales**; las horas efectivas de un colono llegan × k (`colonos/trabajo`, F3) y la carga por viaje es `carga_max_kg × k`, de modo que en el reloj del mundo una tala dura `h_planta / k` (1 h natural = 9,9 min) y un colono recoge `k / h_kg` kg por hora de reloj. El cociente del viaje (`2 × D / (v × 3600 × carga)`) no cambia: la carga y las horas escalan igual. Una planta entrega lo mismo que antes (0,2 m³ un chopo): no hay madera sacada de la nada.

**Rango de salida:** `h_kg` ≥ la parte de recoger (0,25 h/kg con los valores propuestos y `ef` = 1). El viaje es una parte pequeña si D es de cientos de metros.
**Ejemplo:** `ef` = 1, D = 200 m, v = 1,08 m/s, carga 20 kg: 1/4 + 2·200/(1,08·3600·20) = 0,25 + 0,0051 = **0,2551 h/kg**; un colono de 8 h recoge unos **31,4 kg/día** (8 / 0,2551 = 31,36). Con `ef` = 0,5: 0,5 + 0,0051 = 0,5051 h/kg; unos 15,8 kg/día.

### F3. Capacidad diaria de recolección de una zona de explotación
`cap_dia(x) = k × Σ_colonos jornada_h / h_kg` (k = `factor_calendario`; Cambio admin 2026-11-30: los valores numéricos de abajo son los de antes, a multiplicar por k = 6,0875, por ejemplo 31,4 → 190,9 kg/día por genérico) sobre los `n(x)` genéricos repartidos a la zona de explotación *x* (kg/día de fruta, limitado además por la fruta madura disponible: `Σ disponible(d)` de las plantas elegibles de *x*). `jornada_h` son las horas de las franjas de trabajo de la jornada del puesto de cada genérico (jornada por edificio: `colonos/trabajo`, regla 35, y `colonos/necesidades`, regla 5b; decisión del usuario O12, 2026-11-28); 8 h en el campamento y en todos los ejemplos de aquí. Con una jornada más corta, `T` de F4b crece en proporción. Con `n` genéricos y todos con `ef` = 1 y D = 200 m: `cap_dia = n × 8 / 0,2551 ≈ n × 31,36`. **(M)** `n(x) ≤ cap(x)` (zonas, FM4: el menor de tamaño y contenido) y `n(x)` lo da el reparto FM5 de zonas, no el número de plazas de un edificio.

**Rango de salida:** ≥ 0. Es una **cota** de lo que pueden recoger los genéricos de la zona: el reparto con `talar` y otras zonas de explotación es de zonas (FM5) y trabajo.
**Ejemplo:** 4 genéricos (un edificio de trabajadores de 16 m²): unos 125,4 kg/día; 9 (36 m²): unos 282,2 kg/día; el campamento con los 12 en frutos: unos 376,3 kg/día; con el reparto 6/6 con una zona de tala de prioridad normal: unos 188,2 kg/día.

### F4. Cobertura del requisito de comida (balance del puente)
**Cifras con k (Cambio admin 2026-11-30, tiempo observable):** `consumo_dia` = 109,575 kg (12 × 1,5 × k), `comida_inicial` = 3.287 kg (540 × k), `H_puente` = 5.040 kg (**828 × k**), `N_min` = **841** nopales, **N de arranque = 974** (160 × k: mismo margen del 16 %: cobertura 5.844 kg, margen 804 kg), `consumo_año` = 6.574,5 kg, stock antes de cada ventana (días 75, 135, 195) 913, 183 y −548 kg: hambre desde el día 191, como antes. Con N = 160 (sin escalar), el stock de 960 kg dura 8,8 días y hay hambre hacia el día 39. El resto de este apartado conserva las cifras anteriores (×1, por día natural); multiplíquense por k para los kg del mundo.

Sea `consumo_dia` = 18 kg (12 × 1,5), `comida_inicial` = 540 kg, `dia_fin_stock = comida_inicial / consumo_dia` = 30 (el primer día de hambre es el 31), `dia_siguiente_fruta` = 76 (el primer día de la ventana del segundo verano: 16 + 60).

`H_puente = consumo_dia × (dia_siguiente_fruta − dia_fin_stock)` = 18 × 46 = **828 kg** (los días 31 a 76 incluido: la fruta del 76 llega durante el día 76; la cuenta es prudente). 
`N_min = ⌈ H_puente / (comida_kg_adulta × g_medio) ⌉`, con `g_medio` = media de `g_f × σ` de las plantas de la nopalera (1 con adultas sanas). 
`cobertura_año = N × comida_kg_adulta × g_medio` frente a `consumo_año` = 18 × 60 = 1.080 kg.
`stock_fin_ventana_k = stock_fin_ventana_{k−1} + cobertura_año − consumo_año`, con `stock_fin_ventana_1 = cobertura_año` (día 30 del año 1).
`deficit_año = consumo_año − cobertura_año`.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `consumo_dia` | float | > 0 | kg/día | necesidades (F6) | 12 colonos × 1,5 kg |
| `comida_inicial` | float | > 0 | kg | necesidades / inicio y fin | 540 (`dias_comida_inicial` = 30) |
| `dia_siguiente_fruta` | int | — | día | calendario | `dia_inicio_fruto` del verano siguiente |
| N | int | ≥ 0 | plantas | generación (propuesta) | Nopales adultos al alcance de la zona de explotación |

**Rango de salida:** `H_puente` > 0; `N_min` ≥ 0. El puente falla si en algún día el stock llega a 0 antes de que haya fruta.
**Ejemplo (valores propuestos):** `N_min` = ⌈828 / 6⌉ = **138**. Con N = 160: `cobertura_año` = 960, margen del primer puente 132 kg (16 %); `stock_fin_ventana`: 960 (año 1), 840, 720, 600… y el stock justo antes de cada ventana (día 75, 135, 195) es 150, 30 y −90: **el stock se agota tras el día 190 y la colonia pasa hambre desde el 191 (año 4)**. Con N = 138: 828 kg, margen 0, stock de 576 kg al final del segundo verano y hambre desde el día 123 (año 3). Detalle y sensibilidad en `pruebas.md`.

### F4b. Plazo de la zona de recolección con el campamento (M)
**Con k los plazos en días no cambian:** `H` natural sube × k (5.040 kg × 0,2551 h/kg = 1.285,6 h) y las horas efectivas entregadas por un colono también (× k), así que `T` sale igual. La tabla de abajo, en días, sigue válida (Cambio admin 2026-11-30).

La recolección ya no espera a un edificio de trabajo. La zona de recolección debe estar **asignada** (al campamento o a una caseta de recolección) con `n` genéricos repartidos a ella **antes del día** `d_max = dia_fin_ventana + 1 − T`, con `dia_fin_ventana` = 30 y `T = ⌈ H / (jornada_h × n) ⌉` días de trabajo, siendo `H = kg × h_kg` las horas efectivas del puente (F2: 211,2 h para 828 kg con `ef` = 1; 418,2 h con `ef` = 0,5). «Asignada antes del día *d*» significa **a más tardar al empezar el día *d*** (la cosecha ocupa los días *d* a 30, ambos incluidos; CI-02). La fruta no limita (toda madura desde el día 23, k = 8), salvo que se empiece antes del 23 con pocos genéricos.

`n(x)` sale de zonas, FM5. El **aforo del campamento** es `aforo_campamento = max(0, aforo_inicial_campamento − Σ aforo de zonas con dominio)` (zonas, FM6; `aforo_inicial_campamento` = 12, P: los 12 colonos iniciales).

**Ejemplo** (828 kg, D = 200 m, `ef` = 1, `n` genéricos repartidos a la zona de recolección):

| `n` | Origen de `n` | `T` (días) | Zona asignada antes del día |
|---|---|---|---|
| 12 | Campamento, todos en frutos (recoleccion en prioridad alta) | ⌈211,2 / 96⌉ = 3 | **28** |
| 6 | Campamento con una zona de tala de prioridad normal: FM5 da 6 y 6 | ⌈211,2 / 48⌉ = 5 | **26** |
| 4 | Caseta de recolección de 16 m² (antes: el edificio como ancla) | ⌈211,2 / 32⌉ = 7 | **24** |
| 2 | Aforo muy reducido por casetas de otros dominios (FM6) | ⌈211,2 / 16⌉ = 14 | **17** |

Con `ef` = 0,5 (418,2 h): 12 → 5 días (**26**); 6 → 9 días (**22**); 4 → 14 días (**17**); 2 → **no cabe** (27 días > 15 de ventana). Los plazos de la caseta de 4 y 9 plazas son los de antes (24 y 28 con `ef` = 1; 17 y 25 con `ef` = 0,5). Detalle y sensibilidad en `pruebas.md`.

### F5. Leña del año 1
Se rehace con todos los días con frío (decidido por el usuario, 2026-11-29, R21). Por día `d` de 1 a 60:

`frio_c(d) = max(0, temp_confort_c − (T̄_min(d) + Δ_micro))` · `lena_dia(d) = n_colonos × calor_desgaste_por_grado_h × 24 × frio_c(d) × factor_calor / calor_pts_por_unidad` · `lena_año1 = Σ lena_dia(d)`

`talas = ⌈ (lena_año1 − lena_inicial) / lena_por_planta ⌉`; `horas_tala = talas × horas_retirar_planta / ef`; `kg_acarreo = (lena_año1 − lena_inicial) × 600`.

`T̄_min(d)` es la mínima media de clima (F3: interpolación lineal y cíclica entre los centros 9 / 19 / 12 / 3 °C, `dias_por_estacion` = 15, el día `d` en la posición `d − 0,5`; sin anomalía: su media es 0); `Δ_micro` es el desvío del microclima del hogar (0 = la media regional); `factor_calor` es 1 con plaza y 1,5 al raso. Con los valores de necesidades, 12 colonos gastan **0,0288 m³ por °C de frío y día** con plaza (0,0432 al raso).

| Variable | Valor | Origen |
|---|---|---|
| `temp_confort_c` | 10 °C | necesidades, F4 |
| `calor_desgaste_por_grado_h` | 0,6 | necesidades, F4 |
| `calor_pts_por_unidad` de la leña | 6.000 | necesidades, F2 |
| `lena_inicial` | 1 m³ | `lena_inicial_campamento_m3` |
| `lena_por_planta` | 0,2 m³ | chopo adulto, F11 de vegetación |

**Con k (Cambio admin 2026-11-30):** la columna `lena_año1` y el acarreo de la tabla son los de antes × 6,0875 (17,8 / 26,7 / 28,8 / 43,2 / 42,2 / 63,3 m³) y las talas, `⌈(lena_año1 × k − 6,09) / 0,2⌉` (59 / 104 / 114 / 186 / 181 / 287). Con k la leña inicial del campamento es 6,09 m³ y la de arranque en pie, ~42,6 m³ (213 chopos). Las cifras que siguen son las originales (×1).

**Resultado, 12 colonos, año de 60 días (los días con frío son 1–9 y 42–60, 28 en total):**

| `Δ_micro` | Vivienda | `lena_año1` (m³) | Primavera (días 1–30) | Se acaba el 1 m³ inicial | Talas | Acarreo (kg) |
|---|---|---|---|---|---|---|
| 0 (mínima media) | con plaza | 2,93 | 0,56 | día 48 | 10 | 1.160 |
| 0 | al raso | 4,39 | 0,84 | día 45 | 17 | 2.040 |
| −2 °C | con plaza | 4,73 | 1,17 | día 8 | 19 | 2.240 |
| −2 °C | al raso | 7,10 | 1,75 | día 5 | 31 | 3.660 |
| −4 °C | con plaza | 6,93 | 1,94 | día 5 | 30 | 3.560 |
| −4 °C | al raso | 10,40 | 2,92 | día 4 | 47 | 5.640 |

Las horas de tala son iguales a las talas con `ef` = 1 (el doble con `ef` = 0,5). El día 1 gasta 0,109 m³ (con plaza) o 0,164 (al raso): el metro inicial no se acaba «hacia el día 6–9» con la mínima media, porque el frío de primavera cesa el día 9 (la hipótesis de la pregunta 21 suponía el gasto del día 1 constante); sí se acaba esa semana con el microclima del llano.

**Caso de diseño (propuesta):** `Δ_micro` = −2 °C al raso: 7,10 m³, 31 talas. Margen sobre las plantas de arranque: con 5 m³ en pie (25 chopos) faltan 6 plantas; con `lena_arranque_min_m3` = 7 (35 chopos) sobran 4 (0,8 m³ sobre los 6,2 m³ de las 31 talas, un 13 %). El caso de −4 °C al raso (47 talas) no se cubre con el arranque: es la presión que pasa al jugador (construir vivienda, otro soto).

**Límites de la pila del campamento (R24), con k (Cambio admin 2026-11-30):** `limite_lena_campamento_m3` = **24,4 m³** (4,0 × k) y `limite_madera_campamento_m3` = **36,5 m³** (6,0 × k); misma proporción con la leña inicial de 6,09 m³: las primeras 15 talas (de 0,2 m³ × k de leña por viaje de carga) llenan el límite como antes. Texto original (×1): `limite_lena_campamento_m3` = 4,0 m³ (con 1 m³ inicial, las primeras 15 talas llenan el límite; es el consumo de unos 15 días del caso de diseño en lo más frío, 0,27 m³/día, y se repone al ritmo del consumo) y `limite_madera_campamento_m3` = 6,0 m³ (la madera de arranque de V16: lo que sale de las primeras talas cabe y la pasarela y el muro de madera se pueden construir). La madera por encima del límite queda en montones (regla 9).

**Ejemplo:** con vivienda y la mínima media, 10 chopos: 2,0 m³ de leña + 4,0 m³ de madera + 1,5 m³ de residuo. Al raso, 17 chopos: 3,4 + 6,8 + 2,55.

## Casos límite

**Zonas de explotación y elegibilidad**
- **Si una zona de explotación no tiene ninguna planta elegible** (todas bajo el umbral, taladas o fuera de ventana): el proceso está *Detenido por el productor* (motivo «nada que recoger») y sus genéricos pasan a ocio; el aviso de estado de «zona agotada» es el de la regla 16 (M).
- **Si una zona de explotación no está asignada a ningún edificio de trabajadores ni al campamento:** no se trabaja (para los edificios sin otra zona de su tipo, el proceso está *Sin zona asignada*); no es error.
- **Si un edificio de trabajadores no tiene zona de explotación asignada:** sus genéricos están en ocio, conservan el puesto y el juego avisa (regla 16, M).
- **Si el jugador dibuja una zona de tala sobre celdas de una de recolección (o al revés):** se rechaza nombrando la otra zona: no hay solape nunca. Para aprovechar chopos y nopales de un mismo prado, las separa en el espacio.
- **Si hay una pila o un edificio sobre celdas de la zona de explotación:** esas celdas no cuentan (ni para su superficie útil ni para el trabajo) mientras estén ocupadas; no se rechaza colocar nada.
- **Si dos zonas urbanas explotan la misma zona de explotación y una se queda sin hueco:** sus genéricos paran y los de la otra siguen; cada uno lleva lo suyo a su zona (regla 9).
- **Si el contenido baja a 0 a media franja** (se agotan las plantas): los trabajadores se quedan sin objetivo; la capacidad se recalcula al empezar la franja siguiente (regla 3).
- **Si una zona de explotación solapa agua profunda:** las plantas bajo ella no son elegibles; cuando el agua baja de `profundidad_visible_min_m` (criterio de terraformación, regla 14) vuelven a serlo. El trabajo en curso espera, no se pierde.
- **Si una obra retira una planta mientras un colono la tala o la cosecha:** la tala o la cosecha se **cancelan** (la reserva cae) y el trabajo hecho se pierde, igual que cualquier trabajo sobre algo que ya no existe; la obra retira primero (el comando de la obra se aplica antes, en el orden de `partida/tiempo`). Lo ya entregado a la carga se queda con el colono.
- **Si dos colonos eligen la misma planta en el mismo paso (talar):** gana el primero en el orden determinista (menor identificador de colono), el segundo elige otra en el paso siguiente. Para frutos, las reservas de kilos se atienden en el mismo orden y la última se acorta a lo disponible.
- **Si la planta es un tocón o está muerta del todo:** no se tala (tocón). Una muerta en pie sí (regla 4).
- **Si la zona de explotación incluye plantas que no son talables ni cosechables:** se ignoran. No hay aviso.
- **Si se tala una planta con S ≤ `s_base`:** no entrega nada y le cuesta vigor (vegetación, F11); el umbral de la regla 4 impide elegirla.

**Frutos**
- **Si fuera de la ventana alguien intenta cosechar:** no hay fruta (F1): no se emite nada.
- **Si el nopal pierde vigor o muere durante la ventana:** su `C_p` baja o es 0 (F1); lo ya cosechado es del colono.
- **Si el colono llena la carga lejos de la pila:** va a la pila con el sitio apartado; si al llegar no cabe (la pila se llenó con otra carga), deja el resto como montón en la celda libre más cercana (recursos, regla 9); nada se pierde.
- **Si la pila pasa a Con agua o En retirada con una carga en camino:** el sitio apartado se mantiene o se cancela según almacenamiento (reglas 11 y 12); la carga se deja donde decida el portador (`colonos/transporte`, provisional): como último recurso, montón. Nunca se tira.
- **Si la ventana termina con fruta sin cosechar:** se cae y se pudre; vuelve al suelo (regla 5). El proceso pasa a «nada que recoger».
- **Si la zona urbana tiene un edificio de trabajadores y una zona de explotación asignada pero no pila:** el proceso para por falta de hueco (regla 9). Es el estado que ve el jugador; no hay aviso. El campamento tiene su pila inicial.
- **Si hay hueco para fruta pero el jugador subió el límite de comida a 0:** sin hueco, el proceso para (límite 0 = filtro: almacenamiento, regla 5).

**Talar**
- **Si el soto de la zona de explotación se agota:** *Detenido por el productor* («nada que recoger»); las cepas rebrotan según vegetación, y el proceso se reanuda solo cuando vuelve a haber plantas elegibles.
- **Si la leña nacida como montón queda pendiente de acarreo:** cuenta como ocupando hueco (regla 9) y no se tala más de lo que se podrá guardar. Si el acarreo se atrasa, el jugador lo ve en el mundo: los montones.
- **Si se tala con la pila de leña sin límite y `lena_inicial` ya es suficiente:** se talará hasta llenar el hueco. Es una decisión del jugador que pone límite a la leña (el regulador de la regla 9). Sin límite y con una pila enorme, el soto se vacía: es física, no un fallo.
- **Si la planta talada es de madera pero la pila solo tiene hueco para leña:** el proceso trabaja (el recurso principal tiene hueco); la madera nace como montón en su celda.

**Edificio, zona y población**
- **Si el edificio de trabajadores se desmantela** (decidido por el usuario, 2026-11-29, R23 (a)): la asignación de sus zonas de explotación **desaparece** (zonas, regla 15) y sus genéricos pierden el puesto (cambio forzado, `colonos/trabajo`); los procesos pasan a *Sin aforo* para esa zona urbana y los colonos que llevan carga la depositan en la pila y quedan libres. La zona de explotación no se borra: queda sin asignar hasta que el jugador la asigne a mano.
- **Si el edificio de trabajadores se anega** (R23 (a)): no es funcional, su aforo es 0 (*Sin aforo*; zonas, FM1) y **la asignación se conserva**; los genéricos pierden el puesto mientras dure (cambio forzado) y todo vuelve solo al bajar el agua.
- **Si hay más genéricos que capacidad de zonas de explotación o más fruta que genéricos:** sin consecuencia: el exceso queda en ocio (regla 10); el límite de la fruta es su maduración (F1).
- **Si el edificio de trabajadores está en obra:** no hay aforo (zonas, F1), **pero el campamento sí emplea desde el día 1** (zonas, M19): la recolección empieza si la zona está asignada al campamento. Ya no es el camino crítico del primer alimento (regla 12, F4b).
- **Si el aforo del campamento baja a 0** (se terminan casetas con aforo ≥ 12 en zonas con dominio, FM6): los procesos de una zona de explotación asignada solo al campamento pasan a *Sin aforo*; el jugador la reasigna a la caseta que corresponda (asignación siempre manual).
- **Si crece la población (nacimientos, ciclo de vida):** el consumo sube, `H_puente` también (F4); recolección no se adapta sola: es la presión que pasa a cultivos.
- **Si la semilla da una nopalera menor que `nopalera_plantas_min`** (no hay celdas viables): lo rechaza la validación al arrancar (V22 propuesta), no la semilla.
- **Si un mod quita un tipo de recolección o una especie con cosecha que un guardado usa:** lo decide el ADR de guardado y mods (→ ADR).

**Economía** (fuentes y sumideros)
- **Recolección es una fuente** de `madera`, `lena`, `residuos_vegetales` y `comida`, siempre desde una planta que vegetación simula. No es sumidero. Cada kilo y cada metro cúbico tiene un origen (la planta o la temporada de fruta) y cuesta trabajo; la fruta se repone cada año, la madera se paga con vigor de la cepa.
- **Estrategias que se miran:**
  - *Talar todo el soto «por si acaso»:* lo limita el hueco (regla 9) y, además, la física (vegetación, suelo y agua del valle cambian); no hay un tope de diseño.
  - *Una pila gigante de leña sin límite:* permite talar hasta llenarla; es una decisión del jugador con coste visible (el soto, las pasarelas sin madera).
  - *Un solo edificio con mucho aforo para recolectar en masa:* la fruta tiene techo (F1: `maduro`) y la zona de explotación, el suyo (capacidad por contenido y por m²), así que más genéricos no recogen más que lo madurado.
  - *Dividir la zona de explotación en trozos pequeños para ganar capacidad:* `floor` por zona pierde fracciones; el contenido (plantas) limita igual. Se vigila en el soak.
  - *Dejar la comida sin cosechar:* la fruta no cosechada se pudre y vuelve al suelo; no gana nada.
  - *Cosechar sin parar para que haya más semillas:* no hay efecto sobre la dispersión (pregunta 9).
- **Métricas de salud para el soak:** por día: kilos recogidos de fruta, leña y madera talada, residuo producido; kilos de comida en pilas y en montones; plantas taladas, plantas elegibles; horas de trabajo de recolección y su parte de viaje; procesos operativos y detenidos (por motivo); fruta caída sin cosechar. Invariantes: la masa de `comida` extraída = la que cuenta en las existencias + tránsito + montones + consumida (recursos, F4); hash de recolección idéntico entre dos ejecuciones con la misma semilla.

## Dependencias

**Recolección depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Fuerte | Las plantas del valle; **(propuesta)** nopalera | Un escenario de prueba con nopales colocados por comando |
| ecologia/vegetacion (aprobada) | Fuerte | Plantas, F11, comando `talar`; **(propuesta)** cosecha y `cosechado_p` | Una planta de prueba con fruta declarada por comando |
| produccion/zonas (aprobada; modelo de trabajo propuesto) | Fuerte | Zona urbana y dominio, aforo, genéricos, zonas de explotación y su capacidad, FM5, campamento, estado de proceso | Un doble de zonas con dos clases de zona |
| produccion/recursos-y-materiales (aprobada) | Fuerte | Catálogo, entradas «extraído» | — |
| logistica/almacenamiento (aprobada) | Fuerte | Hueco, prioridad, sitio apartado | — |
| colonos/trabajo | Fuerte | Horas, eficiencia, genéricos repartidos a cada zona de explotación, ocio | Un doble de prueba que entrega horas y `ef` |
| colonos/transporte, logistica/transporte | Fuerte | Tiempo de viaje, `carga_max_kg`, acarreo de montones | Un doble de prueba con velocidad y carga fijas, y un transportista que lleva montones |
| construccion/edificios | Débil (antes fuerte) | Edificio de trabajadores funcional (aforo, comedor, «crear zona»); ya no hay ancla | Un edificio de prueba |
| interfaz/avisos (aprobada) | Débil | Aviso de estado de ocio (propuesta) | — |
| mundo/terraformacion (aprobada) | Débil | `horas_retirar_planta` | — |
| colonos/atributos-y-habilidades (aprobada) | Débil | Categorías y atributos | — |
| colonos/necesidades (aprobada) | Débil | El requisito (cifras de comida y leña) | — |
| partida/tiempo (aprobada) | Débil | Fecha, comandos, fases | — |

**Dependen de recolección:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| colonos/necesidades | Fuerte | La comida y la leña que llegan a las pilas | Aprobada | Su requisito 15 y mapa; pendiente de listarlo |
| agricultura/cultivos | Fuerte | El déficit de comida que deja (Requisitos) | Aprobada (2026-11-30) | Lo lista; añade la frontera de la plantación de nopal |
| produccion/procesos-y-subproductos | Débil | Madera y leña (trocear), residuo vegetal (compost) | Sin especificación | Tendrá que listarlo |
| energia/vapor-y-carbon | Débil | Leña (mapa fila 38) | Sin especificación | Ídem |
| ecologia/fauna, progresion/ruinas | Débil | Nuevos tipos de recolección | Sin especificación | Ídem |
| produccion/mineria | Frontera (sin dependencia de datos) | Reparto: recolección = superficie y suelto; minería = subsuelo | Sin especificación | Tendrá que fijar la frontera |
| mundo/terraformacion | Débil | Comparte `horas_retirar_planta` (la aprobada ya lo dice) | Aprobada | Sí (regla 13) |
| interfaz/herramientas-de-trazado (extensión) | Fuerte | Herramienta de zonas de explotación (tala, recolección) | Por diseñar | Tendrá que listarlo |
| produccion/zonas, colonos/trabajo | Fuerte | Los tipos de explotación `tala` y `recoleccion` y su contenido | Aprobada / borrador | Propuesta de modelo de trabajo |

## Parámetros (van a data/)
La carpeta o el fichero concreto los fija el ADR del esquema de datos. Todos los valores son **propuestas (P)** y no se escriben en `data/` desde aquí.

**De recolección:**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `rend_frutos_kg_h` (kg/h, colono de referencia) | 4 | 1–12 | La fruta casi no cuesta; el puente es trivial | La recogida es tan lenta que ni 12 colonos cubren el puente | F2, F3; plazas |
| `rendimiento_min_tala_m3` (madera + leña, m³) | 0,05 | 0–0,2 | No se talan plantas pequeñas útiles | Se talan plantas que casi no dan y debilitan cepas | Regla 4; F11 de vegetación |
| `superficie_minima_m2` de las zonas de explotación `tala` y `recoleccion` (m²) | 4 | 1–16 | Zonas pequeñas imposibles | Ruido de zonas diminutas | Regla 3 |
| `m2_por_trabajador[tala]` (m²) (M) | 300 | 150–600 | Pocos leñadores por zona, la tala nunca da abasto | Leñadores amontonados en un soto pequeño | Zonas, FM4 |
| `m2_por_trabajador[recoleccion]` (m²) (M) | 100 | 50–300 | Pocos recolectores | Recolectores amontonados | Zonas, FM4 |
| `recolectores_por_planta` (M) | 1 | 1–3 | Más recolectores que fruta útil | Pocos recolectores por nopal | Zonas, M11 |
| `aforo_inicial_campamento` (M) | 12 | 0–24 | El campamento emplea a todos mucho tiempo | Sin trabajo en los primeros días | Zonas, FM6; F4b |
| `modo_salida` de `talar` y de `recoger_frutos` | `monton` y `carga` | (lista cerrada) | — | — | Regla 8 |
| `especies_talables` | `chopo`, `sauce`, `taray` | (lista) | Se talan xerófilas sin valor | Nada se tala | Regla 4; generación, regla 8 |
| `dominio` de los tipos de explotación `tala` y `recoleccion` (M) | `madera` y `recoleccion` | (lista de dominios) | — | — | Regla 3; zonas, M2 |
| `horas_retirar_planta` (h) | 1 | 0,1–8 | **No es de recolección:** lo define terraformación y se comparte | — | F2; terraformación |

**Propuestos a vegetación** (valores de especie; ver Propuestas):

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `comida_kg_adulta` del `nopal` (kg/temporada) | 6 | 2–20 | La nopalera sobra; no hace falta cultivar | Con N plantas no se llega al puente | F1, F4 |
| `s_fructifica_min` | 0,5 | 0,3–0,9 | Los nopales jóvenes no aportan | Plantas diminutas dan fruta | F1 |
| `estacion_fruto` y `dia_inicio_fruto` | verano, 1 | (estación), 1–15 | La fruta madura muy tarde; el puente se acorta | Madura antes del día 31 con poco margen | F4; calendario |
| `dias_ventana` | 15 (toda la estación) | 5–45 | Ventana larga: más fruta se pudre sin cosechar | Poca ventana: hay que recoger deprisa | F1, F3 |
| `dias_maduracion` | 8 | 1–15 | La fruta tarda: la cosecha se retrasa | Toda la fruta madura de golpe | F1, F3 |

**Propuestos a generación (con k, Cambio admin 2026-11-30):** `nopalera_plantas_min` = **974** (rango 841–3.287; antes 160, 138–540) y `lena_arranque_min_m3` = ~42,6 (antes 7); y, sin escalar, `nopalera_radio_m` = 300 (100–600, a revisar por densidad); **antes:** `nopalera_plantas_min` = 160 (rango 138–540) y `nopalera_radio_m` = 300 (100–600); a transporte, `carga_max_kg` = 20 (5–60) (provisional); a almacenamiento, `volumen_apilado_m3_por_unidad` de `comida` = 0,0025 (0,001–0,005).

**Validación al arrancar** rechaza: un tipo de recolección sin objetivo, sin recurso que dar, con un comando que no existe, con un modo de salida fuera de la lista, o con un trabajo ≤ 0; un tipo con una categoría o un atributo que no existen; una especie talable sin madera, leña y residuo (> 0 alguno); una especie con cosecha con `dias_maduracion` > `dias_ventana` o `dia_inicio_fruto` + `dias_ventana` − 1 > `dias_por_estacion`; `rend_frutos_kg_h` ≤ 0. **Aviso** (no error): una especie con cosecha sin ningún proceso que la pida; el tamaño mínimo del área mayor que cualquier zona probable (no se puede saber).

**Para el modder:** puede añadir tipos de recolección (otra planta, otro recurso, otro comando) con el mismo esquema, y especies con cosecha en los datos de vegetación; y ajustar los valores. Un mod de código no recolecta: envía los mismos comandos que el jugador (crear, ampliar y asignar zonas de explotación).

## Requisitos visuales y sonoros
- **El mundo cuenta la recolección:** los frutos son visibles en la planta mientras madura y desaparecen o se reducen al cosecharse; el nopal sin frutas se ve distinto del cargado (vegetación, render del nopal procedural). Los colonos con cesta llevan algo visible. Los montones de tala y de fruta sin sitio se ven (recursos, montones). Los tocones del soto talado son visibles (vegetación).
- **Sin marcas persistentes:** la zona de explotación se ve solo con la herramienta de zonas de explotación o la capa de zonas (con su patrón propio, distinto al de las zonas urbanas) (zonas, Requisitos visuales); no hay vallas ni carteles ni «aquí se taló». El trabajo en curso (el colono junto a la planta) se ve en el mundo, no en una barra sobre la planta.
- **Greybox:** esfera roja pequeña sobre el nopal en la ventana; cesta como cubo en el colono; sin assets propios.
- **Presupuesto:** cientos de nopales con frutos sin caída de rendimiento: el estado de fruta es por instancia, calculado por día, no por fotograma (→ ADR).
- **Sonido:** el de talar (hacha, caída) y recoger (frutos) son de audio; sin sonido propio de esta especificación. Prioridad baja; sin aviso sonoro.

## Requisitos de interfaz
Lo que recolección pide a la extensión de zonas de `interfaz/herramientas-de-trazado` (la diseña el ux-designer; aquí solo el requisito):
- **Herramienta de zonas de explotación** (zonas, extensión): elegir el tipo (`tala` o `recoleccion`), delimitar, ampliar, reducir y borrar la zona en cualquier parte del mapa (no solo dentro de una zona urbana), **asignarla** a edificios de trabajadores o al campamento, fijar su prioridad, y vista previa: qué plantas elegibles hay dentro (número y por especie, **como dato, nunca como predicción**) y la capacidad (tamaño y contenido). Se rechaza el solape con otra zona de explotación, nombrándola. El botón «crear zona» de un edificio de trabajadores la abre con el tipo del dominio y la asignación ya puestos.
- **Panel de zona urbana y de zona de explotación** (zonas, regla 12 y 14 propuestas): cada proceso con su estado y su motivo («sin hueco», «nada que recoger») y qué le falta; la capacidad con sus dos límites; los genéricos que hay, trabajan y están en ocio. Para recolección, además, un resumen **de lo que hay ahora**: plantas elegibles, fruta madura disponible y kilos recogidos hoy. **Sin** «tiempo estimado hasta» ni «fruta suficiente para N días».
- **Capa de comida (consulta):** dónde hay fruta madura y qué parte de la zona de explotación está agotada, como mapa de lo que hay ahora (no de lo que habrá).
- **Avisos:** recolección no tiene avisos propios, salvo el aviso de estado de ocio que se propone a `interfaz/avisos` (regla 16).
- 📌 Interfaz: el ux-designer debe especificar la extensión de zonas (herramienta de zonas de explotación y asignación) y los paneles antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| produccion/zonas | Reglas 3, 5, 7, 8, 10 y 12; F1 y F2; Requisitos que deja a recolección; CA-16, CA-21 y CA-22; **(M)** modelo de trabajo propuesto: M3, M10 a M14, M19, FM3 a FM6 | Reglas 3, 8, 9, 10; F3, F4b; Propuestas |
| produccion/recursos-y-materiales | Reglas 6a, 9, 10, 13 y 14; masas; `horas_retirar_planta` compartido | Reglas 1, 8, 15 |
| logistica/almacenamiento | Reglas 4, 5, 6, 10 y 11; hueco y sitio apartado | Reglas 8, 9 |
| ecologia/vegetacion | F11, regla 21 (talar), regla 14 (rebrote), regla 5 (fuera del MVP: leña muerta); F6, F5, F10 | Reglas 4, 5, 11; F1; Propuestas |
| mundo/generacion-del-mapa | Regla 8 (arranque, xerófilas, ribera); V16 y V21 | Reglas 4, 12, 13; Propuestas |
| mundo/terraformacion | Regla 13 (`horas_retirar_planta`) y regla 14 (lámina) | Reglas 4, 7; Casos límite |
| colonos/necesidades | Requisito 15 (comida), calibración del calor, F6 | Reglas 12, 13; F4, F5 |
| colonos/atributos-y-habilidades | Regla 8 (categorías), Recolección nueva | Regla 7 |
| partida/tiempo | Regla 12 (comandos, fases), calendario | Regla 14; F4 |
| logistica/caminos | Reglas 6, 8 y 9 (bajo agua, intransitable); velocidad | Reglas 3, 6; F2 |
| mapa de sistemas | Fila 16 | Origen |
| docs/00-vision/descripcion-del-juego.md | §3, §4, §6, §7; D23, D29, D33, D35 | Origen |

## Pendiente de arquitectura (→ ADR)
- **Estado de fruta por planta** (`cosechado_p`, ventana) en el guardado, su cálculo por fecha y su coste con cientos de plantas; la aritmética exacta de los kilos (kg enteros o racionales).
- **Reserva de planta y de kilos** entre colonos, con orden determinista; interfaz con el planificador de trabajo (`colonos/trabajo`) y el algoritmo de rutas.
- **Contabilidad del hueco con lo pendiente de acarreo** (regla 9): cómo se lleva la cuenta de lo talado y aún no llevado, sin dependencias circulares con transporte y almacenamiento.
- **Índice espacial de plantas elegibles** por área y por pila (distancia mínima en línea recta) con millares de plantas: coste por paso.
- **Esquema de `data/`** de tipos de recolección, especies talables y datos de cosecha; validación al arrancar y conversión a estructuras tipadas.
- **Capacidad y contenido de las zonas de explotación** por franja (zonas, M11) y su índice espacial de plantas elegibles; asignación al campamento (decidido: Q2, 2026-11-28).
- **Identificadores estables** de zonas de explotación y tipos; mods que quitan un tipo usado por un guardado.
- **Render de los frutos** por instancia (MultiMesh) con el cambio por día.

## Preguntas abiertas
**Las preguntas 1 a 18 las decidió el usuario el 2026-11-27: las recomendadas, salvo la 13.** Cada una se cierra como «Decidido por el usuario (2026-11-27)»; se conservan las opciones como registro. **El rediseño del modelo de trabajo (2026-11-27) deja superadas la 6 (casillas por tipo: ahora cada tipo es una zona de explotación) y la 11 (el primer edificio de trabajo ya no está en el camino crítico: lo cubre el campamento)**; el resto sigue vigente con «área» leído como «zona de explotación». Las preguntas 19 y 20 las cerró el usuario el 2026-11-28 con las recomendadas (segunda ronda del modelo de trabajo). **La primera `/design-review` (2026-11-28, `revisiones.md`) abrió las preguntas 21 a 27, que el usuario cerró el 2026-11-29 con las recomendadas (R21–R27).** No queda ninguna pregunta abierta.

21. **Leña del año 1, no solo del invierno** (regla 13, F5, CI-06). **Decidido por el usuario (2026-11-29): (a), la recomendada; resultado en F5 (2,93 / 4,39 m³ con la mínima media; 4,73 / 7,10 con −2 °C) y propuestas a necesidades y generación en «Propagaciones».** Texto de la pregunta: con `temp_confort_c` = 10 (necesidades, F4) y la mínima de primavera de clima (6,2 °C el día 1), hay frío **desde el día 1**: unos 0,11 m³/día con plaza y 0,16 al raso para 12 colonos, así que el metro cúbico inicial se acaba hacia el día 6–9 y F5 resta 1 m³ que en invierno ya no existe. La primera tala entra en el camino crítico de la primera semana (y el reparto 6/6 de F4b pasa a ser el caso normal). Opciones: **(a, recomendada)** rehacer F5 como leña del año 1 = Σ de los días con frío (primavera, otoño e invierno), ajustar la regla 13, CI-06 y la tabla 3 de `pruebas.md`, y proponer a necesidades (su calibración solo cuenta el invierno) y a generación (V21, `lena_arranque_min_m3` = 5) que revisen sus cifras con el resultado; (b) mantener F5 solo para el invierno y anotar que la tala del día 1 es obligatoria (la conclusión «cubierta» quedaría sin demostrar); (c) proponer a necesidades que el calor no consuma leña con mínimas por encima de un umbral mayor.
22. **Árboles de difuntos** (regla 4). **Decidido por el usuario (2026-11-29): (a), la recomendada: se excluye por la etiqueta `difunto` (CA-62).** `colonos/ciclo-de-vida` (borrador, reglas 19 y 22) dice que no se talan, y sus especies funerarias incluyen el `chopo` y el `taray`, que son talables; el Bosque de difuntos no solapa zonas de explotación, pero los árboles siguen si el Bosque se reduce o se borra. Opciones: **(a, recomendada)** la elegibilidad de la regla 4 excluye toda planta con la etiqueta de origen `difunto` (viva, muerta en pie o tocón), con un CA nuevo; (b) confiar solo en el no solape (un árbol fuera del Bosque reducido se podría talar: contradice ciclo de vida).
23. **Edificio desmantelado o anegado** (casos límite «Edificio, zona y población», CA-40, CA-58). **Decidido por el usuario (2026-11-29): (a), la recomendada.** Zonas (aprobada, regla 15) dice que al desmantelar el edificio **la asignación desaparece**; la especificación dice «la zona queda sin zona urbana asignada con aforo» y CA-40 dice que los colonos «quedan libres» frente a «pierden el puesto (cambio forzado)». Opciones: **(a, recomendada)** desmantelar: la asignación desaparece (zonas, regla 15) y los genéricos pierden el puesto (cambio forzado, `colonos/trabajo`); anegar: el edificio no es funcional (aforo 0, *Sin aforo*), la asignación se conserva y todo vuelve solo al bajar el agua; (b) anegar se trata como desmantelar (exige propagar a zonas).
24. **Límite por defecto de leña y madera en la pila del campamento** (regla 9, casos límite). **Decidido por el usuario (2026-11-29): (a), la recomendada; valores propuestos en F5 (leña 4,0 m³, madera 6,0 m³).** `pila_exterior` trae madera y leña sin límite, así que el regulador de la regla 9 está apagado por defecto: 12 genéricos talan los 25 chopos de arranque en unos tres días si el jugador no pone límite. Opciones: **(a, recomendada)** `partida/inicio-y-fin` da a la pila del campamento un límite inicial de leña y otro de madera (valores a calibrar con F5 de la pregunta 21); (b) sin límite: se mantiene «es física»; (c) un límite por defecto de madera en `pila_exterior` (cambio a almacenamiento, aprobada).
25. **Hueco «menos lo pendiente»** (regla 9). **Decidido por el usuario (2026-11-29): (a), la recomendada.** Lo que va de camino con sitio apartado ya cuenta en F3 de almacenamiento (doble cuenta), y un montón que nunca llega (madera por encima del límite) contaría para siempre. Opciones: **(a, recomendada)** lo pendiente deja de contar cuando se aparta su sitio, y solo cuenta mientras exista en la zona urbana una pila que lo admita (límite > 0); (b) dejarlo al ADR tal cual.
26. **Agotar la zona a media franja: ¿ocio o sin objetivo?** (regla 3 y regla 6; CA-48). **Decidido por el usuario (2026-11-29): (a), la recomendada.** La regla 6 manda a ocio y la regla 3, CA-48 y zonas (regla 14) dejan al trabajador «sin objetivo» hasta la franja siguiente. Opciones: **(a, recomendada)** sin objetivo hasta el recuento de la franja siguiente y ocio solo si entonces la capacidad es 0 (como zonas); (b) ocio inmediato.
27. **«Crear zona» desde el campamento** (regla 3, CA-61). **Decidido por el usuario (2026-11-29): (a), la recomendada; el tercer motivo de aviso queda como propuesta a avisos (Propagaciones).** El campamento no tiene dominio, así que no hay «tipo fijado». Opciones: **(a, recomendada)** el botón del campamento ofrece elegir `tala` o `recoleccion`; (b) dos botones fijos. Además, si el campamento pierde aforo por casetas de otro dominio (zonas, F6) durante la ventana de fruta, la zona asignada solo a él pasa a *Sin aforo* sin aviso: se recomienda proponer a avisos un tercer motivo de estado, «zona de explotación sin trabajadores» (ya ocurre: no es predicción).

19. **¿Cómo se asigna una zona de explotación al campamento?** **Decidido por el usuario (2026-11-28): (a), la recomendada, con el matiz de Q2: el campamento cuenta como edificio de trabajadores (asignación manual y botón «crear zona»), sin automatismo.** (nueva, derivada del modelo de trabajo). El usuario decidió que una zona de explotación se asigna **siempre a mano a edificios de trabajadores**; el campamento no es un edificio de trabajadores, y la propuesta (M19) dice solo que «se le pueden asignar zonas de explotación de cualquier tipo». Sin esto, la recolección del día 1 (F4b) no tiene dueño. Opciones: **(a, recomendada)** el campamento es un **destino de asignación manual más**, siempre disponible mientras tenga aforo (el comando de asignar lo ofrece junto a los edificios de trabajadores), y **no hay ningún automatismo**: coherente con la decisión del usuario y con «sin microgestión obligatoria» porque son dos clics en el primer minuto; (b) una zona de explotación sin asignar se asigna sola al campamento mientras tenga aforo y deja de estarlo al asignarla a mano a un edificio (un automatismo mínimo, solo para el arranque; el modelo propuesto lo hacía con la opción 12 (a), que el usuario cambió); (c) el campamento explota **todas** las zonas de explotación sin asignar, no solo mientras no haya casetas. **Recomendada: (a).** F4b y CI-01 a CI-04 suponen la zona asignada al campamento antes del día 16.
20. **¿El viaje al comedor de la jornada cuenta como horas del puesto?** **Decidido por el usuario (2026-11-28): (a), la recomendada (Q10): no cuenta.** (nueva). El edificio de trabajadores (o el campamento) es el comedor a mediodía (modelo, M6; necesidades, regla 12 propuesta); una zona de explotación puede estar lejos (regla 3). Opciones: **(a, recomendada)** **no cuenta**: la franja de servicio (mediodía, 12:00–13:30) es tiempo propio del colono y el viaje de ida y vuelta se hace dentro de ella; con D de cientos de metros (unos 5 min por tramo a 1,08 m/s) cabe de sobra, y si una zona está tan lejos que no cabe, se ve en el mundo (R5 del modelo); (b) cuenta como horas del puesto, como el viaje con carga (pregunta 15): resta horas efectivas cada día y complica F2; (c) los trabajadores de una zona de explotación lejana se llevan la comida y no vuelven (fuera del modelo decidido). **Recomendada: (a).** Los cálculos de F2 y F4b no incluyen este viaje.

1. **¿Qué aporta la primera comida del MVP?** **Decidido por el usuario (2026-11-27): (a).** Con lo aprobado, ninguna planta da comida (regla 12). Opciones: **(a, recomendada)** vegetación define la cosecha de tunas del nopal (D23) y generación una nopalera de arranque, y cultivos cubre lo sostenido; (b) subir las reservas iniciales (`dias_comida_inicial`) hasta que los cultivos cubran la primera fuente: contradice la decisión del usuario de que la primera fuente llegue antes del día 31 y deja a la colonia sin necesidad de recolectar; (c) toda la comida a cultivos: no se cumple «antes del día 31» salvo que un cultivo dé en menos de 30 días, y los cultivos son un sistema sin especificación.
2. **¿Cuántos nopales de arranque?** **Con el tiempo observable (2026-11-30): 974 (160 × k), `[PREGUNTA: aplicada la recomendada — más nopales de arranque, no un k menor]`; el 160 que sigue es el valor decidido el 2026-11-27 antes de k.** **Decidido por el usuario (2026-11-27): (a), 160.** Opciones: **(a, recomendada) 160** (cubre el puente con 16 % de margen y a 12 colonos unos tres años); (b) 138, el mínimo del puente: sin margen, hambre desde el día 123 (año 3); (c) 540, tres veces el consumo anual: la colonia no necesita cultivos durante años (rompe el pilar 1: la comida sale de un valle casi erial con una gran nopalera).
3. **¿Qué rendimiento y qué ventana tiene la tuna?** **Decidido por el usuario (2026-11-27): (a).** Valores propuestos: 6 kg por adulta y temporada, ventana de todo el verano (días 16–30), maduración de 8 días, todo provisional hasta el soak. Opciones: **(a, recomendada)** esos valores; (b) ventana de verano tardío a otoño (días 23–37): la fruta madura justo en el límite del día 31 (el puente aguanta con la cosecha hasta el día 37, pero sin margen para retrasos); (c) otros valores (el usuario los fija). Con 3 kg por planta, N sube a 276; con 12 kg, baja a 69 (sensibilidad en `pruebas.md`).
4. **¿Cómo sale lo recogido?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada) modo por tipo:** la fruta va en la carga del colono y se deposita en la pila; la tala deja un montón en su celda; (b) todo nace como montón y lo lleva transporte (uniforme y simple, pero dos o tres docenas de montones pequeños y el doble de viajes); (c) todo nace en la pila local de la zona, como dicen la regla 10 de zonas y la regla 4 de almacenamiento (la madera y la fruta aparecen en la pila sin viaje: contra «lo nuevo nace en su sitio»).
5. **¿Recolectar exige hueco?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** `talar` y `recoger_frutos` paran si ningún local de la zona tiene hueco, incluida una zona sin pila; el límite de la pila regula cuánto se tala; (b) siguen sin hueco y dejan montones (zonas, CA-22): un área sobre el soto lo vacía en pocos días con 12 colonos.
6. **¿Qué tipos activos lleva un área por defecto?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** todos activos (dibujar el área basta); (b) ninguno, el jugador activa cada tipo; (c) un tipo de área por tipo de recolección (más subzonas en la paleta).
7. **¿Qué especies se pueden talar?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** `chopo`, `sauce` y `taray`, las que dan madera y leña (coherente con generación, regla 8); (b) también las xerófilas por su residuo y su poca leña (retama 0,02 m³): el esfuerzo no compensa y se llena el valle de tocones.
8. **¿Se talan plantas que casi no rinden?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** no: umbral `rendimiento_min_tala_m3` (0,05 m³ de madera y leña); (b) sí, todas las elegibles (rinde poco y le cuesta vigor a la cepa: `dano_tala`).
9. **¿Cosechar fruta afecta al nopal?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** no: la fruta se repone cada ventana y la dispersión no cambia; (b) cada kilo cosechado reduce los propágulos de la temporada (cosechar mucho frena la expansión de la nopalera: más realista, más reglas entre vegetación y recolección).
10. **¿Qué pasa con la fruta que nadie coge?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** se cae al cerrar la ventana y su masa pasa al suelo como materia orgánica (propuesta a vegetación); (b) desaparece sin más (contra el pilar 3); (c) nace como montón de `comida` que se pudre (la fruta caída sería comida recogible sin trabajo: puente más fácil, regla contra la sobrecosecha).
11. **¿Recolectar exige un edificio de trabajo?** **Decidido por el usuario (2026-11-27): (a).** Zonas (regla 7) exige al menos una plaza, es decir, un edificio de trabajo terminado: el primer edificio entra en el camino crítico del día 31 (con `ef` = 1: antes del día 24 con 4 plazas; antes del 28 con 9). Opciones: **(a, recomendada)** sí, y `construccion/edificios` define un edificio de trabajo mínimo y barato (4 plazas); (b) una excepción para la recolección sin edificio (plazas de la propia área): contradice zonas (aprobada) y exige `/propagate-design-change`; (c) otras plazas.
12. **¿Entra la recogida de leña muerta sin talar en el MVP?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** no (vegetación no simula leña caída; la leña se obtiene talando); (b) sí: vegetación añade leña caída por planta y recolección un tipo `recoger_lena`.
13. **¿Entran las canteras y la arcilla como tipo de recolección?** **Decidido por el usuario (2026-11-27), NO la recomendada: ni de recolección ni de terraformación; tendrán su propio sistema completo, `produccion/mineria`** (con su dominio tecnológico, zonas, edificios, etc.), especificado en otra sesión. Recolección ya no trata canteras ni arcilla y deja la frontera explícita (recolección = lo que crece en superficie y lo suelto; minería = lo del subsuelo; ver «Lo que queda fuera del MVP»). Opciones originales: (a) no: las extrae terraformación; (b) sí: un tipo `extraer`.
14. **¿Qué categoría y atributos tienen los dos tipos?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** `talar` en Madera (principal Fuerza, secundario Resistencia) y `recoger_frutos` en Recolección (principal Conocimiento natural, secundario Destreza); (b) frutos en Agricultura; (c) otro reparto del usuario.
15. **¿El viaje cuenta como horas del puesto (y como práctica)?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** sí, el colono trabaja mientras anda con la carga (F2 incluye el viaje); (b) no, solo las horas de recoger cuentan para la práctica y el viaje lo paga transporte.
16. **¿Se confirma que la salida de la regla 8 no usa «declarar la zona al producir» para nacer en la pila?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** sí, la zona solo elige destino (ajuste propuesto a zonas y almacenamiento); (b) usar el nacimiento en la pila de zonas, literal (equivale a la opción 4c).
17. **¿Qué planta elige el colono?** **Decidido por el usuario (2026-11-27): (a).** Opciones: **(a, recomendada)** la más cercana a la pila de destino (menos acarreo); (b) la más cercana al colono (menos paseo vacío, más acarreo); (c) la de mayor rendimiento (fruta madura o madera): el colono va lejos por lo más jugoso.
18. **¿Se confirma el `volumen_apilado_m3_por_unidad` de la comida?** **Decidido por el usuario (2026-11-27): (a), 0,0025.** Hoy `pila_exterior` admite `comida` sin ese factor, y la validación de almacenamiento lo rechazaría. Opciones: **(a, recomendada)** 0,0025 m³ aparentes por kg (fruta suelta con huecos y pasillos; 828 kg ocupan unos 2,1 m³); (b) otro valor que fije almacenamiento (0,001–0,005).
