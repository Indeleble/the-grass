---
titulo: Almacenamiento
sistema: logistica/almacenamiento
estado: aprobado
fecha: 2026-12-30
relacionados: [docs/00-vision/descripcion-del-juego.md, docs/00-vision/pilares.md, docs/10-sistemas/mapa-de-sistemas.md, docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md, docs/10-sistemas/mundo/terraformacion/especificacion.md, docs/10-sistemas/logistica/caminos/especificacion.md, docs/10-sistemas/agua/hidrologia/especificacion.md, docs/10-sistemas/partida/tiempo/especificacion.md, ./pruebas.md, ./revisiones.md]
---

# Almacenamiento

> **Cambio admin 2026-12-30** (decisión del usuario del 2026-12-30: «la comida se estropea» y «el nopal tiene dos caras»; `production/informes/cambios-de-diseno/impacto-2026-12-30-comida-y-nopal.md`). Aparece la despensa y la condición de guarda «cubierto» (reglas 2, 11 y 16). Vale para cuando entren plantas y colonos: el MVP sigue siendo solo hierba. Datos y código, pendientes en `production/epics/comida-y-nopal.md`. Las cifras nuevas son cuentas de papel, sin medir en el juego.

## Resumen
Los almacenamientos son los sitios donde la colonia guarda lo que produce para poder usarlo: lo que está en un almacenamiento cuenta en las existencias y se puede reservar; lo que está en un montón suelto, no (`produccion/recursos-y-materiales`, reglas 7 a 9). Esta especificación define qué es un almacenamiento, dónde se pone, cuánto cabe (con el factor de apilado de cada recurso), y las dos condiciones con las que el jugador lo gobierna: el **límite** por recurso y la **prioridad**. No mueve nada: dice qué quiere recibir cada almacenamiento y qué le sobra, y `logistica/transporte` lo mueve.

En el MVP hay un solo tipo, la **pila exterior**, que guarda madera, leña y residuo vegetal (decisión del usuario, 2026-11-26), para que la leña llegue al calor mínimo de `colonos/necesidades`. El esquema admite más tipos y más recursos por datos.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `produccion/recursos-y-materiales (aprobada), produccion/zonas (contrato confirmado), construccion/obras (preparación; enlazada), agua/hidrologia (débil), mundo/terraformacion (débil: criterios compartidos), partida/tiempo (débil)` · Pilares: `Pilar 3. Nada desaparece; Pilar 2. Condiciones, no órdenes; Principio transversal. El estado del mundo se ve en el mundo`

**Marcas.** «(decisión del usuario, fecha)»: decidido por el usuario. `(P)`: propuesta de esta especificación, para revisar con atención. `[PREGUNTA n]`: sin decidir; todas se repiten en «Preguntas abiertas». **Provisional**: contrato con un sistema que aún no tiene especificación. El 2026-11-27 el usuario resolvió las siete preguntas con la opción recomendada: donde el texto dice «(decisión del usuario, 2026-11-27)» ya no es propuesta; lo que sigue siendo provisional es lo que depende de `logistica/transporte` (`produccion/zonas` está confirmado y `construccion/obras` está enlazado). La propagación a recursos, terraformación y caminos ya está aplicada en esas especificaciones (comprobado en la primera revisión, 2026-11-27).

## Origen en la descripción
- §4 Zonas y producción: «El jugador delimita zonas; su función emerge de las subzonas y edificios que contiene. Cada proceso deja subproductos con destino. El almacenamiento es local y global.»
- §3 Día a día: «fija prioridades y límites de stock […] los transportistas unen los almacenes. El jugador no mueve recursos a mano.»
- Pilar 2 («Cumple: fijar un límite de stock y dejar que los transportistas resuelvan»), pilar 3 («No cumple: un recurso que aparece de la nada en un almacén») y principio transversal.
- Borradores: `zone-system.md` §Almacenamiento: Local y Global, §Límites de stock (trazabilidad, filas 415 a 418 y 424); `logistics.md` §Transportistas; `tools.md` §Propiedad y Almacenamiento (solo como extensibilidad).
- `produccion/recursos-y-materiales` (aprobada): requisitos que deja a este subsistema (regla 10: prioridad o filtro por recurso, factor de apilado; regla 11: condiciones de guarda; regla 9: destino de lo que deja una planta retirada; Economía: el circuito del MVP).
- Mapa de sistemas: ciclo 17, `logistica/almacenamiento`, Núcleo, MVP, depende de recursos y zonas; MVP ampliado a madera, leña y residuo vegetal (decisión del usuario, 2026-11-26).

**Lo que no se toma del borrador.** `zone-system.md` dice que, sin almacén de serrín, «el serrín se pierde». Choca con el pilar 3 y con D33: lo que no tiene sitio queda como montón suelto en su celda (`produccion/recursos-y-materiales`, regla 9), y aquí se mantiene así.

## Visión general
Un almacenamiento es un trozo de suelo, delimitado por el jugador dentro de una zona, donde los colonos apilan recursos. Es lo que convierte un montón suelto, que existe pero no se puede reservar, en existencias que las obras, los procesos y las necesidades pueden pedir (`produccion/recursos-y-materiales`, reglas 7 y 8). Sin almacenamiento, la leña de la tala se queda en el monte y el calor no puede usarla.

El jugador no decide qué recurso va a qué sitio ni cuándo se mueve. Fija **condiciones** (pilar 2):
- **dónde** hay almacenamientos y de qué tamaño;
- **cuánto** de cada recurso quiere en cada uno, como mucho (el límite; 0 es «aquí no»);
- **qué almacenamientos prefiere** (la prioridad).

Con eso, cada almacenamiento publica su **hueco** por recurso (cuánto más admite) y su **exceso** (lo que le sobra). `logistica/transporte` lleva los montones y los excedentes hacia los huecos, siempre de menos prioridad a más. Almacenamiento no mueve nada ni crea nada: guarda, cuenta y ofrece.

El almacenamiento es **local** cuando pertenece a una zona con producción (la pila de troncos de una zona de tala) y **general** cuando está en una zona solo de almacenamiento (el almacén de la colonia) (Desc §4). Los dos funcionan igual; cambia dónde nace lo que se produce en su zona y su prioridad por defecto (regla 4).

## Fantasía del jugador
El jugador ve la colonia en sus pilas. La leña apilada junto a las casas crece en otoño y baja en invierno, y esa pila es la primera señal del frío, antes que cualquier número (principio transversal; Fantasía de `produccion/recursos-y-materiales`). Un claro con troncos ordenados cuenta que el soto de al lado ya no existe.

La satisfacción es la de **diseñar el flujo, no empujarlo**: el jugador dibuja una pila cerca de las casas, le dice «aquí, solo leña», y ve cómo los transportistas vacían poco a poco los montones del monte hacia ella. Si se equivoca (una pila sin límite que se llena de ramaje), lo ve en el mundo: la pila verde y parda ocupa el sitio y la leña sigue tirada en el monte. Lo arregla con una condición, no con una orden.

Lo que nunca debe sentir: que un recurso aparece en una pila sin que nadie lo traiga (pilar 3), que tiene que mover recursos a mano, o que una pila «avisa» de lo que podría faltar (sin predicciones: principio transversal).

## Diseño detallado

### Reglas

1. **Qué es un almacenamiento.**
   - Un almacenamiento es un conjunto de celdas del terreno con un **tipo** de almacenamiento, que pertenece a una zona (contrato con `produccion/zonas`, confirmado; más abajo). **Contigüidad** (decisión del usuario, 2026-11-27; pregunta 10): las celdas deben ser contiguas solo al delimitar o ampliar; contiguas son las que comparten lado (4 vecinos, como en `produccion/zonas`, D4). Después, reducir o el vaciado de una obra pueden dejarlo en trozos sin conexión: sigue siendo un solo almacenamiento, con los mismos límites y prioridad, y lo que guarda sigue contando entero. Es un sitio de recursos en el sentido de `produccion/recursos-y-materiales` (regla 4): lo que guarda forma lotes, cuenta en las existencias de la colonia y se divide en libre, reservado y comprometido (sus reglas 7 y 8).
   - No es el **acopio** de `mundo/terraformacion`, que solo guarda materiales de obra (tierra, piedra y la madera de obras canceladas: su regla 5), lo crea terraformación y tiene sus propias reglas. Los dos son almacenamientos de recursos, pero ninguno sustituye al otro: un acopio nunca recibe madera, leña ni residuo vegetal de plantas o montones, y una pila exterior nunca recibe tierra (regla 3).
   - Un almacenamiento es un almacén, no terreno: no cambia el agua (no desplaza lámina, no frena el flujo, no cambia la infiltración), y el agua no lo cambia ni lo mueve en el MVP, como un acopio o un montón (`produccion/recursos-y-materiales`, regla 9; terraformación, regla 5).
