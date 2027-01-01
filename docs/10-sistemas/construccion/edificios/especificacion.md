---
titulo: Edificios
sistema: construccion/edificios
estado: aprobado
fecha: 2026-12-30
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/00-vision/borradores/zone-system.md
  - docs/10-sistemas/construccion/obras/especificacion.md
  - docs/10-sistemas/produccion/zonas/especificacion.md
  - docs/10-sistemas/produccion/zonas/propuesta-modelo-de-trabajo.md
  - docs/10-sistemas/colonos/necesidades/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md
  - docs/10-sistemas/agua/hidrologia/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
---

# Edificios

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). La despensa es el primer almacén cubierto (regla 2). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen

Un edificio es una estructura cerrada que el jugador coloca dibujando su planta dentro de una zona; el juego genera sus muros, su tejado y su aspecto, y los colonos lo construyen en tres etapas (cimientos, muros, tejado) con el material y las horas que declara su tipo. En el MVP la planta es un **rectángulo** de una sola planta; las reglas se formulan sobre una **huella** (conjunto de celdas) para no cerrar el camino a la planta libre de D8. Su tamaño manda: un **edificio de trabajadores** da `floor(m² / m²_por_plaza)` de **aforo** a su zona urbana (el número total de trabajadores que la zona puede emplear, y su comedor durante la jornada; lo lee `produccion/zonas`), un **edificio de proceso** trae sus propios **puestos de proceso**, que se descuentan de ese aforo, y una vivienda da plazas de vivienda a la colonia (las asigna `colonos/necesidades`: refugio y calor del hogar). Un edificio está siempre en una **zona urbana**; el edificio de trabajadores tiene además un botón «crear zona» que crea una **zona de explotación** asignada a él (modelo de trabajo, decidido por el usuario el 2026-11-27: `produccion/zonas/propuesta-modelo-de-trabajo.md`). Edificios decide **qué** se construye, cuánto cuesta y qué da; obras decide quién y cuándo; zonas decide dónde.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP (planta rectangular)` · Depende de: `construccion/obras (fuerte), produccion/zonas (fuerte), produccion/recursos-y-materiales (fuerte), mundo/terraformacion (fuerte: restricciones del terreno), colonos/necesidades (vivienda), agua/hidrologia (fuerte: el edificio es obstáculo del agua y la lámina lo anega), mundo/generacion-del-mapa (débil: terreno y celda), logistica/caminos y logistica/almacenamiento (débiles: ocupación)` · Pilares: `Pilar 1. El ecosistema es la infraestructura; Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 5. Una comunidad de generaciones; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4, Edificios (D8): «Planta libre dibujada por el jugador; el juego genera muros, tejado y aspecto. El tamaño condiciona la capacidad de trabajo (B: zone-system). Los detalles del editor y de la generación procedural se resuelven en su especificación».
- §4, Zonas y producción: «su función emerge de las subzonas y edificios que contiene».
- §6, Necesidades y trabajo: un colono necesita refugio y calor. Vivienda dentro de edificios por decisión del usuario (2026-11-21).
- §8, Arquitectura (B: lore 7.3, 11.3, 11.4): orgánica, funcional, reparable y modular; primera etapa, refugios de madera, piedra, barro y fibras.
- (B: zone-system §Edificio y §Capacidad de Trabajadores): estructura cerrada generada proceduralmente; tamaño mínimo 4×4 m; `trabajadores = m² / 4`.
- (B: tools §Almacén de herramientas): asset externo del edificio de trabajadores. **Aplazado** a `produccion/herramientas` (fuera del MVP).
- (B: medicine, colonist-mood): hacinamiento. Su efecto es de `colonos/salud` y `colonos/animo`; aquí solo se publica la medida (regla 9).
- Mapa de sistemas, fila 14 y su nota sobre la planta libre: «diseñar los edificios rectangulares sin cerrar el camino a la planta libre (D8)».

## Visión general

Edificios es el dueño de **las estructuras cerradas**: qué tipos hay, qué cuesta cada uno, cómo se valida su colocación, en qué estados vive y qué publica a los demás. Se reduce a seis responsabilidades:

1. **Colocar:** validar la huella (zona, tamaño, ocupación, desnivel) y crear el encargo.
2. **Construir:** partir el encargo en tramos para obras, con sus horas y su material.
3. **Existir:** estados del edificio, su aparición por etapas, su vida (funcional, anegado) y su efecto de obstáculo sobre el agua.
4. **Dar:** aforo (edificio de trabajadores) o puestos de proceso (edificio de proceso) a su zona urbana (zonas), comedor de la jornada (necesidades), plazas de vivienda y sitio de hogar (necesidades), capacidades.
5. **Despejar y deshacer:** cancelar lo empezado, demoler, recuperar material.
6. **Tipos:** el catálogo de `data/`, ampliable por mods.

Lo que **no** es de edificios: quién construye y cuándo (obras), a qué zona pertenece y qué procesos son operativos (zonas), qué se produce dentro (recolección, procesos), a quién se asigna cada plaza (trabajo y necesidades), el terreno (terraformación) ni el agua (hidrología: edificios solo da la cota del obstáculo).

## Fantasía del jugador

El jugador abre la zona, elige «vivienda básica» y arrastra un rectángulo junto al camino. La vista previa dice lo que pasa hoy (cuántas plazas da, qué material y horas pide, si algo lo impide y por qué); confirma. Sin más órdenes, ve llegar el material, los cimientos de piedra, los muros que se levantan de golpe cuando se acaban y, después, el tejado. A la noche siguiente los colonos que dormían al raso entran por la puerta. Para más gente, dibuja una casa más grande: el tamaño es la palanca (pilar 2), no una orden sobre nadie. Un día de crecida ve el agua frenada contra sus muros, rodeando la casa, y a los vecinos de nuevo al raso: el mundo se lo cuenta, sin aviso previo ni predicción (principio transversal).

## Diseño detallado

### Reglas

1. **Qué es un edificio.**
   - Una **huella** es un conjunto de celdas de 4 vecinos; el edificio tiene una huella, un **tipo** (de `data/`, regla 2), una **zona urbana** (la de todas sus celdas; nunca una zona de explotación, que no contiene edificios), un identificador estable de texto y un estado (regla 7).
   - **MVP:** la huella es un **rectángulo alineado con la rejilla**, de una sola planta. La superficie `A` es el área de las celdas de la huella (el «área de la planta interior a ras de suelo» que lee zonas, regla 6). Los muros son delgados y van en el borde de la huella, sin ocupar celdas: un edificio de 4 × 4 m tiene 16 m² (B: zone-system). El perímetro `P` es la longitud del borde exterior de la huella.
   - Todo lo de abajo usa `huella`, `A` y `P`, no «ancho» y «alto», para que la planta libre (D8) sea un cambio de la regla 3 y no de todo el sistema (mapa de sistemas, fila 14; decisión 17).
   - Un edificio **no tiene interior navegable** en el MVP (`colonos/necesidades`, Requisitos visuales): los colonos entran por la puerta y la vista deja de dibujarlos hasta que salen.
   - Sin plantas altas en el MVP. Zonas deja como requisito a edificios lo que cuenta de las plantas altas (su regla 6): hasta que existan, la superficie es la de la única planta.
2. **Tipos de edificio** (`data/tipos_de_edificio`; ID estable de texto; los valores iniciales son propuesta, tabla de Parámetros). Cada tipo declara:
   - su **función**: `trabajadores` (da **aforo** a su zona urbana y es el comedor de la jornada de sus trabajadores), `proceso` (trae `puestos_proceso`, que se descuentan del aforo de su zona urbana; lo declara `produccion/procesos-y-subproductos`), `vivienda` (da plazas de vivienda) u otras que añada un mod;
   - sus **capacidades** (IDs de la lista de zonas, regla 7: `trabajar` para el de trabajadores, `alojar` para la vivienda; las demás las definen los sistemas dueños) y `m2_por_plaza` (aforo, el de zonas F1) o `m2_por_plaza_vivienda`;
   - su **tamaño**: `superficie_min_m2`, `lado_min_m` y `lado_max_m` (regla 3);
   - sus **componentes** de obra (regla 5): para cada uno, su tipo de tramo, su base de cálculo (`perimetro` o `area`), las horas por unidad de base y el material por unidad de base (recurso y cantidad);
   - la `fraccion_material_recuperado` por recurso y la `fraccion_trabajo_demoler` (regla 12);
   - su categoría y atributos de trabajo, a través del tipo de tramo (obras, regla 6).
   - **MVP:** `vivienda_basica` y `edificio_de_trabajadores`, el edificio mínimo de 4 plazas (4 × 4 m = 16 m² = 4 de aforo), que ya es el «edificio de trabajadores» del modelo de trabajo y no un edificio de trabajo genérico. El `aserradero` (función `proceso`, `puestos_proceso` = 2; lo declara `produccion/procesos-y-subproductos`, cambio admin 2026-11-30) es el único edificio de proceso del MVP. La `pantry` (despensa; después del MVP) es el único almacén cubierto: 4 × 6 m, 1,36 m³ de madera y 114 h de referencia (cifras de papel; `logistica/almacenamiento`, regla 2). Los demás almacenes y edificios de proceso (horno, taller) son tipos futuros; la función `proceso` y sus `puestos_proceso` quedan especificadas aquí para que esos tipos no cambien el sistema.
   - La **validación al arrancar** rechaza: un recurso o un tipo de tramo que no existe, un `lado_min_m` > `lado_max_m`, una `superficie_min_m2` imposible con esos lados, `m2_por_plaza` ≤ 0, un componente sin horas ni material, una capacidad no declarada, una fracción fuera de 0–1 y un tipo de función `proceso` sin `puestos_proceso` ≥ 1. Avisa (no rechaza) de un tipo de trabajadores cuya `superficie_min_m2` da 0 de aforo (zonas, Parámetros) y de `histeresis_anegado_m` = 0 (caso 8).
3. **Colocar un edificio** (herramienta de edificios; comando del jugador o de un mod, regla 15).
   - Se elige tipo, se dibuja la huella dentro de **una** zona y, opcionalmente, se orienta la puerta (regla 9). El comando se emite al confirmar.
   - **Se rechaza**, con un error que nombra la celda y la causa, si:
     - alguna celda queda fuera de la zona o a caballo de dos zonas, o sobre suelo sin zona (zonas, regla 6);
     - la huella pisa una subzona (zonas, regla 6), un almacenamiento o un acopio, la huella de un encargo sin terminar (terraformación, regla 11), otro edificio, o un camino, una pasarela bajo su tablero, un muro o una pared de roca (ocupación física: decisión 2);
     - el rectángulo no cumple `superficie_min_m2`, `lado_min_m` o `lado_max_m` de su tipo (decisión 7);
     - el desnivel de la huella supera `desnivel_max_huella_m` (regla 4, decisión 1).
   - **Zonas de explotación:** colocar un edificio nunca se rechaza por una zona de explotación. Las celdas de su huella dejan de contar para ella (superficie útil y trabajo) mientras el edificio esté, y vuelven a contar al demolerlo (decidido por el usuario, 2026-11-27: propuesta del modelo de trabajo, pregunta 11, opción recomendada).
   - **No se valida ni se avisa de:** el agua (con agua en la huella se construye cuando baje: regla 6; criterio del usuario, el juego valida la física, no el estado del agua), la vegetación (se retira: regla 6), los montones (se trasladan: regla 6), la fertilidad ni ningún estado ecológico del sitio. Se puede construir sobre el cauce del río: es orografía (terraformación, regla 11).
   - **Dos comandos que quieren las mismas celdas en el mismo paso:** gana el primero en el orden total de `partida/tiempo` (regla 10); el otro se rechaza sin cambios.
   - Al aplicarse, el edificio nace en estado Proyectado y se crea su encargo de obras, confirmado, con prioridad normal.
