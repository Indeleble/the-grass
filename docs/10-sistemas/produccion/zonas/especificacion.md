---
titulo: Zonas
sistema: produccion/zonas
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/00-vision/borradores/zone-system.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, docs/10-sistemas/colonos/necesidades/especificacion.md, ./propuesta-modelo-de-trabajo.md, ./pruebas.md]
---

# Zonas

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). Secadero como subzona de `produccion/cocina` y zona de desbroce. Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
Hay **tres clases de zona** (decisión del usuario, 2026-11-27, modelo de trabajo). Una **zona urbana** es un trozo de mapa que el jugador delimita para poner edificios, subzonas y pilas; su función **emerge de lo que contiene** y su **dominio** dice qué hacen sus trabajadores genéricos. Una **zona de explotación** es otra capa que marca dónde se trabaja el mundo (tala, recolección, extracción, cultivo) y que el jugador asigna a mano a edificios de trabajadores. El **Bosque de difuntos** es una tercera clase, ni urbana ni de explotación. Dentro de una zona urbana van las **subzonas** (superficies exteriores con una función: una pila donde guardar, una mesa de corte) y los **edificios** (el **edificio de trabajadores** da **aforo** según su tamaño; los **edificios de proceso** traen sus **puestos de proceso**, que se descuentan del aforo; el resto del aforo son **genéricos** del dominio). Esta especificación define qué es cada clase de zona, cómo se delimita y se edita, qué cuenta como contenido, cómo la zona urbana calcula su función (las **capacidades** que suma y los **procesos** que quedan operativos), cuánto **aforo** da (F1), cuántos **genéricos** (F3), qué **capacidad** tiene una zona de explotación (F4), el campamento inicial (F6) y cuándo un almacenamiento es **local** o **general** (contrato con `logistica/almacenamiento`, que aquí se confirma).