2. **Tipos de almacenamiento** (en `data/`).
   - Cada tipo declara: un ID de texto estable; un nombre visible; la **altura de pila** (`altura_pila_m`); los **recursos admisibles** (lista de IDs del catálogo de recursos); su **condición de guarda** (de una lista cerrada en `data/`, regla 11); su prioridad y sus límites por defecto (reglas 5 y 6), y su coste de preparación (regla 8).
   - Un mod de datos puede añadir tipos y ampliar la lista de condiciones de guarda.
   - **MVP: dos tipos, `pila_exterior` y `pila_de_material`** (el segundo, propuesto por `produccion/mineria` y aplicado el 2026-11-29: ver regla 3). **`pila_de_material`:** exterior, al aire libre, con la misma altura de pila y condición de guarda que `pila_exterior`; admite `piedra` y `tierra` (por sustrato: límites por recurso y por sustrato) y nada más. **`pila_exterior`** (P): una superficie al aire libre, sin muros ni tejado, donde se apila; recursos admisibles `madera`, `lena`, `residuos_vegetales` (decisión del usuario, 2026-11-26), `serrin` y `compost` (cambio admin 2026-11-30, propuesta de `procesos-y-subproductos`) `comida`, `prickly_pear_fruit` y `dried_prickly_pear` (decisión N4 de `colonos/necesidades`, aprobada por el usuario el 2026-11-27, con límite sin tope por defecto, también para los dos alimentos nuevos); condición de guarda «al aire libre». Es la subzona de almacenamiento exterior del borrador (`zone-system.md`, §Subzona: «pila de troncos», «almacén de serrín / residuos»). La **despensa** (`pantry`) es un edificio de `construccion/edificios` (después del MVP): admite los alimentos y `residuos_vegetales` (límite 0 por defecto: lo estropeado es exceso y transporte lo saca); condición de guarda «cubierto».
3. **Recursos admisibles; tierra y piedra.**
   - Un almacenamiento solo admite los recursos admisibles de su tipo. Para los demás su hueco es 0 (F3), aunque el jugador no los haya limitado.
   - La `pila_exterior` no admite tierra ni piedra sueltas (decisión del usuario, 2026-11-27; pregunta 7); las admite la `pila_de_material` (propuesta de minería, aplicada el 2026-11-29): lo extraído por minería nace como **montón**, no en la pila, y transporte lo lleva a la pila con hueco; los acopios siguen siendo de terraformación (regla 5 de terraformación). Un montón suelto de tierra o de piedra lo lleva transporte al acopio con sitio más cercano, o a la `pila_de_material` con hueco (contrato confirmado por `logistica/transporte`, regla 5, demanda 2; C-A6 de la revisión cruzada).
4. **Local y general** (Desc §4; P).
   - Un almacenamiento es **local** si su zona urbana tiene algo más que almacenamientos (un edificio, una subzona de otro tipo; las zonas de explotación que la solapan no cuentan) y **general** si su zona solo tiene almacenamientos (decisión del usuario, 2026-11-27, modelo de trabajo). Lo decide `produccion/zonas` a partir de lo que contiene la zona, como el resto de su función (contrato confirmado): cuenta todo lo colocado, un edificio desde que se coloca aunque esté en obra.
   - Lo que producen los trabajadores de una zona urbana nace donde se produce (`produccion/recursos-y-materiales`, regla 9) y su destino es un almacenamiento local de esa zona urbana que lo admita y tenga hueco (una zona de explotación no tiene almacén): es «el almacén de su edificio o zona» de `produccion/recursos-y-materiales`, regla 9. Lo que no cabe nace como montón suelto en la celda donde se produce (su regla 9, «cabe en parte»). Si hay varios locales con hueco, el de mayor prioridad; si empatan, el más cercano en línea recta a la celda donde se produce; si empatan, el de menor identificador.
   - **Marca de local del campamento** (decisión del usuario, 2026-11-29, M30 de minería). El jugador puede marcar una pila de material (o cualquier almacenamiento terminado) como **local del campamento**: para lo que produce el campamento (sus genéricos, regla 16 de zonas), esa pila cuenta como un almacenamiento local, aunque esté en una zona que solo tiene almacenamientos, con las mismas reglas de destino (mayor prioridad, más cercano, menor identificador). La marca no cambia qué admite la pila, sus límites ni su prioridad, y se puede quitar cuando quiera; quitarla no mueve lo guardado.
   - Por lo demás, local y general se comportan igual: los dos cuentan en las existencias de la colonia y lo que guardan lo puede reservar cualquiera (`produccion/recursos-y-materiales`, regla 7). Solo cambia la prioridad por defecto al crearse (regla 6; decisión del usuario, 2026-11-27).
5. **Límite por recurso** (Desc §3, «límites de stock»; pilar 2).
   - Cada almacenamiento tiene, para cada recurso admisible, un **límite** en la unidad del recurso: un número ≥ 0 o «sin límite». Es lo máximo que ese almacenamiento quiere guardar de ese recurso, contando lo libre, lo reservado, lo comprometido y el sitio apartado para lo que viene de camino (F3).
   - **Límite 0 es el filtro**: ese almacenamiento no admite ese recurso. Cumple el requisito de `produccion/recursos-y-materiales` (regla 10): el jugador puede impedir que el residuo vegetal, sin sumidero en el MVP, ocupe el sitio de la leña y la madera. No hay un filtro aparte: un solo mecanismo (P).
   - Al crearse, cada almacenamiento toma los **límites por defecto** de su tipo (en `data/`). En `pila_exterior`: madera y leña sin límite; residuo vegetal, 0 (decisión del usuario, 2026-11-27; pregunta 1). Así el residuo no desplaza a la leña si el jugador no hace nada, y se queda en montones, a la vista, donde se produce (D33), hasta que el jugador le dé un sitio (por ejemplo, una pila solo para ramaje). **Aviso (cambio admin 2026-11-30):** `compostar` (`procesos-y-subproductos`) solo recibe serrín mientras el residuo vegetal tenga límite 0 en un local; el jugador sube ese límite, decisión suya (usuario, 2026-11-30), o deja el residuo reservable en otro almacenamiento. El límite por defecto no cambia. `serrin` y `compost`, sin límite por defecto.
   - Bajar un límite por debajo de lo que hay no tira nada: lo que pasa del límite es **exceso** (regla 9).
   - No hay límite global de la colonia: lo que el jugador quiere de un recurso es la suma de sus almacenamientos. Si un productor deja de producir cuando ningún almacenamiento tiene hueco para lo que produce (el «se pausa» de `zone-system.md` §Límites de stock) lo decide el productor (`produccion/recoleccion`, `produccion/procesos-y-subproductos`), que lee el hueco que da esta especificación (P; propuesta a esas especificaciones).
6. **Prioridad** (Desc §3, «prioridades»; pilar 2).
   - Cada almacenamiento tiene una **prioridad**, de una lista cerrada y ordenada: baja, normal, alta (P). La prioridad es del almacenamiento, no de cada recurso: para preferir un sitio para un recurso y no para otro se usan los límites.
   - Los montones sueltos cuentan como un nivel por debajo de baja.
   - **Regla de flujo.** Una cantidad libre de un recurso puede ir de un origen (un montón recogible o un almacenamiento) a un almacenamiento de destino solo si el destino tiene hueco para ese recurso (F3) y **su prioridad es estrictamente mayor** que la del origen. Entre prioridades iguales nunca se mueve nada (así no hay idas y vueltas), salvo el exceso (regla 9).
   - Entre varios destinos posibles va primero el de mayor prioridad. Entre destinos de la misma prioridad elige `logistica/transporte`, por su coste (frontera propuesta, más abajo).
   - **Prioridad por defecto** (decisión del usuario, 2026-11-27; pregunta 5): local, baja; general, normal. Así lo que produce una zona se queda en su pila local y los transportistas lo llevan al almacén general cuando tiene hueco, como en el flujo del borrador (`zone-system.md`, §Flujo típico), y los montones van primero al general. El jugador cambia la prioridad cuando quiera: una pila en alta junto a las casas se llena desde todas partes.
7. **Capacidad y apilado.**
   - La capacidad de un almacenamiento es un **volumen aparente**: su superficie por la altura de pila de su tipo (F1). Las cantidades de recursos son volumen real (m³ sin esponjamiento: `produccion/recursos-y-materiales`, regla 3); apiladas ocupan más.
   - **Factor de apilado** (su dueño es este subsistema: decisión del usuario, 2026-11-26). Cada recurso que algún tipo admite declara en `data/` su `volumen_apilado_m3_por_unidad`: los m³ aparentes que ocupa una unidad apilada, con los huecos entre piezas y los pasillos para trabajar. Para un recurso en m³ es el factor de apilado y es ≥ 1. Un recurso en kg, l o piezas declarará los m³ aparentes por kg, por litro o por pieza (fuera del MVP).
   - La capacidad es compartida: todos los recursos de un almacenamiento ocupan el mismo volumen aparente (F2). En la pila se ven separados por recurso (Requisitos visuales).
   - Lo reservado y lo comprometido ocupan sitio igual que lo libre, como en el acopio (terraformación, regla 5).