4. **Terreno bajo el edificio** (terraformación, regla 11: «no se terraforma bajo un edificio»; decisión 1).
   - El edificio **no cambia la altura del terreno** (la columna de estratos) ni lo marca: se apoya en él. Para el agua sí es obstáculo (regla 10), pero eso no es terreno. Su suelo está a `cota_suelo` = la cota más alta del terreno de la huella. Donde el terreno es más bajo, los cimientos levantan un **zócalo** hasta `cota_suelo` (F3).
   - El desnivel de la huella (cota más alta menos más baja) no puede pasar de `desnivel_max_huella_m`: es un límite físico (un zócalo más alto no se sostiene), como la pendiente máxima de un camino. Dentro del límite no se avisa: el coste ya sube con el desnivel y la vista previa lo muestra (F3). Para allanar antes, el jugador usa terraformación; después, la regla 11 de terraformación impide tocar la huella: para volver a terraformar hay que demoler.
   - La obra de terraformación aprobada **no** se cambia: edificios solo comprueba, al colocar, que la huella no pisa un encargo sin terminar, y terraformación comprueba lo suyo contra la huella de un edificio (su regla 11).
5. **El encargo y sus tramos** (contrato con obras, regla 1). Al aplicarse la colocación, edificios crea un encargo con estos tramos, en este orden mínimo (cada uno depende del anterior):
   1. **Despeje:** un tramo de traslado por cada montón suelto en la huella y una unidad `retirar_planta` por cada planta (regla 6). Sin este paso si no hay nada que despejar.
   2. **Cimientos** (`cimientos_edificio`): horas y material por perímetro y por m³ de zócalo (F3, F4). Área de trabajo: `A`.
   3. **Muros** (`muros_edificio`): horas y material por perímetro. Área de trabajo: `P × franja_trabajo_muro_m`.
   4. **Tejado** (`tejado_edificio`): horas y material por área. Área de trabajo: `A`. Al terminar, el edificio pasa a Terminado (regla 7).
   - Cada tramo con material tiene **una sola unidad que lo consume** (obras, regla 1), la del cambio principal; el despeje no consume material.
   - **Reserva de material** (obras, regla 5; recursos, reglas 7 y 8): edificios reserva el material de **un tramo a la vez**, todo o nada, cuando ese tramo pasa a ser el siguiente de su cadena (sus dependencias terminadas). Si falta, el tramo está *Esperando material* (estado del dueño, obras, Estados) hasta que las existencias libres lo permitan. Entre encargos manda el orden de obras (confirmación y prioridad). No se reserva para tramos que aún esperan a otros: evita acaparar material para obras sin empezar (decisión 13).
   - Las **categorías y atributos** de cada tipo de tramo están en Parámetros; son una propuesta a la tabla de tipos de obras.
   - El efecto de cada tramo (aparece una etapa) lo aplica edificios en la fase 1 del paso siguiente al que termina (obras, regla 8 y Cadencias). El material de cada tramo se consume al terminarlo, por edificios como dueño, sin hacerlo a medias (recursos, regla 6).
6. **Despejar la huella, y el agua** (obras, regla 7; terraformación, reglas 5, 13 y 14; decisiones 11 y 16).
   - **Plantas:** cada planta de la huella se retira con una unidad de trabajo `retirar_planta` en el tramo de despeje, y lo que deja (madera, leña, residuo) nace **en tránsito** y no hace esperar a la unidad siguiente, igual que en terraformación (regla 13; recursos, regla 9, excepción de las plantas retiradas). Las horas por planta son las de terraformación (se leen, no se duplican). Edificios no ofrece sacar el material de un sitio sin retirar la planta.
   - **Montones:** los de la huella se trasladan con un tramo de traslado (obras, regla 5) al almacenamiento o celda libre que fija almacenamiento (su regla 13), y los demás tramos dependen de él (obras, regla 12). Con agua encima, ese tramo espera Bajo agua (terraformación, regla 5). **Despeje celda a celda** (decidido por el usuario, 2026-11-29, E23 (a)): cada traslado y cada `retirar_planta` espera solo por el agua de **su propia celda**; los cimientos esperan a que termine todo el despeje; muros, tejado y demolición esperan por la huella entera y el anillo (viñeta «Agua»).
   - **Agua:** los tramos de edificio esperan Bajo agua (cimientos, muros, tejado, despeje y demolición): la huella entera son sus celdas de trabajo, con los umbrales de obras, regla 7. Los edificios se construyen en seco, así que al terminar cimientos y muros la huella está seca y no hay agua que desplazar (regla 10); el jugador no recibe aviso de que «va a subir el agua» y la colocación nunca se rechaza por el agua. Con cimientos o muros la huella está elevada y su lámina es 0 aunque el agua la rodee: **decidido por el usuario (2026-11-29, E21 (a)):** las celdas de trabajo de los tramos de edificio son la **huella más el anillo** de F7, con los umbrales de obras, regla 7 (la misma regla, medida donde están los colonos), así que el tejado o la demolición no avanzan con el edificio rodeado de agua; **E23 (a):** el despeje espera celda a celda (viñeta «Montones»); cimientos, muros, tejado y demolición, por la huella entera y el anillo.
7. **Estados del edificio y aparición por etapas** (ver Estados). El edificio es **una entidad con etapas visibles**: cada tramo terminado aparece de una vez, entero, en el mundo (obras, «una obra terminada se ve de una vez»): cimientos, muros y tejado. Mientras un tramo está en obra no hay geometría a medias: solo marca de obra, colonos trabajando y material llegado como montón de obra (obras, requisitos visuales). Solo cuenta como **Terminado** cuando el tejado ha terminado.
   - **Funcional** = Terminado y no Anegado (regla 10). Es lo que cuenta para zonas (capacidades, aforo y puestos de proceso), para necesidades (plazas de vivienda y comedor de la jornada) y para el botón «crear zona» (regla 8).
   - Un edificio en obra, Proyectado o Inacabado cuenta para «local o general» de almacenamiento desde que se coloca (zonas, regla 9), pero no da capacidades ni plazas.
8. **Aforo, puestos de proceso, comedor y «crear zona»** (zonas, reglas 6 y 8 y F1; modelo de trabajo, M5 a M8, decidido por el usuario el 2026-11-27).
   - **Edificio de trabajadores.** Edificios publica a zonas, por edificio: su zona urbana, su tipo, su función, su superficie `A` (aritmética exacta: ADR), si está funcional y las capacidades de su tipo. Zonas calcula `aforo = floor(A / m2_por_plaza)` y suma el de todos los edificios de trabajadores funcionales de la zona urbana. El aforo es el número total de trabajadores, genéricos y no genéricos, que la zona puede emplear.
   - **Tamaño mínimo del edificio de trabajadores:** `superficie_min_m2` = 16 y `lado_min_m` = 4 (B: zone-system, 4×4 m = 4 de aforo): es el edificio mínimo de 4 plazas. Ningún tipo de trabajadores declara una `superficie_min_m2` menor que su `m2_por_plaza` (aviso de validación, regla 2).
   - **Edificio de proceso** (función `proceso`). Trae `puestos_proceso` (de `data/`, por tipo; lo declara `produccion/procesos-y-subproductos`). Esos puestos **se descuentan del aforo** de su zona urbana: no lo suben. Sin edificio de trabajadores no hay aforo, así que un edificio de proceso solo no emplea a nadie. Un edificio de proceso es siempre de proceso: no da aforo ni es comedor. **Solo tiene a sus trabajadores específicos** (decidido por el usuario, 2026-11-28, Q1): los genéricos no llenan sus puestos ni los edificios en general; un genérico hace solo la tarea genérica de su dominio en las zonas de explotación (leñador en las de tala, minero en las de extracción…), y los edificios de proceso (aserradero, cabaña de transporte…) solo los ocupan colonos con puesto específico.
   - **Comedor de la jornada.** El edificio de trabajadores es donde comen sus trabajadores durante la jornada (la franja de servicio de mediodía: `colonos/necesidades`, regla 12, excepción del comedor de la jornada). Edificios solo publica su **celda de acceso** y que es comedor; de dónde sale la comida lo decide necesidades (la fuente más cercana al edificio, decisión del usuario sobre la pregunta 9 del modelo). Como no hay interior navegable (regla 1), el comedor no limita cuántos comen a la vez en el MVP.
   - **Botón «crear zona».** La ficha de un edificio de trabajadores **funcional** tiene un botón «crear zona» que crea una **zona de explotación ya asignada a ese edificio** (decisión del usuario). El tipo de explotación es el del **dominio** de su zona urbana (madera: tala; recolección: recolección; minería: extracción…). El botón no está disponible en una zona urbana sin dominio. Aun así, el jugador puede quitar o añadir otros edificios de trabajadores a esa zona después (`produccion/zonas`, regla de asignación). **Cómo se crea** (decidido por el usuario, 2026-11-28, Q9, la recomendada): el botón abre la **herramienta de zonas de explotación** con el tipo y el edificio ya fijados; el jugador dibuja la zona y confirma (un comando). Si el dominio tiene varios tipos de explotación, la herramienta los ofrece. Las celdas que ya están en otra zona de explotación se rechazan, nombrándolas (no hay solape nunca). El botón es un comando de zonas, no de edificios: edificios no es dueño de la zona de explotación.
   - Partir un edificio no gana aforo y ampliarlo sí (F de zonas): la palanca del jugador es el tamaño. El `lado_max_m` (regla 3) impide el edificio único gigante, que por redondeo daría más aforo que varios.
   - **Jornada del edificio** (decisión del usuario O12, 2026-11-28; E20 y J2, 2026-11-29; `colonos/necesidades`, regla 5b; `colonos/trabajo`, regla 35): cada edificio de trabajadores y de proceso **guarda su jornada** (hora de inicio y hora de fin, o inicio y duración: son los mismos datos que `colonos/necesidades`, regla 5b, que los valida y deriva las franjas; edificios no los reinterpreta). **Sin límites:** el jugador la decide libremente (J2); por defecto **09:00 a 18:30** (ajuste del usuario, 2026-11-29: con la comida dentro, 8 h de trabajo; si una jornada no cabe en el día, necesidades recorta el trabajo por el final, nunca el sueño ni las comidas) (el horario por defecto es `jornada_defecto_inicio`/`jornada_defecto_fin` de necesidades, en `data/`; edificios no lo duplica en sus parámetros). El jugador la cambia con el comando `configurar_jornada` desde la ficha del edificio, también en Proyectado e Inacabado; el valor va al guardado (regla 15), se publica a `colonos/trabajo` y desaparece al demoler. **Cuándo rige** (según J3, de trabajo): el cambio rige desde las 00:00 del día siguiente, y quien pasa a un puesto del edificio a las 00:00 estrena ya esa jornada ese mismo día [PREGUNTA: aplicada la recomendada (el cambio de jornada de un edificio rige desde el día siguiente; J3 solo fija el orden del cambio de puesto a las 00:00)]. Una jornada compartida por todas las casetas de una zona urbana (J1) la propone `colonos/trabajo`; el edificio guarda el valor efectivo.
   - Quién ocupa cada plaza y qué hace lo reparte `colonos/trabajo` (automático, con cupos y fijaciones manuales opcionales); edificios no asigna colonos.
   - El **sitio de trabajo** de un puesto de proceso es la celda de acceso del edificio de proceso (regla 9): el colono llega a la puerta, entra y la vista deja de dibujarlo. El de un **genérico** ya no es la puerta del edificio de trabajadores sino su **zona de explotación**: el edificio es su comedor y su base, no su lugar de trabajo.
