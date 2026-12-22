---
titulo: Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: aprobado
fecha: 2026-11-26
relacionados:
  - docs/00-vision/descripcion-del-juego.md
  - docs/00-vision/pilares.md
  - docs/10-sistemas/mapa-de-sistemas.md
  - docs/10-sistemas/logistica/caminos/especificacion.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/revisiones.md
  - docs/10-sistemas/partida/tiempo/especificacion.md
  - docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md
  - docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md
  - docs/10-sistemas/mundo/clima/especificacion.md
---

# Herramientas de trazado

Esta especificación tiene dos partes (mapa de sistemas): la **base** (orden 5: caminos y terreno), que es la que se diseña ahora, y la **extensión** (orden 25: canales, zonas y edificios), que queda `[Por diseñar]` hasta que existan sus especificaciones.

## Resumen

Las dos herramientas de la base con las que el jugador dibuja caminos y cambios de terreno. Se dibuja un plano sobre el valle, con vista previa en vivo de pendientes, ajustes, cortes y rellenos, pasarelas, uniones, coste y problemas, y solo pasa a obra al confirmarlo. Es fluida por defecto y precisa cuando se pide. Esta especificación define la interacción y la respuesta al jugador; las reglas de construcción son de caminos y terraformación.

> **Referencia rápida** — Capa: `Presentación` · Prioridad: `MVP (base; extensión en el orden 25)` · Depende de: `logistica/caminos, mundo/terraformacion, interfaz/camara-y-controles, agua/hidrologia, produccion/recursos-y-materiales (débil), interfaz/ciclo-de-luz (débil), construccion/obras (modo de validación)` · Pilares: `Pilar 2. Condiciones, no órdenes; Pilar 3. Nada desaparece; Principio transversal. El estado del mundo se ve en el mundo`

## Origen en la descripción

- §4 Terraformación: "Las herramientas de trazado de caminos, canales y terreno son una parte fundamental del juego".
- §3 Día a día: el jugador traza caminos.
- B: logistics, "Construcción de caminos" ("MUY IMPORTANTE"): dibujo por puntos de control, modos alternables, geometría inteligente, intersecciones automáticas y edición posterior.
- B: world-generation, "Terraformación": herramientas seleccionables para allanar, excavar y subir terreno.
- Mapa de sistemas: base en el orden 5 y extensión en el orden 25.

## Visión general

Las herramientas de trazado son la forma en que el jugador dibuja sobre el valle lo que quiere que los colonos construyan. La base tiene dos herramientas separadas (elección del usuario, 2026-11-22):
- **Herramienta de caminos:** traza, convierte y edita caminos de tierra.
- **Herramienta de terreno:** nivelar, excavar, rellenar, plano inclinado, terraza y muro.

Cada una tiene sus propios controles, su propio plano y su propia confirmación. El jugador no mueve tierra ni coloca caminos: dibuja un **plano**, una propuesta que se ve sobre el terreno sin cambiar nada. La herramienta le muestra mientras dibuja lo que costará y lo que no se puede hacer, y el plano solo pasa a obra cuando lo confirma (pilar 2: el jugador fija condiciones y los colonos ejecutan).

**Fantasía (D-A9, revisión cruzada 2026-11-30; recomendada del informe).** Estas herramientas dan precisión de ingeniero (cifras escritas, rasante fija, ajustes numéricos) a quien la pide, pero el jugador es ante todo un planificador que observa: **trazar sin cifras es el camino por defecto**. Dibujar a mano con el imán y la vista previa basta para todo; las cifras son opcionales y nunca una obligación para construir.

Esta especificación define solo la interacción, la vista previa y la respuesta al jugador. Las reglas de lo que se construye (pendientes, radios, cortes, balance de tierra, pasarelas) son de `logistica/caminos` y `mundo/terraformacion`: aquí se citan y no se repiten. Cuando un camino de rasante fija necesita terraformación, la herramienta de caminos la muestra en su propio plano (cortes, rellenos, taludes y muros), sin pasar por la herramienta de terreno.

Plano inclinado, terraza y muro suelto son atajos: crean encargos normales de terraformación con la altura objetivo de cada punto ya calculada (`mundo/terraformacion`, reglas 1, 2 y 10).

Sin estas herramientas, el bloque fundacional no se puede jugar. Son la parte del juego que el usuario marca como "MUY IMPORTANTE" (B: logistics, "Construcción de caminos"; descripción §4).

## Fantasía del jugador

Por defecto, trazar es fluido, como esbozar: un gesto a mano alzada se convierte en un camino que abraza la ladera, las curvas se suavizan y los cruces se resuelven solos (B: logistics, características 1, 2 y 5). Cuando el jugador quiere precisión, la tiene en la misma herramienta: escribe alturas, fija un límite de pendiente o toma la cota de un punto con el cuentagotas (elección del usuario, 2026-11-22). En las dos capas la herramienta enseña siempre el coste y los límites antes de comprometer un solo día de trabajo. Lo que se confirma es lo que se construye (principio transversal). La herramienta enseña el estado del mundo de hoy, no lo que podría hacer después: si el agua sube y corta un paso, el jugador lo ve en el mundo (criterio del usuario, 2026-11-25). El jugador decide las condiciones y los colonos hacen el trabajo (pilar 2).

Momento de referencia: el jugador dibuja de un gesto un camino desde el campamento hasta la primera terraza. Selecciona el último nodo, escribe la cota exacta del rellano y ve cómo la rampa se ajusta y el plano pasa de "muro de 2 m" a "sin muro" al bajarla medio metro. Confirma sabiendo lo que ha elegido.

## Diseño detallado
### Reglas

Las teclas, los contextos, los niveles, los perfiles y la asignación por defecto son de `interfaz/camara-y-controles` (reglas 15–19). Aquí se declaran las acciones, su contexto y su condición.

**A. Comunes a las herramientas de trazado** (las dos de la base, caminos y terreno, y las de la extensión: acequias, zonas y edificios, `extension.md`; cambio admin 2026-11-30)

1. **Plano.**
   - Lo que se dibuja es un plano: se ve sobre el terreno y no cambia nada.
   - Hay un solo plano activo por herramienta (elección del usuario, 2026-11-22), y puede tener varios trazos. En la herramienta de caminos, Trazar, Editar y Sendero comparten ese plano (regla 10).
   - La vista previa se recalcula cuando cambia el punto resuelto bajo el cursor (regla 11), una opción o el estado del mundo. El punto resuelto también cambia si la cámara se mueve con el cursor quieto.
2. **Acciones con nombre.** Cada acción pertenece a un contexto de `interfaz/camara-y-controles` (regla 15) y puede tener una condición. Si la condición no se cumple, la acción no actúa y la entrada pasa al nivel inferior. Un control en pantalla con la condición sin cumplir se ve desactivado y dice por qué. Las acciones que se hacen manteniendo pulsado o arrastrando tienen la alternativa de `interfaz/camara-y-controles`, regla 18 (accesibilidad).

   | Acción | Contexto (nivel) | Condición |
   |---|---|---|
   | Elegir herramienta (caminos, terreno) | Global (1) | — |
   | Elegir subherramienta n (Trazar, Editar, Sendero, Pasarela; nivelar, excavar, rellenar, plano inclinado, terraza, muro) | Herramientas (3) | Existe la subherramienta n en la herramienta activa |
   | Colocar punto | Herramientas (3) | Subherramienta de dibujo (Trazar, Pasarela o cualquiera de terreno) |
   | Armar trazo libre · Armar rectángulo (clic) | Trazar (4) · Subherramientas de terreno (4) | Modo libre · forma rectángulo (regla 2c) |
   | Terminar trazo | Herramientas (3) | Trazo con puntos |
   | Confirmar · Descartar | Herramientas (3) | Plano con contenido |
   | Deshacer paso · Rehacer paso | Herramientas (3) | Hay algo que deshacer · que rehacer |
   | Cancelar o retirar el último plano confirmado | Herramientas (3) | El último plano confirmado con esta herramienta está en cola (lo retira sin diálogo, regla 8) o aplicado sin empezar (abre el diálogo de cancelar, regla 6). Si ya ha empezado, o ya está aplicado en el modo de validación, se ve desactivado con su motivo |
   | Retirar orden en cola | Selección (3), solo sin herramienta · Editar (4), con Supr · contador de órdenes en cola · ficha del plano | Lo seleccionado es un plano en cola · en Editar, el nodo seleccionado es de un plano en cola: retira el plano entero (regla 8) |
   | Siguiente problema | Herramientas (3) | El plano tiene algún problema o algún aviso (regla 4) |
   | Alternar imán · Suspender imán (mantener) | Trazar (4) · Pasarela (4) | — |
   | Cuentagotas (lecho o superficie del agua) · Escribir altura · Subir y bajar un paso | Herramientas (3) | Nodo, pasarela, borde u objetivo seleccionado o en entrada (reglas 12, 13, 19, 20, 23) |
   | Ancho | Herramientas (3) | Trazar, Editar con algo seleccionado o forma lineal de terreno |
   | Cambiar forma (polígono, rectángulo, lineal) · Borde (talud o muro) | Terreno (3) | La subherramienta admite más de una forma, sin trazo en curso · modo área, sin trazo en curso |
   | Volver (Esc) | Subherramienta (4): pasos 1 y 2; Herramientas (3): pasos 1 a 4 | La cadena de la regla 2b |
   | Volver corto (clic derecho) | Subherramienta (4) y Herramientas (3): pasos 1 y 2 | La cadena de la regla 2b, sin deshacer puntos ni salir |
   | Completar el gesto armado (clic) | Subherramienta activa (4) | Hay un gesto armado (regla 2c) |
   | Alternar "respetar caminos" · Colocar acopio · Seleccionar encargo o muro (Ctrl+clic) | Terreno (3) | — · — · Hay un encargo o un muro terminado bajo el cursor |
   | Demoler muro · Subir · Bajar · Recortar · Ampliar · Apilar encima | Ficha del muro (sin herramienta, o con la de terreno tras Ctrl+clic) | El muro está terminado, su encargo no está sin terminar y, salvo ampliar, los segmentos elegidos no sostienen otro muro; si no, se ve desactivado con su motivo. Para apilar sobre segmentos que ya tienen otro encima se usa la ficha del de arriba |
   | Tipo de muro (con desnivel o libre) · Coronación (sigue el terreno o plana) · Pipeta de cota (P o Mayús+P, el cuentagotas) | Terreno (3) | Subherramienta muro, sin trazo en curso · tipo libre · tipo libre (pasa la coronación a plana) |
   | Modo en planta · Curva de tres puntos · Modo en alzado · Límite de pendiente · Material de los muros | Trazar (4) | — |
   | Trazo libre (arrastre izquierdo) | Trazar (4) | Modo libre |
   | Seleccionar nodo (Ctrl+clic) | Trazar (4) | Hay un nodo del plano o de lo construido bajo el cursor |
   | Cambiar tipo de tramo (camino o pasarela) | Editar (4) | Hay un tramo seleccionado (regla 15) |
   | Reunir con… | Editar (4) | Hay un nodo suelto seleccionado (regla 15) |
   | Consultar un sitio | Selección (3), solo sin herramienta | Hay un punto del suelo bajo el cursor (regla 16) |
   | Clic en Editar (regla 15: selecciona según lo que hay bajo el cursor) · Añadir nodo (Ctrl+clic) · Mover nodo (arrastre o M) · Borrar nodo · Borrar curva o recto · Dividir | Editar (4) | — · hay un tramo del camino seleccionado bajo el cursor · hay un nodo bajo el cursor al pulsar (arrastre) o un nodo seleccionado (M) · nodo seleccionado que no es de un plano en cola (si lo es, Supr retira el plano: regla 8) · curva o recto seleccionado (regla 15) · nodo seleccionado |
   | Rectángulo (arrastre izquierdo) | Subherramientas de terreno (4) | Forma rectángulo |
   | Marcar punto de sendero | Sendero (4) | — |
   | Cancelar encargo o camino seleccionado | Selección (3), solo sin herramienta | Lo seleccionado es un encargo o un camino sin terminar |

   Un Ctrl+clic sin objetivo no cae al clic, porque Ctrl+clic es otra asignación (`interfaz/camara-y-controles`, regla 15): no hace nada y un mensaje breve dice por qué ("no hay ningún nodo aquí"). En Sendero no hay Ctrl+clic.

   **2b. Volver** (Esc o clic derecho; elección del usuario, 2026-11-22; orden y alcance del clic derecho: revisión del 2026-11-22, tercera). Se resuelve del nivel más específico al más general (`interfaz/camara-y-controles`, regla 15). La primera condición que se cumple actúa:
   1. Hay un gesto en curso o armado (regla 2c): lo cancela, y lo seleccionado sigue seleccionado. Un nodo que se estaba moviendo vuelve a su sitio. Durante un arrastre solo lo cancela Esc; el clic derecho no hace nada (`interfaz/camara-y-controles`, regla 15).
   2. Hay un nodo, segmento, borde, objetivo o algo seleccionado: lo suelta.
   3. Solo Esc: el trazo en curso tiene puntos: deshace su último punto. Se repite con cada pulsación hasta vaciar el trazo. Es un paso de deshacer, así que se puede rehacer.
   4. Solo Esc: si no, sale de la herramienta. El plano se conserva (regla 7). Descartar es siempre una acción aparte.

   El clic derecho llega solo a los pasos 1 y 2, para que un clic derecho tembloroso no borre puntos ni saque de la herramienta (elección del usuario, 2026-11-22, tercera revisión). Sin herramienta activa, "volver" es el de Global (soltar la selección y cerrar la ficha).

   **2c. Gestos armados** (revisión del 2026-11-22, tercera). Un gesto armado espera un clic que lo complete; mientras tanto el cursor lo indica con forma y texto, y el clic lo usa la acción "completar el gesto armado", que tapa a colocar punto y al clic en Editar:
   - el cuentagotas (P o Mayús+P): el clic toma la altura (regla 12);
   - mover con M: el nodo sigue al cursor y el clic lo deja (regla 15);
   - la alternativa a mantener o arrastrar (`interfaz/camara-y-controles`, regla 18): en modo libre, el primer clic arma el trazo libre y el segundo lo termina; en forma rectángulo, el primer clic arma la esquina y el segundo cierra el rectángulo;
   - el segundo punto de una curva de tres puntos;
   - los pasos del plano inclinado (borde inicial, borde final) y del muro suelto (regla 20 y 23): cada paso arma el siguiente;
   - el segundo extremo de una pasarela (regla 10);
   - "Reunir con…": el clic sobre otro nodo suelto lo elige como destino (regla 15).

   Un clic sin punto bajo el cursor no completa el gesto: sigue armado y un mensaje lo dice. Cambiar de subherramienta o de herramienta lo cancela.
