---
titulo: Obras
sistema: construccion/obras
estado: aprobado
fecha: 2026-11-27
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/logistica/almacenamiento/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/colonos/atributos-y-habilidades/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/avisos/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
---

# Obras

## Resumen

Obras ejecuta el trabajo de construir y de demoler. Los sistemas que cambian el mundo (terraformación, caminos, almacenamiento y, más adelante, edificios y obras hidráulicas) deciden **qué** cambia y en qué orden mínimo, y le entregan **tramos**: unidades de trabajo con sus horas, su material y su efecto. Obras decide **quién y cuándo**: ofrece plazas a `colonos/trabajo`, suma las horas que los colonos trabajan en el sitio, hace llegar el material, aplica la espera bajo el agua y avisa al dueño cuando un tramo termina. No decide qué se construye ni cuánto cuesta, y el jugador no manda sobre colonos concretos.

> **Referencia rápida** — Capa: `Núcleo` · Prioridad: `MVP` · Depende de: `produccion/recursos-y-materiales, colonos/trabajo (contrato provisional), mundo/generacion-del-mapa (débil: terreno), logistica/transporte (contrato confirmado), agua/hidrologia (débil: lámina), partida/tiempo (débil)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Pilar 5. Una comunidad de generaciones; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

Implícito, como dice el README del subsistema; no hay un borrador propio.
- §4, Terraformación: «Allanar, excavar, elevar, terrazas y muros verticales, **con trabajo de colonos**. Es lenta, costosa y permanente».
- §3, Día a día: «Los colonos se asignan a los puestos y ejecutan el trabajo; los transportistas unen los almacenes. El jugador no mueve recursos a mano».
- §4, Edificios y Logística: lo que se dibuja lo construyen los colonos.
- Borradores: ninguna fila de `trazabilidad-borradores.md` tiene a obras como destino único. Las de caminos (`logistics.md`, «Caminos») dejan pendiente para obras «la ejecución»; este documento la recoge (reglas 1 a 8). Las de agua (canales, pozos, diques) esperan a `agua/obras-hidraulicas`, que usará este contrato sin cambiarlo.

## Visión general

Todo lo que cambia el mundo con trabajo pasa por aquí. El jugador dibuja y confirma (herramientas de trazado); el dueño del cambio lo parte en **tramos**; obras los ejecuta con los colonos que `colonos/trabajo` le asigna.

Obras se reduce a cinco responsabilidades:
1. **Orden de ejecución** de los tramos, dentro del orden mínimo que impone su dueño.
2. **Plazas y trabajo:** cuántos colonos caben en un tramo, y cuánto avanza con ellos.
3. **Material en la obra:** pedir que llegue lo reservado y no avanzar más allá de lo llegado.
4. **Estados de ejecución:** esperar el agua, pausar lo bloqueado, empezar, terminar, cancelar.
5. **Lo que se ve:** colonos trabajando, material en el sitio y las marcas de obra mientras la obra existe.

Lo que **no** es de obras: la forma del terreno, las reglas de un camino o un almacenamiento, cuánto cuesta cada cosa (el dueño da las horas y el material), a quién se asigna cada colono (trabajo), cómo viaja el material (transporte) ni los avisos del dueño.

## Fantasía del jugador

El jugador traza una zanja y confirma. No elige quién cava ni cuándo: ve a los colonos llegar al primer tramo, el montón de tierra crecer a un lado y el terreno cambiar tramo a tramo. Si falta madera, el tramo espera y se ve. Si el río crece, los colonos dejan la excavación y vuelven cuando baja. Una colonia pequeña tarda; una grande, no. La obra es lenta y costosa (§4) y se lee en el valle, no en un panel.

## Diseño detallado

### Reglas

1. **Tramo: la unidad de obra** (contrato con los dueños; reutiliza el «tramo» de `mundo/terraformacion`, regla 3).
   - Lo crea el dueño al confirmar un encargo (terraformación: encargos, cierres, vaciados y traslados; caminos: superficie, pasarelas y desmantelamientos; almacenamiento: preparación; más adelante, edificios y obras hidráulicas). Un mod de código lo crea con un comando de su propio encargo, nunca tocando el estado (`CLAUDE.md`, datos y mods).
   - Cada tramo declara a obras:
     - un identificador estable y su dueño, y el encargo, lote o grupo al que pertenece;
     - su **tipo** (de `data/`: ver regla 6);
     - una secuencia de **unidades de trabajo**, cada una con sus **horas** y, opcionalmente, un efecto al completarse (por ejemplo, una por cada planta que hay que retirar y la última con el cambio principal). Como mucho una unidad consume material, la del cambio principal (F2 y F3). Las horas son horas de colono de referencia (regla 4);
     - su **área de trabajo** en m² (para las plazas, regla 3) y sus **celdas de trabajo** (donde hay que estar y donde se mide el agua);
     - sus **dependencias**: los tramos que deben estar terminados antes (el orden mínimo del dueño, por ejemplo `mundo/terraformacion`, regla 3) y las condiciones de espera que el dueño ya lleva (esperando tierra o material);
     - el **material** reservado y de dónde sale;
     - su **preferencia de orden** (caminos pide recorrer de origen a destino);
     - el **efecto final**: lo que el dueño aplica al terminar.
   - Obras no interpreta el efecto ni valida la física: el dueño la validó al confirmar. Obras comprueba que el conjunto de dependencias no tiene ciclos; si los tiene, rechaza el encargo entero como un error del emisor (`partida/tiempo`, regla 10).
   - Un tramo con cero horas y sin material (encargo nulo, solo de un mod o del modo de validación) termina en el paso siguiente sin colonos.

2. **Orden de ejecución** (decisión de obras: `mundo/terraformacion`, regla 3, «Obras decide el orden… dentro de este orden mínimo»).
   - Un tramo es **ejecutable** cuando: todas sus dependencias están terminadas, no está Bajo agua, no tiene una espera del dueño (esperando tierra o material), su encargo no está Bloqueado y no está Cancelado.
   - Entre los ejecutables, el orden es: primero la **prioridad** del encargo (regla 9; decisión del usuario, 2026-11-27), después el orden de **confirmación** (número de secuencia de la orden; un lote o un grupo de camino cuentan por su primer encargo), después la **preferencia** del dueño y por último el identificador del tramo.
   - Obras publica a trabajo las plazas de los tramos ejecutables en ese orden. Los tramos de cierre de un encargo cancelado (`mundo/terraformacion`, regla 12) conservan el orden del encargo.
   - No hay reparto equitativo: los colonos van llenando las plazas del primer tramo, después las del siguiente. Así se termina antes lo ya empezado y se ven tramos acabados, no una obra entera a medias.

3. **Plazas** (límite físico por área; decisión del usuario, 2026-11-27). En un tramo solo caben tantos colonos como su área permite: `plazas = max(1, ⌊area_trabajo_m2 / m2_por_colono_en_obra⌋)` (F1). Un tramo de muro de 1 m² admite uno; una pasarela larga, muchos. Las plazas no dependen del número de colonos de la colonia.

4. **Trabajo y avance** (contrato provisional con `colonos/trabajo`, fijado así por decisión del usuario, 2026-11-27; trabajo lo confirma o ajusta al especificarse, sin que obras elija colonos).
   - La unidad es la **hora de colono de referencia**: un colono con eficiencia 1 trabajando una hora en el sitio. Las horas de `mundo/terraformacion` (F3) y de `logistica/caminos` (F5) son de esa unidad.
   - Obras publica a `colonos/trabajo`, por paso, los **puestos de obra**: un puesto por cada plaza de un tramo ejecutable, con su categoría y atributos (regla 6), su sitio y su orden. Trabajo los cubre con **constructores** (decisión del usuario, 2026-11-27, modelo de trabajo): los genéricos de las zonas urbanas de dominio construcción y, mientras tenga aforo, los del campamento (`produccion/zonas`, reglas 8 y 16), al que mejor encaja; obras no elige colonos ni los reasigna. Los puestos de obra son los de todo el mapa, por el orden y la prioridad de obras: no se asignan obras a zonas.
   - Trabajo devuelve, por colono asignado a un tramo, las **horas en el sitio** de ese paso (cuando ya está en las celdas de trabajo y no se desplaza, come, duerme o descansa) y su **eficiencia** (atributos, habilidad, herramienta, ánimo: la fórmula es de trabajo, no de obras).
   - El avance de un tramo crece con la suma de `horas_en_sitio × eficiencia` de sus colonos, **multiplicada por k** = `factor_calendario` (F2; opción C del tiempo observable, decisión del usuario, 2026-11-30: el trabajo rinde k por hora y se ve a ritmo k; las horas de los dueños siguen en cifras reales). Es un proceso por paso de la fase 2 de `partida/tiempo` (regla 12), que corre después de los procesos del agua y de «Bajo agua» (`mundo/terraformacion`, Cadencias), con el trabajo del reloj del día (`partida/tiempo`, regla 4). Un tramo que acaba de pasar a Bajo agua en ese paso no avanza.
   - Un tramo con el avance a medias conserva lo hecho cuando se queda sin colonos, queda Bajo agua, se pausa por un encargo Bloqueado o cambia el orden. Lo hecho solo se pierde si se cancela (regla 8).
   - **Habilidad de los colonos.** Obras no toca atributos ni habilidades. Cada hora trabajada se informa a trabajo con la categoría y los atributos de la regla 6, y trabajo la suma al cierre del día para `colonos/atributos-y-habilidades` (su regla 8 y su interfaz con trabajo).
   - **Qué no hay:** el jugador no asigna colonos a un tramo. Si quiere más manos en una obra, crea condiciones: prioridad (regla 9), menos obras a la vez, más aforo de construcción; y, si quiere, fija colonos a una zona de construcción (asignación manual, `produccion/zonas`, regla 13; nunca obligatoria: pilar 2, sin microgestión obligatoria).

5. **Material en la obra** (contrato confirmado por `logistica/transporte`, regla 8, aprobada 2026-11-30; decisión del usuario, 2026-11-27: el avance no pasa de lo llegado).
   - **Contrato de pedidos.** Un *pedido de entrega* lleva obra y tramo, recurso, cantidad, la reserva y el punto de entrega; transporte publica la **llegada** por pedido y el fin del pedido. Un *pedido de traslado o vaciado* lleva origen, destino fijado por su dueño y lo que se mueve con su reserva o compromiso; transporte publica el **fin del traslado** cuando todo llegó. Sin ningún puesto de acarreo cubierto, el material lo trae el propio constructor (`logistica/transporte`, regla 2b); sin constructor ni porteador, el tramo queda Pendiente (caso 11). Si la obra se cancela, los viajes sin cargar se cancelan y los ya cargados terminan en el destino que declara el dueño (terraformación, regla 12).
   - **La tierra de un corte a los rellenos** de un mismo encargo (tránsito directo, recursos, regla 9) no es un pedido a transporte: es trabajo de los constructores del tramo, dentro del coste de transporte de su F3, con la capacidad de carga de F1 y F2 de `logistica/transporte` como referencia (propuesta de transporte, pregunta 9, aplicada 2026-11-30).
   - El dueño reserva el material al servir sus tramos (`mundo/terraformacion`, reglas 4 y 9; `produccion/recursos-y-materiales`, reglas 7 y 8). Obras decide **cuándo** se pide el transporte: en cuanto un tramo es ejecutable salvo por el material que ya tiene reservado, pide a transporte que lleve cada reserva a su sitio. Así el material va de camino antes de que lleguen los colonos, pero no se lleva material para tramos que aún esperan a otro.
   - Lo que llega queda **en la obra**: no cuenta en las existencias, no es un montón suelto y no corta el paso (`produccion/recursos-y-materiales`, reglas 7 y 9). Se ve en el sitio (requisitos visuales).
   - **El trabajo que usa material no pasa de lo llegado.** Una unidad que consume material avanza como mucho hasta `horas × fracción_llegada` (F3), con la fracción del recurso al que más le falta. No se rellena con tierra que no ha llegado ni se levanta un muro sin piedra. Las unidades que no usan material (retirar una planta, por ejemplo) avanzan sin él.
   - El material se **consume** cuando el tramo termina, de una vez, por el sistema dueño que lo declara (`produccion/recursos-y-materiales`, regla 6): lo que llegó y no se usó vuelve al destino que fija el dueño (terraformación, regla 12). Nada se gasta a medias.
   - Los tramos de **traslado y vaciado** (`mundo/terraformacion`, reglas 5 y 13; `logistica/almacenamiento`, reglas 8, 13 y 14) no llevan horas de obras: su trabajo es de transporte. Obras pide el movimiento a transporte con el origen, el destino y la reserva que fija el dueño, y el tramo termina cuando transporte dice que todo llegó. Tampoco usan plazas. El trabajo de transporte lo hacen los porteadores de logística donde los hay y, donde no, los colonos de la cuadrilla (`logistica/transporte`, regla 2b; cambio admin 2026-12-17).
   - Lo que dejan las plantas retiradas nace en tránsito (`mundo/terraformacion`, regla 13) y no hace esperar a su tramo: su traslado es aparte.

6. **Tipos de tramo y quién trabaja** (tabla de Parámetros: decisión del usuario, 2026-11-27). Cada tipo se declara en `data/` con su categoría de trabajo, su atributo principal y su secundario, para `colonos/atributos-y-habilidades` y `colonos/trabajo`. Los valores iniciales son una propuesta (tabla de Parámetros). Mientras `colonos/trabajo` no se especifique, obras los declara; después, el contrato lo ajusta trabajo, que es el dueño de los puestos.

7. **Espera bajo el agua** (`mundo/terraformacion`, regla 14; `logistica/caminos`, reglas 6 y 9; criterio del usuario, 2026-11-25: el juego valida la física, no el estado del agua).
   - Obras es quien **detiene el trabajo**. El dueño dice qué celdas cuentan (las celdas con corte pendiente, la superficie de un camino, los dos extremos de una pasarela) y obras mide la lámina de cada una en cada paso con el criterio compartido (tras la apertura de un encargo, lote o grupo, sus cortes ya no cuentan: `mundo/terraformacion`, reglas 3 y 14): un tramo pasa a Bajo agua cuando alguna celda de trabajo llega a `profundidad_visible_min_m` + `histeresis_bajo_agua_m` y sale cuando todas bajan de `profundidad_visible_min_m`, estrictamente (`agua/hidrologia`, regla 6). Esos parámetros son de terraformación e hidrología: obras los lee.
   - Qué tipos esperan bajo el agua lo fija el dueño: los cortes sí; los rellenos, los muros y la elevación no (se levanta un dique dentro del agua); la superficie de un camino y los extremos de una pasarela, sí; el desmantelamiento de una pasarela, por sus extremos; el vaciado de un acopio o de un almacenamiento con agua y el traslado de un montón con agua encima, sí (`mundo/terraformacion`, reglas 5 y 13; `logistica/almacenamiento`, regla 14); la preparación de un almacenamiento se pausa mientras está Con agua (`logistica/almacenamiento`, regla 11). Se puede **cancelar** un desmantelamiento de pasarela: no se ha deshecho nada, así que la pasarela sigue como construida o cortada según el agua y el trabajo hecho se pierde; sus celdas de trabajo son sus dos extremos, como al construirla (decisión del usuario, 2026-11-27; `logistica/caminos`, regla 11).
   - **Es una consecuencia, no una validación.** El agua nunca hace un encargo no construible ni lo cancela, y obras no la mira al confirmar (herramientas, regla 4). **No hay vados** (`logistica/caminos`, regla 9; decisión del usuario, 2026-11-26): un camino que cruza el agua es una obra normal que espera bajo agua mientras la haya, y un tramo cortado por el agua es un tramo parado, no un estado de error.
   - Los colonos de un tramo Bajo agua se liberan en el paso siguiente (trabajo los reasigna), el avance se conserva y el tramo vuelve a ser ejecutable al salir de ese estado. Nada se predice: no hay aviso de «el agua va a subir» ni margen.
   - El agua no es una entidad (principio transversal): obras solo lee la lámina de cada celda y no nombra masas de agua.

8. **Empezar, terminar y cancelar.**
   - **Empezado** (lo decide obras; herramientas, regla 6, y terraformación y caminos, estados). Un encargo ha empezado cuando alguno de sus tramos ha producido un efecto irreversible: una planta retirada, un tramo de traslado o vaciado con carga ya movida, material consumido, tierra movida o un tramo terminado. **Un colono asignado, en camino o trabajando sin haber completado una unidad no cuenta**, ni tampoco material llegado, porque todo eso se puede devolver. Mientras no ha empezado, cancelar no deja nada.
   - **Terminar.** Un tramo termina en el paso en que su avance alcanza todas sus horas (F2). En la fase 1 del paso siguiente, obras entrega al dueño la orden de aplicar su efecto, y el dueño lo aplica según sus cadencias (`mundo/terraformacion`, Cadencias: el cambio de altura entra como comando en la fase 1 y el agua de la fase 2 de ese paso ya lo ve). Los colonos del tramo se liberan al terminar y trabajo los reasigna. Las unidades intermedias que traen un efecto (una planta retirada) se aplican igual, cada una en la fase 1 del paso siguiente al que se completó.
   - **Cancelar** es una orden del dueño, que sabe qué hacer con lo hecho. Obras la ejecuta así: los tramos sin terminar pasan a Cancelado; sus colonos se liberan; el avance del tramo que estaba en ejecución se pierde (el efecto final nunca se había aplicado, así que no cambia nada); lo reservado y lo llegado vuelve o va donde dice el dueño (`mundo/terraformacion`, regla 12). Los tramos de cierre y de escalón abierto son del dueño y, una vez creados, se ejecutan con esta misma lógica. **Lo terminado no se deshace**: para volver atrás hay otro encargo, con su coste.
   - **Encargo Bloqueado** (`mundo/terraformacion`, estados, «Tramos de un encargo Bloqueado»). Sus tramos sin terminar se pausan en el estado en que estaban: salen de los puestos publicados, sus colonos se liberan y no avanzan; el trabajo hecho y el material llegado se conservan. Un tramo en pausa sigue pasando a Bajo agua y saliendo de él, sin avanzar. Al volver al estado anterior, el dueño recalcula el tramo con el terreno actual y obras reanuda.

9. **Prioridad de obra** (decisión del usuario, 2026-11-27: orden de confirmación más prioridad de tres niveles). Cada encargo, lote o grupo de camino lleva una prioridad de tres niveles (baja, normal, alta), normal por defecto, que el jugador cambia desde su ficha. Es una política, no una orden sobre colonos (pilar 2): cambia el orden de la regla 2 en el paso siguiente. No cancela ni deshace el trabajo en curso: los colonos que ya trabajan en un tramo se reasignan según las plazas que publique obras. La prioridad de los encargos de un mod es normal.

10. **Demolición y desmantelamiento.** Demoler es una obra como las demás (decisiones del usuario, 2026-11-26; `produccion/recursos-y-materiales`, regla 6, entrada d; `logistica/caminos`, regla 11).
    - El dueño crea un tramo de demolición con sus horas (`mundo/terraformacion`, F3, `horas_demoler_muro_m2`; `logistica/caminos`, F5, `fraccion_trabajo_desmantelar_pasarela`) y su efecto final. No lleva material.
    - Mientras dura, lo que se demuele sigue existiendo y funcionando, con su marca de obra «desmantelando» (`logistica/caminos`, regla 11): una pasarela se sigue recorriendo y se corta y se reabre con el agua. **Al terminar, desaparece de una vez.** Es la misma regla que al construirla: no hay obra a medias en el mundo, solo trabajo hecho y material llegado.
    - **La pasarela es desmantelable y su madera se recupera.** Al terminar, la madera consumida de la pasarela entra como **recuperada** (`produccion/recursos-y-materiales`, regla 6 d) y nace entera, como un solo montón suelto, en la celda libre más cercana al centro de la pasarela fuera de la huella del desmantelamiento (las celdas bajo su tablero no valen; regla 9 de recursos). Obras solo entrega la orden: el dueño declara la entrada.
    - Un desmantelamiento nunca recupera lo que no gastó: la madera de una pasarela aún en obra no es una entrada y pasa a montón (recursos, regla 6 d).

11. **Qué no hace obras.** No crea ni destruye recursos, no cambia el terreno ni el estado de un camino o de un almacenamiento, no mueve material por su cuenta ni decide la habilidad de un colono. Todo cambio le llega a otro sistema como una orden de obras que ese sistema valida y aplica (`CLAUDE.md`: un mod no modifica el estado directamente, envía comandos).

12. **Preparar un almacenamiento y despejar un acopio** (`logistica/almacenamiento`, reglas 8 y 14; `mundo/terraformacion`, regla 5; decisión del usuario, 2026-11-27, pregunta 6).
    - Delimitar un almacenamiento, o ampliarlo (sus celdas nuevas: `logistica/almacenamiento`, regla 12), encarga una **obra de preparación**: un tramo de `horas_preparar_almacenamiento_por_m2` por metro cuadrado, **sin material**, con el área de las celdas como área de trabajo. Mientras dura, el almacenamiento está En preparación y no recibe nada; al terminar, su dueño absorbe los montones de sus celdas. Obras no cambia esos valores: los pone almacenamiento.
    - Colocar un acopio a mano es una pequeña obra de `horas_preparar_acopio` (terraformación, regla 5); el automático suma sus horas al tramo que lo crea. Se tratan igual.
    - **Obra que pisa un almacenamiento o un acopio.** El dueño crea antes un tramo de **vaciado** (regla 5, traslado) y los tramos que tocan esas celdas lo tienen como dependencia, para que obras no los ejecute antes. Con agua en el almacenamiento, el tramo de vaciado está Bajo agua (terraformación, reglas 5 y 14) y solo esperan los que dependen de él.

13. **Determinismo.** Los encargos y las prioridades son comandos. No hay azar. Los empates se resuelven por identificador: tramos, encargos, colonos. Las horas de cada colono se suman en un orden fijo (por identificador), así que el resultado no depende de en qué orden se procesan (→ ADR: unidades de trabajo exactas, sin error de coma flotante acumulado). Con el mismo estado y los mismos comandos, el avance y el orden son los mismos. Obras no guarda nada fuera de su estado: avance, unidades hechas, material llegado, prioridades y orden de confirmación van al guardado (`partida/guardado`).

14. **Modo de validación** (ciclo 7 del mapa de sistemas; decisión del usuario, 2026-11-27: se conserva como modo técnico). Hasta que obras exista, terraformación y caminos aplican el cambio directamente. Con obras, ese modo se conserva solo como modo técnico (pruebas y SimCli): los tramos terminan en el paso siguiente, sin colonos y sin material, en el orden mínimo y por identificador. No se ofrece al jugador. Se elige con un parámetro de `data/` al crear la partida, y la partida lo guarda.

### Estados y transiciones

El vocabulario de los tramos de `mundo/terraformacion` (estados) manda; los tramos de caminos y almacenamiento usan los mismos nombres. Obras añade solo lo que sigue.

**Tramo de obra** (obras es dueño de las transiciones que dependen del trabajo)

| Estado | Pasa a | Cuándo |
|---|---|---|
| Pendiente | En ejecución | Es ejecutable (regla 2) y llega **el primer colono al sitio** (a sus celdas de trabajo; decisión del usuario, 2026-11-27). Con colonos asignados pero aún en camino, sigue Pendiente |
| Pendiente | Esperando tierra / material | Lo decide el dueño (terraformación): le falta su reserva. Obras no lo cambia |
| Pendiente o En ejecución | Bajo agua | Alguna celda de trabajo supera el umbral de entrada (regla 7) |
| Bajo agua | Pendiente | Todas las celdas de trabajo bajan del umbral de salida. El avance se conserva |
| En ejecución | Pendiente | Se queda sin ningún colono en el sitio (de noche, un colono que enferma o muere, trabajo los reasigna a otro puesto o el tramo deja de ser el primero en el orden). Conserva el avance |
| En ejecución | Terminado | El avance alcanza todas sus horas (F2): el efecto se aplica en la fase 1 del paso siguiente (regla 8) |
| Cualquiera menos Terminado | Cancelado | El dueño cancela su encargo (regla 8) |
| Cualquiera menos Terminado y Cancelado | (en pausa) | Su encargo está Bloqueado: el tramo se queda en su estado, sin colonos, con avance y material conservados (regla 8); sigue entrando y saliendo de Bajo agua. Al desbloquearse sigue en el estado en que esté |

«En pausa» no es un estado del tramo: es lo que se ve de un tramo cuyo encargo está Bloqueado, que se queda en el estado en que estaba (`mundo/terraformacion`, «Tramos de un encargo Bloqueado»); el estado Bloqueado es del encargo, de su dueño. «Sin colonos» no es un estado del tramo: es una **marca del encargo** que se pone solo cuando **ningún tramo ejecutable** del encargo tiene colonos (ninguna plaza ocupada); los tramos que esperan turno no llevan marca, y la ficha da el detalle por tramo (decisión del usuario, 2026-11-27; requisitos visuales).

**Encargo** (el de cada dueño; obras solo lee y decide «Empezado»): Confirmado sin empezar → Empezado cuando se cumple la regla 8; los demás pasos son del dueño.

**Unidad de trabajo:** Pendiente (aún no es su turno) → En curso (es la primera sin completar) → Completada (el avance acumulado llega a su total). Una unidad completada con efecto lo entrega al dueño en la fase 1 del paso siguiente.

**Cadencias** (fases del paso de `partida/tiempo`, regla 12)

| Qué | Cuándo |
|---|---|
| Orden de confirmación, prioridad, cancelación y cualquier comando de obras | Fase 1 del paso siguiente al que se emiten, en el orden total de `partida/tiempo`, regla 10 |
| Efecto de una unidad o de un tramo terminado | Obras entrega la orden en la fase 1 del paso siguiente al que se completó; el dueño la aplica en esa fase (`mundo/terraformacion`, Cadencias) |
| Puestos de obra publicados y plazas | Una vez por paso, en la fase 2, antes de que trabajo asigne |
| Avance de los tramos | Proceso por paso de la fase 2, después de los procesos del agua y de «Bajo agua», con las horas en sitio de ese paso |
| Pedidos de material a transporte | Fase 2, al ser ejecutable un tramo (regla 5) |
| Agua sobre las celdas de trabajo | Lámina de cada celda en cada paso (no el estado diario de hidrología), como `mundo/terraformacion`, regla 14 |
| Habilidad aprendida | Trabajo suma las horas por (categoría, atributo principal, atributo secundario) al cierre del día (`colonos/atributos-y-habilidades`) |

### Interacción con otros sistemas

| Sistema | Entra a obras | Sale de obras | Dueño |
|---|---|---|---|
| mundo/terraformacion | Encargos, lotes y grupos con sus tramos, horas, material, celdas de trabajo, orden mínimo y efecto; cancelaciones; estado Bloqueado | «Empezado», estado de cada tramo, tramo terminado; la espera bajo el agua (regla 7) | Terraformación: qué cambia y el orden mínimo. Obras: quién y cuándo |
| logistica/caminos | Encargos de camino, superficie y pasarelas, y desmantelamientos; orden preferido (origen a destino) | Lo mismo que a terraformación; el avance de la pasarela y del desmantelamiento | Caminos: qué se construye y qué se demuele. Obras: quién y cuándo |
| logistica/almacenamiento | Obra de preparación (horas por m²) y tramos de vaciado | Fin de la preparación; fin del vaciado | Almacenamiento: qué quiere y adónde va lo que guarda. Obras: ejecución |
| produccion/recursos-y-materiales | Reservas del dueño (existencias libres) | Material llegado y su consumo, al terminar (declarado por el dueño), y la madera recuperada | Recursos: existencias y conservación. Obras: cuándo llega y cuándo se gasta |
| colonos/trabajo (contrato provisional) | Colonos asignados, horas en sitio y eficiencia | Puestos de obra: plazas, categoría, atributos, sitio y orden | Trabajo: a quién y cuánto rinde. Obras: cuántas plazas y en qué orden |
| colonos/atributos-y-habilidades | — | Categoría y atributos de cada hora trabajada (a través de trabajo) | Atributos: la habilidad |
| logistica/transporte (aprobada; contrato confirmado) | Llegada de material; fin de traslados y vaciados | Pedidos de entrega; encargos de traslado y vaciado | Transporte: quién lleva y cuánto cuesta. Obras: cuándo y adónde |
| agua/hidrologia | Lámina de agua por celda | — | Hidrología: el agua. Obras: lo que el agua hace al trabajo |
| partida/tiempo | Fases del paso, reloj del día, orden total de comandos | Procesos por paso en la fase 2 | Tiempo |
| produccion/zonas (borrador) | Obras de preparación que declare un tipo de subzona al delimitarse (como almacenamiento); obras de edificios, a través de `construccion/edificios` | Las celdas de las obras en curso | Zonas: dónde. Obras: ejecución |
| interfaz/herramientas-de-trazado | Comandos de confirmar, cancelar y prioridad | Si un plano ha empezado; progreso para la ficha | Herramientas: el dibujo. Obras: «Empezado» |
| interfaz/avisos | — | Ningún aviso propio en el MVP (decisión del usuario, 2026-11-27); el estado de sus tramos alimenta los avisos de los dueños | Avisos |
| interfaz/ciclo-de-luz | Contrato de noche y aspecto de las marcas (regla 10) | Sus marcas de obra, que lo cumplen | Ciclo de luz |
| [construccion/edificios](../edificios/especificacion.md) (aprobada) | Tramos de edificio (`cimientos_edificio`, `muros_edificio`, `tejado_edificio`, `demolicion_edificio`) | El mismo contrato | Edificios: qué se construye. Obras: ejecución |
| agua/obras-hidraulicas (sin especificación) | Tramos de canal, de pozo, de dique | El mismo contrato | Obras hidráulicas: qué se construye. Obras: ejecución |

## Fórmulas

### F1. Plazas de un tramo

`plazas = max(1, ⌊area_trabajo_m2 / m2_por_colono_en_obra⌋)`

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `area_trabajo_m2` | real | > 0 | m² | dueño del tramo | Área donde se trabaja: la huella del tramo, la superficie del camino, el tablero o el almacenamiento |
| `m2_por_colono_en_obra` | real | 1–25 | m²/colono | data/ | Espacio que ocupa un colono trabajando (propuesta: 4) |
| `plazas` | entero | ≥ 1 | colonos | calculado | Cuántos colonos caben a la vez |

**Rango de salida:** 1 o más. Siempre cabe al menos uno. **Ejemplo:** un tramo de 4 × 4 m (16 m²) con 4 m² por colono: 4 plazas. Uno de 3 m²: 1 plaza. Un almacenamiento de 100 m²: 25 plazas (el trabajo lo limita la preparación por m², no las plazas).

### F2. Avance de un tramo en un paso

`Δavance = k × Σ_c ( horas_sitio(c, paso) × eficiencia(c) )`
`avance' = min( avance + Δavance , avance_máx )`, y `avance_máx = horas_unidades_sin_material + horas_unidad_con_material × fracción_llegada` (F3), acotado por el total de horas del tramo.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `c` | colono | — | — | trabajo | Colono asignado al tramo que está en el sitio en el paso |
| `horas_sitio(c, paso)` | real | 0 – `paso_mundo_s` / 3600 | h | trabajo | Horas de ese paso que el colono pasa trabajando en las celdas de trabajo |
| `k` | real | > 0 (6,0875 con 15 días por estación) | — | `partida/tiempo` (F2, `factor_calendario`) | Factor de actividad: el trabajo rinde k horas de referencia por hora en el sitio. Sin parámetro nuevo |
| `eficiencia(c)` | real | ≥ 0 (1 = referencia) | — | trabajo | Cuánto rinde el colono; la fórmula es de trabajo |
| `avance` | real | 0 – horas del tramo | h de referencia | estado de obras | Trabajo hecho |
| `horas` | real | ≥ 0 | h de referencia | dueño | Total del tramo (suma de sus unidades) |