9. **Vivienda, acceso y hacinamiento** (necesidades, reglas 16, 25 y «A construccion/edificios»).
   - Una vivienda **funcional** publica a `colonos/necesidades`: su identificador, `plazas_vivienda = floor(A / m2_por_plaza_vivienda)` (F2), su **sitio** (la celda de la huella más cercana al centro de la huella; en empate, la de menor identificador) para la mínima local del hogar (clima, F7), y su **celda de acceso**. Necesidades asigna las plazas, una por colono, y no desaloja a nadie.
   - **Cuándo deja de ofrecer plazas:** al terminar su demolición (regla 12) o al quedar Anegada (regla 10). Edificios lo publica a necesidades en el paso en que ocurre; necesidades pasa a los afectados a sin plaza en su paso diario (fase 3: su regla 16). Mientras se demuele, sigue funcionando (obras, regla 10).
   - **Acceso** (decisión 9): la puerta es una celda del borde de la huella y su celda exterior adyacente. Por defecto la fija el juego hacia el camino más cercano a la huella (distancia en línea recta entre centros de celda; sin camino, el lado norte: empate por identificador de celda); el jugador puede elegir el lado al colocarlo. Es parte del diseño de la planta (D8), no una orden sobre colonos. **Qué celda del lado** (decidido por el usuario, 2026-11-29, E22 (a)): la celda del borde del lado elegido **más cercana al camino más cercano** (empate por identificador); si su celda exterior está ocupada (otro edificio, un muro, una pared de roca), **la siguiente libre del mismo lado**; sin ninguna libre se rechaza la colocación nombrando el lado. **No se tapa después:** colocar algo que ocuparía la celda exterior de una puerta se rechaza nombrando la puerta (ocupación física, decisión 2).
   - **Hacinamiento** (decisión 10): en el MVP una vivienda nunca aloja más colonos que sus plazas, así que no se hacina por dentro: lo que falta se vive al raso (necesidades, F2 y F4). Edificios publica además, por vivienda, `A` y las plazas ocupadas (el dato lo da necesidades) para que `colonos/salud` y `colonos/animo` calculen el hacinamiento cuando existan. Edificios no define ningún efecto de enfermedad.
   - **Refugio y calor** son los de necesidades (condición «con plaza»: descanso a tasa completa, calor con `factor_calor_al_raso` = 1). Los materiales no cambian el calor en el MVP (decisión 12).
10. **El edificio y el agua** (hidrología, reglas 14 y 15: «los daños, si los hay, son de construcción»; decisiones 4, 5, 6 y 15).
    - **El edificio altera el agua** (decisión 6, del usuario, 2026-11-27: los muros frenan y desvían el flujo). Es física: un edificio es un bloque sólido. Su huella es **obstáculo para el agua 2D**, con la misma mecánica que un muro de terraformación (hidrología, regla 15 y «entrada cerrada»): no se añade ninguna regla de agua nueva, salvo una diferencia con el muro: el edificio no cambia la infiltración ni la humedad lateral (ver «Infiltración» abajo), y el muro de terraformación sí las frena (hidrología, regla 9). Solo se le comunica a hidrología la **cota de la superficie** de cada celda de la huella, que sube con cada etapa:
      - sin etapas: la del terreno (el edificio en obra no frena nada: no hay geometría a medias);
      - con **cimientos** terminados: `cota_suelo` (la plataforma del zócalo, F3);
      - con **muros** terminados: `cota_suelo + altura_muro_m` (la coronación; `altura_muro_m` de `data/`, del tipo);
      - al demoler, desaparecer o cancelar un Inacabado de modo que se pierdan etapas, las celdas vuelven a la cota del terreno. Un Inacabado conserva la cota de sus etapas terminadas.
    - **Elección y justificación** (celdas «no transitables» o «cota elevada»): se elige la **cota elevada**. (a) Reutiliza lo que hidrología ya sabe hacer con muros y rellenos (coronación, agua desplazada, entrada cerrada); (b) un obstáculo infinito haría que una crecida mayor que el muro quedara «fuera de física»; (c) el desbordamiento sale solo: si el agua exterior supera la coronación, pasa por encima y sigue la gravedad.
    - **Agua que rodea o supera los muros:** mientras la superficie del agua de las celdas vecinas esté por debajo de la coronación, el agua rodea el edificio (se embalsa contra él o se desvía por los lados, siguiendo la gravedad y la orografía); el interior se mantiene seco. Si la supera, el agua pasa por encima de la huella como por una coronación y deja de haber «interior seco». No hay presión ni empuje: el agua nunca daña ni derriba el edificio (decisión 4). **Sin abertura:** la puerta no deja pasar el agua en el MVP (decidido por el usuario, 2026-11-28, Q15).
    - **Lluvia sobre la huella:** cae sobre la coronación y escurre hacia las celdas vecinas más bajas, como sobre cualquier muro; es el «tejado» en el modelo.
    - **Infiltración y humedad lateral:** no cambian por el edificio (el obstáculo es de superficie; el suelo bajo la huella sigue siendo suelo). Hidrología decide si la humedad lateral debe quedar frenada por cimientos y muros (su regla 9 ya la frena en muros de terraformación): se deja como propuesta.
    - **Cuándo cambian las celdas:** las cotas cambian al aplicarse el efecto de cada tramo (cimientos, muros) y al terminar la demolición, siempre en la fase 1 de un paso; hidrología las ve en el mismo paso, antes de sus procesos. Es un requisito técnico del método del agua: **las celdas obstáculo cambian en tiempo de juego**, en cantidad de cientos de edificios, sin recalcular todo el mapa (→ ADR).
    - **Anegado** (decisión 5, ajustada al decidir 6): como el interior está protegido por el muro, medir la lámina media sobre la huella ya no dice nada. Un edificio terminado está **Anegado** cuando el agua **rodea** el edificio hasta la cota de su suelo: `nivel_exterior` (F7), la media sobre el anillo de celdas exteriores adyacentes al perímetro del agua por encima de `cota_suelo` (solo agua, no terreno de ladera: F7), llega a `profundidad_anegado_edificio_m`; deja de estarlo cuando baja de ese valor menos `histeresis_anegado_m`, estrictamente. Se evalúa por paso con la cota de la superficie del agua por celda (hidrología la publica, también bajo pasarelas), como la espera bajo el agua de obras (obras, Cadencias; no el estado diario de hidrología). Es la misma pregunta de siempre («¿el agua está en el suelo del edificio y los colonos no pueden entrar ni salir?») medida donde ocurre: en su entorno, con el muro de por medio. Si el agua supera la coronación, `nivel_exterior` ya es mayor que el umbral y el edificio está Anegado (el interior inundado es un caso particular).
    - **Anegado no daña:** el edificio no se deteriora ni se pierde; solo deja de ser funcional mientras dure (sin plazas de vivienda, sin aforo ni puestos de proceso, sin comedor, sin capacidades: decisión 15). Cuando el agua baja, vuelve a serlo. Sin deterioro en el MVP.
    - Anegado es **estado**, no predicción: no hay aviso de «se anegará» ni margen. El mundo muestra el agua alrededor, o entre los muros; no hay aviso propio de vivienda anegada (necesidades: sin aviso por falta de refugio).
    - **Los edificios no se ponen a salvo solos:** un edificio no sabe que lo van a rodear; el jugador ve el agua frenada por los muros y decide (pilar 2). Colocar un edificio puede cambiar por dónde va el agua y anegar a un vecino: es consecuencia física, sin aviso (principio transversal).
11. **Cancelar un encargo de edificio y obra Inacabada** (decisión 3).
    - Cancelar sigue la regla 8 de obras: sin empezar no deja nada (el material llegado vuelve a donde indica edificios: el almacenamiento con hueco más cercano al sitio del edificio); empezado, lo terminado **no se deshace**.
    - Un edificio cancelado con tramos terminados queda **Inacabado**: lo que se terminó (cimientos, muros) sigue en el mundo, sin función, sin aforo ni plazas y sin capacidades. Sigue ocupando su huella (nadie la pisa) y cuenta como contenido de la zona urbana.
    - Del estado Inacabado se sale de dos maneras, ambas con su coste: **continuar** (el jugador confirma un encargo nuevo con los tramos que faltan; vuelve a Proyectado) o **demoler** (regla 12). Continuar conserva el tipo y la huella: para otro tipo o forma hay que demoler.
    - El material ya consumido de lo terminado no vuelve salvo por demolición (recursos, regla 6).
12. **Demolición** (obras, regla 10; recursos, regla 6 d).
    - Es una obra normal con un tramo `demolicion_edificio`: horas = `fraccion_trabajo_demoler × Σ horas de los tramos terminados` (F6), sin material, área de trabajo `A`, esperando Bajo agua como el resto (regla 6).
    - Mientras dura, el edificio **sigue existiendo y funcionando** con la marca «desmantelando» (obras, regla 10). Al terminar, desaparece entero de una vez.
    - **Recuperación** (pilar 3): al terminar entra como **recuperado**, por recurso, `fraccion_material_recuperado × material consumido de los tramos terminados` (F6). Nace entero como **un solo montón suelto** en la celda libre más cercana al centro de la huella, fuera de ella y fuera de otras obras (recursos, regla 9). Lo no recuperado queda consumido; la parte que no pasó por la obra (material llegado y no usado) vuelve como dice obras, regla 8.
    - **Con colonos dentro:** no hay interior (regla 1): sus ocupantes (vivienda) pasan a sin plaza al terminar la demolición y duermen donde les toque, y el aforo o los puestos de proceso del edificio desaparecen en el mismo paso (zonas, Estados: Aforo; si la zona tiene dominio, el aforo del campamento sube en la misma medida: zonas, regla 16, y `colonos/trabajo`, `aforo_campamento`); los genéricos que sobren de la zona urbana pierden su puesto como cambio forzado, y si el edificio era el comedor de sus trabajadores comen en otro edificio de trabajadores de la zona o, sin él, en la fuente más cercana. Una zona de explotación asignada solo a ese edificio **no se borra**: queda sin zona urbana asignada con aforo (estado, sin aviso de edificios) y puede reasignarse a mano. No hay evacuación que gestionar.
    - Cancelar una demolición: obras, regla 7 (caso de la pasarela): el edificio sigue como estaba, el trabajo hecho se pierde.
    - Terraformación pide demoler antes de terraformar bajo un edificio (su regla 11): sale por esta regla.
13. **Ampliar o reformar** (decisión 8). En el MVP no existe «ampliar»: para un edificio mayor se demuele y se construye otro, o se construye uno nuevo al lado (zonas: partir un edificio pierde aforo por redondeo). Esto coincide con la opción recomendada de la pregunta 18 de la propuesta del modelo de trabajo («el aforo se sube construyendo más»; ampliar llega con la planta libre), que el usuario aceptó. Zonas ya prevé que ampliar un edificio fuera de su zona se rechaza; esa regla se aplicará cuando exista la ampliación.
14. **Lo que el jugador no puede hacer:** elegir qué colonos construyen o viven en un edificio, mover o crear recursos, acelerar una obra, ni forzar que un edificio «sea» de un oficio concreto (pilar 2): un edificio no tiene oficio; la zona urbana sí tiene un **dominio** (`produccion/zonas`) que fija qué hacen sus genéricos. Sí puede: colocar (orientando la puerta al colocarlo), demoler, continuar un Inacabado, cancelar, cambiar la prioridad de su obra (obras, regla 9) y pulsar «crear zona» en un edificio de trabajadores (regla 8). Fijar a mano cupos o colonos en un edificio de proceso es asignación manual **opcional** de zonas y trabajo (sin microgestión obligatoria), no una acción de edificios.
15. **Ritmo y determinismo.**
    - Colocar (con la orientación de la puerta, si el jugador la elige: decisión 9 b; no hay comando de reorientar después), demoler, continuar y cancelar son **comandos** emitidos en el paso *k* y aplicados en la fase 1 del paso *k* + 1, en el orden total de `partida/tiempo`, regla 10. Un comando que ya no es posible al aplicarse se rechaza sin cambios (zonas, regla 11).
    - **Por paso, fase 2:** evaluar Anegado de cada edificio terminado, después de los procesos del agua (hidrología); y la reserva de material del tramo siguiente. **Por evento:** la aparición de cada etapa, el estado de Terminado y las publicaciones a zonas y necesidades. **Sin azar:** ningún sorteo; el aspecto sale del identificador del edificio y de la semilla de partida solo en la presentación (no es estado de simulación).
    - Los empates se resuelven por identificador: edificios, celdas, tramos. Edificios no guarda nada fuera de su estado: tipo, huella, zona, puerta, estado, tramos terminados, material consumido y Anegado van al guardado (`partida/guardado`).
16. **Datos y mods.** Los tipos de edificio, sus componentes y sus tipos de tramo viven en `data/`; un mod de datos añade tipos y un mod de código los coloca con **comandos**, nunca tocando el estado ni la huella (`CLAUDE.md`). Un guardado registra los tipos usados; qué pasa si un mod quita un tipo con edificios es del ADR de guardado y mods (→ ADR).
17. **Planta libre (D8) sin cerrar el camino** (decisión 17: vertical slice, tras el MVP de edificios). Lo que cambia entre el MVP y la planta libre: la regla 3 (la forma de la huella, la contigüidad de 4 vecinos y la validación de esquinas), el cálculo de `P`, del anillo exterior de Anegado y de las áreas de trabajo, y la generación de muros y tejado en la presentación. No cambian: tipos, plazas por superficie, estados, tramos, demolición, obstáculo del agua (por celda de la huella) ni las interfaces con zonas y necesidades. Sin decidir cuándo entra (mapa de sistemas, pregunta 1).