3. **Validez a la vista.** Cada parte del plano (tramo, unión, pasarela o tramo de encargo) está en uno de cuatro estados:
   - **Construible.**
   - **Ajustada:** se dibuja sobre la forma original del jugador, que queda como silueta discontinua, con una etiqueta que dice qué se ha ajustado y por qué.
   - **Construible con aviso:** se puede confirmar, pero hay algo que el jugador debe saber. Se ve con un triángulo y el motivo en texto. Un aviso dice lo que ya pasa (el agua que hay hoy, lo que hay en la colonia, lo que la obra destruye o cambia por sí misma), nunca lo que podría pasar: no hay avisos de crecidas, estaciones, diques ni de cómo quedará un paso con el agua de otro día (criterio del usuario, 2026-11-25).
   - **No construible:** se ve con rayado, un icono de prohibido y su motivo en texto. Nunca depende solo del color.

   Si una parte tiene varias causas, su estado es el más grave (no construible > con aviso > ajustada > construible) y muestra todos los motivos. La clase de cada causa la fija la especificación dueña; la herramienta la muestra:

   | Causa | Clase | Fuente |
   |---|---|---|
   | Curva más cerrada que el radio mínimo; altura de unión; desvío hasta un nodo cercano | Ajustada | Caminos, reglas 1, 2 y 4 |
   | Muro añadido a un camino donde el talud no aterriza, con su material | Ajustada | Caminos, regla 4 (muros automáticos) |
   | Rampa de rasante fija sobre el límite del jugador, con el segundo nodo libre | Ajustada | Caminos, regla 4 y F3 |
   | Pendiente sobre el límite del jugador en "seguir el terreno", o en rasante fija con el segundo nodo de unión o con altura escrita | No construible | Caminos, regla 3 y F3 |
   | Tramo más empinado que el máximo de su tipo; solape de tramos sin nodo; unión imposible; pasarela con algún pilar más alto que `altura_pilar_max_m` (`altura_pilar`) o con el tablero más inclinado que `pendiente_max_grados` de su tipo de camino (`pendiente_tablero`) | No construible | Caminos, reglas 3–5 y 9, casos límite (sin largo máximo de pasarela: decisión del usuario, 2026-11-25; sin vados: decisión del usuario, 2026-11-26) |
   | Unión sobre el tablero de una pasarela | No construible | Caminos, regla 9 |
   | Camino que no es pasarela por agua que hoy es más profunda que `profundidad_vadeable_max_m` ("intransitable ahora") | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Caminos, regla 9 |
   | Pasarela que deja menos de `altura_libre_min_m` sobre un camino; pasarela sobre un edificio o un acopio, a cualquier altura (`pasarela_sobre_ocupado`; por ahora, decisión del usuario, 2026-11-25); camino nuevo bajo una pasarela al que el tablero deja menos de `altura_libre_min_m` o que cruza la celda de un pilar | No construible | Caminos, regla 9 |
   | Obra de terreno bajo una pasarela construida o en obra que deja el terreno por encima del tablero en algún punto o rebaja el terreno bajo alguno de sus pilares, también los de los extremos ("se perderá la pasarela"; su madera se recupera, entera, como montón suelto en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra: caminos, regla 12, decisión del usuario, 2026-11-26; la pasarela cae solo si el tablero corta el terreno o un pilar pierde su apoyo). Si la pasarela está confirmada sin empezar, no se pierde nada: pasa a Bloqueado al terminar la obra (tabla del plano confirmado) | Construible con aviso | Caminos, regla 9 ("Obras bajo el tablero") |
   | Pilares fijos a cada lado de la franja de cada camino que pasa bajo la pasarela, para que ninguno caiga sobre él; los contiguos pueden quedar más juntos que `separacion_pilares_m` (`pilares_recolocados`). Si el vano sobre ese camino pasa de `separacion_pilares_m`, no es construible | Ajustada | Caminos, regla 9 ("Posición de los pilares"; decisión del usuario, 2026-11-25) |
   | Talud que no aterriza (ladera tan empinada como el talud o más, o talud de más de `ancho_talud_max_m`), sin muro | No construible | Terraformación, regla 8 y F4 |
   | Huella de un encargo (regla 22b) bajo un edificio; encargo que le quita el apoyo a un muro terminado o a una pared de roca ajenos: excava bajo su base (`muro_sin_apoyo`; D94). Rellenar contra ellos no es causa. No cuentan los de su propio encargo, lote o camino, ni, dentro de un nodo, los de un camino que comparte ese nodo | No construible | Terraformación, reglas 8, 9 y 11 |
   | Colocar un acopio sobre un edificio, bajo el tablero de una pasarela o en la huella de un encargo sin terminar | Clic rechazado (no entra en el plano) | Terraformación, regla 5 (sin el agua del momento: principio del usuario, 2026-11-25) |
   | Acopio colocado sobre un camino: sus celdas no se pueden recorrer mientras guarde algo ("el acopio corta el camino", `acopio_corta_camino`) | Construible con aviso | Terraformación, regla 5; caminos, regla 8 (efecto seguro del plan, como la pasarela que se perderá) |
   | Nodos o uniones a menos de `separacion_nodos_min_m` sin enganche (`separacion_nodos`; la unión de extremos de la regla 11 cuenta como enganche); nodo generado de una curva a menos de `separacion_nodos_min_m` de un nodo ya construido que no es el suyo (`separacion_nodos`); anillo de menos de tres nodos (`anillo_minimo`); rama en "seguir el terreno" con la altura del nodo a más de `ajuste_terreno_max_m` del terreno (`ajuste_terreno`) | No construible | Esta especificación, regla 11; caminos, reglas 1 y 3 |
   | Bordes de un plano inclinado que se cortan o quedan demasiado cerca (`bordes_se_cortan`); plano inclinado o muro suelto sin terminar de definir | No construible | Esta especificación, reglas 20 y 23 |
   | Ctrl+clic sin objetivo, destino de reunir que no es suelto (`destino_no_suelto`), unión pedida desde demasiado lejos ("acércate para unir") | Clic rechazado (no entra en el plano) | Esta especificación, reglas 2, 11 y 15 |
   | Huella de un encargo de terreno que cambiaría la columna de una celda de una cara con acequia (`columna_bloqueada_acequia`): «bloqueada por una obra hidráulica; se demuele antes» (decisión del usuario, 2026-11-30: clase No construible, como la huella bajo un edificio; la herramienta de terreno lo dice al tocar la celda) | No construible | Obras hidráulicas, regla 3; extensión de trazado, regla 36 («Celdas ocupadas»); cambio admin 2026-11-30 |
   | Huella de un encargo que solapa otro encargo | No construible | Terraformación, casos límite (no cuentan los encargos de un mismo lote de terraza, regla 10, ni los de un mismo camino, ni, en las celdas de un nodo, los de dos caminos que lo comparten: caminos regla 6) |
   | Superficie nueva de tierra más empinada que `angulo_talud_max_grados` de su sustrato, sin muro | No construible | Terraformación, regla 8 |
   | Talud que no cabe del lado de la obra con "respetar caminos" | No construible | Esta especificación, regla 22; terraformación, regla 11 |
   | Terraza sin desnivel para un escalón | No construible | Esta especificación, regla 21 |
   | Plataforma con ancho llano útil menor que `ancho_llano_min_m` (`ancho_llano`) | Construible con aviso | Esta especificación, regla 21 (decisión del usuario, 2026-11-25) |
   | Plano que no cambia nada | No construible (del plano entero) | Esta especificación, regla 5 |
   | Tramo de encargo bajo el agua; tierra que falta (sin contar lo que guardan los acopios con agua, que no se puede reservar) | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Terraformación, casos límite y regla 5 |
   | Tramo de conexión (de un encargo, un lote o un camino con terraformación) con alguna celda vecina que hoy tiene agua visible (`profundidad_visible_min_m`): "el agua entrará con la apertura" (`conexion_agua`; la apertura llega al final de los cortes si es una conexión, y antes del muro si es el corte de roca que da piedra a un muro), una vez por encargo, lote o grupo de camino. Si la celda vecina está seca hoy, no hay aviso | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Terraformación, regla 3, punto 4 ("Aviso de conexión"; decisión del usuario, 2026-11-25) |
   | Tramo de zanja cuyo fondo queda sobre el terreno ("tramo sin excavar") | Construible con aviso | Esta especificación, regla 19 |
   | Madera, piedra u otro material insuficiente (contando la piedra que dará un corte de roca del mismo encargo, lote o camino, y sin contar lo que guardan los acopios con agua: terraformación, regla 5) | Construible con aviso (nota: no cuenta en la revalidación, regla 4) | Esta especificación, casos límite (la espera es de obras) |
   | Muro más alto que su máximo, con talud añadido encima | Ajustada | Terraformación, casos límite y F5 |
   | Muro libre, coronación tomada con la pipeta, subida, ampliación o pila que pasa de la altura máxima de su material (`muro_demasiado_alto`); bajada que deja algún segmento a 0 (`muro_demasiado_bajo`); muro nuevo sobre las celdas de otro (`celda_con_muro`); piedra sobre madera (`piedra_sobre_madera`); apilado que sobresale del muro de abajo; editar o demoler un segmento que sostiene otro muro (`muro_con_carga`) | No construible | Terraformación, reglas 9a, 9b y 9c |
   | Talud encima de un muro que no aterriza (corte) o que no cabe dentro del área o pasa de `ancho_talud_max_m` (relleno) | No construible | Terraformación, regla 9 y F5 |
   | Pasarela cuyo tablero corta el terreno en algún punto, por ejemplo una loma entre los extremos que sube por encima del tablero (`tablero_corta_terreno`). No hay holgura mínima entre el tablero y el terreno, ni condición sobre dónde caen los extremos | No construible | Caminos, regla 9 (decisiones del usuario, 2026-11-25: la única limitación es la física) |

   La tabla es de las partes del plano sin confirmar. No lleva avisos predictivos (criterio del usuario, 2026-11-25): una pasarela, un terraplén o una excavación que corta o rellena un cauce o se abre al agua no llevan aviso por lo que el agua podría hacer después. La única excepción aparente es el aviso de conexión: no es una predicción, sino el efecto seguro del plan del jugador sobre el agua que ya está ahí, y solo sale si hoy hay agua visible junto al tramo de conexión (`mundo/terraformacion`, regla 3, punto 4). La pasarela muestra como dato el agua de hoy (regla 13), y el jugador ve en el mundo lo que pase. Una pasarela con agua por encima de su tablero hoy tampoco lleva aviso: solo muestra la profundidad actual como dato (decisión del usuario, 2026-11-25, pregunta 3). Al ejecutarse, mientras haya agua donde hay que trabajar, su obra espera bajo agua y no termina; si el agua sube después de terminar, pasa de Construido a Cortado (`logistica/caminos`, reglas 6 y 9 y estados).

   **Se valida la física, no el agua del momento** (principio del usuario, 2026-11-25). Ninguna clase de la tabla depende del agua de hoy: lo no construible y lo ajustado salen de la orografía (la forma del terreno y el mapa estático del agua de `mundo/generacion-del-mapa`) y de lo que hay construido o en obra. Lo que la orografía permite se puede trazar y confirmar, también con el río crecido. Si hay agua donde trabajan, los colonos no construyen allí mientras la haya: es una consecuencia de la simulación, no un bloqueo de la herramienta, y lo definen caminos y terraformación ("bajo agua" en la ficha, reglas 16 y 26, y en el mundo como obra parada: Requisitos visuales, «Marcas de obra»). Los avisos de agua de hoy ("intransitable ahora", "tramo de encargo bajo el agua", "el agua entrará con la apertura") dicen el estado, no cambian la clase y no cuentan en la revalidación (regla 4). Lo que le pasa a un plano ya confirmado (por ejemplo, una pasarela sin empezar cuyo tablero una obra ajena deja cortando el terreno o a la que deja un pilar sin apoyo, que pasa a Bloqueado) está en la tabla "Plano confirmado" (Estados y transiciones).

4. **Confirmar.**
   - Solo se puede confirmar si nada es no construible (`logistica/caminos`, regla 5; tabla de la regla 3).
   - El botón de confirmar está siempre activo. Si hay partes no construibles, dice cuántas son ("3 problemas") y, al pulsarlo, lleva la vista a la primera y la explica, sin enviar nada. Los avisos se cuentan aparte ("2 avisos") y no impiden confirmar.
   - Confirmar con un trazo en curso lo termina primero (como "terminar trazo") y después confirma.
   - **Siguiente problema** recorre las partes no construibles en el orden en que se crearon los trazos y, dentro de cada trazo, del primer al último punto, y vuelve a empezar. Si no hay ninguna, recorre las partes con aviso en el mismo orden. Una parte continua cuenta como una, y la vista va a su primer punto.
   - **Revalidación** (revisión del 2026-11-22, tercera). Al pulsar confirmar se toma una instantánea del estado y el plano se valida contra ella (estado Confirmando, con el botón diciendo "comprobando…"). Se compara con lo último que el jugador tenía a la vista: la clase y el código de motivo de cada parte y el coste necesario (trabajo y material). Los números dentro de un motivo ("tierra que falta: 3 m³") no cuentan, para que el agua que sube y baja o las existencias que cambian no impidan confirmar. Tampoco cuentan los avisos que dependen del agua o de las existencias del momento, que se muestran como notas: el nivel del acuífero, la lámina de agua de la toma de un shaduf y la profundidad del agua en una celda de acequia (datos de hoy, extensión, regla 29; cambio admin 2026-11-30), "tramo de encargo bajo el agua", "el agua entrará con la apertura", "tierra que falta", material insuficiente e "intransitable ahora" (revisión de terraformación, 2026-11-23, segunda; revisión del 2026-11-23, completa; elección del usuario, 2026-11-23; avisos predictivos retirados por el criterio del usuario, 2026-11-25). Solo cuentan los motivos estructurales: lo no construible, lo ajustado y los demás avisos. Si algo de eso es distinto, o si la vista estaba "calculando" al pulsar, no se envía: la vista se actualiza, va a la primera diferencia y la marca, y el mensaje sigue visible hasta que el jugador confirma de nuevo o cambia el plano. Las existencias (lo que hay en la colonia) se actualizan sin impedir la confirmación.
   - Confirmar envía un comando a la simulación con las elecciones literales del jugador (geometría, alturas, tipo de cada tramo y altura de cada extremo de pasarela), en metros y con identificadores. La herramienta nunca cambia el estado directamente.
5. **Resumen del plano.** Mientras se dibuja, un resumen fijo muestra:
   - el coste: trabajo, y cada material con lo que necesita y lo que hay, sin lo que guardan los acopios con agua, que no se puede reservar (`mundo/terraformacion`, regla 5): «lo que hay» es lo reservable de las existencias de la colonia (`produccion/recursos-y-materiales`, regla 7 y F3) ("madera: necesita 2,0 m³, hay 0,5 m³");
   - el balance de tierra por sustrato y la piedra producida;
   - las plantas que se retirarán y los acopios que la obra vaciará, con lo que guardan y adónde irá (`mundo/terraformacion`, regla 5);
   - el número de problemas y de avisos.

   Si el plano no cambia nada (por ejemplo, excavar por debajo de un terreno que ya está más bajo), el resumen dice "este plano no cambia nada" y cuenta como un problema (regla 3), aunque terraformación aceptaría un encargo sin cambios. Sin plano, el resumen está vacío; mientras calcula, muestra el resultado anterior marcado "calculando".
6. **Deshacer y cancelar** (elección del usuario, 2026-11-22).
   - **Deshacer paso y rehacer paso** solo actúan sobre el plano en curso de la herramienta activa. Un paso es: un punto colocado, un trazo libre entero, terminar un trazo, una altura escrita o ajustada, un cambio de opción, un arrastre, una edición o un plano retirado o rechazado que vuelve al plano (regla 8, «Plano que vuelve»). Activar o suspender el imán, seleccionar y cambiar de subherramienta no son pasos. Un paso nuevo borra lo que se podía rehacer. Con el plano vacío, deshacer no hace nada.
   - Una opción (modo, ancho, límite, borde, material) se aplica a lo que se dibuja desde ese momento. Para cambiar lo ya dibujado se selecciona y se cambia (regla 15).
   - Un paso enlazado con algo del mundo guarda su posición en metros y su identificador. Si al rehacerlo ese objeto ya no existe, el punto queda en su posición sin enlace y se revalida.
   - **Cancelar último plano confirmado** es una acción aparte de cada herramienta: cancela el último plano confirmado con esa herramienta. Su botón dice qué cancela ("Cancelar camino confirmado, 120 m"). Solo actúa mientras ese plano no haya empezado; si no, su control se ve desactivado con el motivo (regla 2). Si el último plano está en cola, lo retira (regla 8).
   - Un plano ha **empezado** cuando tiene algún efecto irreversible: una planta retirada, material gastado, tierra movida o un tramo terminado. Un colono asignado o en camino no cuenta. Lo decide `construccion/obras`; la herramienta envía el comando y la simulación lo puede rechazar con su motivo.
   - Después de empezar solo cabe cancelar el encargo o el camino desde su ficha, y lo hecho se queda (`mundo/terraformacion`, regla 12; `logistica/caminos`, regla 11). El diálogo de cancelar lo recuerda y, con una consulta que no cambia el estado, dice qué cierre se encargará (metros de borde, trabajo y tierra estimados), qué bordes quedarán como escalón abierto y por qué (revisión de terraformación, 2026-11-23, segunda y tercera). Los muros ya levantados se quedan (D92, 2026-12-14): el diálogo no anuncia ninguno retirado. Todo se rotula como estimado: el resultado real llega con el aviso de cada escalón abierto. Al cancelar un camino, el diálogo suma los de todos sus tramos en obra.
   - Mientras se cierran los bordes, el encargo está en Cerrando: su ficha lo dice, con el progreso del cierre, y el botón de cancelar se ve desactivado con el motivo "ya se está cerrando". La ficha se abre sin herramienta (selección general), en Editar al seleccionar un camino o en la herramienta de terreno con Ctrl+clic sobre un encargo (regla 26).
   - Una edición confirmada que canceló obra pendiente (regla 15) no se puede cancelar con esta acción: lo pendiente ya se perdió.
   - En el modo de validación (regla 8) no hay cancelación de lo confirmado.
7. **Cambiar de herramienta y salir.**
   - Al cambiar de herramienta o salir de ella, cada una conserva su plano sin confirmar. El selector marca la herramienta que tiene un plano pendiente.
   - Un plano sin confirmar solo se ve con alguna herramienta de trazado abierta (decisión del usuario, 2026-11-25, pregunta 1). El de la herramienta activa se ve como plano; el de las otras herramientas, tenue y con la marca "pendiente", y no se puede tocar hasta volver a ellas (elección del usuario, 2026-11-22). Sin ninguna herramienta abierta no se ve ningún plano sin confirmar; el selector sigue marcando las herramientas que tienen uno pendiente, y al abrir cualquiera de las herramientas de trazado vuelven a verse.
   - "Descartar" pide confirmación si el plano tiene contenido.
   - Al guardar a mano o salir de la partida con algún plano sin confirmar, se pregunta una sola vez por todos los planos pendientes: confirmar los que no tengan problemas, descartarlos o seguir dibujando (que cancela el guardado o la salida).
   - El autoguardado no pregunta y no guarda los planos sin confirmar.
8. **Pausa** (elección del usuario, 2026-11-22).
   - Con el juego en pausa se puede trazar, editar, confirmar y cancelar. La obra empieza al reanudar.
   - **Modo de validación** (sin `construccion/obras`): el plano confirmado se aplica en el paso siguiente de la simulación; en pausa, al reanudar. Una vez aplicado, no se puede cancelar.
   - Un plano confirmado cuya orden está en cola (`partida/tiempo`, regla 8: la confirmada en pausa y la confirmada con el juego corriendo que no se aplicó porque el jugador pausó antes de su paso) se ve en el mundo con la marca "en cola". Uno ya aplicado cuya obra no ha empezado se ve con la marca "confirmado, sin empezar". Las dos se ven mientras la obra existe, con o sin herramienta abierta, porque son marcas de la obra (decisión del usuario, 2026-11-25, pregunta 2): "en cola" hasta que la orden se aplica, se retira o se rechaza, y "confirmado, sin empezar" hasta que la obra empieza o se cancela. "Pendiente" queda solo para el plano sin confirmar, que solo se ve con una herramienta abierta (regla 7).
   - **Retirar una orden en cola** (decisión del usuario, 2026-11-24): hasta reanudar, se puede retirar desde su plano o desde el contador de órdenes en cola, también en el modo de validación (la orden aún no se ha aplicado, así que no es cancelar lo confirmado). Al retirarla, el plano vuelve a estar sin confirmar (ver «Plano que vuelve», abajo). Como aún no se ha aplicado, no ha entrado en el registro de órdenes ni ha cambiado el estado (`partida/tiempo`, regla 10).
     - Con teclado (decisión del usuario, 2026-11-25): Supr sobre un plano en cola seleccionado lo retira sin diálogo, porque es reversible. En Editar, donde Supr es "borrar nodo" (`interfaz/camara-y-controles`, regla 19), Supr sobre un nodo de un plano en cola retira el plano entero, también sin diálogo; "borrar nodo" no actúa sobre los nodos de un plano en cola, porque la simulación aún no tiene ese plano (decisión del usuario, 2026-11-25, pregunta 6). Ctrl+Mayús+Z actúa sobre el último plano confirmado con la herramienta activa: si está en cola, lo retira; si ya se aplicó y no ha empezado, abre el diálogo de cancelar de la regla 6; si ya ha empezado, o ya está aplicado en el modo de validación, no actúa y su control se ve desactivado con el motivo (regla 2).
     - Retirar una orden solo quita esa. Si otra de la cola dependía de ella, se rechazará al aplicarse (punto siguiente).
   - **Orden en cola rechazada al aplicarse** (`partida/tiempo`, regla 8; decisión del usuario, 2026-11-25). Al reanudar, cada orden se valida otra vez. Si ya no es válida (por ejemplo, se une a un nodo que una orden anterior no llegó a crear), la simulación la rechaza sin cambiar el estado, con su motivo. Su plano vuelve a estar sin confirmar («Plano que vuelve», abajo), con el problema marcado y el motivo del rechazo, para que el jugador lo corrija y lo confirme de nuevo, o lo descarte. Un aviso informativo, que no pausa, lo nombra y lleva la vista a él; si se rechazan varias en el mismo paso, un solo aviso las agrupa: su acción lleva la vista a la primera en orden de aplicación (el del registro, `partida/tiempo`, regla 10) y, repetida, recorre las demás; tras la última vuelve a la primera (`partida/tiempo`, regla 8 y requisitos de interfaz, octava, novena y décima revisión).
   - **Plano que vuelve** (decisión del usuario, 2026-11-25, pregunta 5). Un plano retirado o rechazado vuelve a su herramienta. Si la herramienta no tiene plano en curso, pasa a ser su plano. Si ya tiene uno (regla 1: un solo plano por herramienta), se añade a él como trazos nuevos, con sus problemas marcados (en un rechazo, el del motivo). Entra como un solo paso de deshacer (regla 6): deshacerlo quita todos sus trazos del plano en curso y rehacerlo los devuelve. No vuelve el historial de deshacer que tenía antes de confirmarse. El trazo en curso no se interrumpe y lo seleccionado sigue seleccionado. Si vuelven varios planos de la misma herramienta en el mismo paso, se añaden uno tras otro en orden de aplicación (el del registro, `partida/tiempo`, regla 10), cada uno en su propio paso de deshacer. Si la herramienta no está activa, el plano que vuelve se ve como su plano pendiente (regla 7).
