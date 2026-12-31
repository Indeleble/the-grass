---
titulo: Cultivos
sistema: agricultura/cultivos
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/00-vision/borradores/agriculture.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/mundo/suelo/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/mundo/clima/especificacion.md, docs/10-sistemas/produccion/zonas/especificacion.md, docs/10-sistemas/produccion/recoleccion/especificacion.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, docs/10-sistemas/colonos/trabajo/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, ./pruebas.md]
---

# Cultivos

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). El nopal se planta a 5 m, su fruta se estropea y la nopalera de arranque es de 1.200 (regla 18, F10, parámetros). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
**Cultivos** es la comida sostenida del MVP: lo que el jugador **planta a propósito** en una **zona de explotación de tipo `cultivo`** y los colonos siembran, cosechan y vuelven a sembrar solos. Hay dos clases. Los **cultivos anuales** (MVP: `mijo`, `lenteja`) son un **estado de la celda** que lleva este sistema: una siembra con un reloj de fases, un potencial de cosecha que se acumula día a día según el agua, el suelo y la luz de la celda, y un vigor que bajan las heladas, el calor y el anegamiento. Los **cultivos perennes** (MVP: la plantación de `nopal`) son **plantas de vegetación**: cultivos solo las planta y recoge su fruta con el mismo cálculo que recolección. La cosecha entra como `comida` y deja en el suelo el rastrojo y la raíz, de modo que **rotar, dejar en barbecho o sembrar una leguminosa** cambia el suelo por la física de `mundo/suelo`, no por bonos fijos.

Es el **requisito que dejó `produccion/recoleccion`**: la nopalera de arranque cubre el puente del primer año y unos tres años de la población inicial, hasta el día ~191, y no más (recolección, F4). Esta especificación cuantifica qué superficie de campo o cuántos nopales plantados sostienen a 12 colonos (F8, F10) y con qué calendario llegan a tiempo (F9). Escribe `comida` y lee suelo, agua, clima y luz; no inventa recursos ni valores: todo número va a `data/`.