### Estados y transiciones

**Edificio**

| Estado | Pasa a | Cuándo |
|---|---|---|
| (no existe) | Proyectado | Se aplica el comando de colocar (regla 3) |
| Proyectado | Terminado | Termina el tramo de tejado (regla 5): en la fase 1 del paso siguiente se aplica su efecto |
| Proyectado | (no existe) | Se cancela su encargo sin que haya empezado (obras, regla 8): no deja nada |
| Proyectado | Inacabado | Se cancela su encargo ya empezado y alguna etapa está terminada (regla 11) |
| Proyectado | (no existe) | Se cancela con algo empezado pero sin etapa terminada: ver caso límite 9 |
| Inacabado | Proyectado | El jugador confirma el encargo de lo que falta (regla 11) |
| Inacabado, Terminado | Desmantelando | Se aplica el comando de demoler (regla 12). Sigue funcionando si estaba Terminado |
| Desmantelando | Terminado o Inacabado | Se cancela la demolición: vuelve al estado previo (obras, regla 7) |
| Desmantelando | (no existe) | Termina el tramo de demolición: desaparece entero de una vez |
| Terminado (funcional) | Anegado | El nivel exterior (F7) llega a `profundidad_anegado_edificio_m` |
| Anegado | Terminado (funcional) | El nivel exterior baja de `profundidad_anegado_edificio_m` − `histeresis_anegado_m`, estrictamente |

«Anegado» y «Desmantelando» pueden ocurrir a la vez; un edificio Anegado no es funcional, y uno Desmantelando sí lo es si no está Anegado. Proyectado e Inacabado nunca son funcionales.

**Etapas construidas** (lo que ven el jugador y la vista): ninguna → cimientos → muros → tejado, una por tramo terminado, de una vez. Una etapa terminada no se deshace salvo por demolición.

### Interacción con otros sistemas

Todo cambio llega como comando o evento; edificios no escribe en las existencias ni en el terreno.

| Sistema | Entra a edificios | Sale de edificios | Dueño |
|---|---|---|---|
| construccion/obras (aprobada) | Estado de cada tramo, tramo terminado, «Empezado», cancelación, prioridad | Encargo con tramos (horas, material, área y celdas de trabajo, dependencias, efecto), reserva de material, orden de aplicar efectos | Edificios: qué se construye. Obras: quién y cuándo |
| produccion/zonas | Zona urbana de la huella; rechazo si cruza zonas urbanas o pisa subzonas; celdas; comando «crear zona» (zona de explotación asignada al edificio) | Por edificio: zona urbana, tipo, función, `A`, funcional, capacidades, `puestos_proceso` (procesos) y celda de acceso; «hay un edificio colocado» (local o general); celdas bajo el edificio, que no cuentan para zonas de explotación | Zonas: dónde y la zona de explotación. Edificios: forma y función |
| colonos/necesidades | Plazas ocupadas (para hacinamiento); mínima local del hogar (a través de su sitio) | Viviendas funcionales: identificador, plazas, sitio y celda de acceso; cuándo se demuelen o se anegan | Edificios: la vivienda. Necesidades: la asignación |
| produccion/recursos-y-materiales | Existencias libres (para reservar) | Consumo por tramo (declarado por edificios) y material recuperado al demoler | Recursos: existencias. Edificios: cuándo se gasta y recupera |
| mundo/terraformacion | Qué huellas no se pisan (regla 11), reglas de plantas (13) y montones (5) | Huella de cada edificio (donde no se terraforma); plantas de la huella; tramos de demolición | Terraformación: el terreno. Edificios: la huella |
| mundo/generacion-del-mapa | Cota del terreno por celda, tamaño de celda | — | Generación |
| agua/hidrologia | Lámina y cota de la superficie del agua por celda | Cota de superficie de cada celda de la huella (obstáculo: cimientos y muros, regla 10); cambios de esas celdas en tiempo de juego | Hidrología: el agua y su respuesta al obstáculo. Edificios: la forma del obstáculo y lo que el agua hace al edificio (Anegado) |
| logistica/caminos | Dónde hay caminos y pasarelas (ocupación; hacia dónde mirar la puerta) | Huella de edificio (una pasarela no pasa sobre ella) | Caminos |
| logistica/almacenamiento | Hueco de almacenamientos (traslado de montones; destino del material devuelto) | Que un edificio cuenta como contenido «local»; tipos de almacén cubierto (futuro) | Almacenamiento |
| colonos/trabajo (borrador) | Colonos que trabajan una obra de edificio (constructores: propuesta del modelo de trabajo, pregunta 1) | Aforo y puestos de proceso vía zonas; el modificador de eficiencia `f_edificio` de trabajo vale 1 en el MVP (edificios no lo define); sitio de un puesto de proceso (celda de acceso); el de un genérico es su zona de explotación | Trabajo |
| colonos/necesidades | (ver arriba) | Edificio de trabajadores como comedor de la jornada: su celda de acceso | Necesidades: dónde y qué se come |
| interfaz/herramientas-de-trazado | Comandos de colocar (con la puerta orientada), demoler, continuar, cancelar | Validación y causas de rechazo; coste y plazas de la vista previa | Herramientas: el dibujo. Edificios: la validación |
| interfaz/avisos | — | Ningún aviso propio en el MVP | Avisos |
| colonos/salud, colonos/animo (futuros) | — | `A`, plazas y ocupación de cada vivienda (hacinamiento) | Salud y ánimo: el efecto |

## Fórmulas

### F1. Huella, superficie y perímetro

`A = n_celdas_huella × area_celda_m2` · `P = longitud_borde_exterior_m` (rectángulo de *w* × *h* celdas: `P = 2 (w + h) × lado_celda_m`)

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `n_celdas_huella` | entero | ≥ 1 | celdas | calculado | Celdas de la huella |
| `area_celda_m2`, `lado_celda_m` | decimal (exacto: ADR) | > 0 | m², m | ADR del spike R-01/R-04/R-06 | Tamaño de la celda (generación: «todo se expresa en metros») |
| `A` | decimal exacto | > 0 | m² | calculado | Superficie interior (a ras de suelo) |
| `P` | decimal exacto | > 0 | m | calculado | Perímetro del borde exterior |

**Rango de salida:** `A` entre `superficie_min_m2` y `lado_max_m²`. **Ejemplo** (celda de 1 m, supuesto de los ejemplos, sin decidir: ver «Señalado, sin decidir» en Preguntas abiertas): 4 × 4 celdas → `A` = 16 m², `P` = 16 m; 6 × 8 → 48 m² y 28 m.

### F2. Plazas de vivienda

`plazas_vivienda = floor( A / m2_por_plaza_vivienda[t] )` si es una vivienda funcional; 0 si no. (El aforo de un edificio de trabajadores es la F1 de `produccion/zonas`: `floor(A / m2_por_plaza[t])`; los puestos de proceso de un edificio de proceso son un número de `data/` por tipo, no dependen de `A` en el MVP.)

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `A` | decimal exacto | > 0 | m² | F1 | Superficie |
| `m2_por_plaza_vivienda[t]` | decimal exacto | > 0; 3–12 seguro | m²/plaza | data/ | Espacio vital por colono (propuesta: 6) |

**Rango de salida:** entero ≥ 0, sin cota superior salvo `lado_max_m`. Aritmética entera (ADR): la frontera exacta nunca da una plaza menos por coma flotante. **Ejemplo** (6 m²/plaza): 9 m² → 1; 16 → 2; 36 → 6; 72 (6 × 12) → 12, la colonia inicial entera. Con 4 m²/plaza de aforo, 16 m² → 4 y 36 m² → 9 (zonas, F1).

### F3. Zócalo y cimientos

`cota_suelo = max_c cota_terreno(c)` · `desnivel = cota_suelo − min_c cota_terreno(c)` · `V_zocalo = Σ_c ( cota_suelo − cota_terreno(c) ) × area_celda_m2`

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `cota_terreno(c)` | decimal exacto | — | m | generación y terraformación | Altura del terreno en la celda *c* de la huella, al colocar |
| `desnivel` | decimal exacto | 0 – `desnivel_max_huella_m` | m | calculado | Se rechaza al colocar si pasa del máximo |
| `V_zocalo` | decimal exacto | ≥ 0 | m³ | calculado | Volumen que levantan los cimientos bajo el suelo del edificio |

**Rango de salida:** 0 en terreno llano. **Ejemplo** (celda 1 m, 4 × 4, un lado 0,5 m más bajo en 4 celdas): `V_zocalo` = 4 × 0,5 × 1 = 2 m³; `desnivel` = 0,5 m. La cota se mide **al colocar**; si otro encargo cambia el terreno antes de empezar el tramo de cimientos, la regla 11 de terraformación impide pisar la huella, así que no cambia.

### F4. Material y horas de un tramo

`cantidad_r(tramo) = Σ_componentes ( coef_r × base )` · `horas(tramo) = Σ ( horas_por_unidad × base )`, con `base` = `P`, `A` o `V_zocalo` según el componente.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `coef_r` | decimal exacto | ≥ 0 | m³/m, m³/m² o m³/m³ | data/ (tipo de edificio) | Recurso *r* por unidad de base |
| `horas_por_unidad` | decimal exacto | ≥ 0 | h de referencia por unidad | data/ | Trabajo por unidad de base (obras, regla 4) |
| `base` | decimal exacto | ≥ 0 | m, m² o m³ | F1, F3 | `P` (muros, cimientos), `A` (tejado), `V_zocalo` |

**Rango de salida:** ≥ 0. Los pedidos cuadran con F3 de obras (`fracción_llegada`). **Ejemplo** (`edificio_de_trabajadores`, 4 × 4 m, llano, valores de la tabla de Parámetros): cimientos 0,2 × 16 = 3,2 m³ de piedra y 1,5 × 16 = 24 h; muros 0,6 × 16 = 9,6 m³ de tierra, 0,02 × 16 = 0,32 m³ de madera y 3 × 16 = 48 h; tejado 0,04 × 16 = 0,64 m³ de madera y 1 × 16 = 16 h. Total: 88 h, 3,2 m³ de piedra, 9,6 m³ de tierra, 0,96 m³ de madera. Con 4 colonos de eficiencia 1 en el sitio (4 plazas por tramo, obras F1), 22 h de trabajo de referencia por colono, que con k = 6,0875 (obras F2; tiempo observable, 2026-11-30) son 3,61 h en el sitio y 219 pasos de 60 s (60, 119 y 40 por tramo). Las horas de la tabla siguen en cifras reales: k no se aplica aquí, sino en el avance de obras. Con `V_zocalo` = 2 m³ y 0,4 m³ de piedra y 2 h por m³, los cimientos suben a 4,0 m³ y 28 h.

### F5. Plazas de obra de cada tramo

`plazas(tramo) = max(1, ⌊area_trabajo_m2 / m2_por_colono_en_obra⌋)` (obras, F1), con `area_trabajo_m2` = `A` (cimientos y tejado), `P × franja_trabajo_muro_m` (muros) o el área de la huella (demolición).

**Ejemplo** (4 m²/colono): 16 m² → 4 plazas; muros de 16 m de perímetro y franja de 1 m → 16 m² → 4 plazas; un edificio de 3 × 3 (`A` = 9) → 2 plazas en cimientos y tejado.

### F6. Demolición y material recuperado

`horas_demolicion = fraccion_trabajo_demoler[t] × Σ horas(tramos terminados)` (no cuenta el despeje) · `recuperado_r = fraccion_material_recuperado[t, r] × consumido_r(tramos terminados)`

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `fraccion_trabajo_demoler[t]` | decimal exacto | 0–1 | — | data/ | Trabajo de demoler frente al de construir (propuesta: 0,5) |
| `fraccion_material_recuperado[t, r]` | decimal exacto | 0–1 | — | data/ | Lo que se recupera de cada recurso (propuesta: 0,5; piedra 0,8; madera 0,6; tierra 0) |
| `consumido_r` | decimal exacto | ≥ 0 | unidad de *r* | estado de edificios | Material que consumieron los tramos terminados |