**Rango de salida:** 0 a `horas`. Termina cuando `avance` = `horas`. El exceso de un paso que sobrepasa el final se pierde y no pasa a otro tramo. **Ejemplo** (paso de 60 s, k = 6,0875): 4 colonos con eficiencia 1 en el sitio suman 6,0875 × 4 × (1/60) = 0,406 h de referencia por paso. El tramo del ejemplo de terraformación (116 h) con 4 colonos tarda 116 / (4 × 6,0875) = 4,76 h de trabajo en sitio (antes, 29 h): unos 29 h naturales de trabajo, como en la realidad. Un colono de eficiencia 0,5 aporta la mitad. Una unidad con exceso: si faltan 0,02 h y el paso aporta 0,406 h, la unidad se completa y los 0,386 h pasan a la siguiente unidad del mismo tramo. Con k, una unidad de 1 h dura 9,9 min de mundo (unos 10 pasos): cabe. Un k no entero no discretiza el avance: es un real.

### F3. Fracción de material llegado

`fracción_llegada = min_r ( llegado_r / pedido_r )`, sobre los recursos `r` de la unidad que consume material; 1 si no consume ninguno.

| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|---|---|---|---|---|---|
| `pedido_r` | real | > 0 | unidad del recurso (por ejemplo m³) | reserva del dueño | Lo reservado para el tramo |
| `llegado_r` | real | 0 – `pedido_r` | ídem | transporte | Lo que ya está en la obra |