> **Referencia rápida** — Capa: `Funcionalidad` · Prioridad: `MVP` · Depende de: `mundo/suelo (aprobada), agua/hidrologia (aprobada), mundo/clima (aprobada), ecologia/vegetacion (aprobada), produccion/zonas (aprobada), produccion/recursos-y-materiales (aprobada), logistica/almacenamiento (aprobada), partida/tiempo (aprobada), colonos/trabajo (aprobada)` · Contrato con: `produccion/recoleccion (aprobada: F1 y F2 de fruta), colonos/necesidades (aprobada: comida), colonos/atributos-y-habilidades (aprobada: categoría agricultura), agua/riego (sin especificación), agricultura/ganaderia (sin especificación), produccion/procesos-y-subproductos y produccion/cocina (sin especificación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 1. El ecosistema es la infraestructura; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: propuesta de esta especificación. `(B: archivo §sección)`: viene del borrador del usuario. `decisión del usuario, 2026-11-30`: las 22 preguntas del borrador, resueltas aceptando todas las recomendadas (sección «Decisiones del usuario»). Esta especificación **no edita `data/`**: los valores son propuestas sin fuente (análisis propio) salvo donde se cita; se calibran con el soak.

## Origen en la descripción
- §4 Agricultura y ganadería: «Un solo ciclo cerrado: los cultivos dependen de suelo y agua, el ganado de cultivos y pastos, y los subproductos de ambos restauran el suelo. Se puede romper el ciclo y degradarlo todo. El nopal está naturalizado en el valle y es una especie clave para empezar en suelo seco: alimento, forraje, agua y setos (D23).»
- §3 Estacional: «Las estaciones estructuran el trabajo del campo y el balance del agua. El verano es la estación crítica.» §3 Día a día: el jugador delimita zonas y fija prioridades; los colonos ejecutan; «el jugador no mueve recursos a mano».
- §7 Punto de partida: «agricultura básica». §8 Procedural y legible: el estado del ecosistema se ve en el mundo; el nopal se genera de forma procedural también en lo visual.
- Pilares: 2 (condiciones, no órdenes: se elige la zona y la rotación, no cada siembra), 3 (nada desaparece: la semilla es comida, el grano sin cosechar vuelve al suelo, el rastrojo se pudre en su celda), 1 (el campo es parte del ecosistema: cuenta en cobertura y en el agua de la celda).
- Borradores del usuario, destino de esta especificación (`trazabilidad-borradores.md`): `agriculture.md` §Ciclo Agrícola Estacional, §Ciclo de Cultivo, §Rendimiento y Calidad de la Cosecha, §Catálogo de Cultivos, §Gestión del Suelo, §Plagas y Enfermedades, §Zonas Agrícolas: Estructura Típica y «Hay un cultivo inicial que tiene especial relevancias: Nopal». Su cobertura punto por punto está en «Cobertura del borrador».
- Requisitos que otros dejan a cultivos: necesidades y recolección (comida sostenida), vegetación (cobertura `c_cult` y demanda `T_cultivos`; orden hidrología → suelo → vegetación → cultivos; tolerancia por especie a pH y sal, aplazada), suelo (aporte por el mismo canal, que puede ser negativo; rotación, monocultivo y barbecho), zonas (tipo de explotación `cultivo` con bancales como contenido), clima (qué le hace una helada a un cultivo), hidrología (los cultivos suman su consumo en T_plantas).

**Fuera del MVP** (cada punto con su motivo; los no decididos son preguntas):
- **Riego** (`agua/riego`): el MVP de cultivos es de **secano**. Cultivos solo lee la humedad `H`; el riego sube `H` por el aporte de hidrología (su regla 12) y cultivos no cambia (regla 13). El riego está especificado en `agua/riego` (borrador, 2026-11-30; con acequias y pozos de `agua/obras-hidraulicas`): cultivos solo lee `H`, sin cambios. Una celda de la zona con la acequia (la de menor cota de la cara) está ocupada y no se siembra (`agua/obras-hidraulicas`, regla 3, N1); la alta sí.
- **Plagas, hongos y roedores** (B: §Plagas): dependen de biodiversidad, fauna y almacenes cerrados (`ecologia/fauna`, Vertical slice; vegetación ya los dejó fuera). Pregunta 8.
- **Hortalizas, árboles frutales distintos del nopal, cultivos industriales, forraje y pastos** (B: §Catálogo): el esquema de datos los admite sin lógica nueva, pero necesitan riego, procesos (aceite, fibra, harina) o ganadería. Pregunta 1.
- **Calidad de la cosecha** (B: §Rendimiento y Calidad): sin consumidor en el MVP (la comida es genérica por kilo). Pregunta 7.
- **Escarda y herramientas** (B: factor de herramienta, −30 % sin escarda): `produccion/herramientas` y la competencia con malas hierbas llegan después. Pregunta 9.
- **Enmiendas** (compost, humus, ceniza): son un comando de suelo (su regla 8) que enviará el trabajo de la zona agrícola cuando `procesos-y-subproductos` produzca las enmiendas. La aplica la tarea `abonar` de la zona `cultivo` (colono con enmienda de la pila local, a celdas sin cultivo; decisión del usuario, 2026-11-30, ver Preguntas abiertas).
- **Molienda, pan y conservación del grano** (`produccion/cocina`, `procesos-y-subproductos`): en el MVP el grano **es** `comida` (pregunta 15); que se estropea lo dice `produccion/recursos-y-materiales`, regla 11.

## Visión general
Cultivos tiene tres piezas:

1. **La zona.** El jugador dibuja una **zona de explotación de tipo `cultivo`** (otra capa del mapa, sin edificios ni pilas; zonas, reglas 14 y 15), elige su **rotación** (una lista de cultivos y `barbecho`; por defecto, `mijo`) y la **asigna** a un edificio de trabajadores de una zona urbana de dominio `agricultura`, o al campamento. Nada más: ni fechas, ni colonos, ni bancales uno a uno (pilar 2).
2. **El campo anual.** Cada celda de la zona con capa fértil es un bancal. Los genéricos de agricultura **siembran** las celdas vacías cuando abre la ventana de su cultivo (la estación de siembra de `data/`), la celda recorre sus fases con su propio reloj, y los genéricos **cosechan** las celdas maduras. Lo que la celda produce lo decide la física de la celda: la humedad de hidrología, la salud del suelo, la sombra de los árboles y las noches de helada. Un campo en una hondonada sin sol o en grava seca rinde menos o se pierde, y el jugador lo ve.
3. **La plantación perenne.** En una zona cuya rotación es `nopal`, los genéricos **plantan** nopales en una malla (comando `plantar` de vegetación) y después **recogen sus tunas** con el cálculo de recolección. El nopal vive, crece, cubre y fructifica como cualquier planta de vegetación; es la forma de sostener comida en suelo seco con poco trabajo.

Ciclo de un anual, sin decisiones del jugador salvo la zona y la rotación:

1. Llega la estación de siembra y hay celdas **vacías** cultivables: un genérico reserva una, retira de la pila local la **semilla** (comida, regla 6), trabaja `horas_siembra_m2` y la celda pasa a **en crecimiento**.
2. Cada día de juego la celda actualiza su reloj, su viabilidad `v`, su potencial acumulado `R` y su vigor `p` (F1 a F3). Publica su cobertura y lo que pide de agua (F5).
3. Al acabar las fases de crecimiento la celda está **madura** durante `dias_ventana_cosecha`. Un genérico la reserva, cosecha y lleva el grano a la pila (`carga`, como las frutas de recolección). La celda vuelve a **vacía**, con su rastrojo, y la rotación avanza.
4. Si nadie la cosecha en la ventana, el grano se cae: su masa pasa al rastrojo de la celda y de ahí al suelo. Nada desaparece.

## Fantasía del jugador
La del que **prepara el campo y espera la estación**. Con el campamento recién montado, dibuja una zona de mijo sobre el limo junto a la rambla, la asigna al campamento y a los pocos días ve a los colonos recorrer el terreno con la azada y las celdas pasar de gris a verde claro. En verano el campo cubre el suelo, y si la rambla bajó seca ve las celdas más altas amarillear y perder cosecha mientras las bajas siguen verdes. Una helada tardía deja unas celdas negras, no un aviso. Al llegar la cosecha, la pila de comida sube. Un año después ve que el limo, sembrado siempre de cereal sin dejar nada, rinde menos; alterna lenteja y el campo vuelve a rendir. Y en la grava seca, donde el mijo apenas llega, planta una hilera de nopales y cuatro años después los ve cargados de tunas.

Lo que nunca debe sentir: que tiene que decir cuándo sembrar, a quién, o qué bancal; que el juego le avisa de que «la cosecha se perderá» o «el suelo se agota» (principio transversal: se avisa de lo que pasa, no de lo que podría pasar); que el rendimiento sale de bonos y multiplicadores que no se ven en el campo (criterio del usuario: física, no reglas arbitrarias); que la comida o el grano aparecen o desaparecen sin destino (pilar 3).

## Diseño detallado
### Reglas

1. **Qué es cultivos** (P). El sistema del ciclo de lo plantado a propósito. Es **fuente** de `comida` en el sentido de recursos (regla 6a: extraída del mundo por quien dueño del cambio); no crea recursos nuevos. Escribe sobre sí mismo (celdas de cultivo anual), manda comandos (`plantar`, `cosechar`; recursos; suelo) y publica cobertura, demanda de agua y aporte de materia orgánica. No calcula el agua, la salud del suelo ni el tamaño de un nopal: los lee.
2. **Catálogo de cultivos** (`data/`, mods amplían). Cada entrada: ID de texto estable, nombre, **clase** (`anual` | `perenne`) y los datos de las reglas siguientes. MVP, tres entradas (pregunta 1): `mijo` y `lenteja` (anuales), `nopal` (perenne: remite a la especie `nopal` de vegetación). Los demás cultivos de (B: §Catálogo: cebada, trigo, sorgo, centeno, habas, garbanzos, hortalizas, frutales, industriales) son **datos** que se añaden con el mismo esquema cuando haya riego y procesos; ninguno pide lógica nueva salvo el pastoreo y el riego.
   - El requisito de suelo del borrador (mijo «>20 salud», trigo «>50»…) se lee como **fertilidad óptima** `fertilidad_opt`, igual que vegetación leyó «salud > 20» de la herbácea; la mínima es 0 (viabilidad continua, vegetación, pregunta 22). Pregunta 19.
3. **Zona de explotación `cultivo`** (zonas, reglas 14 y 15; propuesta de contenido que zonas dejó a agricultura).
   - **Tipo `cultivo`**, dominio **`agricultura`** (nuevo en `data/`, como `madera`, `recoleccion`, `mineria`). Es otra capa del mapa: no lleva edificios, subzonas ni pilas; no se solapa con otra zona de explotación (zonas, decisión del usuario); sus celdas bajo un edificio o una pila no cuentan. Los «bancales» del borrador son las **celdas cultivables** de la zona (regla 4); no hay subzona de bancales.
   - **Asignación a mano** a uno o varios edificios de trabajadores de zonas urbanas de dominio `agricultura`, o al campamento (el botón del campamento ofrece también `cultivo`: propuesta a zonas y a recolección, pregunta 13). Sin asignar, no se trabaja. Sin edificio específico: el edificio de trabajadores genérico (`edificios`) de una zona urbana de dominio `agricultura` da el aforo; los **genéricos** (agricultores) hacen las tareas de la zona (regla 5).
   - **Rotación de la zona** (P; B: §Rotación de Cultivos «panel de zona … repetir»): una **lista ordenada** de IDs de cultivo y de `barbecho`, que se repite. Por defecto, `[mijo]` (decisión del usuario, 2026-11-30: rotación por defecto `[mijo]` para que una zona recién dibujada produzca sin configurar). Un perenne solo puede ser la única entrada (validación al editar). Cambiar la rotación no toca las siembras en curso; se aplica a la siguiente siembra de cada celda. Cada celda recuerda en qué posición de la lista va (guardado).
   - **Capacidad** (trabajo, FM4): el menor de `floor(superficie útil / m2_por_trabajador[cultivo])` y el número de celdas con tarea pendiente (sembrar o cosechar). Valor propuesto `m2_por_trabajador[cultivo]` = 400.
   - **Sin restricción física propia** (principio transversal): se puede dibujar sobre cualquier cosa; lo que no se pueda hacer allí lo dice la física (regla 4).
4. **Celda cultivable** (P). Una celda de la zona es **elegible para sembrar** si: tiene **capa fértil** (suelo, regla 5), no tiene agua visible (Con agua o Inundado), no está bajo un edificio o una pila, está **libre** en el sentido de vegetación (su regla 18: sin planta cuyo tronco esté en la celda) y no la tiene reservada otro colono. Una celda sin capa fértil o con agua no se siembra: el trabajo espera o la salta (no se pierde). Un campo sobre grava sin suelo no es un campo.
5. **Tareas del anual** (P; determinista, sin azar). Hay tres (`preparar_surcos`, `sembrar` y `cosechar`; decisión del usuario, 2026-12-31), y un **genérico de agricultura** hace la que toque en la zona asignada a su zona urbana:
   - **`cosechar`**: celdas **maduras**. **`sembrar`**: celdas **vacías** elegibles con el cultivo de su rotación en **ventana de siembra** (regla 7) y con **semilla disponible** (regla 6).
   - **`preparar_surcos`** (decisión del usuario, 2026-12-31): antes de sembrar, en las zonas que el jugador marca con surcos. Los colonos los abren en paralelo y **se les ve hacerlo**; nunca aparecen solos.
   - **Prioridad: cosechar antes que sembrar**, porque el grano maduro se pierde al acabar su ventana (pregunta 17). Entre celdas de la misma tarea, el genérico elige la que **minimiza la distancia en línea recta a su pila local**; si empatan, la de menor identificador (como recolección, regla 6). Una celda la atiende **un colono a la vez** (reserva); se libera al terminar, al cancelarse o si deja de ser elegible. El trabajo hecho se conserva en la reserva si se interrumpe (el colono se va a comer, anochece).
   - **Trabajo:** `horas_siembra_m2` (incluye el labrado) y `horas_cosecha_m2` (incluye la trilla), por m² de celda, a eficiencia `ef` de `colonos/trabajo` (F7). Abrir surcos cuesta aparte, `furrow_hours_per_m2` (valor por fijar; decisión del usuario, 2026-12-31). El viaje (a la pila y de vuelta) cuenta como horas del puesto (recolección, regla 7). Un genérico sin tarea posible pasa a **ocio**, sin desasignarse (recolección, regla 10).
   - Categoría de habilidad **`agricultura`**, atributo principal Cabeza (atributos y habilidades, regla 1; cambio admin 2026-12-17), secundario Manos (P). La habilidad **acelera el trabajo**, no multiplica la cosecha (B: «Factor_trabajador» sustituido; pregunta 9): la cosecha la decide la celda.
6. **Semilla = comida** (P; pilar 3). Sembrar **consume** `semilla_kg_m2 × área` kg de `comida` de la pila local de la zona urbana del trabajador (o la del campamento), reservados por almacenamiento antes de salir (como cualquier consumo; almacenamiento, regla 10). No hay recurso «semilla»: la semilla es parte del grano de la cosecha anterior, y el grano es el alimento. Así la semilla compite con el hambre por el mismo stock, sin regla propia (pregunta 4). Sin comida libre en la pila no se siembra esa celda (estado del proceso «sin semilla»: es el estado de ahora, no una predicción). **El nopal plantado no consume nada** (vegetación, regla 17: plantar no gasta recursos); la penca de la que salió es un trozo de otro nopal que no se daña. Cuesta solo `horas_plantar_planta` (pregunta 5).
7. **Estación de siembra** (P; B: §Ciclo Agrícola Estacional, §Catálogo «Estación»). Cada cultivo declara `estaciones_siembra` (MVP: `mijo` y `lenteja` en `primavera`; `nopal` en `primavera`). Los genéricos **solo siembran en esa ventana**, que es el calendario de los labradores (la tradición): el juego no impide a nadie sembrar fuera de ella, simplemente los colonos no lo hacen. Lo que decide si la siembra prospera es **solo la física** (heladas, humedad, calor). Pregunta 6.
8. **Estado y reloj de una celda anual** (P; F2). Una celda tiene: cultivo, posición en la rotación, **reloj** `c` (días naturales desde la siembra), **potencial** `R` (0–1), **vigor** `p` (0–1) y **reserva** (colono, horas hechas). Fases de crecimiento (`data/`, fracciones del ciclo): **emergencia**, **vegetativa**, **floración**, **llenado**; después, **madura** (`dias_ventana_cosecha` días naturales). Las fases no cambian de duración con el estrés: el estrés baja `R` y `p`, no alarga el ciclo (simplificación declarada; el retraso por frío queda para una revisión con clima). El ciclo de un cultivo se expresa en **días naturales** (como las tasas lentas de `partida/tiempo`, regla 4): `mijo` 100 y `lenteja` 120, que son unos 16,4 y 19,7 días de juego.
9. **Cosecha y pérdida** (P; pilar 3, B: «Rendimiento»). Al completar `cosechar`, la celda entrega el rendimiento `Y` (F4) como `comida`, vuelve a **vacía** y deja su rastrojo y su raíz (regla 12). Si la ventana `dias_ventana_cosecha` acaba sin cosechar, o el vigor llega a 0 antes (helada, calor, anegamiento, sed), la celda **se pierde**: el grano que habría dado y la paja pasan al **rastrojo** de la celda y se pudren hacia el suelo (F6); **no es comida** porque nadie lo extrajo. Un campo perdido se ve (celdas negras o amarillas) y no tiene aviso.
10. **Salida de la cosecha** (P; recolección, regla 8). Modo `carga`: el grano nace en la carga del colono y lo lleva a la pila local de su zona urbana con hueco (la de mayor prioridad, y entre iguales la más cercana a la celda), con `carga_max_kg` de transporte. Lo que no cabe al llegar queda como **montón visible** en la celda de la pila más cercana libre (recursos, regla 9; montones siempre visibles). **La cosecha no se detiene por falta de hueco** (a diferencia de recolección: un campo maduro no espera, y detener la cosecha pudriría el grano): el exceso queda en montones que `logistica/transporte` lleva cuando haya hueco; el límite de stock del jugador manda sobre lo que se siembra solo vía la semilla, no vía una parada (decisión del usuario, 2026-11-30: la cosecha no se para por hueco y el exceso queda en montón; pregunta 12). Esta parada la decide el productor según almacenamiento, regla 5.
11. **Perennes: la plantación de nopal** (P). En una zona con rotación `[nopal]`:
    - **`plantar`**: los genéricos plantan nopales en una **malla** de `separacion_m` (≥ la `distancia_min_m` de vegetación, 1,5 m) sobre celdas elegibles según la regla 4 (sin agua, con capa fértil, libres) con el comando `plantar` de vegetación (su regla 17; se aplica en la fase 1 del paso siguiente). Si el comando se rechaza (celda no libre, distancia), se salta. **No mira la viabilidad**: se puede plantar donde morirá, y morirá (vegetación, regla 17). El número de nopales de la zona es el de la malla: la plantación **no se repone** sola (si una planta muere, hay un hueco en la malla y se vuelve a plantar en la siguiente primavera; la primera vez, todos los huecos).
    - **`cosechar`**: la fruta de las plantas de la zona con fruta disponible, con el cálculo de **recolección F1** (fruta madura de una planta) y el trabajo de **F2** (horas por kg), con el comando `cosechar` de vegetación; no daña la planta. Cultivos **no define otra cosecha de fruta**; usa la de recolección (pregunta 18). Mismo modo de salida (`carga`) y misma pila, pero **la cosecha de fruta sí para si ningún local de la zona urbana tiene hueco** (recolección, regla 9): la fruta no recogida ya vuelve al suelo (recolección, decisión 10) y no se pudre nada (decisión del usuario, 2026-11-30, pregunta 23).
    - La planta es de vegetación: su tamaño, vigor, cobertura, consumo de agua y aporte de hojarasca los calcula vegetación; cultivos no suma `c_cult` ni `T_cultivos` por ella.
    - **Una zona de `recoleccion` no puede solaparse con una de `cultivo`** (zonas): la plantación se cosecha desde su propia zona `cultivo`.
12. **Suelo: lo que deja y lo que quita un cultivo anual** (P; suelo, regla 7 y contrato S2, S5; B: §Gestión del Suelo, sustituido por física, pregunta 10). Cultivos publica por celda un **aporte de materia orgánica en kg por celda y paso** por el mismo canal que vegetación (suelo lo lee con un día de retraso), con tres términos (F6):
    - **Laboreo** (negativo): al sembrar, la tierra removida se mineraliza más deprisa: aporte `−laboreo_kg_m2 × área` ese paso.
    - **Raíz** (positivo): al cosechar o perderse la celda, `raiz_kg_m2 × R × p × área` entra de golpe.
    - **Rastrojo** (positivo y lento): la paja y, si la celda se pierde, el grano caído, quedan como biomasa seca de la celda y se pudren con `anios_descomposicion_rastrojo` (la misma forma que F10 de vegetación): lo que pierde es exactamente el aporte. **El rastrojo no se recoge en el MVP** (no es recurso: pregunta 11).
    - Una **leguminosa** (`fijadora`) multiplica raíz y rastrojo por `factor_aporte_fijadora` (vegetación, global): así actúa en el suelo, sin que suelo lea «presencia» (suelo, S3). Una celda **vacía** (barbecho o entre ciclos) la ocupa la herbácea de vegetación (cubre, aporta y se agosta); **suelo desnudo** mineraliza más (suelo, `k_desnudo`): dejar un campo pelado entre cultivos lo empobrece, como en la realidad.
    - **Los bonos del borrador** (−5 salud por ciclo de monocultivo, +8 por rotación óptima, +8 por estación de barbecho, historial de cultivos) **no se implementan**: serían reglas arbitrarias sobre un valor que suelo calcula de la materia orgánica. La rotación se nota porque la leguminosa sube la materia orgánica y el cereal desnudo la baja. Es un cambio sobre el borrador que el usuario puede revertir (pregunta 10).
13. **Agua** (P; vegetación, regla 24 y F9; hidrología, F3 y regla 12). Cada celda con cultivo **pide agua**: `T_cultivos` (F5), que vegetación suma a su `T_plantas` (un solo valor por celda) e hidrología recorta con su tope. La planta **siente** la humedad con la misma `H_ef` de vegetación (F1) con `alcance_raiz_m` del cultivo y su `tau_humedad_dias`. **Secano en el MVP:** cultivos no riega ni extrae agua. Cuando `agua/riego` exista subirá `H` con el aporte de hidrología y cultivos lo notará sin cambios (sin predicciones: tampoco avisa de que falta riego). Una celda con agua visible no se siembra y, si ya tiene cultivo, sufre el daño por anegamiento (F3).
14. **Cobertura** (P; vegetación, regla 19 y F7; clima, regla 11). Cultivos publica `c_cult` por celda (F5), que vegetación une a las copas y la herbácea: **el campo verde cuenta y el segado no** (decisión del usuario, 2026-11-26): `c_cult` es 0 en una celda vacía y en una celda con agua visible. Pasa por el mismo camino que `T_cultivos`.
15. **Clima: heladas y calor** (P; clima, regla 9 y 14; momento de referencia del clima: «qué le hace la helada a un cultivo es de cultivos»). Cada fase tiene su **temperatura letal** (helada) y cada cultivo su calor máximo; sobre la foto del microclima del día (`T_min_loc`, `T_max_loc`) restan vigor (F3). La **floración es la fase más sensible**: una helada tardía de primavera quema el campo de un llano desnudo y no el de la ladera arbolada. No hay evento de helada con nombre ni aviso (clima, regla 9).
16. **Luz** (P; vegetación, F3). La sombra de las plantas más altas que el cultivo (copas de árboles y arbustos) reduce `f_luz` con la `tolerancia_sombra` del cultivo, con la misma fórmula de vegetación. Un campo bajo chopos rinde menos: condiciones, no órdenes.
17. **Estaciones** (B: §Efectos de cada estación). Los cuatro efectos de la tabla del borrador (primavera: máximo, heladas tardías; verano: sequía; otoño: hongos; invierno: heladas) **salen de lo que ya simulan clima, hidrología y vegetación**; cultivos no añade un multiplicador por estación. El único calendario propio son las estaciones de siembra (regla 7). Los hongos de otoño son plagas (fuera del MVP).
18. **Comida sostenida: el requisito de necesidades** (cuantificado en F8 a F10 y `pruebas.md`).
    - **Necesidad** (tiempo observable, opción C, decisión del usuario, 2026-11-30): el consumo es un flujo de actividad × k, con k = `factor_calendario` = 6,0875. 12 colonos × 1,5 kg = 18 kg por día natural = **109,6 kg por día de juego**; **6.574 kg por año natural** (365,25 días; el año de 60 días de juego, y no los 1.080 kg de antes, que eran 6 veces menos que la realidad). La comida inicial pasa a 3.287 kg (540 × k, los mismos 30 días de consumo). La nopalera de arranque, que no escala (el rendimiento del nopal es una tasa lenta), es de **1.200 nopales** (decisión del usuario, 2026-12-30; el cálculo sin pérdidas daba 160 × k = 974, con hambre desde el ~191; con pérdidas, ver recolección F4): (decisión del usuario, 2026-11-30: más nopales de arranque, no un k menor; recolección F4 fija 974).
    - **Con lo propuesto**, una zona de `mijo` sembrada en la primavera del año 1 sembrada los días 1 a 5 madura entre los días ~17 y ~22 (F2) y da su primera cosecha antes de que la comida inicial, tras pagar la semilla, se agote hacia el día ~24 (F9; sembrada el día 8 llegaría tarde), y **73.050 m²** (7,3 ha) de mijo en el limo de arranque (salud 20) dan los 6.574 kg del año (F8; 4,7 ha con la salud en 60). Una plantación de **1.590 nopales** (39.750 m², con despensa; cifra de papel) sembrada en el año 1 da fruta desde el verano del año 2 y, adulta, sostiene a 12 colonos contando lo que se estropea y se pierde al secar (F10). El nopal es la ruta barata en suelo seco; el mijo, la ruta rápida en suelo con agua.
    - **No cubre** una población que crece sin ampliar el campo (la superficie escala con el consumo), ni un campo en suelo muy pobre o sin agua (rinde poco o se pierde); eso es el juego.
19. **Ritmo y determinismo** (P; `partida/tiempo`, reglas 4 y 12). Cultivos corre en la fase 3, **después de vegetación** (hidrología → suelo → vegetación → cultivos). Lee la humedad y los estados de hoy, la salud del suelo de hoy y la foto del microclima del día que se cierra; vegetación lee de cultivos `c_cult` y `T_cultivos` del **cierre de ayer** (como hidrología lee la cobertura de ayer). Las tasas lentas (la descomposición del rastrojo, el reloj) se escalan por días naturales (`factor_calendario`); lo que es un evento (una helada del día, el aporte total del paso) no se escala. Los comandos (`plantar`, `cosechar`, entradas de `comida`, consumo de semilla) se emiten en el paso *k* y se aplican en la fase 1 del paso *k* + 1. **Sin azar**: no usa números aleatorios; el estado es función del inicio, las órdenes y lo que lee; mismo resultado a cualquier velocidad.
20. **Avisos y estados** (principio transversal). Cultivos **no tiene avisos propios**. Publica estado: por zona, cuántas celdas hay vacías, en cada fase o maduras, y el estado del proceso («sin semilla», «nada que hacer», «fuera de ventana»). El hambre y el frío ya tienen su aviso crítico en necesidades. **Nunca** dice «se perderá la cosecha», «no habrá comida» ni «es buen día para sembrar». Marcas en el mapa: solo las de la herramienta de zonas y las de la obra en curso (criterio del usuario).
21. **Lo que el jugador no puede hacer:** mandar sembrar o cosechar «ya», elegir qué celda o a qué colono, mover o crear comida a mano, cambiar el tiempo. Actúa con zonas, rotación, asignación, límites de stock (de la semilla) y las condiciones (agua, terreno, árboles). La asignación de colonos concretos es opcional y sale de zonas y trabajo (pilar 2 revisado).

### Estados y transiciones
Una **celda anual** tiene estos estados (derivados del reloj y de las órdenes; se guardan cultivo, reloj, `R`, `p`, rastrojo y reserva):

| Estado | Condición | Pasa a |
|---|---|---|
| Vacía | Sin cultivo (barbecho, entre ciclos, o perdida/cosechada con su rastrojo) | En crecimiento (`emergencia`) al completarse `sembrar` |
| En crecimiento | `0 ≤ c < dias_ciclo`: emergencia, vegetativa, floración, llenado según el reloj | Madura cuando `c ≥ dias_ciclo`; Vacía (perdida) si `p` llega a 0 |
| Madura | `dias_ciclo ≤ c < dias_ciclo + dias_ventana_cosecha` y `p > 0` | Vacía al completarse `cosechar` (cosechada) o al acabar la ventana (perdida) o si `p` llega a 0 |

Al pasar a Vacía la celda hace avanzar su posición en la rotación. Una celda con `barbecho` en su rotación se queda en Vacía hasta el siguiente cultivo (una estación de siembra completa como mínimo). **Estados de la zona de explotación `cultivo`** (los deriva zonas): *Sin asignar*, *Sin aforo*, *Capacidad 0*, *Detenido por el productor* con motivo («sin semilla», «nada que hacer», «fuera de ventana») u *Operativo*. Solo `sembrar` tiene motivo «sin semilla»: **la cosecha no se detiene** (regla 10).

### Interacción con otros sistemas

| Sistema | Entra a cultivos | Sale de cultivos | Dueño |
|---|---|---|---|
| ecologia/vegetacion | Humedad efectiva y viabilidad (F1 a F3 de vegetación con los parámetros del cultivo), sombra, ET0, plantas con fruta; comandos `plantar` y `cosechar` | Cobertura `c_cult` y demanda `T_cultivos` por celda (cierre de ayer); comandos `plantar` y `cosechar`; «celda con cultivo» (no libre para germinar) | Vegetación (plantas, F1 a F3, F7, F9); cultivos (el estado de la celda anual y sus valores) |
| mundo/suelo | Salud (fertilidad), capa fértil, `MO`, `pH` por celda, de hoy | Aporte de materia orgánica en kg por celda y paso, que puede ser negativo (F6) | Suelo (estado); cultivos (su aporte) |
| agua/hidrologia | Humedad `H` y estado Con agua o Inundado, de hoy | `T_cultivos` (sumado por vegetación en T_plantas) | Hidrología (la humedad y el tope del consumo); cultivos (la demanda) |
| mundo/clima | ET0 de la estación; `T_min_loc` y `T_max_loc` del día (foto del microclima: las de la celda de microclima, de 8 m, en la que está la celda de cultivo, sin interpolar; ADR-0023) | — | Clima |
| produccion/zonas | Tipo de explotación `cultivo`, dominio `agricultura`, aforo, genéricos, reparto, capacidad | Tipo y dominio con sus datos, el contenido de la zona, los estados de proceso | Zonas (capas, aforo, reparto); cultivos (qué es un campo) |
| colonos/trabajo, colonos/atributos-y-habilidades | Horas efectivas y `ef`; genéricos de agricultura | Categoría de habilidad `agricultura` y sus atributos; horas por m² de cada tarea | Trabajo y atributos (eficiencia y práctica); cultivos (el coste de la tarea) |
| produccion/recoleccion | F1 (fruta madura) y F2 (horas por kg) para el nopal | Reutiliza su cálculo; no lo redefine | Recolección (F1 y F2) |
| produccion/recursos-y-materiales, logistica/almacenamiento | Hueco y pilas locales, reservas, montones | Entrada de `comida` (extraída), consumo de `comida` como semilla | Recursos y almacenamiento (reglas); cultivos (cuánto) |
| colonos/necesidades | Consumo de comida (18 kg por día natural para 12 colonos, × k = 109,6 kg por día de juego) | `comida` en pila | Necesidades |
| partida/tiempo | Fecha, estación, `factor_calendario`, fases del paso | — | Tiempo |
| agua/riego (borrador) | — | Nada: riego sube `H` por el aporte de hidrología y cultivos solo lee `H` | Riego |
| agricultura/ganaderia, produccion/procesos-y-subproductos (sin especificación) | Rastrojo como forraje o cama; enmiendas | Más adelante, rastrojo recogible y grano para pienso o harina | Ellos y cultivos, a acordar |
| interfaz/capas-de-informacion | — | Estado de cada celda anual (vacía, fase, madura) para la vista | Cultivos (el dato) |

## Fórmulas

Se formula la respuesta de un cultivo anual a su sitio como la de una planta de vegetación (funciones simples y acotadas, no un modelo fisiológico). Las tasas van por **día natural** y en un paso se aplica Δ = `factor_calendario` (≈ 6,0875 con 15 días por estación; `partida/tiempo`, regla 4). Los ejemplos usan los valores propuestos de «Parámetros», que son análisis propio sin fuente, para calibrar en el soak; los coeficientes de cultivo `kc` siguen el método de FAO-56 (Allen et al., 1998) con valores recordados, pendientes de contrastar con su tabla.

### F1. Viabilidad diaria de una celda anual
`v = adm_sustrato × mín(f_H, f_suelo, f_luz)`, con `f_H` de F2 de vegetación (rango `h_min_pct`–`h_max_pct` y `margen_humedad_pct` del cultivo) sobre `H_ef` de F1 de vegetación (con `alcance_raiz_m` y `tau_humedad_dias` del cultivo); `f_suelo = clamp((F − fert_min) / (fert_opt − fert_min), 0, 1)` con `F` la salud del suelo de hoy; `f_luz = 1 − sombra × (1 − tolerancia_sombra)` con la `sombra` de F3 de vegetación sobre las plantas más altas que el cultivo (altura de cultivo `altura_m`).

**Variables:** las de F1 a F3 de vegetación, con los valores del cultivo (tabla de Parámetros). `adm_sustrato` = 1 si el sustrato de la capa está en `sustratos` del cultivo.
**Rango de salida:** 0 a 1; el peor factor manda (decisión del usuario, vegetación, preguntas 22 y 28). Sin capa fértil, `F` = 0 y `v` = 0. No hay bonificación por encima de 1.
**Ejemplo:** `mijo` en limo de arranque (salud 20; `fertilidad_opt` 30, mín 0) con `H_ef` = 30 (rango 8–50: `f_H` = 1) y sin sombra: `f_suelo` = 20 / 30 = 0,667; `v` = 0,667. En grava (F = 2,5): `v` = 0,083. En un suelo de salud 60: `v` = 1.

### F2. Fase y reloj
`c ← c + Δ` en cada paso desde la siembra. Fase de crecimiento `i` con `fin_i = dias_ciclo × Σ_{j ≤ i} frac_j` (con Σ frac = 1): la fase del paso es la de `c` al **empezar** el paso. `madura` si `dias_ciclo ≤ c < dias_ciclo + dias_ventana_cosecha`; pasada esa ventana, la celda se pierde (regla 9).

**Rango de salida:** una celda cruza una frontera de fase a media paso con error de un paso (≤ 6 días naturales, 1 día de juego); se acepta y el invariante de `partida/tiempo` (regla 4) se cumple por la suma exacta de F3 (la parte de cada fase es proporcional a Δ, y la suma sobre las fases da lo mismo con cualquier velocidad). El primer día de juego es parcial (`partida/tiempo`, regla 3): su Δ es menor.
**Ejemplo:** `mijo` (ciclo 100 días naturales): sembrado el día 8 de juego, madura cuando `c` ≥ 100, es decir 100 / 6,0875 = 16,43 días de juego después: **desde el día 24,4**; la ventana de 30 días naturales (4,93 días de juego) acaba hacia el día 29,4.

### F3. Potencial y vigor
`R ← mín(1, R + peso_i × v × Δ / (frac_i × dias_ciclo))` en la fase de crecimiento `i`; `R` no cambia en `madura`.
`p ← p − dano_estres_dia × (v_estres − v) / v_estres × Δ` si `v < v_estres`; y en el mismo paso: `p ← p − dano_helada_i × [T_min_loc < t_helada_letal_i_c] − dano_calor × [T_max_loc > t_calor_max_c] − dano_anegamiento_dia × Δ × [agua visible en la celda]`; `p ← máx(0, p)`. Si `p` llega a 0, la celda se pierde.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| R | float | 0–1 | — | calculado | Potencial de cosecha acumulado de la celda |
| p | float | 0–1 | — | calculado | Vigor del cultivo (fracción de la siembra que sigue viva); no se recupera |
| `peso_i` | float | 0–1 | — | data/ | Cuánto del rendimiento se decide en la fase `i`; Σ peso = 1 (validación) |
| `frac_i` | float | > 0 | — | data/ | Fracción del ciclo que dura la fase `i`; Σ frac = 1 (validación: divide) |
| `dias_ciclo` | float | 20–400 | días naturales | data/ | Duración de las fases de crecimiento |
| `v_estres`, `dano_estres_dia` | float | 0,05–0,5; 0,001–0,2 | —; 1/día natural | data/ | Como en vegetación F5 |
| `dano_helada_i`, `t_helada_letal_i_c` | float | 0–1; −40–10 | por día de juego; °C | data/ | Pérdida de vigor y umbral de la fase `i` |
| `dano_calor`, `t_calor_max_c` | float | 0–1; 25–60 | por día de juego; °C | data/ | Ídem para el calor |
| `dano_anegamiento_dia` | float | 0–0,2 | 1/día natural | data/ | Pérdida por día natural con agua visible |
| T_min_loc, T_max_loc | float | — | °C | mundo/clima | Mínima y máxima locales del día en la celda de microclima del sitio |

**Rango de salida:** `R` de 0 a 1 (cada fase suma como mucho su peso: con `v` = 1 durante toda la fase, `peso_i`). `p` de 0 a 1, con el recorte a 0 al final. Las heladas y el calor son **eventos** de un día de juego (no se escalan por Δ); la sed y el anegamiento son tasas lentas (sí).
**Ejemplos** (`mijo`, pesos 0,05 / 0,25 / 0,35 / 0,35; fracciones 0,12 / 0,38 / 0,12 / 0,38): en floración (12 días naturales) con `v` = 0,667 y Δ = 6,0875: ΔR = 0,35 × 0,667 × 6,0875 / 12 = **0,118** por paso; a lo largo de la fase, 0,35 × 0,667 = 0,233. Con `v` = 0,667 todo el ciclo, `R` final = 0,667. Una noche de −1 °C en floración (umbral 2 °C, `dano_helada` 0,5): `p` baja de 1 a 0,5; otra noche así la pierde (celda perdida). En la fase vegetativa (umbral 0 °C) la misma noche no hace nada.

### F4. Rendimiento de una celda
`Y = y_max_kg_m2 × R × p × área`, en kg de `comida`.

**Variables:** `y_max_kg_m2` (data/, kg por m² con `v` = 1 y sin daños; `mijo` 0,15, `lenteja` 0,10); `área` la de la celda (→ ADR: resolución de la rejilla).
**Rango de salida:** 0 a `y_max × área`. La **fertilidad ya está en `R`** (por `f_suelo` de F1): no se multiplica dos veces.
**Ejemplo:** `mijo` en limo de arranque (`R` = 0,667, `p` = 1), celda de 16 m² de ejemplo: Y = 0,15 × 0,667 × 16 = **1,6 kg** (0,1 kg/m²). Con una helada en floración (`p` = 0,5): 0,8 kg. Con salud 60: 2,4 kg.

### F5. Cobertura y demanda de agua de una celda
`c_cult = c_fase × p` y `T_cultivos = ET0[e] × kc × c_cult`, con `c_fase` la cobertura de la fase (en `madura`, la de `madura`; en una celda vacía o con agua visible, `c_cult` = 0).

**Variables:** `c_fase` (data/, 0–1, por fase); `kc` (data/, 0–1,5: `mijo` 1,0, `lenteja` 1,1; FAO-56, valor de la etapa media); ET0 de clima.
**Rango de salida:** `c_cult` 0 a 1; `T_cultivos` 0 a ET0 × 1,5, en mm por día natural; hidrología recorta la suma T_plantas con su tope.
**Ejemplo:** verano (ET0 = 7), `mijo` en llenado (`c_fase` 0,8) con `p` = 1: `c_cult` = 0,8; `T_cultivos` = 7 × 1,0 × 0,8 = 5,6 mm por día natural. Con `p` = 0,5, 2,8 mm.

### F6. Aporte de materia orgánica
- **Siembra** (el paso en que se completa `sembrar`): `aporte = −laboreo_kg_m2 × área`.
- **Cosecha o pérdida** (el paso en que la celda pasa a Vacía): `aporte = raiz_kg_m2 × R × p × área × f_fij`; y al rastrojo: `rastrojo += (paja_kg_m2 × R × p × área × f_fij) + grano_caido`, con `grano_caido = Y` si la celda se **perdió** y 0 si se **cosechó** (el grano cosechado es la comida).
- **Cada paso** (rastrojo de la celda, F10 de vegetación): `rastrojo ← rastrojo × e^(−k × Δ)`, con `k = ln(10) / (anios_descomposicion_rastrojo × 365)`; `aporte += rastrojo_antes − rastrojo_despues`.

**Variables:** `laboreo_kg_m2`, `raiz_kg_m2`, `paja_kg_m2` (data/, kg por m², con `R × p` = 1); `f_fij` = `factor_aporte_fijadora` de vegetación si el cultivo es `fijadora`, 1 si no; `anios_descomposicion_rastrojo` (data/, años naturales hasta que queda el 10 %).
**Rango de salida:** aporte de −2 a 10 kg por celda y paso (el rango de suelo, S2 y F3); el laboreo y la raíz son eventos de un paso. **Conservación (pilar 3):** lo que pierde el rastrojo es exactamente lo que recibe el suelo; el grano caído es masa que no salió como comida y acaba en el suelo. Suelo no aplica el aporte en un sitio sin suelo o con agua visible (su regla 7): esa parte no llega.
**Ejemplo** (`mijo`, `paja` 0,2, `raiz` 0,05, `laboreo` 0,03, `R × p` = 0,667, celda de 16 m², `f_fij` = 1, rastrojo a 1 año): siembra −0,48 kg; cosecha: raíz +0,53 kg y rastrojo 2,13 kg, que pierde en el primer paso 2,13 × (1 − e^(−0,0384)) = 0,08 kg. Neto del ciclo (al final): +0,53 + 2,13 − 0,48 = **+2,18 kg por celda**. Una `lenteja` (fijadora, `f_fij` 3) con `paja` 0,10 y `raiz` 0,04 y `R × p` = 0,57: raíz 0,04 × 0,57 × 16 × 3 = 1,09 kg y rastrojo 2,74 kg: **más que el mijo con menos cosecha**, que es la rotación.

### F7. Horas por m² de una tarea
`h_m2 = ( horas_base_m2 / ef + 2 × D / (v × 3600) × kg_m2 / carga_max_kg ) / k`, con k = `factor_calendario` (el trabajo rinde k horas de referencia por hora en el sitio y el fardo lleva k cargas: tiempo observable, opción C, 2026-11-30). Con `horas_base_m2` = `horas_siembra_m2` (tarea `sembrar`, y `kg_m2` = `semilla_kg_m2`) o `horas_cosecha_m2` (tarea `cosechar`, y `kg_m2` = `Y / área`).

**Variables:** `horas_siembra_m2`, `horas_cosecha_m2` (data/, h por m² de colono de referencia: 0,035 y 0,030, incluyen labrado y trilla); `ef` (trabajo); D (m, en línea recta a la pila, regla 5); v (m/s, transporte; ≈ 1,08 en llano de grava); `carga_max_kg` (la carga de una vuelta, `carga_ref_kg` de F1 de `logistica/transporte`: 25 kg con Fuerza 50; el fardo de k cargas de F2 es el que se divide entre k; revisión cruzada C-A2/E-A9, 2026-11-30: antes 20 provisional).
**Rango de salida:** ≥ `horas_base_m2 / (ef × k)`, en horas de tiempo de mundo en el sitio. El viaje es una parte mínima.
**Ejemplo (k = 6,0875):** `mijo` con `ef` = 1, D = 200 m, `kg_m2` de cosecha 0,1: (0,030 + (2 × 200 / (1,08 × 3600)) × (0,1 / 25)) / k = 0,0304 / 6,0875 = **0,00500 h/m²** (0,0304 h de referencia por m²); un colono de 8 h cosecha unos **1.600 m²** por día de juego (≈ 160 kg de grano); sembrar: unos **1.391 m²** por día (0,035 h/m² de referencia).

### F8. Superficie de campo que sostiene la comida (balance sostenido)
`A = consumo_año / (y_neto_m2)`, con `y_neto_m2 = y_max × R̄ × p̄ − semilla_kg_m2` y `consumo_año = consumo_dia × dias_anio × k` (18 × 60 × 6,0875 = 6.574 kg; es 18 × 365,25 días naturales); trabajo anual en el sitio `H_año = A × (h_siembra + h_cosecha) / k` (tiempo observable, 2026-11-30).

**Variables:** `R̄`, `p̄`: medias del campo (≈ `v` medio, con `p̄` cerca de 1 en un año sin daños); `consumo_dia` (necesidades, F6); `dias_anio` = 60.
**Rango de salida:** A > 0; si `y_neto_m2` ≤ 0 el campo no se sostiene a sí mismo (la semilla vale más que la cosecha).
**Ejemplo (valores propuestos, k = 6,0875), 12 colonos:** `mijo` en el limo de arranque (salud 20): `y_neto` = 0,15 × 0,667 − 0,01 = 0,09 kg/m²; **A = 73.050 m²** (7,3 ha; antes 12.000); semilla 730 kg (22 % de los 3.287 kg iniciales); `H_año` = 73.050 × 0,065 / k = **780 h** en el sitio (4.748 h de referencia), 97,5 jornadas de 8 h de las 720 (13,5 %) del año: el esfuerzo en jornadas no cambia. Con la salud del suelo en 60 (`R̄` = 1): `y_neto` = 0,14; A = 46.961 m². `lenteja` sola en el mismo limo (`f_suelo` = 0,571): `y_neto` = 0,1 × 0,571 − 0,008 = 0,049 kg/m²; A = 134.170 m²: **la leguminosa no es el sustento, es el suelo** (se rota con el cereal).
**Margen (E-A2, decisión del usuario 2026-11-30: se acepta y se mide con el soak):** las 7,3 ha dan unos 7.309 kg frente a ~6.616 kg de consumo más la semilla: un margen de **~10 %**. Una helada en floración (`p` = 0,5) quita ~3.650 kg y deja el año por debajo del consumo; `R̄` = 0,667 es una estimación sin verificar. El soak del año 1 incluye heladas en floración y el hueco de los días 31–76; una segunda ventana de siembra solo se añade si el soak la pide.

### F9. Plazo de la primera cosecha y capacidad de cosechar a tiempo
`dia_madurez = dia_siembra + dias_ciclo / factor_calendario`; `T_cosecha = ⌈ A × h_cosecha_m2 / (k × jornada_h × n × ef) ⌉` días de juego, que debe ser ≤ `dias_ventana_cosecha / factor_calendario`; `T_siembra = ⌈ A × h_siembra_m2 / (k × jornada_h × n × ef) ⌉` días de juego (con `h_*_m2` de referencia, k = `factor_calendario`), que debe caber en la ventana de siembra (`estaciones_siembra`, 15 días de juego).

**Variables:** `n` genéricos repartidos a la zona (trabajo, FM5); `jornada_h` de las franjas de trabajo (8 h en el campamento).
**Rango de salida:** `T_cosecha` entero ≥ 1; si supera la ventana, se cosecha solo la parte que cabe: `A_cosechada = (dias_ventana_cosecha / factor_calendario) × k × jornada_h × n × ef / h_cosecha_m2`, y el resto de las celdas se pierde (regla 9).
**Ejemplo (k = 6,0875):** 73.050 m² con el campamento (n = 12, `ef` = 1, 8 h): `T_siembra` = ⌈2.557 / 584,4⌉ = 5 días; `T_cosecha` = ⌈2.192 / 584,4⌉ = 4 días ≤ 4,93 (ventana de 30 días naturales): cabe (los plazos no cambian: la superficie y el rendimiento escalan igual). Sembrado los días 1 a 5 (`T_siembra`), `dia_madurez` = 17,4 a 21,4 (+ 4 días de cosecha): **la primera cosecha llega antes del ~24**, cuando la comida inicial (3.287 − 730 de semilla = 2.557 kg, a 109,6 kg por día de juego) se agota; la comida sin sembrar duraría hasta el 31 (recolección, F4; necesidades). Sembrado el día 8 (`dia_madurez` 24,4) la cosecha llega tras agotarse la comida sembrada (día ~23): sembrar pronto es la consecuencia, sin aviso. La nopalera de arranque (1.200 nopales) **no** tapa ese hueco: su fruta llega solo en su ventana de verano (vegetación, F13; recolección, F4), de modo que entre el día ~24 y el verano el sustento es el mijo; el hueco de los días 31–76 es el de E-A1 y lo mide el soak. Con n = 6 (la zona comparte genéricos con una tala): `A_cosechada` = 4,93 × 6,0875 × 8 × 6 / 0,03 = **48.017 m²** (el 66 %); las celdas sin cosechar se pierden y su grano vuelve al suelo.

### F10. Plantación de nopal que sostiene la comida
`N = ⌈ consumo_año / (comida_kg_adulta × g_medio) ⌉`, con `consumo_año` de F8 (× k) y `g_medio = S / s_madurez` de las plantas en la ventana (recolección, F1: `g_f`); superficie `N × separacion_m²`; trabajo de plantar `N × horas_plantar_planta`; trabajo de cosechar `consumo_año × h_kg` (recolección, F2). El tamaño de una planta de edad `t` (días naturales) con `v` = σ = 1 es `S(t) = 1 − (1 − s_plantula) × e^(−r t)` (vegetación, F6, inversa); fructifica cuando `S ≥ s_fructifica_min`.

**Variables:** `comida_kg_adulta` = 6 kg, `s_fructifica_min` = 0,5, `s_madurez` = 0,9, `s_plantula` = 0,02, `anios_hasta_adulta` = 4 (r = ln(9,8) / 1.460 = 1,563 × 10⁻³ por día natural): de vegetación y recolección (propuestas); `separacion_m`, `horas_plantar_planta` (data/ de cultivos).
**Rango de salida:** N ≥ 0; es un caso de `v` = σ = 1 (techo). Con `v` menor el crecimiento y el techo bajan (vegetación, F6).
**Ejemplo (12 colonos, decisión del usuario del 2026-12-30; cuentas de papel con D = 200 m y sin heladas):** **N = 1.590 nopales** con despensa (2.000 al aire libre), en una malla de 5 m: **39.750 m²** (50.000), contando lo que se estropea y se pierde al secar; frente al mijo, 75.500 m² (80.500). Trabajo al año: 472 h en el sitio (601), mijo 811 h (865). Plantar 1.590 cuesta 1.590 × 0,25 = 398 h de referencia = 65 h en el sitio. El crecimiento de cada planta no cambia: plantados el día 10 del año 1, S = 0,50 hacia el día 81 (≈ 3 kg por planta, ≈ 4.770 kg brutos), 0,74 el año 3 (4,9 kg, ≈ 7.790) y 0,85 el año 4 (5,7 kg, ≈ 9.060); la fórmula de N de arriba no cuenta las pérdidas, y el año en que la plantación sostiene a la colonia contándolas no se ha recalculado. La plantación sostiene a 12 colonos desde el año 4, justo cuando la nopalera de arranque (1.200 nopales) se agota (día ~191): hay que plantarla en el año 1 o 2. **D-A1, corregido el 2026-12-30:** en el MVP el nopal domina: 7.613 m² y 275 h al año frente a 73.050 m² y 780 h de mijo, sin semilla y sin helada de floración; para la nutrición el jugador acaba con una dieta casi de un solo cultivo. Se anota como riesgo y se mide en el soak. **Caveat:** en grava pura (F = 2,5; fertilidad 0–8) `v` = 0,31 y, con `v_pleno` 0,8, `S_pot` = 0,39 < 0,5: **el nopal no fructifica**. Necesita arena o limo.

## Casos límite

- **La celda pierde la capa fértil con un cultivo en curso** (terraformación excava o cubre): `F` = 0, `v` = 0 y `p` baja por sed (F3) hasta que la celda se pierde; su rastrojo y su raíz no llegan al suelo mientras no haya suelo (suelo, regla 7). El cultivo no se «cancela»: lo dice la física.
- **Llega agua (crecida, desborde) a una celda con cultivo:** `c_cult` = 0 ese día y la celda sufre `dano_anegamiento_dia`; si el agua baja a tiempo, sigue. Una celda con agua visible no se siembra ni se cosecha (el trabajo espera, como una obra bajo agua).
- **Se borra la zona o se desasigna con celdas en curso:** las celdas **conservan su estado** (el cultivo es del mundo, no de la zona) y siguen su reloj; nadie las cosecha, así que se pierden en su ventana y su grano vuelve al suelo. Vuelven a ser de la zona si el jugador la dibuja otra vez sobre ellas. Una celda Vacía fuera de zona no se siembra: la herbácea la ocupa.
- **Cambia la rotación con celdas en curso:** no afecta a las que ya tienen cultivo; cada celda toma la siguiente entrada cuando pasa a Vacía. Cambiar de `mijo` a `nopal` sobre un campo con anuales en curso se rechaza hasta que acaben (validación: un perenne exige la zona sin anuales en curso) (decisión del usuario, 2026-11-30: rechazar el cambio a perenne con anuales en curso).
- **La semilla no alcanza a mitad de siembra:** se siembran las celdas que se pueden pagar, en el orden de elección; el resto queda Vacío y *sin semilla*. Si el hambre se come la comida (los colonos y la semilla reservan del mismo stock por el orden de almacenamiento), el campo no se siembra: es una consecuencia, sin aviso ni regla de prioridad propia.
- **Pila sin hueco o zona urbana sin pila:** la cosecha **no se para** (regla 10); el grano queda como montón en la celda de la pila más cercana libre o, sin pila, donde el colono llena la carga. Sin pila no hay semilla: no se siembra.
- **Un montón encima de la celda** (de cualquier recurso): la celda no es elegible para sembrar hasta que se retire (el montón la ocupa).
- **Helada el día de la siembra o de la emergencia:** la física decide (F3). Un mijo sembrado el día 2, con una mínima local de −1 °C, pierde `dano_helada` de emergencia (0,4) y vive con `p` = 0,6.
- **Todo el ciclo en suelo sin capa fértil, grava o `v` = 0:** `R` no avanza, `p` baja por sed (F3) y la celda se pierde sin dar nada; la semilla gastada se queda en el rastrojo.
- **Σ `frac_i` ≠ 1 o Σ `peso_i` ≠ 1, `estaciones_siembra` vacío, un perenne con otro cultivo en la rotación, `dias_ciclo` ≤ 0:** se rechazan al validar los datos (Parámetros).
- **Paso con Δ grande** (alta velocidad) **o primer día parcial:** `R` suma exacta por fase (F2, F3): el resultado es el mismo en cualquier velocidad; el reloj cruza fronteras con error de un paso.
- **`ef` muy bajo** (colono sin experiencia): las horas suben en proporción (F7); si `T_cosecha` supera la ventana (F9), una parte del campo se pierde. Es la consecuencia de plantar más de lo que se puede cosechar.
- **Nopal plantado en grava pura:** vive, crece poco y **no fructifica** (F10: `S_pot` 0,39 < 0,5); no hay fruta y la zona queda *Detenida por el productor* («nada que hacer»). Es el estado del mundo, no un aviso.
- **Plantación sobre árboles o en una malla con hueco:** las celdas con planta o con un tronco a menos de `distancia_min_m` se saltan (el comando se rechaza y no crea nada, vegetación, regla 17).
- **Comida inicial y semilla:** la semilla del primer campo (730 kg para 73.050 m², F8) sale de los 3.287 kg iniciales (540 × k, los mismos 30 días de consumo) y adelanta el hambre del día 31 al ~24 si se siembra todo a la vez (2.557 kg ÷ 109,6 kg por día de juego = 23,3 días) (decisión del usuario, 2026-11-30: sin protección, el jugador decide cuánto siembra).
- **Mod que añade un cultivo:** hereda el esquema y la validación; un cultivo con una fase sin datos se rechaza al arrancar.

## Dependencias

| Sistema | Tipo | Qué usa cultivos | Estado | Contrato |
|---|---|---|---|---|
| mundo/suelo | Fuerte | Salud (fertilidad), capa fértil; publica aporte | Aprobada | Suelo, regla 15 y S2; el aporte puede ser negativo (suelo, regla 7) |
| agua/hidrologia | Fuerte | `H`, agua visible; publica `T_cultivos` (vía vegetación) | Aprobada | Hidrología, regla 12 y F3 |
| ecologia/vegetacion | Fuerte | F1 a F3 (viabilidad), sombra, `plantar`, `cosechar`; `c_cult` y `T_cultivos` | Aprobada | Vegetación, reglas 17, 19 y 24; F7 y F9 |
| mundo/clima | Fuerte | ET0; `T_min_loc` y `T_max_loc` de la celda de microclima del sitio (ADR-0023) | Aprobada | Clima, reglas 9 y 14 |
| produccion/zonas | Fuerte | Tipo `cultivo`, dominio `agricultura`, aforo y reparto | Aprobada | Zonas, reglas 14 y 15; trabajo, FM4 y FM5 |
| colonos/trabajo, colonos/atributos-y-habilidades | Fuerte | Horas efectivas, `ef`; categoría `agricultura` | Aprobadas | Trabajo, FM4 y FM5 (capacidad y reparto); dominio y categoría nuevos (Propuestas 6) |
| produccion/recoleccion | Fuerte | F1 y F2 de fruta; modo de salida `carga` | Aprobada | Recolección, reglas 5 y 8 |
| produccion/recursos-y-materiales, logistica/almacenamiento | Fuerte | `comida`, reservas, pilas y montones | Aprobadas | Reglas 9 y 10 |
| colonos/necesidades | Fuerte | Demanda de comida | Aprobada | Necesidades, F6 y regla 27 |
| partida/tiempo | Fuerte | Fases, `factor_calendario`, orden | Aprobada | Tiempo, reglas 4 y 12 |
| logistica/transporte, colonos/transporte | Débil | Carga (F1, F2), velocidad y acarreo de montones | Aprobadas | F1 y F2 de logística (`carga_ref_kg` 25); velocidad de `colonos/transporte` (≈ 1,08 m/s en llano de grava) |
| agua/riego | Débil | Sube `H` | Aprobada | Ninguno: cultivos solo lee `H` (regla 13) |
| produccion/procesos-y-subproductos | Débil | Rastrojo, compost y ceniza (enmiendas) | Aprobada | Enmiendas: su aplicación a la celda es de suelo (E-A7); tarea «abonar» en zonas `cultivo` (ver procesos y suelo) |
| agricultura/ganaderia, produccion/cocina, ecologia/fauna | Débil | Harina, plagas | Sin especificación | Aplazados (fuera del MVP) |
| construccion/edificios | Débil | Edificio de trabajadores genérico | Aprobada | Sin edificio propio en el MVP |
| interfaz/capas-de-informacion | Débil | Estado de cada celda | Aprobada o en curso | Cultivos da el dato |

## Parámetros (van a data/)

Valores propuestos, análisis propio sin fuente salvo `kc` (FAO-56, recordado). Se calibran con el soak (CA-11d de suelo y vegetación para los coeficientes conjuntos de materia orgánica).

**Globales:**
| Parámetro | Unidad | Rango seguro | Propuesto | Si es muy alto / muy bajo |
|---|---|---|---|---|
| `m2_por_trabajador[cultivo]` | m² | 50–2000 | 400 | Muchos colonos por campo / pocos y se cosecha tarde |
| `superficie_minima_m2[cultivo]` | m² | 4–100 | 16 | Zonas absurdas / imposible dibujar un huerto |
| `dias_anio` | días | — | 60 | Valor de `partida/tiempo`; no se duplica aquí. El consumo anual lo escala k = `factor_calendario` (F8) |

**Por cultivo anual** (`data/cultivos/<id>`):
| Campo | `mijo` | `lenteja` | Rango | Qué se rompe si es muy alto / muy bajo |
|---|---|---|---|---|
| `clase` | anual | anual | anual / perenne | — |
| `sustratos` | arena, limo, arcilla | arena, limo, arcilla | catálogo de suelo | Sin sustratos admite nada |
| `estaciones_siembra` | primavera | primavera | no vacío | Nunca se siembra |
| `dias_ciclo` (naturales) | 100 | 120 | 20–400 | Campo ocupado demasiado / cosecha sin tiempo |
| `dias_ventana_cosecha` (naturales) | 30 | 30 | 5–120 | Pérdida masiva / sin presión de cosechar |
| `frac_i` (emerg., veget., flor., llen.) | 0,12 / 0,38 / 0,12 / 0,38 | 0,12 / 0,38 / 0,15 / 0,35 | Σ = 1 | Validación: divide |
| `peso_i` | 0,05 / 0,25 / 0,35 / 0,35 | 0,05 / 0,20 / 0,40 / 0,35 | Σ = 1 | La fase sensible decide demasiado o nada |
| `h_min_pct`, `h_max_pct`, `margen_humedad_pct` | 8, 50, 10 | 15, 50, 10 | 0–100 | Mijo aguanta erial; lenteja necesita algo más de agua |
| `tau_humedad_dias`, `alcance_raiz_m` | 20, 0 | 20, 0 | 1–365; 0–5 | Memoria de la humedad; 0 = solo su celda |
| `fertilidad_min`, `fertilidad_opt` | 0, 30 | 0, 35 | 0–100 | Requisito del borrador leído como óptima (pregunta 19) |
| `tolerancia_sombra`, `altura_m` | 0,1, 1,5 | 0,2, 0,4 | 0–1; 0,1–3 | Un campo bajo árboles rinde menos |
| `kc` | 1,0 | 1,1 | 0–1,5 | Demanda de agua del campo |
| `c_fase` (emerg., veget., flor., llen., madura) | 0,10 / 0,50 / 0,80 / 0,80 / 0,50 | 0,10 / 0,50 / 0,80 / 0,70 / 0,40 | 0–1 | Cobertura y consumo |
| `t_helada_letal_i_c` (por fase) | 0 / 0 / 2 / 0 | −4 / −5 / −1 / −2 | −40–10 | La floración, la fase más frágil |
| `dano_helada_i` (por fase) | 0,4 / 0,3 / 0,5 / 0,3 | 0,3 / 0,3 / 0,5 / 0,4 | 0–1 | Una helada tardía mata de dos noches |
| `t_calor_max_c`, `dano_calor` | 45, 0,2 | 35, 0,3 | 25–60; 0–1 | Calor letal |
| `dano_anegamiento_dia` | 0,05 | 0,08 | 0–0,2 | Campo inundado |
| `v_estres`, `dano_estres_dia` | 0,15, 0,02 | 0,15, 0,02 | 0,05–0,5; 0,001–0,2 | Sed mata al cultivo |
| `y_max_kg_m2` | 0,15 | 0,10 | 0,01–1 | Cuánta comida da un m² |
| `semilla_kg_m2` | 0,01 | 0,008 | 0,001–0,1 | Coste del grano de siembra |
| `horas_siembra_m2`, `horas_cosecha_m2` | 0,035, 0,030 | 0,035, 0,030 | 0,001–0,5 | Trabajo del campo |
| `horas_abonar_m2` | 0,02 (provisional) | 0,02 | 0,001–0,5 | Tarea `abonar` (E-A7): horas de referencia por m² de celda abonada; se calibra con el soak |
| `paja_kg_m2`, `raiz_kg_m2`, `laboreo_kg_m2` | 0,20, 0,05, 0,03 | 0,10, 0,04, 0,03 | 0–1 | Aporte al suelo |
| `anios_descomposicion_rastrojo` | 1 | 0,5 | 0,1–10 | Cuánto tarda el rastrojo en ser suelo |
| `fijadora` | no | sí | sí / no | Multiplica raíz y rastrojo por `factor_aporte_fijadora` (vegetación) |

**Perenne** (`nopal`): `especie` = `nopal` (vegetación), `estaciones_siembra` = primavera, `separacion_m` = 5 (≥ 1,5; 1–10), `horas_plantar_planta` = 0,25 (0,01–4). Sus condiciones de vida son las de la especie en vegetación.

**Contenido en `data/` sin rango de balance:** el catálogo de cultivos, la lista de fases por cultivo, el dominio `agricultura` y el tipo de explotación `cultivo`.

## Requisitos visuales y sonoros
- **Estado visible en el mundo:** cada celda anual se ve por su fase (color y altura: verde claro al emerger, verde pleno al cubrir, dorado al madurar), el campo cosechado muestra el rastrojo y el campo perdido se ve negro o amarillo. Es greybox mientras no haya arte (art-director); lo que cuenta es que **cada estado se distinga a distancia de cámara**. Un campo con celdas más verdes que otras cuenta su propia historia (agua, sombra, helada).
- **La rejilla nunca se ve** (D37, D45; 2026-12-13): el campo sigue la forma que dibujó el jugador y los cambios de fase entre celdas se funden, sin casillas a la vista; la simulación sigue por celdas. Se comprueba con capturas (`pruebas.md`, CA-34).
- **Nopal:** procedural como el resto de la especie (vegetación, representación); las plantas de una plantación se ven en su malla.
- **Sin marcas fuera de la herramienta** (criterio del usuario): nada de iconos sobre celdas maduras ni de «listo para cosechar».
- **Sonido (mínimo):** azada al sembrar, hoz al cosechar y paso de colonos por el campo, a la distancia de la cámara; sin sonido de aviso. Detalle al sound-designer cuando exista el sistema de audio.

## Requisitos de interfaz
- **Panel de la zona de explotación `cultivo`:** rotación editable (lista de cultivos y `barbecho`), recuento de celdas por estado (vacías, por fase, maduras), asignaciones y estado del proceso («sin semilla», «nada que hacer», «fuera de ventana»).
- **Capa de información «cultivos»:** estado de cada celda. **No muestra** rendimiento esperado, cosecha prevista ni «días hasta la cosecha»: serían predicciones (principio transversal; criterio del usuario). Muestra lo que pasa ahora: fase y, si se quiere, el vigor actual.
- **Sin aviso propio** (regla 20). El hambre y el frío mantienen el suyo.

## Referencias cruzadas
- Vegetación: reglas 17, 18, 19 y 24; F1 a F3, F5, F6, F7, F9 y F10. Suelo: reglas 5, 7, 8 y 15; F2 y F3. Hidrología: reglas 12; F3. Clima: reglas 9 y 14. Zonas: reglas 14 y 15. Trabajo: FM4, FM5. Recolección: reglas 5, 6, 8 y 10; F1, F2, F4 y F4b. Recursos: reglas 9 y 10 (`comida`). Almacenamiento: reglas 4, 5 y 10. Necesidades: F6 y regla 27. Tiempo: reglas 3, 4 y 12. Atributos: regla 8.
- Borrador: `docs/00-vision/borradores/agriculture.md`.

## Pendiente de arquitectura (→ ADR)
- Almacenamiento del estado de las celdas anuales en la rejilla (disperso: solo las celdas con cultivo) y su coste por paso con miles de celdas; resolución de la celda y área real.
- Orden total de comandos con vegetación (`plantar`, `cosechar`) y con almacenamiento (consumo de semilla) en la fase 1.
- Esquema de datos de cultivos y fases (validaciones de Σ frac y Σ peso), cómo un mod de código añade un cultivo por `TheGrass.ModApi` y cómo se registra en el guardado.
- Integración exacta del rastrojo (explícita o solución exacta) y del reloj con Δ variable.
- Guardado: el estado de celda (cultivo, reloj, `R`, `p`, rastrojo, posición en la rotación, reserva) y la rotación de cada zona.
- **Dibujo del campo** (D45): cómo se dibuja el borde con la forma dibujada y cómo se funden los estados de celdas vecinas. Sin decidir.

## Propuestas a especificaciones aprobadas (no se editan aquí; las lleva la sesión principal)
1. **`ecologia/vegetacion`:** (a) leer `c_cult` y `T_cultivos` de cultivos **del cierre de ayer**, y que una celda con un cultivo anual en curso **no sea «libre»** para la herbácea ni para la dispersión (su regla 18); (b) confirmar que el consumo de los cultivos perennes y su cobertura son los de la especie, sin suma de cultivos.
2. **`produccion/zonas`:** dominio `agricultura` y tipo de explotación `cultivo` con `m2_por_trabajador[cultivo]` y `superficie_minima_m2`; contenido = celdas con tarea pendiente; motivos de proceso «sin semilla» y «fuera de ventana»; el botón del campamento ofrece `cultivo` junto a `tala` y `recoleccion`.
3. **`produccion/recoleccion`:** la frontera «la plantación de nopal se cosecha desde su zona `cultivo`, con F1 y F2 de recolección» y el botón del campamento (R27) con la tercera opción.
4. **`produccion/recursos-y-materiales`:** en la fila de `comida`, sustituir «Cultivos y recolección (sin especificar)» por «agricultura/cultivos y recolección», y anotar que la semilla es `comida`.
5. **`interfaz/capas-de-informacion`:** capa «cultivos» (estado de celda).
6. **`colonos/trabajo`:** declarar el dominio `agricultura`, los genéricos agricultores y la categoría `agricultura` para `sembrar` y `cosechar`.
7. **`partida/inicio-y-fin`:** nada obligatorio; si el jugador siembra el día 1, la semilla sale de la comida inicial.
8. **Índices y agregados:** fila de `agricultura/cultivos` en `mapa-de-sistemas.md`, `trazabilidad-borradores.md` (filas de `agriculture.md`), README del subsistema y del índice de `docs/`, registro TR.

## Cobertura del borrador (`agriculture.md`)
| Punto del borrador | Estado | Dónde |
|---|---|---|
| Concepto central: ciclo cerrado, tres tensiones | Incluido en parte; ganado aplazado a `agricultura/ganaderia` | Resumen, reglas 12 y 17 |
| Ciclo estacional (primavera a invierno; zonas «configuradas, colonos siguen el calendario») | Incluido | Visión, reglas 5 y 7 |
| Efectos de cada estación | Incluido por la física existente (sin tabla propia) | Regla 17 |
| Ciclo de cultivo: preparación, siembra, cuidado, cosecha, descanso | Incluido (labrado dentro de siembra; cuidado = escarda y riego, aplazados) | Reglas 5, 9, 12 y 13 |
| Rendimiento = potencial × salud × humedad × temperatura × trabajador × herramienta × plagas | **Sustituido** por el mínimo de factores de vegetación y el potencial acumulado por fases; trabajador y herramienta fuera (pregunta 9) | F1 a F4 |
| Calidad de la cosecha | Aplazado (pregunta 7) | Fuera del MVP |
| Catálogo: cereales, leguminosas, hortalizas, perennes, industriales | MVP: mijo, lenteja, nopal; el resto aplazado como datos | Regla 2, preguntas 1 y 19 |
| Nopal (D23): alimento, procedural | Incluido como plantación perenne; forraje, agua y setos aplazados (ganadería y riego) | Regla 11, F10 |
| Rotación (historial, −5 monocultivo, +8 rotación óptima), barbecho (+8) | **Sustituido** por la física del aporte; la lista de rotación por zona sí se mantiene (pregunta 10) | Reglas 3 y 12, F6 |
| Enmiendas al suelo | Aplazado (comando de suelo, necesita procesos) | Fuera del MVP |
| Irrigación | Aplazado a `agua/riego` | Regla 13 |
| Plagas y enfermedades | Aplazado (pregunta 8) | Fuera del MVP |
| Zona agrícola: bancales, compostaje, almacén de semillas, secado, edificio de trabajadores | Bancales y edificio de trabajadores incluidos; compostaje, secado y almacén de semillas aplazados (la semilla es comida) | Reglas 3 y 6 |
| Granja mixta (corrales, establo, granero) | Aplazado a ganadería, almacenamiento y procesos | — |

## Decisiones del usuario (2026-11-30)
**Decisión del usuario, 2026-11-30: aceptadas todas las recomendadas (1 a 23).** La 23: la fruta del nopal plantado para por falta de hueco, como recolección; los anuales no paran. Donde una línea dice «Aplicada», es la decisión tomada; las «Alternativas» quedan descartadas. Los números siguen siendo los de las referencias «pregunta N» del texto y las columnas «Depende de» de `pruebas.md`.

## Preguntas abiertas
- **Decisión del usuario, 2026-11-30 (cerrada): tarea «abonar» (E-A7/D-A4, revisión cruzada).** El compost y la ceniza salen de la pila local de la zona de cultivo; `horas_abonar_m2` = 0,02 es provisional hasta el soak. La zona `cultivo` tiene una tercera tarea, `abonar`: el colono toma una enmienda (`compost`, `ceniza`) de la pila local de su zona urbana, la lleva a una celda Vacía (o en barbecho) de la zona y envía el comando `AplicarEnmienda` de suelo (regla 8) con la `dosis_ref` de su ficha; horas `horas_abonar_m2` (data/, provisional 0,02 h de referencia por m², a calibrar con el soak; F7 con `kg_m2` = dosis). Se hace cuando hay enmienda en la pila y la celda no tiene cultivo; sin enmienda, la tarea no existe. La política (qué enmienda y dónde) sigue siendo del jugador solo a través de la zona y las prioridades (pilar 2). Alternativa: sacar `compostar` del MVP. Sin esto el mijo en monocultivo da ≈ +0,7 kg netos/año por celda y la salud 60 de F8 es inalcanzable.

- ~~¿Cómo se ve el borde de un campo con la D37?~~ Cerrada el 2026-12-13 (D45, decisión del usuario, opción a): sigue la forma dibujada y los cambios de fase se funden; la simulación no cambia.

Una, aplicada con la recomendada. El modelo de tiempo observable (`partida/tiempo/propuesta-tiempo-observable.md`, opción C, decidida el 2026-11-30) ya está aplicado: superficies y consumo × k (F7 a F10, regla 18); los plazos no cambian.
- **Cerrada (usuario, 2026-11-30): más nopales de arranque, no un k menor.** La nopalera de arranque (160 nopales) se queda corta con el consumo × k (el puente baja de ~191 a ~31 días); se estima que 974 (160 × k) lo mantienen (superado el 2026-12-30: 1.200, con la fruta que se estropea). Lo recalculan `produccion/recoleccion` (F4) y `mundo/generacion-del-mapa`.

La 16 (valores del catálogo) no es pregunta sino **calibración del soak**: los valores propuestos se contrastan y se citan con la fuente al calibrar.

### Decisiones (detalle)

1. **Catálogo del MVP.** Aplicada: `mijo`, `lenteja` (anuales) y `nopal` (plantación). Alternativas: añadir `cebada` y `trigo` ya (más variedad de suelo, más datos y soak); solo `nopal` (el mínimo).
2. **Dónde viven los anuales.** Aplicada: estado de celda propio de cultivos, y el perenne como plantas de vegetación. Alternativa: cada planta de cereal como individuo de vegetación (coste enorme con miles de plantas).
3. **Dominio y tipo.** Aplicada: dominio `agricultura`, tipo `cultivo`, rotación por zona con `[mijo]` por defecto (regla 3). Alternativa: sin cultivo por defecto hasta que el jugador elija.
4. **Semilla.** Aplicada: es `comida` (regla 6). Alternativas: un recurso `semilla` propio; que la siembra no cueste nada (rompe «nada aparece»).
5. **Plantar nopal.** Aplicada: sin recurso, con horas (regla 6). Alternativas: gastar `residuo_vegetal` como penca; un recurso `penca`.
6. **Estaciones de siembra.** Aplicada: dato de cultivo, solo como calendario de los colonos; la física decide si prospera (regla 7). Alternativa: ventana impuesta por el juego.
7. **Calidad.** Aplicada: sin calidad en el MVP. Alternativa: calidad por lote que lea `colonos/nutricion`.
8. **Plagas y hongos.** Aplicada: fuera del MVP (dependen de fauna y biodiversidad), salvo la plaga del nopal (vegetación, regla 30), que llega con las plantas. Alternativa: una plaga emergente simple por monocultivo y humedad.
9. **Trabajador, herramienta y escarda.** Aplicada: la habilidad acelera las horas (no multiplica la cosecha); herramienta y escarda aplazadas. Alternativa: factor de rendimiento por habilidad como en el borrador (afecta a la unificación de `colonos/trabajo`, C13).
10. **Rotación y barbecho sin bonos fijos.** Aplicada: todo sale del aporte de materia orgánica (F6, `factor_aporte_fijadora`, `k_desnudo`). Alternativa: los bonos del borrador (−5, +8, +8) como reglas.
11. **Rastrojo.** Aplicada: se queda en la celda y se pudre. Alternativas: recurso `residuo_vegetal` recogible; forraje cuando exista ganadería.
12. **Cosecha y hueco.** Aplicada: la cosecha no se detiene (exceso en montón visible; regla 10). Alternativa: pararla como recolección.
13. **Campamento.** Aplicada: se le puede asignar una zona `cultivo` (propuesta a zonas y a recolección). Alternativa: solo casetas de agricultura.
14. **Celda con cultivo no libre** para herbácea y dispersión (propuesta a vegetación). Alternativa: que las malas hierbas convivan (y exijan escarda).
15. **Grano como `comida`.** Aplicada: directo, sin molienda; se estropea despacio (recursos, regla 11). Alternativa: grano como recurso separado hasta tener cocina.
16. **Valores del catálogo.** Calibración del soak, no pregunta: todos propuestos sin fuente (análisis propio; `kc` de FAO-56 recordado); calibrar con el soak y citar.
17. **Prioridad de tareas.** Aplicada: cosechar antes que sembrar. Alternativa: por la prioridad de la zona solo.
18. **Cosecha del nopal plantado.** Aplicada: dentro de la zona `cultivo`, con F1 y F2 de recolección. Alternativa: que el jugador dibuje encima una zona `recoleccion` (zonas lo prohíbe: no se solapan).
19. **Requisito de suelo del borrador.** Aplicada: se lee como `fertilidad_opt` (mínima 0). Alternativa: como mínimo (el mijo no crecería con salud < 20, el limo de arranque).
20. **Riego.** Aplicada: aplazado a `agua/riego`; cultivos solo lee `H`. Alternativa: un riego mínimo de cántaro dentro de cultivos (el borrador lo menciona).
21. **Cambio a perenne con anuales en curso** (casos límite). Aplicada: se rechaza hasta que acaben. Alternativa: permitirlo y que las anuales se pierdan.
22. **Semilla de la comida inicial** (casos límite). Aplicada: sin protección, el jugador decide cuánto siembra. Alternativa: reservar una parte de la comida inicial como semilla.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — F10 toma 1.590 plantas tal como salen del papel y se comprueba en el soak]` El cálculo no declara su `g_medio`, y F8 y F10 siguen sin contar el deterioro en la fórmula.