8. **Dónde se pone y preparación.**
   - El jugador delimita un almacenamiento con la herramienta de zonas (contrato confirmado con `produccion/zonas` y la extensión de `interfaz/herramientas-de-trazado`). No se puede delimitar (P) sobre: un edificio; una pasarela, ni bajo su tablero; un acopio; otro almacenamiento; la huella de un encargo sin terminar. **Sí sobre un camino** (decisión del usuario, 2026-11-27; pregunta 8): una pila sobre un camino es posible, como un acopio o un montón, y `logistica/caminos` no cambia (su caso límite «se deja una pila sobre un camino» ya la da por posible). Sí sobre montones sueltos (abajo) y sobre celdas con agua: el juego valida la física, no el estado del agua (principio transversal); el agua solo hará que esté con agua (regla 11).
   - **Preparación** (decisión del usuario, 2026-11-27; pregunta 6). Delimitar un almacenamiento encarga una pequeña obra de preparación (`construccion/obras`) de `horas_preparar_almacenamiento_por_m2` por metro cuadrado, sin material en el MVP: despejar y allanar a mano el suelo de la pila. Mientras dura, el almacenamiento está En preparación y no recibe nada. Así guardar tiene un coste (pilar 3), como el acopio (terraformación, regla 5, `horas_preparar_acopio`).
   - **Sobre montones sueltos.** Al terminar la preparación, el almacenamiento absorbe de cada montón de sus celdas lo que admite y le cabe (F3), por orden de identificador de celda y, dentro de cada montón, por identificador de recurso. El resto se traslada como un montón de la huella de una obra (terraformación, regla 13), con el destino de la regla 13 de aquí, porque no hay montón en una celda de almacenamiento (abajo). Es lo que hace un acopio sobre un montón (terraformación, regla 5).
   - **No hay montón en una celda de almacenamiento** (P). Lo que se produce en una de sus celdas y no entra en él nace en la celda libre más cercana (`produccion/recursos-y-materiales`, regla 9). Para eso la celda libre tiene que excluir también las celdas de almacenamiento: propuesta a recursos (aprobada).
   - **Paso** (decisión del usuario, 2026-11-27; pregunta 2). Un almacenamiento no corta el paso, ni vacío ni lleno, como un montón suelto (caminos, regla 8): los pasillos ya están dentro del factor de apilado. Así no hay que cambiar `logistica/caminos` (aprobada) en esto.
9. **Exceso.**
   - Un almacenamiento tiene **exceso** de un recurso cuando guarda más de su límite, y **exceso de capacidad** cuando lo que guarda ocupa más que su capacidad (F4). Pasa al bajar un límite, al reducir o retirar el almacenamiento (regla 12), o cuando llega algo con sitio apartado después de bajar el límite (regla 10).
   - Del exceso solo se ofrece **lo libre**. Lo reservado y lo comprometido se quedan hasta que su consumidor o su grupo lo toman o lo sueltan, como en el vaciado que pide el jugador de un acopio (`produccion/recursos-y-materiales`, Casos límite; terraformación, regla 5).
   - El exceso puede ir a cualquier otro almacenamiento con hueco para ese recurso, **de cualquier prioridad** (excepción a la regla 6). Si no hay ninguno, se queda donde está, sigue contando y se puede reservar. Nunca pasa a montón por una decisión del jugador (pilar 3: no se tira).
   - En el exceso de capacidad, sale lo libre que haya, sin preferencia por recurso; qué sale primero lo decide `logistica/transporte`, con su orden determinista. Mientras dure, el hueco de todos los recursos es 0 (F3).
10. **Lo que entra y sitio apartado.**
    - Algo entra en un almacenamiento de cuatro maneras, siempre como una operación indivisible de `produccion/recursos-y-materiales` (regla 14):
      - (a) **nace** en él, cuando su dueño lo declara (lo producido en su zona, regla 4; lo recuperado o devuelto que su dueño mande a él);
      - (b) **llega** en tránsito: un montón recogido, un traslado desde otro almacenamiento, una devolución o una cancelación que su portador deja aquí;
      - (c) lo **absorbe** al terminar su preparación (regla 8);
      - (d) en el modo de validación, lo pone un escenario como existencias iniciales (`produccion/recursos-y-materiales`, regla 6c).
    - **Sitio apartado** (P). Lo que va a llegar (b) aparta su sitio en el destino al salir: el portador lo pide con un comando, y queda apartado hasta que llega o se cancela. El sitio apartado cuenta en la ocupación y en el límite (F2, F3), para que dos cargas no vayan al mismo hueco. Una llegada sin sitio apartado, o con menos del que trae, se rechaza sin cambios: la cantidad sigue en tránsito y su portador lo resuelve (`logistica/transporte`).
    - Bajar un límite o reducir el almacenamiento **no** cancela el sitio ya apartado: la carga llega y, si sobra, es exceso (regla 9). Así nadie camina para nada. Retirarlo, en cambio, sí lo cancela (regla 12), y que pase a con agua lo deja en espera (regla 11).
    - Lo que nace (a) o se absorbe (c) toma el hueco en el acto; lo que no cabe sigue la regla 9 de recursos (montón en su celda, o en la celda libre más cercana si la celda es del almacenamiento).
11. **Disponibilidad, agua y condiciones de guarda.**
    - **Con agua.** Un almacenamiento está con agua con el criterio de lámina de un acopio (terraformación, reglas 5 y 14) sobre sus celdas: entra cuando alguna tiene al menos `profundidad_visible_min_m` + `histeresis_bajo_agua_m` y sale cuando todas bajan de `profundidad_visible_min_m`, estrictamente. Mientras está con agua:
      - no se deja ni se saca nada de él; su hueco es 0 (F3);
      - es **no disponible** en el sentido de `produccion/recursos-y-materiales` (regla 7): lo que guarda sigue contando, pero no se hacen reservas nuevas sobre él; las hechas se mantienen y su transporte espera (sus Casos límite);
      - el sitio apartado se mantiene; si la carga espera o se va a otro sitio lo decide `logistica/transporte`.
      Es una consecuencia de la simulación del agua, no un bloqueo ni una validación (principio transversal).
    - **Preparación con agua** (decisión del usuario, 2026-11-27; pregunta 11). Un almacenamiento En preparación al que llega el agua pasa a Con agua y su preparación se **pausa** mientras dure, como un acopio (terraformación, regla 5); el «estado de antes» al salir es En preparación y las horas ya hechas se conservan. Lo mismo vale para las celdas añadidas por una ampliación: su preparación se pausa mientras el almacenamiento está Con agua.
    - **Condiciones de guarda** (`produccion/recursos-y-materiales`, regla 11). Cada tipo declara una condición de guarda de una lista cerrada en `data/`; existen «al aire libre» (factor 1) y «cubierto» (factor 3). El factor (`storage_life_factor`) multiplica la vida media de lo que se guarda (`produccion/recursos-y-materiales`, regla 11). Un montón suelto cuenta como «al aire libre». En el MVP solo existe «al aire libre».
12. **Cambiar, ampliar, reducir y retirar.**
    - El jugador puede, en cualquier momento y con comandos: cambiar límites y prioridad; ampliar el almacenamiento (las celdas nuevas se preparan como en la regla 8 y suman capacidad al terminar); reducirlo; o retirarlo entero.
    - **Reducir.** La capacidad baja en cuanto se aplica el comando. Las celdas quitadas siguen siendo del almacenamiento, **en retirada**, mientras lo que guarda no quepa en las que quedan; se liberan todas a la vez cuando cabe. El exceso de capacidad (regla 9) se ofrece para trasladarlo.
    - **Retirar.** El almacenamiento pasa a **En retirada**: hueco 0 para todo, el sitio apartado se cancela (las cargas de camino van adonde decida su portador), y todo lo libre es exceso (regla 9). «Hueco 0» significa que **nada entra**; el exceso **sí puede salir** (C-B5: `logistica/transporte`, regla 5, solo bloquea la salida con agua o En preparación). Lo que guarda sigue contando y **se puede reservar**: si no, la leña de un almacén en retirada no calentaría a nadie mientras no haya otro sitio. Cuando queda vacío y sin reservas ni compromisos, deja de existir y libera sus celdas (como el acopio: terraformación, regla 5).
    - El jugador puede anular una retirada: vuelve a Activo con sus límites y su prioridad.
    - Ninguna de estas acciones mueve recursos por sí misma ni los pasa a montón: crean condiciones (exceso, hueco) que `logistica/transporte` resuelve (pilar 2; Desc §3).
13. **Destino de lo que dejan las plantas retiradas por una obra y de los montones de su huella** (lo delegan `produccion/recursos-y-materiales`, regla 9 y Casos límite, y terraformación, regla 13; decisión del usuario, 2026-11-27, pregunta 3).
    - Va al más cercano, **en línea recta** desde su punto de origen (la celda de la planta o la del montón; es un criterio de elección barato y estable, no el coste de camino: C-A10, la ruta real y su coste los paga después la obra o el transportista), entre:
      - la celda libre más cercana (`produccion/recursos-y-materiales`, regla 9), y
      - el almacenamiento más cercano (medido a su celda más cercana) que tenga hueco para ese recurso, no esté con agua y no esté en la huella de un encargo sin terminar.
      Si están a la misma distancia, el almacenamiento. Si en el almacenamiento solo cabe una parte, lo que no cabe va a la celda libre. Nace en tránsito y lo lleva la obra con su tramo de traslado y su coste de transporte (recursos, regla 9, cuarta manera; decisión del usuario, 2026-11-26), con sitio apartado si va a un almacenamiento.
    - Así la obra nunca carga más lejos que hoy (el destino nunca está más lejos que la celda libre), y lo que deja junto a una pila con hueco ya queda reservable. La prioridad no cuenta aquí: es el traslado mínimo de la obra; después, la regla de flujo (regla 6) lo lleva adonde prefiera el jugador.
    - La madera de una pasarela borrada o desmantelada sigue su regla propia (un solo montón cerca del centro: `produccion/recursos-y-materiales`, regla 9; `logistica/caminos`, reglas 11 y 12), y no cambia.