**Rango de salida:** de 0 a 1. **Ejemplo:** un relleno de 20 h con 10 m³ pedidos y 4 m³ llegados: `fracción_llegada` = 0,4 y la unidad no pasa de 8 h hasta que llegue más. Un muro de madera de 8 m² y 16 h con 0,8 m³ pedidos y 0,8 llegados avanza sin tope. La suma de tipos distintos de tierra (con y sin suelo) cuenta por separado cuando el dueño los pide por separado.

## Casos límite

1. **Ningún colono disponible, o ninguna zona de construcción con aforo ni campamento con aforo:** nada avanza; no es un error. La ficha dice que no hay colonos asignados y la marca «sin colonos» del encargo se ve mientras la obra existe. Los colonos sueltos son de trabajo.
2. **Más plazas que colonos:** se llenan por el orden de la regla 2; los tramos siguientes quedan Pendientes sin colonos y **sin marca**, porque el encargo ya tiene colonos en algún tramo ejecutable; la ficha dice cuáles esperan turno.
3. **De noche y fuera del horario de trabajo:** los colonos no están en el sitio (el horario es de `colonos/necesidades` y `colonos/trabajo`; las franjas de `partida/tiempo`, regla 6, no las lee la simulación), así que no suman horas. El tramo sigue En ejecución o vuelve a Pendiente, según el cuadro de estados, sin perder avance, y no se avisa de nada.
4. **Un colono enferma, muere o es reasignado a mitad de un tramo:** sale del tramo; su avance se conserva y el tramo sigue con los demás.
5. **Un tramo queda Bajo agua con colonos dentro:** se liberan al paso siguiente, el avance se conserva y el tramo vuelve a Pendiente cuando el agua baja de `profundidad_visible_min_m` (regla 7). Si el agua vuelve a subir, vuelve a esperar. Con la histéresis no parpadea.
6. **Material llegado parcialmente y el tramo pasa a Bloqueado o se cancela:** lo llegado se conserva (Bloqueado) o va donde fija el dueño (cancelado: `mundo/terraformacion`, regla 12, acopio más cercano al punto donde esté).
7. **Material llega a un sitio que está Bajo agua:** se queda en la obra; un relleno o un muro se puede hacer bajo agua (terraformación, regla 14). Si el tramo es un corte, no necesita material.
8. **Un tramo termina y su efecto ya no es válido** (otro encargo, aplicado antes en el mismo paso, cambió las celdas; `partida/tiempo`, regla 10): el dueño rechaza el comando sin cambiar el estado. El tramo queda completo sin aplicar y su dueño decide: lo revalida, pasa a Bloqueado o lo cancela. Obras no reintenta (decisión del usuario, 2026-11-27): el rechazo hace que el dueño vuelva a validar el encargo, que pasa a Bloqueado si ya no es construible (`mundo/terraformacion`, estados).
9. **Dos tramos de encargos distintos comparten celdas de trabajo** (grupos de caminos y nodos: `logistica/caminos`, regla 6): un colono cuenta para el tramo al que está asignado, sea cual sea la celda en que esté.
10. **Cancelar con colonos en camino:** no han trabajado ni hay efecto; se liberan. Cuenta como «sin empezar» si no había ningún efecto irreversible (regla 8).
11. **Un encargo solo tiene tramos de transporte** (un vaciado de acopio, por ejemplo): obras no necesita colonos ni plazas; termina cuando transporte informa. Si no hay transporte, el tramo queda Pendiente.
12. **Un tramo no tiene fin porque su dependencia nunca termina** (un corte Bajo agua indefinidamente, un tramo sin material): el tramo espera, con su marca y el aviso de su dueño (terraformación, regla 15). Obras no cancela por esperar.
13. **Un tramo de desmantelamiento con la pasarela cortada por el agua:** se sigue trabajando si sus extremos no están Bajo agua; la pasarela se corta y se reabre con el agua mientras tanto (caminos, regla 11).
14. **Encargo de un mod con un ciclo de dependencias o sin horas válidas:** se rechaza entero y queda como error del emisor (`partida/tiempo`, regla 10; no hay aviso al jugador).
15. **Se guarda y se carga con obras a medias:** avance, unidades completadas, material llegado, prioridades y orden de confirmación se restauran; los colonos y sus asignaciones los restaura trabajo y obras vuelve a publicar los puestos en el primer paso.
16. **Partida sin colonos** (extinción): las obras se quedan paradas, con sus marcas, sin avisar ni cancelar.
17. **Pausa del juego y velocidad:** no cambian el resultado (`partida/tiempo`, regla 10). El avance depende solo de los pasos.
18. **Un tramo de obra con área de trabajo 0** (un encargo nulo): `plazas` = 1 por F1, pero no pide colonos si tiene 0 horas (regla 1).
19. **Eficiencia 0:** el colono ocupa una plaza pero no aporta avance; es cosa de trabajo no asignarle esa plaza.
20. **Se cambia la prioridad en mitad de una obra:** actúa en el paso siguiente; los colonos asignados se reasignan según las plazas publicadas (regla 9).