9. **Opciones recordadas.** Cada herramienta recuerda sus últimas opciones (subherramienta, modo, límite, ancho, forma, borde y material del muro) mientras dura la partida; no se guardan. El imán (regla 11) y "respetar caminos" (regla 22) se activan cada vez que se abre la herramienta después de salir de ella; cambiar a la otra herramienta y volver no los toca (elección del usuario, 2026-11-22).

**B. Herramienta de caminos** (reglas de construcción: `logistica/caminos`)

10. **Subherramientas y opciones.** Las cuatro comparten el plano de caminos: lo que se traza, se edita, se convierte o se coloca se acumula en él hasta confirmar.
    - **Trazar** (por defecto): dibuja caminos nuevos. Opciones: modo en planta (recto, libre o curva; en curva, tangente o de tres puntos), modo en alzado (seguir el terreno o rasante fija), límite de pendiente (sin límite o un valor), imán a nodos y tramos (activado por defecto; regla 11), guías de alineación (paralela, perpendicular, ángulo, valor escrito o bloqueado; regla 11), ancho, tipo y material de los muros que el camino añade solo (`material_muro_camino` por defecto; `logistica/caminos`, regla 4). En el MVP el tipo solo ofrece camino de tierra (`logistica/caminos`, Visión general).
    - **Editar:** selecciona y cambia lo construido, lo confirmado y lo que hay en el plano (regla 15).
    - **Sendero:** convierte un sendero en camino (regla 14).
    - **Pasarela** (elección del usuario, 2026-11-23): coloca una pasarela, que es un camino de un solo tramo (`logistica/caminos`, regla 9). Se marcan sus dos extremos con dos clics, con el imán de Trazar: cada extremo puede engancharse a un nodo existente (por ejemplo, el último nodo de un camino que llega a la orilla) o quedar suelto. Se elige la altura de cada extremo (regla 13; propuesta de la F2). Sus extremos sueltos quedan como nodos, a los que Trazar se une después con el imán.

    En Trazar, el clic coloca un punto (enganchado por el imán; en modo libre arma el trazo libre, regla 2c) y Ctrl+clic selecciona un nodo del plano o de lo construido. En Editar, el clic selecciona y Ctrl+clic añade un nodo (regla 15). En Sendero, el clic marca un punto. En Pasarela, el primer clic marca un extremo y arma el segundo (regla 2c). El cursor cambia de forma según lo que hará.
11. **Trazar.**
    - El primer clic empieza el trazo, sobre el terreno, sobre un nodo o sobre un camino existente.
    - **Punto resuelto.** En cada fotograma, la herramienta toma el punto del suelo bajo el cursor (`interfaz/camara-y-controles`, regla 10) y le aplica la guía activa, si la hay, y después el imán (guías de alineación, abajo). Si no hay punto bajo el cursor (fuera del mapa, cielo o ángulo rasante), no hay imán, ni fantasma, ni se coloca punto. El clic usa el punto resuelto de ese instante.
    - **Imán** (elección del usuario, 2026-11-22). Es una opción, "imán a nodos y tramos", activada por defecto y siempre activada al abrir la herramienta. Cerca de un nodo o de un camino (del mundo o del propio plano), el cursor se pega a él y el clic enlaza automáticamente, sin ningún paso más:
      - Un candidato (un nodo, o el punto de un tramo más cercano al cursor) engancha si su distancia en pantalla al cursor es como mucho `distancia_iman_px` y su distancia en el suelo como mucho `distancia_iman_max_m`, o si su distancia en el suelo es menor que `separacion_nodos_min_m` (la misma frontera que las uniones y el invariante I5: a 2,00 m exactos no engancha por esta vía). La distancia en pantalla se mide con la proyección de la cámara (`interfaz/camara-y-controles`, regla 10), con cada candidato a su cota.
      - Si el punto de enganche sobre un tramo queda a menos de `separacion_nodos_min_m` de un nodo, engancha a ese nodo.
      - Entre varios candidatos: un nodo gana a un tramo; después, el más cercano en pantalla; después, el de identificador menor.
      - El último nodo del trazo en curso no es candidato. Un clic a menos de `separacion_nodos_min_m` de él no coloca punto y lo dice.
      - Mientras se mantiene "suspender imán", no se pega a nada (para trazar junto a un camino sin unirse). Con la opción desactivada, el clic coloca el punto donde está el cursor; si cae dentro de la banda de un camino, sigue creándose la unión (`logistica/caminos`, regla 1).
    - **Guías de alineación** (decisión del usuario, 2026-11-29, A1 a A4, tras el prototipo `prototypes/alineacion-trazado/`; solo de interfaz, solo con la herramienta abierta, sin efecto en la simulación). Ayudan a trazar con precisión donde el imán no llega. Hay cuatro: **paralela** a un tramo a una distancia (Z), **perpendicular** (Y), **ángulo por pasos** (Mayús mantenida) y **valor escrito** (J) o **bloqueado** (K) de ángulo o de distancia. El punto resuelto es: punto bajo el cursor → guía activa → imán (nodo > cruce de la guía con un tramo > pie en el tramo); un nodo a menos de `distancia_iman_px` saca el punto de la guía y la línea se muestra «torcida». Las restricciones (radio mínimo, separación, alturas) se aplican al punto final como siempre.
      - **Una sola guía gana**, por prioridad: bloqueada o escrita > tecla mantenida (Mayús) > tecla alternada (Z, Y) > automática. Una guía suprimida solo deja su referencia tenue.
      - **Referencia del ángulo (A1):** el ángulo de una guía se mide contra el **tramo donde empieza el trazo**; si el trazo empieza libre, contra el **norte**. El tramo de referencia se resalta; el 0° se ve.
      - **Distancia de la paralela (A2):** va por pasos de `paso_distancia_guia_m`, y **se bloquea con K**; sin bloquear, el temblor del cursor salta de paso en trazo libre, así que en libre se bloquea o se escribe antes de trazar. El ángulo va por pasos de `paso_angulo_grados` con captura automática de `captura_angulo_automatica_grados` para la perpendicular desde un tramo (opción `activacion_automatica_perpendicular`, desactivable).
      - **Líneas cortas (A3):** cada guía se dibuja como una línea de `longitud_visible_guia_m` (unas decenas de metros) desde el punto de referencia, con desvanecimiento; no cruza todo el mapa. Una forma, un color y un trazo por guía, con un icono con su valor junto al punto y un candado cuando está bloqueada, para que se distingan sin color.
      - **Valor escrito (A4):** J abre un **campo de texto propio** (exclusivo; las cifras no chocan con 1 2 3 de velocidad) donde se escribe el ángulo o la distancia; Intro aplica, Esc revierte (`interfaz/camara-y-controles`, regla 15).
      - **Volver:** Esc o clic derecho suelta primero la guía y el bloqueo y después cancela el trazo (un escalón más de la regla 2b). Alt suspende el imán, no las guías: para soltarlas se usa Esc o la tecla de la guía.
      - Todo es por pulsación: Mayús mantenida tiene alternativa de alternar, como el imán (regla 2c). Mayús+rueda con una guía de ángulo activa sigue siendo el límite de pendiente. Se aplican a Trazar y a la subherramienta Acequia de la extensión, que tiene la misma libertad de trazado (modos en planta, trazo libre, imán y guías: `extension.md`, reglas 28, 30 y 32; decisión del usuario, 2026-12-03); para Pasarela y mover un nodo en Editar son una propuesta sin probar.
    - **Clic sobre lo propio.** Con el plano terminado, un clic enganchado al extremo de un trazo lo prolonga (vuelve a Dibujando), un clic enganchado a un nodo intermedio o a un tramo propio empieza un trazo nuevo unido a él. Para seleccionar un nodo del plano sin enlazar se usa Ctrl+clic (regla 12).
    - **Quiebro enganchado.** Un clic intermedio de un trazo recto enganchado a un nodo (o a un tramo) existente, o colocado sobre un punto de otro trazo del plano, parte el redondeo del quiebro: el camino pasa exactamente por ese nodo y cada lado se redondea por separado con el radio mínimo. [Cambio admin 2026-12-21, decisión del usuario del 2026-12-21.]
    - **Camino fantasma** (elección del usuario, 2026-11-22). Mientras se traza, desde el último nodo hasta el punto resuelto se ve el camino que crearía el clic: su forma ya suavizada y ajustada, su ancho, su pendiente, su unión con lo que tenga el imán, lo que cambia en el camino existente y en el tramo anterior del trazo (en curva y en libre), y su validez. La geometría (forma suavizada y ajustada, uniones y su partición en polígonos) se actualiza en cada fotograma y es exactamente la del clic. La validez y el coste salen de la consulta de la vista previa (Requisitos visuales, respuesta), que llega después (revisión del 2026-11-22, tercera):
      - Cuando termina una consulta se lanza enseguida la última pendiente, así que con el cursor o la cámara en movimiento siempre llega algún resultado.
      - Mientras no llega el del punto actual, se ve el último recibido marcado "calculando" con un icono y un texto, no solo atenuado. Sus motivos e iconos no se pegan a la geometría nueva: solo se ven el resumen y la clase de las partes que no han cambiado.
      - Si la consulta falla, la vista lo dice ("no se ha podido comprobar el plano") con icono y texto, la validez queda desconocida y confirmar no envía nada hasta que una consulta tenga éxito.
      - En modo libre, el fantasma es el trazo que se va dibujando.
    - **Trazar desde lejos** (revisión del 2026-11-22, tercera). Si en el punto resuelto un píxel cubre más de `metros_por_pixel_max_trazado` (F3 de `interfaz/camara-y-controles`), el imán no engancha y un clic que crearía una unión no coloca punto: el anuncio dice "acércate para unir". Sobre el terreno libre se puede seguir trazando.
    - **Anuncio antes del clic:** el punto de enganche se marca y un texto con icono dice qué pasará: "unión en T", "cruce en X", "unión a nodo (3 → 4 ramas)", "prolongar camino", "cerrar anillo" o "no se puede unir aquí", con su motivo. El fantasma marca también las uniones que crea por el camino.
    - Cada clic añade un nodo. Cuando la herramienta genera una curva por sí misma (el redondeo de un quiebro en modo recto) o ajusta una (modos curva y libre), añade además un nodo donde la curva empieza y otro donde acaba, para que el jugador pueda borrar o editar solo ese tramo generado. Si la **cuerda** del arco mide menos de `separacion_nodos_min_m`, añade un solo nodo, en el **punto medio del arco** (la cuerda se compara en enteros, sin longitud de arco). Excepción: un arco de cuerda menor que `separacion_nodos_min_m` cuyas dos mitades, con flecha entera hacia la recta, quedarían en flecha 0 no se parte y no lleva nodo. Con radio mínimo de 3 m son los giros entre clics de unos 3° a 5°; esa curva queda en el tramo de sus vecinos y se borra con él. [Cambio admin 2026-12-22, decisión del usuario del 2026-12-22: sin nodo en giros muy suaves.] Un recto de menos de `separacion_nodos_min_m` entre el nodo de un clic y el inicio de una curva no lleva nodo propio: se funde en la curva. Entre dos curvas seguidas separadas por menos de `separacion_nodos_min_m` hay un único nodo, en un extremo del recto que las separa, y cada curva queda entera a su lado para poder borrarla sola. Excepción: si hay un nodo de clic a menos de `separacion_nodos_min_m` de cada extremo de ese recto, mandan los clics, no queda nodo entre las dos curvas y se borran juntas. Si dos nodos generados seguidos quedan a menos de `separacion_nodos_min_m` uno de otro, se dejan juntos en uno: el plano se construye y las curvas que quedan sin nodo entre ellas se borran juntas. Un nodo generado que queda a menos de `separacion_nodos_min_m` de un nodo ya construido que no es el suyo hace el plano no construible (`separacion_nodos`); no se une ni se quita en silencio. [Cambio admin 2026-12-22, decisión del usuario del 2026-12-22: nodo único entre curvas seguidas, nodos generados juntos y nodo generado junto a lo construido.] Esos nodos son parte del trazo que se envía, no algo que la simulación deduzca después (→ ADR-0016, nota del 2026-12-21). Vale para caminos; en la subherramienta Acequia, [PREGUNTA] (Preguntas abiertas, 20). [Cambio admin 2026-12-21, decisiones del usuario del 2026-12-21: nodos de inicio y fin, nodo único con la cuerda corta, recto corto fundido y también en los modos curva y libre.] En modo libre se dibuja manteniendo pulsado, o con dos clics (regla 2c); el trazo se suaviza antes de buscar sus uniones (→ ADR). "Terminar trazo" cierra el trazo; con el doble clic, actúa en la segunda pulsación y esa pulsación no coloca punto ni se rechaza por estar junto al último nodo. Un doble clic que termina un trazo de un solo punto lo descarta (casos límite) y un mensaje breve lo dice.
    - **Uniones especiales:**
      - Un trazo que pasa (sin terminar ni colocar un punto allí) a menos de `separacion_nodos_min_m` de un nodo existente o del propio plano se une a ese nodo y se desvía hasta él: esa parte es ajustada. No crea uniones nuevas a su lado.
      - Un punto colocado o un extremo de trazo a menos de `separacion_nodos_min_m` de un nodo que no es el suyo, sin que el imán lo haya enganchado (imán suspendido o desactivado), no es construible (`separacion_nodos`), salvo la unión de extremos (abajo), que se une a ese nodo.
      - **Unión de extremos.** Un extremo de trazo cuya superficie toca la de otro camino se une a él, aunque el imán esté suspendido o desactivado. Se tocan cuando `4·d² ≤ (w₁+w₂)²`, en enteros de milímetro: d es la distancia del extremo al eje del camino (al punto más cercano del eje, que es donde se une), w₁ el ancho guardado del tramo existente y w₂ el del tipo del trazo nuevo; la igualdad cuenta como unión. Si ese punto queda a menos de `separacion_nodos_min_m` de un nodo del camino tocado, el extremo se une a ese nodo (regla 1 de caminos), igual que con el imán o con el extremo sobre el eje. Si el extremo llega en ángulo rasante, no es construible por `union_angulo_min_grados` (`union_angulo`): ni se une ni cuenta como solape. Un tramo que va junto a un camino sin que su extremo lo toque sigue la regla del solape de abajo. [Cambio admin 2026-12-21, decisión del usuario del 2026-12-21: superficies que se tocan, p. ej. a 1,5 m con dos anchos que suman 3 m.]
      - Un trazo que va a lo largo de un camino existente, con su eje a menos de `separacion_nodos_min_m` del eje del camino, reutiliza esa parte, que se marca y no cuesta nada. Si el ancho o el tipo es distinto, esa parte es una edición del camino existente. Si va más lejos pero sus bandas se tocan, es un solape (no construible).
      - Un trazo que cruza varios caminos crea una unión en cada cruce. Los tramos que quedan entre uniones cumplen las mismas reglas que cualquier tramo.
      - No hay uniones sobre el tablero de una pasarela (regla 3).
12. **Alzado.**
    - En rasante fija, cada nodo muestra su cota.
    - Con un nodo seleccionado (Ctrl+clic en Trazar, o clic en Editar), del plano o de lo construido, se puede escribir su altura o tomarla con el cuentagotas de cualquier punto del mapa. La altura de un nodo de unión con un camino existente no se puede cambiar: el campo lo dice ("manda el camino existente", `logistica/caminos`, regla 1).
    - En cada tramo se ve su pendiente y, si la hay, la altura ajustada junto a la original (`logistica/caminos`, regla 1).