14. **Obras que pisan un almacenamiento** (decisión del usuario, 2026-11-27; pregunta 4). Un encargo de terraformación o la obra de un camino cuya huella pisa celdas de un almacenamiento es construible, como si pisara un acopio (terraformación, regla 5, «Acopio pisado por una obra»):
    - la obra vacía antes esas celdas con un tramo de vaciado, que va antes que los tramos que tocan el almacenamiento (terraformación, regla 3, punto 1);
    - se lleva **todo** lo que el almacenamiento tendría que dejar para caber en las celdas que le quedan, también lo reservado y lo comprometido, que viajan con su reserva (`produccion/recursos-y-materiales`, regla 8), a otros almacenamientos con hueco por cercanía (sin los que estén con agua o en huellas), con sitio apartado; lo que no cabe en ninguno va a la celda libre más cercana como montón, y su reserva o compromiso se cancelan (lo suelto no se reserva);
    - con agua, el tramo de vaciado está Bajo agua (terraformación, regla 14) y los tramos que dependen de él esperan;
    - al terminar el vaciado, esas celdas dejan de ser del almacenamiento (si eran todas, deja de existir).
    Requiere propagar a `mundo/terraformacion` y a `logistica/caminos` (aprobadas).
15. **Lo que el jugador no puede hacer:** mover recursos a mano, crear o borrar recursos, vaciar un almacenamiento a un montón ni ordenar a un transportista qué llevar (Desc §3; pilar 2). Actúa con almacenamientos, límites y prioridades.
16. **Ritmo y determinismo.**
    - Nada avanza por tick ni por día en este subsistema; el deterioro lo aplica `produccion/recursos-y-materiales` (regla 11). El hueco, el exceso y la regla de flujo se calculan al consultarlos, a partir del estado.
    - Todo cambio (delimitar, cambiar límites o prioridad, ampliar, reducir, retirar, apartar sitio, entrar o salir) es un comando: lo emitido en el paso k se aplica en la fase 1 del paso k + 1, en el orden total de `partida/tiempo` (sus reglas 10 y 12), como en `produccion/recursos-y-materiales` (regla 14). Un comando que ya no es posible al aplicarse (por ejemplo, apartar más sitio del que queda porque un comando anterior lo tomó) se rechaza sin cambios.
    - Los empates se resuelven por identificador: almacenamientos, celdas, recursos.

### Estados y transiciones
Estados de un almacenamiento:

| Estado | Recibe (hueco) | Se reserva lo que guarda | Pasa a | Cuando |
|---|---|---|---|---|
| En preparación | No (hueco 0) | — (vacío) | Activo | Termina su obra de preparación (absorbe los montones de sus celdas: regla 8) |
| | | | Deja de existir | Se cancela la preparación |
| | | | Con agua | Criterio de lámina de entrada (regla 11); la preparación se pausa y sale al «estado de antes», En preparación |
| Activo | Sí, según F3 | Sí | Con agua | Criterio de lámina de entrada (regla 11) |
| | | | En retirada | El jugador lo retira (regla 12) |
| | | | Activo con celdas en retirada | El jugador lo reduce y lo que guarda no cabe en lo que queda |
| | | | Activo, más pequeño | Una obra termina el vaciado de sus celdas pisadas (regla 14) |
| | | | Activo, más grande | Termina la preparación de las celdas añadidas (regla 12); hasta entonces no suman capacidad (F1) |
| Activo con celdas en retirada | Sí, pero el exceso de capacidad deja el hueco en 0 hasta que cabe (F3) | Sí | Activo | Lo que guarda cabe en las celdas que quedan: se liberan las quitadas |
| | | | En retirada | El jugador lo retira, o lo reduce hasta quitarle todas sus celdas (regla 12) |
| | | | Con agua | Criterio de lámina de entrada (regla 11); sale al «estado de antes» |
| Con agua | No (hueco 0) | No las nuevas; las hechas se mantienen | El estado de antes | Criterio de lámina de salida (regla 11) |
| En retirada | No (hueco 0; sitio apartado cancelado) | Sí | Deja de existir | Queda vacío, sin reservas ni compromisos |
| | | | Activo | El jugador anula la retirada |
| | | | Con agua (en retirada) | Criterio de lámina de entrada: no sale nada hasta que se va el agua |

Las cantidades de recurso dentro de un almacenamiento siguen los estados de `produccion/recursos-y-materiales` (libre, reservada, comprometida, en tránsito…); esta especificación no añade estados de cantidad. El sitio apartado no es una cantidad de recurso: es capacidad prometida.

### Interacción con otros sistemas
Todo cambio llega como comando o evento. Almacenamiento no escribe en las existencias: las cantidades las lleva `produccion/recursos-y-materiales` con sus operaciones indivisibles.

| Sistema | Almacenamiento recibe | Almacenamiento da | Dueño de la interfaz |
|---|---|---|---|
| produccion/recursos-y-materiales (aprobada) | Catálogo (IDs, unidad); operaciones de entrada, salida y traslado sobre sus sitios; existencias por sitio | Sus almacenamientos como sitios; cuáles están no disponibles (con agua); condiciones de guarda; factor de apilado | Recursos: cantidades, reservas, conservación. Almacenamiento: capacidad, límites, prioridad, disponibilidad |
| produccion/zonas (contrato confirmado) | Delimitación de celdas, zona dueña, local o general, cambios de celdas y borrado | Restricciones de dónde se puede poner (regla 8) | Zonas: delimitación y función. Almacenamiento: reglas del almacenamiento |
| logistica/transporte (aprobada; frontera confirmada) | Comandos de apartar y cancelar sitio, llegadas y salidas | Hueco por recurso, exceso, prioridad, regla de flujo, disponibilidad | Almacenamiento: qué quiere y qué sobra. Transporte: quién, cuándo, cuánto y por dónde |
| mundo/terraformacion (aprobada) | Plantas retiradas y montones de su huella (regla 13); encargos que pisan almacenamientos (regla 14) | Destino de lo que dejan sus plantas y montones; vaciado de celdas pisadas | Terraformación: la obra y sus tramos. Almacenamiento: el destino y el vaciado |
| logistica/caminos (aprobada) | Obras de camino que pisan almacenamientos (regla 14) | Un almacenamiento no corta el paso (regla 8, decidido) | Caminos |
| agua/hidrologia (aprobada) | Lámina de agua por celda | Nada: un almacenamiento no cambia el agua | Hidrología |
| construccion/obras (`construccion/obras/especificacion.md`) | Ejecución de la preparación y de los vaciados | Obra de preparación (horas por m²) | Obras |
| colonos/necesidades (`colonos/necesidades/especificacion.md`) | Reservas y consumos de leña (a través de recursos) | Nada propio: la leña reservable está en las existencias | Necesidades |
| produccion/recoleccion, produccion/procesos-y-subproductos (sin especificación) | Lo que producen en una zona con almacenamiento local (nace en él) | Hueco, para decidir si paran (regla 5) | Ellos: producir y parar |
| construccion/edificios (sin especificación; fuera del MVP para esto) | Almacenes cubiertos como tipos nuevos | El esquema de tipos | Edificios |
| interfaz/herramientas-de-trazado (extensión), paneles | Comandos del jugador | Estado, contenido, límites, prioridad | Interfaz |
| partida/tiempo (aprobada) | Orden de los comandos y fases | — | Tiempo |

### Frontera con `logistica/transporte`
El borrador mezcla almacenes y transportistas (`zone-system.md`, `logistics.md`). **Confirmada** por `logistica/transporte` (su regla 1, aprobada 2026-11-30) con ocho ajustes, que se recogen tras la tabla:

| Es de almacenamiento | Es de logistica/transporte |
|---|---|
| Qué es un almacenamiento, dónde va, su capacidad y su factor de apilado | Quién transporta (rol, puestos) y cuánto lleva por viaje (capacidad de carga; masa, F2 de recursos) |
| Límites, prioridad y la regla de flujo (de menos prioridad a más; el exceso, a cualquiera) | Cuándo se mueve cada cosa, en qué orden y con qué colono; umbrales mínimos de activación (`logistics.md`) |
| El hueco y el exceso de cada almacenamiento; el sitio apartado y sus reglas | Elegir entre destinos de la misma prioridad (por coste o distancia); qué parte de un exceso de capacidad sale primero |
| Disponibilidad de un almacenamiento por el agua | Si un almacenamiento es alcanzable (`produccion/recursos-y-materiales`, regla 7) |
| Destino de lo que dejan las plantas retiradas y los montones de una huella (regla 13) | Recogida de montones; entregas a consumidores (obras, calor); una carga que no puede dejar en ningún sitio (recursos, Estados: «En tránsito → Suelta», confirmado); deterioro en tránsito (recursos, regla 11) |

`colonos/transporte` (desplazamiento de los colonos) no toca este subsistema: el andar de un transportista es suyo, y lo usa `logistica/transporte`.

**Ajustes confirmados por `logistica/transporte` (regla 1):**
1. No hay umbral mínimo de activación que deje algo sin mover: solo una espera de carga parcial en el flujo. Un montón, por pequeño que sea, acaba recogido.
2. *Alcanzable*: coste de camino finito (F4 de `colonos/transporte`) y sin agua.
3. Entre destinos de la misma prioridad: el de menor coste de camino desde el origen; si empatan, el de menor identificador.
4. Qué sale primero de un exceso de capacidad: orden determinista por identificador de recurso y, dentro de cada recurso, de lote.
5. Sitio apartado: transporte emite los comandos de apartar (al asignar el viaje, por su cantidad) y de cancelar; la llegada lo consume.
6. Destino de los traslados y vaciados de obras (reglas 13 y 14): lo fija su dueño; transporte solo los ejecuta y, si el destino no es utilizable, se lo devuelve.
7. Carga que no se puede dejar en ningún sitio: queda como montón suelto (estado «Suelta» de recursos, ya no provisional).
8. Tierra y piedra sueltas: el destino lo decide transporte (su demanda de montón: el acopio con sitio más cercano), como acordaron almacenamiento y terraformación.