## Dependencias

| Sistema | Fuerza | Qué se recibe / qué se da | Estado | ¿Contrato en su especificación? |
|---|---|---|---|---|
| mundo/terraformacion | Fuerte | Tramos con horas, material, celdas de trabajo y orden mínimo; obras da «Empezado», el estado de cada tramo y la espera bajo el agua | Aprobada | Sí: reglas 2, 3, 12, 14 y 15, y Estados; dice que obras decide «quién y cuándo» |
| logistica/caminos | Fuerte | Encargos de camino, pasarela y desmantelamiento; obras da el avance y la espera bajo el agua | Aprobada | Sí: reglas 6, 9 y 11, F5 y Estados |
| logistica/almacenamiento | Fuerte (preparación y vaciados) | Obra de preparación por m² sin material; tramos de vaciado | Aprobada | Sí: reglas 8, 11 (preparación con agua), 12 y 14; enlaza esta especificación |
| produccion/recursos-y-materiales | Fuerte | Reservas, consumo, recuperado | Aprobada | Sí: reglas 6, 8 y 9 |
| colonos/trabajo | Fuerte | Puestos de obra; colonos, horas en sitio y eficiencia | **Sin especificación: contrato provisional** (regla 4) | No |
| logistica/transporte | Fuerte para el material y los traslados | Pedidos de entrega, llegada y fin de traslado | **Aprobada (2026-11-30): contrato confirmado** (regla 5) | No |
| colonos/atributos-y-habilidades | Débil | Categoría y atributos por hora trabajada (vía trabajo) | Aprobada | Sí: regla 8 y la interfaz con trabajo |
| agua/hidrologia | Débil | Lámina por celda y parámetros de visibilidad | Aprobada | Sí: regla 6 |
| partida/tiempo | Débil | Fases del paso y orden de comandos | Aprobada | Sí: reglas 4, 10 y 12 |
| mundo/generacion-del-mapa | Débil | Terreno | Aprobada | Sí |
| interfaz/herramientas-de-trazado | Débil | Confirmar, cancelar, ficha | Aprobada | Sí: reglas 4 y 6 («lo decide construccion/obras») |
| produccion/zonas | Débil | Obras de preparación de subzonas; celdas de obras en curso | Borrador | Sí: Interacción, Dependencias y Referencias cruzadas |
| interfaz/avisos, interfaz/ciclo-de-luz | Débil | Marcas de obra: ver Requisitos visuales | Aprobadas | Avisos: regla 6, «Emisores sin aviso propio» (obras no emite avisos en el MVP); ciclo de luz: reglas 9 y 10 |
| construccion/edificios, agua/obras-hidraulicas | Dependen de obras | Tramos de edificio, canal, pozo o dique | Sin especificación | No: el mapa los lista |