13. **Pasarelas** (revisión de caminos, 2026-11-23, tercera; sin detección de cruces y sin vados: decisiones del usuario, 2026-11-26).
    - **Decide el jugador, sin detección.** Trazar siempre traza caminos: no detecta cauces, ramblas ni otras formas y no marca ni propone cruces. El jugador elige una pasarela cuando quiere, con su subherramienta (regla 10) o cambiando el tipo de un tramo seleccionado en Editar (regla 15). Se puede poner en cualquier sitio: no hace falta un cauce (`logistica/caminos`, regla 9; decisión del usuario, 2026-11-25, que deja sin efecto la C-D4 del 2026-11-23). **No hay vados** (decisión del usuario, 2026-11-26): un camino que cruza un cauce sin pasarela es un camino como cualquier otro, que se cruza a pie mientras el agua es poca (`logistica/caminos`, reglas 8 y 9), y, si así rellena, no lleva aviso por lo que el agua pueda hacer (regla 3).
    - **Cómo se encadenan** (decisión del usuario, 2026-11-26). Dos órdenes posibles, con el mismo resultado:
      - el jugador traza un camino hasta la orilla y después, con Pasarela, engancha el primer extremo al último nodo de ese camino con el imán;
      - o coloca primero la pasarela, con la altura de cada extremo, y después traza caminos desde sus extremos enganchándolos con el imán.
    - **Uniones coherentes con la física.** El camino que llega a un extremo toma su cota (`logistica/caminos`, regla 1) y se trata como rasante fija: su terraformación es el acceso, con la rampa, los taludes y los muros que hagan falta (`logistica/caminos`, reglas 4 y 9). El plano la calcula y la muestra con su coste junto a la pasarela; al cambiar la altura de un extremo, recalcula y muestra sus pendientes y sus cortes.
    - **Altura de la pasarela.** Se ajusta arrastrando o escribiendo, para los dos extremos a la vez (la misma altura sobre el terreno de cada uno) o para cada extremo por separado, de 0 a `altura_pilar_max_m` sobre su propio terreno (`logistica/caminos`, regla 9). La propuesta inicial sale de la F2. El tablero es una rampa recta entre las cotas de sus extremos; su pendiente no puede pasar de `pendiente_max_grados` del camino de tierra, y con límite de pendiente del jugador la herramienta ajusta la cota del segundo extremo como en un tramo de rasante fija (`logistica/caminos`, regla 9 y F3). La pendiente del tablero se muestra como la de cualquier tramo.
    - **Extremos** (revisión del 2026-11-23, completa; sin orilla seca: decisión del usuario, 2026-11-25). Cada extremo va donde el jugador lo marca, enganchado o no a un nodo. Vale cualquier sitio con terreno que sostenga su pilar, también dentro de una forma del mapa estático del agua. No hay condición propia sobre dónde cae ni largo máximo: solo limitan las reglas físicas de la pasarela (altura de los pilares y pendiente del tablero, tablero que no corta el terreno, holgura sobre caminos, ningún edificio ni acopio debajo) y las de la red (`logistica/caminos`, regla 9). La luz se mide de extremo a extremo, como la mide caminos, y se muestra como dato. Ni el mapa estático del agua ni el agua del momento cuentan para validar los extremos: con agua sobre un extremo, la pasarela se puede trazar y confirmar sin aviso, y la obra espera bajo agua mientras la haya (`logistica/caminos`, regla 6).
    - **Datos.** La pasarela muestra como datos la profundidad del agua de hoy, la altura del terreno de sus dos extremos y la altura del tablero sobre el terreno de cada extremo (que es como la mide `logistica/caminos`, regla 9), su pendiente, su luz, su altura sobre el agua de hoy, la madera y el coste de los accesos. Ninguno de esos datos es un aviso: la pasarela no lleva avisos por el agua (criterio del usuario, 2026-11-25; decisión del usuario, 2026-11-25, pregunta 3; regla 3).
14. **Convertir un sendero** (elección del usuario, 2026-11-22). Con la subherramienta Sendero se marcan dos puntos sobre senderos. La herramienta añade al plano un trazo que sigue el desgaste entre ellos, con las reglas de caminos ya aplicadas, y se edita como cualquier trazo. Un clic fuera de un sendero no marca nada y lo dice.
15. **Editar** (B: logistics, característica 8), con la subherramienta Editar.
    - Se edita lo construido, lo confirmado y lo que ya está en el plano. Al seleccionar un camino aparecen sus nodos y su ficha (con el botón de cancelar si está en obra).
    - **Clic en Editar** (elección del usuario, 2026-11-22, tercera revisión). Solo selecciona. Lo que hay bajo el cursor (con el radio de selección de `interfaz/camara-y-controles`, regla 12) se resuelve en este orden; lo que está bajo el cursor se resalta antes del clic:
      1. un nodo, o un punto de un tramo a menos de `separacion_nodos_min_m` de un nodo: selecciona el nodo;
      2. un tramo del camino seleccionado: selecciona ese segmento (el tramo entre dos nodos);
      3. otro camino: lo selecciona;
      4. una pasarela: la selecciona;
      5. nada: suelta la selección.

      Un doble clic no tiene acción propia en Editar: cuenta como dos clics, que seleccionan lo mismo.
    - Se puede:
      - **añadir un nodo** con Ctrl+clic sobre un tramo del camino seleccionado (el camino sigue siendo uno); a menos de `separacion_nodos_min_m` de un nodo se rechaza (`separacion_nodos`);
      - **mover un nodo**: arrastrar desde cualquier nodo lo selecciona y lo mueve en un solo gesto; con un nodo seleccionado, M arma el movimiento y el siguiente clic lo deja (regla 2c; es la alternativa a arrastrar). Mientras se mueve, el nodo usa el imán de Trazar (regla 11, con su opción) para unirse a otro camino o reunirse;
      - borrar un nodo: si tiene dos ramas, sus vecinos se unen con un tramo; si es un nodo de unión, se borran los tramos que llegan a él. Sobre un nodo de un plano en cola no borra el nodo: Supr retira el plano entero (regla 8; decisión del usuario, 2026-11-25);
      - dividir el camino en un nodo (quedan dos caminos que comparten ese nodo);
      - **borrar**: apuntando a una curva se marca la curva completa y un clic la quita, dejando los rectos de antes y de después (también si la curva tiene un solo nodo: se quitan sus dos mitades); apuntando a un recto se borra solo el recto. Borrar no se rechaza por la distancia entre los nodos que quedan. Mover el nodo de una curva no la rehace; si el arco baja del radio mínimo, el movimiento se rechaza [Cambio admin 2026-12-22, decisión del usuario del 2026-12-22];
      - cambiar el ancho o el tipo de lo seleccionado;
      - **reunir** dos nodos sueltos: soltar un nodo suelto (`logistica/caminos`, regla 12: el que deja una obra al partir un camino, no un extremo cualquiera) enganchado por el imán a otro nodo suelto añade al plano un tramo nuevo entre los dos, sobre el hueco; el nodo arrastrado vuelve a su sitio y los tramos construidos no cambian (`logistica/caminos`, regla 12; revisión de caminos, 2026-11-23). Mientras se mueve, el destino se marca y el anuncio dice "reunir" o "no se puede reunir" con su motivo. Soltar un nodo suelto enganchado a un nodo que no es suelto se rechaza (`destino_no_suelto`) y el nodo vuelve a su sitio;
      - **reunir con…** (revisión de caminos, 2026-11-23, tercera): con un nodo suelto seleccionado, la acción resalta los demás nodos sueltos y arma el gesto (regla 2c); el clic sobre uno de ellos hace lo mismo que soltarlo encima. La ficha del nodo suelto ofrece la acción. Es la alternativa a arrastrar;
      - cambiar el tipo de un tramo seleccionado (camino o pasarela) en cualquier tramo, también fuera de un cauce, con las reglas físicas de `logistica/caminos`, regla 9 (regla 13).
    - Si una edición destruye algo construido (una pasarela entera, un nodo de unión, un resto corto), el plano lo raya y el diálogo de confirmar lo desglosa, con la madera de las pasarelas, que se recupera: nace entera, como montón suelto, en la celda libre más cercana al centro de cada pasarela fuera de la huella de la obra (`logistica/caminos`, regla 12; decisión del usuario, 2026-11-26).
    - Las ediciones se acumulan en el plano de caminos hasta confirmar, con su coste (`logistica/caminos`, regla 11): los tramos que llegan a los nodos tocados y los que se crean o se parten por cruces nuevos.
    - Si al borrar una rama un nodo queda con dos ramas del mismo tipo y ancho, el nodo desaparece y los dos tramos se unen. Si son distintos, el nodo se queda.
    - Si toca un tramo en obra (también al crear una unión sobre él), al confirmar se pide confirmación aparte y se explica que lo pendiente de ese tramo se cancela.
16. **Consulta.** Al pasar el cursor sobre un tramo, o al seleccionarlo, se ve una ficha con tipo, ancho, pendiente, estado y motivo (por ejemplo, "cortado: agua 0,7 m sobre el tablero"). La ficha de un tramo en obra muestra el estado de sus encargos ("esperando tierra", "esperando material", "bajo agua", "cerrando"); sus encargos no se seleccionan aparte. Un tramo **bloqueado** (`logistica/caminos`, estados) muestra el motivo, lleva la vista a la obra que lo impide y ofrece cancelar.
    - **Consultar un sitio** (revisión de caminos, 2026-11-23, tercera). Sin herramienta, la acción "consultar un sitio" resalta la celda bajo el cursor y abre su ficha: la velocidad relativa en cada sentido con el desglose de sus factores en texto ("×0,6 barro, ×0,7 pendiente 10 %"; "obra: sin efecto del camino"), el motivo si no se puede pasar y el uso como barra y como fracción de `umbral_sendero` (`logistica/caminos`, Requisitos de interfaz). Si la celda está en el borde de un escalón abierto, la ficha añade el escalón: su causa (agua, sin tierra, entre caminos, talud que no aterriza, lo que pisaría, o el muro o la pared de roca a los que quitaría el apoyo), su borde resaltado y que se resuelve con otro encargo (`mundo/terraformacion`, regla 12; revisión del 2026-11-23, completa; elección del usuario, 2026-11-23). Bajo el tablero de una pasarela, la ficha da las dos superficies: la del tablero y la del terreno, con la altura libre y si se puede pasar por debajo (`altura_libre_min_m`, `logistica/caminos`, regla 9). Todo sale de una consulta de la simulación.
    - **Sección de clima** (decisiones del usuario, 2026-11-26, segunda revisión de `mundo/clima`: 12a, 13 y su consulta de un sitio). La ficha de un sitio añade el clima de hoy en ese sitio, de la foto del microclima del día (`mundo/clima`, reglas 10 a 14). «Por sitio» es el valor de la **celda de microclima** de 8 m que contiene el sitio (ADR-0023 D1; cambio admin 2026-12-03), así que los sitios de una misma celda dicen lo mismo: temperatura mínima y máxima local, humedad del aire local y viento a ras de suelo con su dirección (`mundo/clima`, regla 13). Helada y Calor se muestran como **condiciones** del sitio, no como marcas; si no tiene ninguna, dice «sin helada ni calor».
      - **Cuándo se ve cada dato** (clima 12a; «el mundo sorprende»): la mínima y la condición Helada, desde `hora_muestra_minima` (el amanecer); la máxima y la condición Calor, desde `hora_muestra_maxima` (las horas centrales del día). Las dos son parámetros de `mundo/clima` en `data/` (06:00 y 14:00, provisionales; decisión del usuario del 2026-11-26, Preguntas abiertas, 13), horas fijas del reloj de la partida, independientes de la luz y de las franjas. Antes de su hora, cada dato se muestra como «—». La humedad y el viento se ven todo el día.
      - **Solo hoy** (`mundo/clima`, regla 17): nunca el tiempo de mañana, el tipo de año ni las tormentas que quedan. Sin aviso ni marca en el mundo: es una consulta.

**C. Herramienta de terreno** (reglas de construcción: `mundo/terraformacion`)

17. **Subherramientas:** nivelar (allanar), excavar, rellenar (elevar), plano inclinado, terraza y muro (`mundo/terraformacion`, regla 1; B: world-generation, "Terraformación"; elección del usuario, 2026-11-22). En la herramienta de terreno el clic siempre dibuja, también sobre un camino o un encargo existente.
18. **Forma.**
    - Nivelar, excavar, rellenar y plano inclinado se dibujan en modo área (un polígono por clics, o un rectángulo arrastrando) o en modo lineal (una polilínea con ancho entre `ancho_trazo_min_m` y `ancho_trazo_max_m`).
    - Terraza se dibuja en modo área. Muro se dibuja en modo lineal.
    - **Borde:** en modo área, el jugador elige si el borde del encargo lleva talud o muro (madera o piedra) (`mundo/terraformacion`, reglas 8 y 9). No es lo mismo que los bordes inicial y final del plano inclinado (regla 20).
    - O pasa a la siguiente forma que admite la subherramienta (polígono → rectángulo → lineal → polígono) y U alterna talud y muro. Las dos actúan solo sin un trazo en curso y el valor actual se ve en la barra de opciones (revisión del 2026-11-22, tercera).
    - Mientras se dibuja, el área o la polilínea se cierra o se prolonga hasta el punto bajo el cursor (área fantasma).
19. **Altura objetivo.**
    - En modo área, una cota única. Se toma con el cuentagotas y se ajusta escribiéndola o a pasos de `paso_altura_m`. El cuentagotas sobre un muro toma la cota de su coronación (la más alta de la celda), para que un relleno quede a ras de ella y salga una terraza (D102, decisión del usuario, 2026-12-14; `mundo/terraformacion`, regla 1).
    - En modo lineal, por defecto, una profundidad o altura relativa al terreno del primer vértice y una pendiente de fondo desde él, para que una zanja pueda bajar por la ladera. Como opción, una cota escrita en cada vértice. El ancho del trazo es el del fondo; los taludes quedan fuera, en la huella (regla 22b). Donde el fondo queda por encima del terreno, ese tramo no se excava y lleva el aviso "tramo sin excavar" (elección del usuario, 2026-11-22).
    - Se muestra como cota absoluta y como diferencia con el terreno: la mínima y la máxima dentro del área.
    - Lo que cambia cada subherramienta lo define `mundo/terraformacion` (regla 1 y F1).
20. **Plano inclinado** (elección del usuario, 2026-11-22).
    - En modo área, la entrada es: el área; el borde inicial (un segmento, dos clics); su cota; el borde final; su cota. El campo de altura apunta en cada momento al borde que se está definiendo. Mientras falte un paso, el plano no es construible ("plano inclinado sin terminar").
    - Las rectas de los dos bordes no pueden cortarse dentro del área ni a menos de `separacion_bordes_min_m` de ella, y el segmento del borde final queda entero del lado positivo de la recta inicial (s_ini > 0) y el del borde inicial, entero del lado positivo de la recta final (s_fin > 0) (revisión del 2026-11-22, tercera; redacción corregida en la revisión del 2026-11-25). El área sí puede pasar por detrás de un borde: allí la cota es la de ese borde (F1). Si no, el segundo borde se rechaza con su motivo (`bordes_se_cortan`).
    - En modo lineal, los bordes son el principio y el final de la polilínea, cada uno con su cota. La polilínea no se cruza consigo misma. Cada punto toma la posición del punto más cercano del eje y, si hay varios a la misma distancia (en el interior de un quiebro), la menor (F1).
    - La altura objetivo de cada punto sale de la F1. Más allá de cada borde, la cota es la de ese borde.
    - Se ve su pendiente máxima real. Si la superficie de tierra queda más empinada que `angulo_talud_max_grados` de su sustrato, esa parte no es construible (`mundo/terraformacion`, regla 8).
21. **Terraza** (elección del usuario, 2026-11-22).
    - Sobre una ladera, el jugador dibuja el área y elige la altura de escalón (o el número de escalones) y el borde: muro (madera o piedra) o talud.
    - Un **escalón** es un salto de altura con la plataforma que queda encima. La altura de escalón va de `altura_escalon_min_m` a `altura_escalon_max_m` y, con muro, nunca pasa de `altura_muro_max_m` del material. Con "número de escalones", la altura resultante (desnivel ÷ número) se valida igual.
    - **Desnivel del área:** la cota más alta del terreno dentro del área menos la más baja (revisión del 2026-11-22, tercera).
    - **Generación** (revisión del 2026-11-22, tercera, para que no sea circular): las cotas de los escalones son `c_k = c_0 + k × h`, con h la altura de escalón y `c_0` entre la cota más baja del área y esa cota menos h. Entre esos valores, la consulta elige el `c_0` que equilibra mejor el corte y el relleno de tierra (sin contar la roca, que no rellena: `mundo/terraformacion`, regla 7), con muestreo a la resolución de la rejilla del terreno; si dos empatan, el más bajo. Los bordes de los escalones siguen las curvas de nivel `c_k` del terreno dentro del área, suavizadas (→ ADR). Si una curva de nivel deja varias piezas separadas, cada pieza es un escalón aparte. El escalón más alto puede ser parcial; si su resto es menor que `altura_escalon_min_m`, no hay escalón parcial y el resto queda en el terreno natural. El cálculo lo hace la consulta de la simulación y el comando lleva su resultado literal (regla 4).
    - Hace falta al menos un escalón completo: si el desnivel del área es menor que la altura de escalón, el plano no es construible, con el motivo "no hay desnivel para escalones".
    - **Ancho llano útil** de un escalón: la menor anchura horizontal de su plataforma, medida perpendicular al borde, después de quitar su talud o su muro. La plataforma de un escalón cuyo ancho llano útil sea menor que `ancho_llano_min_m` lleva el aviso `ancho_llano` ("escalón estrecho"), con su ancho, y se puede confirmar (decisión del usuario, 2026-11-25: pasa de prohibición a aviso). La terraza se puede hacer en cualquier sitio, también si su huella toca un cauce o una rambla: es orografía (`mundo/terraformacion`, regla 11).
    - La herramienta genera los encargos de allanar, elevar y muro (`mundo/terraformacion`, regla 10) como un **lote**: entre ellos no hay solape, el muro de cada escalón va antes que el corte y el relleno de al lado (`mundo/terraformacion`, regla 9), y se cancelan juntos. La **huella del lote** es la unión de las huellas de sus encargos, y con ella se valida todo lo de la regla 22b. El lote ha empezado cuando ha empezado cualquiera de sus encargos (regla 6). La vista previa muestra cada escalón, su borde y su ancho llano útil.
    - En la interfaz el lote es una unidad: generarlo es un solo paso de deshacer, Ctrl+clic sobre cualquiera de sus encargos selecciona el lote entero ("terraza de N escalones"), y cada escalón con problemas cuenta como una parte en el contador y en "siguiente problema".