### Contrato con `produccion/zonas`
**Confirmado** por `produccion/zonas` (cambio aprobado por el usuario, 2026-11-27): deja de ser provisional. Zonas cuenta todo lo colocado para decidir local o general: un edificio desde que se coloca, aunque esté en obra, y una subzona de otro tipo desde que se delimita.
- Zonas permite al jugador delimitar dentro de una zona una **subzona de almacenamiento** con un tipo de almacenamiento (en el MVP, `pila_exterior`), y ampliarla, reducirla o borrarla. Cada subzona de almacenamiento es un almacenamiento de esta especificación, con identificador estable. Borrarla es retirarla (regla 12).
- Zonas aplica al delimitar las restricciones de la regla 8 junto con las suyas.
- Zonas dice si cada almacenamiento es local o general según lo que contiene su zona (regla 4) y lo publica cuando cambia. Pasar de local a general, o al revés, no cambia la prioridad ya fijada: la prioridad por defecto solo se aplica al crearse.
- Lo que se produce «en una zona» (regla 4) lo declara el productor (recolección, procesos) con su zona.
- **Modo de validación:** en el modo de validación, los almacenamientos se crean por comando con sus celdas, su tipo y si son locales (de una zona de prueba) o generales; el resto de reglas no cambia.

## Fórmulas

### F1. Capacidad
La fórmula `V_cap` se define como:

`V_cap(s) = A(s) × altura_pila_m[t(s)]`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| A(s) | float | ≥ 0 | m² | calculado | Superficie de las celdas del almacenamiento s que no están en retirada ni en preparación por una ampliación (regla 12: las celdas nuevas suman capacidad al terminar) (número de celdas × área de la celda; la celda la fija el ADR del spike R-01/R-04/R-06) |
| altura_pila_m[t] | float | 0,5–3,0 | m | data/ | Altura de pila del tipo t |

**Rango de salida:** ≥ 0 m³ aparentes (0 si aún no hay celdas activas), sin cota superior (crece con la superficie). Por metro cuadrado, de 0,5 a 3 m³ aparentes en los extremos del rango.
**Ejemplo:** una pila exterior de 100 m² con `altura_pila_m` = 1,5: V_cap = 150 m³ aparentes.

### F2. Ocupación
La fórmula `V_ocup` se define como:

`V_ocup(s) = Σ_r v_ap[r] × (q_s(r) + a_s(r))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_s(r) | cantidad exacta | ≥ 0 | unidad de r | calculado | Lo que guarda s de r: libre + reservado + comprometido (recursos, F3), todas las variantes |
| a_s(r) | cantidad exacta | ≥ 0 | unidad de r | calculado | Sitio apartado en s para cargas de r que vienen de camino (regla 10) |
| v_ap[r] | float | ≥ 1 en recursos en m³ (Parámetros) | m³ aparentes por unidad de r | data/ | `volumen_apilado_m3_por_unidad` de r (regla 7) |

**Rango de salida:** ≥ 0. Solo pasa de V_cap por exceso de capacidad (regla 9: al reducir, con o sin sitio apartado), nunca por una entrada nueva: el sitio apartado ya cuenta en V_ocup y su llegada no lo cambia.
**Ejemplo:** 30 m³ de leña (v_ap 2,0) y 20 m³ de madera (v_ap 1,5), sin nada de camino: V_ocup = 60 + 30 = 90 m³ aparentes.

### F3. Hueco
La fórmula `hueco_s(r)` se define como:

- `hueco_s(r) = 0` si r no es admisible en el tipo de s, si L_s(r) = 0, si s está En preparación, Con agua o En retirada, o si exc_cap(s) > 0 (F4);
- si no: `hueco_s(r) = min( (V_cap(s) − V_ocup(s)) / v_ap[r] , max(0, L_s(r) − q_s(r) − a_s(r)) )`; si L_s(r) es «sin límite», solo el primer término.

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| L_s(r) | cantidad exacta o «sin límite» | ≥ 0 | unidad de r | comando del jugador (por defecto, data/) | Límite de r en s (regla 5) |
| V_cap, V_ocup, q, a, v_ap | — | — | — | F1, F2 | — |

**Rango de salida:** de 0 a V_cap(s) / v_ap[r], en la unidad de r. Es lo máximo de r que s admite ahora. La división usa la representación del ADR de cantidades exactas (Pendiente de arquitectura).
**Ejemplo:** con F1 y F2 de arriba (V_cap 150, V_ocup 90): hueco(leña) = 60 / 2,0 = 30 m³; con un límite de leña de 40, min(30, 40 − 30) = 10 m³; hueco(madera) = 60 / 1,5 = 40 m³; hueco(residuo vegetal) = 0 con el límite por defecto 0. Si se apartan 10 m³ de leña, V_ocup = 110 y hueco(madera) = 40 / 1,5 ≈ 26,7 m³.

### F4. Exceso
Se define como:

`exc_s(r) = max(0, q_s(r) + a_s(r) − L_s(r))` (0 si L_s(r) es «sin límite») · `exc_cap(s) = max(0, V_ocup(s) − V_cap(s))`

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| q_libre_s(r) | cantidad exacta | ≥ 0 | unidad de r | calculado | Lo libre de r en s (recursos, F3) |
| exc_s(r) | cantidad exacta | ≥ 0 | unidad de r | calculado | Lo que pasa del límite |
| exc_cap(s) | float | ≥ 0 | m³ aparentes | calculado | Lo que pasa de la capacidad |

**Lo que se ofrece:** por límite, como mucho min(exc_s(r), q_libre_s(r)); por capacidad, recursos libres hasta que sus v_ap × cantidad sumen exc_cap(s), en el orden que elija transporte (regla 9); En retirada, todo lo libre. Lo reservado y lo comprometido nunca se ofrecen.
**Rango de salida:** lo ofrecido de r va de 0 a q_libre_s(r).
**Ejemplo:** 30 m³ de leña, 25 libres y 5 reservados; el jugador baja el límite a 10: exc = 20 y se ofrecen 20. Con 25 reservados y 5 libres y límite 0: exc = 30, se ofrecen 5 y los 25 reservados se quedan hasta que se consuman. Si la pila de F1 se reduce a 40 m² (V_cap = 60) con V_ocup = 90: exc_cap = 30 m³ aparentes, por ejemplo 15 m³ de leña o 20 de madera.

## Casos límite

**Capacidad, límites y llegadas**
- **Si dos cargas quieren el mismo hueco en el mismo paso:** cada una aparta su sitio con un comando, en el orden de `partida/tiempo`; la segunda ve lo que deja la primera (F3) y, si ya no cabe, su comando se rechaza o aparta lo que quede, según pida el portador (como las reservas de recursos, sus Casos límite).
- **Si una carga llega con menos sitio apartado del que trae** (un error del portador): se rechaza sin cambios (regla 10); la cantidad sigue en tránsito.
- **Si el jugador baja un límite o reduce el almacenamiento con cargas de camino:** el sitio apartado se respeta y la carga entra; lo que sobra pasa a exceso (reglas 9 y 10).
- **Si el límite queda por debajo de lo reservado:** lo reservado no se mueve; el hueco es 0 y solo se ofrece lo libre (F4).
- **Si el jugador sube un límite o amplía un almacenamiento:** aparece hueco y la regla de flujo lo llena desde lo de menos prioridad (regla 6). Nada se mueve en el mismo paso: los movimientos son comandos de transporte.
- **Si un recurso no es admisible en ningún almacenamiento** (tierra o piedra en un montón, en el MVP): no tiene destino aquí; lo lleva transporte al acopio con sitio más cercano (regla 3, decidido; el movimiento lo confirma `logistica/transporte`, regla 5, demanda 2).

**Prioridad y flujo**
- **Si dos almacenamientos tienen la misma prioridad:** nada pasa del uno al otro por la regla de flujo; solo el exceso (regla 9).
- **Si el jugador sube la prioridad de A por encima de B:** lo libre de B que A admita con hueco puede pasar a A. Cada cambio de prioridad puede costar viajes: es un coste de trabajo, no un fallo, y no crea nada (Economía).
- **Si un almacenamiento local tiene la misma prioridad que el general** (el jugador la cambió): lo que produce la zona se queda en el local hasta que alguien lo reserve o haya exceso.

**Agua**
- **Si un almacenamiento pasa a con agua con reservas hechas:** se mantienen y su transporte espera; no se hacen reservas nuevas (`produccion/recursos-y-materiales`, Casos límite; regla 11).
- **Si un almacenamiento queda bajo agua para siempre** (un embalse que el jugador inunda): lo que guarda sigue ahí, cuenta y no se puede usar. Es una consecuencia aceptada, como un acopio o un montón con agua (recursos, Casos límite). El jugador puede retirarlo, pero no sale nada hasta que se vaya el agua.
- **Si llega el agua a un almacenamiento En preparación:** pasa a Con agua y la preparación se pausa; al irse el agua sigue con las horas hechas (regla 11, decidido).
- **Si la lámina oscila alrededor del umbral:** la histéresis del criterio evita que el estado parpadee (regla 11).

**Delimitar, reducir y retirar**
- **Si se delimita sobre montones que no admite o que no caben:** lo que no entra se traslada como un montón de una huella (regla 8), con el destino de la regla 13.
- **Si se delimita sobre un montón con agua:** su traslado está Bajo agua, como un montón en la huella de una obra (terraformación, regla 13); la preparación de esas celdas espera y el resto sigue.
- **Si se retira un almacenamiento lleno y ningún otro tiene hueco:** se queda En retirada, con todo lo que guarda reservable, hasta que haya hueco en otro sitio, se consuma o el jugador anule la retirada. Nunca pasa a montón por decisión del jugador.
- **Si se retira un almacenamiento con reservas o compromisos:** se mantienen; su consumidor o su grupo los toman desde ahí. El almacenamiento no deja de existir mientras quede algo.
- **Si se reduce un almacenamiento hasta quitarle todas sus celdas:** es una retirada.
- **Si reducir o el vaciado de una obra parten el almacenamiento en trozos:** sigue siendo uno solo (regla 1, decidido); la contigüidad no se vuelve a exigir. Ampliar sí exige que las celdas nuevas sean contiguas a alguna celda del almacenamiento.

**Obras y otros sistemas**
- **Si una obra pisa un almacenamiento:** ver regla 14 (decidido).
- **Si algo destruye un almacenamiento con contenido** (fuera del MVP; por ejemplo, un almacén cubierto derribado): lo que guardaba queda como montón en sus celdas y sus reservas y compromisos se cancelan (`produccion/recursos-y-materiales`, Casos límite). En el MVP nada lo destruye: la obra que lo pisa lo vacía antes (regla 14).
- **Si un mod quita un tipo de almacenamiento que un guardado usa:** lo decide el ADR de guardado y mods (→ ADR).

**Economía** (fuentes y sumideros)
- **Almacenamiento no es fuente ni sumidero.** No crea ni destruye nada: guarda. Todo lo que entra viene de un sitio y todo lo que sale va a otro, con las operaciones de recursos (F4 de recursos).
- **Flujos del MVP con almacenamiento:**

  | Recurso | Llega al almacenamiento desde | Sale hacia | Balance esperado |
  |---|---|---|---|
  | `madera` | Montones de la tala y de las obras; producción de una zona de tala; pasarelas desmanteladas (por montón) | Pasarelas y muros de madera (reserva); trocear a leña (procesos) | Lo pide la obra: crece entre obras |
  | `lena` | Montones de la tala y de las obras; trocear madera | Calor mínimo de `colonos/necesidades` (reserva) | Sube en verano y otoño, baja en invierno; el ritmo lo fijan necesidades y vegetación |
  | `residuos_vegetales` | Solo si el jugador le da un almacenamiento (límite por defecto 0) | Compostar (`procesos-y-subproductos`), si hay existencias reservables | Crece si no se composta: llena lo que se le dé; el resto, en montones |
| `serrin` | Trocear madera (`procesos-y-subproductos`) | Compostar | Sube y baja con el ritmo de aserrado y de compostaje |
| `compost` | Compostar | Enmienda del suelo (`mundo/suelo`); sin sumidero hasta que suelo la aplique | Crece hasta que suelo lo aplique |

- **La cadena de la leña tiene salida** (el calor). **La del residuo vegetal no tiene salida en el MVP**: es una cadena sin sumidero, ya aceptada por recursos (su Economía: «se acumulan a la vista hasta que exista el compost»). Este subsistema garantiza que no estorbe a la leña por defecto (regla 5) y que, si el jugador lo guarda, ocupe el sitio que él le dé y nada más.
- **Cuánto almacén hace falta.** Con los valores propuestos, una pila de 100 m² guarda 75 m³ de leña. Si alcanza para un invierno depende del consumo del calor (`colonos/necesidades/especificacion.md`): el soak de integración lo medirá (CA-43).
- **Estrategias que se miran:**
  - *Mover entre almacenamientos para ganar algo:* no se gana nada (no crea recursos) y cuesta viajes. La regla de flujo solo sube de prioridad, así que cada cantidad hace como mucho tantos viajes como niveles sube, salvo que el jugador cambie las prioridades.
  - *Delimitar un almacenamiento sobre cada montón para no transportarlo:* lo absorbe sin viaje, pero paga la preparación por m² y deja la pila allí. Es legítimo («guardarlo donde está») y la preparación es su coste (pilar 3). Si la revisión ve que sale demasiado barato, la palanca es `horas_preparar_almacenamiento_por_m2`.
  - *Guardar madera en vez de leña porque ocupa menos* (v_ap 1,5 frente a 2,0): es una elección que se busca, no un abuso. Trocear es irreversible y cuesta trabajo (recursos, regla 10): guardar denso y trocear según se necesite es planificar.
  - *Ignorar el residuo vegetal:* en el MVP no cuesta nada, porque sus efectos (higiene, plagas, ánimo: D33) son de `produccion/procesos-y-subproductos`, sin especificar. Es una nota para procesos, no un fallo de este subsistema.
- **Métricas de salud para el soak:** por día de juego y por recurso, E (en almacenamientos) y S (en montones); ocupación media y máxima de los almacenamientos (V_ocup / V_cap); leña reservable el primer día de frío de cada invierno; días con leña reservable en 0 mientras hay leña en montones (leña «tirada» por falta de sitio).

## Dependencias

**Almacenamiento depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| produccion/recursos-y-materiales (aprobada) | Fuerte | Catálogo, sitios, lotes, existencias, reservas, compromisos, operaciones indivisibles, no disponible, montones y celda libre (reglas 3, 4, 6–9, 14) | — |
| produccion/zonas | Fuerte | Delimitación de subzonas de almacenamiento, zona dueña, local o general | Contrato confirmado (arriba); solo en validación, por comando |
| construccion/obras | Fuerte para la preparación | Obra de preparación y tramos de vaciado | Especificación en `construccion/obras`; en validación, la preparación se aplica directamente, como los encargos de terraformación (su regla 2) |
| agua/hidrologia (aprobada) | Débil | Lámina por celda (regla 11) | — |
| mundo/terraformacion (aprobada) | Débil (criterios compartidos) | Criterio de lámina de un acopio (sus reglas 5 y 14); traslado de los montones de una huella (su regla 13) | — |
| partida/tiempo (aprobada) | Débil | Orden de los comandos y fases (regla 16) | — |

**Dependen de almacenamiento:**

| Sistema | Tipo | Qué usa | Estado | ¿Lo lista? |
|---|---|---|---|---|
| logistica/transporte | Fuerte | Hueco, exceso, prioridad, regla de flujo, sitio apartado, disponibilidad | Aprobada | Lo lista (frontera confirmada, regla 1) |
| produccion/recursos-y-materiales | Débil (requisitos) | Almacenamientos como sitios; factor de apilado; condiciones de guarda; destino de las plantas retiradas | Aprobada | Sí: reglas 9 (celda libre sin celdas de almacenamiento; plantas retiradas, regla 13) y 10 (filtro, factor de apilado) |
| mundo/terraformacion | Débil | Destino de lo que dejan las plantas y los montones de la huella (regla 13); obras que pisan un almacenamiento (regla 14) | Aprobada | Sí: reglas 3 (punto 1), 5 (almacenamiento pisado; el acopio no se coloca sobre un almacenamiento) y 13 |
| logistica/caminos | Débil | Obras de camino que pisan un almacenamiento (regla 14); paso (regla 8: no corta) | Aprobada | Sí: regla 8 (la pila no corta el paso) y obras que pisan un almacenamiento (regla 14) |
| colonos/necesidades | Fuerte en el MVP (circuito) | Leña reservable en almacenamientos | `colonos/necesidades/especificacion.md` (borrador) | Sí: lo lista |
| produccion/recoleccion, produccion/procesos-y-subproductos | Fuerte | Almacenamiento local de su zona; hueco | Sin especificación | Ídem |
| produccion/zonas | Fuerte | Reglas del almacenamiento como subzona | Borrador (contrato confirmado) | Sí |
| construccion/edificios | Débil (fuera del MVP) | Esquema de tipos para almacenes cubiertos | Sin especificación | Ídem |
| interfaz/herramientas-de-trazado (extensión), paneles | Débil | Estado, límites, prioridad, contenido | Base aprobada; extensión por diseñar | Ídem |

## Parámetros (van a data/)
Los factores de apilado son estimaciones sin fuente de esta redacción, por órdenes de magnitud forestales: los troncos apilados ocupan en torno a 1,3–1,7 veces su volumen sólido; la leña menuda y las ramas apiladas, en torno a 1,5–2,5 veces; el ramaje y el matorral sueltos, bastante más. Hay que confirmarlos en la revisión (P).

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `altura_pila_m` de `pila_exterior` (m) | 1,5 | 0,5–3,0 | Pilas diminutas guardan muchísimo; la superficie deja de importar | Hacen falta pilas enormes; el almacén se come el campamento | F1; v_ap; tamaño de las zonas |
| `volumen_apilado_m3_por_unidad` de `madera` (m³ aparentes/m³) | 1,5 | 1,2–2,0 | Guardar madera exige mucho sitio | Troncos que ocupan como un bloque macizo | F2, F3; elección madera frente a leña |
| `volumen_apilado_m3_por_unidad` de `lena` (m³ aparentes/m³) | 2,0 | 1,4–3,0 | La leña del invierno no cabe; pilas enormes junto a las casas | La pila de invierno se ve pequeña y no se lee (Requisitos visuales) | F2, F3; consumo del calor (necesidades) |
| `volumen_apilado_m3_por_unidad` de `residuos_vegetales` (m³ aparentes/m³) | 4,0 | 2,0–8,0 | Guardar ramaje es inviable | Guardar ramaje sale gratis y no se nota su volumen | F2, F3; regla 5 |
| `volumen_apilado_m3_por_unidad` de `serrin` (m³ aparentes/m³) | 1,3 (provisional; cambio admin 2026-11-30) | 1,0–2,0 | Guardar serrín exige mucho sitio | El serrín se apila sin huecos | F2, F3; compostar. `[PREGUNTA: aplicada la recomendada — valor inicial propuesto por esta sesión; la validación exige factor de apilado en todo recurso admisible]` |
| `volumen_apilado_m3_por_unidad` de `compost` (m³ aparentes/m³) | 1,2 (provisional; cambio admin 2026-11-30) | 1,0–1,6 | Guardar compost exige mucho sitio | El compost se apila sin huecos | F2, F3; compostar. `[PREGUNTA: aplicada la recomendada — ídem]` |
| `altura_pila_m` de `pila_de_material` (m) | 1,5 | 0,5–3,0 | Como `pila_exterior` | Como `pila_exterior` | F1; v_ap de piedra y tierra |
| `volumen_apilado_m3_por_unidad` de `piedra` (m³ aparentes/m³) | 1,5 | 1,2–2,0 | Guardar piedra exige mucho sitio | La cantera cabe en una pila diminuta | F2, F3; `pila_de_material`; minería |
| `volumen_apilado_m3_por_unidad` de `tierra` (m³ aparentes/m³) | 1,2 | 1,0–1,6 | Guardar tierra exige mucho sitio | La tierra se apila sin huecos | F2, F3; `pila_de_material`; minería |
| `storage_life_factor` por condición de guarda (papel, supuesto) | al aire libre 1; cubierto 3 | ≥ 1 | Nada se estropea a cubierto | La despensa no sirve | Regla 11; recursos, regla 11 |
| `volumen_apilado_m3_por_unidad` de `comida`, `prickly_pear_fruit` y `dried_prickly_pear` (m³ aparentes/kg; papel, supuesto) | 0,0025 | > 0 | La comida exige mucho sitio | La comida no ocupa | F2, F3 |
| `horas_preparar_almacenamiento_por_m2` (h/m²) | 0,05 | 0–1 | Nadie hace pilas; todo queda en montones | Almacenar es gratis; un almacenamiento por montón (Economía) | Regla 8; `horas_preparar_acopio` de terraformación (8 h por acopio), como referencia |

**Escala del tiempo observable (Cambio admin 2026-11-30, opción C; k = `factor_calendario` = 6,0875).** Capacidades, alturas y factores de apilado **no cambian** (son geometría). Cambian las cantidades que entran y salen por acto: la carga de un viaje es `carga_max × k` (un fardo vale k cargas), así que el **sitio apartado** de una entrega es k veces mayor y los montones que deja un transportista al no caber también (la regla 9 y la 13 operan igual con cantidades mayores); lo que entrega una planta no cambia. La preparación (`horas_preparar_almacenamiento_por_m2`) es trabajo natural que se cumple a ritmo k (obras ÷ k): una pila de 100 m² son 5 h naturales = 0,82 h de reloj. Con las existencias de arranque × k de `partida/inicio-y-fin`: la comida (3.287 kg × 0,0025 = 8,2 m³ aparentes, ~5,5 m² de `pila_exterior`) y los límites del campamento de 24,4 m³ de leña (48,8 aparentes) y 36,5 m³ de madera (54,8 aparentes), unos 104 m³ aparentes en una `pila_exterior` (la de leña y madera; la `pila_de_material` es solo para piedra y tierra), cerca de 70 m² a 1,5 m de altura; la comida va en otra `pila_exterior` aparte. El campamento necesita una pila de unos 70 m² (k veces mayor), no la de antes (~12 m²). `[PREGUNTA: aplicada la recomendada — el tamaño de la pila del campamento lo fija inicio y fin, que hoy no lo declara; se deja como propuesta a la principal en el informe]`.

Con los valores propuestos, una pila de 100 m² cuesta 5 horas de preparación, del orden de un acopio (8 h), y guarda 150 m³ aparentes: 100 m³ de madera, 75 de leña o 37,5 de residuo vegetal. En los extremos: con `altura_pila_m` 0,5 y leña a 3,0, los mismos 100 m² guardan 16,7 m³ de leña; con 3,0 y 1,4, 214 m³.

**Rangos seguros y validación** (decisión del usuario, 2026-11-27; pregunta 9). Los «rangos seguros» de la tabla son guía de balance, no una condición de arranque: la validación rechaza solo los **límites duros** (`altura_pila_m` fuera de 0,5–3,0; `volumen_apilado_m3_por_unidad` < 1 en un recurso en m³, o ≤ 0 en otra unidad; `horas_preparar_almacenamiento_por_m2` < 0). Un valor dentro de los límites duros pero fuera del rango seguro (por ejemplo, v_ap = 1,0 para la leña) se acepta; `/balance-check` lo señala.

La validación al arrancar rechaza: un tipo con `altura_pila_m` fuera de su rango (límite duro 0,5–3,0); un recurso admisible que no existe en el catálogo; un recurso admisible en algún tipo sin `volumen_apilado_m3_por_unidad`; un `volumen_apilado_m3_por_unidad` < 1 en un recurso en m³, o ≤ 0 en uno en otra unidad; una condición de guarda que no está en la lista; un límite por defecto negativo o de un recurso no admisible; una prioridad por defecto que no está en la lista.

**Contenido en `data/` (sin rango de balance):** el tipo `pila_exterior` (ID, nombre, recursos admisibles, incluidos `serrin` y `compost`, condición de guarda «al aire libre»); la lista de condiciones de guarda con su factor («al aire libre» 1 y «cubierto» 3; en el MVP solo se usa la primera); la lista ordenada de prioridades (baja, normal, alta); los límites por defecto por tipo y recurso (madera y leña sin límite, residuo vegetal 0, decisión del usuario 2026-11-27); la prioridad por defecto por ámbito (local baja, general normal, decisión del usuario 2026-11-27).

**Parámetros de otras especificaciones que se enlazan y no se duplican:** `profundidad_visible_min_m` (hidrología) e `histeresis_bajo_agua_m` (terraformación), que forman el criterio de lámina; `horas_preparar_acopio` y `capacidad_acopio_m3` (terraformación), como referencia de escala. Las masas por unidad (recursos) no se usan aquí: la capacidad es de volumen; la carga, de transporte.

**Para el modder:** puede añadir tipos de almacenamiento, condiciones de guarda y factores de apilado para sus recursos, y ajustar los valores. La lista de prioridades es cerrada (P).

## Requisitos visuales y sonoros
- **El contenido se ve en el mundo** (`produccion/recursos-y-materiales`, Requisitos visuales: el contenido de un almacenamiento se ve en proporción a lo que guarda, por recurso). Cada recurso ocupa su parte de la pila, con el mismo aspecto que en un montón (greybox: madera, troncos; leña, haz de ramas; residuo vegetal, ramaje verde y pardo sin forma de haz). La altura o la extensión de cada parte sigue a su volumen apilado (v_ap × q), por escalones finos, para que se lea si sube o baja.
- **La pila de leña que baja en invierno** se tiene que leer desde la cámara normal (recursos, Fantasía y Requisitos visuales): entre una pila llena y una a la mitad se nota la diferencia sin abrir ningún panel.
- **Suelo preparado** (P). Un almacenamiento terminado se ve aunque esté vacío: suelo despejado y apisonado en sus celdas, con el borde siguiendo la forma que dibujó el jugador, sin casillas a la vista (decisión D37 del usuario, 2026-12-13; se comprueba con capturas). No es una marca: es lo que la obra de preparación hizo en el terreno, y deja de verse al retirarlo.
- **Contorno.** El borde del almacenamiento, su tipo y su prioridad solo se ven con la herramienta o la capa de zonas abierta (las marcas son de la obra o de la herramienta: principio transversal). Las celdas en retirada, con un patrón propio en esa misma vista.
- **Exceso de capacidad** (P): si lo que guarda ocupa más que su capacidad, las pilas se ven más altas o desbordadas sobre las celdas en retirada, para que se lea que sobra.
- **Con agua:** el agua ya se ve; no hace falta marca propia. La ficha lo dice con texto.
- **Presupuesto:** decenas de almacenamientos con varias pilas cada uno, sin caída de rendimiento; la técnica, con la de los montones (→ ADR de recursos visuales).
- **Sonido:** no tiene sonidos propios; los de apilar y cargar son de transporte.

## Requisitos de interfaz
- **Ficha de un almacenamiento:** tipo; local o general; superficie y capacidad (m³ aparentes); ocupación total y por recurso (cantidad en su unidad y parte de la capacidad); lo reservado y lo comprometido; el sitio apartado de lo que viene de camino; estado (En preparación, Activo, Con agua, En retirada, celdas en retirada, exceso), siempre con texto y no solo con color.
- **Condiciones por recurso** en la ficha: el límite («sin límite», un número, o «no admitir», que es 0) y, para el almacenamiento, la prioridad (baja, normal, alta). Cambiarlos es un comando que se aplica en el paso siguiente (regla 16). (P) Copiar las condiciones de un almacenamiento a otro.
- **Retirar y anular la retirada**, desde la ficha o con la herramienta de zonas.
- **Sin avisos propios** (P). Un almacenamiento lleno o un montón sin sitio no son estados críticos: se ven en el mundo (la pila llena, los montones) y en el panel de existencias de recursos (la línea de montones sueltos). La falta de leña para el calor la avisará `colonos/necesidades`, que es quien sufre el estado. Ningún aviso predice que algo «se llenará» o «faltará» (principio transversal).
- **Panel de existencias:** es de `produccion/recursos-y-materiales` y ya separa lo que está en almacenamientos no disponibles (con agua) y en montones; no se duplica aquí.

📌 Interfaz: el ux-designer debe especificar la ficha del almacenamiento y la edición de límites y prioridad en `docs/10-sistemas/interfaz/` antes de las historias, junto con la extensión de zonas de las herramientas de trazado.

## Referencias cruzadas
| Especificación | Qué se usa | Sección |
|---|---|---|
| produccion/recursos-y-materiales | Regla 3 (m³ reales); regla 4 (sitio, lote); regla 6 (tipos de entrada, inicial); regla 7 (existencias, no disponible, alcanzable lo decide transporte); regla 8 (reservas, reservas que viajan); regla 9 (dónde nace, cabe en parte, cuarta manera, celda libre, plantas retiradas); regla 10 (prioridad o filtro; factor de apilado); regla 11 (condiciones de guarda); regla 14 (operaciones indivisibles); Estados; Casos límite (almacenamientos; economía) | Reglas 1, 4, 5, 7–13, 16; F2, F3; Economía |
| mundo/terraformacion | Regla 3, punto 1 (tramos de vaciado y traslado antes); regla 5 (acopio: qué guarda, preparación, retirada, con agua, acopio pisado, acopio sobre un montón); regla 13 (plantas retiradas, montones de la huella); regla 14 (criterio de lámina, Bajo agua) | Reglas 1, 8, 11–14 |
| logistica/caminos | Regla 8 (lo que corta el paso; un montón no lo corta); reglas 11 y 12 (madera de una pasarela borrada o desmantelada) | Reglas 8, 13, 14 |
| agua/hidrologia | Lámina por celda; `profundidad_visible_min_m` | Regla 11 |
| partida/tiempo | Reglas 10 y 12 (orden de los comandos, fase 1) | Regla 16 |

## Pendiente de arquitectura (→ ADR)
- **Estado de cada almacenamiento.** Quién guarda las celdas, los límites, la prioridad, el estado y el sitio apartado, y cómo se coordina con el estado de las cantidades, que es de recursos (sus traspasos indivisibles, regla 14).
- **Cantidades exactas en el hueco.** F3 divide por v_ap: cómo se representa para que apartar el hueco entero y llenarlo deje exactamente 0 de hueco, sin error acumulado (ADR de cantidades exactas de recursos).
- **Consulta de huecos para transporte.** Cómo encuentra transporte, sin recorrer todos los almacenamientos en cada paso, los de mayor prioridad con hueco para un recurso (por ejemplo, un índice por recurso y prioridad, recalculado por evento).
- **Esquema de `data/`.** Tipos, condiciones de guarda, prioridades, límites por defecto y factores de apilado; validación al arrancar (Parámetros) y conversión a estructuras tipadas.
- **Recursos visuales.** Cómo se dibujan las pilas por recurso y su escalonado, con la técnica de los montones.
- **Mods y guardado.** Un tipo añadido por un mod que desaparece de un guardado; IDs estables de los almacenamientos en el guardado.

## Preguntas abiertas
Las once preguntas (las siete de la redacción y las cuatro de la primera revisión) están **resueltas por el usuario el 2026-11-27**, con la opción recomendada en todas. Se conservan numeradas porque otros documentos las citan. Lo que sigue pendiente es la propagación a los documentos de otros sistemas (abajo) y lo que depende de especificaciones que no existen (zonas, transporte, obras).

1. **Resuelta (usuario, 2026-11-27): residuo vegetal por defecto** (regla 5). Límite por defecto 0 en `pila_exterior`: el residuo se queda en montones hasta que el jugador le dé un sitio. Descartadas: admitido sin límite; admitido con un límite por defecto.
2. **Resuelta (usuario, 2026-11-27): ¿un almacenamiento corta el paso?** (regla 8). No, como un montón suelto: los pasillos están en el factor de apilado y no se toca `logistica/caminos`. Descartada: cortar el paso mientras guarde algo.
3. **Resuelta (usuario, 2026-11-27): destino de lo que dejan las plantas retiradas por una obra y los montones de su huella** (regla 13). El más cercano en línea recta entre la celda libre más cercana y el almacenamiento más cercano con hueco; si empatan, el almacenamiento. Descartadas: siempre la celda libre; siempre el almacenamiento.
4. **Resuelta (usuario, 2026-11-27): obras que pisan un almacenamiento** (regla 14). Construible, con un tramo de vaciado como el de un acopio pisado; las celdas salen del almacenamiento al terminar. Descartada: no construible.
5. **Resuelta (usuario, 2026-11-27): prioridad por defecto** (reglas 4 y 6). Local baja y general normal. Descartada: todas normal.
6. **Resuelta (usuario, 2026-11-27): preparar un almacenamiento** (regla 8). Una obra de `horas_preparar_almacenamiento_por_m2` por m², sin material. Descartada: gratis e inmediato.
7. **Resuelta (usuario, 2026-11-27): tierra y piedra sueltas en el MVP** (regla 3). La pila exterior no las admite; un montón de tierra o de piedra lo lleva transporte al acopio con sitio más cercano. Descartada: admitir piedra en la pila. Confirmado por `logistica/transporte` (2026-11-30, regla 5, demanda 2): ya no es provisional.

Decisiones tomadas tras la primera `/design-review` (2026-11-27), con la opción recomendada en las cuatro:

8. **Resuelta (usuario, 2026-11-27, tras la primera revisión): pila sobre un camino** (regla 8). Permitida, como un acopio o un montón; se quita «un camino» de la regla 8 y de CA-21, y `logistica/caminos` no cambia. Descartada: mantener la prohibición y corregir caminos.
9. **Resuelta (usuario, 2026-11-27, tras la primera revisión): rangos seguros y validación** (Parámetros). Los rangos seguros son guía de balance; la validación rechaza solo los límites duros (altura 0,5–3,0, v_ap ≥ 1, horas ≥ 0). CA-01 y CA-31 se ajustan. Descartada: validar también los rangos seguros.
10. **Resuelta (usuario, 2026-11-27, tras la primera revisión): contigüidad** (regla 1). Solo se exige al delimitar o ampliar; después puede quedar en trozos que siguen siendo un solo almacenamiento. Descartadas: prohibir reducir o pisar si lo parte; que cada trozo sea un almacenamiento nuevo.
11. **Resuelta (usuario, 2026-11-27, tras la primera revisión): preparación con agua** (regla 11). La preparación se pausa mientras el almacenamiento está Con agua. Descartada: que siga.

**Propagaciones que esta especificación necesita en documentos de otros sistemas.** Las de recursos, terraformación y caminos **ya están aplicadas** (comprobado en la primera revisión, 2026-11-27); queda lo de transporte y lo anotado en `revisiones.md`. Se conserva la lista como registro:
- `produccion/recursos-y-materiales` (aprobada): la celda libre más cercana excluye las celdas de almacenamiento (regla 8 de aquí); el destino de las plantas retiradas es el de la regla 13 de aquí; el factor de apilado y la prioridad o filtro (límite 0) son de este subsistema.
- `mundo/terraformacion` (aprobada): la obra que pisa un almacenamiento lo vacía con un tramo de vaciado (regla 14); el destino de lo que dejan sus plantas y los montones de la huella (regla 13); el montón suelto de tierra o piedra va a un acopio.
- `logistica/caminos` (aprobada): la obra de camino que pisa un almacenamiento (regla 14). El paso no cambia. Tampoco cambia por la decisión 8: una pila sobre un camino ya la da por posible.
- `produccion/recursos-y-materiales` (aprobada), propuestas de la primera revisión, **para la principal**: regla 8 («En el MVP solo lo hace el acopio que pisa una obra») debe incluir el almacenamiento pisado (regla 14 de aquí); regla 9 («No hay montón en una celda con acopio») debe incluir las celdas de almacenamiento; el párrafo de plantas retiradas aún dice «Propuesta a terraformación», ya aplicada.
- `logistica/transporte` (aprobada 2026-11-30): confirmó la frontera y el traslado de tierra y piedra sueltas al acopio; aplicado en admin (2026-11-30).

Decisiones del usuario que esta especificación aplica y no reabre (2026-11-26): almacenamiento guarda en el MVP madera, leña y residuo vegetal, para que la leña llegue al calor mínimo; prioridad o filtro por recurso para que el residuo no desplace a la leña; el factor de apilado de la leña y la madera es de este subsistema; el destino de un deterioro en tránsito es de `logistica/transporte`; el acopio solo guarda materiales de obra; lo que terraformación manda en tránsito a un almacenamiento llega a un almacenamiento de este subsistema; un montón suelto no se reserva.

### Cambio admin 2026-12-30: preguntas abiertas
- `[PREGUNTA: aplicada la recomendada — la despensa es un edificio cuya huella, al terminar, es un almacenamiento del tipo `pantry` con `altura_pila_m` 1,5, sin preparación aparte, con la prioridad por defecto de su ámbito; anegada, está Con agua (regla 11)]` Las reglas 1 y 8 hablan de celdas preparadas que pertenecen a una zona: falta decir cómo se casa con un edificio, y qué pasa con lo guardado al demolerla (recomendado: En retirada antes de demoler).