**Dependen de obras:** `construccion/edificios`, `agua/obras-hidraulicas`, `agua/riego` (a través de las anteriores), `ecologia/reforestacion` (obras de plantar, si las hay), `produccion/zonas`. Hay que avisarles al especificarse.

## Parámetros (van a data/)

Casi todo el balance de una obra es de su dueño (horas y material de terraformación, caminos y almacenamiento). Obras solo pone los suyos. Valores propuestos; se revisan con `colonos/trabajo` y con el soak.

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `m2_por_colono_en_obra` | 4 | 1–25 | Muy pocas plazas: los tramos grandes avanzan con uno o dos colonos y no se nota la colonia | Demasiadas plazas: todos los colonos caben en una celda, la obra va a golpe de enjambre | F1, regla 3 |
| `niveles_de_prioridad_obra` | 3 (baja, normal, alta) | 2–5 | Microgestión (muchos niveles) | Sin utilidad | Regla 9 |
| `modo_de_obra` (`colonos` / `validacion`) | `colonos` | los dos | — | — | Regla 14 |

**Tabla de tipos de tramo** (`tipos_de_tramo`, data/; ID estable de texto; valores iniciales decididos por el usuario, 2026-11-27). No son valores de balance sino de contenido: cada tipo declara si espera bajo el agua (lo decide el dueño en su regla), si usa material y quién trabaja.