22. **Respetar caminos.**
    - Viene activada siempre al abrir la herramienta (elección del usuario, 2026-11-22). Los caminos, también los que están en obra, hacen de borde duro (`logistica/caminos`, regla 12; `mundo/terraformacion`, regla 11).
    - Si un camino atraviesa el área, la obra se hace a los dos lados, cada uno con su talud o muro contra el camino (elección del usuario, 2026-11-22). Solo queda excluida la franja del camino, que se raya como "excluida".
    - Si un talud no cabe entre la obra y el camino, esa parte no es construible.
    - Al desactivarla, el plano raya las partes de camino que se perderían y dice cuántos metros son, con lo que cae por consecuencia (`logistica/caminos`, regla 12): las pasarelas pisadas enteras, los restos más cortos que `separacion_nodos_min_m` y los nodos de unión. Al confirmar, se pide una confirmación aparte que lo desglosa: "se perderán N m de camino, K pasarelas y J nodos de unión; se recuperan M m³ de madera de las pasarelas" (la madera se recupera: `logistica/caminos`, regla 12; decisión del usuario, 2026-11-26).

    **22b. Huella** (elección del usuario, 2026-11-22; revisión del 2026-11-22, tercera). La huella de un encargo es su polígono más los taludes y muros que añade fuera de él. Hacia el terreno libre, los taludes y muros quedan fuera del polígono dibujado. Contra un camino con "respetar caminos" quedan dentro, del lado de la obra (regla 22): no amplían la huella y se descuentan de lo que queda nivelado, y la vista previa lo muestra. Los edificios, el apoyo de los muros y las paredes de roca, el solape, "respetar caminos" y la pérdida de camino se validan con la huella, y con ella se calculan los acopios que la obra vaciará. Terraformación lo recoge en su regla 8.
23. **Muro suelto.**
    - Es un escalón lineal. La entrada es: la línea del muro; la cota de un lado; la cota del otro, o "terreno natural" para el lado que se queda a la altura del terreno. El campo de altura apunta al lado que se está definiendo.
    - Genera en un mismo encargo el muro y el corte o el relleno de sus dos lados (`mundo/terraformacion`, reglas 1 y 9). Cada lado ocupa la mitad del ancho del trazo, y su borde exterior lleva talud hasta el terreno, que forma parte de la huella (regla 22b; elección del usuario, 2026-11-22).
    - Si el desnivel supera `altura_muro_max_m` del material, el plano añade el talud encima y lo muestra (`mundo/terraformacion`, casos límite).
    - **Demoler un muro** (decisión del usuario, 2026-11-25).
      - Desde la ficha de un muro terminado (con clic sin herramienta, o con Ctrl+clic en la herramienta de terreno), la acción "demoler muro" añade al plano de terreno el encargo de demolerlo (`mundo/terraformacion`, regla 9).
      - El encargo abarca el muro entero o los segmentos contiguos que se elijan.
      - El plano muestra su trabajo, el material que vuelve al acopio y el talud que sustituye al muro donde este contiene un desnivel.
      - Se valida, se confirma y se cancela como cualquier encargo.
      - Con otro muro apilado encima, los segmentos que lo sostienen no se pueden elegir (`muro_con_carga`).
    - **Muro libre** (D87, D93, D95 y D97, decisiones del usuario, 2026-12-14; `mundo/terraformacion`, regla 9a).
      - La subherramienta muro tiene la opción «tipo»: **con desnivel** (el escalón lineal de arriba, que pide las cotas de los dos lados) o **libre**. [PREGUNTA: aplicada la recomendada]
      - Libre pide solo la línea, el material, la altura del muro y la coronación: **sigue el terreno** (marcada al empezar) o **plana por arriba**. No pide cotas de los lados ni genera cortes ni rellenos. La altura es siempre la pedida, aunque un lado ya tenga tierra más alta (D97).
      - La vista previa dibuja el muro con su coronación y su coste. No hay lado que sujeta que elegir ni que mostrar: sujeta los dos (D95).
    - **Pipeta de cota objetivo** (D99 a D101, decisiones del usuario, 2026-12-14; `mundo/terraformacion`, regla 9a).
      - Con el tipo libre, el cuentagotas (P o Mayús+P, regla 2c) toma la cota de un punto del mapa (sobre un muro, su coronación) y la pone como coronación de todo el muro: la coronación pasa a **plana por arriba** con esa cota.
      - El campo de altura muestra la cota de la coronación y la altura sobre la base más alta de la línea; escribir una cambia la otra. La pipeta y la altura escrita son dos maneras de fijar lo mismo; «sigue el terreno» solo admite altura (D105).
      - La vista previa no dibuja segmento donde el suelo ya está a la cota o por encima (D101), y marca como no construible, sobre la forma dibujada y sin casillas, la zona donde el muro pasaría del máximo de su material (`muro_demasiado_alto`, D100).
      - El tipo «con desnivel» no usa esta pipeta: sus dos lados se toman con el cuentagotas como cualquier altura (regla 19).
      - Para hacer una terraza: muro libre con la pipeta y, después, rellenar una cara con el cuentagotas sobre el muro (regla 19, D102).
    - **Esquinas** (D98 y D106). Dos muros de encargos distintos comparten una celda si forman ángulo en L o en T (la celda es extremo de al menos una de las dos líneas); la vista previa lo admite y la ficha de esa celda lista los dos muros. Un cruce o dos muros paralelos dan `celda_con_muro`.
    - **Editar un muro** (D82, D85, D86, D89 y D96, decisiones del usuario, 2026-12-14; `mundo/terraformacion`, regla 9b).
      - Desde la ficha de un muro terminado, junto a «demoler muro»: **subir**, **bajar**, **recortar** y **ampliar**. Añaden al plano de terreno un encargo sobre el muro entero o sobre segmentos contiguos; ampliar se dibuja prolongando la línea desde un extremo, donde **puede torcer** (un tramo recto en la dirección que se dibuje, D107), o desde el borde de un hueco interior, siguiendo la línea. [PREGUNTA: aplicada la recomendada: en la ficha, sin subherramienta nueva]
      - Subir y bajar piden **cuánto** subir o bajar (± m, no la altura final): todos los segmentos elegidos cambian lo mismo (D96 y D108). Si alguno pasara del máximo o llegara a 0, el plano no es construible, con `muro_demasiado_alto` o `muro_demasiado_bajo` y el segmento marcado; para quitarlo del todo se demuele.
      - El plano muestra solo lo que cambia: el material y el trabajo añadidos, o el material que vuelve al acopio más cercano y el talud que sustituye a la parte quitada.
      - Al cancelar, lo ya hecho se queda y el material sin usar vuelve como en cualquier cancelación (`mundo/terraformacion`, regla 12). Los muros ya levantados no se retiran nunca solos (D92).
    - **Apilar** (D82 a D84 y D95; `mundo/terraformacion`, regla 9c).
      - Desde la ficha de un muro terminado, **apilar encima**: se elige material y altura sobre segmentos contiguos del de abajo que no tengan otro muro encima; es un encargo propio y sigue la coronación del de abajo. Sobre segmentos que ya tienen otro encima se apila desde la ficha del de arriba. [PREGUNTA: aplicada la recomendada]
      - Dibujar un muro nuevo sobre las celdas de otro no apila: no es construible (`celda_con_muro`) y el motivo remite a editar o apilar desde su ficha.
      - La ficha de una celda con pila lista sus muros de abajo arriba y deja elegir cuál consultar. [PREGUNTA: aplicada la recomendada]
24. **Acopios.**
    - La acción "colocar acopio" pone un acopio a mano; el plano muestra su coste de preparación (`horas_preparar_acopio`, `mundo/terraformacion`, regla 5).
    - **Acopio sobre un camino.** Se puede colocar un acopio sobre un camino. Sus celdas no se pueden recorrer mientras guarde algo, y el plano lo avisa (`acopio_corta_camino`, regla 3). Fuera de un camino también corta el paso, sin aviso: se ve en el mundo (`logistica/caminos`, regla 8).
    - **Acopio pisado por una obra.** Un encargo cuya huella pisa un acopio lo vacía antes de cambiar esas celdas (`mundo/terraformacion`, regla 5). El plano marca el acopio, y el resumen dice lo que se llevará y adónde (regla 5).
    - Desde la ficha de un acopio, las acciones "vaciar acopio" (su contenido libre se lleva a los demás por cercanía, con su transporte) y "retirar acopio" (solo vacío y sin reservas; si no, desactivada con el motivo) (`mundo/terraformacion`, regla 5; verificación del 2026-11-23).
    - El plano señala a qué acopio irá el excedente. Si no hay ninguno, muestra dónde se creará el automático (`mundo/terraformacion`, casos límite).
25. **Avisos y problemas del plano:** los de la tabla de la regla 3 (solape, bajo un edificio, muro o pared de roca sin apoyo, tramos bajo el agua, conexión con agua visible hoy, muro demasiado alto, tierra que falta, escalón estrecho, acopio que corta un camino), cada uno con su clase. Cortar o rellenar un cauce no lleva aviso: es orografía (`mundo/terraformacion`, regla 11) y lo que haga el agua se ve en el mundo.
26. **Encargos confirmados.** No se editan; se cancelan (`mundo/terraformacion`, regla 12). Con la herramienta de terreno, Ctrl+clic sobre un encargo lo selecciona y abre su ficha; sin herramienta, se selecciona con un clic. La ficha muestra el progreso por tramos, los estados "esperando tierra", "esperando material", "bajo agua", "cerrando" y "bloqueado" (con su motivo y la obra que lo impide), los bordes que quedaron como escalón abierto (`mundo/terraformacion`, reglas 12, 14 y 15) y el botón de cancelar (regla 6). Cuando el encargo ya está Cancelado, sus escalones abiertos se consultan con "consultar un sitio" (regla 16).

### Estados y transiciones

Estados de cada herramienta (cada una tiene los suyos y su propio plano; en caminos, el plano lo comparten sus tres subherramientas):

| Estado | Pasa a | Cuándo |
|---|---|---|
| Sin plano | Dibujando | Colocar punto, armar un trazo libre o un rectángulo, o marcar el primer punto de sendero |
| Dibujando (sendero) | Plano | Marcar el segundo punto de sendero: el trazo propuesto entra en el plano (regla 14) |
| Dibujando | Dibujando | Colocar punto; "volver" (Esc) o deshacer con más de un punto en el trazo |
| Dibujando | Plano | "Terminar trazo" con un trazo válido; o el trazo queda vacío ("volver", deshacer o un trazo de un solo punto o un área menor que `area_min_m2` al terminar) y hay otros trazos |
| Dibujando | Sin plano | El trazo queda vacío y no hay otros trazos |
| Sin plano | Plano | Vuelve un plano de esta herramienta retirado de la cola o rechazado al aplicarse (regla 8) |
| Plano, Dibujando o Seleccionando | El mismo | Vuelve un plano de esta herramienta retirado o rechazado: se añade como trazos nuevos, sin interrumpir el trazo en curso ni soltar la selección (regla 8; decisión del usuario, 2026-11-25) |
| Plano | Dibujando | Colocar punto (trazo nuevo, o prolongar un extremo: regla 11) |
| Sin plano, Plano o Dibujando | Seleccionando | En Editar, clic sobre algo (regla 15); en Trazar, Ctrl+clic sobre un nodo; en terreno, Ctrl+clic sobre un encargo o un lote, o selección de un borde u objetivo. Con un trazo en curso, el trazo se conserva |
| Seleccionando | Seleccionando | Clic sobre otra cosa en Editar; Ctrl+clic sobre otro nodo o encargo |
| Seleccionando | Moviendo | En Editar, arrastre desde un nodo (también desde Sin plano o Plano, que selecciona y mueve a la vez) o M con un nodo seleccionado |
| Moviendo | Seleccionando | Se suelta el botón o el clic de M lo deja: el movimiento (y la reunión o unión, si la hay) entra en el plano y el nodo sigue seleccionado; o Esc: el nodo vuelve a su sitio; o se rechaza con su motivo |
| Seleccionando | Seleccionando | Añade, borra, divide o cambia algo: la edición entra en el plano |
| Seleccionando | El estado de debajo (Sin plano, Plano o Dibujando) | "Volver" suelta la selección (regla 2b, paso 2); clic en vacío en Editar; colocar punto en Trazar (suelta el nodo y sigue el trazo) |
| Cualquiera menos Moviendo | Armado (sobre el mismo estado) | P o Mayús+P, M, primer clic de la alternativa a arrastrar, primer punto de una curva de tres puntos, un paso del plano inclinado o del muro (regla 2c) |
| Armado | El estado de debajo | El clic que completa el gesto (lo aplica) o "volver" (lo cancela, regla 2b, paso 1) |
| Plano, Dibujando o Seleccionando | Confirmando | Confirmar: termina el trazo en curso, toma la instantánea y espera su validación (regla 4) |
| Confirmando | Sin plano | Sin nada no construible y sin diferencias con lo visto |
| Confirmando | Plano | Con problemas, con diferencias o con la consulta fallida: no se envía y la vista va al problema o marca la diferencia |
| Cualquiera con plano | Sin plano | Descartar, aceptado en su confirmación (regla 7) |
| Cualquiera | Fuera de la herramienta | "Volver" con Esc sin nada más que hacer (regla 2b, paso 4); el plano se conserva |

Cambiar de herramienta o salir de ella no cambia el plano de ninguna de las herramientas de trazado (regla 7). Cambiar de subherramienta suelta la selección y cancela el gesto en curso o armado; el plano no cambia y el trazo en curso se termina como con "terminar trazo".

**Plano confirmado** (lo guarda la simulación; la herramienta solo lo muestra):

| Estado | Pasa a | Cuándo |
|---|---|---|
| En cola | Confirmado sin empezar | Su orden se aplica en el primer paso tras reanudar (`partida/tiempo`, reglas 8 y 10) |
| En cola | (plano sin confirmar) | Se retira, o se rechaza al aplicarse: pasa a ser el plano de su herramienta o, si ya tiene uno, se le añade como trazos nuevos (regla 8) |
| Confirmado sin empezar | Cancelado | "Cancelar último plano confirmado", cancelar desde su ficha o editarlo (`logistica/caminos`, regla 11): no deja nada |
| Confirmado sin empezar | Empezado | Primer efecto irreversible (regla 6) |
| Confirmado sin empezar o Empezado («En obra» en caminos) | Bloqueado | Deja de ser construible por una causa de otro sistema: una obra ajena que cambió celdas de su encargo, el resto de un camino partido que no es construible, una pasarela sin empezar cuyo tablero una obra ajena deja cortando el terreno o a la que deja un pilar sin apoyo o más alto que `altura_pilar_max_m` (Bloqueado del tramo, `logistica/caminos`, regla 9) o, en un encargo de terreno, un mod (casos límite; `logistica/caminos`, regla 12; `mundo/terraformacion`, estados); lleva su marca y su aviso la primera vez (`mundo/terraformacion`, regla 15) |
| Bloqueado | El estado del que venía | Se vuelve a validar cada vez que termina o se cancela un encargo con huella en sus celdas, y vuelve a ser construible |
| Bloqueado | Cancelado o Cerrando | Cancelar desde su ficha o editarlo (`logistica/caminos`, regla 11): sin empezar, no deja nada; empezado, pasa por Cerrando con sus cierres (`mundo/terraformacion`, estados y regla 12) |
| Empezado | Cerrando | Cancelar desde su ficha: lo hecho se queda y se cierran los bordes (`mundo/terraformacion`, regla 12) |
| Cerrando | Cancelado | Terminan o se abandonan sus cierres; lo que no se pudo cerrar queda como escalón abierto |
| Empezado | Construido | Obras lo termina (el nombre es el de `logistica/caminos`; unificado el 2026-11-25, decisión del usuario) |
| Construido | Cortado | Pasarela: el agua pasa de su umbral; lleva la marca de Cortado (`logistica/caminos`, requisitos visuales) |
| Cortado | Construido | El agua baja `histeresis_agua_m` por debajo del umbral |
| Construido o Cortado | En reemplazo | Se confirma una edición que lo cambia. Se sigue recorriendo como construido: el tramo actual se dibuja como siempre y encima va la obra nueva, translúcida, con doble contorno, el icono de reemplazo (dos flechas en círculo) y la etiqueta «en reemplazo · sigue abierto» |
| En reemplazo | Sustituido | La obra nueva sustituye su superficie |
| En reemplazo | Construido o Cortado | Se cancela la obra nueva antes de sustituir la superficie (decisión del usuario, 2026-11-25): sin empezar, con "Cancelar último plano confirmado" o desde su ficha; empezada, solo desde su ficha, y su encargo pasa por Cerrando (regla 6). Lo que esa obra ya hizo se queda. Una pasarela vuelve a Cortado si en ese momento estaba cortada (`logistica/caminos`, estados) |
| En reemplazo | En reemplazo, con la obra Bloqueada | La obra nueva deja de ser construible: lleva la marca de Bloqueado con su motivo (Requisitos visuales). El tramo actual no se raya, porque se sigue recorriendo |
| Cualquiera menos En cola, Cancelado, Cerrando, Desmantelado, Partido, Sustituido o En reemplazo | Partido | Una obra ajena sin "respetar caminos" pisa una parte: el hueco lleva rayado de borrado e icono de tijera y cada resto acaba en la marca de nodo suelto, que se ven solo con una herramienta de trazado abierta o mientras la obra que lo partió está en ejecución («Cómo se ven reemplazo, partido e islas»); su ficha enlaza a la obra que lo partió. Se avisa (`logistica/caminos`, reglas 12 y 16) |
| En reemplazo | Partido | Lo mismo; cada resto sigue En reemplazo con su parte de la obra nueva (`logistica/caminos`, estados) |
| Construido, Cortado o En reemplazo | Desmantelado | El jugador elimina un tramo que no es pasarela. Si estaba En reemplazo, su obra nueva se cancela |
| Construido, Cortado o En reemplazo | Desmantelando | El jugador elimina una pasarela terminada: se encarga su desmantelamiento, que cuesta trabajo (`logistica/caminos`, regla 11 y F5; decisión del usuario, 2026-11-26). Si estaba En reemplazo, su obra nueva se cancela. La pasarela se sigue dibujando y recorriendo como construida y encima lleva la marca de obra «desmantelando» (Requisitos visuales) |
| Desmantelando | Desmantelado | Termina el desmantelamiento: la pasarela desaparece de una vez, con su marca, y su madera nace como recuperada (`logistica/caminos`, regla 11) |

