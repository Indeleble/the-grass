---
titulo: Zonas
sistema: produccion/zonas
estado: aprobado
fecha: 2026-11-27
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/00-vision/borradores/zone-system.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/logistica/almacenamiento/especificacion.md, docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md, docs/10-sistemas/ecologia/vegetacion/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md, ./pruebas.md]
---

# Zonas

## Resumen
Una **zona** es un trozo de mapa que el jugador delimita para decir «aquí se trabaja»; no hace nada por sí sola. Su función **emerge de lo que contiene**: las **subzonas** (superficies exteriores con una función: una pila donde guardar, un área donde recolectar, una mesa de corte) y los **edificios** (que dan plazas de trabajo según su tamaño). Esta especificación define qué es una zona, cómo se delimita y se edita, qué cuenta como contenido, cómo la zona calcula su función (las **capacidades** que suma y los **procesos** que quedan operativos), cuántas **plazas de trabajo** da (F1), y cuándo un almacenamiento es **local** o **general** (contrato con `logistica/almacenamiento`, que aquí se confirma).

Zonas es el **contenedor y el índice**: no define qué se produce (eso es de `produccion/recoleccion` y `produccion/procesos-y-subproductos`), ni cómo es un edificio (`construccion/edificios`), ni quién ocupa cada plaza (`colonos/trabajo`), ni cómo se mueve lo producido (`logistica/transporte`). Les da un sitio común donde declararse y les deja requisitos concretos (más abajo).

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `mundo/generacion-del-mapa (aprobada: rejilla y límites del mapa), produccion/recursos-y-materiales (aprobada: el productor declara su zona)` · Contrato con: `logistica/almacenamiento (aprobada), construccion/edificios, produccion/recoleccion, produccion/procesos-y-subproductos, colonos/trabajo (sin especificación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** `(P)`: propuesta de esta especificación, para revisar con atención. Las preguntas de esta especificación están todas resueltas por el usuario (2026-11-27; ver «Preguntas abiertas»). **Provisional**: contrato con un sistema que aún no tiene especificación. «(decisión del usuario, fecha)»: ya decidido en otro documento y aquí no se reabre.

## Origen en la descripción
- §4 Zonas y producción: «El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene. Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- §4 Edificios: «El tamaño condiciona la capacidad de trabajo.»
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
El jugador **dibuja** una zona sobre el terreno, **dibuja dentro** las subzonas que quiere y **coloca** edificios; con eso, la zona suma lo que puede hacer y los colonos libres ocupan sus plazas solos. No hay un «modo» de zona que se elija: una zona de tala es una zona con un edificio de trabajadores, un área donde recolectar y una pila; si el jugador le quita la pila, sigue talando y la leña queda en montones.

La zona responde a tres preguntas, y solo a esas:
1. **¿Qué hay en ella?** Sus celdas, sus subzonas y sus edificios, cada cosa con su dueño de reglas (almacenamiento, recolección, edificios…).
2. **¿Qué puede hacer?** Las capacidades que suma lo que contiene y qué procesos quedan operativos (regla 7).
3. **¿Cuánta gente emplea?** Las plazas de sus edificios (F1).

Y publica a los demás: de qué zona es cada cosa, si cada almacenamiento es local o general, y qué plazas y procesos tiene.

**Zona de producción y zona de agua o de isla.** En otros documentos «zona» también es un trozo de terreno cualquiera (zona modificada, zona aislada de `logistica/caminos` o de avisos). Aquí «zona» es siempre la de este documento: la que delimita el jugador.

## Fantasía del jugador
La del urbanista de SimCity que dibuja un rectángulo y lo ve poblarse, pero con el principio de este juego: **dibuja la intención y el mundo la cumple**. Pinta una zona junto al soto, coloca un edificio de trabajadores 4×4 y una pila a su lado, y unos días después ve a cuatro colonos ir y venir, y la leña crecer en la pila. Si le quita la pila, ve los montones en el suelo. Si añade un área de corte, ve las tablas.

Lo que ve del sistema es **lo que hay en el mundo**: el edificio, la pila, el suelo despejado, los colonos. Los límites de la zona solo existen mientras mira con la herramienta o la capa de zonas: no hay vallas ni carteles (principio transversal). Una zona delimitada y vacía no se ve, porque no ha pasado nada en el mundo.

Lo que nunca debe sentir: que tiene que asignar colonos a mano o repartirlos entre procesos con deslizadores (pilar 2); que la zona «avisa» de lo que podría pasar o le sugiere qué hacer (principio transversal); que una producción se pierde por no tener el recipiente adecuado (pilar 3).

## Diseño detallado

### Reglas

1. **Qué es una zona.**
   - Una zona es un conjunto de **celdas** del mapa con un identificador de texto estable, un nombre opcional puesto por el jugador y una **etiqueta de tipo** (regla 2). Es una **delimitación, no una obra**: no cambia el terreno, no cuesta nada ni tarda, y no tiene aspecto en el mundo (Requisitos visuales). Las obras que haya dentro (preparación de una pila, construcción de un edificio) son de quien las encarga.
   - **Contigüidad** (P; mismo criterio que `logistica/almacenamiento`, regla 1: decisión del usuario, 2026-11-27): las celdas deben ser contiguas **solo al delimitar o ampliar**, y contiguas quiere decir **de 4 vecinos**: dos celdas son vecinas si comparten un lado; la diagonal no cuenta (decisión del usuario, 2026-11-27, D4; `logistica/almacenamiento`, regla 1, ya dice lo mismo). Después, reducir (regla 4) puede dejarla en trozos: sigue siendo una sola zona con el mismo contenido.
   - **Una celda pertenece como mucho a una zona** (decisión del usuario, 2026-11-27). Una zona nueva o una ampliación que incluye celdas de otra zona se rechaza con un error que las nombra.
   - **Sin restricción física propia** (P). Una zona puede incluir cualquier celda del mapa: con agua (el juego valida la física, no el estado del agua: principio transversal), en pendiente, con un camino, con plantas, con un montón, con un acopio u obras en curso. Lo que se pueda hacer **dentro** lo decide cada contenido con sus reglas (regla 5 para subzonas, regla 6 para edificios). Una zona no corta el paso ni cambia nada de lo que contiene o cruza (caminos, agua).
2. **Tipo de zona** (decisión del usuario, 2026-11-27). Cada zona lleva una etiqueta de tipo de una lista en `data/`: producción, vivienda, almacenamiento, social, genérica (borrador, §Zona). Es **orientativa**: da color y nombre a la zona en la capa de zonas y ordena la paleta de subzonas y edificios que le ofrece la herramienta; **no tiene ningún efecto en la simulación** (ni en capacidades, plazas ni en local o general). Cambiarla es un comando sin consecuencias. Un mod puede añadir etiquetas.
3. **Subzonas.**
   - Una subzona es un conjunto de celdas **exteriores** (sin muros ni tejado) dentro de **una** zona, con un **tipo de subzona** de `data/`. Es la «subzona» del borrador.
   - Cada tipo declara: un ID de texto estable; un nombre visible; el **sistema dueño** de su comportamiento (almacenamiento, recolección, procesos…); su `superficie_minima_m2`; las **capacidades** que otorga a la zona (regla 7); las **restricciones de colocación** propias (por ejemplo, las de la regla 8 de almacenamiento); y, si la hay, la obra de preparación que encarga al delimitarse (como en almacenamiento, regla 8). Zonas define el esquema; los valores de cada tipo los pone su dueño.
   - **Contención y no solape** (P): todas las celdas de una subzona están en su zona; dos subzonas no comparten celda; una subzona no se coloca sobre un edificio. Un mod puede añadir tipos. El caso inverso, colocar un edificio sobre una subzona existente, se rechaza (regla 6).
   - **Contigüidad**: al delimitar o ampliar, como la zona (regla 1: 4 vecinos).
   - **Superficie mínima**: `superficie_minima_m2` se exige **solo al delimitar**, como la contigüidad (decisión del usuario, 2026-11-27, D8). Una reducción posterior o el vaciado de celdas por una obra pueden dejar la subzona por debajo; sigue existiendo mientras tenga alguna celda.
   - **MVP.** Zonas solo cierra el tipo `pila_exterior` (el único de almacenamiento, aprobado). Los tipos de recolección y de procesos los declarará cada sistema cuando se especifique (requisitos más abajo); las pruebas usan tipos de prueba.
4. **Editar y borrar** (todo son comandos del jugador; regla 11).
   - **Ampliar** una zona o una subzona: celdas nuevas contiguas a alguna celda y libres de la zona ajena (reglas 1 y 3). La ampliación de una subzona de almacenamiento sigue la regla 12 de almacenamiento (preparación de las celdas nuevas).
   - **Reducir** una zona: **no se pueden quitar celdas que sean de una subzona o de un edificio**; el comando se rechaza nombrándolas. El jugador reduce o retira antes lo que hay. Así la zona nunca deja huérfano a su contenido ni tira nada (pilar 3). **Reducir una zona hasta 0 celdas se rechaza**; para quitarla entera se usa «borrar» (decisión del usuario, 2026-11-27, D7). Los trozos vacíos que deja una reducción se quitan reduciendo. Reducir una subzona es de su dueño (para almacenamiento, regla 12 de almacenamiento: celdas en retirada).
   - **Borrar una subzona**: la retira su dueño (para almacenamiento, «retirar», regla 12 de almacenamiento: contrato). La subzona sigue siendo de la zona mientras existe.
   - **Borrar una zona** (decisión del usuario, 2026-11-27): solo si no contiene **ninguna** subzona ni edificio; si no, se rechaza diciendo qué contiene. La interfaz ofrece «retirar todo el contenido» como un gesto que emite los comandos de retirada de cada subzona (Requisitos de interfaz); los edificios se desmantelan con `construccion/obras`.
   - Cambiar la etiqueta de tipo o el nombre: sin condiciones.
5. **Dónde se pone una subzona.** Al delimitar, zonas aplica **sus** reglas (contención, no solape, contigüidad, `superficie_minima_m2`) **junto con** las restricciones de colocación del tipo (contrato con almacenamiento: su regla 8). Si falla alguna, se rechaza con un error que nombra la celda y la causa. Zonas **no** valida el estado del agua, la pendiente ni la vegetación por su cuenta: lo que el tipo exija lo dice el tipo.
6. **Edificios en una zona.**
   - Un edificio colocado pertenece a la zona en la que se coloca. **Todas** sus celdas deben estar en esa zona; un edificio a caballo de dos zonas, o de una zona y suelo sin zona, se rechaza (P). **Un edificio no se coloca sobre una subzona existente**: se rechaza nombrando la subzona, simétrico a la regla 3; el jugador reduce o retira antes la subzona (decisión del usuario, 2026-11-27, D3). Cómo es el edificio, cómo se construye y qué función tiene son de `construccion/edificios` y `construccion/obras`.
   - Ampliar un edificio hasta salir de su zona se rechaza hasta que se amplíe la zona (P; propuesta a edificios).
   - Zonas lee de cada edificio: su zona, su tipo, su **función** (de trabajo o no), su superficie interior en m² (el área de la **planta interior a ras de suelo**, contada en celdas enteras por el área de la celda; las plantas altas quedan como requisito a `construccion/edificios`; la aritmética exacta, en enteros, la fija el ADR; decisión del usuario, 2026-11-27, D5), si está terminado, y las capacidades que otorga (regla 7). No le dice cómo se construye.
7. **Función emergente: capacidades y procesos operativos** (P).
   - Cada tipo de subzona y cada tipo de edificio declara en `data/` las **capacidades** que otorga a su zona: IDs de texto de una lista cerrada y ampliable por mods (`almacenar`, `cortar`, `recolectar`…; las define el sistema dueño).
   - **Capacidades de la zona** = unión de las capacidades de todo lo que contiene (F2). Una subzona cuenta desde que se delimita si su dueño no dice otra cosa (En preparación cuenta como presente pero su dueño puede declararla no funcional); un edificio cuenta cuando está **terminado**. Una subzona **En retirada deja de contar** sus capacidades desde que empieza la retirada (su dueño la declara no funcional); para local o general sigue contando hasta que desaparezca (regla 9; decisión del usuario, 2026-11-27, D6).
   - **El elemento ancla cuenta con la misma regla** que las capacidades (un edificio, cuando está terminado; una subzona, desde que se delimita salvo lo que diga su dueño, y no mientras está En retirada) y se compara **por tipo**: «hay en *z* algún elemento del tipo `ancla(p)` que cuenta» (decisión del usuario, 2026-11-27, D2).
   - Cada **proceso** (recolección, procesos y subproductos: los define cada uno) declara sus **requisitos**: su elemento ancla (el tipo de edificio o de subzona donde ocurre) y las capacidades que necesita. Un proceso está **operativo** en una zona cuando se cumplen todos sus requisitos y la zona tiene al menos una plaza de trabajo (F2).
   - El proceso **no** exige «tener dónde guardar» salvo que su dueño lo declare como requisito. El hueco para lo producido lo lee el productor de almacenamiento (regla 5, almacenamiento) y decide si para.
   - **Estado de un proceso en una zona** (solo consulta, para el panel): *Operativo*; *Falta el elemento ancla* (no hay en la zona un elemento del tipo del ancla que cuente); *Falta una capacidad* (cuál); *Sin plazas* (`plazas_zona(z) = 0`: ningún edificio de trabajo terminado da al menos una plaza, también un edificio terminado menor que `m2_por_plaza`); *Detenido por el productor* (lo decide su dueño; por ejemplo, sin hueco). Los estados dicen lo que es ahora, nunca lo que podría pasar.
   - **Orden fijo** (decisión del usuario, 2026-11-27, D1): *Falta el elemento ancla* → *Falta una capacidad* → *Sin plazas* → *Detenido por el productor*. El estado es **el primero que falla**; el panel lista, además, todo lo que falta.
   - La **prioridad entre procesos** de una zona (baja, normal, alta; borrador §Prioridades de producción) es una condición por proceso y por zona, y la define y aplica `produccion/procesos-y-subproductos`. Zonas solo da el sitio donde se fija: el panel de la zona (regla 12).
8. **Plazas de trabajo** (borrador §Capacidad de trabajadores; Desc §4: «el tamaño condiciona la capacidad de trabajo»). **Término** (decisión del usuario, 2026-11-27, D12): en este documento «plaza» es siempre **plaza de trabajo** de una zona; no es la plaza de vivienda de `colonos/necesidades` ni la plaza de un tramo de obra (`construccion/obras`, F1), que obras publica a trabajo como «puestos de obra». `colonos/trabajo` unificará plazas de obras y de zonas como puestos al especificarse.
   - Cada edificio de trabajo **terminado** da `floor(A / m2_por_plaza)` plazas a su zona (F1), con `m2_por_plaza` de su tipo (P: 4 m² por plaza, del borrador). La zona suma las de todos sus edificios.
   - Una **plaza** es capacidad de empleo de la zona, **no** un puesto concreto: qué tarea hace en cada momento quien la ocupa (talar, cortar, llevar) lo reparte `colonos/trabajo` entre los procesos operativos de la zona según sus prioridades y los cuellos de botella (borrador §Distribución interna). Zonas **no** reparte ni asigna.
   - **Asignación.** Los colonos libres ocupan las plazas **solos** (Desc §6), por `colonos/trabajo`, con el atributo principal del tipo de trabajo (que declara el proceso: `colonos/atributos-y-habilidades`). Zonas publica las plazas totales y quién las ocupa lo publica trabajo.
   - Una zona con menos colonos que plazas funciona con los que tiene; una con más plazas que colonos libres tiene plazas vacías, sin más consecuencia (la eficiencia y el rendimiento de un puesto son de `colonos/trabajo`, sin duplicarlos aquí: borrador §Capacidad y eficiencia, C13).
   - Cuántas plazas da un tipo de subzona por sí misma (bancales, corral): en el MVP, nada; solo los edificios dan plazas (decisión del usuario, 2026-11-27). El esquema admite que un tipo de subzona declare un `m2_por_plaza` propio, apagado por defecto, para cuando agricultura lo pida.
9. **Local y general** (contrato con `logistica/almacenamiento`, regla 4; **confirmado sin cambios**).
   - Para cada almacenamiento (subzona de tipo de almacenamiento) de la zona *z*: es **local** si *z* contiene algo que no sea almacenamiento, y **general** si *z* solo contiene almacenamientos.
   - «Algo que no sea almacenamiento» (decisión del usuario, 2026-11-27): cualquier **edificio colocado** (aunque su obra no haya terminado) o **subzona de otro tipo** (desde que se delimita). Lo decide el contenido, **no** la etiqueta de tipo de la zona (regla 2): una zona etiquetada «almacenamiento» con un edificio de trabajadores es local.
   - Es **estado derivado que se calcula al leerse, sin guardarse** (decisión del usuario, 2026-11-27, D10): no hay paso de retraso, porque quien lo lee ve siempre el contenido vigente. «Publicarlo» a almacenamiento es una **notificación** de que ha podido cambiar (se coloca o se quita un edificio, se delimita o se retira una subzona); cómo se concreta lo fija el ADR. Una subzona En retirada cuenta como contenido hasta que desaparece (D6). Pasar de local a general, o al revés, **no cambia la prioridad ya fijada**: la prioridad por defecto solo se aplica al crearse (almacenamiento, regla 6 y contrato).
10. **Producción «en una zona»** (contrato con almacenamiento, regla 4, y recursos, regla 9). Un productor (recolección, procesos) declara su **zona** al producir. Zonas no mueve ni crea nada: da a almacenamiento la lista de sus locales de esa zona (por identificador) y el productor y almacenamiento hacen el resto (almacenamiento elige entre los locales con hueco: mayor prioridad, después el más cercano en línea recta a la celda donde se produce, después el menor identificador; su regla 4). Lo que se produce en una zona sin local con hueco queda como montón en su celda: nada se pierde.
11. **Ritmo y determinismo.**
    - Zonas **no avanza por tick ni por día**: su estado cambia solo con comandos y eventos. Capacidades, plazas y local o general se calculan **a partir del estado, al leerse, y no se guardan** (regla 9, D10).
    - Todo cambio (delimitar, ampliar, reducir, etiquetar, borrar, delimitar o editar subzonas, colocar edificios) es un **comando** emitido en el paso *k* y aplicado en la fase 1 del paso *k* + 1, en el orden total de `partida/tiempo`. Un comando que ya no es posible al aplicarse (dos zonas que quieren la misma celda en el mismo paso) se rechaza sin cambios: gana el primero en el orden.
    - **Confirmar** (borrador §Cómo abre el jugador el editor): la herramienta acumula los cambios y emite sus comandos al confirmar. Hasta entonces nada se envía a la simulación.
    - Los empates y las listas se ordenan por identificador: zonas, subzonas, edificios, celdas.
12. **Panel de la zona** (editor de zona; borrador §Cómo abre el jugador el editor de zona; dueño: `produccion/zonas`; resuelve la pregunta 7 de `colonos/atributos-y-habilidades`, decisión del usuario, 2026-11-27). Un clic dentro de una zona, con la herramienta o la capa abiertas, abre su panel. Es **de consulta y de comandos de zona**, no de gestión de colonos:
    - lo que contiene (subzonas con su estado, edificios);
    - sus **capacidades**;
    - sus **plazas** (totales y ocupadas) y quién las ocupa con su habilidad en la categoría del puesto (el dato lo da `colonos/atributos-y-habilidades`; el panel nunca asigna);
    - cada **proceso** con su estado y, si no está operativo, **qué le falta** (regla 7);
    - por cada almacenamiento: local o general (regla 9) y su ficha (de almacenamiento);
    - las prioridades por proceso (de `procesos-y-subproductos`).
13. **Lo que el jugador no puede hacer:** asignar un colono a una zona o a un puesto, repartir colonos entre procesos, mover o crear recursos, ni forzar que una zona «sea» de un tipo de función (Desc §3, §6, §9; pilar 2). Actúa con zonas, subzonas, edificios y prioridades.

### Estados y transiciones
Una zona **no tiene estados propios**: existe o no existe, y lo demás se deriva de su contenido. Cada subzona tiene los estados de su dueño (para almacenamiento: En preparación, Activo, Con agua, En retirada…) y cada edificio, los suyos.

| Cosa | Cuándo existe | Deja de existir cuando |
|---|---|---|
| Zona | Desde que se aplica el comando de delimitar | El jugador la borra, estando sin subzonas ni edificios (regla 4) |
| Subzona | Desde que se aplica el comando de delimitar | Su dueño la termina de retirar (para almacenamiento: queda vacía, sin reservas ni compromisos, tras «retirar»), o la reducción le quita todas sus celdas y termina su retirada |
| Plaza | Mientras el edificio de trabajo está terminado | Termina el desmantelamiento del edificio (mientras dura, el edificio sigue funcionando: `construccion/obras`, regla 10) o deja de estar terminado |

Estado **derivado** de un proceso en una zona: ver regla 7.

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Zonas no escribe en las existencias.

| Sistema | Zonas recibe | Zonas da | Dueño de la interfaz |
|---|---|---|---|
| logistica/almacenamiento (aprobada) | Estado y celdas de cada almacenamiento; retirada terminada; celdas que salen por una obra (su regla 14) | Delimitación y celdas de las subzonas de almacenamiento, zona dueña, local o general, restricciones de la regla 8 aplicadas, lista de locales de una zona | Zonas: geometría, pertenencia y clasificación. Almacenamiento: todo lo demás (contrato, abajo) |
| produccion/recursos-y-materiales (aprobada) | Nada | La zona donde se produce (el productor la declara), para «el almacén de su edificio o zona» (regla 9) | Recursos: nacimiento y existencias |
| mundo/generacion-del-mapa (aprobada) | La rejilla de celdas y los límites del mapa (para validar que las celdas existen) | — | Generación |
| construccion/edificios (sin especificación) | Zona, tipo, función, superficie interior, terminado, capacidades de cada edificio | Qué zona contiene un edificio; rechazo si cruza zonas (regla 6) | Edificios: forma, función y construcción. Zonas: dónde está |
| construccion/obras (borrador) | Obras de preparación de las subzonas y estado de las obras de edificios | Las celdas de las obras en curso | Obras |
| produccion/recoleccion, produccion/procesos-y-subproductos (sin especificación) | Sus tipos de subzona, sus procesos con requisitos, su estado «detenido por el productor» y su zona al producir | Capacidades de la zona, plazas, estado de cada proceso, zona de producción | Ellos: producir y parar. Zonas: dónde y con qué se puede |
| colonos/trabajo (sin especificación) | Quién ocupa cada plaza | Plazas totales por zona y los procesos operativos | Trabajo: asignación y reparto. Zonas: plazas |
| colonos/atributos-y-habilidades (aprobada) | Habilidad por categoría de los ocupantes, para el panel | — | Atributos (el dato); zonas (el panel; decisión del usuario, 2026-11-27) |
| logistica/transporte (sin especificación) | — | Zona de cada almacenamiento y de cada edificio (para las rutas intra-zona) | Transporte |
| mundo/terraformacion, logistica/caminos (aprobadas) | Aviso de celdas cambiadas (obra terminada) | Nada: una zona no limita obras; si una obra pisa una subzona de almacenamiento, rige la regla 14 de almacenamiento y zonas solo actualiza las celdas | Terraformación y caminos |
| ecologia/vegetacion (aprobada) | — | Nada propio. La recolección de plantas dentro de una zona (tala) es de recolección | Vegetación |
| partida/tiempo (aprobada) | Orden de los comandos y fases (regla 11) | — | Tiempo |
| interfaz/herramientas-de-trazado (extensión; por diseñar), interfaz/avisos | Comandos del jugador | Estado de zonas, subzonas y procesos | Interfaz |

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
| produccion/recoleccion | Declarar un tipo de subzona de **área de recolección** (exterior, dentro de una zona) que delimita dónde recogen los colonos de esa zona (talar, cazar, recoger). Sin un área, un puesto no sale a recolectar por todo el mapa: el jugador crea la condición dibujando el área. Declarar las capacidades y requisitos de cada proceso (regla 7) y qué atributo principal usa (regla 8). Declarar su zona al producir (regla 10) |
| produccion/procesos-y-subproductos | Declarar sus procesos con su **elemento ancla** (el edificio o la subzona de corte, de secado, de compostaje) y sus capacidades requeridas; las **prioridades** baja, normal y alta por proceso y por zona (borrador §Prioridades de producción) y su aplicación; que un subproducto sin almacenamiento queda como montón suelto, nunca se pierde (pilar 3) |
| construccion/edificios | Dar a zonas por edificio: superficie interior, función (de trabajo o no), si está terminado y qué capacidades otorga; declarar el **tamaño mínimo del edificio de trabajo** (el borrador dice 4×4 m, 16 m²: pregunta suya) y que un edificio no puede cruzar zonas ni ampliarse fuera de ellas |
| colonos/trabajo | Tomar las **plazas** de zonas y asignar solos a los colonos libres (Desc §6); repartir a los ocupantes entre los procesos operativos según sus prioridades; la fórmula única de eficiencia (borrador §Capacidad y eficiencia); publicar quién ocupa cada plaza para el panel |
| logistica/transporte | Tomar de zonas la zona de cada edificio y almacenamiento; los transportistas y su ocupación (rol, plazas) los define su sistema, que declarará qué edificio o subzona los aloja |
| interfaz/herramientas-de-trazado (extensión) | Requisitos de interfaz de abajo |
| ecologia/reforestacion (fuera del MVP) | Si la plantación por zonas usa zonas de este sistema, será un tipo de subzona (vivero, área de plantación) declarado por ese sistema |

## Fórmulas

### F1. Plazas de un edificio de trabajo
`plazas(e) = floor( A(e) / m2_por_plaza[t(e)] )` si *e* está terminado y es de trabajo; 0 si no. `plazas_zona(z) = Σ_e∈z plazas(e)`. `A(e)` es el área de la planta interior a ras de suelo, en celdas enteras por el área de la celda (regla 6); la aritmética es entera (ADR), de modo que la frontera exacta (16 m² con `m2_por_plaza` = 4) da 4 y nunca 3 por coma flotante.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| A(e) | decimal (aritmética exacta: ADR) | ≥ 0 | m² | edificios | Superficie interior del edificio *e*: celdas enteras de la planta a ras de suelo × área de la celda |
| m2_por_plaza[t] | decimal (aritmética exacta: ADR) | > 0 (límite duro); 2–8 seguro | m²/plaza | data/ | Metros cuadrados que hacen falta por plaza en el tipo de edificio de trabajo *t* (P: 4, del borrador) |
| t(e) | ID | — | — | edificios | Tipo del edificio |

**Rango de salida:** entero ≥ 0, sin cota superior. Un edificio por debajo del tamaño mínimo de su tipo no existe (es de edificios); por debajo de `m2_por_plaza` da 0 plazas.
**Ejemplo (con `m2_por_plaza` = 4):**

| Edificio | A (m²) | Plazas |
|---|---|---|
| 4×4 m (mínimo) | 16 | 4 |
| 4×6 m | 24 | 6 |
| 6×6 m | 36 | 9 |
| 6×8 m | 48 | 12 |
| 5×5 m | 25 | 6 (floor 6,25) |

Dos edificios de 18 m² (4 plazas cada uno) dan 8; uno de 36 m², 9: partir un edificio **no** gana plazas, y el redondeo hacia abajo lo hace perder alguna.

### F2. Capacidades y proceso operativo
`capacidades(z) = ⋃ capacidades(x)` para cada subzona y cada edificio terminado *x* de *z* que cuenta (subzona: desde que se delimita, salvo lo que diga su dueño y salvo En retirada).
`operativo(p, z) = hay x ∈ z que cuenta con tipo(x) = ancla(p) ∧ requisitos(p) ⊆ capacidades(z) ∧ plazas_zona(z) ≥ 1 ∧ ¬detenido_por_productor(p, z)`. El estado mostrado es el primero que falla en el orden de la regla 7.

**Rango de salida:** `capacidades` es un conjunto (no hay cuenta: dos pilas dan `almacenar` una vez); `operativo` es verdadero o falso. La cantidad de trabajo que hace un proceso es de trabajo y de procesos, no de esta fórmula.
**Ejemplo (borrador, zona maderera):** solo una pila → capacidades {almacenar}, plazas 0, ningún proceso operativo (nadie tala, pero si alguien talara, la leña nacería en la pila: regla 10). Añade un edificio 4×4 → plazas 4; con un área de recolección con capacidad `recolectar` y el proceso `talar` que la pide, `talar` es operativo. Añade una subzona con `cortar`: operativo `cortar`; los 4 colonos se reparten entre `talar` y `cortar` (de trabajo).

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

**Edificios y plazas**
- **Si un edificio cruza dos zonas o sale de la suya:** se rechaza al colocarlo o al ampliarlo (regla 6).
- **Si un edificio de trabajo está en obra:** no da plazas hasta terminarse; sí cuenta para «local» (regla 9). Si se desmantela, las plazas bajan en el mismo paso en que termina el desmantelamiento (obras, regla 10) y `colonos/trabajo` reasigna a quien sobre; zonas no hace nada más.
- **Si un edificio de trabajo terminado es menor que `m2_por_plaza`:** da 0 plazas y no es inerte por un fallo: sus procesos están *Sin plazas* si todo lo demás cumple. El validador avisa al arrancar de los tipos cuyo tamaño mínimo es menor que su `m2_por_plaza` (Parámetros).
- **Si faltan varias cosas a la vez** (por ejemplo, se desmantela el único edificio, que es ancla y da las plazas): el estado es el primero que falla en el orden de la regla 7 (*Falta el elemento ancla*); el panel lista todo lo que falta.
- **Si hay más colonos que plazas:** los sobrantes no trabajan en esa zona; si hay más plazas que colonos libres, hay plazas vacías. Ninguna de las dos cosas es un fallo ni un aviso (principio transversal).
- **Si una zona tiene un edificio de trabajo pero ninguna subzona ni capacidad que sus procesos pidan:** sus procesos están *Falta el elemento ancla* o *Falta una capacidad*; las plazas existen y trabajo no tiene tarea que darles.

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
  - *Más plazas que colonos:* no cuesta nada tener plazas vacías; el coste está en construir edificios grandes (edificios y obras).
  - *Cambiar la etiqueta de tipo para «activar» algo:* no hay nada que activar (regla 2).
- **Métricas de salud para el soak:** por día, número de zonas, subzonas y edificios; plazas totales y plazas ocupadas por zona; procesos operativos frente a presentes; almacenamientos locales y generales; comandos rechazados de zonas por causa; hash de zonas idéntico entre dos ejecuciones.

## Dependencias

**Zonas depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| mundo/generacion-del-mapa (aprobada) | Débil | Rejilla de celdas y límites del mapa | — |
| produccion/recursos-y-materiales (aprobada) | Fuerte (conceptual) | La zona de producción y «almacén de su edificio o zona» (regla 9) | — |
| logistica/almacenamiento (aprobada) | Fuerte | Subzona de almacenamiento, estado y celdas; local o general | Contrato confirmado (arriba) |
| construccion/edificios | Fuerte | Edificio: zona, superficie, función, terminado, capacidades | En validación, edificios de prueba declarados por comando |
| construccion/obras (borrador) | Débil | Obras de preparación (su regla 12) y de edificios; demolición (su regla 10) | En el modo de validación (su regla 14), la preparación termina en el paso siguiente |
| produccion/recoleccion, produccion/procesos-y-subproductos | Fuerte | Tipos de subzona, procesos, requisitos | Tipos y procesos de prueba |
| colonos/trabajo | Fuerte | Ocupantes de las plazas | Un doble de prueba que ocupa plazas |
| partida/tiempo (aprobada) | Débil | Orden de comandos y fases | — |

**Dependen de zonas:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| logistica/almacenamiento | Fuerte | Subzona, zona dueña, local o general | Aprobada | Sí (contrato confirmado, 2026-11-27) |
| produccion/recoleccion, produccion/procesos-y-subproductos | Fuerte | Capacidades, plazas, zona de producción | Sin especificación | Tendrán que listarlo |
| colonos/trabajo | Fuerte | Plazas, procesos operativos | Sin especificación | Tendrá que listarlo |
| construccion/edificios | Fuerte | Zona del edificio y restricciones | Sin especificación | Tendrá que listarlo |
| agricultura/cultivos, agricultura/ganaderia | Fuerte | Bancales y corrales como tipos de subzona | Sin especificación | Tendrán que listarlo |
| ecologia/reforestacion | Débil | Áreas de plantación | Sin especificación | Ídem |
| interfaz/herramientas-de-trazado (extensión) | Fuerte | Edición de zonas, subzonas y panel | Base aprobada; extensión por diseñar | Tendrá que listarlo |
| interfaz/avisos | Débil | Ninguno propio (zonas no avisa) | Aprobada | — |
| colonos/atributos-y-habilidades | Débil | Panel de zona (decisión del usuario, 2026-11-27) | Aprobada | Sí (su pregunta 7) |

## Parámetros (van a data/)
La carpeta o el fichero concreto los fija el ADR del esquema de datos. Todos los valores de abajo son propuestas (P).

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `m2_por_plaza` del tipo de edificio de trabajo (m²) | 4 | 2–8 | Los edificios grandes dan pocas plazas; el trabajo se estanca | Un edificio pequeño da plazas de sobra; la capacidad deja de depender del tamaño | F1; tamaño mínimo del edificio (edificios); colonos libres |
| `superficie_minima_m2` de `pila_exterior` (m²) | 4 | 1–16 | Una pila pequeña de leña ya no se puede delimitar | Pilas de un metro: ruido en el mapa | Regla 3; altura de pila; `horas_preparar_almacenamiento_por_m2` |

**Rangos y validación.** Límites duros (rechazan el arranque): `m2_por_plaza` ≤ 0; `superficie_minima_m2` < 0. Los rangos seguros son guía de balance (`/balance-check`), como en almacenamiento (decisión del usuario, 2026-11-27, pregunta 9).

**Validación al arrancar** rechaza: un tipo de subzona sin sistema dueño o con un dueño que no existe; con una capacidad que no está en la lista; con `superficie_minima_m2` negativa; un tipo de edificio de trabajo sin `m2_por_plaza` o con uno ≤ 0; un tipo de zona o de subzona duplicado; un proceso que pide una capacidad que ningún tipo otorga (aviso, no error: lo puede dar un mod); una etiqueta de zona sin nombre. **Aviso del validador** (no error; decisión del usuario, 2026-11-27, D9): un tipo de edificio de trabajo cuyo tamaño mínimo (de `construccion/edificios`) es menor que su `m2_por_plaza`, porque sus edificios darían 0 plazas.

**Contenido en `data/` (sin rango de balance):** las etiquetas de zona (ID, nombre, color: producción, vivienda, almacenamiento, social, genérica); la lista de capacidades; los tipos de subzona (para el MVP, solo `pila_exterior`, que declara almacenamiento) con su dueño, restricciones y capacidades.

**Parámetros de otras especificaciones que se enlazan y no se duplican:** tamaño mínimo del edificio de trabajo (edificios); `horas_preparar_almacenamiento_por_m2`, `altura_pila_m` y límites por defecto (almacenamiento); superficie de la celda (ADR del spike R-01/R-04/R-06).

**Para el modder:** puede añadir etiquetas de zona, tipos de subzona, capacidades y tipos de edificio con su `m2_por_plaza`, y ajustar los valores. Una subzona nueva solo sirve de algo si algún proceso pide su capacidad. Un mod de código no modifica zonas: envía los mismos comandos que el jugador.

## Requisitos visuales y sonoros
- **El mundo cuenta la zona; los límites, no** (principio transversal). Lo que el jugador ve de una zona activa es lo que hay en ella (edificios, pilas, suelo preparado, áreas de trabajo en uso, colonos). **Sin contorno persistente** ni marca de «esta es una zona de tala»: el contorno, las etiquetas y el color de las zonas y las subzonas se ven **solo** con la herramienta de zonas o la capa de zonas abierta, o mientras una obra de su contenido está en ejecución. Una zona vacía no se ve fuera de la herramienta.
- **En la capa o la herramienta:** cada tipo de zona y de subzona con **color, patrón y texto** (nunca solo color); las celdas de una zona con un borde único y sin zonas superpuestas; las celdas de una subzona en retirada con el patrón propio de almacenamiento; las celdas inválidas al delimitar, marcadas con su causa.
- **Greybox:** rectángulos y bordes de color por tipo, sobre el terreno; sin assets propios.
- **Presupuesto:** cientos de zonas y miles de subzonas sin caída de rendimiento, con el contorno dibujado solo cuando está abierto; la técnica (malla de contorno, rejilla, textura de índice) es del ADR (→ ADR).
- **Sonido:** ninguno propio. Los sonidos de delimitar o confirmar son de la interfaz general; los del trabajo, de cada proceso.

## Requisitos de interfaz
Es lo que zonas pide a la **extensión de zonas** de `interfaz/herramientas-de-trazado` (que la diseña el ux-designer; aquí solo se deja el requisito) y a los paneles. Nada de esto es un diseño de pantallas.
- **Herramienta de zonas:** delimitar una zona (rectángulo y forma libre), ampliarla y reducirla, ponerle nombre y etiqueta de tipo, y borrarla. Los cambios se acumulan y se aplican al **confirmar** (regla 11). Vista previa mientras se dibuja: las celdas inválidas con su causa (reglas 1, 3, 5); **sin validar el agua** (principio transversal).
- **Subzonas dentro de la zona:** la paleta de tipos de subzona sale de `data/`, ordenada por la etiqueta de la zona; delimitar, ampliar, reducir y retirar. Al delimitar un tipo con obra de preparación, la herramienta puede mostrar lo que declara su dueño (por ejemplo, las horas de preparación de almacenamiento), solo como dato, nunca como aviso de lo que podría pasar.
- **Colocar edificios:** lo hace la herramienta de edificios; zonas solo le pide que valide la regla 6.
- **Capa de zonas:** un modo de consulta que muestra contornos, etiquetas, tipos y subzonas (Requisitos visuales). Se abre y se cierra a voluntad; no es un aviso.
- **Panel de zona** (regla 12): con un clic en una zona. Estados siempre con texto. Los procesos que no operan muestran **qué les falta** y nada más: no sugerencia, no predicción (decisión del usuario, 2026-11-27).
- **Retirar todo el contenido de una zona:** un gesto que emite los comandos de retirada de cada subzona; los edificios se desmantelan por separado.
- **Avisos:** zonas **no tiene avisos propios**. Una zona sin plazas cubiertas o sin pila no es un estado crítico: se ve en el mundo y en el panel.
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