| Tipo | Categoría | Atributo principal | Atributo secundario | Material |
|---|---|---|---|---|
| `retirar_planta` | Madera | Cuerpo | Manos | no |
| `corte_tierra`, `relleno`, `elevar` | Construcción | Cuerpo | — | relleno y elevar: tierra |
| `corte_roca` | Piedra | Cuerpo | — | no |
| `muro_madera`, `muro_piedra` | Construcción | Manos | Cuerpo | sí |
| `superficie_camino` | Construcción | Cuerpo | — | no |
| `pasarela` | Construcción | Manos | Cuerpo | madera |
| `demolicion` (muro, pasarela) | Construcción | Cuerpo | Manos | no |
| `preparar_almacenamiento`, `preparar_acopio` | Construcción | Cuerpo | — | no |
| `cimientos_edificio` | Construcción | Cuerpo | — | sí |
| `muros_edificio`, `tejado_edificio` | Construcción | Manos | Cuerpo | sí |
| `demolicion_edificio` | Construcción | Cuerpo | Manos | no |
| `traslado`, `vaciado` | — (transporte) | — | — | los pide transporte |

**Cambio admin 2026-12-17** (aprobado por el usuario):
- Atributos de la tabla pasados a Cuerpo, Manos y Cabeza (`colonos/atributos-y-habilidades`, regla 1).
- **Técnicas.** Un tipo de tramo puede declarar una técnica requerida (atributos, regla 15). Un encargo que la requiere no se puede confirmar mientras esté dormida, y lo dice con la causa. Si la técnica se duerme con la obra empezada, sus tramos dejan de ser ejecutables y la obra queda en pausa con lo hecho intacto, hasta que vuelva a ser ejercible. `[PREGUNTA: aplicada la recomendada]`
- **Quién construye.** Los puestos de obra los cubre la cuadrilla de obras (`colonos/trabajo`, regla 40). Sin porteadores, el constructor va a por su material (`logistica/transporte`, regla 2b).