Zonas es el **contenedor y el índice**: no define qué se produce (eso es de `produccion/recoleccion`, `produccion/mineria` y `produccion/procesos-y-subproductos`), ni cómo es un edificio (`construccion/edificios`), ni quién ocupa cada puesto (`colonos/trabajo`), ni cómo se mueve lo producido (`logistica/transporte`). Les da un sitio común donde declararse y les deja requisitos concretos (más abajo).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa (aprobada: rejilla y límites del mapa), produccion/recursos-y-materiales (aprobada: el productor declara su zona)` · Contrato con: `logistica/almacenamiento (aprobada), colonos/necesidades (aprobada), construccion/edificios, produccion/recoleccion, produccion/mineria, produccion/procesos-y-subproductos, colonos/trabajo (borradores o sin especificación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: propuesta de esta especificación, para revisar con atención. Las preguntas de esta especificación están todas resueltas por el usuario (2026-11-27; ver «Preguntas abiertas»); las tres propuestas `(P, por confirmar)` del modelo de trabajo están en «Por confirmar». **Provisional**: contrato con un sistema que aún no tiene especificación. «(decisión del usuario, fecha)»: ya decidido en otro documento y aquí no se reabre.

## Origen en la descripción
- §4 Zonas y producción: «El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene. Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- §4 Edificios: «El tamaño condiciona la capacidad de trabajo.»
- Modelo de trabajo (decisión del usuario, 2026-11-27): `propuesta-modelo-de-trabajo.md`, sección «Decisiones del usuario» (zonas urbanas y de explotación, aforo, genéricos del dominio, campamento, asignación automática y manual).
- §3 Día a día: «El jugador delimita zonas […] fija prioridades y límites de stock. Los colonos se asignan a los puestos […]. El jugador no mueve recursos a mano.»
- §6 Necesidades y trabajo: «trabaja en los puestos que generan las zonas. Se asigna automáticamente al puesto que mejor encaja […]. El jugador no microgestiona colonos individuales.»
- §8 Referencias: de SimCity, «la zonificación y la gestión de un asentamiento que crece».
- Pilar 2 («Cumple: dibujar una zona y que su función emerja de lo que contiene»; corolario: «entre una opción por colono y una política por zona […], la política»), pilar 3 y principio transversal.
- Borrador `zone-system.md`: Concepto central, Jerarquía, Capacidad de trabajadores, Cómo abre el jugador el editor de zona, Funcionalidad emergente, Escala física de las subzonas, Capacidad y eficiencia (trazabilidad: filas 386–396, 402–403).
- Mapa de sistemas: ciclo 8, `produccion/zonas`, Núcleo, MVP, depende de generación y recursos; orden de diseño 12.
- Contrato provisional de `logistica/almacenamiento` (aprobada): «Zonas lo confirmará o ajustará».

**Lo que no se toma del borrador.**
- «Sin almacén de serrín, el serrín se pierde» (§Funcionalidad emergente, §Captura de subproductos): choca con el pilar 3 y con D33. Una zona sin pila no deja de producir por eso: lo que no tiene sitio queda como montón suelto donde se produce (`produccion/recursos-y-materiales`, regla 9; `logistica/almacenamiento`, regla 4). Si un productor para cuando no hay hueco lo decide el productor, no la zona.
- «Ajustar con sliders la proporción deseada» y «fijar un reparto» (§Distribución interna): es una orden sobre cómo trabajan los colonos, no una condición (pilar 2, corolario). Decisión del usuario, 2026-11-27 (pregunta 5).
- «El sistema sugiere qué subzonas o edificios añadir» (§Cómo abre el jugador el editor): no hay sugerencias. El panel dice qué es **ahora** de cada proceso y qué capacidad le falta (estado, no predicción). Decisión del usuario, 2026-11-27 (pregunta 8).
- Las dimensiones mínimas por subzona del borrador (pila de troncos 4×6 m, etc.): cada tipo declara la suya en datos; el MVP lleva solo la de la pila exterior (Parámetros).

## Visión general
El jugador **dibuja** una zona urbana sobre el terreno, **dibuja dentro** las subzonas que quiere y **coloca** edificios; con eso, la zona suma lo que puede hacer y los colonos libres ocupan su aforo solos. Aparte, **dibuja zonas de explotación** donde quiere que se trabaje el mundo (tala, recolección, cantera) y las **asigna a mano** a los edificios de trabajadores que las explotan (o pulsa «crear zona» en el edificio, que la crea ya asignada). Una zona de madera es una zona urbana con un edificio de trabajadores y una pila, más una zona de tala asignada a ese edificio; si el jugador le quita la pila, sigue talando y la leña queda en montones.

La zona urbana responde a tres preguntas, y solo a esas:
1. **¿Qué hay en ella?** Sus celdas, sus subzonas y sus edificios, cada cosa con su dueño de reglas (almacenamiento, recolección, edificios…).
2. **¿Qué puede hacer?** Las capacidades que suma lo que contiene y qué procesos quedan operativos (regla 7).
3. **¿Cuánta gente emplea?** El aforo de sus edificios de trabajadores (F1), con sus puestos de proceso y sus genéricos (F3).

Y publica a los demás: de qué zona es cada cosa, si cada almacenamiento es local o general, y qué aforo, genéricos y procesos tiene. La zona de explotación publica su capacidad (F4).

**Zona de producción y zona de agua o de isla.** En otros documentos «zona» también es un trozo de terreno cualquiera (zona modificada, zona aislada de `logistica/caminos` o de avisos). Aquí «zona» es siempre la de este documento: la que delimita el jugador.

## Fantasía del jugador
La del urbanista de SimCity que dibuja un rectángulo y lo ve poblarse, pero con el principio de este juego: **dibuja la intención y el mundo la cumple**. Pinta una zona junto al soto, coloca un edificio de trabajadores 4×4 y una pila a su lado, y unos días después ve a cuatro colonos ir y venir, y la leña crecer en la pila. Si le quita la pila, ve los montones en el suelo. Si añade un área de corte, ve las tablas.

Lo que ve del sistema es **lo que hay en el mundo**: el edificio, la pila, el suelo despejado, los colonos. Los límites de la zona solo existen mientras mira con la herramienta o la capa de zonas: no hay vallas ni carteles (principio transversal). Una zona delimitada y vacía no se ve, porque no ha pasado nada en el mundo.

Lo que nunca debe sentir: que **sigue teniendo que** asignar colonos a mano cuando la colonia ya es grande (pilar 2: al principio asigna él; una oficina con organizador lo automatiza, regla 18), o que tiene que repartirlos entre procesos con deslizadores. Asignar una zona de explotación a un edificio sí es una decisión suya, pero una sola por zona; que la zona «avisa» de lo que podría pasar o le sugiere qué hacer (principio transversal); que una producción se pierde por no tener el recipiente adecuado (pilar 3).

## Diseño detallado

### Reglas

1. **Qué es una zona.**
   - Una zona es un conjunto de **celdas** del mapa con un identificador de texto estable, un nombre opcional puesto por el jugador y una **etiqueta de tipo** (regla 2). Es una **delimitación, no una obra**: no cambia el terreno, no cuesta nada ni tarda, y no tiene aspecto en el mundo (Requisitos visuales). Las obras que haya dentro (preparación de una pila, construcción de un edificio) son de quien las encarga.
   - **Contigüidad** (P; mismo criterio que `logistica/almacenamiento`, regla 1: decisión del usuario, 2026-11-27): las celdas deben ser contiguas **solo al delimitar o ampliar**, y contiguas quiere decir **de 4 vecinos**: dos celdas son vecinas si comparten un lado; la diagonal no cuenta (decisión del usuario, 2026-11-27, D4; `logistica/almacenamiento`, regla 1, ya dice lo mismo). Después, reducir (regla 4) puede dejarla en trozos: sigue siendo una sola zona con el mismo contenido.
   - **Una celda pertenece como mucho a una zona urbana** (decisión del usuario, 2026-11-27) **y, además, a como mucho una zona de explotación** (regla 14: las zonas de explotación no se solapan entre sí; decisión del usuario, 2026-11-27, modelo de trabajo). Una zona urbana nueva o una ampliación que incluye celdas de otra zona urbana se rechaza con un error que las nombra; igual para dos zonas de explotación. Las reglas que siguen hablan de «zona» por **zona urbana** salvo que digan otra cosa.
   - **Sin restricción física propia** (P). Una zona puede incluir cualquier celda del mapa: con agua (el juego valida la física, no el estado del agua: principio transversal), en pendiente, con un camino, con plantas, con un montón, con un acopio u obras en curso. Lo que se pueda hacer **dentro** lo decide cada contenido con sus reglas (regla 5 para subzonas, regla 6 para edificios). Una zona no corta el paso ni cambia nada de lo que contiene o cruza (caminos, agua).
2. **Tipo y dominio de una zona urbana** (decisión del usuario, 2026-11-27, modelo de trabajo; sustituye a la «etiqueta sin efecto»). Cada zona urbana lleva un tipo de una lista en `data/`. Los tipos que son **dominios** productivos (MVP, P: `madera`, `recoleccion`, `mineria`, `construccion`, `logistica` y `agricultura`, este último de `agricultura/cultivos`, aprobada 2026-11-30; los demás con sus sistemas) **tienen efecto en la simulación**: fijan qué trabajo hacen los genéricos de la zona (regla 8) y qué zonas de explotación pueden asignarse a sus edificios de trabajadores (regla 15). Los tipos sin dominio (vivienda, almacenamiento, social, genérica) solo dan color, nombre y orden de paleta de subzonas y edificios; en ellos el edificio de trabajadores da aforo **solo** a puestos de proceso, sin genéricos (regla 8). Cambiar el dominio de una zona con trabajadores se permite: sus genéricos pierden el puesto en ese paso (cambio forzado de `colonos/trabajo`) y las asignaciones de zonas de explotación incompatibles con el dominio nuevo se **deshacen**; los puestos de proceso no cambian. **Local o general no depende del tipo** (regla 9). Un mod puede añadir tipos y dominios.
3. **Subzonas.**
   - Una subzona es un conjunto de celdas **exteriores** (sin muros ni tejado) dentro de **una** zona, con un **tipo de subzona** de `data/`. Es la «subzona» del borrador.
   - Cada tipo declara: un ID de texto estable; un nombre visible; el **sistema dueño** de su comportamiento (almacenamiento, recolección, procesos…); su `superficie_minima_m2`; las **capacidades** que otorga a la zona (regla 7); las **restricciones de colocación** propias (por ejemplo, las de la regla 8 de almacenamiento); y, si la hay, la obra de preparación que encarga al delimitarse (como en almacenamiento, regla 8). Zonas define el esquema; los valores de cada tipo los pone su dueño.
   - **Contención y no solape** (P): todas las celdas de una subzona están en su zona; dos subzonas no comparten celda; una subzona no se coloca sobre un edificio. Un mod puede añadir tipos. El caso inverso, colocar un edificio sobre una subzona existente, se rechaza (regla 6).
   - **Contigüidad**: al delimitar o ampliar, como la zona (regla 1: 4 vecinos).
   - **Superficie mínima**: `superficie_minima_m2` se exige **solo al delimitar**, como la contigüidad (decisión del usuario, 2026-11-27, D8). Una reducción posterior o el vaciado de celdas por una obra pueden dejar la subzona por debajo; sigue existiendo mientras tenga alguna celda.
   - **MVP.** Zonas solo cierra el tipo `pila_exterior` (el único de almacenamiento, aprobado). Las áreas de recolección y de extracción **no son subzonas**: son zonas de explotación (regla 14). Los tipos de subzona de procesos los declara procesos (requisitos más abajo): `compostera` es la subzona de proceso del MVP (el aserradero es un edificio, no una subzona; cambio admin 2026-11-30). El secadero (`drying_yard`) es una subzona de proceso al aire libre, de `produccion/cocina` (sin especificación; después del MVP). La mesa de corte queda para el catálogo futuro. Las pruebas usan tipos de prueba.
4. **Editar y borrar** (todo son comandos del jugador; regla 11).
   - **Ampliar** una zona o una subzona: celdas nuevas contiguas a alguna celda y libres de la zona ajena (reglas 1 y 3). La ampliación de una subzona de almacenamiento sigue la regla 12 de almacenamiento (preparación de las celdas nuevas).
   - **Reducir** una zona: **no se pueden quitar celdas que sean de una subzona o de un edificio**; el comando se rechaza nombrándolas. El jugador reduce o retira antes lo que hay. Así la zona nunca deja huérfano a su contenido ni tira nada (pilar 3). **Reducir una zona hasta 0 celdas se rechaza**; para quitarla entera se usa «borrar» (decisión del usuario, 2026-11-27, D7). Los trozos vacíos que deja una reducción se quitan reduciendo. Reducir una subzona es de su dueño (para almacenamiento, regla 12 de almacenamiento: celdas en retirada).
   - **Borrar una subzona**: la retira su dueño (para almacenamiento, «retirar», regla 12 de almacenamiento: contrato). La subzona sigue siendo de la zona mientras existe.
   - **Borrar una zona** (decisión del usuario, 2026-11-27): solo si no contiene **ninguna** subzona ni edificio; si no, se rechaza diciendo qué contiene. La interfaz ofrece «retirar todo el contenido» como un gesto que emite los comandos de retirada de cada subzona (Requisitos de interfaz); los edificios se desmantelan con `construccion/obras`.
   - Cambiar la etiqueta de tipo o el nombre: sin condiciones.
5. **Dónde se pone una subzona.** Al delimitar, zonas aplica **sus** reglas (contención, no solape, contigüidad, `superficie_minima_m2`) **junto con** las restricciones de colocación del tipo (contrato con almacenamiento: su regla 8). Si falla alguna, se rechaza con un error que nombra la celda y la causa. Zonas **no** valida el estado del agua, la pendiente ni la vegetación por su cuenta: lo que el tipo exija lo dice el tipo.
6. **Edificios en una zona.**
   - Un edificio colocado pertenece a la zona en la que se coloca. **Todas** sus celdas deben estar en esa zona; un edificio a caballo de dos zonas, o de una zona y suelo sin zona, se rechaza (P). **Un edificio no se coloca sobre una subzona existente**: se rechaza nombrando la subzona, simétrico a la regla 3; el jugador reduce o retira antes la subzona (decisión del usuario, 2026-11-27, D3). Cómo es el edificio, cómo se construye y qué función tiene son de `construccion/edificios` y `construccion/obras`.
   - Un edificio está siempre en una **zona urbana**; una zona de explotación nunca contiene edificios, y sus celdas bajo un edificio no cuentan para ella mientras esté (regla 14). Colocar un edificio nunca se rechaza por una zona de explotación.
   - Ampliar un edificio hasta salir de su zona se rechaza hasta que se amplíe la zona (P; propuesta a edificios).
   - Zonas lee de cada edificio: su zona, su tipo, su **función** (de trabajadores, de proceso u otra), sus **puestos de proceso** si es de proceso, su superficie interior en m² (el área de la **planta interior a ras de suelo**, contada en celdas enteras por el área de la celda; las plantas altas quedan como requisito a `construccion/edificios`; la aritmética exacta, en enteros, la fija el ADR; decisión del usuario, 2026-11-27, D5), si está terminado, y las capacidades que otorga (regla 7). No le dice cómo se construye.
7. **Función emergente: capacidades y procesos operativos** (P).
   - Cada tipo de subzona y cada tipo de edificio declara en `data/` las **capacidades** que otorga a su zona: IDs de texto de una lista cerrada y ampliable por mods (`almacenar`, `cortar`, `recolectar`…; las define el sistema dueño).
   - **Capacidades de la zona** = unión de las capacidades de todo lo que contiene (F2). Una subzona cuenta desde que se delimita si su dueño no dice otra cosa (En preparación cuenta como presente pero su dueño puede declararla no funcional); un edificio cuenta cuando está **terminado**. Una subzona **En retirada deja de contar** sus capacidades desde que empieza la retirada (su dueño la declara no funcional); para local o general sigue contando hasta que desaparezca (regla 9; decisión del usuario, 2026-11-27, D6).
   - **El elemento ancla cuenta con la misma regla** que las capacidades (un edificio, cuando está terminado; una subzona, desde que se delimita salvo lo que diga su dueño, y no mientras está En retirada) y se compara **por tipo**: «hay en *z* algún elemento del tipo `ancla(p)` que cuenta» (decisión del usuario, 2026-11-27, D2).
   - Cada **proceso** (recolección, procesos y subproductos: los define cada uno) declara sus **requisitos**: su elemento ancla (el tipo de edificio o de subzona donde ocurre) y las capacidades que necesita. Un proceso está **operativo** en una zona cuando se cumplen todos sus requisitos y la zona tiene aforo (F2). Un **proceso de explotación** (de una zona de explotación: talar, recoger frutos, picar roca) **no tiene ancla**: su sitio es su zona de explotación y está operativo para un edificio de trabajadores *e* cuando *e* es funcional con aforo, tiene asignada una zona de explotación de su tipo con capacidad ≥ 1 y su productor no lo detiene (F2).
   - El proceso **no** exige «tener dónde guardar» salvo que su dueño lo declare como requisito. El hueco para lo producido lo lee el productor de almacenamiento (regla 5, almacenamiento) y decide si para.
   - **Estado de un proceso en una zona** (solo consulta, para el panel): *Operativo*; *Falta el elemento ancla* (no hay en la zona un elemento del tipo del ancla que cuente); *Falta una capacidad* (cuál); *Sin aforo* (`aforo(z) = 0`: ningún edificio de trabajadores funcional da al menos una plaza, también un edificio terminado menor que `m2_por_plaza`); *Detenido por el productor* (lo decide su dueño; por ejemplo, sin hueco). Los estados dicen lo que es ahora, nunca lo que podría pasar.
   - **Orden fijo** (decisión del usuario, 2026-11-27, D1): *Falta el elemento ancla* → *Falta una capacidad* → *Sin aforo* → *Detenido por el productor*. El estado es **el primero que falla**; el panel lista, además, todo lo que falta.
   - **Estado de un proceso de explotación** (sin ancla): *Sin zona asignada* (ninguna zona de explotación de su tipo asignada al edificio) → *Sin aforo* → *Capacidad 0* (`cap(x) = 0`) → *Detenido por el productor* («nada que recoger/extraer»).
   - La **prioridad entre procesos** de una zona (baja, normal, alta; borrador §Prioridades de producción) es una condición por proceso y por zona, y la define y aplica `produccion/procesos-y-subproductos`. Zonas solo da el sitio donde se fija: el panel de la zona (regla 12).
8. **Aforo, puestos de proceso y genéricos** (decisión del usuario, 2026-11-27, modelo de trabajo; borrador §Capacidad de trabajadores; Desc §4: «el tamaño condiciona la capacidad de trabajo»). **Término** (D12): en este documento «plaza» es siempre **plaza de trabajo** de una zona urbana (las que suman el **aforo**); no es la plaza de vivienda de `colonos/necesidades` ni la plaza de un tramo de obra (`construccion/obras`, F1), que obras publica a trabajo como «puestos de obra».
   - Cada **edificio de trabajadores funcional** (terminado y no Anegado) da `floor(A / m2_por_plaza)` de **aforo** a su zona urbana (F1), con `m2_por_plaza` de su tipo (P: 4 m² por plaza, del borrador). La zona suma el de todos sus edificios de trabajadores. El aforo es el número total de trabajadores de la zona, genéricos y no genéricos, y el edificio de trabajadores es **su comedor durante la jornada** (`colonos/necesidades`, regla 12). El aforo se sube construyendo otro edificio de trabajadores (ampliar un edificio queda fuera del MVP: llega con la planta libre).
   - Cada **edificio de proceso** (y cada subzona de proceso que lo declare) trae sus **puestos de proceso** (`data/`, los declara `produccion/procesos-y-subproductos`), que **se descuentan del aforo**, no lo suben: sin edificio de trabajadores no hay aforo y el proceso está *Sin aforo*. Los puestos de proceso ocupados nunca suman más que el aforo. Se permite un edificio de proceso de otro dominio en la zona: descuenta sus puestos como cualquier otro y sus puestos son de su propio proceso.
   - **Genéricos** (F3): en una zona con dominio, aforo menos puestos de proceso ocupados. Hacen el trabajo del **dominio** de su zona (caseta en zona de madera: leñadores; de minería: mineros; de construcción: constructores; de logística: porteadores) en **todas** las zonas de explotación asignadas a **cualquiera** de los edificios de trabajadores de la zona: los genéricos son de la zona urbana y los edificios de trabajadores solo suman aforo; **no hay reparto de genéricos por edificio** (decisión del usuario, 2026-11-28, Q1, opción a). **Un genérico solo hace la tarea genérica de su dominio** en las zonas de explotación asignadas (en una zona de madera, leñador en las zonas de tala); **no se reparte entre otros edificios ni los llena**: los edificios de proceso (aserradero, cabaña de transporte…) solo tienen sus trabajadores específicos (decisión del usuario, 2026-11-28, Q1). Cada puesto genérico conserva la categoría de habilidad y los atributos de su proceso (el dominio agrupa procesos; la categoría es del puesto; `colonos/atributos-y-habilidades`, sin cambios).
   - **Cuando el aforo no alcanza**, se reparte por **nivel de prioridad** (el del proceso del edificio y el de la zona de explotación; `colonos/trabajo`) y, en empate, los puestos de proceso primero; pero **siempre queda como mínimo 1 genérico** en una zona con dominio y aforo ≥ 1 (decisión del usuario, 2026-11-27).
   - **Genérico sin trabajo.** Un genérico sin zona de explotación asignada, o con la explotación agotada o sin capacidad, entra en estado de **ocio**: no tiene nada que hacer, pero **no se desasigna** de su puesto (decisión del usuario, 2026-11-27). El juego lo **avisa** como estado de un edificio de trabajadores (`interfaz/avisos`: `edificio_sin_explotacion`, con dos motivos, sin zona de explotación y zona agotada; informativo, sin pausa, agrupado por día); nunca como predicción. **Ocio** es el estado que gestiona `colonos/ocio` (en el MVP, los colonos pasean); un genérico en ocio **no cambia de puesto** (decisión del usuario, 2026-11-28, Q6 y Q5).
   - El aforo es capacidad, no un puesto concreto: los puestos (de proceso, genéricos, de obra) los crea y los cubre `colonos/trabajo`, **automáticamente** y, si el jugador quiere, con cupos y colonos fijados a mano (regla 13). Zonas **no** reparte ni asigna.
   - Una zona con menos colonos que aforo funciona con los que tiene; una con más aforo que colonos libres tiene plazas vacías, sin más consecuencia (la eficiencia y el rendimiento de un puesto son de `colonos/trabajo`, sin duplicarlos aquí).
   - Una zona urbana **sin dominio** con un edificio de trabajadores da aforo solo a los puestos de proceso (p. ej., un taller en una zona social); no hay genéricos.
   - Cuántas plazas da un tipo de subzona por sí misma (bancales, corral): en el MVP, nada; solo los edificios de trabajadores dan aforo (decisión del usuario, 2026-11-27). El esquema admite que un tipo de subzona declare un `m2_por_plaza` propio, apagado por defecto, para cuando agricultura lo pida, y que declare **puestos de proceso**.
9. **Local y general** (contrato con `logistica/almacenamiento`, regla 4; **confirmado sin cambios**).
   - Para cada almacenamiento (subzona de tipo de almacenamiento) de la zona *z*: es **local** si *z* contiene algo que no sea almacenamiento, y **general** si *z* solo contiene almacenamientos.
   - «Algo que no sea almacenamiento» (decisión del usuario, 2026-11-27): cualquier **edificio colocado** (aunque su obra no haya terminado) o **subzona de otro tipo** (desde que se delimita). Lo decide el contenido, **no** la etiqueta de tipo de la zona (regla 2): una zona etiquetada «almacenamiento» con un edificio de trabajadores es local.
   - Las **zonas de explotación no cuentan** como contenido de ninguna zona urbana: una zona de tala que solapa una zona de pilas no la hace local.
   - Es **estado derivado que se calcula al leerse, sin guardarse** (decisión del usuario, 2026-11-27, D10): no hay paso de retraso, porque quien lo lee ve siempre el contenido vigente. «Publicarlo» a almacenamiento es una **notificación** de que ha podido cambiar (se coloca o se quita un edificio, se delimita o se retira una subzona); cómo se concreta lo fija el ADR. Una subzona En retirada cuenta como contenido hasta que desaparece (D6). Pasar de local a general, o al revés, **no cambia la prioridad ya fijada**: la prioridad por defecto solo se aplica al crearse (almacenamiento, regla 6 y contrato).
10. **Producción «en una zona»** (contrato con almacenamiento, regla 4, y recursos, regla 9). Un productor declara la **zona urbana** a la que pertenece el trabajador que produce (en un proceso de explotación, la zona urbana del genérico, no la zona de explotación, que no tiene almacén). Lo producido nace donde se produce (recursos, regla 9) y esa zona urbana solo elige su destino entre sus locales. Zonas no mueve ni crea nada: da a almacenamiento la lista de sus locales de esa zona urbana (por identificador) y el productor y almacenamiento hacen el resto (almacenamiento elige entre los locales con hueco: mayor prioridad, después el más cercano en línea recta a la celda donde se produce, después el menor identificador; su regla 4). Lo que se produce en una zona sin local con hueco queda como montón en su celda: nada se pierde.
11. **Ritmo y determinismo.**
    - Zonas **no avanza por tick ni por día**: su estado cambia solo con comandos y eventos. Capacidades, aforo, genéricos, capacidad de las zonas de explotación y local o general se calculan **a partir del estado, al leerse, y no se guardan** (regla 9, D10), salvo el **contenido** de una zona de explotación (regla 14), que se fija al empezar cada franja de trabajo y sí se guarda. Se guardan: las zonas de explotación con tipo, casillas y prioridad; sus asignaciones a edificios; los cupos, las fijaciones y las exclusiones; el dominio de cada zona urbana.
    - Todo cambio (delimitar, ampliar, reducir, etiquetar, borrar, delimitar o editar subzonas, colocar edificios; delimitar, ampliar, reducir, borrar, asignar o desasignar una zona de explotación; cambiar el dominio de una zona urbana; fijar o quitar un cupo, una fijación o una exclusión) es un **comando** emitido en el paso *k* y aplicado en la fase 1 del paso *k* + 1, en el orden total de `partida/tiempo`. Un comando que ya no es posible al aplicarse (dos zonas que quieren la misma celda en el mismo paso) se rechaza sin cambios: gana el primero en el orden.
    - **Confirmar** (borrador §Cómo abre el jugador el editor): la herramienta acumula los cambios y emite sus comandos al confirmar. Hasta entonces nada se envía a la simulación.
    - Los empates y las listas se ordenan por identificador: zonas, subzonas, edificios, celdas.
12. **Panel de la zona** (editor de zona; borrador §Cómo abre el jugador el editor de zona; dueño: `produccion/zonas`; resuelve la pregunta 7 de `colonos/atributos-y-habilidades`, decisión del usuario, 2026-11-27). Un clic dentro de una zona, con la herramienta o la capa abiertas, abre su panel. Es **de consulta y de comandos de zona**, no de gestión de colonos:
    - lo que contiene (subzonas con su estado, edificios);
    - sus **capacidades**;
    - su **dominio**; su **aforo** y su desglose (puestos de proceso ocupados, genéricos trabajando por zona de explotación, genéricos en ocio); quién ocupa cada puesto con su habilidad en la categoría del puesto (el dato lo da `colonos/atributos-y-habilidades`);
    - las zonas de explotación asignadas a sus edificios de trabajadores y, en una sección plegada, la **asignación manual** (cupos y colonos fijados, regla 13); las zonas de explotación tienen su propio panel (regla 14);
    - cada **proceso** con su estado y, si no está operativo, **qué le falta** (regla 7);
    - por cada almacenamiento: local o general (regla 9) y su ficha (de almacenamiento);
    - las prioridades por proceso (de `procesos-y-subproductos`). Sin sugerencias ni predicciones.
13. **Asignación manual y automática** (decisión del usuario, 2026-11-27; **cambia el 2026-12-17**). En una zona **sin organizador en activo** el jugador asigna a cada colono a un destino y nada se cubre solo (`colonos/trabajo`, regla 36). En una zona **con organizador en activo** (regla 18) todo es automático y el jugador, **si quiere**, puede, en el panel de una zona urbana, de un edificio o de una zona de explotación:
    - Fijar **cupos**: cuántos trabajadores van a un edificio de proceso (de 0 a sus puestos) o cuántos genéricos de una zona urbana van a cada zona de explotación asignada a cualquiera de sus edificios de trabajadores (de 0 a su capacidad). Un cupo no se borra solo: se recorta a lo posible en cada momento y vuelve a aplicarse entero cuando es posible.
    - Fijar **colonos concretos**: asignar un colono a un destino, reasignarlo o quitarlo. Un colono fijado no lo mueve la asignación automática; ocupa una plaza del aforo y de la capacidad (si no cabe queda «fijado, sin plaza»: conserva la fijación, empezando por quitar el último fijado) y se le exige estar vivo y en edad de trabajar, no la idoneidad mínima. Los fijados no cuentan para los aprendices y no se gradúan. «Quitar» crea una **exclusión** (colono, destino) que dura hasta que el jugador la quite.
    - **Deshacer** cada cupo, fijación o exclusión; vuelve la asignación automática. Si el destino de un fijado desaparece, la fijación se borra; si el colono deja de ser asignable un tiempo, se conserva.
    - Orden de aplicación (lo ejecuta `colonos/trabajo`): fijados, cupos y reparto automático. Lo manual nunca rompe un límite físico, de aforo o de capacidad.
    - Lo que **no** puede hacer: mover o crear recursos, ni hacer trabajar a nadie fuera de las franjas de trabajo (Desc §3, §6, §9; pilar 2).
14. **Zonas de explotación** (decisión del usuario, 2026-11-27, modelo de trabajo). Marcan **dónde se trabaja** el mundo: tala, recolección, extracción (cantera), cultivo y desbroce (`clearing`, el que declara `produccion/recoleccion`, regla 2; después del MVP).
    - Son **otra capa**: una celda puede estar a la vez en una zona urbana y en una zona de explotación, pero **las zonas de explotación no se solapan entre sí nunca** (una celda, una zona de explotación). No llevan edificios, subzonas ni pilas.
    - **Celdas bajo edificios, pilas y obras hidráulicas**: la zona conserva sus celdas, pero las que tienen un edificio, una pila o una obra hidráulica (pozo, shaduf, o la celda de menor cota de una cara con acequia; `agua/obras-hidraulicas`, regla 3, N1) no cuentan (ni para su superficie útil ni para su trabajo) mientras estén ocupadas; si se demuele, vuelven a contar. Colocar un edificio o una pila **nunca se rechaza** por una zona de explotación: sus celdas dejan de contar mientras estén ocupadas (decisión del usuario, 2026-11-28).
    - Tienen un **tipo de explotación** de `data/` (MVP, P: `tala`, `recoleccion`, `extraccion` y `cultivo`) que declara su dominio, sus procesos, sus casillas activables, su `m2_por_trabajador` y cómo se cuenta su contenido: `tala`, plantas elegibles para talar; `recoleccion`, plantas con fruta disponible por `recolectores_por_planta`; `extraccion`, celdas elegibles de los tipos activos; `cultivo` (dominio `agricultura`), el **contenido** son las celdas con una tarea pendiente (sembrar, cosechar), con `m2_por_trabajador[cultivo]` y `superficie_minima_m2` de `data/` que fija `agricultura/cultivos`; sus motivos de proceso «sin semilla» y «fuera de ventana» los publica agricultura. Un mod puede añadir tipos y dominios.
    - **Tipos del MVP** (decisión del usuario, 2026-11-28): `tala` (dominio madera), `recoleccion` (dominio recolección) y `extraccion` (dominio minería), cada uno con su dominio y su `m2_por_trabajador` en `data/` (F4). `extraccion` lleva **casillas por material** (piedra, arcilla, grava, arena…): el jugador activa los materiales que se extraen y el contenido cuenta las celdas elegibles de esos materiales (Q11).
    - Se delimitan, amplían, reducen y borran con comandos, con contigüidad de 4 vecinos al delimitar o ampliar. No tienen obra ni coste: son una condición (pilar 2). **Sin restricción física propia**: pueden incluir agua, pendiente, cauces o caminos; lo que no se pueda hacer allí lo decide la física de cada proceso.
    - **Capacidad** (F4): el menor de dos límites, el de **tamaño** y el de **contenido**. El contenido se cuenta al empezar cada franja de trabajo y cuando cambia la zona, para que no suba y baje con cada árbol talado; lo que se agota durante la franja deja al trabajador sin objetivo y el proceso queda *Detenido por el productor*.
    - **Prioridad** (baja, normal, alta; normal por defecto): una condición por zona de explotación que ordena el reparto de genéricos.
    - **Adónde va lo producido**: nace donde se produce y su destino son los almacenamientos locales de la **zona urbana del trabajador** (la zona de explotación no tiene pilas). La parada por falta de hueco se evalúa por zona urbana.
    - El **botón «crear zona»** de un edificio de trabajadores crea una zona de explotación ya asignada a ese edificio; la zona creada también se puede dejar sin asignar o asignar a otros edificios.
    - **Bosque de difuntos**: ver regla 17.
15. **Asignación de zonas de explotación** (decisión del usuario, 2026-11-27: siempre a mano, a edificios de trabajadores).
    - Una zona de explotación se asigna **a mano** a uno o varios **edificios de trabajadores** cuya zona urbana tiene un dominio que la explota (una de `tala`, a edificios de zonas de `madera`; una de `extraccion`, a los de `mineria`), o al campamento (regla 16). No se asigna a la zona urbana entera ni hay asignación automática, salvo el botón «crear zona» (regla 14). Sin asignación, la zona de explotación no se trabaja.
    - La explotan **los genéricos de las zonas urbanas de todos los edificios asignados, sumando trabajadores**, hasta su capacidad (cada zona urbana cuenta una vez aunque tenga varios edificios asignados). El reparto de los genéricos entre zonas de explotación (F5) lo ejecuta `colonos/trabajo`.
    - Si se desmantela el edificio o se borra la zona de explotación, la asignación desaparece. Cambiar el dominio de la zona urbana deshace las asignaciones incompatibles (regla 2).
16. **Campamento** (decisión del usuario, 2026-11-27). El campamento inicial de `partida/inicio-y-fin` (donde duermen los colonos al empezar) funciona como una **zona urbana implícita sin edificios**: tiene un **aforo** propio (F6), sus colonos pueden trabajar en los procesos de cualquier zona de explotación asignada, asignados a mano (para construir se les asigna a la cuadrilla de obras, que sale del campamento hasta que haya compañía: `colonos/trabajo`, regla 40); no publica puestos de acarreo, cada uno lleva lo suyo (cambio admin 2026-12-17); no ocupan puestos de procesos de edificios, es el **comedor** de sus genéricos y su almacenamiento local es la pila inicial de comida y leña, más las pilas que el jugador **marque como locales del campamento** (decisión del usuario, 2026-11-29, M30 de minería: una pila de material, por ejemplo, para que el campamento guarde lo que extrae; la marca se pone en la ficha de la pila y se quita igual; mientras esté marcada, su zona urbana de almacenes no la hace «general» para el campamento). Su aforo **se descuenta** del de las zonas con dominio (F6): cada edificio de trabajadores que se termina le quita plazas y, si se anega o se demuele, se las devuelve. Se le asignan zonas de explotación de cualquier tipo. El campamento cuenta como **edificio de trabajadores con asignación manual**: se le asignan zonas de explotación a mano y la herramienta ofrece «crear zona» también desde él (decisión del usuario, 2026-11-28, Q2). El botón del campamento ofrece **tres opciones**: `tala`, `recoleccion` y `cultivo` (`agricultura/cultivos`, pregunta 13, aprobada 2026-11-30; lo que el botón ofrece para `extraccion` es de `produccion/mineria`).
18. **Oficina, organizador y enseñanza** (Cambio admin 2026-12-17, decisión del usuario). Manda sobre las reglas 8, 13 y 16 donde describan reparto, cobertura o acarreo automáticos.
    - Una zona urbana con una **oficina** terminada ofrece un puesto de **organizador** (`colonos/trabajo`, regla 37). Con el organizador en activo, la zona y sus zonas de explotación asignadas tienen asignación automática, porteadores internos (`logistica/transporte`, regla 2b) y la **palanca de enseñanza** *producir / equilibrado / formar* (`colonos/trabajo`, regla 38).
    - El **panel de la zona** muestra si tiene oficina, quién la organiza, con qué nivel y qué plus da, cuántos puestos puede llevar y la palanca. Sin organizador, muestra los destinos para asignar personas, sin plegar.
    - El **campamento** (regla 16) es de asignación manual y no admite oficina.
    - La **compañía de construcción y mantenimiento** es una zona urbana de dominio construcción: es la casa de la cuadrilla de obras (`colonos/trabajo`, regla 40).
17. **Bosque de difuntos** (decisión del usuario, 2026-11-27: tercer tipo de zona, ni urbana ni de explotación; `colonos/ciclo-de-vida`, regla 19). Una zona con su propio tipo de `data/`, sin aforo, sin `m2_por_trabajador`, sin procesos ni asignación a edificios: el plantado lo hace el sistema, sin colono. No cubre celdas de edificios ni de pilas. **No solapa ninguna zona**, ni urbana, ni de explotación, ni otro Bosque de difuntos (decisión del usuario, 2026-11-28, Q3).

### Estados y transiciones
Una zona **no tiene estados propios**: existe o no existe, y lo demás se deriva de su contenido. Cada subzona tiene los estados de su dueño (para almacenamiento: En preparación, Activo, Con agua, En retirada…) y cada edificio, los suyos.

| Cosa | Cuándo existe | Deja de existir cuando |
|---|---|---|
| Zona | Desde que se aplica el comando de delimitar | El jugador la borra, estando sin subzonas ni edificios (regla 4) |
| Subzona | Desde que se aplica el comando de delimitar | Su dueño la termina de retirar (para almacenamiento: queda vacía, sin reservas ni compromisos, tras «retirar»), o la reducción le quita todas sus celdas y termina su retirada |
| Aforo | Mientras el edificio de trabajadores es funcional (terminado y no Anegado) | Termina el desmantelamiento del edificio (mientras dura, el edificio sigue funcionando: `construccion/obras`, regla 10), se anega o deja de estar terminado |
| Zona de explotación | Desde que se aplica el comando de delimitar | El jugador la borra; no hay contenido que la retenga |
| Asignación (de una zona de explotación a un edificio) | Desde que se aplica el comando de asignar (o «crear zona») | Se desasigna, se desmantela el edificio, se borra la zona de explotación o cambia el dominio y la deja incompatible |

Estado **derivado** de un proceso en una zona: ver regla 7.

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Zonas no escribe en las existencias.

| Sistema | Zonas recibe | Zonas da | Dueño de la interfaz |
|---|---|---|---|
| logistica/almacenamiento (aprobada) | Estado y celdas de cada almacenamiento; retirada terminada; celdas que salen por una obra (su regla 14) | Delimitación y celdas de las subzonas de almacenamiento, zona dueña, local o general, restricciones de la regla 8 aplicadas, lista de locales de una zona | Zonas: geometría, pertenencia y clasificación. Almacenamiento: todo lo demás (contrato, abajo) |
| produccion/recursos-y-materiales (aprobada) | Nada | La zona donde se produce (el productor la declara), para «el almacén de su edificio o zona» (regla 9) | Recursos: nacimiento y existencias |
| mundo/generacion-del-mapa (aprobada) | La rejilla de celdas y los límites del mapa (para validar que las celdas existen) | — | Generación |
| [construccion/edificios](../../construccion/edificios/especificacion.md) (aprobada) | Zona, tipo, función, superficie interior, funcional (terminado y no anegado), capacidades de cada edificio | Qué zona contiene un edificio; rechazo si cruza zonas (regla 6) | Edificios: forma, función y construcción. Zonas: dónde está |
| construccion/obras (borrador) | Obras de preparación de las subzonas y estado de las obras de edificios | Las celdas de las obras en curso | Obras |
| produccion/recoleccion, produccion/mineria (borradores), produccion/procesos-y-subproductos (sin especificación) | Sus tipos de explotación y de subzona, sus procesos con requisitos y puestos de proceso, el recuento de contenido, su estado «detenido por el productor» y la zona urbana del trabajador al producir | Capacidades de la zona, aforo, capacidad de las zonas de explotación, estado de cada proceso, zona de producción | Ellos: producir y parar. Zonas: dónde y con qué se puede |
| colonos/trabajo (borrador) | Quién ocupa cada puesto; cupos, fijaciones y exclusiones aplicados | Aforo y genéricos por zona urbana, capacidad de cada zona de explotación, asignaciones, los procesos operativos | Trabajo: asignación (automática y manual) y reparto (F5). Zonas: aforo, genéricos y capacidad |
| colonos/necesidades (aprobada) | — | Edificio de trabajadores de la zona urbana de cada puesto, para el comedor de la jornada | Necesidades: elegir comida. Zonas: dónde está el comedor |
| colonos/atributos-y-habilidades (aprobada) | Habilidad por categoría de los ocupantes, para el panel | — | Atributos (el dato); zonas (el panel; decisión del usuario, 2026-11-27) |
| logistica/transporte (sin especificación) | — | Zona de cada almacenamiento y de cada edificio (para las rutas intra-zona) | Transporte |
| mundo/terraformacion, logistica/caminos (aprobadas) | Aviso de celdas cambiadas (obra terminada) | Nada: una zona no limita obras; si una obra pisa una subzona de almacenamiento, rige la regla 14 de almacenamiento y zonas solo actualiza las celdas | Terraformación y caminos |
| ecologia/vegetacion (aprobada) | — | Nada propio. La recolección de plantas dentro de una zona (tala) es de recolección | Vegetación |
| partida/tiempo (aprobada) | Orden de los comandos y fases (regla 11) | — | Tiempo |
| interfaz/herramientas-de-trazado (extensión; por diseñar) | Comandos del jugador | Estado de zonas, subzonas y procesos | Interfaz |
| interfaz/avisos (aprobada) | — | Estado «edificio de trabajadores sin zona de explotación o con la explotación agotada» (regla 8) | Avisos: presentarlo. Zonas: el estado |
| partida/inicio-y-fin | `aforo_inicial_campamento` | El campamento como zona urbana implícita (regla 16) | Inicio y fin: el dato. Zonas: la regla |
| colonos/ciclo-de-vida (borrador) | El Bosque de difuntos (su regla 19) | Su tipo de zona (regla 17) | Ciclo de vida: el plantado. Zonas: el tipo |

### Contrato con `logistica/almacenamiento`
**Confirmado**; sustituye al contrato provisional de almacenamiento, que ya lo recoge como confirmado (su sección «Contrato con `produccion/zonas`», cambio aprobado por el usuario el 2026-11-27). Zonas no reabre ninguna de sus decisiones (límites, prioridades, preparación, paso, destino de lo retirado).
- **Subzona de almacenamiento = almacenamiento.** Delimitar en una zona una subzona de un tipo de almacenamiento (MVP: `pila_exterior`), ampliarla, reducirla o borrarla son comandos de zonas que se pasan a almacenamiento con su regla 8 y su regla 12. Cada una es un almacenamiento con **identificador estable** (el mismo que el de la subzona).
- **Restricciones.** Zonas aplica al delimitar las suyas (reglas 3 y 5) junto con las de la regla 8 de almacenamiento (no sobre un edificio, una pasarela, un acopio, otro almacenamiento ni la huella de un encargo sin terminar; sí sobre camino, agua o montones). Las de zonas **no** reducen las de almacenamiento.
- **Local o general.** Regla 9; lo publica cuando cambia.
- **Producción.** Regla 10.
- **Pérdida de celdas.** Cuando una obra vacía celdas de un almacenamiento (su regla 14) o termina una reducción, almacenamiento avisa y zonas actualiza las celdas de la subzona sin cambiar su zona; una subzona sin celdas deja de existir; la zona **no** desaparece.
- **Mientras no exista el resto de sistemas,** en el modo de validación las zonas y sus subzonas se crean por comando (una «zona de prueba») y el resto de reglas no cambia.

### Requisitos que deja a otros sistemas
Zonas **no diseña** estos sistemas; les deja lo que necesita. Cada uno los confirmará o ajustará al especificarse.

| A | Requisito |
|---|---|
| produccion/recoleccion, produccion/mineria | Declarar los tipos de explotación `tala` y `recoleccion` (y `extraccion` en minería; regla 14), sus procesos y el recuento de su contenido. Sin una zona de explotación asignada, un trabajador no sale a recolectar por todo el mapa: el jugador crea la condición dibujando la zona. Declarar los requisitos de cada proceso (regla 7) y qué atributo principal usa. Declarar la zona urbana del trabajador al producir (regla 10) |
| produccion/procesos-y-subproductos | Declarar sus procesos con su **elemento ancla** (el edificio o la subzona de corte, de secado, de compostaje) y sus capacidades requeridas; las **prioridades** baja, normal y alta por proceso y por zona (borrador §Prioridades de producción) y su aplicación; que un subproducto sin almacenamiento queda como montón suelto, nunca se pierde (pilar 3) |
| construccion/edificios | Dar a zonas por edificio: superficie interior, función (de trabajadores, de proceso u otra), si es funcional, sus puestos de proceso y qué capacidades otorga; declarar el **tamaño mínimo del edificio de trabajadores** (el borrador dice 4×4 m, 16 m²: pregunta suya), el botón «crear zona» y que un edificio no puede cruzar zonas ni ampliarse fuera de ellas |
| colonos/trabajo | Repartir el **aforo** (puestos de proceso, genéricos y F5) y aplicar la asignación manual (regla 13); asignar solos a los colonos libres (Desc §6) y repartir a los ocupantes entre los procesos según sus prioridades; la fórmula única de eficiencia; publicar quién ocupa cada puesto y la zona urbana y el sitio de cada colono con puesto (comedor de la jornada) |
| partida/inicio-y-fin | El campamento como zona urbana implícita (regla 16), `aforo_inicial_campamento`, su comedor y su almacenamiento inicial |
| interfaz/avisos | El aviso de estado de la regla 8 («edificio de trabajadores sin zona de explotación o con la explotación agotada») |
| colonos/ciclo-de-vida | Plantar el Bosque de difuntos sobre su tipo de zona (regla 17) |
| logistica/transporte | Tomar de zonas la zona de cada edificio y almacenamiento; los transportistas y su ocupación (rol, plazas) los define su sistema, que declarará qué edificio o subzona los aloja |
| interfaz/herramientas-de-trazado (extensión) | Requisitos de interfaz de abajo |
| ecologia/reforestacion (fuera del MVP) | Si la plantación por zonas usa zonas de este sistema, será un tipo de subzona (vivero, área de plantación) declarado por ese sistema |

## Fórmulas

### F1. Aforo de un edificio de trabajadores
`aforo(e) = floor( A(e) / m2_por_plaza[t(e)] )` si *e* es un edificio de trabajadores funcional (terminado y no Anegado); 0 si no. `aforo(z) = Σ_e∈z aforo(e)`. `A(e)` es el área de la planta interior a ras de suelo, en celdas enteras por el área de la celda (regla 6); la aritmética es entera (ADR), de modo que la frontera exacta (16 m² con `m2_por_plaza` = 4) da 4 y nunca 3 por coma flotante.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| A(e) | decimal (aritmética exacta: ADR) | ≥ 0 | m² | edificios | Superficie interior del edificio *e*: celdas enteras de la planta a ras de suelo × área de la celda |
| m2_por_plaza[t] | decimal (aritmética exacta: ADR) | > 0 (límite duro); 2–8 seguro | m²/plaza | data/ | Metros cuadrados que hacen falta por plaza en el tipo de edificio de trabajo *t* (P: 4, del borrador) |
| t(e) | ID | — | — | edificios | Tipo del edificio |

**Rango de salida:** entero ≥ 0, sin cota superior. Un edificio por debajo del tamaño mínimo de su tipo no existe (es de edificios); por debajo de `m2_por_plaza` da 0 plazas.
**Ejemplo (con `m2_por_plaza` = 4):**

| Edificio de trabajadores | A (m²) | Aforo |
|---|---|---|
| 4×4 m (mínimo) | 16 | 4 |
| 4×6 m | 24 | 6 |
| 6×6 m | 36 | 9 |
| 6×8 m | 48 | 12 |
| 5×5 m | 25 | 6 (floor 6,25) |

Dos edificios de 18 m² (4 plazas cada uno) dan 8; uno de 36 m², 9: partir un edificio **no** gana plazas, y el redondeo hacia abajo lo hace perder alguna.

### F2. Capacidades y proceso operativo
`capacidades(z) = ⋃ capacidades(x)` para cada subzona y cada edificio terminado *x* de *z* que cuenta (subzona: desde que se delimita, salvo lo que diga su dueño y salvo En retirada).
`operativo(p, z) = hay x ∈ z que cuenta con tipo(x) = ancla(p) ∧ requisitos(p) ⊆ capacidades(z) ∧ aforo(z) ≥ 1 ∧ ¬detenido_por_productor(p, z)`. El estado mostrado es el primero que falla en el orden de la regla 7.
`operativo_explotacion(p, e) = e funcional con aforo ≥ 1 ∧ hay una zona de explotación x de tipo(p) asignada a e con cap(x) ≥ 1 ∧ ¬detenido_por_productor(p, x)` (proceso de explotación, sin ancla; regla 7).

**Rango de salida:** `capacidades` es un conjunto (no hay cuenta: dos pilas dan `almacenar` una vez); `operativo` es verdadero o falso. La cantidad de trabajo que hace un proceso es de trabajo y de procesos, no de esta fórmula.
**Ejemplo (borrador, zona maderera; con el modelo de trabajo el corte es un proceso de edificio o subzona de proceso, y la tala, de explotación):** solo una pila → capacidades {almacenar}, aforo 0, ningún proceso operativo. Añade un edificio de trabajadores 4×4 → aforo 4; con una subzona con `cortar` y el proceso `cortar_tablas` que la pide, `cortar_tablas` es operativo (sus puestos de proceso se descuentan del aforo). Con una zona de tala asignada al edificio y capacidad ≥ 1, `talar` es operativo con los genéricos que quedan.

### F3. Genéricos de una zona urbana
`proceso_ocupados(u) = Σ ocupados(e)` de sus edificios de proceso y subzonas de proceso, con `ofrecidos(e) = min(puestos_proceso(e), cupo(e))` si hay cupo manual y `puestos_proceso(e)` si no.
En una zona **con dominio** y `aforo(u) ≥ 1`: `proceso_ocupados(u) ≤ aforo(u) − 1` (siempre queda 1 genérico; quién se queda el aforo si no alcanza: regla 8) y `G(u) = aforo(u) − proceso_ocupados(u) ≥ 1`. En una zona con dominio y aforo 0, `G(u) = 0`. En una zona **sin dominio**, `G(u) = 0` y `proceso_ocupados(u) ≤ aforo(u)`.
Los genéricos son de la **zona urbana** `u`: no hay `G(e)` ni reparto entre edificios (decisión del usuario, 2026-11-28, Q1, opción a); los edificios de trabajadores solo suman a `aforo(u)`. Son solo del dominio: ningún edificio de proceso los recibe (regla 8). Dónde trabajan lo decide F5, con las zonas de explotación asignadas a cualquiera de los edificios de trabajadores de `u`.

| Zona de madera | Aforo | Puestos de proceso ocupados | Genéricos (leñadores) |
|---|---|---|---|
| Caseta de 10, nada más | 10 | 0 | **10** |
| Caseta de 10 y serrería de 2 puestos, los 2 ocupados | 10 | 2 | **8** (+ 2 serradores) |
| Ídem, con un solo serrador apto (el otro puesto vacante) | 10 | 1 | **9** |
| Ídem, con cupo manual de serrería = 0 | 10 | 0 | **10** |
| Caseta de 10 y tres talleres de 4 puestos | 10 | 9 (tope: aforo − 1) | **1** |
| Serrería sin caseta | 0 | 0 | **0** (la serrería, *Sin aforo*) |

Los genéricos son plazas; cuántos **trabajan** depende de que haya zonas de explotación asignadas con capacidad (F5). Los que no trabajan están en **ocio** (regla 8).

### F4. Capacidad de una zona de explotación
`A_util(x) = (celdas de x sin edificio ni pila) × área de celda`; `cap_tamano(x) = floor( A_util(x) / m2_por_trabajador[tipo(x)] )`; `cap(x) = min( cap_tamano(x), contenido(x) )` (contenido: regla 14, fijado al empezar cada franja). Aritmética entera exacta (ADR), como F1.

| Variable | Valor inicial (P) | Rango seguro | Por qué |
|---|---|---|---|
| `m2_por_trabajador[tala]` | 300 | 150–600 | Distancia de seguridad entre dos talas: unos 17 × 17 m por leñador |
| `m2_por_trabajador[recoleccion]` | 100 | 50–300 | Recogida a mano entre plantas dispersas |
| `m2_por_trabajador[extraccion]` | 25 | 9–50 | Un frente de unos 5 × 5 m por minero |
| `m2_por_trabajador[cultivo]` | lo fija agricultura | — | Depende de la tarea y la temporada |
| `recolectores_por_planta` | 1 | 1–3 | Un nopal con fruta no admite más gente útil |

**Ejemplos:** zona de tala de 3.000 m² con 14 chopos elegibles: `cap_tamano` = 10, contenido 14 → **cap 10**; con 6 elegibles → **cap 6**. La misma zona con una pila de 100 m² dentro: `A_util` = 2.900 → `cap_tamano` = 9. Zona de extracción de 400 m² con 9 celdas elegibles: `cap_tamano` = 16 → **cap 9**. Zona de recolección de 2.000 m² fuera de la ventana de fruta: contenido 0 → **cap 0** (*Detenido por el productor*, «nada que recoger»).

### F5. Reparto de genéricos entre zonas de explotación (contrato con `colonos/trabajo`, que lo ejecuta)
Entradas: para cada zona urbana *u* (o el campamento), `G_rest(u)` = sus genéricos `G(u)` menos los colocados por fijaciones y cupos; para cada zona de explotación *x*, `cap_rest(x)` = su capacidad menos lo ocupado por fijaciones y cupos, su prioridad y las zonas urbanas *u* a las que sirve (las de los edificios de trabajadores a los que está asignada, regla 15; una zona urbana cuenta una vez por *x* aunque tenga varios edificios asignados). Sin reparto por edificio (decisión del usuario, 2026-11-28, Q1, opción a).
1. Para cada nivel de prioridad de las zonas de explotación, de alta a baja:
2. **Ronda**: para cada *x* del nivel por identificador, y para cada *u* a la que sirve *x* por identificador: si `G_rest(u) > 0` y `cap_rest(x) > 0`, se crea un puesto genérico (*u*, *x*) y se resta uno a cada lado.
3. Se repiten rondas hasta que una no cree ningún puesto; entonces se pasa al nivel siguiente.
4. Lo que queda de `G_rest(u)` son genéricos **en ocio** (regla 8).

**Rango de salida:** `Σ_x puestos(u, x) ≤ G(u)`; `Σ_u puestos(u, x) ≤ cap(x)`. Después, dentro de cada *x*, los puestos se reparten entre sus procesos con el reparto por proceso de `colonos/trabajo`.
**Ejemplo:** la zona urbana A (G = 8, con dos edificios de trabajadores asignados uno a *x1* y otro a *x2*) sirve a *x1* (cap 10) y *x2* (cap 4, normales) y la zona B (G = 6) solo a *x1*: tras 6 rondas, *x1* = A 4 + B 6 y *x2* = A 4; nadie en ocio. Con *x2* en prioridad alta, primero *x2* ← 4 de A y después *x1* ← 4 de A y 6 de B. Con cupo (A → *x2*) = 1: *x2* = A 1, *x1* = A 5 + B 5 (*x1* llena) y quedan 2 de A y 1 de B en ocio.

### F6. Aforo del campamento
`aforo_campamento = max( 0, aforo_inicial_campamento − Σ_u con dominio aforo(u) )` (P: `aforo_inicial_campamento` = 12, los colonos iniciales; en `data/` de inicio y fin).

| Momento | Σ aforo de zonas con dominio | Aforo del campamento (inicial = 12) |
|---|---|---|
| Día 1 | 0 | 12 |
| Caseta de madera de 4 × 4 terminada | 4 | 8 |
| + caseta de construcción de 4 × 6 | 10 | 2 |
| + caseta de minería de 4 × 4 | 14 | 0 |
| Se anega la caseta de minería | 10 | 2 |

## Casos límite

**Delimitar y editar**
- **Si dos zonas quieren la misma celda en el mismo paso:** gana la primera en el orden de `partida/tiempo`; la segunda se rechaza sin cambios nombrando la celda (regla 11).
- **Si se reduce una zona quitando celdas que contienen una subzona o un edificio:** se rechaza nombrando el contenido; no se quita nada (regla 4).
- **Si una zona queda partida en trozos** (por reducir): sigue siendo una zona; se vuelve a exigir contigüidad solo al ampliar.
- **Si se reduce una zona hasta 0 celdas:** se rechaza; para quitarla se borra (regla 4).
- **Si una reducción o una obra deja una subzona por debajo de su superficie mínima:** sigue existiendo; la mínima solo se exige al delimitar (regla 3).
- **Si dos celdas se tocan solo por una esquina:** no son contiguas (4 vecinos, regla 1).
- **Si se coloca un edificio sobre una subzona existente:** se rechaza nombrándola (regla 6).
- **Si una zona incluye celdas con agua, un camino, plantas o montones:** se acepta (regla 1). El agua que llega o se va no cambia la zona.
- **Si se delimita una zona vacía:** existe, no se ve en el mundo y no hace nada; se puede borrar al instante.
- **Si se borra una zona con una subzona En preparación o En retirada:** se rechaza (tiene contenido). Hay que esperar a que su dueño termine.
- **Si se cambia la etiqueta de tipo:** nada cambia salvo el color y el orden de la paleta (regla 2).
- **Si se delimita una subzona con menos de la superficie mínima de su tipo, no contigua, fuera de la zona o solapada con otra:** se rechaza con la causa y la celda (reglas 3 y 5).

**Edificios y aforo**
- **Si un edificio cruza dos zonas o sale de la suya:** se rechaza al colocarlo o al ampliarlo (regla 6).
- **Si un edificio de trabajadores está en obra o Anegado:** no da aforo hasta ser funcional; sí cuenta para «local» (regla 9). Si se desmantela, el aforo baja en el mismo paso en que termina el desmantelamiento (obras, regla 10) y `colonos/trabajo` reasigna a quien sobre; zonas no hace nada más.
- **Si un edificio de trabajadores terminado es menor que `m2_por_plaza`:** da 0 de aforo y no es inerte por un fallo: sus procesos están *Sin aforo* si todo lo demás cumple. El validador avisa al arrancar de los tipos cuyo tamaño mínimo es menor que su `m2_por_plaza` (Parámetros).
- **Si faltan varias cosas a la vez** (por ejemplo, se desmantela el único edificio, que es ancla y da el aforo): el estado es el primero que falla en el orden de la regla 7 (*Falta el elemento ancla*); el panel lista todo lo que falta.
- **Si hay más colonos que aforo:** los sobrantes no trabajan en esa zona; si hay más aforo que colonos libres, hay plazas vacías. Ninguna de las dos cosas es un fallo ni un aviso (principio transversal).
- **Si una zona tiene un edificio de trabajadores pero ninguna subzona ni capacidad que sus procesos pidan:** sus procesos están *Falta el elemento ancla* o *Falta una capacidad*; el aforo existe y trabajo no tiene tarea que darle más allá de los genéricos.
- **Si un edificio de proceso está en una zona sin edificio de trabajadores:** *Sin aforo*; no emplea a nadie.
- **Si el aforo no alcanza para los puestos de proceso:** por prioridad y, en empate, el proceso; siempre queda 1 genérico en una zona con dominio y aforo ≥ 1 (regla 8, F3).
- **Si un edificio de proceso es de otro dominio que la zona:** se permite; descuenta aforo y sus puestos son de su proceso (regla 8).

**Zonas de explotación y asignación**
- **Si una zona de explotación nueva incluye celdas de otra zona de explotación:** se rechaza nombrando la celda (regla 1); igual para dos comandos en el mismo paso (gana el primero).
- **Si se coloca un edificio o una pila sobre una zona de explotación:** se acepta; esas celdas dejan de contar mientras estén ocupadas (regla 14). Una obra hidráulica (acequia, pozo, shaduf) igual: la celda de menor cota de la cara con acequia deja de contar; la alta se sigue sembrando.
- **Si una zona de explotación no está asignada a ningún edificio:** no se trabaja; no hay aviso por la zona (el aviso es del edificio, regla 8).
- **Si una zona urbana no tiene ninguna zona de explotación asignada a sus edificios de trabajadores, o todas se agotan o tienen capacidad 0:** sus genéricos están en **ocio**, no se desasignan y se avisa como estado de sus edificios de trabajadores (regla 8; `interfaz/avisos`). Si algún edificio de la zona tiene una zona con capacidad, los genéricos trabajan en ella aunque otro edificio no tenga ninguna (el aviso de estado del edificio sin zona sigue mostrándose).
- **Si dos edificios de zonas distintas explotan la misma zona de explotación:** suman trabajadores hasta su capacidad (F5); cada uno lleva lo suyo a su zona urbana; la parada por falta de hueco se evalúa por zona urbana (regla 14).
- **Si se desmantela un edificio asignado o se borra su zona de explotación:** la asignación desaparece; lo manual (cupos, fijaciones) sigue las reglas de `colonos/trabajo`.
- **Si cambia el dominio de una zona con trabajadores:** los genéricos pierden el puesto en ese paso y se deshacen las asignaciones incompatibles (regla 2).
- **Si el aforo del campamento llega a 0** (F6): el campamento deja de emplear; si se anega o demuele una caseta, vuelve a emplear mientras dure.
- **Bosque de difuntos:** no da aforo ni se asigna (regla 17).

**Local y general**
- **Si la zona de una pila pasa de general a local** (el jugador coloca un edificio): la pila no cambia su prioridad (contrato). Si la pila se creó primero y era general (normal) y luego se coloca el edificio, la pila local queda en normal, y lo que se produce en la zona nace en ella y **no** se mueve a la pila general si esta también es normal (almacenamiento, Casos límite: misma prioridad). Es una consecuencia del orden en que el jugador construye y la puede arreglar con una condición: bajar la prioridad de la pila. La ficha dice «local» o «general» y su prioridad.
- **Si una zona tiene solo almacenamientos En retirada:** sigue siendo general hasta que desaparezcan.
- **Si la única subzona no de almacenamiento se retira:** mientras está En retirada sigue contando para local (y ya no da capacidades); cuando desaparece, los almacenamientos pasan a general en el mismo paso (se calcula al leer), con la prioridad que tuvieran (D6, D10).
- **Si una zona tiene un edificio pero no pilas:** lo que produce nace como montón en su celda (recursos, regla 9). Es el estado que ve el jugador; no hay aviso.

**Obras y otros sistemas**
- **Si una obra de terraformación o de camino pisa celdas de una subzona de almacenamiento:** rige la regla 14 de almacenamiento (vaciado); zonas actualiza las celdas de la subzona al terminarse y la subzona sigue en su zona. Si una obra pisa un edificio o cualquier otro contenido, lo decide su dueño (edificios, obras).
- **Si un mod quita un tipo de subzona, de edificio, de zona o una capacidad que un guardado usa:** lo decide el ADR de guardado y mods (→ ADR).
- **Si el mapa cambia de tamaño o semilla:** no afecta a una partida en curso (generación está fijada al empezar).

**Economía** (fuentes y sumideros)
- **Zonas no es fuente ni sumidero.** No crea ni destruye recursos: delimita y suma capacidades. Una plaza no es un recurso.
- **Estrategias que se miran:**
  - *Muchas zonas diminutas para ganar algo:* no ganan nada (no hay bonus por zona ni por tipo), y cada edificio cuesta su obra. Partir un edificio pierde plazas (F1).
  - *Zonas enormes «por si acaso»:* no cuestan nada, pero tampoco dan nada: lo que cuenta es lo que contienen. No hay límite de zona por diseño; si el rendimiento lo exigiera, es un límite técnico del ADR (Pendiente de arquitectura).
  - *Más aforo que colonos:* no cuesta nada tener plazas vacías; el coste está en construir edificios grandes (edificios y obras).
  - *Cambiar el dominio para «activar» algo:* cambiarlo hace perder el puesto a los genéricos y deshace las asignaciones incompatibles (regla 2): no es gratis ni instantáneo.
  - *Fijar colonos a mano como forma eficaz de jugar:* con organizador, la asignación automática debe ser buena por sí sola (playtest: una colonia con organizadores y sin ajustes manuales tiene que funcionar) y la sección manual va plegada; sin organizador, asignar a mano es el juego (cambio admin 2026-12-17).
  - *Campamento permanente:* su aforo se descuenta del de las zonas con dominio (F6), así que no sustituye a las casetas.
- **Métricas de salud para el soak:** por día, número de zonas urbanas, de explotación, subzonas y edificios; aforo total y ocupado por zona; genéricos trabajando y en ocio; capacidad de cada zona de explotación (tamaño frente a contenido); aforo del campamento; cambios forzados por colono y año; procesos operativos frente a presentes; almacenamientos locales y generales; comandos rechazados de zonas por causa; hash de zonas idéntico entre dos ejecuciones.

## Dependencias

**Zonas depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Débil | Rejilla de celdas y límites del mapa | — |
| produccion/recursos-y-materiales (aprobada) | Fuerte (conceptual) | La zona de producción y «almacén de su edificio o zona» (regla 9) | — |
| logistica/almacenamiento (aprobada) | Fuerte | Subzona de almacenamiento, estado y celdas; local o general | Contrato confirmado (arriba) |
| construccion/edificios | Fuerte | Edificio: zona, superficie, función, puestos de proceso, funcional, capacidades | En validación, edificios de prueba declarados por comando |
| construccion/obras (borrador) | Débil | Obras de preparación (su regla 12) y de edificios; demolición (su regla 10) | En el modo de validación (su regla 14), la preparación termina en el paso siguiente |
| produccion/recoleccion, produccion/mineria, produccion/procesos-y-subproductos | Fuerte | Tipos de explotación y de subzona, procesos, requisitos, contenido | Tipos y procesos de prueba |
| colonos/trabajo | Fuerte | Ocupantes de los puestos, cupos y fijaciones | Un doble de prueba que ocupa puestos |
| partida/inicio-y-fin | Débil | `aforo_inicial_campamento` | Un valor de prueba |
| partida/tiempo (aprobada) | Débil | Orden de comandos y fases | — |

**Dependen de zonas:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| logistica/almacenamiento | Fuerte | Subzona, zona dueña, local o general | Aprobada | Sí (contrato confirmado, 2026-11-27) |
| produccion/recoleccion, produccion/mineria, produccion/procesos-y-subproductos | Fuerte | Capacidades, aforo, tipos de explotación, zona de producción | Borradores / sin especificación | Tendrán que listarlo |
| colonos/trabajo | Fuerte | Aforo, genéricos, capacidad de explotaciones, procesos operativos | Borrador | Tendrá que listarlo |
| colonos/necesidades | Débil | Edificio de trabajadores como comedor de la jornada | Aprobada | Sí (regla 12, 2026-11-27) |
| construccion/edificios | Fuerte | Zona del edificio y restricciones | Borrador | Tendrá que listarlo |
| colonos/ciclo-de-vida | Débil | Tipo de zona Bosque de difuntos | Borrador | Tendrá que listarlo |
| partida/inicio-y-fin | Débil | Campamento como zona urbana implícita | Sin especificación | Tendrá que listarlo |
| agricultura/cultivos, agricultura/ganaderia | Fuerte | Tipo de explotación `cultivo` (bancales como contenido); corrales como subzona o explotación (a decidir allí) | Sin especificación | Tendrán que listarlo |
| ecologia/reforestacion | Débil | Áreas de plantación | Sin especificación | Ídem |
| interfaz/herramientas-de-trazado (extensión) | Fuerte | Edición de zonas, subzonas y panel | Base aprobada; extensión por diseñar | Tendrá que listarlo |
| interfaz/avisos | Débil | Estado «edificio de trabajadores sin zona de explotación o con la explotación agotada» | Aprobada | Sí (2026-11-27) |
| colonos/atributos-y-habilidades | Débil | Panel de zona (decisión del usuario, 2026-11-27) | Aprobada | Sí (su pregunta 7) |

## Parámetros (van a data/)
La carpeta o el fichero concreto los fija el ADR del esquema de datos. Todos los valores de abajo son propuestas (P).

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `m2_por_plaza` del tipo de edificio de trabajo (m²) | 4 | 2–8 | Los edificios grandes dan pocas plazas; el trabajo se estanca | Un edificio pequeño da plazas de sobra; la capacidad deja de depender del tamaño | F1; tamaño mínimo del edificio (edificios); colonos libres |
| `superficie_minima_m2` de `pila_exterior` (m²) | 4 | 1–16 | Una pila pequeña de leña ya no se puede delimitar | Pilas de un metro: ruido en el mapa | Regla 3; altura de pila; `horas_preparar_almacenamiento_por_m2` |
| `m2_por_trabajador` por tipo de explotación (m²) | `tala` 300, `recoleccion` 100, `extraccion` 25; `cultivo` lo fija `agricultura/cultivos` (con `superficie_minima_m2`) | `tala` 150–600; `recoleccion` 50–300; `extraccion` 9–50 | Pocos trabajadores por zona; la explotación se estanca | Mucha gente en poco suelo; el límite pasa al contenido | F4; contenido; aforo |
| `recolectores_por_planta` | 1 | 1–3 | Más gente de la que la planta admite | — | F4 (`recoleccion`) |
| `aforo_inicial_campamento` (de `partida/inicio-y-fin`) | 12 (los colonos iniciales) | 6–24 | El campamento sustituye a las casetas demasiado tiempo | Los colonos iniciales no tienen trabajo el día 1 | F6; balance del arranque (soak) |
| `puestos_proceso` por tipo de edificio o subzona de proceso (de `produccion/procesos-y-subproductos`) | por tipo, en `data/` | por tipo | El proceso se come el aforo | El edificio de proceso es inerte | F3 |

**Rangos y validación.** Límites duros (rechazan el arranque): `m2_por_plaza` ≤ 0; `m2_por_trabajador` ≤ 0; `superficie_minima_m2` < 0. Los rangos seguros son guía de balance (`/balance-check`), como en almacenamiento (decisión del usuario, 2026-11-27, pregunta 9).

**Validación al arrancar** rechaza: un tipo de subzona sin sistema dueño o con un dueño que no existe; con una capacidad que no está en la lista; con `superficie_minima_m2` negativa; un tipo de edificio de trabajo sin `m2_por_plaza` o con uno ≤ 0; un tipo de zona o de subzona duplicado; un proceso que pide una capacidad que ningún tipo otorga (aviso, no error: lo puede dar un mod); una etiqueta de zona sin nombre; un **tipo de explotación sin dominio o con un dominio que no existe**; un dominio sin tipo de explotación ni puestos de obra (aviso). **Aviso del validador** (no error; decisión del usuario, 2026-11-27, D9): un tipo de edificio de trabajo cuyo tamaño mínimo (de `construccion/edificios`) es menor que su `m2_por_plaza`, porque sus edificios darían 0 de aforo. Este aviso es **de zonas, no de la herramienta de trazado**: lo emite la validación de datos al arrancar y la herramienta de edificios no lo reproduce (Cambio admin 2026-11-30, `interfaz/herramientas-de-trazado/extension.md`, propuesta 5).

**Contenido en `data/` (sin rango de balance):** los tipos de zona urbana (ID, nombre, color; con dominio: madera, recolección, minería, construcción, logística; sin dominio: vivienda, almacenamiento, social, genérica); la lista de dominios; los tipos de explotación (con su dominio, procesos, casillas y contenido); el tipo del Bosque de difuntos; la lista de capacidades; los tipos de subzona (para el MVP, solo `pila_exterior`, que declara almacenamiento) con su dueño, restricciones y capacidades.

**Parámetros de otras especificaciones que se enlazan y no se duplican:** tamaño mínimo del edificio de trabajo (edificios); `horas_preparar_almacenamiento_por_m2`, `altura_pila_m` y límites por defecto (almacenamiento); superficie de la celda (ADR del spike R-01/R-04/R-06).

**Para el modder:** puede añadir tipos de zona, dominios, tipos de explotación, tipos de subzona, capacidades y tipos de edificio con su `m2_por_plaza`, y ajustar los valores. Una subzona nueva solo sirve de algo si algún proceso pide su capacidad. Un mod de código no modifica zonas: envía los mismos comandos que el jugador.

## Requisitos visuales y sonoros
- **El mundo cuenta la zona; los límites, no** (principio transversal). Lo que el jugador ve de una zona activa es lo que hay en ella (edificios, pilas, suelo preparado, áreas de trabajo en uso, colonos). **Sin contorno persistente** ni marca de «esta es una zona de tala»: el contorno, las etiquetas y el color de las zonas y las subzonas se ven **solo** con la herramienta de zonas o la capa de zonas abierta, o mientras una obra de su contenido está en ejecución. Una zona vacía no se ve fuera de la herramienta.
- **En la capa o la herramienta:** cada tipo de zona y de subzona con **color, patrón y texto** (nunca solo color); las celdas de una zona urbana con un borde único y sin zonas urbanas superpuestas; las **zonas de explotación** con un contorno de **patrón distinto** al de las urbanas, para leer las dos capas a la vez (nunca solo color), y el Bosque de difuntos con el suyo; las celdas de una subzona en retirada con el patrón propio de almacenamiento; las celdas inválidas al delimitar, marcadas con su causa.
- **Greybox:** rectángulos y bordes de color por tipo, sobre el terreno; sin assets propios.
- **Presupuesto:** cientos de zonas y miles de subzonas sin caída de rendimiento, con el contorno dibujado solo cuando está abierto; la técnica (malla de contorno, rejilla, textura de índice) es del ADR (→ ADR).
- **Sonido:** ninguno propio. Los sonidos de delimitar o confirmar son de la interfaz general; los del trabajo, de cada proceso.

## Requisitos de interfaz
Es lo que zonas pide a la **extensión de zonas** de `interfaz/herramientas-de-trazado` (que la diseña el ux-designer; aquí solo se deja el requisito) y a los paneles. Nada de esto es un diseño de pantallas.
- **Herramienta de zonas:** delimitar una zona (rectángulo y forma libre), ampliarla y reducirla, ponerle nombre y etiqueta de tipo, y borrarla. Los cambios se acumulan y se aplican al **confirmar** (regla 11). Vista previa mientras se dibuja: las celdas inválidas con su causa (reglas 1, 3, 5); **sin validar el agua** (principio transversal).
- **Herramienta de zonas de explotación:** delimitar, ampliar, reducir y borrar; casillas activables y prioridad; **asignar a edificios de trabajadores** (y desasignar); el botón «crear zona» en el panel del edificio de trabajadores. Vista previa con las celdas inválidas y su causa (solape con otra zona de explotación).
- **Subzonas dentro de la zona:** la paleta de tipos de subzona sale de `data/`, ordenada por la etiqueta de la zona; delimitar, ampliar, reducir y retirar. Al delimitar un tipo con obra de preparación, la herramienta puede mostrar lo que declara su dueño (por ejemplo, las horas de preparación de almacenamiento), solo como dato, nunca como aviso de lo que podría pasar.
- **Colocar edificios:** lo hace la herramienta de edificios; zonas solo le pide que valide la regla 6.
- **Capa de zonas:** un modo de consulta que muestra contornos, etiquetas, tipos y subzonas (Requisitos visuales). Se abre y se cierra a voluntad; no es un aviso.
- **Panel de zona de explotación** (regla 14): tipo, casillas, prioridad, capacidad con sus dos límites (tamaño y contenido), edificios asignados y trabajadores de cada uno; siempre dice a qué edificios sirve. La asignación manual (cupos, fijados) va en una sección plegada de cada panel y la ficha del colono ofrece «fijar aquí» y «quitar». Sin pantalla global de trabajo en el MVP.
- **Panel de zona** (regla 12): con un clic en una zona. Estados siempre con texto. Los procesos que no operan muestran **qué les falta** y nada más: no sugerencia, no predicción (decisión del usuario, 2026-11-27).
- **Retirar todo el contenido de una zona:** un gesto que emite los comandos de retirada de cada subzona; los edificios se desmantelan por separado.
- **Avisos:** zonas **no tiene avisos propios**, salvo el estado de la regla 8 («edificio de trabajadores sin zona de explotación o con la explotación agotada»), que presenta `interfaz/avisos` como estado, nunca como predicción. Una zona sin aforo cubierto o sin pila no es un estado crítico: se ve en el mundo y en el panel.
- **Atajos:** copiar las condiciones de una pila a otra y de una zona a otra es una (P) para la extensión.

📌 Interfaz: el ux-designer debe especificar la extensión de zonas y el panel de zona en `docs/10-sistemas/interfaz/` antes de las historias, junto con la ficha del almacenamiento (pendiente de su especificación).

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| logistica/almacenamiento | Reglas 1, 4, 6, 8, 12 y 14 (subzona de almacenamiento, local o general, prioridad por defecto, restricciones, retirar, obra que pisa); contrato provisional (confirmado) | Reglas 3, 4, 5, 9, 10; Contrato |
| produccion/recursos-y-materiales | Regla 9 («el almacén de su edificio o zona», nacimiento, montón suelto); regla 13 (sin acciones sobre recursos) | Reglas 9, 10, 13; Economía |
| mundo/generacion-del-mapa | Rejilla de celdas, límites del mapa | Regla 1 |
| colonos/atributos-y-habilidades | Habilidad por categoría; su pregunta 7 (panel de zona) | Regla 12 |
| interfaz/herramientas-de-trazado | Extensión «canales, zonas y edificios» (orden 25) | Requisitos de interfaz |
| docs/00-vision/borradores/zone-system.md | Jerarquía, capacidad de trabajadores, editor de zona, funcionalidad emergente; lo que no se toma (arriba) | Origen; Reglas |
| partida/tiempo | Reglas 10 y 12 (comandos, fases) | Regla 11 |
| construccion/obras (borrador) | Regla 10 (lo que se desmantela sigue funcionando hasta terminar), regla 12 (preparación), regla 14 (modo de validación); F1 (plazas de un tramo, que no son plazas de trabajo) | Reglas 8 y 9; Estados; Dependencias |

## Pendiente de arquitectura (→ ADR)
- **Dos capas de zona por celda** (zona urbana y zona de explotación, sin solape entre las de explotación), el tercer tipo (Bosque de difuntos) y su consulta.
- **Aforo, genéricos y capacidad al leerse**, y el contenido por franja de trabajo, sin recorrer zonas enteras cada paso (F3, F4).
- **Guardado de asignaciones** (de zonas de explotación a edificios, cupos, fijaciones y exclusiones) con identificadores estables.
- **Orden en la fase 2** de los sistemas de trabajo respecto a aforo y reparto (F5): dentro del ADR del orden de procesos.
- **Representación de las zonas.** Cómo se guarda qué zona (y subzona) ocupa cada celda (por ejemplo, una capa de identificadores por celda), cómo se consulta «celdas de una zona», cómo se actualiza cuando almacenamiento cambia celdas, y el coste con zonas grandes.
- **Cálculo de local o general** al leerse, sin guardarse (regla 9, D10) y sin recorrer toda la zona (por ejemplo, un contador de elementos no almacenamiento por zona); cómo se notifica a almacenamiento que ha podido cambiar.
- **Esquema de `data/`** de etiquetas, capacidades, tipos de subzona y tipos de edificio de trabajo; validación al arrancar y conversión a estructuras tipadas (Parámetros).
- **Identificadores estables** de zonas y subzonas en el guardado; mods que quitan un tipo usado por un guardado.
- **Recursos visuales** del contorno de zonas y subzonas (Requisitos visuales).
- **Panel de zona:** qué datos de otros sistemas se leen y cada cuánto, sin dependencias circulares con trabajo y procesos.

## Preguntas abiertas
Todas resueltas por el usuario el 2026-11-27 (la recomendación); ninguna cambia las decisiones de almacenamiento.

1. **Resuelta (usuario, 2026-11-27): etiqueta de tipo de zona** (regla 2). Se mantiene como etiqueta de interfaz (nombre, color, orden de la paleta) sin efecto en la simulación: la función sale del contenido.
2. **Resuelta (usuario, 2026-11-27): solape de zonas** (regla 1). No: una celda pertenece a una sola zona.
3. **Resuelta (usuario, 2026-11-27): borrar una zona con contenido** (regla 4). Se rechaza mientras contenga subzonas o edificios; la interfaz ofrece «retirar todo» para las subzonas y los edificios se desmantelan con obras.
4. **Resuelta (usuario, 2026-11-27): plazas por subzona** (regla 8). Solo edificios en el MVP; el esquema admite que un tipo de subzona declare `m2_por_plaza` propio, apagado por defecto.
5. **Resuelta (usuario, 2026-11-27): reparto manual de trabajadores entre procesos.** No: reparto automático por cuellos de botella y prioridades por proceso.
6. **Resuelta (usuario, 2026-11-27): dueño del panel de zona** (regla 12; pregunta 7 de `colonos/atributos-y-habilidades`). `produccion/zonas`; `interfaz/capas-de-informacion` solo lo presenta y el dato de habilidad lo da atributos. Atributos ya lo recoge (su pregunta 7 y su sección de interfaz).
7. **Resuelta (usuario, 2026-11-27): qué cuenta como «algo que no sea almacenamiento»** (regla 9). Todo lo colocado: un edificio desde que se coloca (aunque esté en obra) y una subzona de otro tipo desde que se delimita.
8. **Resuelta (usuario, 2026-11-27): «ver qué falta» y sugerencias** (regla 7). El panel dice qué le falta a cada proceso presente (estado), sin sugerencias proactivas ni avisos.
9. **Resuelta (usuario, 2026-11-27): superficie mínima de `pila_exterior`** (Parámetros). 4 m², sin lado mínimo.

Tras la primera revisión (`revisiones.md`), el usuario resolvió el 2026-11-27 (la recomendación) las decisiones D1 a D12; ya están aplicadas en las reglas, F1, F2, casos límite y parámetros:
10. **Resuelta (usuario, 2026-11-27): D1** estado de un proceso, orden fijo (regla 7).
11. **Resuelta: D2** el ancla cuenta terminada y por tipo (regla 7, F2).
12. **Resuelta: D3** edificio sobre subzona, se rechaza nombrándola (reglas 3 y 6).
13. **Resuelta: D4** contigüidad de 4 vecinos (regla 1; almacenamiento, regla 1, ya lo recoge).
14. **Resuelta: D5** superficie interior = planta a ras de suelo en celdas enteras (regla 6, F1).
15. **Resuelta: D6** subzona En retirada: sin capacidades desde que empieza; cuenta para local/general hasta desaparecer (reglas 7 y 9).
16. **Resuelta: D7** reducir a 0 celdas se rechaza (regla 4).
17. **Resuelta: D8** superficie mínima solo al delimitar (regla 3).
18. **Resuelta: D9** aviso del validador si el edificio mínimo es menor que `m2_por_plaza` (Parámetros).
19. **Resuelta: D10** local/general y plazas se calculan al leer, sin guardar (reglas 9 y 11).
20. **Resuelta: D11** criterios de `pruebas.md` reescritos y casos nuevos de F2.
21. **Resuelta: D12** «plaza de trabajo»; `colonos/trabajo` unifica con los puestos de obras (regla 8).

Contra almacenamiento (aprobada) no hay preguntas: **se confirma** su contrato tal cual, y almacenamiento ya lo da por confirmado.

### Modelo de trabajo (decisión del usuario, 2026-11-27)
El usuario aprobó el modelo de zonas urbanas, zonas de explotación y trabajadores (`propuesta-modelo-de-trabajo.md`) con las recomendadas de sus 19 preguntas, salvo las siguientes. Aplicado a esta especificación el 2026-11-27 (ver `revisiones.md`):
- **Pregunta 7 (ocio):** un genérico sin zona de explotación o con la explotación agotada está en **ocio** y no se desasigna; se avisa como estado del edificio (regla 8).
- **Pregunta 10:** las zonas de explotación **no se solapan nunca** (reglas 1 y 14).
- **Pregunta 12:** una zona de explotación se asigna **siempre a mano**, a **edificios de trabajadores**, salvo el botón «crear zona» (reglas 14 y 15).
- **Pregunta 13:** si el aforo no alcanza, por prioridad y, en empate, el proceso; **siempre queda como mínimo 1 genérico** (regla 8, F3).
- **Pregunta 14:** el Bosque de difuntos es un **tercer tipo de zona** (regla 17).
- Recomendadas: 1 (constructores del dominio construcción y del campamento), 2 (acarreo mixto), 3 (aforo del campamento que se descuenta), 4, 5, 6, 8, 9 (comida de la jornada del edificio de trabajadores, de la fuente más cercana a él), 11 (exclusión derivada), 15, 16, 17, 18 (en el MVP se construyen más casetas, sin ampliar), 19 (dominio y categoría separados).

### Segunda ronda (usuario, 2026-11-28)
Resuelve las tres propuestas que dejó la aplicación del modelo (antes «Por confirmar»):
- **P-A. Genéricos por edificio (resuelta, Q1).** Los genéricos solo hacen la tarea genérica de su dominio en las zonas de explotación asignadas; no se reparten entre edificios ni los llenan; los edificios de proceso solo tienen sus específicos. Cambio posterior (decisión del usuario, 2026-11-28, Q1, opción a): se **elimina** `G(e)`; los genéricos son de la zona urbana, trabajan en todas las zonas de explotación asignadas a cualquiera de sus edificios de trabajadores y F3 y F5 no reparten por edificio.
- **P-B. Campamento sin edificio (resuelta, Q2).** El campamento cuenta como edificio de trabajadores con asignación manual y «crear zona».
- **P-C. Solape del Bosque de difuntos (resuelta, Q3).** No solapa ninguna zona.
- **Q6 y Q5.** Un genérico en ocio no cambia de puesto; ocio es el estado que gestiona `colonos/ocio` (en el MVP pasean).
- **Q11.** `extraccion` con casillas por material; colocar un edificio nunca se rechaza por una zona de explotación.

### Por confirmar
Nada abierto.