Una pasarela no termina con el agua por encima de su umbral: con agua donde hay que trabajar, su obra espera bajo agua y, si el agua sube después de terminar, pasa de Construido a Cortado (`logistica/caminos`, estados). La espera **bajo agua** de una obra de camino o de terreno no es un estado del plano confirmado: es una obra Empezada o Confirmada sin empezar que está parada (`logistica/caminos`, regla 6; `mundo/terraformacion`, reglas 14 y 15). Se ve en el mundo como obra parada, con su marca de obra, y en la ficha ("bajo agua"); no hay aviso previo al trazar ni al confirmar, y el aviso de la colonia solo llega si la espera se alarga (`dias_atasco_aviso`, `mundo/terraformacion`, regla 15).

Una pasarela **Desmantelando** se sigue recorriendo hasta que termina el desmantelamiento, igual que al construirla, que se abre de una vez (decisión del usuario, 2026-11-26): mientras tanto se corta y se reabre con el agua sin salir de ese estado, con la marca de Cortado además de la de «desmantelando», y si una obra ajena la parte, pasa a Partido como cualquier pasarela (`logistica/caminos`, estados). Si un desmantelamiento se puede cancelar, y desde dónde, depende de una pregunta abierta de `logistica/caminos` (regla 11).

**Cómo se ven reemplazo, partido e islas** (opción A del ux-designer, elegida por el usuario el 2026-11-25). Todo se ve en el mundo y la ficha solo lo confirma (principio transversal). Las marcas se distinguen sin color: doble contorno, rayado de borrado, contorno discontinuo e iconos con texto. A distancia se cambian por contorno grueso más icono.
- **Las marcas son de la obra, no del mundo** (criterio del usuario, 2026-11-25; cierra la pregunta 4). Las de reemplazo, partido y nodo suelto se ven solo mientras el jugador tiene abierta una herramienta de trazado (caminos o terreno) o mientras la obra que las causa está en ejecución. Sin herramienta y sin esa obra, queda lo que hay en el mundo: el camino que sigue, el terreno que dejó la obra y el resto del camino partido, sin marcas persistentes. La ficha y "consultar un sitio" siguen diciendo el estado (Partido, nodo suelto) a quien la abre.
- La superposición entera de la obra nueva de un reemplazo se ve con la herramienta de caminos abierta; fuera de ella, mientras la obra nueva está en ejecución, solo el icono de reemplazo.
- El hueco de un Partido (rayado de borrado e icono de tijera) y la marca de nodo suelto de cada resto se ven con una herramienta de trazado abierta, o sin ella mientras la obra que lo partió está en ejecución. Al terminar o cancelarse esa obra, sin herramienta, dejan de verse. Con la herramienta abierta se siguen viendo mientras el resto siga suelto, para poder reunirlo (regla 15).
- **Islas y destinos inalcanzables:** sus marcas las dibuja `interfaz/avisos` (decisión del usuario, 2026-11-25), no esta herramienta: contorno grueso discontinuo con «isla · N atrapados», icono «atrapado» en los colonos y marca «nadie llega» sobre el destino. El aviso de isla lleva la vista a la obra que la causó. Una isla que crea el agua no lleva contorno de isla: solo la marca de Cortado (`logistica/caminos`, regla 8).

### Interacción con otros sistemas

| Sistema | Entra a la herramienta | Sale de la herramienta | Dueño |
|---|---|---|---|
| logistica/caminos | Validación del plano, ajustes, costes, red y estados, uso (senderos) | Comandos: plano, edición, cancelar | Caminos: las reglas. Herramienta: cómo se muestran |
| mundo/terraformacion | Validación, balance, coste, avisos, estados de tramos | Comandos: encargo, lote de terraza, acopio, cancelar | Terraformación |
| agua/hidrologia | Profundidad del agua de hoy y cota de su superficie (solo como dato y para las notas de agua de hoy); no lee el mapa estático del agua: no detecta cruces (regla 13). La herramienta no trata ninguna masa de agua como entidad: lee agua por celda | — | Hidrología |
| construccion/obras | Si un plano ha empezado; aceptación o rechazo de una cancelación | — | Obras |
| interfaz/camara-y-controles | Teclas de cada acción y su resolución por contexto; punto del suelo bajo el cursor; proyección a pantalla; llevar la vista a un punto | Lista de acciones con su contexto y su condición; peticiones de llevar la vista | Cámara y controles: la asignación. Herramienta: sus acciones |
| interfaz/capas-de-informacion | Las capas del catálogo bajo la herramienta (sin capa de pendiente propia; `interfaz/capas-de-informacion`, regla 6, decisión del usuario 2026-11-30); la herramienta de acequias de campo muestra además `alcance_humedad_lateral_m` (`agua/riego`, regla 9) | — | Capas |

La herramienta es presentación: lee el estado y envía comandos. La validación y los costes de la vista previa los calcula la simulación con las reglas de caminos y terraformación, sin duplicarlas (→ ADR: consulta sin cambiar el estado).

### Extensión: canales, zonas y edificios (orden 25)
Diseñada en `extension.md` (esta misma carpeta; cambio admin 2026-11-30): herramientas de acequias, zonas y edificios, con sus reglas 27 a 46 y sus pruebas en `pruebas-extension.md`. Esta base no repite nada de ella.

## Fórmulas

Las reglas numéricas de construcción son de `logistica/caminos` (F2–F5) y `mundo/terraformacion` (F1–F5) y se citan, no se repiten. Aquí solo están los cálculos propios de la herramienta.

### F1. Altura objetivo de un plano inclinado

La fórmula h(p) se define como:

`h(p) = h_inicio + (h_fin − h_inicio) × t(p)`

- En modo área: `t(p) = 0` si `s_ini(p) ≤ 0`; `t(p) = 1` si `s_fin(p) ≤ 0`; si no, `t(p) = s_ini(p) / (s_ini(p) + s_fin(p))`. La regla 20 garantiza que dentro del área nunca son negativas las dos a la vez ni se acerca a 0 su suma.
- En modo lineal: `t(p) = clamp(s(p) / L, 0, 1)`, con s(p) la posición a lo largo del eje del punto del eje más cercano a p (si hay varios, el de menor s).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| h_inicio, h_fin | float | — | m | calculado | Cotas de los bordes inicial y final (cuentagotas o escritas) |
| s_ini(p) | float | — | m | calculado | Distancia en planta de p a la recta del borde inicial, positiva en el semiplano que contiene el segmento del borde final |
| s_fin(p) | float | — | m | calculado | Distancia en planta de p a la recta del borde final, positiva en el semiplano que contiene el segmento del borde inicial |
| s(p), L | float | 0–L; L ≥ `separacion_bordes_min_m` | m | calculado | Modo lineal: posición de p proyectada sobre el eje de la polilínea, medida a lo largo del eje desde el principio, y longitud del eje |
| separación de los bordes | float | ≥ `separacion_bordes_min_m` | m | calculado | Distancia mínima entre los dos segmentos de borde, que la herramienta exige al colocar el segundo |

**Rango de salida:** entre h_inicio y h_fin, sin extrapolar: fuera de la franja entre los bordes, la cota es la del borde más cercano en ese sentido. Las rectas de los bordes no se cortan dentro del área ni cerca de ella (regla 20), así que dentro de la franja `s_ini + s_fin` queda lejos de 0 y la pendiente está acotada. Con bordes no paralelos la superficie no es plana y la pendiente varía; la que se muestra y se valida es la máxima real, muestreada a la resolución de la rejilla del terreno.
**Ejemplo:** bordes paralelos de 120 m a 123 m a 30 m de distancia: a 10 m del inicio, s_ini = 10 y s_fin = 20, así que h = 121 m; la pendiente es atan(3/30) = 5,7° (10 %). A 5 m por detrás del borde inicial, h = 120 m.

La pendiente se muestra en grados y en porcentaje: `pendiente_% = 100 × tan(pendiente_grados)` (conversión matemática, constante universal). Por encima de 85° solo se muestra en grados.

### F2. Altura propuesta de una pasarela

La fórmula altura_propuesta se define como:

`altura_propuesta = margen_propuesta_pasarela_m + exceso_terreno_max`

La propuesta es una sola altura, la misma sobre el terreno de cada extremo (`logistica/caminos`, regla 9: la misma en los dos salvo que el jugador las separe), así que el tablero propuesto es paralelo a la recta entre los terrenos de los extremos. Sale de lo que el jugador ve hoy: el terreno de los extremos y el que queda bajo el tablero (criterio del usuario, 2026-11-25). No se mide contra el nivel de crecida ordinaria ni contra el agua de hoy, y no da avisos de margen. El margen es solo el punto de partida de la propuesta, no una condición: no hay holgura mínima (decisión del usuario, 2026-11-26, al quitar caminos `altura_pasarela_min_m`). El jugador cambia la altura de los dos extremos o de cada uno si quiere (regla 13).

**Variables:**
| Variable | Tipo | Rango | Unidad | Origen | Descripción |
|----------|------|-------|--------|--------|-------------|
| margen_propuesta_pasarela_m | float | 0–2 | m | data/ | Altura de la propuesta sobre el terreno de los extremos y sobre el terreno más alto bajo el tablero (Parámetros) |
| recta_terreno(x) | float | — | m | calculado | Cota de la recta entre los terrenos de los dos extremos en el punto x del eje |
| exceso_terreno_max | float | ≥ 0 | m | calculado | Lo que más sube el terreno bajo el tablero por encima de recta_terreno, entre los extremos: `max(0, max_x (terreno(x) − recta_terreno(x)))`, muestreado a la resolución de la rejilla del terreno. Una loma entre los extremos lo hace positivo |
| altura | float | 0–`altura_pilar_max_m` | m | calculado | La propuesta o la que elija el jugador, en cada extremo |
| altura_pilar_max_m | float | — | m | data/ | Altura máxima de un pilar, de `logistica/caminos` |

**Rango de salida:** desde `margen_propuesta_pasarela_m`, sin tope propio. La propuesta se valida como cualquier pasarela (regla 3): si algún pilar pasa de `altura_pilar_max_m` (un barranco hondo o una loma alta), no es construible con `altura_pilar`; si la pendiente del tablero pasa de la del camino de tierra, con `pendiente_tablero`. Sin avisos: la altura del tablero sobre el agua de hoy se muestra como dato (regla 13).

El tablero propuesto queda por encima de los dos extremos, así que cada acceso sube con un relleno hasta él: su coste se muestra con la pasarela (`logistica/caminos`, regla 9). Las comparaciones se hacen con `tolerancia_geometrica_m`.
**Ejemplo:** con `margen_propuesta_pasarela_m` = 0,5, el lecho a 99,0, las dos orillas a 99,5 y 0,3 m de agua hoy (cota 99,3, bajo las orillas): 0,5 m (tablero horizontal a 100,0, 0,7 m sobre el agua de hoy, que el cruce muestra como dato). Con 0,1 m o 0,4 m de agua, la misma propuesta. En una rambla seca de 12 m con una orilla a 1 m y la otra a 3 m sobre el lecho, 0,5 m sobre cada orilla: el tablero va de 1,5 a 3,5 m sobre el lecho, con 9,46°. Con dos orillas a 100,00 y una loma entre los extremos a 103,50, 4,00 m (tablero a 104,00); con la loma a 103,80, 4,30 m. En un barranco con las orillas a 100,00 y el fondo a 91,50, 0,5 m y no construible: un pilar sobre el fondo mediría 9,00 m (`altura_pilar_max_m` = 8).

## Casos límite

- **Si se termina un trazo con un solo punto, o un área con superficie menor que `area_min_m2`:** ese trazo se descarta sin preguntar.
- **Si no hay punto bajo el cursor** (fuera del mapa, cielo o ángulo rasante; `interfaz/camara-y-controles`, regla 10): no se coloca punto y el cursor lo indica con forma, no solo con color.
- **Si un clic se rechaza** (a menos de `separacion_nodos_min_m` del último nodo, segundo borde a menos de `separacion_bordes_min_m` o que corta al primero, fuera de un sendero en Sendero, Ctrl+clic sin objetivo, destino de reunir que no es suelto, unión pedida desde demasiado lejos, acopio en un sitio no permitido): no se coloca nada y un mensaje breve dice por qué.
- **Si el estado cambia mientras se dibuja** (sube el agua, termina otra obra o aparece un sendero): la vista previa se recalcula con el estado actual. Lo construido y las obras pueden cambiar la validez; el agua solo cambia los datos del cruce y las notas de agua de hoy, nunca la clase de una parte (regla 3, «Se valida la física»). Al confirmar se revalida (regla 4).
- **Si un plano confirmado deja de ser construible antes de empezar** (por ejemplo, otra obra cambia el terreno): pasa a Bloqueado (tabla "Plano confirmado"; lo deciden caminos y terraformación, y `construccion/obras` lo ejecuta). La herramienta lo muestra con su marca y en la ficha del plano. El agua del momento nunca lo deja Bloqueado: con agua, la obra espera bajo agua.
- **Si el jugador cancela justo cuando el plano acaba de empezar:** la simulación rechaza la cancelación y la herramienta muestra su motivo: "ya ha empezado: cancélalo desde su ficha; lo hecho se queda".
- **Si un plano de caminos y uno de terreno sin confirmar se solapan:** cada uno se valida contra lo confirmado, no contra el otro plano. El conflicto aparece al confirmar el segundo: su revalidación (regla 4) lo encuentra, con las reglas de solape de cada especificación.
- **Si se hace clic sobre un camino y un encargo a la vez:** en Editar se selecciona el camino; en la herramienta de terreno el clic dibuja y Ctrl+clic selecciona el encargo.
- **Si el cuentagotas toma la altura de un punto con agua** (profundidad de al menos `profundidad_visible_min_m` de hidrología): por defecto toma la del lecho y muestra también la de la superficie. Con el modificador de superficie toma la de la superficie, etiquetada "superficie del agua, hoy".
- **Si el cuentagotas toma la altura sobre un acopio o sobre un encargo pendiente:** toma la del terreno actual de debajo, porque el acopio no es terreno y el encargo aún no está hecho (`mundo/terraformacion`, casos límite).
- **Si el cuentagotas toma la altura sobre un muro terminado:** toma la cota de su coronación (en una pila o una esquina, la más alta de la celda), no la del suelo a su pie (D102). Sobre el muro de un encargo sin terminar, como sobre cualquier encargo pendiente, el terreno actual.
- **Si con la pipeta de cota el suelo de toda la línea ya está a la cota o por encima:** no hay ningún segmento; el plano no cambia nada (regla 5).
- **Si se escribe una altura muy por encima o por debajo del terreno:** se acepta, porque terraformación no pone límite (`mundo/terraformacion`, regla 11). El coste y los taludes lo hacen evidente. El campo solo rechaza lo que no es un número.
- **Si el trazo libre se cruza consigo mismo:** se crea un nodo X, como con otro camino (`logistica/caminos`, regla 1).
- **Si el último punto de un trazo engancha con su primer nodo:** el trazo cierra un anillo. Un anillo necesita al menos tres nodos.
- **Si los dos puntos de "convertir un sendero" no están unidos por desgaste continuo:** la propuesta sigue el desgaste donde lo hay, une los huecos con tramos rectos y los señala.
- **Si el sendero sigue un cauce o una rambla:** la propuesta es un camino, como cualquier trazo (regla 13); si el jugador quiere una pasarela en esa parte, cambia el tipo del tramo en Editar y se aplican sus límites.
- **Si un plano inclinado tiene los dos bordes a la misma altura:** es válido y equivale a nivelar (si no cambia nada, la regla 5 lo hace no construible, como a cualquier plano).
- **Si no hay madera, piedra o tierra suficiente:** el plano lo avisa, pero no bloquea. Lo que guardan los acopios con agua no cuenta, porque no se puede reservar (`mundo/terraformacion`, regla 5). Es un recurso que puede llegar después, y la espera la gestiona obras.
- **Si se guarda a mano o se sale de la partida con un plano sin confirmar:** se pregunta antes (regla 7). Los planos sin confirmar no se guardan, porque son estado de la interfaz.
- **Si se cambia de herramienta con un plano a medias y se vuelve:** el plano sigue igual, con su historial de pasos.
- **Diferido a `partida/opciones-y-mods`:** cambiar la asignación de teclas a mitad de un trazo. En el MVP no hay reasignación (`interfaz/camara-y-controles`, regla 17); las acciones se resuelven por su nombre en cada entrada.

## Dependencias

**Herramientas de trazado depende de:**

| Sistema | Tipo | Interfaz | Mientras no tenga especificación |
|---|---|---|---|
| logistica/caminos (aprobada) | Fuerte | Reglas y validación del plano, ajustes, costes, red, estados, senderos; recibe los comandos de caminos | — |
| mundo/terraformacion (aprobada) | Fuerte | Validación, balance, coste, avisos y estados de los encargos; recibe los comandos de terreno | — |
| interfaz/camara-y-controles (aprobada) | Fuerte | Asignación y resolución de las acciones por contexto y condición; punto del suelo bajo el cursor; proyección a pantalla; llevar la vista a un punto | — |
| agua/hidrologia (aprobada) | Débil | Profundidad del agua y cota de su superficie (datos de las pasarelas, cuentagotas, notas de agua de hoy) | — |
| construccion/obras | Débil | Si un plano ha empezado (efecto irreversible, regla 6); aceptar o rechazar una cancelación | Modo de validación: se aplica en el paso siguiente y no se cancela (regla 8) |
| interfaz/capas-de-informacion | Débil | Las capas del catálogo bajo la herramienta, sin capa de pendiente | Sin capa: la herramienta muestra solo su propia vista previa |
| interfaz/herramientas-de-trazado/extension.md (aprobada) | Débil | Las herramientas de acequias, zonas y edificios amplían las comunes (reglas 1 a 26 de esta base) y sus notas de hoy entran en la revalidación (regla 4); la columna de una cara con acequia es no construible (regla 3, tabla) | Sin la extensión, solo caminos y terreno |
| interfaz/avisos | Débil | Avisos de Cortado, de camino partido y de tramo o encargo bloqueado (los emiten caminos y terraformación); aviso agrupado de órdenes rechazadas al aplicarse (lo emite `partida/tiempo`); marcas de isla, "atrapado" y destino inalcanzable | — |
| partida/tiempo (aprobada) | Débil | Si el juego está en pausa: se puede trazar y confirmar, y la obra empieza al reanudar; órdenes en cola, retirar y rechazo al aplicarse (regla 8) | — |
| produccion/recursos-y-materiales (borrador) | Débil | Existencias de la colonia por recurso y variante, y lo reservable (su regla 7 y F3), para el resumen del plano (regla 5); IDs y unidades de los materiales (su regla 12) (propagación del 2026-11-26) | — |
| mundo/clima (borrador) | Débil | Foto del microclima del día por celda de microclima de 8 m (ADR-0023 D1) (mínima, máxima, humedad y viento a ras de suelo con su dirección) y condiciones Helada y Calor, para la sección de clima de la ficha de un sitio (regla 16; su regla 17: solo hoy) | Sin clima: la ficha no tiene sección de clima |
| interfaz/ciclo-de-luz (borrador) | Débil | Garantía de noche: la luz, el tono, la niebla y el procesado de pantalla no afectan a las marcas de obra y de plano, que se dibujan sin sombreado; no son críticas y quedan con oclusión (su regla 10; propagación del 2026-11-26, ampliada con la de luz-rev el mismo día) | — |

