---
titulo: Minería
sistema: produccion/mineria
estado: aprobado
fecha: 2026-11-29
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/produccion/recoleccion/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/construccion/obras/especificacion.md, docs/10-sistemas/construccion/edificios/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/trabajo/especificacion.md, ./pruebas.md]
---

# Minería

## Resumen
**Minería** es el trabajo de sacar del subsuelo el material que se quiere tener: en el MVP, **piedra** (picando roca), y **arcilla, grava y arena** (cavando esos sustratos). Es el equivalente de la recolección para lo que está **debajo** de la superficie. El jugador no manda mineros: dibuja una **zona de explotación de extracción** (cantera, arcilla, grava, arena) sobre el terreno que quiere explotar, la asigna a mano a un **edificio de trabajadores** de una **zona urbana de dominio minería** (que tiene además su pila de material), y los **genéricos** (mineros) de esa zona urbana salen a la zona de explotación, eligen solos qué celda atacar y van sacando el material, **tajo a tajo**, hasta que no queda o la pila se llena. (Modelo de trabajo, decidido por el usuario el 2026-11-27: `produccion/zonas/propuesta-modelo-de-trabajo.md`.) Lo que se saca nace como montón junto al frente y lo lleva transporte a la pila.

Minería es **fuente** de recursos (recursos, regla 6a, «extraído del mundo»): no inventa material, lo baja del relieve. **El terreno cambia**: cada tajo baja la altura de una celda y el agua del mapa sigue ese cambio (hidrología). Una cantera es un hueco permanente en el valle (pilar 1), y su material es finito: la capa de arcilla de un meandro tiene un metro, un afloramiento tiene su volumen, y más hondo la roca cuesta más (terraformación, regla 7).

Esta especificación **nace de la decisión del usuario del 2026-11-27**: «canteras y arcilla no deben ser de terraformación; deben tener todo su sistema completo, parecido a recolección pero en minería: su dominio tecnológico, sus zonas, edificios, etc.». Define los tipos de extracción, el área, qué celdas se pueden atacar, cuánto cuesta, adónde va lo extraído, cómo se relaciona con el agua y el relieve, **la frontera con terraformación** (propuesta: sin cambiar lo aprobado, regla 7 y «Propuestas») y los **requisitos de su dominio tecnológico** (niveles de técnica; regla 14) con el **MVP mínimo** (regla 15).