**Rango de salida:** `recuperado_r` ≤ `consumido_r`: nunca se recupera lo no gastado (recursos, regla 6 d). **Ejemplo:** un edificio de trabajadores terminado, 88 h y 3,2 / 9,6 / 0,96 m³: demoler cuesta 44 h y devuelve 2,56 m³ de piedra, 0,576 m³ de madera y nada de tierra (la tierra del muro queda consumida: decisión 14; recursos, regla 6). Un Inacabado con solo cimientos: 12 h y 2,56 m³ de piedra.

### F7. Anegado y cota del obstáculo

`cota_obstaculo(c) = cota_terreno(c)` (sin etapas) · `cota_suelo` (con cimientos) · `cota_suelo + altura_muro_m` (con muros), para cada celda *c* de la huella.

`nivel_exterior = ( Σ_{c ∈ anillo} max(0, cota_agua(c) − max(cota_suelo, cota_terreno(c))) ) / n_celdas_anillo` · Anegado si `nivel_exterior ≥ profundidad_anegado_edificio_m`, hasta `nivel_exterior < profundidad_anegado_edificio_m − histeresis_anegado_m`.

Solo cuenta **agua**: en una celda del anillo cuyo terreno está por encima de `cota_suelo` (ladera), cuenta la lámina sobre su terreno, no el terreno; así un edificio en ladera seca nunca está Anegado. El `anillo` son las celdas de 4 vecinos exteriores a la huella y adyacentes a su borde (en una huella rectangular de *w* × *h*, `2 (w + h)` celdas). Una celda del anillo ocupada por otro obstáculo (un edificio vecino, un muro de terraformación o una pared de roca) no cuenta; sin celdas válidas, el edificio no se anega.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `cota_agua(c)` | decimal exacto | ≥ `cota_terreno(c)` | m | hidrología | Cota de la superficie del agua de la celda *c* en el paso (si no hay agua, la del terreno) |
| `cota_suelo` | decimal exacto | — | m | F3 | Suelo del edificio |
| `altura_muro_m` | decimal | 1,5–4 | m | data/ (tipo de edificio) | Altura de la coronación sobre el suelo (propuesta: 2,5) |
| `profundidad_anegado_edificio_m` | decimal | 0,02–1 | m | data/ | Agua sobre el suelo del edificio en su entorno, que lo anega (propuesta: 0,10) |
| `histeresis_anegado_m` | decimal | 0 – umbral | m | data/ | Evita el parpadeo (propuesta: 0,05) |

**Rango de salida:** estado booleano por paso; cota ≥ cota del terreno. **Ejemplo** (4 × 4, anillo de 16 celdas, suelo en 10,0 m): agua a 10,3 m en 2 celdas del anillo y a 9,0 en el resto: nivel = 0,6 / 16 = 0,0375 m → no Anegado; agua a 10,5 m en 4 celdas: 2 / 16 = 0,125 m ≥ 0,10 → Anegado, sale cuando baje de 0,05 m. Una crecida a 13,0 m (por encima de la coronación, 12,5 m) rodea y cubre el edificio: Anegado, y el agua pasa por encima. Si el agua exterior está a 11,0 m en todo el anillo, el edificio está Anegado (1,0 m ≥ 0,10) con el interior seco: el edificio funciona como presa y los colonos no pueden salir. Es la decisión 5 ajustada a la decisión 6.

## Casos límite

1. **Se coloca un edificio de 4 × 4 en una zona de 3 × 8:** se rechaza nombrando las celdas fuera de la zona; no se amplía la zona sola (zonas, regla 6).
2. **El rectángulo cumple la superficie mínima pero un lado es menor que `lado_min_m`** (2 × 8 = 16 m²): se rechaza nombrando el lado; los dos criterios son del tipo.
3. **Frontera de aforo y plazas:** 16 m² con 4 m²/plaza dan un aforo de 4 y 15,9 m² darían 3 (aritmética exacta, ADR). Una vivienda de 9 m² con 6 m²/plaza da 1; de 11,9 m², 1.
4. **Edificio de trabajadores menor que `m2_por_plaza`** (por un mod): aforo 0; los procesos quedan *Sin aforo* (zonas); el validador avisa al arrancar.
4b. **Edificio de proceso sin edificio de trabajadores en su zona urbana:** aforo 0, así que sus `puestos_proceso` no se pueden ocupar (*Sin aforo*); se coloca igual (la física es el único límite).
4c. **Botón «crear zona» en una zona urbana sin dominio, o en un edificio no funcional** (Anegado, Desmantelando sin ser funcional, Proyectado, Inacabado): no está disponible; en una zona urbana sin dominio el edificio de trabajadores da aforo solo a puestos de proceso (propuesta del modelo de trabajo, pregunta 15).
4d. **Se demuele el edificio de trabajadores al que está asignada una zona de explotación:** la zona de explotación no se borra; queda sin zona urbana asignada con aforo hasta que se reasigne (regla 12).
4e. **Se coloca un edificio sobre celdas de una zona de explotación:** se acepta; esas celdas dejan de contar para ella mientras el edificio esté (regla 3).
5. **Huella con agua al colocar:** se acepta; el despeje y los cimientos esperan Bajo agua; no hay aviso previo (principio transversal). Al terminar, las celdas ya están secas: no hay agua que desplazar.
6. **El agua sube con el edificio en obra:** el tramo en ejecución pasa a Bajo agua, conserva su avance, y lo terminado no se deshace; el edificio no es funcional de todos modos. Las etapas ya terminadas (cimientos, muros) sí frenan el agua (regla 10).
7. **Edificio Anegado con colonos viviendo:** necesidades los pasa a sin plaza en su paso diario; al bajar el agua recuperan su plaza con la regla de estabilidad (a quien ya la tenía no se le quita; a la plaza liberada va el colono sin plaza de menor identificador: puede no ser el mismo, regla 16 de necesidades).
8. **Anegado parpadeante** (nivel exterior oscilando en el umbral): la histéresis lo evita; con `histeresis_anegado_m` = 0 el estado puede cambiar cada paso (aviso del validador).
8b. **El agua rodea el edificio sin superarlo:** el agua se embalsa contra los muros o se desvía; el interior sigue seco; Anegado depende solo del nivel exterior sobre `cota_suelo`. Con un valle estrecho y varios edificios en fila, pueden formar una presa de hecho: física, sin aviso.
8c. **El agua supera la coronación:** pasa por encima de la huella, que se comporta como un muro rebasado (hidrología, regla 15); el edificio está Anegado, no se daña y no se derrumba.
8d. **Un edificio nuevo cambia por dónde va el agua y anega a un vecino:** permitido; no se valida ni se avisa (el juego valida la física, no el estado del agua).
8e. **Un edificio cierra una celda de entrada del río:** hidrología, «entrada cerrada» (W9 b): el caudal entra sobre la coronación y sigue la gravedad; edificios no lo impide.
8f. **Un edificio construido en un cauce estrecho:** corta el flujo y lo desvía o lo embalsa aguas arriba hasta desbordar; el agua desplazada nunca se pierde (hidrología, regla 15).
9. **Se cancela el encargo con colonos que ya retiraron una planta pero sin etapa terminada:** ha empezado (obras, regla 8: planta retirada es un efecto irreversible), pero no hay nada construido: el edificio desaparece (no hay Inacabado sin etapa) y la planta no vuelve; es lo de terraformación (su regla 12) y no deja marca.
10. **Se cancela con cimientos terminados** (Inacabado): se conserva la huella; zonas lo cuenta como contenido; no se puede borrar la zona (zonas, regla 4) hasta demolerlo.
11. **Continuar un Inacabado cuando el terreno cambió:** no puede, porque terraformación no pisa la huella (su regla 11). Si falta material, el tramo espera.
12. **Material insuficiente para el tramo siguiente:** *Esperando material*; no se reserva parcialmente; el jugador ve el estado y lo que falta. Sin existencias nunca se levanta nada a medias (pilar 3).
13. **Dos edificios compiten por el mismo material en el mismo paso:** manda el orden de obras (prioridad y confirmación); el segundo espera.
14. **El material llegado a un tramo cuando se demuele o cancela:** vuelve como dice obras (regla 8) al almacenamiento con hueco más cercano al sitio; si no cabe, nace como montón suelto en la celda libre más cercana (recursos, regla 9). Nunca desaparece.
15. **Demolición, tejado o muros con agua en la huella o en el anillo** (E21, 2026-11-29): el tramo espera Bajo agua medida en la huella **más el anillo**, aunque la lámina de la huella sea 0 por estar elevada; el edificio sigue funcionando (si no está Anegado) hasta que termine la demolición.
16. **Se demuele una vivienda con 2 de sus 4 plazas ocupadas:** al terminar, esos 2 colonos pasan a sin plaza; si otra vivienda tiene plaza libre, necesidades se la da en su paso diario (regla 16).
17. **Colocar un edificio sobre un camino, una pasarela o un muro:** se rechaza por ocupación (regla 3). Una pasarela ya trazada no se coloca sobre un edificio (caminos, regla 9): simétrico.
18. **Un edificio sobre el cauce del río:** permitido (orografía). Frena y desvía el agua (regla 10, casos 8e y 8f); el agua puede anegarlo o rebasarlo.
19. **La huella contiene un montón sin celdas libres en todo el mapa:** el montón se queda en su celda y los tramos de la huella esperan, como en terraformación (recursos, regla 9, sin límite de distancia).
20. **Sin ningún colono ni material:** no pasa nada; el encargo lleva la marca «sin colonos» de obras; ningún aviso propio.
21. **Un tipo de edificio cuyo recurso desaparece por un mod:** la validación al arrancar rechaza el dato; con un guardado, lo decide el ADR de guardado y mods.
22. **Guardado con un edificio a medias:** se restauran tipo, huella, puerta, etapas terminadas y material consumido; el estado de obras lo restaura obras (obras, caso 15).
23. **Partida sin colonos (extinción):** las obras se paran con sus marcas; los edificios terminados siguen en pie, sin deterioro.
24. **Pausa y velocidad:** no cambian el resultado (`partida/tiempo`, regla 10): Anegado, reservas y aparición de etapas dependen solo de pasos.
25. **Terreno con desnivel justo en el límite:** `desnivel` = `desnivel_max_huella_m` se acepta; un milímetro más, se rechaza (aritmética exacta).
26. **Zona urbana reducida, o borrada, con un edificio dentro:** se rechaza (zonas, regla 4); los edificios se demuelen primero. Una zona de explotación sí puede reducirse o borrarse con un edificio en sus celdas: no lo contiene.

## Dependencias