**Dependen de herramientas de trazado:**
- la extensión (`extension.md`, orden 25): herramientas de acequias, zonas y edificios, que dependen de `agua/obras-hidraulicas`, `produccion/zonas` y `construccion/edificios`;
- `interfaz/ayuda`.

Caminos, terraformación y cámara y controles ya la nombran. Hidrología no la nombra entre sus dependientes: es una dependencia débil de lectura, y se añadirá cuando se toque hidrología.

Caminos (regla 9: uniones sobre pasarelas; regla 11: unión sobre un tramo en obra) y terraformación (regla 8: huella y talud no construible; regla 10: lote de terraza; F5; requisitos de interfaz) recogen lo que esta especificación necesitaba (revisión del 2026-11-22).

**Peticiones a otras especificaciones** (no bloquean esta):
- `agua/hidrologia`: que nombre esta especificación entre quienes leen la profundidad del agua y su superficie. La petición anterior de un nivel de referencia de crecida para los cruces queda retirada: la herramienta no muestra predicciones del agua (criterio del usuario, 2026-11-25).
- `interfaz/camara-y-controles` recogió en su segunda revisión (2026-11-22) Ctrl+clic en Trazar y en Terreno, la condición de Tab, forma y borde en Terreno, el imán en Trazar, el clic de Editar y la cadena de "volver". Los avisos de la colonia tienen además Mayús+Tab. En la tercera revisión de esta especificación (2026-11-22) se ajustaron en cámara las reglas 10, 15, 18 y 19 (clic derecho como "volver" corto, Ctrl+clic para añadir nodo, M y clic para mover, gestos armados), en caminos la regla 12 (nodo suelto, huella) y en terraformación las reglas 8 y 11 (huella contra un camino y del lote).

## Parámetros (van a data/)

| Parámetro | Valor inicial propuesto | Rango seguro | Qué se rompe si es muy alto | … si es muy bajo | Interactúa con |
|---|---|---|---|---|---|
| `distancia_iman_px` | 12 | 4–40 | Imposible trazar cerca de un camino sin unirse | Cuesta acertar en un nodo | Regla 11 |
| `paso_angulo_grados` / `paso_distancia_guia_m` | 15 / 1 | 1–45 / 0,1–10 | Las guías no afinan | Hay que mover el ratón a saltos | Regla 11 (guías) |
| `captura_angulo_automatica_grados` | 4 | 0–10 (0 = desactivada) | La perpendicular salta sola | Hay que pulsar Y siempre | Regla 11 (guías) |
| `longitud_visible_guia_m` | 40 (unas decenas de metros; provisional) | 10–100 | Ruido visual | La guía no se ve | Regla 11 (guías, A3) |
| `activacion_automatica_perpendicular` | sí | sí / no | — | — | Regla 11 (guías) |
| `distancia_iman_max_m` | 5 | 2–20; ≥ `separacion_nodos_min_m` | Con zoom lejano se engancha a caminos lejanos | Con zoom lejano no se acierta | Regla 11 |
| `paso_altura_m` | 0,25 | 0,05–1 | Ajuste grueso | Muchos pasos para cambiar 1 m | Regla 19 |
| `separacion_bordes_min_m` | 2 | 0,5–10 | No se pueden hacer planos inclinados cortos | Bordes casi encima uno del otro | F1 |
| `ancho_trazo_min_m` / `ancho_trazo_max_m` | 1 / 20 | 0,5–50; el mínimo ≥ lado de la celda (→ ADR) | — | Zanjas más finas que la celda del terreno | Regla 18 |
| `altura_escalon_min_m` / `altura_escalon_max_m` | 0,5 / 3 | 0,2–5; min ≤ max; min ≤ `altura_muro_max_m` de cada material | Escalones irreales | Terrazas con cientos de escalones | Regla 21 |
| `ancho_llano_min_m` | 2 | 1–10 | Aviso de escalón estrecho en casi todas las terrazas | Escalones inútiles sin aviso | Regla 21 (umbral del aviso) |
| `margen_propuesta_pasarela_m` | 0,5 (decisión del usuario, 2026-11-26) | 0–2 | Pasarelas propuestas altas y caras, con accesos largos | Tablero propuesto a ras del terreno, que el jugador siempre tiene que subir | F2 (solo la propuesta; no es condición) |
| `area_min_m2` | 4 | 1–50 | No se pueden hacer encargos pequeños | Encargos degenerados por un clic doble | Casos límite |
| `tolerancia_geometrica_m` | 0,001 | 0,001–0,01 (nunca menos de 1 mm: las posiciones son enteros de milímetro, ADR-0016 D2; el mínimo, decisión del usuario, 2026-12-03) | Puntos distintos tratados como iguales | Falsos solapes por redondeo | Uniones (Requisitos visuales), F2 |
| `tolerancia_trazo_libre_m` | 0,5 *(decisión del usuario, 2026-12-03; ADR-0016 D3)* | 0,1–2 *(decisión del usuario, 2026-12-03)* | El trazo libre pierde las curvas que el jugador dibujó | El trazo sale con muchos tramos cortos y temblores de la mano | Ajuste del trazo libre (Pendiente de arquitectura); `radio_curva_min_m` de caminos; `radio_curva_min_acequia_m` de obras hidráulicas (acequias, extensión, regla 32) |
| `metros_por_pixel_max_trazado` | 1 *(provisional)* | 0,2–5 | Uniones con error de metros | Hay que acercarse mucho para unir | Regla 11; F3 de `interfaz/camara-y-controles` |

Se usan sin duplicarlos los parámetros de `logistica/caminos` (`profundidad_vadeable_max_m`, `altura_pilar_max_m`, `pendiente_max_grados`, `histeresis_agua_m`, `radio_curva_min_m`, `separacion_nodos_min_m`, `altura_libre_min_m`, `separacion_pilares_m`…), de `mundo/terraformacion` (`altura_muro_max_m`, `angulo_talud_max_grados`…), de `agua/hidrologia` (`profundidad_visible_min_m`), de `mundo/clima` (`hora_muestra_minima`, `hora_muestra_maxima`) y de `interfaz/camara-y-controles` (asignación por defecto, `umbral_arrastre_px`).

`distancia_iman_px` está en píxeles de pantalla para que el imán se sienta igual con cualquier zoom, y sus topes en metros evitan nodos demasiado juntos o enganches lejanos. Con zoom muy cercano el mínimo en metros manda y el imán se ve más grande que 12 px; el anillo del imán se dibuja con su radio real. En el MVP no se puede cambiar desde el juego (no hay opciones: `interfaz/camara-y-controles`, regla 17); un modder sí, en `data/`.

## Requisitos visuales y sonoros

Mientras se use greybox, lo que cuenta es que se lea; el arte final llegará después.

- **Plano sobre el terreno.** Es translúcido y no se confunde con lo construido.
  - Un camino en plano se ve como una banda de su ancho real con sus nodos. La simulación entrega tramos y uniones como polígonos que no se solapan: cada zona tiene un solo dueño (un tramo o una unión). Se rellenan con una transparencia constante y un solo borde por polígono, de modo que las uniones no se ven más oscuras que los tramos y no hay huecos.
  - **Quiebro redondeado: esquina interior recta** (decisión del usuario, 2026-12-21; cambio admin). En un quiebro que la herramienta redondea, el eje del camino sigue siendo el arco de radio mínimo (regla 11; nada cambia en la red, el guardado ni el hash). Solo cambia el dibujo de la banda: su borde interior se dibuja como una esquina recta de un único ángulo y el borde exterior mantiene la curva. Es la forma de la superficie, igual en el plano y en lo construido. [PREGUNTA: dónde cae el vértice de la esquina interior y qué ángulo tiene cuando el quiebro es muy cerrado (ver Preguntas abiertas, 19).]
  - Un encargo de terreno se ve como la superficie objetivo superpuesta (`mundo/terraformacion`, requisitos visuales), sin parpadeo donde coincide con el terreno actual. Lo que queda bajo el terreno actual se sigue viendo por su contorno y su rayado de corte.
- **La rejilla nunca se ve** (decisión D37 del usuario, 2026-12-13; cambio admin). El juego se percibe como de diseño y construcción libre: los bordes de lo terraformado y construido siguen la forma que dibujó el jugador, y el avance y las marcas de obra se muestran sobre esa forma, no sobre casillas ni cuadros de tramo. La rejilla y los tramos se quedan por debajo como recurso técnico. El talud que no aterriza se marca como un trozo del borde dibujado (D44), y los planos que no son obra de terreno (zonas, sitios no válidos, acequias) siguen también la forma dibujada, con los colores fundidos (D45). Se comprueba con capturas (`pruebas.md`, CA-97).
- **Validez sin depender del color** (regla 3):
  - construible: contorno continuo;
  - ajustada: la forma original como silueta discontinua, con la etiqueta del ajuste;
  - construible con aviso: contorno continuo con un triángulo y el motivo en texto;
  - no construible: rayado diagonal, un icono de prohibido y el motivo en texto. En una unión se raya el polígono de la unión.
  - Las clases se distinguen en escala de grises.
- **Cortes y rellenos:** los cortes con rayado y flechas hacia abajo, los rellenos con punteado y flechas hacia arriba. Los taludes y muros añadidos se ven con su forma, y un talud no construible con el rayado de no construible. Lo excluido por "respetar caminos" se ve con su propio rayado. Si se superponen patrones, gana el de la clase más grave.
- **Patrones a escala de pantalla:** rayados, punteados, chevrones y contornos tienen un tamaño y un grosor mínimos en píxeles. Con la vista lejana, cuando un patrón ya no se lee, se sustituye por un contorno grueso y el icono. Es la única excepción a "lo dibujado es lo validado": se ensancha el trazo en pantalla, no la geometría.
- **Pendiente:** marcas en forma de chevrón que apuntan cuesta arriba y cuyo número crece con la pendiente, para leerla de un vistazo sin números, y una leyenda breve. La etiqueta numérica se ve siempre en los tramos ajustados o con problema, y en los demás al pasar el cursor o al acercar la vista (para no saturar el plano).
- **Pasarelas:** un icono propio para la pasarela. Los muros que añade un camino se ven con su forma y su material. Los pilares de una pasarela se dibujan exactamente donde van; si se colocaron a los lados de un camino para no caer sobre él, el ajuste se ve como el de cualquier parte ajustada (regla 3). En la pasarela se dibuja bajo el tablero propuesto el nivel del agua de hoy, como dato; no se dibujan niveles de crecida ni otras predicciones del agua (criterio del usuario, 2026-11-25).
- **Camino fantasma:** forma parte del mismo dibujo que el plano (mismos polígonos, sin relleno propio encima), con el borde animado o más tenue para distinguirlo de lo ya colocado, y con la misma marca de validez que tendrá al hacer clic. Mientras calcula, se ve un icono y el texto "calculando", no solo una atenuación, y no se ven motivos ni iconos de prohibido sobre la geometría nueva (regla 11). Si la consulta falla, se ve su propio icono y su texto.
- **Imán y uniones:** antes del clic, el punto de enganche se marca con un anillo del radio real del imán y el anuncio de la regla 11 (icono y texto).
- **Uniones, cruces e intersecciones (requisito del usuario, 2026-11-22).** Son el punto de mayor riesgo de la herramienta. Antes del clic, la vista previa muestra cómo quedará cada unión, incluido lo que cambia del camino existente, y cualquier unión que no se pueda resolver se marca como no construible con su motivo. La unión de la vista previa es la misma que se construye. El catálogo mínimo que se tiene que validar es este:
  - **Tipo:** T y X; unión en un nodo existente o a mitad de un tramo; unión sobre una curva; prolongación desde el extremo de un camino; cierre de un anillo; camino que se cruza consigo mismo; trazo que pasa por un nodo o cerca de él; trazo que va por encima de un camino existente; trazo que cruza varios caminos.
  - **Ángulo:** desde perpendicular hasta muy agudo, incluidos los tramos casi paralelos que se solapan sin llegar a cruzarse.
  - **Número de ramas en un mismo nodo:** 3, 4, 5 o más.
  - **Proximidad:** dos o más uniones o cruces muy cerca entre sí, una unión a menos de `separacion_nodos_min_m` de un nodo, una unión junto a una curva cerrada y una unión junto a una pasarela o sobre ella.
  - **Diferencias entre ramas:** anchos distintos, alturas distintas (`logistica/caminos`, regla 1) y modos en alzado distintos.
  - **Estado de lo existente:** unión con un camino en obra, junto a un cruce Cortado o con un nodo suelto.
  - **Edición:** mover un nodo de unión (también hasta crear cruces nuevos), borrar una rama de un nodo con varias, borrar un nodo de unión entero, dividir un tramo junto a una unión, y una terraformación sin "respetar caminos" que parte un nodo de tres o más ramas.
  - **Orden y persistencia:** trazar A y luego B da la misma topología que B y luego A; guardar y cargar conserva las uniones; cancelar un plano con uniones devuelve a los nodos existentes sus ramas.

  Los límites de las uniones (ángulo mínimo, ramas máximas, distancia mínima y forma entre anchos distintos) están fijados en `logistica/caminos`, regla 1 (usuario, 2026-11-29, enfoque C; aspecto aprobado, K8). Cambio admin (2026-11-29).
- **Edición:** asideros en los nodos; el seleccionado se distingue por forma y tamaño.
- **Respetar caminos desactivada:** las partes de camino que se perderían, rayadas.
- **Acopio:** una línea del encargo al acopio que recibirá el excedente.
- **Plano confirmado:** una marca en el mundo, "en cola" mientras su orden espera a que se reanude y "confirmado, sin empezar" hasta que la obra empieza (regla 8). Se ven mientras la obra existe, también sin herramienta (decisión del usuario, 2026-11-25, pregunta 2). Las dos se distinguen entre sí y de "pendiente" sin color, con icono y texto.
- **Plano sin confirmar:** solo se ve con alguna herramienta de trazado abierta; el de la herramienta no activa, tenue y con la marca "pendiente" (regla 7; decisión del usuario, 2026-11-25, pregunta 1).
- **Bloqueado:** una marca propia sobre la del plano confirmado, con icono y el texto "bloqueado: <motivo>". No usa el icono de prohibido ni el rayado de no construible, que quedan para el plano sin confirmar (la forma concreta la propone el art-director).
- **Desmantelando** (decisión del usuario, 2026-11-26; `logistica/caminos`, regla 11): una marca de obra propia sobre la pasarela que se desmantela, con icono y el texto «desmantelando», mientras dura el desmantelamiento, con o sin herramienta. Se distingue sin color de «en cola», «confirmado, sin empezar», Bloqueado y la obra parada. La pasarela se sigue dibujando debajo como construida, porque se sigue recorriendo. Desaparece cuando termina el desmantelamiento, con la pasarela (la forma concreta la propone el art-director).
- **Marcas de obra, no del mundo** (criterio del usuario, 2026-11-25). Las marcas de obra que dibuja esta herramienta (reemplazo, hueco de un Partido, nodo suelto, en cola, confirmado sin empezar, Bloqueado, desmantelando) se ven solo con una herramienta de trazado abierta o mientras la obra a la que pertenecen existe y no ha terminado ni se ha cancelado. El fantasma y el plano sin confirmar no son obra todavía: se ven solo con una herramienta abierta (regla 7). Una obra de camino o de terreno parada (bajo agua, esperando tierra o esperando material) lleva sobre el tramo la marca de obra parada que definen `mundo/terraformacion` (regla 15 y requisitos visuales) y `logistica/caminos` (regla 6), con o sin herramienta, mientras la obra existe; esta herramienta no dibuja otra ni avisa antes de que pase: la espera bajo agua se ve cuando pasa. Sin herramienta y sin obra queda el terreno natural y lo construido, sin marcas persistentes («Cómo se ven reemplazo, partido e islas»). Las marcas de isla, «atrapado» y «nadie llega» y la de Cortado son avisos de estado de `interfaz/avisos` y de `logistica/caminos`, no de esta herramienta.
- **Sin sombreado** (`interfaz/ciclo-de-luz`, regla 10; propagación del 2026-11-26). Las marcas de obra y de plano que dibuja esta herramienta (el plano sin confirmar y el fantasma, sus marcas de validez, en cola, confirmado sin empezar, Bloqueado, desmantelando, reemplazo, hueco de un Partido y nodo suelto) se dibujan sin sombreado: la luz y el tono del ciclo de luz no les afectan, ni la niebla ni el procesado de pantalla, así que se leen igual de día, de noche y con la luz fija (ampliado con la revisión de ciclo de luz; propagación de luz-rev, 2026-11-26). Ninguna de ellas es una marca de estado crítico: quedan con oclusión, así que el terreno, la vegetación y los edificios las pueden tapar. Las marcas críticas que se ven siempre encima (Cortado, islas y «atrapado») no son de esta herramienta («Marcas de obra, no del mundo»); «nadie llega» no es crítica, como dice `interfaz/avisos`.
- **El agua, la lluvia y las nubes no tapan las marcas** (`interfaz/ciclo-de-luz`, regla 10, decisión 9a; decisión del usuario, 2026-11-26). Ninguna marca de esta herramienta, ni de plano ni de obra, la tapa el agua, la lluvia ni las nubes de clima. Las marcas críticas van encima de las demás, y la parte tapada de una marca crítica se dibuja con un trazo distinto.
- **Lo que necesita la vista:**
  - la geometría del plano y del camino fantasma, con los polígonos de cada tramo y de cada unión, con la cota de cada vértice y un identificador estable;
  - la huella de cada encargo, con la superficie de sus taludes y muros y su cota, y la superficie objetivo muestreada a la resolución de la rejilla del terreno;
  - la clase de cada parte y sus motivos, y en terreno la región a la que se refiere cada motivo;
  - la forma original y la ajustada;
  - corte y relleno de cada punto;
  - costes, existencias y balance;
  - profundidad del agua de hoy en las pasarelas.

  Todo lo calcula la simulación (Interacción con otros sistemas).