> **Referencia rápida** — Capa: `Núcleo` (propuesta; el mapa de sistemas aún no tiene la fila) · Prioridad: `MVP` (propuesta, pregunta 1) · Depende de: `mundo/terraformacion (aprobada), mundo/generacion-del-mapa (aprobada), mundo/suelo (aprobada), produccion/zonas (aprobada; el modelo de zonas urbanas y de explotación es propuesta pendiente de propagar), produccion/recursos-y-materiales (aprobada), logistica/almacenamiento (aprobada), agua/hidrologia (aprobada), colonos/trabajo (borrador), construccion/edificios (borrador)` · Contrato con: `colonos/atributos-y-habilidades (aprobada), logistica/transporte y colonos/transporte (sin especificación), progresion/tecnologias y progresion/investigacion (sin especificación), produccion/herramientas (sin especificación)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 3. Nada desaparece; Pilar 2. Condiciones, no órdenes; Pilar 4. Conocimiento recuperado, no regalado; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: propuesta de esta especificación, para revisar con atención. **Provisional**: contrato con un sistema que aún no tiene especificación. `[PREGUNTA]`: sin decidir; todas se repiten en «Preguntas abiertas», con opciones y la recomendada. «(decisión del usuario, fecha)»: ya decidido en otro documento y aquí no se reabre. **`(M)`**: ajuste del rediseño del modelo de trabajo (2026-11-27). **Las 25 preguntas originales las decidió el usuario el 2026-11-27: las recomendadas** (la 5, con el cambio de M5: el ancla ya no es un edificio sino una zona urbana de dominio minería; la 12 queda superada por el modelo). Las preguntas nuevas del rediseño son la 26 y la 27, cerradas por el usuario el 2026-11-28 (segunda ronda: Q11 y Q12). La primera `/design-review` (2026-11-28) abrió la 28, la 29 y la 30, que el usuario cerró el 2026-11-29 con las recomendadas; la segunda (2026-11-29, lean) las comprueba contra terraformación, zonas y almacenamiento. Esta especificación **no edita** `data/` ni documentos aprobados: los valores son propuestas y los cambios a otros sistemas van en «Propuestas».

## Origen en la descripción
- Decisión del usuario, 2026-11-27 (R13 de recolección; README del subsistema): la extracción de piedra, arcilla y demás material del subsuelo es un sistema propio, con su dominio tecnológico, sus zonas y sus edificios.
- §4 Zonas y producción: «El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene.» §3 Día a día: los colonos se asignan solos a los puestos y ejecutan el trabajo; el jugador no mueve recursos a mano.
- §4 Terreno y agua y §4 Terraformación: el agua sigue la gravedad y el terreno que cambia la cambia; «lenta, costosa y permanente». Una cantera es una excavación: el relieve extraído se ve y el agua lo sigue.
- §7 Punto de partida: piedra, madera, fibras, **cerámica**, herramientas manuales y construcción elemental. §4 Progreso tecnológico y D6, D27: hasta la electricidad temprana y la química básica (cal); sin industria química pesada. D20, D21: ruinas con piedra labrada; fundir exige investigar. D34: la tecnología mejora el rendimiento pero cuesta energía, agua, material o trabajo y no cierra el balance del ecosistema. D32: el polvo es una condición local.
- Pilar 1 (el hueco de la cantera cambia el valle: agua, plantas, suelo); pilar 3 («los recursos naturales se regeneran cuando corresponde»; **lo que no se regenera, como la roca, se agota y se ve**); pilar 2 (política por zona y área, no orden por colono); pilar 4 (las técnicas de extracción se investigan: práctica, material, energía); principio transversal («se avisa del estado, no de la predicción»; «las marcas de trabajo son de la obra»; «el juego valida la física, no el estado del agua»).
- Generación (regla 3, afloramiento de inicio; regla 4, afloramientos; regla 6, columna de estratos; V10 y V17): la piedra empieza en el afloramiento de inicio, a ≤ 800 m, con ≥ 800 m³. Terraformación (reglas 4 y 7): la roca excavada es `piedra`, no `tierra`; la grava, la arena y la arcilla son `tierra` con su sustrato (recursos, regla 12). Recoleccion (regla 2, pregunta 13): canteras y arcilla quedan fuera de recolección.
- Mapa de sistemas: no tiene fila para `produccion/mineria` (la crea la sesión principal; Propuestas).

**Lo que queda fuera del MVP** (cada punto con motivo; los no decididos son preguntas):
- **Técnicas por encima de la manual** (fractura térmica, herramientas de metal, mecánica y desagüe, vapor y electricidad): dependen de `progresion/tecnologias`, `progresion/investigacion` y `produccion/herramientas`, que no están especificados. Regla 14 deja el esquema y los requisitos.
- **Minería subterránea** (galerías, pozos con techo): el terreno es un mapa de alturas con una columna de estratos (generación, regla 6); no hay cuevas. La minería es **a cielo abierto**. Pregunta 18.
- **Menas, sal, caliza y carbón:** el catálogo de sustratos no los tiene (cinco sustratos) y D35 deja fuera el carbón mineral. El esquema los admite por datos. Pregunta 19.
- **Explosivos:** D27 excluye la industria química pesada. Pregunta 17.
- **Polvo y salud de los mineros:** D32 lo permite como condición local; salud y clima no lo definen. Pregunta 20.
- **Chatarra y piedra labrada de ruinas:** son de `progresion/ruinas` y recolección.
- **Cerámica, ladrillos, cal y piedra labrada:** transforman el material extraído y son de `produccion/procesos-y-subproductos`. Minería solo lo suministra.

## Visión general
Minería es un **productor** en el sentido de zonas: declara tipos de proceso (`picar_roca`, `cavar_arcilla`, `cavar_grava`, `cavar_arena`) y un **tipo de explotación** `extraccion` (dominio minería) cuyas casillas son esos cuatro sustratos (cantera, arcilla, grava, arena; decidido por el usuario, 2026-11-28, Q11). Cada tipo de extracción es un dato: qué sustrato ataca, qué recurso da, cuánto trabajo cuesta, a qué categoría de habilidad pertenece y qué técnicas admite.

El ciclo, sin decisiones del jugador salvo la zona de explotación y a qué edificio se asigna (M):

1. El jugador delimita una **zona urbana** de dominio minería con un **edificio de trabajadores** y una **pila de material** (zonas urbanas: aquí van los edificios y las pilas), y dibuja una **zona de explotación** de `extraccion` sobre el terreno que quiere explotar (un afloramiento, el lecho, el meandro), que asigna **a mano** a ese edificio (el botón «crear zona» del edificio abre la herramienta de zonas con tipo y edificio fijados y el jugador dibuja la zona). Al empezar, sin edificio, puede asignarla al campamento, que cuenta como edificio de trabajadores (`produccion/recoleccion`, pregunta 19; Q2, 2026-11-28). **Dónde guarda el campamento lo que extrae** (decidido por el usuario, 2026-11-29, M30 (a)): su almacenamiento inicial es la pila de comida y leña (zonas, regla 16), que no admite piedra ni tierra, así que **el jugador puede marcar una `pila_de_material` como local del campamento** (ya recogido en zonas, regla 16, y en almacenamiento, regla 4); hasta que lo haga, la zona asignada al campamento está «sin hueco». Los genéricos de la zona urbana de minería son **mineros**: solo hacen la tarea genérica de su dominio (picar y cavar en zonas de extracción) y no llenan edificios; los edificios de proceso solo tienen a sus trabajadores específicos (decidido por el usuario, 2026-11-28, Q1).
2. Con el proceso **operativo** y genéricos repartidos a la zona de explotación (zonas, FM5), el colono elige la **celda elegible** más conveniente de la zona (regla 6), la reserva y va hasta ella.
3. **Trabaja un tajo:** baja la celda `profundidad_tajo_m`. El relieve cambia, lo que se extrae (piedra o tierra de un sustrato) **nace como montón en la celda** y las plantas de esa celda se retiran (regla 5).
4. Transporte lleva los montones a la pila de material de la zona urbana del minero. Si no tiene hueco, el proceso **para** para esa zona urbana (nada se amontona sin fin). Un minero sin zona de explotación, o con la explotación agotada, está en **ocio** pero conserva su puesto, y el juego avisa del estado (regla 18).
5. Si una celda ya no puede bajar (se agotó el sustrato, la pared no se sostendría, hay agua encima), deja de ser elegible. Lo que lo impide es física, no una regla del juego.

**Frontera con sus vecinos.**

| | Qué decide el jugador | Qué manda | Qué sale | Dueño del relieve |
|---|---|---|---|---|
| **Terraformación** | La **forma** que quiere (altura objetivo de cada punto) | La forma | El material es un **subproducto** o un **insumo** (acopio, comprometido con sus rellenos) | Terraformación |
| **Minería** | **Dónde** y **qué** extraer (zona de explotación y casillas) | El material | El material es el **producto**; el hueco es la **consecuencia** | Terraformación (minería le envía el comando; propuesta, regla 7) |
| **Recolección** | Dónde recoger (zona de explotación) | Lo que crece en la superficie y lo suelto | Madera, leña, comida | Nadie (no toca el relieve) |

Quien quiere **allanar, elevar o hacer terrazas** usa terraformación y obtiene piedra y tierra de paso. Quien quiere **piedra o arcilla** usa minería y obtiene un hueco de paso. Los dos mueven el mismo terreno con las mismas reglas físicas (terraformación) y cobran el mismo trabajo por metro cúbico (regla 8).

Minería no decide qué hace el relieve ni cómo corre el agua (terraformación e hidrología), no decide quién trabaja ni cuánto rinde un colono (`colonos/trabajo` y `colonos/atributos-y-habilidades`) y no lleva las mercancías sueltas (`logistica/transporte`).

## Fantasía del jugador
La del que abre la ladera. Dibuja una zona de extracción sobre el afloramiento junto al valle, la asigna a su edificio de trabajadores de minería y ve a los colonos subir con picos, el gris de la roca perder altura capa a capa y un montón de bloques crecer junto a la pila, y otro, de arcilla roja, junto al meandro seco. Años después el afloramiento ya no está: queda una cantera de paredes de roca donde la lluvia de primavera deja una charca. Si extrajo casi toda la capa de arcilla de un meandro abandonado que encharcaba la lluvia, ve cómo el agua se escapa por el limo de debajo, no en un aviso, sino en el mapa.

Lo que nunca debe sentir: que tiene que asignar colonos a una celda (pilar 2); que el juego le prohíbe cavar junto al río o donde le conviene (el río es orografía: avisar sí, prohibir no); que el juego le avisa de que «la cantera se inundará» (principio transversal) o de que «la piedra se agotará en N días»; que un montón de piedra aparece en la pila sin que nadie lo lleve (pilar 3).

## Diseño detallado

### Reglas

1. **Qué es minería** (P).
   - Sacar del subsuelo material que **ya está** en él, con trabajo de colonos y sin consumir otro recurso (en el MVP). Lo que se extrae es el **estrato superior** de una celda: lo que dice la columna de estratos (generación, regla 6; terraformación, regla 6).
   - Es **fuente** en el sentido de recursos (regla 6a): minería emite la entrada con su tipo y su sistema. El **cambio de relieve** es de terraformación: minería le envía el comando (regla 7).
   - Es **a cielo abierto**: lo que se extrae sale por arriba y el hueco queda a la vista. No hay galerías (pregunta 18).
2. **Tipos de extracción** (`data/`).
   - Cada tipo declara: un ID de texto estable; un nombre visible; su **sustrato objetivo** (el `sustrato` que ataca: uno del catálogo de generación; por el `tipo` del sustrato, `roca` o `tierra`, sale `piedra` o `tierra`: regla 5); el **recurso** que da (el que fija terraformación, regla 7, y recursos, regla 12); su **categoría de habilidad** y sus **atributos** principal y secundario (`colonos/atributos-y-habilidades`, regla 8); su **trabajo** (regla 8); las **técnicas** que admite (regla 14); y su `superficie_minima_m2` de área (regla 3).
   - **MVP: cuatro tipos.**

     | ID | Sustrato objetivo | Da | Categoría (P) | Atributos (P) |
     |---|---|---|---|---|
     | `picar_roca` | cualquier sustrato con `tipo` = `roca` (MVP: `roca`) | `piedra` | Minería (pregunta 15) | Fuerza; Resistencia |
     | `cavar_arcilla` | `arcilla` | `tierra` (sustrato `arcilla`) | Minería | Fuerza; Resistencia |
     | `cavar_grava` | `grava` | `tierra` (sustrato `grava`) | Minería | Fuerza; Resistencia |
     | `cavar_arena` | `arena` | `tierra` (sustrato `arena`) | Minería | Fuerza; Resistencia |

   - **Limo:** no es un tipo del MVP. El limo es la capa fértil de la llanura y las terrazas; trasladarlo es terraformación, que conserva su suelo (terraformación, regla 6). Pregunta 6.
   - Un mod puede añadir tipos (otro sustrato, una mena) con el mismo esquema. Un tipo sin sustrato objetivo, con un sustrato que no existe, con un recurso que no existe o con trabajo ≤ 0 se rechaza al arrancar (Parámetros).
3. **Zona de explotación de extracción** (M; sustituye al `area_extraccion`, que ya no es una subzona; zonas, reglas 14 y 15 propuestas).
   - Es una zona de explotación de tipo `extraccion` (dominio minería): **otra capa** del mapa, no una subzona de una zona urbana (zonas, M3). Una celda puede estar a la vez en una zona urbana y en una de explotación; la zona de explotación **no lleva edificios, subzonas ni pilas**, y sus celdas bajo un edificio o una pila no cuentan mientras estén ocupadas (modelo, pregunta 11). Cuenta desde que se delimita; no hay obra de preparación ni material: delimitar es una condición, no una construcción.
   - **Sin restricción física propia** (principio transversal): puede incluir celdas con agua, con pendiente, con plantas, el cauce o la charca, y puede estar **lejos** de la zona urbana (lo que cuesta la distancia es el viaje, no una regla). Lo que no se pueda hacer lo decide la física (regla 4). La herramienta muestra **datos** de las celdas (regla 18), no prohíbe.
   - **Casillas por sustrato** (decidido por el usuario, 2026-11-28, Q11: un tipo `extraccion` con casillas por material): la zona lleva **una casilla por tipo de extracción** (roca/cantera, arcilla, grava, arena): cuáles están activos en ella. Es una condición por zona (pilar 2). **Por defecto, todos activos.** Se cambia en cualquier momento.
   - **Asignación a mano** (decisión del usuario, pregunta 12 del modelo): la zona de explotación se asigna a uno o varios **edificios de trabajadores de zonas urbanas de dominio minería**, o al campamento, que cuenta como edificio de trabajadores (recolección, pregunta 19; Q2). El botón «crear zona» del edificio de trabajadores abre la herramienta de zonas de explotación con tipo y edificio fijados y el jugador dibuja la zona (Q9). Una zona sin asignar no se trabaja. Un colono solo extrae en las zonas de explotación asignadas a su zona urbana; sin una activa para su tipo, el proceso no está operativo (zonas, regla 7 propuesta).
   - **Sin solape nunca** (decisión del usuario, pregunta 10 del modelo): una celda está como mucho en una zona de explotación. Un área de extracción y una de tala o de recolección no comparten celda: se rechaza nombrando la otra.
   - **Capacidad** (zonas, FM4): el menor de `floor(superficie útil / m2_por_trabajador[extraccion])` y de su **contenido**: el número de **celdas elegibles** de los tipos activos, contando las reservadas por sus propios trabajadores (es la «demanda» de la regla 11 anterior; zonas, M11). El contenido se cuenta al empezar cada franja de trabajo y al cambiar la zona.
   - `superficie_minima_m2`: 4 (P); solo al delimitar. `m2_por_trabajador[extraccion]` = 25 (P, de zonas, FM4).
4. **Qué celdas son elegibles** (P). Una celda de una zona de explotación asignada a la zona urbana del minero es **elegible** para un tipo activo si se cumple todo:
   - **Sustrato.** Su **estrato superior** (el de más arriba de su columna) es del sustrato objetivo del tipo. No se extrae «lo que haya debajo»: si encima hay otro sustrato (la sobrecarga), la celda no es elegible para ese tipo hasta que otro trabajo la retire (terraformación; pregunta 8). Cuando se acaba el estrato objetivo y aflora otro (el fondo, regla 13), la celda deja de ser elegible.
   - **Nada encima.** Sin edificio, camino construido, muro, acopio ni obra en curso sobre la celda. La física dice que no se puede cavar bajo un edificio; el camino no se parte (pregunta 13; terraformación solo lo parte si el encargo no respeta caminos, su regla 11).
   - **Sin agua.** La celda no está *Bajo agua*: el criterio de terraformación, regla 14 (lámina por encima de `profundidad_visible_min_m`, con su histéresis). Si el agua baja, vuelve a serlo; el trabajo en curso espera y no se pierde.
   - **Física del terreno.** El tajo lo acepta terraformación (regla 7): respeta el talud de la tierra (`angulo_talud_max_grados`: la tierra sin muro no queda con más desnivel que aguanta su material), no le quita el apoyo a un muro ni a una pared de roca que otro encargo necesita (terraformación, regla 9) y no deja un escalón que no pueda sostenerse. **La roca se sostiene en vertical**: picar roca no tiene límite de desnivel con sus vecinas. **Quién lo decide** (decidido por el usuario, 2026-11-29, M28 (a)): la elegibilidad física es una **consulta de solo lectura a terraformación** («¿aceptaría `extraer_celda` aquí y cuánto?»), que terraformación ya ofrece (su regla 8, «Consulta de aceptación de una extracción»); terraformación es el único dueño de qué se sostiene (talud por estrato de la vecina, cualquier dirección, apoyo de paredes de roca: sus reglas 8 y 9). Además `extraer_celda` **nunca amplía la huella** con taludes en las vecinas (un tramo de corte sí lo hace). F2 queda como **ilustración** del orden de magnitud, no como regla: una celda que la consulta rechaza no es elegible, así que no se vuelve a elegir y el frente no se atasca.
   - **Alcanzable.** La ruta del colono no está cortada (`logistica/caminos`, regla 8).
   - **No reservada** por otro colono (regla 6).
5. **Qué sale de un tajo** (P).
   - **El material.** El volumen del tajo (F2) del estrato superior de la celda. Si el sustrato tiene `tipo` = `roca`, sale `piedra`; si es `tierra`, sale `tierra` con ese `sustrato` (terraformación, regla 7; recursos, regla 12).
   - **El suelo viaja con la tierra:** si el estrato lleva suelo (la capa de tierra, generación, regla 6), la tierra sale **con suelo y sus `mo_pct` y `ph`** (terraformación, regla 6; recursos, regla 4); el fondo sale sin suelo. Minería no cambia el sustrato ni el suelo de nada (pregunta 10).
   - **Las plantas de la celda.** Antes del primer tajo en una celda con plantas, estas se retiran como en terraformación: cuestan `horas_retirar_planta` cada una y dan lo que da retirar (vegetación, F11). Madera, leña y residuo nacen como montón (recursos, regla 9). Es parte del trabajo de la celda (F1).
   - **Nada se tira:** no hay escombro que desaparezca. En el MVP toda la roca picada sale como piedra (1 m³ extraído = 1 m³ de piedra, como en terraformación; el ripio, pregunta 9, es opción posterior).
   - **Cada tajo es una entrada «extraído»** a recursos (regla 6a): tipo, sustrato, suelo, volumen y celda de origen.
6. **Elección de celda y reserva** (P; determinista, sin azar).
   - El genérico que trabaja un proceso elige, entre las celdas elegibles de la **zona de explotación** a la que zonas (FM5) lo ha repartido, la de **mayor cota**; si empatan, la más cercana en línea recta a su **pila de destino** (regla 9); si empatan, la de menor identificador. Cavar de arriba abajo da un frente en **bancos** (escalones), que es lo que permite la física del talud y la que evita pozos hondos y estrechos que se hundan (pregunta 7).
   - **Reserva:** una celda la trabaja **un solo colono a la vez**. La reserva se libera al terminar el tajo, al cancelarse el trabajo o si la celda deja de ser elegible por cualquier causa **salvo el agua**: si la celda pasa a *Bajo agua*, la tarea queda *En espera* y conserva la reserva y las horas hechas hasta que el agua baja (regla 4).
   - Con menos celdas elegibles que colonos, los sobrantes esperan (la zona está *Detenido por el productor*, «nada que extraer», solo cuando ninguna es elegible); con más, trabajan todos.
7. **El relieve cambia: frontera con terraformación** (P; **propuesta a terraformación**, regla clave de la frontera).
   - Terraformación es la **única dueña de la altura y de los estratos**. Minería no escribe en ellos: emite un comando `extraer_celda(celda, profundidad, tipo)`, que terraformación valida con **las mismas reglas físicas** que un tramo de corte (taludes, paredes de roca, muros, caminos, acopios, agua; reglas 8, 9, 11 y 14), aplica (baja la altura, quita el volumen de arriba, descuenta del afloramiento: su regla 7) y **devuelve** el volumen sacado por sustrato y con su suelo. Así la regla de qué se sostiene no está duplicada.
   - **Material que sale a minería, no a acopio:** lo extraído por este comando no va al acopio ni se compromete con los rellenos de ningún encargo (terraformación, reglas 4 y 5); lo recibe minería y nace como montón (regla 9). Terraformación sigue sin cambios para sus propios encargos.
   - **Balance de volumen** (F5): la altura baja en cada celda y el volumen extraído por sustrato es **exacto**: nada se crea ni se pierde (terraformación, regla 4).
   - **Quién mantiene el volumen de un afloramiento** (decisión del usuario G4, 2026-11-25: «se decide en recolección»; recolección no lo trata y deja minería): lo mantiene **terraformación** al aplicar cada rebaja (su regla 7, ya aprobada); minería solo lo **lee**. Es la propuesta que cierra G4 (pregunta 2).
   - **Qué no hace minería:** no rellena, no eleva, no hace taludes de cierre ni muros; si el jugador quiere dar forma a la cantera (rampas, terrazas), usa terraformación. Minería no tiene «cierres» (terraformación, regla 12): no deja escalones abiertos porque no baja una celda si no puede.
   - Un comando que ya no es posible al aplicarse (otra obra lo cambió en el mismo paso) se rechaza sin cambios y el trabajo del tajo se libera (Casos límite).
8. **Trabajo, rendimiento y habilidad** (Provisional: `colonos/trabajo`).
   - Cuánto trabajo cuesta un metro cúbico lo da **el mismo cálculo que terraformación** (F3 de terraformación: `horas_excavar_m3`; `factor_trabajo_roca` y `factor_trabajo_roca_macizo`; `incremento_trabajo_roca_por_m`; `horas_retirar_planta`). Es un solo dueño de esos valores (pregunta 24). Minería añade **solo** un factor por técnica `factor_tecnica` (regla 14; 1 en el MVP).
   - Cada paso, `colonos/trabajo` entrega a cada colono del puesto las horas de mundo y su eficiencia `ef` (1 = colono de referencia). El trabajo efectivo es `horas × ef` (F1). Al acumular el trabajo del tajo se emite `extraer_celda`.
   - **El viaje** hasta el frente lo calcula `colonos/transporte` y cuenta como horas del puesto (como recolección, pregunta 15 de esa especificación). Llevar lo extraído a la pila **no** lo hace el minero: es de transporte (regla 9).
   - **Práctica:** las horas suman a la categoría y atributos del tipo (regla 2; atributos, regla 8). Minería no calcula habilidad.
   - **Herramientas:** en el MVP no se exige herramienta (terraformación, regla 7). Cuando exista `produccion/herramientas`, un tipo o una técnica podrá exigir una (requisito de regla 14); la eficiencia la modifica `f_herramienta` (trabajo, F3).
9. **Destino de lo extraído** (P; sigue la regla 8 de recolección y el contrato de almacenamiento).
   - **Todo sale como `monton`**: lo extraído **nace como montón en la celda libre más cercana fuera de las celdas elegibles de la zona** (el borde del frente), como si la celda fuera la huella de una obra (recursos, regla 9); decidido por el usuario, 2026-11-29, M29 (a): así el montón ni queda bajo agua dentro del hueco (y no para la zona urbana por hueco ocupado, regla 10) ni estorba al tajo siguiente de la celda. Si no hay celda libre cerca, el criterio es el de la regla 9 de recursos (la más cercana libre). Un tajo de 0,25 m³ de roca son 650 kg: no es una carga de colono. El acarreo del montón a la pila es de `logistica/transporte` (los montones valen un nivel por debajo de baja: almacenamiento, regla 6).
   - **Siempre visibles:** cualquier cantidad suelta forma montón visible, sin umbrales (decisión del usuario, 2026-11-26).
   - **Dónde se guarda (M):** los almacenamientos locales de la **zona urbana del minero** (la de dominio minería, o el campamento), nunca de la zona de explotación, que no tiene pilas (zonas, M14). Hoy `pila_exterior` **no admite** tierra ni piedra (almacenamiento, regla 3; decisión del usuario, 2026-11-27) y los acopios son de terraformación y solo de materiales de obra (almacenamiento, regla 2). Minería necesita un almacenamiento para su zona urbana. **Propuesta a almacenamiento:** un nuevo tipo `pila_de_material`: subzona exterior, admite `piedra` y `tierra` (por sustrato), con límites por recurso y por sustrato (pilar 2: el jugador regula cuánto se extrae), con la misma geometría, hueco y prioridad que la pila exterior (pregunta 4).
   - **Qué pila:** entre los locales de la zona urbana del minero con hueco para el recurso, la de mayor prioridad; si empatan, la más cercana en línea recta a la celda del frente; si empatan, la de menor identificador (orden de almacenamiento, sin cambios).
   - **Lo que no cabe** nunca se tira: queda como montón donde nació. Una zona urbana sin pila no puede extraer (regla 10).
   - **No se declara la zona para nacer en la pila** (la misma aclaración que recolección propone a zonas y almacenamiento, su regla 8 y pregunta 16): la zona solo sirve para elegir el destino.
10. **Parada por falta de hueco** (P; almacenamiento, regla 5; zonas, regla 7).
    - Cada proceso está **demandado por el stock**: se pone *Detenido por el productor* («sin hueco») **para cada zona urbana** (los mineros de una zona sin hueco paran y los de otra con hueco siguen: zonas, M14) cuando **ningún almacenamiento local de la zona urbana del minero tiene hueco** para el recurso del tipo (para tierra, para ese `sustrato`). **Hueco** es el de almacenamiento (F3 de almacenamiento: contando lo reservado, comprometido y el sitio apartado), **menos lo ya extraído por esa zona urbana y aún no llevado**: los montones nacidos de su trabajo cuentan como ocupando el hueco hasta que llegan, para no vaciar el afloramiento antes de que el transportista lleve el primer bloque (como recolección, regla 9). Cómo se lleva la cuenta es del ADR.
    - **Una zona urbana sin pila** no tiene hueco: el proceso para para sus mineros. Sin esta regla, una zona de extracción sobre el afloramiento lo vaciaría y dejaría una montaña de montones. Pregunta 11.
    - El **límite de la pila** es el regulador del jugador: no hay un parámetro de «cuánto extraer». Reanuda en cuanto vuelve a haber hueco (consumo, otra pila, subir el límite): es estado, sin aviso.
11. **Procesos de explotación y puestos de minería** (M; zonas, reglas 7 y 8 y modelo de trabajo, M5 a M12; **M5, decidida por el usuario: edificio de trabajadores en una zona urbana de dominio minería**).
    - **Quién trabaja:** el **edificio de trabajadores** (el `edificio_de_trabajadores` del MVP: edificios, regla 2; sin edificio nuevo) de una **zona urbana de dominio minería** da el **aforo**; los **genéricos** de esa zona (**mineros**) = aforo − puestos de proceso ocupados (zonas, FM3) trabajan en las zonas de explotación de `extraccion` asignadas a su zona urbana (o, sin edificio, los del campamento si se le asigna la zona: recolección, pregunta 19). Un edificio de trabajadores en una zona sin dominio no da genéricos (modelo, pregunta 15). Los edificios de proceso de piedra o arcilla (cerámica, piedra labrada: `procesos-y-subproductos`) traen sus puestos de proceso, que se descuentan del aforo.
    - **Sin elemento ancla.** Los cuatro procesos son de **explotación**: su sitio es su zona de explotación. Operativo para una zona urbana *u* cuando *u* tiene aforo (o es el campamento con aforo), una zona de `extraccion` asignada con el tipo activo y capacidad ≥ 1 y el productor no lo detiene.
    - **Estados** (zonas, regla 7 propuesta, orden fijo): *Sin zona asignada* (el nombre de zonas, regla 7), *Sin aforo*, *Capacidad 0*, *Detenido por el productor* (motivos: «sin hueco», «nada que extraer», «bajo agua») u *Operativo*.
    - **Ocio** (decisión del usuario, pregunta 7 del modelo): un minero sin zona de explotación asignada, o con la explotación agotada, está en ocio, **no se desasigna** de su puesto ni cambia a otro (Q6, 2026-11-28). El ocio lo gestiona `colonos/ocio` (general y laboral); en el MVP los colonos en ocio **pasean** hasta que tienen que cubrir una necesidad o cumplir su trabajo (Q5). El viaje al comedor de la jornada (edificio de trabajadores o campamento) **no cuenta como horas del puesto** (Q10). El juego **avisa** de que el edificio no tiene zona de explotación o de que se ha acabado (aviso de estado; regla 18).
    - **Prioridades:** cada zona de explotación tiene prioridad baja, normal o alta (zonas, M13; **por defecto, normal**); el reparto de genéricos entre zonas lo hace zonas (FM5) y, dentro de una zona, entre `picar_roca` y `cavar_*`, `colonos/trabajo` por niveles estrictos y por rondas (trabajo, reglas 4 y 5; decisión del usuario, 2026-11-27).
    - **Sitio y demanda que declara cada proceso a trabajo** (trabajo, reglas 4 y 15; decisión del usuario, 2026-11-27, su pregunta 11): el **sitio** de un genérico de minería es **su zona de explotación** (sus celdas elegibles); un colono suma horas de minería solo estando en una celda de la zona o yendo a ella. La **demanda** es el **número de celdas elegibles no reservadas** de los tipos activos (una celda, un colono a la vez: regla 6), que es también el **contenido** de la zona (regla 3): trabajo no coloca más colonos de los que tienen dónde picar. Sin celdas elegibles la demanda es 0 y el proceso está *Detenido por el productor*.
    - **Aprendices** (trabajo, regla 13): los últimos puestos de cada proceso son de aprendiz, según `fraccion_plazas_aprendiz` de trabajo; minería no define nada propio (la práctica va a la categoría Minería).
    - **Edificio Anegado** (edificios, regla 10; decisión del usuario, 2026-11-27): un edificio de trabajadores Anegado no da aforo ni capacidades; el aforo de la zona urbana baja a 0 y los mineros quedan sin puesto (antes: *Falta el elemento ancla*; ahora: *Sin aforo*) mientras dure, sin deshacerse el trabajo hecho. Es el estado de ahora, sin aviso propio. Una cantera cuyo hueco anega un edificio vecino es consecuencia física (edificios, caso 8d).
12. **Agua y huecos de extracción** (principio transversal; hidrología).
    - **Cada tajo cambia el relieve** y el agua lo sigue (hidrología, regla 15): una celda bajada es más baja que sus vecinas y retiene o encauza agua. Minería no simula agua: lo hace hidrología con el terreno que le deja terraformación.
    - **Bajo agua no se extrae:** una celda con lámina visible no es elegible (regla 4). Una cantera que se llena de lluvia o por la crecida **se para** hasta que el agua baja; el estado es *Detenido por el productor* («bajo agua») cuando **ninguna** celda elegible queda por esa causa. Es el estado de ahora, no una predicción.
    - **El juego valida la física, no el estado del agua:** se puede cavar en el lecho, junto al cauce o en la charca; el cauce y la charca son orografía (decisión del usuario, 2026-11-25), no entidades protegidas. Cavar casi toda la capa de arcilla que sella una depresión seca (un meandro abandonado) deja pasar el agua por el limo de debajo (hidrología: infiltración por sustrato); es consecuencia, no aviso. La charca inicial, en cambio, está casi siempre bajo agua (su fondo queda por debajo del cauce y el acuífero descarga en ella: hidrología, regla 10), así que en el MVP sus celdas rara vez son elegibles: es física, no prohibición.
    - **Sin bombeo en el MVP:** vaciar una cantera inundada con una bomba es una técnica (regla 14, nivel 3) y exige las obras hidráulicas (`agua/obras-hidraulicas`, sin especificación; los pozos están aplazados allí, hidrología regla 12). Mientras, el agua baja por infiltración y evaporación, o el jugador abre una zanja con terraformación (que desagua la cantera: orografía, no objeto) si hay terreno más bajo adonde llevar el agua; un pozo por debajo de todo su entorno (por ejemplo, bajo la base de un afloramiento en un alto) solo se vacía por infiltración y evaporación.
13. **Escasez, regeneración y consecuencias** (pilar 3; pilar 1).
    - **La roca y la tierra no se regeneran** en la escala de una partida: se extrae lo que hay y se ve. Los afloramientos son finitos (generación: `volumen_afloramiento_*`) y el generador no los repone (generación, casos límite). Cuando un afloramiento se agota, **desaparece** como afloramiento (terraformación, regla 7), pero la roca de debajo sigue: cuesta `factor_trabajo_roca_macizo` y crece con la profundidad (terraformación, F3): **la escasez la pone el trabajo**.
    - **La capa fina:** la capa de tierra mide `espesor_capa_m` (1 m en el MVP). La arcilla del meandro o de la charca se acaba en un metro: debajo aflora el **fondo** (limo, según la forma del valle: generación, regla 6), que ya no es el sustrato objetivo (regla 4). La grava del cauce y del lecho es capa y fondo de grava: sin tope hacia abajo; lo que limita la profundidad es el talud (cuanto más ancha la zona, más hondo se puede bajar) y la lámina de agua cuando la hay. El agua que aflora al excavar por debajo del acuífero está fuera del MVP (terraformación, regla 17): un pozo en el lecho seco sigue seco a cualquier profundidad. La roca no tiene fondo.
    - **Consecuencias en el valle, todas por simulación de otros sistemas:** el suelo que cubría la celda sale con la tierra (regla 5) y queda un terreno más pobre (suelo; terraformación, regla 6); las plantas de la celda se retiran; el hueco retiene agua o corta el cauce (regla 12); la pared de roca queda a la vista (terraformación, regla 7). Minería no calcula ninguna: las dejan terraformación, suelo, vegetación e hidrología.
    - **Sin sobrecosecha ni agotamiento artificial:** lo único que limita extraer es la física, el trabajo y el hueco de la pila.
14. **Dominio tecnológico: técnicas de extracción por niveles** (P; **requisito a `progresion/tecnologias` y `progresion/investigacion`**, que no están especificados; pilar 4).
    - Una **técnica de extracción** es un dato (`data/`): ID de texto estable; **nivel**; la **tecnología** que la desbloquea (ID de `progresion/tecnologias`); los **tipos** a los que se aplica; el **`factor_tecnica`** del trabajo por metro cúbico por tipo (< 1 si mejora); los **consumos** por metro cúbico (recurso y cantidad: leña, agua, madera, herramienta gastada); las **capacidades** que exige (un edificio, una energía, una herramienta de `produccion/herramientas`); y las celdas en las que puede usarse (por ejemplo, solo bajo agua con bomba). Una técnica sin tecnología, con un consumo de un recurso que no existe o con `factor_tecnica` ≤ 0 se rechaza al arrancar.
    - **Qué técnica se usa** la elige el sistema: **la mejor desbloqueada cuyos consumos y requisitos están cubiertos** en ese momento; si no, la del nivel siguiente hacia abajo. El jugador no elige técnica por colono (pilar 2); puede, como condición por área, **apagar una técnica** para que no consuma (por ejemplo, la leña de la fractura térmica): una casilla por técnica consumidora, por defecto encendida (pregunta 16).
    - **Niveles propuestos** (cada uno con el motivo de pilar 4: material, energía, práctica o investigador; D34: cuesta algo; no sustituye al ecosistema):

      | Nivel | ID (P) | Qué es | Qué desbloquea | Coste (D34) | Origen |
      |---|---|---|---|---|---|
      | 0 | `extraccion_manual` | Pico, cuña y pala de madera y piedra | Los 4 tipos del MVP, con los parámetros de terraformación | Solo trabajo | Inicio (§7 punto de partida); **MVP** |
      | 1 | `fractura_termica` | Calentar la roca con fuego y enfriarla con agua; cuñas de madera hinchadas | `picar_roca` más barato (`factor_tecnica` ~0,7) | **Leña y agua** por m³; humo local (D32) | Práctica en Minería (habilidad mínima) más un investigador; sin libro |
      | 2 | `herramientas_de_metal` | Picos y cuñas de hierro | Todos los tipos más baratos (~0,6); roca macizo menos prohibitiva | **Herramienta gastada** (se desgasta; `produccion/herramientas`); metal fundido (D21) | Metalurgia investigada; libro de ruinas posible |
      | 3 | `mecanica_y_desague` | Plano inclinado y torno de animal o agua; **bomba** de desagüe | Extraer **bajo agua** con bomba; profundidad sin inundar; más rendimiento | **Energía** (animal, hidráulica, viento) y agua devuelta al cauce | Mecánica e hidráulica (D7) |
      | 4 | `vapor_y_electricidad` | Bomba y cabrestante de vapor o eléctricos; sierra de piedra | Canteras hondas; **piedra labrada** (proceso) | Carbón vegetal o electricidad | Techo (D6, D27) |

    - **Esto no es un árbol lineal por edades** (anti-pilar): los niveles son el orden en que normalmente se alcanzan, pero cada tecnología se desbloquea con su propia práctica, material e investigador (pilar 4); un mod puede añadir técnicas y el jugador puede estar en el nivel 3 de mecánica sin el 2 de metal si su tecnología no lo exige. Los IDs y las dependencias entre tecnologías son de `progresion/tecnologias`.
    - **Explosivos:** no hay (D27; pregunta 17).
    - **La técnica mejora el rendimiento, no sustituye al valle:** el desagüe de un pozo no crea agua ni devuelve el suelo; la roca extraída no se repone (D34).
15. **MVP mínimo** (P; pregunta 1).
    - **Incluye:** los cuatro tipos (`picar_roca`, `cavar_arcilla`, `cavar_grava`, `cavar_arena`); la técnica 0 (`extraccion_manual`) con el esquema de técnicas listo (una sola entrada en `data/`); **(M)** el tipo de explotación `extraccion` y la zona urbana de dominio minería con su `edificio_de_trabajadores` (aforo) y su `pila_de_material`; el comando `extraer_celda` en terraformación; el tipo de almacenamiento `pila_de_material`; la categoría Minería; la parada por falta de hueco; los estados y la interfaz del área; los montones.
    - **No incluye:** técnicas 1 a 4 (solo su esquema y los requisitos de la regla 14), edificios propios de minería, minerales, minería subterránea, explosivos, ripio, polvo.
    - **Por qué es suficiente:** da la piedra (cimientos de edificios, muros de pasarela y de terraza), la arcilla (el material del barro y de la cerámica, que consumen procesos más adelante) y la grava y la arena (firmes, mezclas), sin los que construcción y terraformación se quedan sin consumidor externo del material. Sin minería, la piedra solo sale como subproducto de un encargo de terraformación (el afloramiento de inicio, a ≤ 800 m, sirve el primer cimiento en F3).
16. **Ritmo y determinismo.**
    - Minería **no avanza por tick ni por día**: el trabajo avanza con las horas que entrega `colonos/trabajo` en la fase de trabajo de cada paso. Los comandos (`extraer_celda`, entradas de recursos) se emiten en el paso *k* y se aplican en la fase 1 del paso *k* + 1 (recursos, regla 14; `partida/tiempo`, regla 12). Un comando que ya no es posible se rechaza y el trabajo se libera (Casos límite).
    - **Sin azar:** ni números aleatorios ni orden dependiente de la velocidad. La elección de celda (regla 6) y el destino (regla 9) son deterministas, con empates por identificador. **A cualquier velocidad el resultado es el mismo** (el trabajo es por horas de mundo).
    - Las listas (celdas elegibles, áreas, pilas) se ordenan por identificador. Cuando varios colonos eligen la misma celda en el mismo paso, gana el de menor identificador y los demás eligen otra en el paso siguiente.
17. **Lo que el jugador no puede hacer:** elegir qué celda se pica; mandar picar «ya»; mover o crear piedra, arcilla o tierra a mano (Desc §3; recursos, regla 13); elegir la técnica de cada colono. Actúa con zonas urbanas, zonas de explotación (y qué tipos activos y a qué edificios se asignan), edificios, pilas, límites y prioridades. **(M)** Asignar colonos a una celda o fijar cupos es asignación manual **opcional** de zonas y trabajo (sin microgestión obligatoria): minería no la define ni la exige.
18. **Avisos y estados** (principio transversal).
    - Minería **no tiene avisos propios** salvo el aviso de **estado de ocio** que se propone a `interfaz/avisos` (M; decisión del usuario, pregunta 7 del modelo): «edificio de trabajadores sin zona de explotación» o «zona de explotación agotada»; no es crítico ni predictivo. El estado del mundo lo cuenta: la pila de piedra sube, la roca baja, la cantera se llena de agua. Los paneles de la zona urbana y de la zona de explotación (zonas, reglas 12 y 14 propuestas) dicen el estado de cada proceso y su motivo («sin hueco», «nada que extraer», «bajo agua»). **Nunca** una predicción («la cantera se inundará», «quedan N días de piedra»).
    - **La herramienta de la zona de explotación** (Requisitos de interfaz) muestra **datos de ahora** por celda: el sustrato de arriba, cuánto queda de él hasta el siguiente sustrato (m³), si hay agua o plantas, si es cauce. No prohíbe y no predice.

### Estados y transiciones
Minería **no tiene estados propios de zona**: el estado de un proceso lo deriva zonas (regla 11). Lo que sí tiene estado es la **tarea** de un colono sobre una celda (derivada; se guarda la reserva y las horas hechas):

| Estado de la tarea | Significado | Pasa a | Cuando |
|---|---|---|---|
| Sin objetivo | El colono del puesto no tiene celda elegida | Yendo | Hay celda elegible, hueco y colono libre (regla 6) |
| Yendo | Anda hacia la celda (reservada) | Trabajando | Llega a la celda |
| | | Sin objetivo | Pierde la reserva (la celda deja de ser elegible) |
| Trabajando | Acumula trabajo efectivo (regla 8): plantas, después tajo | Sin objetivo | Se completa el tajo (comando enviado) |
| En espera | La celda o la ruta está bajo agua (regla 12), o a la espera de apoyo | Yendo o Trabajando | El agua baja del criterio de lámina |

**Una celda** (para minería) está *Elegible* (para cada tipo activo) o *No elegible* con su causa (sustrato distinto, obstáculo encima, agua, física, inalcanzable, reservada); es derivado, no se guarda (la memoria de la histéresis de «bajo agua» la guarda terraformación con su criterio, regla 14; minería solo lo lee). Un **frente** (conjunto de celdas elegibles del área) está *Con material* o *Agotado* (ninguna elegible por sustrato); **Agotado** no es un aviso: es el motivo «nada que extraer».

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Minería no escribe en terraformación, en las existencias ni en zonas.

| Sistema | Minería recibe | Minería da | Dueño de la interfaz |
|---|---|---|---|
| mundo/terraformacion (aprobada) | Altura y columna de estratos de cada celda; afloramientos (celdas, base, volumen); validación física de un tajo; `horas_excavar_m3` y factores de roca; `horas_retirar_planta`; lámina visible (regla 14) | Comando `extraer_celda` (propuesta) | Terraformación: relieve y qué se sostiene; minería: cuándo y quién |
| mundo/generacion-del-mapa (aprobada) | Sustratos, afloramientos, afloramiento de inicio, columna de estratos | Requisito futuro: menas (pregunta 19) | Generación |
| mundo/suelo (aprobada) | `mo_pct`, `ph`, qué tierra lleva suelo | — | Suelo |
| produccion/zonas (aprobada; modelo de trabajo propuesto) | Zona urbana del colono y su dominio, aforo, genéricos, zonas de explotación asignadas y su capacidad (FM4), reparto FM5, campamento | Tipo de explotación `extraccion` (con su contenido: celdas elegibles), procesos con su estado «detenido por el productor» | Zonas: dónde y con qué; minería: producir y parar |
| produccion/recursos-y-materiales (aprobada) | Catálogo (`piedra`, `tierra` por sustrato), masas | Entradas «extraído» (6a) con el sistema `mineria` | Recursos |
| logistica/almacenamiento (aprobada) | Hueco, prioridad, distancia | Recurso de cada tipo para el hueco; **(propuesta)** `pila_de_material` | Almacenamiento: huecos y orden |
| agua/hidrologia (aprobada) | Lámina de agua (vía terraformación) | Terreno cambiado (vía terraformación) | Hidrología: agua; minería: nada |
| colonos/atributos-y-habilidades (aprobada) | Categorías, atributos | Categoría y atributos de cada tipo; **(propuesta)** categoría Minería | Atributos |
| colonos/trabajo (borrador; preguntas decididas 2026-11-27) | Horas, eficiencia, genéricos repartidos a cada zona de explotación, reparto entre procesos, ocio | Trabajo disponible por proceso operativo; **sitio** (zona de explotación) y **demanda** (celdas elegibles libres), regla 11 | Trabajo: asignación y reparto |
| colonos/transporte, logistica/transporte (sin especificación) | Tiempo de viaje; acarreo de montones | Montones sueltos nacidos | Transporte |
| construccion/edificios (borrador) | Edificio de trabajadores funcional (aforo, comedor, botón «crear zona») | Nada: ya no hay ancla de edificio (la zona urbana de dominio minería es el empleador) | Edificios |
| interfaz/avisos (aprobada) | — | **(propuesta)** Aviso de estado de ocio (regla 18) | Avisos |
| progresion/tecnologias, investigacion (sin especificación) | Técnicas desbloqueadas | Requisitos de la regla 14 | Tecnologías |
| produccion/herramientas (sin especificación) | Herramienta requerida y su desgaste | Qué técnica pide qué herramienta | Herramientas |
| produccion/procesos-y-subproductos (sin especificación) | Prioridades | Piedra y arcilla para cerámica, ladrillo, cal, piedra labrada | Procesos |
| interfaz/herramientas-de-trazado (extensión) | Comandos del jugador (zonas de explotación, casillas, asignación) | Estado de la zona de explotación, datos por celda | Interfaz |
| partida/tiempo (aprobada) | Fecha, orden de comandos y fases | — | Tiempo |

### Propuestas a otros sistemas
Todas son **propuestas** (los documentos son aprobados o ajenos: las aplica la sesión principal con `/propagate-design-change`, y no se editan desde aquí).

| A | Propuesta | Motivo |
|---|---|---|
| mundo/terraformacion (aprobada) | Añadir el comando `extraer_celda(celda, profundidad, tipo)`: se valida con las reglas físicas de un tramo de corte (8, 9, 11, 14), baja la altura de la celda, descuenta del afloramiento (regla 7) y **entrega el volumen por sustrato y con su suelo a minería en lugar de al acopio**. Sin otros cambios: sus encargos siguen igual. Declarar que `horas_excavar_m3`, `factor_trabajo_roca`, `factor_trabajo_roca_macizo`, `incremento_trabajo_roca_por_m` y `horas_retirar_planta` son **compartidos** con minería. Anotar en la regla 7 que el requisito de herramienta de cantero lo recoge `produccion/mineria`. Cerrar G4 de generación: el volumen de un afloramiento lo mantiene terraformación | Frontera con minería (regla 7); decisión del usuario, 2026-11-27 |
| mundo/terraformacion (aprobada) | **(M28, 2026-11-29; ya aplicada: terraformación, regla 8)** Una **consulta de solo lectura** «¿aceptaría `extraer_celda` aquí y cuánto?» junto al comando; `extraer_celda` nunca amplía la huella con taludes en las vecinas | Un solo dueño de qué se sostiene; evita el frente atascado |
| produccion/zonas (aprobada) | **(M30, 2026-11-29; ya aplicada: zonas, regla 16, y almacenamiento, regla 4)** El jugador puede marcar una pila (`pila_de_material`) como local del campamento | El campamento extrae y no tiene dónde guardar piedra ni tierra |
| logistica/almacenamiento (aprobada) | Añadir el tipo `pila_de_material` (exterior; admite `piedra` y `tierra` por sustrato; límites por recurso y sustrato); declarar `volumen_apilado_m3_por_unidad` de `piedra` (propuesta 1,5) y de `tierra` (propuesta 1,2); confirmar que lo extraído nace como montón (no en la pila) y lo lleva transporte a la pila con hueco | Hoy `pila_exterior` rechaza tierra y piedra y los acopios son de terraformación |
| produccion/zonas (aprobada) | Aclarar en la regla 10 que «declara su zona al producir» sirve para **elegir el destino** y que el productor puede exigir hueco (mismas propuestas que recolección). **(M)** El modelo de trabajo entero ya está propuesto en `propuesta-modelo-de-trabajo.md`, §4.1; falta además el dominio `mineria` y el tipo de explotación `extraccion` con su `m2_por_trabajador` y su recuento de contenido, y la regla de asignación al campamento (recolección, pregunta 19) | Regla 9 de aquí |
| interfaz/avisos (aprobada) | **(M)** Un aviso de estado, no crítico y no predictivo: «edificio de trabajadores sin zona de explotación» y «zona de explotación agotada» (decisión del usuario, pregunta 7 del modelo) | Regla 18 |
| colonos/atributos-y-habilidades (aprobada) | Añadir la categoría **Minería** (su regla 8 ya la anticipa) con atributos Fuerza y Resistencia | Regla 2 |
| mundo/generacion-del-mapa (aprobada) | Nada en el MVP. Futuro: menas y otros sustratos o depósitos (pregunta 19); un aviso de validación si el mapa no deja **arcilla, grava y arena** al alcance del inicio (hoy solo se valida el afloramiento: V10, V17) | Pregunta 21 |
| construccion/edificios (borrador) | Ninguna en el MVP (`edificio_de_trabajadores` en una zona urbana de dominio minería da el aforo; el botón «crear zona» crea una zona de extracción). Futuro: un edificio de minería con herramientas o con bomba (pregunta 5) | — |
| docs/10-sistemas/mapa-de-sistemas.md | Una fila nueva `produccion/mineria` (Núcleo, MVP si se aprueba la pregunta 1, depende de terraformación, generación, suelo, zonas, recursos, almacenamiento, hidrología, trabajo y edificios) | La crea la sesión principal |
| produccion/recoleccion (borrador) | Su pregunta 13 queda resuelta: «canteras y arcilla no son tipo de recolección: son de `produccion/mineria`» | Decisión del usuario, 2026-11-27 |

### Requisitos que deja a otros sistemas
| A | Requisito |
|---|---|
| progresion/tecnologias, progresion/investigacion | Las tecnologías de la regla 14 (`fractura_termica`, `herramientas_de_metal`, `mecanica_y_desague`, `vapor_y_electricidad`) con sus IDs, sus dependencias, su práctica mínima en Minería y su investigador; exponer qué técnicas están desbloqueadas |
| produccion/herramientas | Picos, cuñas y palancas: calidad, desgaste y reparación; `f_herramienta` para la eficiencia; qué técnica exige qué herramienta |
| logistica/transporte, colonos/transporte | Llevar los montones de roca y de tierra a la pila de material (almacenamiento, regla 6); `carga_max_kg` de un colono; la velocidad con carga de lo pesado (la piedra pesa 2600 kg/m³: un colono lleva ~0,008 m³ por viaje) |
| agua/obras-hidraulicas | Bombas y desagüe de pozos para la técnica de nivel 3; pozos (hoy aplazados) |
| produccion/procesos-y-subproductos | La arcilla para cerámica y adobe, la piedra para piedra labrada, el ripio (pregunta 9), la cal; el polvo, si entra |
| colonos/salud, mundo/clima | Polvo local de cantera (D32), si se decide (pregunta 20) |
| colonos/trabajo | Eficiencia, horas, viaje como horas del puesto, prioridades por defecto, reparto de genéricos entre zonas de explotación (zonas, FM5) y entre procesos de minería, ocio sin desasignar |
| interfaz | La herramienta de zonas de explotación, la capa de minería (Requisitos de interfaz) |

## Fórmulas

### F1. Trabajo de un tajo
`trabajo_tajo = [ n_plantas × horas_retirar_planta (solo el primer tajo de la celda) ] + V_tajo × horas_excavar_m3 × f_sust × f_prof × factor_tecnica / ef`

con `f_sust` = 1 si el sustrato tiene `tipo` = `tierra`; para roca, `f_sust = f_roca` (`factor_trabajo_roca` por encima de `ref` en una celda de afloramiento; `factor_trabajo_roca_macizo` en las demás) y `f_prof = 1 + incremento_trabajo_roca_por_m × p` (`p` = max(0, `ref` − `z_centro`); 1 en tierra). Es la **F3 de terraformación** aplicada a un corte de una celda y de `V_tajo`, con `factor_tecnica` de la regla 14. Si el tajo cruza `ref` (la base de un afloramiento), se parte en la parte de encima y la de debajo, cada una con su factor, como hace terraformación en su F3.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `V_tajo` | float | > 0 | m³ | F2 | Volumen del tajo |
| `horas_excavar_m3`, `factor_trabajo_roca`, `factor_trabajo_roca_macizo`, `incremento_trabajo_roca_por_m`, `horas_retirar_planta` | float | los de terraformación | h/m³, —, —, 1/m, h | data/ (terraformación) | Compartidos (regla 8) |
| `ref`, `z_centro`, `p` | float | — | m | terraformación | Referencia de profundidad de la celda y cota del centro del tajo (terraformación, F3) |
| `factor_tecnica` | float | > 0 | — | data/ (técnica de la regla 14) | 1 en el MVP |
| `ef` | float | > 0 | — | colonos/trabajo | Eficiencia del colono (1 = referencia) |

**Rango de salida:** ≥ 0 horas. No incluye el viaje (regla 8) ni el acarreo (transporte).
**Ejemplo (valores propuestos de terraformación, `profundidad_tajo_m` 0,25, celda de 1 m², `ef` = 1):** tajo de arcilla sin plantas: 0,25 × 2 = **0,5 h**. Tajo de roca de afloramiento por encima de su base (p = 0): 0,25 × 2 × 6 = **3 h**. Tajo de la roca que queda bajo la base, con p = 0,125: 0,25 × 2 × 12 × 1,0125 = **6,075 h**. El primer tajo en una celda con un arbusto: 1 + lo que toque.

### F2. Volumen y límite de un tajo
`V_tajo = A_celda × min(profundidad_tajo_m, esp_estrato_restante, d_tierra_max)`

con `esp_estrato_restante` = lo que queda del estrato superior en la celda antes de llegar al siguiente sustrato; y `d_tierra_max` = lo que le permite bajar el talud a una celda de **tierra** (para roca, ∞): la bajada máxima tal que el desnivel con cada vecina de 4 vecinos más alta que la celda no supere `lado_celda × tan(angulo_talud_max_grados)` del sustrato. Si `V_tajo` sale 0 la celda **no es elegible** (regla 4). **F2 es ilustrativa** (M28, 2026-11-29): la validez la da la consulta de solo lectura a terraformación (regla 4); la fórmula sirve para dimensionar y para las pruebas de orden de magnitud, y si difiere de la consulta, manda la consulta.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `A_celda` | float | > 0 | m² | spike / ADR (1 en las pruebas) | Superficie de una celda |
| `profundidad_tajo_m` | float | 0,1–1 | m | data/ | Lo que baja un tajo (P: 0,25) |
| `esp_estrato_restante` | float | ≥ 0 | m | columna de estratos | Espesor que queda del estrato objetivo |
| `angulo_talud_max_grados` | float | — | ° | data/ (suelo / terraformación) | De cada sustrato de tierra |
| `lado_celda` | float | > 0 | m | spike / ADR | Lado de la celda |

**Rango de salida:** de 0 a `A_celda × profundidad_tajo_m`. La validación física final es de terraformación (regla 7); esta fórmula es la que usa minería para saber si una celda **puede** serlo.
**Ejemplo:** celda de arcilla de 1 m² con 0,10 m de capa restante: `V_tajo` = 0,10 m³ y el siguiente es de otro sustrato. Celda de arena con sus 4 vecinas a la misma cota, ángulo de 30° (tan = 0,577) y lado 1 m: baja 0,25 + 0,25 = 0,5 m (≤ 0,577) y el tercer tajo queda en 0,077 m (hasta 0,577) antes de bloquearse mientras no bajen sus vecinas.

### F3. Capacidad diaria de una zona de explotación
`cap_dia (m³/día) = Σ_colonos jornada_h × ef / h_m3` sobre los `n(x)` genéricos repartidos a la zona de explotación *x* (`n(x) ≤ cap(x)`, zonas FM4 y FM5), con `h_m3 = horas_excavar_m3 × f_sust × f_prof × factor_tecnica` (la parte por metro cúbico de F1). `jornada_h` es la de la jornada del edificio de trabajadores (trabajo, regla 35; por defecto la de la colonia, 8 h). Es una **cota**: el reparto con otros procesos es de trabajo; el tope real lo ponen las celdas elegibles (regla 6) y el hueco de la pila (regla 10).

**Rango de salida:** ≥ 0.
**Ejemplo (valores propuestos, `ef` = 1, p = 0):** 4 genéricos (edificio de trabajadores de 16 m²): roca de afloramiento (12 h/m³) 2,67 m³/día; arcilla, grava o arena (2 h/m³) 16 m³/día. 9 genéricos (36 m²): 6,0 y 36 m³/día. Con `ef` = 0,5, la mitad. **(M)** Capacidad de la zona de explotación: una zona de extracción de 400 m² con 9 celdas elegibles tiene `cap_tamano` = 16 y contenido 9, así que `cap` = 9 (zonas, FM4); con las 9 celdas ocupadas por sus mineros y la demanda de la regla 11.

### F4. Material disponible en un frente
`V_disp(celda, sustrato) = A_celda × esp_estrato_restante`; `V_disp(área) = Σ celdas con ese sustrato arriba`. Es **dato de ahora**, no predicción (regla 18). En roca de afloramiento: el volumen del afloramiento que mantiene terraformación.
**Rango de salida:** ≥ 0 m³.
**Ejemplo:** 200 celdas de 1 m² de arcilla con 1 m de capa y el terreno de fuera de la zona no más alto que el limo (si es más alto, el talud deja sin sacar un anillo en el borde): 200 m³; a 16 m³/día, el frente dura 12,5 días de 4 plazas y después ninguna celda es elegible para `cavar_arcilla` (aflora el limo).

### F5. Balance de volumen (invariante)
`Σ Δaltura_celda × A_celda = − V_extraido_total` y, por sustrato, `V_extraido(s) = V_montones(s) + V_pilas(s) + V_en_transito(s) + V_consumido(s)` (recursos, F4). Nada se crea ni se pierde: la roca picada sale como piedra 1:1 (en el MVP).
**Ejemplo:** 16 tajos de roca de 0,25 m³ = 4 m³: la suma de las alturas baja 4 m·m², y hay 4 m³ de piedra entre montones y pila.

### F6. Consumo de una técnica (post-MVP)
`consumo(r) = V_tajo × consumo_tecnica[t, r]` (litros de agua, m³ de leña, desgaste de herramienta). Se paga al emitir el tajo; si no hay lo necesario, la técnica no se usa (regla 14) y vale la del nivel inferior.
**Ejemplo:** fractura térmica con 0,3 m³ de leña y 400 l de agua por m³ de roca: un tajo de 0,25 m³ consume 0,075 m³ de leña y 100 l.

## Casos límite

**Zonas de explotación y elegibilidad**
- **Si una zona de explotación no tiene ninguna celda elegible** (sustrato agotado, bajo agua, ocupada, sin apoyo): el proceso está *Detenido por el productor* («nada que extraer» o «bajo agua» si lo único que falta es el agua) y sus genéricos pasan a ocio sin desasignarse; el aviso de estado «zona agotada» es el de la regla 18 (M).
- **Si la zona de extracción no tiene ningún tipo activo:** el proceso no está operativo (capacidad 0): sus mineros están en ocio.
- **Si la zona de explotación no está asignada** a ningún edificio de trabajadores ni al campamento: no se trabaja (*Sin zona asignada*); si un edificio de trabajadores no tiene ninguna zona asignada, sus mineros están en ocio y el juego avisa (regla 18).
- **Si se dibuja una zona de extracción sobre celdas de otra zona de explotación** (tala, recolección u otra de extracción): se rechaza nombrándola; no hay solape nunca. Si hay sobrecarga (otro sustrato encima, regla 4) y el jugador quiere extraerla, usa una casilla del mismo tipo `extraccion` en la misma zona (por eso las casillas por sustrato: Q11, 2026-11-28).
- **Si hay una pila o un edificio sobre celdas de la zona:** esas celdas no cuentan mientras estén ocupadas; no se rechaza colocar nada.
- **Si hay sustrato objetivo solo bajo otro sustrato** (sobrecarga): no se extrae; el jugador usa terraformación para descubrirlo (regla 4, pregunta 8).
- **Si dos colonos eligen la misma celda en el mismo paso:** gana el de menor identificador; el otro elige otra en el paso siguiente (regla 16).
- **Si una obra toca la celda mientras se trabaja** (un camino, un edificio colocado o un acopio nuevo): el tajo se **cancela** (se libera la reserva) y el trabajo hecho se pierde, como cualquier trabajo sobre lo que ya no existe; la obra manda (su comando se aplica antes: `partida/tiempo`).
- **Si un tajo en tierra dejaría un escalón insostenible** (talud): la celda no es elegible hasta que sus vecinas bajen (F2). No hay error ni aviso: es el estado.
- **Si se extrae junto a un muro, una pared de roca o un edificio:** terraformación rechaza el tajo que le quita el apoyo (regla 7); la celda no es elegible.
- **Si el área cruza el cauce o la charca:** se puede cavar. El lecho es grava: `cavar_grava` es lo lógico, y cavarlo cambia el cauce (hidrología). El jugador ve el hueco y el agua entrando, sin aviso.
- **Si una celda de afloramiento se agota** (sin roca por encima de la base): desaparece como afloramiento (terraformación, regla 7); la roca de debajo cuesta `factor_trabajo_roca_macizo` y la celda sigue siendo elegible para `picar_roca` mientras haya roca.
- **Si el estrato objetivo es el fondo** (grava de fondo): sin tope hacia abajo; solo el talud, la lámina de agua y el trabajo limitan (el agua que aflora del acuífero está fuera del MVP: regla 13). En roca, `p` encarece cada metro (F1).

**Pila y salida**
- **Si no hay pila con hueco:** el proceso para («sin hueco»); no se extrae. Nada se amontona sin fin.
- **Si el montón nacido de un tajo no cabe en la celda:** se busca la celda libre más cercana (recursos, regla 9); nunca se pierde.
- **Si la pila pasa a Con agua o En retirada con montones en camino:** lo decide almacenamiento (reglas 11 y 12); como último recurso, montón. Nunca se tira.
- **Si transporte se retrasa:** los montones se acumulan junto al frente y cuentan como ocupando hueco (regla 10): no se extrae más de lo que se podrá guardar; el jugador lo ve en el mundo.
- **Si hay hueco para piedra pero no para el `sustrato` pedido:** cada proceso para por **su** recurso; `picar_roca` sigue y `cavar_arcilla` para.
- **Si el jugador sube el límite de `tierra` de un sustrato a 0:** sin hueco; el proceso para (límite 0 = filtro: almacenamiento, regla 5).

**Agua, relieve y mundo**
- **Si la cantera se inunda:** las celdas con lámina visible no son elegibles; el proceso para («bajo agua»); cuando el agua baja (con histéresis, terraformación regla 14), sigue. No hay bombeo en el MVP.
- **Si se extrae casi toda la capa de arcilla que sella una depresión seca** (meandro abandonado): el agua que se encharcaba se infiltra por lo de debajo: es hidrología con otro sustrato. Sin aviso, sin prohibición. La charca inicial, alimentada por el acuífero, sigue casi siempre bajo agua (regla 12).
- **Si el hueco se rellena con un encargo de terraformación o por el agua:** minería no se entera; el estado de las celdas se recalcula.
- **Si una celda tiene plantas cuyo retirado da madera o leña:** nacen como montón en la celda y las lleva transporte (a la pila de madera y leña de recolección, no a la de material).
- **Si una celda tiene un montón suelto (de otro origen; el de un tajo anterior, según la pregunta 29):** no es obstáculo; se aparta con el tajo como en terraformación (regla 13): lo que hay encima se traslada a la celda libre más cercana.

**Edificio, zona y población**
- **Si el edificio de trabajadores se desmantela con colonos fuera:** el aforo baja a 0 y los procesos pasan a *Sin aforo* para esa zona urbana; los genéricos pierden el puesto y quedan libres (trabajo los reasigna). La zona de explotación no se borra: queda sin zona urbana asignada con aforo.
- **Si el edificio está en obra:** no hay aforo (zonas, F1); la minería no empieza (salvo que la zona de extracción esté asignada al campamento con aforo: recolección, pregunta 19).
- **Si el edificio de trabajadores se anega** (edificios, regla 10): sin aforo ni capacidades; los genéricos quedan libres y trabajo los reasigna; al bajar el agua, el proceso vuelve a estar operativo y las reservas de celda se rehacen (las horas de un tajo en curso se conservan si la celda sigue elegible).
- **Si se extrae junto a un edificio:** la celda de su huella no es elegible (regla 4) y las del anillo exterior sí, si la física de terraformación lo acepta; el edificio no cambia la altura del terreno bajo él (edificios, regla 4: se apoya en su zócalo) y rebajar el terreno vecino no le quita funcionalidad. El hueco puede cambiar por dónde va el agua contra sus muros: consecuencia física, sin aviso.
- **Si hay más genéricos que capacidad o celdas elegibles:** sin consecuencia (zonas, casos límite); los sobrantes están en ocio sin desasignarse (regla 11).
- **Si dos zonas urbanas de minería explotan la misma zona de extracción** y una se queda sin hueco: sus mineros paran y los de la otra siguen; cada uno lleva lo suyo a su pila (regla 9).
- **Si la zona de extracción está lejos de la zona urbana:** el viaje cuesta horas (regla 8) y el comedor de la jornada es el edificio de trabajadores (recolección, pregunta 20); es física, se ve en el mundo.
- **Si un mod quita un tipo, un sustrato o una técnica que un guardado usa:** lo decide el ADR de guardado y mods (→ ADR).
- **Si una técnica desbloqueada deja de tener sus consumos:** se usa la de nivel inferior (regla 14), sin aviso (estado).

**Economía** (fuentes y sumideros)
- **Minería es una fuente** de `piedra` y `tierra` (por sustrato), siempre desde el relieve que terraformación guarda. No es sumidero (los consumidores son obras, edificios y procesos). Cada metro cúbico tiene origen (el hueco) y cuesta trabajo.
- **Estrategias que se miran:**
  - *Vaciar el afloramiento «por si acaso»:* lo limita el hueco de la pila (regla 10) y la física; el afloramiento no se repone, y el jugador lo ve en la ladera.
  - *Cavar para ahorrar terraformación:* si el jugador quiere piedra y hueco a la vez, minería y terraformación cobran el mismo trabajo (regla 8): **sin ventaja de rendimiento** hasta que las técnicas (regla 14) la den, y con coste (D34).
  - *Cavar en el lecho para tener grava infinita:* grava de capa y fondo sin límite hacia abajo salvo el talud, pero cada tajo cambia el cauce y el agua; es el valle quien responde (pilar 1).
  - *Un solo edificio con mucho aforo:* más genéricos no sacan más que las celdas elegibles (regla 6, contenido de la zona) y el hueco permiten.
  - *Pila gigante sin límite:* se extrae hasta llenarla; es una decisión del jugador con coste visible (el relieve).
- **Métricas de salud para el soak:** por día: m³ extraídos por tipo y sustrato; celdas bajadas y cota media del frente; horas de trabajo de minería y su parte de viaje; piedra y tierra en pilas y en montones; procesos operativos y detenidos (por motivo); celdas elegibles y no elegibles (por causa); volumen de afloramientos. Invariantes: F5 (volumen extraído = existencias + tránsito + montones + consumido; Σ Δaltura = −V extraído); hash de minería idéntico entre dos ejecuciones con la misma semilla y a cualquier velocidad.

## Dependencias

**Minería depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/terraformacion (aprobada) | Fuerte | Relieve, estratos, validación física, `extraer_celda` (propuesta), parámetros de trabajo | Un doble de terraformación que baja celdas por comando y valida talud |
| mundo/generacion-del-mapa (aprobada) | Fuerte | Sustratos y afloramientos | Un escenario de prueba con sustratos colocados por comando |
| mundo/suelo (aprobada) | Débil | Suelo de la tierra | — |
| produccion/zonas (aprobada; modelo de trabajo propuesto) | Fuerte | Zona urbana y dominio, aforo, genéricos, zonas de explotación y su capacidad, FM5, estado de proceso | Un doble de zonas con dos clases de zona |
| produccion/recursos-y-materiales (aprobada) | Fuerte | Catálogo, entradas «extraído» | — |
| logistica/almacenamiento (aprobada) | Fuerte | Hueco, prioridad, sitio, `pila_de_material` (propuesta) | Un tipo de almacenamiento de prueba que admite piedra y tierra |
| agua/hidrologia (aprobada) | Débil | Lámina (vía terraformación) | Un doble de agua con celdas bajo lámina |
| colonos/trabajo (borrador) | Fuerte | Horas, eficiencia, genéricos repartidos, ocio | Un doble que entrega horas y `ef` |
| colonos/transporte, logistica/transporte | Fuerte | Viaje, acarreo de montones | Un doble con velocidad fija y un transportista que lleva montones |
| construccion/edificios (borrador) | Débil (antes fuerte) | Edificio de trabajadores funcional (aforo, comedor, «crear zona»); ya no hay ancla | Un edificio de prueba |
| interfaz/avisos (aprobada) | Débil | Aviso de estado de ocio (propuesta) | — |
| colonos/atributos-y-habilidades (aprobada) | Débil | Categorías y atributos | — |
| progresion/tecnologias, investigacion | Débil (post-MVP) | Técnicas desbloqueadas | Un doble que desbloquea técnicas por ID |
| produccion/herramientas | Débil (post-MVP) | Herramienta y desgaste | — |
| partida/tiempo (aprobada) | Débil | Fecha, comandos, fases | — |

**Dependen de minería:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| construccion/edificios, mundo/terraformacion, logistica/caminos | Fuerte | La piedra, la grava y la arena de las pilas de material (cimientos, muros, firmes) | Aprobadas o borrador | Tendrán que listarlo (hoy la piedra les llega de acopios de terraformación) |
| produccion/procesos-y-subproductos | Fuerte | Arcilla, piedra, grava y arena (cerámica, adobe, cal, piedra labrada) | Sin especificación | Tendrá que listarlo |
| logistica/almacenamiento | Fuerte | El tipo `pila_de_material` | Aprobada | Pendiente de propuesta |
| mundo/terraformacion | Fuerte | El comando `extraer_celda` | Aprobada | Pendiente de propuesta |
| progresion/tecnologias, investigacion | Débil | Las técnicas de extracción | Sin especificación | Tendrán que listarlo |
| interfaz/herramientas-de-trazado (extensión) | Fuerte | Herramienta de zonas de explotación (extracción) y sus casillas | Por diseñar | Tendrá que listarlo |

## Parámetros (van a data/)
La carpeta o el fichero concreto los fija el ADR del esquema de datos. Todos los valores son **propuestas (P)** y no se escriben en `data/` desde aquí.

**De minería:**

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `profundidad_tajo_m` (m) | 0,25 | 0,1–1 | Tajos grandes: poco escalonado; la elección de celda por cota es tosca | Millones de tajos y comandos por paso | F2; regla 6; coste por paso |
| `superficie_minima_m2` de la zona de explotación `extraccion` (m²) | 4 | 1–16 | Zonas pequeñas imposibles | Ruido de zonas diminutas | Regla 3 |
| `m2_por_trabajador[extraccion]` (m²) (M) | 25 | 9–50 | Pocos mineros por zona | Mineros amontonados en un frente corto | Zonas, FM4 |
| `dominio` del tipo de explotación `extraccion` (M) | `mineria` | (lista de dominios) | — | — | Regla 3; zonas, M2 |
| `tipos_extraccion` (lista) | `picar_roca`, `cavar_arcilla`, `cavar_grava`, `cavar_arena` | (lista) | — | Falta un material | Regla 2 |
| `sustrato_objetivo` y `categoria_habilidad` / `atributos` de cada tipo | según regla 2 | (listas) | — | — | Regla 2; atributos |
| `casillas_activas_por_defecto` de la zona de extracción | todos | (lista) | — | — | Regla 3; pregunta 26 |
| `modo_salida` | `monton` | (lista cerrada) | — | — | Regla 9 |
| `factor_tecnica` de `extraccion_manual` | 1 | = 1 | — | — | F1 |
| `volumen_apilado_m3_por_unidad` de `piedra` y de `tierra` (propuestos a almacenamiento) | 1,5 y 1,2 | 1–3 | Una pila de piedra necesita mucho sitio | Una pila gigante cabe en nada | Regla 10, almacenamiento |
| Parámetros de la técnica (post-MVP): nivel, tecnología, `factor_tecnica[tipo]`, `consumo_tecnica[recurso]` | `fractura_termica`: 0,7; 0,3 m³ de leña y 400 l de agua por m³ de roca (P, solo orientativos) | 0,3–1; ≥ 0 | La técnica es gratis | La técnica no compensa | F6 |

**Compartidos con terraformación (no son de minería; se usan tal cual):** `horas_excavar_m3` = 2; `factor_trabajo_roca` = 6; `factor_trabajo_roca_macizo` = 12; `incremento_trabajo_roca_por_m` = 0,1; `horas_retirar_planta` = 1; `espesor_capa_m` = 1; `angulo_talud_max_grados` por sustrato; `profundidad_visible_min_m`; `histeresis_bajo_agua_m`.

**Validación al arrancar** rechaza: un tipo de extracción sin sustrato objetivo o con uno que no existe; con un recurso que no existe o inconsistente con el `tipo` del sustrato (roca → `piedra`; tierra → `tierra`); con una categoría o atributo que no existen; con un modo de salida fuera de la lista; con trabajo ≤ 0; `profundidad_tajo_m` ≤ 0 o mayor que `espesor_capa_m`; una técnica sin tecnología, con `factor_tecnica` ≤ 0 o con un consumo de un recurso que no existe; un `volumen_apilado_m3_por_unidad` < 1 de `piedra` o `tierra`. **Aviso** (no error): un sustrato con `tipo` = `roca` o `tierra` sin ningún tipo de extracción; el mapa sin arcilla, grava o arena cerca del inicio.

**Para el modder:** puede añadir tipos de extracción (otro sustrato, una mena), técnicas y sus consumos, y ajustar los valores. Un mod de código no extrae: envía los mismos comandos que el jugador (crear, ampliar y asignar zonas de explotación, activar casillas).

## Requisitos visuales y sonoros
- **El mundo cuenta la minería:** la **altura** del terreno baja y se ve (cada tajo es un escalón); las **paredes de roca** quedan a la vista con sus facetas (generación, requisitos visuales; terraformación, regla 7); los **montones** de piedra (gris, bloques), de arcilla, de grava y de arena (el color de su sustrato) crecen junto al frente y se ven. Los colonos con pico llevan algo visible. La cantera inundada se ve como agua en el hueco (hidrología, no un objeto).
- **Sin marcas persistentes:** la zona de explotación de extracción se ve solo con la herramienta de zonas de explotación o la capa de zonas (con su patrón propio); no hay vallas ni carteles ni «aquí se picó» (principio transversal). El trabajo en curso se ve en el mundo (el colono junto a la celda), no en una barra.
- **Polvo:** una nube local mientras se pica (efecto visual de presentación; si entra D32 como condición local, es de salud y clima: pregunta 20).
- **Greybox:** colono con cubo como pico; montones de cono gris y de colores de sustrato (recursos, requisitos visuales); sin assets propios.
- **Presupuesto:** cientos de celdas bajadas por día sin caída de rendimiento: las ediciones del terreno llegan por trozos al render (R-06; → ADR).
- **Sonido:** picar y cavar son de audio, sin sonido propio de esta especificación. Prioridad baja; sin aviso sonoro.

## Requisitos de interfaz
Lo que minería pide a la extensión de zonas de `interfaz/herramientas-de-trazado` (la diseña el ux-designer; aquí solo el requisito):
- **Herramienta de zonas de explotación (extracción):** delimitar, ampliar, reducir y borrar la zona en cualquier parte del mapa (no solo dentro de una zona urbana), con **una casilla por sustrato** (roca, arcilla, grava, arena) y, más adelante, **una por técnica consumidora**; **asignarla** a edificios de trabajadores de zonas de dominio minería o al campamento; prioridad. El botón «crear zona» de un edificio de trabajadores de minería la abre con el tipo y la asignación ya puestos. Se rechaza el solape con otra zona de explotación, nombrándola. Vista previa con **datos de ahora**: por celda, el sustrato de arriba y el volumen de él hasta el siguiente (F4); si hay agua visible, plantas o cauce. **Nunca una predicción** («se agotará», «se inundará»).
- **Paneles de zona urbana y de zona de explotación** (zonas, reglas 12 y 14 propuestas): cada proceso con su estado y su motivo («sin hueco», «nada que extraer», «bajo agua») y qué le falta; el aforo, los genéricos trabajando y en ocio. Para minería, además, un resumen **de lo que hay ahora**: celdas elegibles por tipo, volumen disponible y metros cúbicos extraídos hoy. Sin «tiempo estimado hasta».
- **Capa de subsuelo (consulta):** el sustrato superior de cada celda y los afloramientos con su volumen, como mapa de lo que hay ahora.
- **Avisos:** minería no tiene avisos propios, salvo el aviso de estado de ocio propuesto a `interfaz/avisos` (regla 18).
- 📌 Interfaz: el ux-designer debe especificar la extensión de zonas (zonas de explotación, casillas, asignación) y la capa de subsuelo antes de las historias.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| mundo/terraformacion | Reglas 4, 6, 7, 8, 9, 11, 13, 14 y 15; F3 (trabajo); parámetros de roca y talud | Reglas 4, 5, 7, 8, 12, 13; F1, F2; Propuestas |
| mundo/generacion-del-mapa | Regla 4 (afloramientos), regla 6 (estratos y sustratos), V10, V17, G4 | Reglas 4, 13; Propuestas |
| mundo/suelo | Suelo (`mo_pct`, `ph`) de la capa de tierra | Regla 5 |
| produccion/zonas | Reglas 3, 5, 6, 7, 8, 10 y 12; F1 y F2 | Reglas 3, 9, 10, 11 |
| produccion/recursos-y-materiales | Reglas 4, 6a, 9, 12 y 14; masas de `piedra` y `tierra` | Reglas 2, 5, 9; F5 |
| logistica/almacenamiento | Reglas 2, 3, 4, 5, 6 y 10; F3 | Reglas 9, 10; Propuestas |
| agua/hidrologia | Regla 12 (pozos aplazados), regla 15 (el agua sigue el relieve), infiltración por sustrato | Regla 12 |
| colonos/atributos-y-habilidades | Regla 8 (categorías), Minería anticipada | Regla 2; Propuestas |
| colonos/trabajo | Eficiencia (F3), horas, plazas | Regla 8 |
| construccion/edificios | `edificio_de_trabajadores`, plazas | Regla 11 |
| construccion/obras | Tramo de corte, retirar planta | Reglas 5, 7 |
| produccion/recoleccion | Modelo de áreas, hueco y destino; pregunta 13 | Reglas 3, 9, 10 |
| partida/tiempo | Fases y comandos | Regla 16 |
| mapa de sistemas | Falta la fila | Propuestas |
| docs/00-vision/descripcion-del-juego.md | §3, §4, §6, §7; D6, D20, D21, D27, D32, D34, D35 | Origen |

## Pendiente de arquitectura (→ ADR)
- **El comando `extraer_celda`** y su validación y aplicación en terraformación: exactitud de volúmenes por sustrato (unidades de volumen sin error acumulado), orden con los encargos de obras del mismo paso, y devolución del material y del suelo.
- **Índice de celdas elegibles** por área (por cota y distancia a la pila) con millares de celdas y su recálculo cuando cambia la altura o el agua; coste por paso.
- **Reserva de celdas** entre colonos con orden determinista; interfaz con el planificador de trabajo.
- **Contabilidad del hueco con lo pendiente de acarreo** (regla 10), sin dependencias circulares con transporte y almacenamiento.
- **Esquema de `data/`** de tipos de extracción y de técnicas, validación al arrancar, conversión a estructuras tipadas; identificadores estables de áreas, tipos y técnicas; mods que quitan un tipo usado por un guardado.
- **Rejilla y tamaño de celda** (spike del terreno): `A_celda` y `lado_celda`; el volumen de un tajo y la elegibilidad por talud dependen de ellos.
- **Render de las ediciones** de terreno por tajo (por trozos; R-06) y de los montones.

## Preguntas abiertas
**Las 25 preguntas originales están decididas por el usuario (2026-11-27): la opción recomendada en todas** (la 5 con el cambio de M5, y la 12 superada por el modelo: ver cada una). Cada una se cierra como «Decidido por el usuario (2026-11-27)»; se conservan las opciones como registro. Las dos preguntas nuevas, la 26 y la 27, derivadas del rediseño del modelo de trabajo, las cerró el usuario el 2026-11-28 con las recomendadas (segunda ronda). Las de la primera `/design-review` (2026-11-28; `revisiones.md`), la 28, la 29 y la 30, están cerradas (abajo). **No queda ninguna abierta.**

1. **¿Qué entra en el MVP de minería?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** los cuatro tipos (roca, arcilla, grava, arena) con la técnica manual, el área, el edificio de trabajadores como ancla, `extraer_celda`, `pila_de_material` y la categoría Minería (regla 15); el resto por niveles después. (b) Solo `picar_roca` y `cavar_arcilla` (lo que piden construcción y cerámica; grava y arena cuando haya un consumidor). (c) Todo diferido: la piedra solo sale como subproducto de terraformación y la minería entra en Vertical slice (deja a construcción sin un camino para tener piedra sin encargar terraformación).
2. **¿Dónde está la frontera con terraformación?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** minería es dueña del **qué se quiere extraer** y terraformación sigue dueña del relieve: minería envía `extraer_celda` y terraformación valida y aplica con sus reglas físicas; el volumen de un afloramiento lo mantiene terraformación (cierra G4); ninguna regla duplicada (regla 7). (b) Minería crea encargos de terraformación (un corte pequeño por celda, con su acopio): cero cambios a terraformación, pero el material va a acopios (que no son de minería), cada tajo es un tramo y la cantera cuesta mucho coste de obras. (c) Minería escribe el relieve por su cuenta: dos dueños de la altura, rechazada.
3. **¿Cómo se define qué se extrae: un área continua o un encargo con forma?** **Decidido por el usuario (2026-11-27): (a), la recomendada; con el modelo de trabajo, el «área» es ahora una zona de explotación de extracción.** Opciones: **(a, recomendada)** un **área** (zona de explotación) de extracción: los colonos bajan celdas elegibles de arriba abajo mientras haya hueco y material; el jugador regula con el área, el límite de la pila y las prioridades (pilar 2). (b) Un encargo con una altura objetivo y un volumen (como terraformación): es terraformación. (c) Ambos: el área más la opción de fijar una **cota mínima** del área (no bajar de aquí): condición del jugador, no orden; añade una casilla por área.
4. **¿Dónde se guarda lo extraído?** **Decidido por el usuario (2026-11-27): (a), la recomendada** (la `pila_de_material` va en la zona urbana de minería). Opciones: **(a, recomendada)** un tipo nuevo `pila_de_material` de almacenamiento (exterior; piedra y tierra por sustrato; límites por recurso y sustrato), propuesta a almacenamiento. (b) Los acopios de terraformación: sin tipo nuevo, pero un acopio solo guarda materiales de obra, lo crea terraformación y no tiene límites de stock por el jugador. (c) Solo montones: nada que regule la extracción y la piedra acaba esparcida.
5. **¿Qué edificio es el ancla de la minería?** **Decidido por el usuario (2026-11-27): (a), la recomendada, concretada por M5 del modelo de trabajo: el `edificio_de_trabajadores` en una zona urbana de dominio minería, que explota zonas de explotación de extracción asignadas a mano; ya no es un «ancla» de proceso sino el empleador (aforo).** Opciones: **(a, recomendada)** el `edificio_de_trabajadores` del MVP (sin edificio nuevo). (b) Un edificio propio (`caseta_de_cantero`, almacén de herramientas) con su tamaño mínimo y su obra: más identidad y ancla para herramientas y bomba, pero un tipo nuevo de `construccion/edificios`. (c) Sin edificio (plazas del área): contradice zonas (aprobada).
6. **¿Qué sustratos se pueden extraer en el MVP?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** roca, arcilla, grava y arena; el limo no (es la capa fértil: se traslada con terraformación). (b) Todos los de tierra, también el limo (la minería competiría con terraformación en mover suelo). (c) Solo roca y arcilla (pregunta 1b).
7. **¿Qué celda elige el colono?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** la de **mayor cota** del área (cavar en bancos de arriba abajo), después la más cercana a la pila, después el identificador. (b) La más cercana a la pila: pozos en la boca más cercana (más profundos y estrechos, más celdas bloqueadas por el talud). (c) La más cercana al colono (menos paseo vacío, frente más caótico).
8. **¿Qué pasa con la sobrecarga (otro sustrato encima del objetivo)?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** la celda no es elegible; el jugador la descubre con terraformación o extrayendo el sustrato de arriba con su tipo. (b) Minería retira la sobrecarga sola, como tierra (más cómodo; la extracción de limo con suelo es un efecto no pedido y toca a suelo). (c) Un tipo `descubrir` aparte.
9. **¿La roca picada deja ripio (grava)?** **Decidido por el usuario (2026-11-27): (b), la recomendada.** Opciones: **(a)** sí: una fracción (por ejemplo 10 %) del volumen sale como `tierra` de grava sin suelo (subproducto del pilar 3, grava para firmes; rompe la regla de 1:1 con terraformación, que habría que igualar). **(b, recomendada)** no en el MVP: 1 m³ de roca = 1 m³ de piedra, igual que terraformación; el ripio es una mejora posterior con `procesos-y-subproductos`.
10. **¿Qué pasa con el suelo de lo extraído?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** viaja con la tierra (con sus `mo_pct` y `ph`, como terraformación, regla 15): la arcilla de la capa sale con suelo y la del fondo sin él; el jugador lo ve en el acopio. (b) Se descarta el suelo al extraer (no: contra el pilar 3). (c) El suelo sale como recurso aparte (nuevo recurso; no).
11. **¿La minería exige hueco en una pila de material?** **Decidido por el usuario (2026-11-27): (a), la recomendada** (por zona urbana). Opciones: **(a, recomendada)** sí: los procesos paran si la zona no tiene hueco (incluida una zona sin pila); el límite de la pila regula cuánto se extrae. (b) Siguen sin hueco y dejan montones (zonas, CA-22): un área sobre el afloramiento lo vaciaría y llenaría el valle de montones.
12. **¿Qué tipos activos lleva un área por defecto?** **Decidido por el usuario (2026-11-27): (a), la recomendada: todos activos por defecto; con el modelo de trabajo se concreta en las casillas por sustrato de la zona de extracción (la 26 lo cerró: casillas, no cuatro tipos).** Opciones: **(a, recomendada)** todos activos. (b) Ninguno, el jugador activa cada uno. (c) Un tipo de área por tipo de extracción.
13. **¿Se puede cavar bajo un camino?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** no: una celda con camino, edificio, muro o acopio no es elegible (como en terraformación: el camino no se parte). (b) Sí, y el camino queda cortado en esa celda (estado «intransitable»): es física, pero se desvía de lo aprobado en caminos.
14. **¿Se puede extraer en el cauce, en la charca o con agua?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** sí, sin prohibir ni avisar de lo que pasará: el río es orografía y el juego valida la física; las celdas con agua visible no son elegibles mientras la tengan (regla 12). (b) Prohibir celdas del cauce o de la charca: contra el principio transversal (no hay protecciones naturales).
15. **¿Qué categoría de habilidad y atributos tienen los tipos?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** una categoría nueva **Minería** para los cuatro (principal Fuerza, secundario Resistencia): atributos ya la anticipa. (b) `picar_roca` en Piedra y los de tierra en Construcción (la habilidad de picar se confunde con la de levantar muros). (c) Todos en Piedra.
16. **¿Cómo se elige la técnica (post-MVP)?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** la mejor desbloqueada cuyos consumos están cubiertos; el jugador solo puede apagar una técnica consumidora por área (política por área, pilar 2). (b) Siempre la mejor, aunque el consumo falte (para si falta: más rígido). (c) El jugador elige técnica por área (más control, más opciones).
17. **¿Hay explosivos (pólvora negra) en el techo tecnológico?** **Decidido por el usuario (2026-11-27): (b), la recomendada.** Opciones: **(a)** sí, como técnica de nivel 3 o 4 (química básica de D27: pólvora de carbón, azufre y nitrato) con humo local y accidentes. **(b, recomendada)** no en esta versión: D27 excluye la industria química pesada y el accidente es un pilar de salud que no está especificado.
18. **¿Minería subterránea?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** no: el terreno es un mapa de alturas; la minería es a cielo abierto (regla 1); galerías exigirían un modelo de terreno distinto (spike). (b) Pozos y galerías como entidades aparte (otro sistema; fuera de esta versión).
19. **¿Menas, sal, caliza y otros depósitos?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** fuera del MVP: el catálogo de generación tiene cinco sustratos; cuando metalurgia y química lo pidan, se añaden sustratos o depósitos por datos (el esquema ya lo admite) y generación los coloca. (b) Ya en el MVP como sustratos de datos sin consumidor (sin sentido hoy). (c) Solo caliza (cal de D27) como sustrato de tipo roca desde ya.
20. **¿El polvo de cantera entra como condición local (D32)?** **Decidido por el usuario (2026-11-27): (b), la recomendada.** Opciones: **(a)** sí desde el MVP (clima y salud lo simulan cerca del frente). **(b, recomendada)** después: salud y clima no lo definen todavía; mientras, el polvo es un efecto visual.
21. **¿Exige generación material de cada tipo cerca del inicio?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Hoy solo se valida el afloramiento de inicio (V10, V17). Opciones: **(a, recomendada)** un aviso de validación (no un error) si no hay arcilla, grava o arena a un radio del inicio; la grava del lecho está siempre. (b) Un requisito duro (V nueva): propuesta a generación. (c) Nada.
22. **¿Qué tamaño tiene un tajo?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** `profundidad_tajo_m` = 0,25 m (bancos finos, 4 tajos por capa de tierra; buena granularidad para el talud y para los comandos). (b) 1 m, una capa entera (menos comandos, frente tosco; el talud casi siempre bloquea). (c) 0,1 m (más fino, 10 comandos por m).
23. **¿Qué factores de apilado tienen piedra y tierra en la pila de material?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** 1,5 y 1,2 (huecos entre bloques y pasillos; almacenamiento los valida ≥ 1). (b) Otro valor que fije almacenamiento (1–3).
24. **¿Minería tiene sus propios parámetros de trabajo o usa los de terraformación?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** los de terraformación, compartidos (un solo dueño de `horas_excavar_m3` y los factores de roca); minería solo añade `factor_tecnica`. (b) Propios (más libertad de balance, dos números para lo mismo y un hueco para explotar el más barato).
25. **¿Se registra la fila de minería en el mapa de sistemas como Núcleo o como Funcionalidad?** **Decidido por el usuario (2026-11-27): (a), la recomendada.** Opciones: **(a, recomendada)** Núcleo, MVP (da la piedra a construcción y la arcilla a procesos; recolección lo es). (b) Funcionalidad, Vertical slice (depende de la pregunta 1c).
26. **¿Un tipo de explotación con casillas por sustrato, o cuatro tipos de explotación?** **Decidido por el usuario (2026-11-28): (a), la recomendada (Q11).** (nueva, derivada del modelo de trabajo y de «no hay solape nunca»). El usuario pidió que los mineros exploten «zonas de explotación de cantera, arcilla, grava y arena»; no está cerrado si son cuatro tipos o un tipo con cuatro casillas. Importa por la sobrecarga (regla 4, pregunta 8): con el solape prohibido, una capa de arcilla sobre roca solo se puede extraer entera si **la misma zona** admite los dos sustratos. Opciones: **(a, recomendada)** **un tipo de explotación `extraccion`** con una casilla por sustrato (roca/cantera, arcilla, grava, arena), todas activas por defecto (como proponía la propuesta del modelo, M3 y §5): una zona sirve para sacar la arcilla de arriba y luego la roca de abajo, y la herramienta es una sola; (b) **cuatro tipos** (`cantera`, `arcilla`, `grava`, `arena`), uno por zona: coincide con la lectura literal del encargo y con «una zona, un tipo» de recolección, pero cada celda tiene un solo tipo y la sobrecarga obliga a dibujar la zona de debajo después de vaciar la de arriba (la celda no puede estar en las dos), y cuatro herramientas o cuatro paletas; (c) un tipo y sin casillas (se pica lo que haya arriba): pierde el control del jugador sobre qué material saca. **Recomendada: (a).** El texto de este documento y de `pruebas.md` usa (a).
27. **¿Cómo cuenta una zona de extracción su contenido y qué hace el tajo con las celdas ya tocadas?** **Decidido por el usuario (2026-11-28): (a), la recomendada (Q12): recuento al empezar cada franja de trabajo y al cambiar la zona.** (nueva). La capacidad por contenido (zonas, M11) en extracción es el número de celdas elegibles de los tipos activos, contando las reservadas por sus propios trabajadores. Hueco: una celda que pasa de elegible a no elegible a media franja (se agota el estrato, el agua la cubre) y una que pasa a elegible (el talud permite bajar) cambian el contenido cada tajo. Opciones: **(a, recomendada)** se cuenta **al empezar cada franja de trabajo** y al cambiar la zona, como todo contenido (zonas, M11); los trabajadores sin celda a media franja esperan sin objetivo; el estado cambia en la franja siguiente; (b) se cuenta continuamente (la capacidad sube y baja con cada tajo: coste y vaivén de puestos, R4 del modelo); (c) se cuenta solo por m² (sin contenido): los genéricos de sobra esperan sin celda, igual que en (a) pero sin recortar el aforo repartido a la zona. **Recomendada: (a).**

**Preguntas de la primera `/design-review` (2026-11-28), cerradas por el usuario el 2026-11-29 con las recomendadas (M28–M30):**

28. **¿Quién dice si el talud deja bajar una celda?** **Decidido por el usuario (2026-11-29): (a), la recomendada.** F2 y la regla 4 calculan el talud con el ángulo de la propia celda, 4 vecinas y la roca sin límite; terraformación valida con el ángulo de cada estrato de la cara expuesta de la vecina (grava 35°, limo 25°), la pendiente en cualquier dirección (también en diagonal, hasta √2 × lado) y el apoyo de las paredes de roca (sus reglas 8 y 9, y F4). Una celda que F2 da por elegible y terraformación rechaza pierde el tajo y, por ser la de mayor cota (regla 6), se vuelve a elegir siempre: el frente se atasca. Opciones: **(a, recomendada)** la elegibilidad física es una **consulta de solo lectura a terraformación** («¿aceptaría `extraer_celda` aquí y cuánto?»), añadida a la propuesta del comando, que además dice que `extraer_celda` **nunca amplía la huella** con taludes en las vecinas (un tramo de corte sí lo hace); F2 queda como ilustración: un solo dueño de qué se sostiene (regla 7); (b) corregir F2 para que copie la regla de terraformación (ángulo por estrato de la vecina, 8 vecinas, roca limitada si la vecina es tierra): dos implementaciones de la misma regla; (c) (a) o (b) y, además, una celda rechazada queda no elegible hasta que cambie su vecindad (red de seguridad contra el bucle).
29. **¿Dónde nace el montón de un tajo?** **Decidido por el usuario (2026-11-29): (a), la recomendada.** Hoy nace en la celda del frente (regla 9), dentro del hueco. Si el hueco se inunda, el montón queda bajo agua y no se recoge (recursos, casos límite); como cuenta como hueco ocupado (regla 10), la zona urbana entera para, también en sus otras zonas, y en un pozo de roca sin desagüe (sin bombeo en el MVP) puede no terminar nunca. Además, el siguiente tajo de la celda tiene que apartar su propio montón, y no se dice quién ni cuánto cuesta. Opciones: **(a, recomendada)** el montón nace en la **celda libre más cercana fuera de las celdas elegibles de la zona** (el borde del frente), como si la celda fuera la huella de una obra (recursos, regla 9): ni inunda ni estorba al tajo siguiente; (b) sigue naciendo en la celda, pero un montón bajo agua deja de contar como hueco ocupado (la zona sigue; el montón espera al agua); (c) las dos.
30. **¿Dónde guarda el campamento lo que extrae?** **Decidido por el usuario (2026-11-29): (a), la recomendada.** El campamento puede explotar zonas de extracción (Q2), pero su almacenamiento local es la pila inicial de comida y leña (zonas, regla 16), que no admite piedra ni tierra, y no está dicho que el jugador pueda delimitarle almacenamientos. Con la regla 10, una zona de extracción asignada al campamento está siempre «sin hueco»: la cadena de los primeros días (CI-08) no tiene salida. Opciones: **(a, recomendada)** el jugador puede delimitar almacenamientos (una `pila_de_material`) como locales del campamento: propuesta a zonas (regla 16) y a almacenamiento; (b) lo que extrae el campamento va a cualquier almacenamiento con hueco de cualquier zona (general o no): excepción a la regla 9; (c) el campamento no extrae hasta que haya una zona urbana de minería: se quita de la regla 11, de CA-58 y de CI-08, y la primera piedra sale de terraformación.