| Sistema | Fuerza | Qué se recibe / qué se da | Estado | ¿Contrato en su especificación? |
|---|---|---|---|---|
| construccion/obras | Fuerte | Ejecuta los tramos; edificios da encargo, horas, material y efecto | Aprobada | Sí: edificios aparece como emisor de tramos (reglas 1, 10, 12; Interacción); su fila «sin especificación» y los tipos de tramo de edificio, propuesta |
| produccion/zonas | Fuerte | Zona urbana y no solape; edificios da zona, tipo, función, `A`, funcional, capacidades; tamaño mínimo del de trabajadores; aforo y puestos de proceso; «crear zona» | Aprobada, con el modelo de trabajo ya propagado (zonas urbanas y de explotación, aforo, puestos de proceso, «crear zona», celdas bajo edificios: reglas 6, 8, 14 y F1) | Sí: regla 6, regla 8, regla 14, F1 y Requisitos; su fila de Interacción aún dice «sin especificación» (propuesta) |
| produccion/recursos-y-materiales | Fuerte | Reservas y consumo; edificios declara consumo y recuperación | Aprobada | Sí: reglas 6 a 9; no nombra a edificios como dueño (propuesta) |
| mundo/terraformacion | Fuerte | No se terraforma bajo un edificio; huella de encargos sin terminar; plantas y montones | Aprobada | Sí: regla 11 («lo comprueba edificios») |
| colonos/necesidades | Fuerte para la vivienda | Viviendas con plazas y sitio; da la asignación | Aprobada | Sí: regla 16 y «A construccion/edificios» |
| agua/hidrologia | **Fuerte** (decisión 6) | Cota de superficie del agua por celda; edificios da la cota de obstáculo de su huella (cambia en juego); los daños son de construcción | Aprobada | Parcial: regla 14 y Interacción; el obstáculo-edificio es propuesta (muros de terraformación ya existen, regla 15) |
| mundo/generacion-del-mapa | Débil | Cota del terreno; celda | Aprobada | Sí |
| logistica/caminos | Débil | Ocupación; pasarela no sobre edificio | Aprobada | Sí: regla 9 (pasarela). El camino bajo la huella, propuesta |
| logistica/almacenamiento | Débil | Montones de la huella; tipos de almacén cubierto (futuro) | Aprobada | Sí: regla 13 (traslado) y Dependencias |
| colonos/trabajo | Fuerte (indirecto) | Colonos de las obras y del aforo | Borrador: contrato por completar con el modelo de trabajo | Parcial |
| logistica/transporte | Fuerte (indirecto) | Material y traslado de montones | Sin especificación: contrato provisional (obras, regla 5) | No |
| interfaz/herramientas-de-trazado | Débil | Herramienta de edificios (extensión, orden 25) | Aprobada la base; extensión por diseñar | Sí: «Extensión: canales, zonas y edificios» |
| interfaz/avisos, interfaz/ciclo-de-luz | Débil | Sin avisos propios; marcas de obra | Aprobadas | Sí (avisos: sin emisor; ciclo de luz: reglas 9 y 10) |
| colonos/salud, colonos/animo, produccion/herramientas | Dependen de edificios | Hacinamiento (medida), almacén de herramientas | Sin especificación | No: hay que avisarles al especificarse |

**Dependen de edificios:** `produccion/zonas` (tamaño, función), `colonos/necesidades` (vivienda), `produccion/recoleccion` y `produccion/mineria` (su edificio de trabajadores, ya sin ancla de proceso), `produccion/procesos-y-subproductos` (los puestos de proceso y el edificio como elemento ancla), `colonos/trabajo`, `logistica/transporte` (alojamiento de transportistas), `produccion/herramientas`, `colonos/salud`, `colonos/animo`, `progresion/investigacion` (edificios de investigación). Hay que avisarles al especificarse.

## Parámetros (van a data/)

Casi todo el balance de la construcción de un edificio es de su tipo (`data/tipos_de_edificio`). Valores iniciales propuestos; se calibran con `colonos/trabajo` y con el soak de producción. `tamano_tramo_m`, `horas_retirar_planta`, `profundidad_bajo_agua_min_m`, `histeresis_bajo_agua_m` y `m2_por_colono_en_obra` son de terraformación, hidrología y obras: se leen, no se duplican.

**Parámetros generales**

| Parámetro | Valor inicial | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `desnivel_max_huella_m` | 2,0 | 0,5–4 | Zócalos enormes que cuestan más que el edificio | Cualquier ladera exige terraformar antes | F3, regla 4 |
| `franja_trabajo_muro_m` | 1,0 | 0,5–3 | Los muros admiten demasiados colonos | Un solo colono en muros de un edificio pequeño | F5, obras F1 |
| `altura_muro_m` (por tipo) | 2,5 | 1,5–4 | El edificio es una presa casi imposible de rebasar | El agua lo rebasa con crecidas pequeñas | F7, regla 10 |
| `profundidad_anegado_edificio_m` | 0,10 | 0,02–1 | El edificio nunca se anega | Se anega con un charco | F7 |
| `histeresis_anegado_m` | 0,05 | 0–umbral | El edificio tarda en volver a ser funcional | Parpadea | F7 |

**Tipos de edificio del MVP** (`tipos_de_edificio`, valores iniciales)

| Campo | `edificio_de_trabajadores` | `vivienda_basica` | Rango seguro | Qué se rompe si es muy alto / muy bajo |
|---|---|---|---|---|
| función; capacidades | `trabajadores`; `trabajar` | `vivienda`; `alojar` | — | — |
| `m2_por_plaza` (aforo) / `m2_por_plaza_vivienda` | 4 | 6 | 2–8 / 3–12 | Poco aforo (el tamaño no se nota) / demasiado (se amontona) |
| `superficie_min_m2`; `lado_min_m` | 16; 4 | 9; 3 | 4–36; 2–6 | El primer edificio no se puede pagar / edificios triviales |
| `lado_max_m` | 12 | 12 | 6–20 | Un edificio único da plazas sin límite / el tamaño deja de ser palanca |
| Cimientos, por m de `P` | 1,5 h; 0,2 m³ piedra | igual | — | Construir es instantáneo / imposible al inicio |
| Cimientos, por m³ de zócalo | 2 h; 0,4 m³ piedra | igual | — | Las laderas no cuestan / se vuelven impracticables |
| Muros, por m de `P` | 3 h; 0,6 m³ tierra y 0,02 m³ madera | igual | — | La casa es gratis / no sale la primera |
| Tejado, por m² de `A` | 1 h; 0,04 m³ madera | igual | — | Idem; la madera inicial es escasa |
| `fraccion_trabajo_demoler` | 0,5 | 0,5 | 0,1–1 | Demoler no cuesta / demoler es peor que construir |
| `fraccion_material_recuperado` | piedra 0,8, madera 0,6, tierra 0 | igual | 0–1 | Construir y demoler es un bucle gratis |

**Edificios de proceso** (función `proceso`): un tipo de proceso declara `puestos_proceso` (entero ≥ 1; MVP: `aserradero`, función `proceso`, `puestos_proceso` = 2, fijado por `produccion/procesos-y-subproductos`; cambio admin 2026-11-30), además de tamaño y componentes de obra como los demás. Sus puestos se descuentan del aforo de su zona urbana.

| Campo | `aserradero` | Rango seguro | Qué se rompe si es muy alto / muy bajo |
|---|---|---|---|
| función; capacidades; `puestos_proceso` | `proceso`; las que declare procesos; 2 | — | — |
| `superficie_min_m2`; `lado_min_m` | 24; 4 (mínimo 4 × 6) | 16–48; 3–6 | El primer aserradero no se paga / cabe en una caseta |
| `lado_max_m` | 12 | 6–20 | Se amontonan puestos en un solo edificio / no cabe el patio |
| Cimientos, muros y tejado (por m de `P`, por m³ de zócalo y por m² de `A`) | igual que `edificio_de_trabajadores` | — | Idem esa tabla |
| `fraccion_trabajo_demoler`; `fraccion_material_recuperado` | igual que `edificio_de_trabajadores` | — | Idem esa tabla |

Los puestos no dependen de `A`, así que el tamaño solo cambia el coste y el hueco que ocupa. **Ejemplo** (mínimo 4 × 6 m, llano, celda de 1 m: `A` = 24 m², `P` = 20 m): cimientos 0,2 × 20 = 4 m³ de piedra y 1,5 × 20 = 30 h; muros 0,6 × 20 = 12 m³ de tierra, 0,02 × 20 = 0,4 m³ de madera y 3 × 20 = 60 h; tejado 0,04 × 24 = 0,96 m³ de madera y 1 × 24 = 24 h. Total: 114 h, 4 m³ de piedra, 12 m³ de tierra, 1,36 m³ de madera. Plazas de obra (4 m²/colono): 6 en cimientos, 5 en muros (20 m² de franja) y 6 en tejado; con colonos de eficiencia 1 y k = 6,0875, 5, 12 y 4 h de referencia por colono (0,82, 1,97 y 0,66 h en el sitio) y 209 pasos de 60 s (50, 119 y 40 por tramo). Las horas siguen en cifras reales: k se aplica en el avance de obras. Valores provisionales hasta el soak. `[PREGUNTA: aplicada la recomendada — el aserradero usa los mismos coeficientes de obra que el edificio de trabajadores y un mínimo de 24 m² (4 × 6), mayor que los 16 m² de la caseta porque lleva sierra y pila de trabajo; el usuario puede diferenciar costes tras el soak]`.

Estos tipos requieren que `data/` valide que la tierra del muro es la variante sin suelo (atributos de recursos, regla 4; nombre exacto → ADR de datos).

**Tipos de tramo que añade edificios** (propuesta a la tabla de obras, que la aplica su dueño): `cimientos_edificio` (Construcción; Cuerpo; material: piedra), `muros_edificio` (Construcción; Manos, Cuerpo; material: tierra y madera), `tejado_edificio` (Construcción; Manos, Cuerpo; material: madera), `demolicion_edificio` (Construcción; Cuerpo, Manos; sin material). Los despejes usan `retirar_planta` y `traslado` de obras.

**Oficina** (Cambio admin 2026-12-17, decisión del usuario). Tipo de edificio nuevo del MVP: ofrece un puesto de **organizador** y otro, opcional, de **ayudante** a su zona urbana (`colonos/trabajo`, regla 37) y habilita en ella la asignación automática, los porteadores internos y la palanca de enseñanza. Como mucho una oficina activa por zona urbana; el campamento no la admite. Superficie, materiales y horas de obra van a `data/` y se fijan al hacer su historia.

**Para el modder:** puede añadir tipos de edificio (función, capacidades, tamaños, componentes y fracciones) y ajustar los valores. Un tipo nuevo solo sirve para producir si un proceso lo pide como elemento ancla (zonas, regla 7) y declara `puestos_proceso`; el aforo lo da siempre un edificio de trabajadores. Un mod de código coloca y demuele con los mismos comandos que el jugador.

## Requisitos visuales y sonoros

- **Greybox (de momento):** caja con muros, puerta y tejado, generada desde la huella, el tipo y el identificador del edificio (el aspecto no es estado de simulación). El aspecto sigue lore 11.3: refugios de madera, piedra y barro; orgánico, funcional y reparable, sin decoración mecánica. Lo concreta el art-director; la generación procedural de mallas, el technical-artist (R-03; planta libre aplazada).
- **Etapas:** cada tramo terminado aparece de una vez: cimientos (zócalo y base de muros), muros (todo el perímetro con puerta) y tejado. Mientras un tramo está en obra: marca de obra, colonos trabajando (palas, picos, martillos) y el material llegado como montón de obra (obras, requisitos visuales). Un Inacabado se ve como cimientos o muros sin tejado, sin marca de obra si no hay encargo (no hay marcas persistentes: principio transversal); el estado se lee por la forma, no por un cartel.
- **Desmantelando:** marca de obra «desmantelando» con icono y texto (como la pasarela); el edificio sigue dibujado entero hasta que desaparece de una vez; el material recuperado aparece como un montón.
- **Agua y muros:** el agua se ve frenada y desviada por los muros, y embalsada contra ellos; si los rebasa, pasa por encima del edificio. No se dibuja agua dentro de un muro (como con los muros de terraformación).
- **Anegado:** se lee en el mundo: agua alrededor hasta la cota del suelo (o entre los muros si rebasa), y los colonos ya no entran ni salen. Sin marca de estado ni aviso propio (principio transversal; no es un estado crítico nuevo).
- **Marcas de obra:** sin sombreado; no las tapan el agua, la lluvia ni las nubes; el terreno y los edificios sí (ciclo de luz, reglas 9 y 10; obras, requisitos visuales). Ninguna marca crítica.
- **Colonos:** entran por la puerta y se dejan de dibujar; de noche, la ocupación no tiene luz de ventana en el MVP (el art-director decide si se añade).
- **Lo que necesita la vista por edificio:** tipo, huella, puerta, `cota_suelo` y zócalo, etapas terminadas, estado (Proyectado, Inacabado, Terminado, Desmantelando, Anegado), y la ocupación (viviendas) y plazas.
- **Presupuesto:** cientos de edificios con una malla por etapa y por tipo, instanciada; la técnica es del ADR (→ ADR).
- **Sonido:** trabajo en el sitio por material (madera, piedra, tierra), posicional, sin exigir atención; el derrumbe de una demolición, un solo sonido breve. Lo especifica el sound-designer.

## Requisitos de interfaz

📌 Interfaz: el ux-designer debe especificar la **extensión de edificios** de `interfaz/herramientas-de-trazado` (orden 25) antes de las historias. Lo que pide esta especificación:

- **Herramienta de edificios:** elegir tipo (paleta ordenada por la etiqueta de la zona, de `data/`), dibujar la huella (rectángulo; planta libre después) dentro de una zona urbana, orientar la puerta con un clic opcional, y confirmar. Los cambios se emiten al confirmar (zonas, regla 11).
- **Vista previa:** muestra, como dato y no como predicción: superficie, **aforo** (trabajadores) o **plazas de vivienda** o **puestos de proceso** que daría, material y horas por etapa (F4), el desnivel y el volumen de zócalo (F3), y las celdas inválidas con su causa (regla 3). **Sin avisar del agua** (principio transversal). Las plantas y montones que se retirarán se señalan como el plano de terraformación señala las plantas (regla 13).
- **Ficha del edificio** (clic sin herramienta): tipo, estado, tamaño, etapas terminadas, tramos con material llegado frente al pedido, el motivo de espera, prioridad de su obra, y los botones: demoler, continuar (si Inacabado) y cancelar. Para vivienda, los colonos que viven; para trabajadores, su zona urbana (cuyo panel muestra el aforo y su desglose), el botón **«crear zona»** (regla 8) y las zonas de explotación asignadas a él; para proceso, sus puestos y quién los ocupa. Estados siempre con texto.
- **Demoler:** diálogo que dice qué material se recupera y cuántas horas cuesta (datos de F6).
- **Avisos:** edificios no emite ninguno en el MVP: ni «vivienda anegada» ni «obra parada» (el estado de sus tramos alimenta los de obras y terraformación). Se revisa si el playtest muestra casas olvidadas. 
- **Lista de obras:** los encargos de edificio aparecen en la de obras.
- **No hay:** asignar colonos a un edificio desde la ficha (cupos y fijaciones, opcionales, están en los paneles de zonas: `produccion/zonas`), elegir quién vive dónde, acelerar una obra ni mover material.

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| `construccion/obras` | Reglas 1 (tramo), 3 y F1 (plazas), 5 y F3 (material), 7 (bajo agua), 8 (empezar, cancelar), 9 (prioridad), 10 (demolición), 12 (obras que pisan); Estados y Cadencias | Reglas 3, 5, 6, 11, 12; F4, F5 |
| `produccion/zonas` | Regla 6 (edificios, no solape, superficie), 7 (capacidades y ancla), 8 y F1 (plazas), 9 (local o general), 4 (borrar y reducir); Requisitos que deja a otros sistemas | Reglas 2, 3, 7, 8, 13; F2 |
| `colonos/necesidades` | Regla 16 (plazas de vivienda y hogar), regla 25, F2 y F4 (refugio y calor), «A construccion/edificios» | Reglas 9, 10; F2 |
| `produccion/recursos-y-materiales` | Reglas 6 (consumido, recuperado), 7 y 8 (reservas), 9 (dónde nace lo nuevo, celda libre, plantas retiradas), 4 (variantes de tierra) | Reglas 5, 6, 12; F4, F6 |
| `mundo/terraformacion` | Reglas 11 (no se terraforma bajo un edificio; huella de encargos sin terminar), 5 (montones, acopios), 13 (plantas), 14 (bajo agua), 12 (cancelar) | Reglas 3, 4, 6, 11 |
| `mundo/generacion-del-mapa` | Cota del terreno y resolución de celda (todo en metros) | Reglas 1, 4; F1, F3 |
| `agua/hidrologia` | Regla 14 (inundado y los daños de construcción), regla 15 (muros y coronación), «entrada cerrada» (W9 b), lámina y cota de superficie por celda, `profundidad_visible_min_m` | Regla 10; F7 |
| `logistica/caminos` | Regla 9 (la pasarela no pasa sobre edificios ni acopios); regla 12 | Reglas 3, 12; caso 17 |
| `logistica/almacenamiento` | Reglas 4 y 13 (local, traslado de lo de la huella); Dependencias (almacén cubierto: futuro) | Reglas 6, 7, 11 |
| `interfaz/herramientas-de-trazado` | Extensión «canales, zonas y edificios» (orden 25); reglas 4, 6 y 8 (confirmar, cancelar, cola) | Requisitos de interfaz |
| `interfaz/avisos`, `interfaz/ciclo-de-luz`, `partida/tiempo` | Sin emisores propios; reglas 9 y 10 (marcas); reglas 10 y 12 (orden y fases) | Reglas 10, 15; Requisitos visuales |
| `docs/00-vision/pilares.md` | Pilares 1, 2, 3, 5 y principio transversal | Fantasía; reglas 3, 6, 10, 12 |
| `docs/10-sistemas/mapa-de-sistemas.md` | Fila 14 (MVP, planta rectangular) y nota sobre la planta libre | Regla 17 |

## Pendiente de arquitectura (→ ADR)

- Representación exacta de `A`, `P`, volúmenes, cotas y fracciones (enteros en las unidades mínimas), compartida con zonas (F1), obras y terraformación; el tamaño de celda lo fija el ADR del spike R-01/R-04/R-06 y de él depende cuántas celdas tiene un 4 × 4 m.
- Esquema de `data/tipos_de_edificio`: componentes, bases, recursos, fracciones y la validación al arrancar (regla 2); registro de las capacidades.
- Registro de dueños de entradas y salidas de recursos que edificios declara (consumo por tramo y recuperado): `produccion/recursos-y-materiales`, regla 6.
- **Método del agua con obstáculos dinámicos:** las celdas obstáculo (huellas de edificios) cambian de cota en tiempo de juego, por etapa y por demolición, a escala de cientos de edificios; el método del agua 2D debe admitir actualizar cotas de superficie por celda sin recalcular todo el mapa, conservar el volumen (agua desplazada, hidrología regla 15) y ser determinista. Afecta al spike del agua y al ADR del método.
- Evaluación por paso de Anegado a escala (cientos de edificios; anillo exterior de cada uno) y su orden en la fase 2 (después del agua, antes de las publicaciones a necesidades).
- Estructura de la huella para la planta libre: conjunto de celdas, perímetro y generación de muros y tejado (R-03), sin cambiar las interfaces (regla 17).
- Generación de mallas de edificios (instanciación, LOD, variantes por identificador) con el technical-artist.
- Guardado de edificios, etapas y tipos junto con los mods activos y sus versiones; qué pasa si un mod quita un tipo usado.
- Interfaz de `TheGrass.ModApi` para colocar y demoler con comandos y para declarar tipos.

## Preguntas abiertas

El usuario decidió las 17 preguntas el 2026-11-27: las recomendadas, **excepto la 6** (el edificio sí altera el agua). Cada una queda cerrada como «Decidido por el usuario (2026-11-27)»; se conservan las opciones como registro. Las dos preguntas que quedaban, la 18 (puerta y agua) y la 19 («crear zona»), las cerró el usuario el 2026-11-28 con las recomendadas (segunda ronda del modelo de trabajo). La primera `/design-review` (2026-11-28) abrió las preguntas 20 a 23 (abajo, tras la 19), que el usuario cerró el 2026-11-29 con las recomendadas (E20–E23, con J2 y J3). No queda ninguna abierta; solo el tamaño de celda (ADR). El rediseño del modelo de trabajo (2026-11-27) se aplica con las decisiones del usuario de `produccion/zonas/propuesta-modelo-de-trabajo.md`.

1. **Desnivel bajo la huella** (regla 4; F3). **Decidido por el usuario (2026-11-27): (c), la recomendada.** Opciones: (a) rechazar si el desnivel supera un umbral y no más; (b) la obra de edificios encarga a terraformación el allanado de la huella; (c) **zócalo con coste creciente** y un tope físico `desnivel_max_huella_m`. **Recomendada: (c)**: el límite es la física (pilar «avisar sí, prohibir no»), el coste sube con el desnivel y el jugador ve la causa en la vista previa; (b) abre un sistema nuevo de terraformación automática.
2. **Ocupación de la huella: camino, pasarela, muro y pared de roca** (regla 3). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **se rechaza por ocupación física**, nombrando el elemento; el jugador retira antes lo que hay (simétrico a «edificio sobre subzona»); (b) el edificio borra o parte el camino al terminar, como la terraformación (regla 11 de terraformación); (c) se permite y el camino pasa por dentro. **Recomendada: (a).** Requiere una propuesta a caminos y a terraformación.
3. **Cancelar un edificio ya empezado** (regla 11). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **queda Inacabado**, continuable o demolible; (b) solo se puede demoler; (c) lo hecho desaparece. **Recomendada: (a)**: respeta «lo terminado no se deshace» de obras y el pilar 3; (c) rompe el pilar 3.
4. **Daños por agua** (regla 10; hidrología, regla 14). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **sin daños, solo deja de ser funcional mientras está Anegado**; (b) deterioro por días anegado (reparación con obra). **Recomendada: (a)** en el MVP; (b) pide un sistema de reparación y deterioro que no existe aún.
5. **Qué mide Anegado** (regla 10; F7). **Decidido por el usuario (2026-11-27): (a) la lámina media sobre la huella; ajustado por esta sesión al decidir la 6**: como los muros protegen el interior, se mide la lámina media sobre `cota_suelo` en el **anillo exterior** de la huella (F7). Mantiene la idea de la media (un charco en una esquina no anega) y no depende de una sola celda. Opciones originales: (a) **lámina media sobre la huella**; (b) alguna celda con agua; (c) la celda de acceso. **Recomendada: (a)**: un charco en una esquina no anega la casa y no depende de una celda.
6. **El edificio y el agua** (regla 10). **Decidido por el usuario (2026-11-27): (b), NO la recomendada: el edificio sí altera el agua; los muros frenan y desvían el flujo.** Se concreta como obstáculo de cota elevada (regla 10, F7); obliga a proponer cambios a hidrología (Propuestas) y a un requisito técnico del método del agua. Opciones originales: (a) el edificio no altera el agua (como un montón o un acopio); (b) los muros frenan el agua.
7. **Tamaño máximo por tipo** (regla 3; Parámetros). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **`lado_max_m` por tipo** (luz máxima del tejado, límite físico); (b) sin límite, el coste lo frena; (c) límite de superficie. **Recomendada: (a)**: sin tope, un solo edificio enorme da más plazas que varios por el redondeo (zonas, F1) y el tamaño deja de ser una decisión.
8. **Ampliar un edificio** (regla 13). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **no existe en el MVP**: se demuele y se hace otro; (b) ampliación como obra que añade celdas (muros y tejado nuevos, el edificio sigue funcionando con el tamaño antiguo). **Recomendada: (a)** en el MVP; (b) después, junto a la planta libre. El borrador de zonas habla de «ampliar o reformar».
9. **Puerta y acceso** (regla 9). **Decidido por el usuario (2026-11-27): (b).** Opciones: (a) siempre automática hacia el camino más cercano; (b) **automática por defecto y el jugador puede elegir el lado al colocar**; (c) cambiable luego con un comando. **Recomendada: (b)**: es diseño de la planta (D8), no microgestión.
10. **Hacinamiento** (regla 9). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **una vivienda nunca aloja más que sus plazas; se publica la medida (superficie, plazas, ocupación) y el efecto es de salud y ánimo**; (b) una vivienda acepta sobreocupación hasta un factor, con penalización; (c) no existe en el MVP. **Recomendada: (a)**: respeta «una plaza por colono» de necesidades; (b) cambiaría ese contrato.
11. **Despejar la huella** (regla 6). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **las obras retiran las plantas y trasladan los montones de la huella** (como terraformación); (b) la huella debe estar libre para poder colocarlo. **Recomendada: (a)**: (b) sería una prohibición artificial y un trabajo extra para el jugador.
12. **Calidad o aislamiento del hogar** (regla 9). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **sin variación por material en el MVP** (refugio binario, como necesidades); (b) un factor de calor por tipo (requiere cambiar F4 de necesidades). **Recomendada: (a)**; (b) cuando haya materiales diferentes de verdad.
13. **Cuándo reservar el material** (regla 5). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **por tramo, cuando es el siguiente**; (b) todo el edificio al confirmar. **Recomendada: (a)**: (b) acapara material para obras sin empezar y bloquea a otras.
14. **Qué recupera cada material al demoler** (F6). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **por recurso en `data/`** (piedra 0,8; madera 0,6; tierra 0); (b) una sola fracción para todo el edificio. **Recomendada: (a)**: la tierra del muro no es un recurso reutilizable y cada material se conserva distinto. Los valores se calibran con el soak.
15. **Anegado y plazas de trabajo** (regla 7). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **Anegado quita las plazas de trabajo además de las de vivienda** (zonas lee «funcional» en lugar de «terminado»: propuesta a zonas); (b) solo afecta a la vivienda, el trabajo sigue. **Recomendada: (a)**: es la misma física.
16. **Qué tramos esperan Bajo agua** (regla 6). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **todos los de edificio, con la huella entera como celdas de trabajo**; (b) solo los cimientos, y muros y tejado se levantan con agua. **Recomendada: (a)**: se construye en seco; coherente con cortes y pasarela.
17. **Cuándo entra la planta libre** (regla 17; mapa de sistemas, pregunta 1). **Decidido por el usuario (2026-11-27): (a).** Opciones: (a) **vertical slice**, tras el MVP de edificios; (b) junto al spike R-03 de generación procedural; (c) sin fecha. **Recomendada: (a)**, con la huella como conjunto de celdas ya en el MVP para no rehacer nada.
18. **Puerta y agua** (regla 10; nueva, derivada de la decisión 6). **Decidido por el usuario (2026-11-28): (a), la recomendada** (Q15 de la segunda ronda del modelo de trabajo): la puerta no deja pasar el agua. ¿Deja la puerta pasar el agua? Opciones: (a) **no: la puerta está sellada para el agua en el MVP**, y el interior solo se moja si el agua rebasa la coronación; (b) sí: con agua exterior por encima de `cota_suelo`, entra por la celda de acceso y llena el interior (más realista, pero obliga a modelar una abertura en el obstáculo y a distinguir la celda de acceso en hidrología). **Recomendada: (a)**: Anegado ya se mide fuera, así que el interior no cambia el resultado funcional; (b) cuando haya compuertas o diques.