- **Respuesta:** la vista previa sigue al cursor sin retraso perceptible. Son dos servicios (revisión del 2026-11-22, tercera): la **geometría** (punto resuelto, forma suavizada y ajustada, uniones y su partición en polígonos), en el mismo fotograma (unos 16 ms); y la **validación** (clase, motivos y costes), asíncrona, para un plano de 1 km en menos de 100 ms, mostrando mientras tanto el último resultado marcado "calculando" (regla 11; → ADR). Al mover el cursor con la cámara quieta solo se redibuja lo que cambia; si la cámara se mueve con el cursor quieto, el fantasma se recalcula en cada fotograma.
- **Sonido:** colocar un nodo, engancharse a una unión, aparición de una parte no construible, confirmar, deshacer y descartar, cada uno con un sonido distinto y discreto; ninguno es la única señal de algo. Lo especifica el sound-designer.

## Requisitos de interfaz

- **Selector de herramienta:** las herramientas de trazado (caminos y terreno; acequias, zonas y edificios, `extension.md`), con la marca de plano pendiente (regla 7). Dentro de cada una, sus subherramientas y opciones (reglas 10 y 17–23) con el valor actual a la vista.
- **Resumen del plano** fijo en pantalla (regla 5), con sus estados vacío, calculando, error ("no se ha podido comprobar el plano") y lleno, y el **botón de confirmar** (que dice "comprobando…" mientras confirma) con el contador de problemas y de avisos y "siguiente problema" (regla 4).
- **Campo numérico de altura** para nodos, alturas objetivo, bordes, lados del muro y pasarelas (reglas 12, 13, 19, 20 y 23), con la cota absoluta y la diferencia con el terreno. La altura de una pasarela se escribe para los dos extremos a la vez, la misma sobre el terreno de cada uno, o para cada extremo sobre su propio terreno (`logistica/caminos`, regla 9).
  - Mientras tiene el foco, solo actúan sus teclas (`interfaz/camara-y-controles`, regla 15). Solo admite dígitos, signo y separador decimal.
  - Intro aplica el valor y Esc lo revierte, sin descartar el plano; los dos sueltan el foco. Un clic fuera aplica el valor si es válido y si no lo revierte.
  - Un valor que no es un número se rechaza con un mensaje (texto e icono) y el campo conserva el foco.
  - Acepta coma y punto decimal.
  - La vista previa se recalcula al aplicar el valor.
- **Fichas** de tramo (regla 16), de camino seleccionado (regla 15), de encargo (regla 26) y de muro terminado, con "demoler muro", "subir", "bajar", "recortar", "ampliar" y "apilar encima" (regla 23).
- **Diálogos:** guardar o salir de la partida con planos sin confirmar (regla 7), descartar un plano con contenido (regla 7), editar un tramo en obra (regla 15), una edición que destruye algo construido (regla 15), desactivar "respetar caminos" al confirmar, con las pérdidas desglosadas (regla 22), y cancelar un plano empezado, con el cierre previsto (regla 6).
- **Fichas de nodo suelto** (con "reunir con…", regla 15) **y de sitio** (regla 16).
- **Mensajes breves** para los clics rechazados (casos límite).
- Cada control muestra su acción y su atajo al pasar el cursor. Cada acción de la regla 2 tiene un control en pantalla, también las que usan teclas que no todos los teclados tienen. Todos los textos se pueden traducir, también los motivos con números.
- **Accesibilidad:** nada solo por color, texto legible a la distancia normal de juego, imán que se puede desactivar y alternativa a mantener pulsado y arrastrar (`interfaz/camara-y-controles`, regla 18).

## Referencias cruzadas

| Especificación | Qué se usa (regla, valor o fórmula) | Sección |
|---|---|---|
| logistica/caminos | Reglas 1–5 (red, modos, prioridad de alturas, política del plano), 9, 11, 12 y 15; F2–F5; casos límite; `profundidad_vadeable_max_m`, `altura_pilar_max_m`, `altura_libre_min_m`, `separacion_pilares_m`, `pendiente_max_grados`, `histeresis_agua_m`, `separacion_nodos_min_m`; requisitos de interfaz | Reglas 3, 4, 10–16 y 22; F2 |
| mundo/terraformacion | Reglas 1, 2, 7–12; F1–F5; casos límite (solape, acopios, muro con talud, encargo sin cambios); `altura_muro_max_m`, `angulo_talud_max_grados`; el río como orografía (regla 11); requisitos de interfaz | Reglas 3, 5 y 17–26; F1 |
| agua/hidrologia | Profundidad del agua y cota de su superficie; `profundidad_visible_min_m` | Reglas 3 y 13; F2; casos límite |
| interfaz/camara-y-controles | Reglas 10 (punto bajo el cursor, proyección), 14 (selección con herramienta activa), 15–19 (contextos, niveles, condiciones, "volver", asignación, sin reasignación, alternativas); `umbral_arrastre_px` | Reglas 1, 2, 9, 11, 12 y 26; casos límite; requisitos de interfaz |
| produccion/recursos-y-materiales (borrador) | Existencias y lo reservable (regla 7, F3); IDs y unidades (reglas 3 y 12) | Regla 5 |
| construccion/obras (`construccion/obras/especificacion.md`) | Si un plano ha empezado; rechazo de una cancelación | Reglas 6 y 8 |
| mundo/clima (borrador) | Reglas 10 a 14 (foto del microclima; Helada y Calor como condiciones) y 17 (solo hoy); consulta de un sitio (sus requisitos de interfaz) | Regla 16 |
| interfaz/ciclo-de-luz (borrador) | Regla 10 (marcas sin sombreado, sin niebla ni procesado de pantalla; las no críticas, con oclusión) | Requisitos visuales («Sin sombreado») |

## Pendiente de arquitectura (→ ADR)

**Resuelto por ADR-0016 (geometría compartida, aprobado el 2026-12-02):** consulta de la vista previa (D7: hilo de trabajo de la presentación sobre una captura inmutable de lo publicado, una en vuelo y coalescencia por versiones, estado de error), geometría del fantasma (D6: síncrona, en el fotograma, incremental), geometría de uniones robusta (D4: partición con vértices compartidos, forma canónica e identificador estable), precisión (D2), ajuste del trazo libre (D3) e imán con la proyección (D10). La huella de la confirmación atómica la define ADR-0016 D8 sobre ADR-0003 D7. Los puntos de abajo quedan como los requisitos que ese ADR cubre. El dibujo de la vista previa es de ADR-0017, aprobado (2026-12-07).

- **Consulta de la vista previa:** cómo pide la presentación a la simulación la validación y los costes de un plano sin cambiar el estado ni duplicar las reglas. Requisitos: es pura; devuelve la versión del estado sobre la que se calculó; los motivos son un código estable con parámetros (para traducirlos y probarlos); hay una sola consulta en vuelo y, al terminar, se lanza la última pendiente (coalescencia); el último resultado recibido se muestra marcado "calculando" mientras no llega el del punto actual; los resultados de otro plano se descartan; en qué hilo se calcula y cómo llega el resultado al hilo principal; estado de error si falla (regla 11). Objetivos de la sección de respuesta.
- **Geometría del fantasma:** servicio aparte de la consulta, síncrono y determinista, con el mismo cálculo que la simulación (partición, uniones, ajustes), y su coste medido en el peor plano.
- **Confirmación atómica:** el comando lleva la huella de lo que el jugador vio (clase y código de motivo de cada parte y coste necesario) y la simulación lo rechaza de forma atómica, con el resultado nuevo, si no coincide con la instantánea tomada al confirmar (regla 4).
- **Geometría de uniones robusta**, con una batería de tests automática propia: generación de casos del catálogo de uniones, `tolerancia_geometrica_m`, casos degenerados y cálculo en **enteros de milímetro con predicados exactos** (decisión del usuario, 2026-12-02, ADR-0016 D2; sustituye a «doble precisión», requisito del usuario del 2026-11-22, cuyo fin —no perder precisión— se cumple con más garantía: ningún caso casi colineal cambia de lado entre equipos). La simulación calcula los polígonos de tramos y uniones como una partición sin solape, con cota e identificador estable, y la presentación solo los dibuja, para que lo validado y lo dibujado sean lo mismo. El fantasma usa el mismo cálculo.
- **Precisión:** las posiciones pasan de la presentación a la simulación en **enteros de milímetro** y en una sola dirección: el punto resuelto (tras la guía y el imán) se redondea al milímetro una sola vez, y el fantasma, la validación, el comando y la aplicación usan ese mismo entero (ADR-0016 D2; antes «doble precisión»).
- **Historial de pasos** del plano en la presentación, y la cancelación de un plano confirmado como comando que la simulación puede rechazar.
- **Comandos en pausa:** en qué paso se aplican los comandos aceptados en pausa (determinismo, repetición y guardado). El diseño ya lo responde (`partida/tiempo`, reglas 8 y 10): cada orden se sella con el número del próximo paso que se va a ejecutar y se aplica al empezar ese paso; dada con el juego corriendo, en el paso siguiente, y dada en pausa, en el primero tras reanudar, en el orden en que se dieron. Sin pasos pendientes, «durante el paso k» es una acción procesada en un fotograma con s_k ≤ t < s_k + d_k; con atraso, la acción cuenta como del último paso ya ejecutado (`partida/tiempo`, Definiciones, «Cuándo termina un paso», «Acciones con atraso» y «Orden dentro de un fotograma»). Queda la cola única con número de secuencia (→ ADR).
- **Ajuste del trazo libre** a curvas suaves (el algoritmo, con el radio mínimo de caminos o, en acequias, el del tipo de acequia), antes de buscar uniones. Resuelto en ADR-0016 D3: simplificación con `tolerancia_trazo_libre_m` (Parámetros), ajuste a rectas y arcos tangentes entre sí, radio mínimo y, después, uniones; el comando lleva el trazo ya ajustado (rectas y arcos), no las muestras del cursor.
- **Imán con la proyección:** el punto resuelto y las distancias en pantalla se calculan con la proyección de `interfaz/camara-y-controles` (regla 10); el comando lleva siempre posiciones en enteros de milímetro e identificadores, nunca píxeles (ADR-0016 D10).
- **Dibujo de la vista previa:** malla dinámica o proyección sobre el terreno, actualización incremental y su presupuesto de render.
- **Bordes que siguen la forma dibujada** (D37, 2026-12-13): cómo se dibuja la superficie objetivo, que hoy se muestrea a la resolución de la rejilla («Lo que necesita la vista»), sin que la rejilla se vea. Sin decidir.
- **Lógica de presentación y sus tests:** dónde viven el estado de la herramienta, el historial, el imán y el modelo de vista para probarlos sin Godot. Es una carpeta o un proyecto nuevo: lo decide el usuario.

## Preguntas abiertas

1. ~~Límites de las uniones~~. **Cerrada el 2026-11-29** (usuario; cambio admin): los fija `logistica/caminos`, regla 1 (enfoque C del prototipo `geometria-uniones`, aspecto aprobado, K8). Texto histórico: ángulo mínimo, número máximo de ramas en un nodo, distancia mínima entre dos uniones y forma de la unión entre ramas de distinto ancho (Requisitos visuales y sonoros). **Aplazada por el usuario (2026-11-22)** "para cuando corresponda", junto con el sistema de validación extenso de uniones; no bloquea esta especificación. Los criterios de `pruebas.md` que dependen de ellos están marcados "pendiente de límites".
2. ~~Retirar una orden en cola~~. Cerrada el 2026-11-24 (cuarta revisión de `partida/tiempo`): se puede retirar hasta reanudar, desde el plano o desde el contador (regla 8).
3. ~~Alinear con la séptima revisión de caminos~~. Cerrada el 2026-11-25: opción A del ux-designer, elegida por el usuario (tabla del plano confirmado y «Cómo se ven reemplazo, partido e islas»).
4. ~~Cuánto dura la marca del hueco de un Partido~~. Cerrada el 2026-11-25 por el criterio del usuario (las marcas son de la obra): el hueco, el nodo suelto y el reemplazo se marcan solo con una herramienta de trazado abierta o mientras la obra que los causa está en ejecución («Cómo se ven reemplazo, partido e islas»).
5. ~~Plano retirado o rechazado con otro plano en la herramienta~~. Cerrada el 2026-11-25, decisión del usuario (opción a): se añade como trazos nuevos al plano en curso, en un solo paso de deshacer (regla 8, «Plano que vuelve»; regla 6; estados).
6. ~~Supr sobre un plano en cola en Editar~~. Cerrada el 2026-11-25, decisión del usuario (opción a): en Editar, Supr sobre un nodo de un plano en cola retira el plano entero, y "borrar nodo" no actúa sobre planos en cola (reglas 2, 8 y 15). Falta su texto en `interfaz/camara-y-controles` (aprobada), que se le propone aparte.
7. ~~Contra qué agua se miden la propuesta y el margen de F2~~. Cerrada el 2026-11-25, decisión del usuario (opción a): contra el nivel de crecida ordinaria. Sin efecto el mismo día por el criterio del usuario (sin avisos predictivos): los avisos de margen se retiran y la propuesta sale del terreno que el jugador ve hoy (F2; CA-46, CA-47).
8. ~~Cuándo se ve un plano sin confirmar~~ (pregunta 1 de la entrada «criterio sin marcas ni avisos predictivos» de `revisiones.md`). Cerrada el 2026-11-25, decisión del usuario (opción a): solo con alguna herramienta de trazado abierta (regla 7; requisitos visuales; CA-03e).
9. ~~Cuánto duran las marcas «en cola» y «confirmado, sin empezar»~~ (pregunta 2). Cerrada el 2026-11-25, decisión del usuario (opción a): mientras la obra existe, con o sin herramienta (regla 8; requisitos visuales; CA-25m).
10. ~~Vado con el agua por encima de su umbral al trazarlo~~ (pregunta 3). Cerrada el 2026-11-25, decisión del usuario (opción a): sin aviso; el cruce solo muestra la profundidad actual como dato (reglas 3 y 13; CA-45, CA-45g).
11. ~~Reglas que no son física~~. Cerrada el 2026-11-25 (decisiones del usuario: «la única limitación es la física»; preguntas de la propuesta admin resueltas con su opción recomendada). Sin orilla seca; vado y pasarela en cualquier sitio; sin largo máximo de pasarela ni de vado; sin holgura mínima del tablero (no corta el terreno), altura por extremo hasta `altura_pilar_max_m` y tablero inclinado hasta la pendiente de su camino; pasarela sobre un camino con `altura_libre_min_m` y un pilar a cada lado del camino, nunca sobre edificios ni acopios por ahora; terraza junto a cauces; ancho llano como aviso; muros que solo bloquean lo que les quita el apoyo y encargo de demoler; acopios vaciados por la obra y sobre caminos (reglas 3, 13, 15, 21–25; F2).
12. ~~Detección de cruces y propuesta de la pasarela~~. Cerrada el 2026-11-26, decisiones del usuario: la herramienta no detecta ni marca cruces; la pasarela es una subherramienta que el jugador elige y engancha a los caminos con el imán (sin vados: decisión del usuario del mismo día), y los accesos llevan las rampas y los taludes que pida la física (reglas 2, 10 y 13). La F2 propone la misma altura en los dos extremos con un margen propio, `margen_propuesta_pasarela_m` (F2, Parámetros).
13. ~~Horas de la sección de clima~~. Cerrada el 2026-11-26, decisión del usuario (opción a): dos parámetros de `mundo/clima` en `data/`, `hora_muestra_minima` (06:00) y `hora_muestra_maxima` (14:00), provisionales, independientes de la luz y de las franjas (regla 16; CA-55c, CA-55d).
14. ~~Columna bajo una cara con acequia~~. Cerrada el 2026-11-30, decisión del usuario (recomendada confirmada): No construible en la herramienta de terreno (regla 3, tabla).
16. **Muro libre, edición y apilado en pantalla** (cambio admin 2026-12-14, regla 23). [PREGUNTA: aplicada la recomendada] (a) muro libre como opción «tipo» de la subherramienta muro; (b) editar y apilar desde la ficha del muro, sin subherramienta nueva; (c) la ficha de una pila lista sus muros. La coronación marcada al empezar es de `mundo/terraformacion`, M7.
17. ~~Pipeta de cota en la herramienta de muros~~. Cerrada el 2026-12-14, decisión del usuario (D105): la pipeta rellena el mismo campo que la altura y deja el muro plano por arriba (regla 23).
18. ~~Subir y bajar piden cuánto~~. Cerrada el 2026-12-14, decisión del usuario (D108): se escribe cuánto sube o baja (regla 23).
19. **Esquina interior de un quiebro redondeado** (cambio admin 2026-12-21, Requisitos visuales). [PREGUNTA] El usuario decidió que el borde interior sea una esquina recta de un único ángulo y el exterior siga la curva; falta decidir dónde cae el vértice de esa esquina y su ángulo cuando el quiebro es muy cerrado (el borde interior de un arco de radio mínimo con una banda ancha). Lo cierra la historia nueva de la esquina interior, con captura.
20. **Nodos de curva en la subherramienta Acequia** (cambio admin 2026-12-21, regla 11). [PREGUNTA] Los nodos de inicio y fin de una curva generada o ajustada se decidieron para Trazar (caminos). La Acequia tiene la misma libertad de trazado (regla 11, guías), pero su estado son caras, no nodos y tramos (ADR-0020): falta decidir si C1 se aplica también a ella y qué sería allí «un nodo». Mientras tanto, solo vale para caminos.
15. ~~Rango seguro de `tolerancia_trazo_libre_m`~~. Cerrada, decisión del usuario, 2026-12-03: rango 0,1–2 m, valor 0,5 m; y `tolerancia_geometrica_m` con mínimo de 1 mm (Parámetros).