Parámetros que obras **lee** y no define: `tamano_tramo_m`, `horas_*`, `profundidad_visible_min_m`, `histeresis_bajo_agua_m` y `dias_atasco_aviso` (terraformación e hidrología), `horas_preparar_almacenamiento_por_m2` (almacenamiento) y `fraccion_trabajo_desmantelar_pasarela` (caminos).

## Requisitos visuales y sonoros

- **Marcas de obra, no del mundo** (criterio del usuario, 2026-11-25; principio transversal): las marcas de trabajo solo se ven mientras la obra existe sin terminar (confirmada sin empezar, empezada, en pausa por Bloqueado o cerrando) o mientras hay una herramienta de trazado abierta. Terminada o cancelada la obra, no queda ninguna: solo el terreno, el camino o el almacenamiento tal como los dejó el trabajo. No hay marca persistente de «aquí se excavó».
- **Marcas que dibuja obras** (de estado, no críticas; (P) para el art-director):
  - **Sin colonos:** **por encargo** (decisión del usuario, 2026-11-27), solo cuando ningún tramo ejecutable del encargo tiene una plaza ocupada; se pone sobre el encargo, no sobre cada tramo, y los tramos que esperan turno no llevan marca (el detalle por tramo está en la ficha);
  - **En ejecución:** un tramo con colonos, con su avance como fracción, mostrado sobre la forma que dibujó el jugador y no sobre casillas ni cuadros de tramo (decisión D37 del usuario, 2026-12-13; la rejilla y los tramos se quedan por debajo; se comprueba con capturas), no como tiempo restante: no hay ninguna estimación de cuándo terminará (principio transversal: se avisa del estado, no de la predicción).
  Las marcas de esperando tierra o material, Bajo agua, Cerrando y Bloqueado son de terraformación y caminos (`mundo/terraformacion`, regla 15; `logistica/caminos`, regla 6).
- **Aspecto de las marcas** (`interfaz/ciclo-de-luz`, reglas 9 y 10; decisión del usuario, 2026-11-26): sin sombreado, de modo que la luz, el tono, la niebla ni la hora cambian su aspecto; se ven de noche; **el agua, la lluvia y las nubes de clima no las tapan nunca**; el terreno, la vegetación y los edificios sí pueden taparlas, porque no son críticas. Obras no tiene ningún estado crítico en el MVP.
- **En el mundo:** los colonos trabajan en el sitio (palas en tierra, picos en roca, martillos y sierras en madera). El **material llegado** se ve como un montón de obra en el sitio, que crece al llegar y desaparece al terminar o al cancelarse (decisión del usuario, 2026-11-27). Es un objeto del mundo, no una marca, y no cuenta en las existencias ni corta el paso.
- **Una obra terminada se ve de una vez**: el terreno cambia, la pasarela aparece entera, la que se demuele desaparece entera. La vista puede suavizar el cambio con una transición corta (render: spike R-06).
- **Lo que necesita la vista:** por tramo, su estado, su avance (fracción), cuántos colonos hay y cuántas plazas, el material llegado frente al pedido y el motivo de espera; por encargo, su estado y el progreso de sus tramos.
- **Sonido:** trabajo en el sitio por tipo (tierra, roca, madera, piedra), posicional, sin exigir atención (`interfaz/avisos` no pausa). Lo especifica el sound-designer.

## Requisitos de interfaz

- **Ficha de un encargo, lote o camino en obra** (se abre sin herramienta, con Ctrl+clic con la herramienta de terreno o en Editar; `interfaz/herramientas-de-trazado`, reglas 6 y 26): estado; progreso por tramos; colonos y plazas; material llegado y pedido; el motivo de espera (bajo agua, sin tierra, sin material, sin colonos, bloqueado, en pausa) como estado, sin estimaciones de tiempo; prioridad (regla 9); y el botón de cancelar con el diálogo de terraformación o caminos, que dice qué cierre se encargará. Si está en Cerrando, el botón se ve desactivado con el motivo.
- **Lista de obras en curso** (decisión del usuario, 2026-11-27): una consulta de los encargos activos con su estado, sin ser el lugar donde se juega (principio transversal); desde ella se lleva la vista a cada obra. Lo especifica el ux-designer.
- **No hay** asignación de colonos a una obra, ni elegir quién trabaja, ni acelerar a mano: el jugador crea condiciones (prioridad, colonos, material).
- **Avisos.** Obras no emite ninguno en el MVP (decisión del usuario, 2026-11-27). El estado de sus tramos alimenta los avisos de terraformación (obra parada, escalón abierto, encargo bloqueado) y de caminos.