19. **Botón «crear zona»** (regla 8; nueva, derivada del modelo de trabajo). **Decidido por el usuario (2026-11-28): (a), la recomendada** (Q9): el botón abre la herramienta de zonas de explotación con tipo y edificio fijados y el jugador dibuja. El usuario decidió que el edificio de trabajadores crea una zona de explotación asignada a él; no está cerrado cómo. Opciones: (a, **recomendada**) el botón abre la **herramienta de zonas de explotación** con el tipo del dominio de la zona urbana ya elegido y la asignación al edificio fijada; el jugador dibuja la zona y confirma (un comando); si el dominio tiene varios tipos de explotación, la herramienta los ofrece; las celdas que ya están en otra zona de explotación se rechazan (no hay solape nunca); (b) el botón crea una zona de explotación **automática** de un tamaño inicial de `data/` alrededor del edificio, que el jugador ajusta luego (más rápido, pero pisa terreno que quizá no quería y puede chocar con otras zonas); (c) el botón solo **asigna** una zona de explotación ya dibujada, elegida de una lista (no crea nada; contradice «crea»). **Recomendada: (a)**: el jugador decide dónde se trabaja (pilar 2, condiciones) y no hay solape que resolver a escondidas.

20. **Jornada configurable por edificio: qué guarda edificios** (nueva, primera revisión; la decisión O12 del usuario, 2026-11-28, no se reabre). **Decidido por el usuario (2026-11-29): (a), la recomendada, con J2 y J3: la jornada no tiene límites (sin `jornada_inicio_min/max` ni `jornada_duracion_min/max_h`), el defecto es 09:00–18:00 (ajustado después por el usuario a 09:00–18:30, 2026-11-29) y el cambio rige según J3.** `colonos/necesidades` (aprobada, regla 5b: hora de inicio y duración, «el jugador la fija en el panel del edificio»), `colonos/trabajo` (regla 35 e Interacción) y `colonos/ocio` (regla 25) ponen a edificios como dueño de la configuración, y esta especificación no tiene ni el estado, ni el comando, ni el botón de la ficha, ni el guardado. Opciones: (a, **recomendada**) edificios guarda por edificio de trabajadores y de proceso una jornada (inicio y duración, regla 5b de necesidades); sin valor, el horario por defecto; comando `configurar_jornada` desde la ficha, validado contra `jornada_inicio_min/max` y `jornada_duracion_min/max_h` de necesidades, que rige desde el día siguiente; configurable también en Proyectado e Inacabado; va al guardado (regla 15), se publica a trabajo y desaparece al demoler; (b) como (a) y además cada tipo declara en `data/` su jornada por defecto (hoy nadie lo pide); (c) la guarda necesidades indexada por edificio (contradice a trabajo y ocio). **Recomendada: (a).** Aparte, para la sesión principal: trabajo y ocio hablan de «jornadas permitidas» de una lista y necesidades de inicio y duración: hay que alinearlos.
21. **Obras con el edificio rodeado de agua** (regla 6, caso 15; nueva, primera revisión). **Decidido por el usuario (2026-11-29): (a), la recomendada.** Desde los cimientos la huella está elevada (regla 10), así que su lámina es 0 aunque el edificio esté Anegado por fuera: el tejado o la demolición avanzarían con el agua a 2 m alrededor, y el caso 15 no puede darse tal como está escrito. Opciones: (a, **recomendada**) las celdas de trabajo de los tramos de edificio son la huella **más el anillo** de F7, con los umbrales de obras, regla 7 (misma regla, medida donde están los colonos); (b) además de (a), ningún tramo avanza mientras el edificio esté Anegado; (c) dejarlo como está. **Recomendada: (a)**: reutiliza el umbral de obras y es coherente con «los colonos no pueden entrar ni salir».
22. **Qué celda es la puerta y qué pasa si su celda exterior está ocupada** (regla 9; nueva, primera revisión). **Decidido por el usuario (2026-11-29): (a), la recomendada.** La regla dice el lado, pero no qué celda del lado, ni qué pasa si la celda exterior es otro edificio, un muro o una pared de roca, ni si después se puede tapar. Opciones: (a, **recomendada**) la celda del borde del lado elegido más cercana al camino más cercano (empate por identificador); si su celda exterior está ocupada, la siguiente libre del mismo lado; sin ninguna, se rechaza la colocación nombrando el lado; colocar después algo que ocupa la celda exterior de una puerta se rechaza nombrando la puerta (ocupación física, como la decisión 2); (b) la celda central del lado, y se rechaza si su exterior está ocupada; (c) sin regla de bloqueo: un edificio con la puerta tapada no es accesible y deja de ser funcional. **Recomendada: (a)**.
23. **Despeje con un montón bajo agua** (regla 6; nueva, primera revisión). **Decidido por el usuario (2026-11-29): (a), la recomendada.** La viñeta «Montones» dice que solo espera el traslado de ese montón; la viñeta «Agua» incluye el despeje entre los tramos cuyas celdas de trabajo son la huella entera. Opciones: (a, **recomendada**) cada traslado y cada `retirar_planta` espera solo por el agua de su propia celda; cimientos, muros, tejado y demolición, por la huella entera; los cimientos esperan a que termine todo el despeje; (b) todo el despeje espera si hay agua en cualquier celda de la huella. **Recomendada: (a)** (CA-33).

**Señalado, sin decidir: el tamaño de celda** (lo fija el ADR del spike R-01/R-04/R-06). Los ejemplos suponen celda de 1 m. Dependen de ello: `lado_min_m` = 3 y `superficie_min_m2` = 9 de la vivienda (con celda de 2 m la vivienda mínima sería 4 × 4 y 2 plazas), el 3 × 3 de F2 y F5, las fronteras 15,9 y 11,9 m² del caso 3 (no se alcanzan con celdas enteras: prueban la fórmula, no una huella posible), el anillo de F7 (una celda de ancho: medio metro o dos según la celda) y la cota de la celda en F3 si el terreno es de vértices. Cuando exista el ADR, la validación de la regla 2 debería rechazar lados y superficies que no se alcancen con celdas enteras, y los ejemplos se recalculan.

### Propuestas para otros documentos

Las aplica la sesión principal (en los aprobados, en modo admin; no cambian su sentido).

- **Modelo de trabajo** (`produccion/zonas/propuesta-modelo-de-trabajo.md`, §4.1): **ya aplicado en zonas** (aforo, puestos de proceso, zona urbana y de explotación, «crear zona», comedor de la jornada y «colocar un edificio nunca se rechaza por una zona de explotación»: reglas 6, 8, 14 y F1). Solo queda la fila de Interacción de zonas, que sigue diciendo «construccion/edificios (sin especificación)» (ver abajo).
- **`construccion/obras`** (aprobada; modo admin, no cambia su sentido): su tabla de tipos de tramo añade `cimientos_edificio`, `muros_edificio`, `tejado_edificio` y `demolicion_edificio` (Parámetros); su fila de Dependencias «construccion/edificios: sin especificación» pasa a su enlace.
- **`produccion/zonas`** (aprobada): Dependencias y Requisitos «construccion/edificios (sin especificación)» pasan a su enlace; por la decisión 15 (aceptada), zonas lee «funcional» (terminado y no anegado) en las capacidades, las plazas, los estados **y el elemento ancla** (su regla 7 dice «un edificio, cuando está terminado»; CA-76 lo necesita).
- **`colonos/necesidades`** (aprobada): el contrato de vivienda deja de ser provisional (regla 9; su Dependencias dice «sin especificación»); «sitio del hogar» = celda más cercana al centro de la huella; su regla 16 dice «viviendas terminadas» y debe decir «funcionales» (decisión 15: una vivienda Anegada no da plazas).
- **`produccion/recursos-y-materiales`** (aprobada): Dependencias de edificios a su enlace; entradas «recuperado» y consumos con edificios como dueño (regla 6 d).
- **`mundo/terraformacion`** (aprobada): Referencias: la regla 11 («lo comprueba construccion/edificios») queda cumplida; la regla 13 (plantas) vale también para los despejes de edificios.
- **`logistica/caminos`** (aprobada): según la decisión 2, un edificio sobre un camino no se coloca; su regla 9 ya impide la pasarela sobre un edificio.
- **`agua/hidrologia`** (aprobada; **cambia su sentido**: pasa por `/propagate-design-change`, decisión 6): (1) Interacción, fila «construccion/edificios»: el edificio es obstáculo del agua con la mecánica de muro/relleno (su regla 15 y «entrada cerrada»): su huella aporta una **cota de superficie por celda** que sube con cimientos (`cota_suelo`) y muros (`cota_suelo + altura_muro_m`) y vuelve al terreno al demoler; el agua rodea o rebasa la coronación, la lluvia sobre la huella escurre a las vecinas, el agua desplazada nunca se pierde; (2) hidrología publica la **cota de la superficie del agua por celda** (ya lo hace) y edificios calcula Anegado (F7, anillo exterior); (3) la humedad lateral y la infiltración bajo la huella: decidir si cimientos y muros las frenan; (4) casos límite: crecida que rebasa la coronación, edificio que corta un cauce, entrada cerrada por un edificio; (5) **requisito técnico (TR nuevo):** el método del agua 2D debe aceptar celdas obstáculo que cambian de cota en tiempo de juego (cientos de edificios), conservando volumen y determinismo; entra en el spike del agua y en su ADR.
- **Registro TR y spike del agua** (`requisitos-tecnicos.md`; sesión principal): TR nuevo «obstáculos dinámicos en el agua 2D» (ver arriba); la ficha de los spikes del agua debe medirlo.
- **`interfaz/herramientas-de-trazado`** (aprobada): «extensión de edificios» pasa a tener esta especificación como entrada.
- **`docs/10-sistemas/mapa-de-sistemas.md`**: fila 14, estado `borrador`; y filas de `colonos/salud`, `colonos/animo` y `produccion/herramientas` para que lean la medida de hacinamiento y el almacén de herramientas.
- **`docs/10-sistemas/trazabilidad-borradores.md`**: filas de zone-system (§Edificio, §Capacidad de Trabajadores), medicine (hacinamiento), tools (almacén de herramientas) y ecology (cubiertas vegetales, aplazadas).
- **Registro TR** (`requisitos-tecnicos.md`): los TR derivados de los puntos de «Pendiente de arquitectura».

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — la `pantry` declara una función nueva `almacen`; el reparto de su material y sus horas por componentes se hace al escribir la historia, con los coeficientes de los demás edificios]` La regla 2 no tiene una función para un almacén.