## Referencias cruzadas

- `mundo/terraformacion` (aprobada): reglas 2, 3 (orden mínimo), 4 y 5 (reservas y acopios), 12 (cancelación), 13 (plantas y montones), 14 (agua sobre un tramo) y 15 (estados críticos); estados y cadencias.
- `logistica/caminos` (aprobada): reglas 6 (construcción, agua donde hay que trabajar), 9 (pasarela, sin vados), 11 (desmantelar), 12; F5.
- `logistica/almacenamiento` (aprobada): reglas 8 (preparación), 13 y 14 (obras que pisan un almacenamiento, vaciado).
- `produccion/recursos-y-materiales` (aprobada): reglas 6 (entradas y salidas, recuperado), 7 a 9 (existencias, reservas y montones).
- `colonos/atributos-y-habilidades` (aprobada): categorías, atributos principal y secundario por puesto; horas por día.
- `interfaz/herramientas-de-trazado` (aprobada): reglas 4, 6 y 8 (confirmar, cancelar, cola y modo de validación).
- `interfaz/avisos` (aprobada): regla 6, «Emisores sin aviso propio». `interfaz/ciclo-de-luz` (aprobada): reglas 9 y 10, marcas de obra y contrato de noche.
- `logistica/almacenamiento` (aprobada) y `produccion/zonas` (borrador): obras de preparación de subzonas (almacenamiento, reglas 8, 11, 12 y 14; zonas, la obra de preparación que declara cada tipo de subzona).
- `partida/tiempo` (aprobada): reglas 4, 10 y 12.
- `docs/10-sistemas/mapa-de-sistemas.md`, fila 13.

## Pendiente de arquitectura (→ ADR)

- Representación de las unidades de trabajo y del avance sin error acumulado (enteros en milésimas de hora o de segundo), con el mismo criterio que las unidades de volumen de terraformación.
- Cómo se publican y se asignan los puestos de obra a trabajo a escala: solo las plazas de los primeros tramos ejecutables, hasta cubrir los colonos asignables, para no recorrer todos los tramos en cada paso.
- Interfaz del emisor de tramos (`TheGrass.ModApi`): comandos de encargo, cancelación y prioridad; eventos de tramo terminado. Un mod no modifica el estado directamente.
- Registro de dueños de cada efecto y de cada entrada o salida de recursos que obras entrega (`produccion/recursos-y-materiales`, regla 6, → ADR).
- Orden total de procesos de obras en la fase 2 (después del agua y «Bajo agua», antes del rescate de caminos).
- Guardado del estado de obras junto con los mods activos y sus versiones.

## Preguntas abiertas

Todas resueltas por el usuario el 2026-11-27 (la recomendación).

1. **Resuelta (usuario, 2026-11-27): contrato con `colonos/trabajo`** (regla 4). Obras publica puestos (plazas, categoría, atributos, sitio, orden); trabajo asigna y devuelve colono, horas en sitio y eficiencia y decide el reparto entre obras y puestos de zonas; trabajo lo confirma o ajusta al especificarse, sin que obras elija colonos.
2. **Resuelta (usuario, 2026-11-27): categoría y atributos por tipo de tramo** (regla 6). La tabla de Parámetros tal cual (retirar plantas como Madera, roca como Piedra, el resto Construcción).
3. **Resuelta (usuario, 2026-11-27): prioridad entre encargos** (reglas 2 y 9). Opción (b): orden de confirmación más prioridad de tres niveles por encargo, normal por defecto.
4. **Resuelta (usuario, 2026-11-27): material en la obra y transporte** (regla 5). El avance de una unidad con material no pasa de lo llegado; traslados y vaciados son trabajo de transporte; se confirma al especificar transporte.
5. **Resuelta (usuario, 2026-11-27): avisos de obras.** Sin avisos propios en el MVP; «sin colonos» es estado y marca; se revisa si el playtest muestra obras olvidadas.
6. **Resuelta (usuario, 2026-11-27): cancelar un desmantelamiento de pasarela y sus celdas de trabajo** (regla 7; la deja abierta `logistica/caminos`, regla 11). Se puede cancelar (la pasarela sigue como construida o cortada según el agua y el trabajo hecho se pierde) y las celdas de trabajo son sus dos extremos. Aplicado en `logistica/caminos`, regla 11.
7. **Resuelta (usuario, 2026-11-27): plazas por área física** (regla 3), `m2_por_colono_en_obra` = 4.
8. **Resuelta (usuario, 2026-11-27): modo de validación tras existir obras** (regla 14). Se conserva como modo técnico para pruebas y SimCli, no jugable.
9. **Resuelta (usuario, 2026-11-27): lista de obras en curso** (interfaz). Una consulta simple de los encargos activos con su estado; la define el ux-designer.
10. **Resuelta (usuario, 2026-11-27): material llegado visible como montón de obra en el sitio** (requisitos visuales). Sí; lo concreta el art-director.
11. **Resuelta (usuario, 2026-11-27): tramo terminado cuyo efecto se rechaza** (caso límite 8). El dueño decide; obras no reintenta; el rechazo vuelve a validar el encargo, que pasa a Bloqueado si ya no es construible.
12. **Resuelta (usuario, 2026-11-27): marca «sin colonos»** (revisiones, OB1). Por encargo, solo cuando ningún tramo ejecutable tiene colonos; la ficha da el detalle.
13. **Resuelta (usuario, 2026-11-27): cuándo un tramo pasa a En ejecución** (revisiones, OB2). Al llegar el primer colono al sitio; terraformación lo ajustará (propuesta abajo).

**Propuestas para otros documentos** (las aplica la sesión principal; en los aprobados, en modo admin; no cambian su sentido). Ya aplicadas en `main`: la regla 11 de `logistica/caminos` (respuesta 6), los enlaces de terraformación, caminos y almacenamiento a esta especificación y la fila 13 del mapa. Quedan:
- `produccion/recursos-y-materiales` (aprobada), Dependencias: `construccion/obras` dice «Sin especificación»; pasa a su enlace (borrador).
- `interfaz/herramientas-de-trazado` (aprobada), Referencias cruzadas: «construccion/obras (sin especificación)» pasa a su enlace (borrador).
- `mundo/terraformacion` (aprobada), Estados, fila Pendiente → En ejecución: dice «obras le asigna colonos»; pasa a «llega el primer colono al sitio» (decisión OB2, 2026-11-27).
- `produccion/zonas`: ya aplicada en la pasada de 2026-11-27.
