---
titulo: Revisiones — Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Recursos y materiales

## Cambio admin (2026-11-30): propuesta 8 de procesos (masa decimal exacta)
Fuente: `produccion/procesos-y-subproductos`, propuesta 8, aceptada por el usuario. `estado: aprobado` se mantiene. F2 y «Contenido en `data/`»: `masa_por_unidad_kg` pasa de float a decimal exacto (el ADR de cantidades exactas fija el tipo). F4 «Cuándo se comprueba»: un lote en maduración destruido devuelve a montones las entradas consumidas, por recurso (P baja, S sube). Pruebas: CA-46. Sin `[PREGUNTA]` nuevas.

## Cambio admin (2026-11-30): propagación de procesos y subproductos
Fuente: `produccion/procesos-y-subproductos`, propuesta 1. `estado: aprobado` se mantiene. F4: término P (en proceso) y «Cuándo se comprueba» reescrito (consumo → P al empezar; cierre en una sola operación). Regla 6: tipos «consumido/producido por un proceso» con dueño `procesos-y-subproductos` y forma de devolución `atmosfera` (dos formas en el MVP). Regla 5: etiqueta `compostable`, puesta a `residuos_vegetales` (su destino pasa a Compostar). Regla 12: filas `serrin` (600 kg/m³, 450–800) y `compost` (800 kg/m³, 600–1000), provisionales hasta el soak. Parámetros y «Contenido en `data/`» al día. Pruebas: CA-43 a CA-45. Sin `[PREGUNTA]` nuevas.

## Cambio admin (2026-11-30): propagación de cultivos/transporte
Fuentes: `agricultura/cultivos` (propuesta 4) y `logistica/transporte` (regla 1, ajuste 7). `estado: aprobado` se mantiene. Fila de `comida` (en las dos tablas): productores `agricultura/cultivos` y `produccion/recoleccion`; la semilla es `comida`. Estado «En tránsito → Suelta»: confirmado por transporte (ya no provisional). Sin cambio de fórmulas.

## Cambio admin (2026-11-30): tiempo observable (opción C, día de 600 s, modo adaptativo)
Fuente: `partida/tiempo/propuesta-tiempo-observable.md`. `estado: aprobado` se mantiene. Regla 6: nueva viñeta «flujos de la actividad × k» con el acumulador racional por acto (6 y 7 con k = 6,0875), sin multiplicar lo que entrega una planta o pieza; regla 11: la vida útil del deterioro pasa a tasa lenta (días naturales). `[PREGUNTA: aplicada la recomendada — caducidad como tasa lenta]`. Las pruebas no cambian (la conservación no se toca).

## Cambio aprobado por el usuario (2026-11-27): modelo de zonas urbanas, explotación y trabajadores
Aplicado por la sesión auxiliar de la principal (modo admin); `estado: aprobado` se mantiene. **Regla 9:** «el almacén de su edificio o zona» es el de la zona urbana del trabajador que produce; una zona de explotación no tiene almacén. Sin cambios en `pruebas.md`.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: economy-designer, systems-designer, world-builder, qa-tester; síntesis de creative-director
Bloqueos: 10 · Recomendaciones: 17 · Veredicto anterior resuelto: primera
Resumen: el modelo central (catálogo, conservación, existencias, montones) se sostiene. La conservación tenía huecos frente a terraformación y caminos aprobadas (material recuperado, tierra comprometida, reservas que viajan, pasarela borrada en obra), la Fantasía prometía un sumidero de leña que el MVP no tenía y la regla 10 chocaba con las xerófilas de generación. Revisada en la misma sesión con las decisiones del usuario; la versión revisada necesita otra revisión.

Hallazgos:
- [BLOQUEO] Fantasía y Casos límite: en el MVP nadie quema leña (necesidades solo comida, cocina en vertical slice). → Calor mínimo en `colonos/necesidades` (usuario); propuesta para el mapa.
- [BLOQUEO] Regla 6: falta la entrada «recuperado» (muro demolido o sin lados, terraformación reglas 9 y 12). → Entrada (d).
- [BLOQUEO] F3 y Estados: la tierra comprometida no cabía. → C separado de R; estado Comprometida.
- [BLOQUEO] Regla 8: reservas que viajan al vaciar un acopio daban E_libre < 0. → Viajan en T con su reserva.
- [BLOQUEO] Regla 9 y Estados: lo producido lejos aparecía libre en un almacén sin transporte. → Nace en su sitio.
- [BLOQUEO] Estados: faltaban transiciones (corte a relleno, modo de validación, cancelación vía tránsito, destrucción, deterioro). → Tabla completada.
- [BLOQUEO] Casos límite: pasarela borrada en obra rompía F4 (caminos l.198). → Vuelve como recuperada (usuario); propuesta para caminos.
- [BLOQUEO] Regla 10 contra generación l.128 (xerófilas sin madera). → Cualquier cantidad puede ser 0; residuo vegetal, quinto recurso (usuario).
- [BLOQUEO] Casos límite: un montón con agua en una huella paraba un relleno bajo agua. → Tramo Bajo agua; las plantas retiradas dejan su producto fuera de la huella (usuario).
- [BLOQUEO] pruebas.md: CA-11, 18, 20, 21, 23, 24, 06/F1 y 09 no comprobables tal como estaban. → Reescritos; separados propios, integración y captura.
- [RECOMENDADO] Aplicados: celda libre definida; reservar sobre lo reservable; F4 por variante y cuándo se comprueba; montones en el panel; sustratos de la tierra derivados del catálogo; el montón no cambia el agua; MultiMesh fuera (→ ADR); hidrología en dependencias; «cinco menos la roca»; F1 guarda Σq·a; masa 1 para kg; tipo de origen en cada entrada; escenario solo antes del paso 0; deterioro como salida y entrada con destino obligatorio; retirar = talar en rendimiento; escalones del montón en `data/`.
- [RECOMENDADO] No aplicados (pendientes): factor de apilado de la leña y la madera para la capacidad de almacenes y el tamaño de las pilas (economy R3); la masa de salida de una conversión no supera la de entrada (systems R2, a decidir en procesos); tabla de fuentes y sumideros del MVP y si la vegetación rebrota en el MVP (economy R6).

Huellas (git hash-object, de lo leído para la revisión, antes de revisar):
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: fb72dcb47938449e276592f62f74e97748d2351f
- docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md: 0194cb5db7bf32d45ad9fa41581fb061c53b21bc
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 7a3bc118a87b7d7dd441a3033a07a4b37ff6dbb5
- docs/10-sistemas/logistica/caminos/especificacion.md: bfea309166d056de3f9ac8615269743588b88bb4
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 84dc1536e01c93fd22e20ec650256147c35e4299
- docs/10-sistemas/agua/hidrologia/especificacion.md: be90f242adeb94baa1f7ed68ba9e7aea0ab3d0a4
- docs/10-sistemas/mapa-de-sistemas.md: 18d41b4fcc483b49311542cce708f449da73be33
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: economy-designer, systems-designer, world-builder, qa-tester; síntesis de creative-director
Bloqueos: 8 (3 a decidir por el usuario, 5 corregidos en esta sesión) · Recomendaciones: 14 · Veredicto anterior resuelto: sí (los 10 bloqueos de la primera; dos de sus arreglos abren B2 y B3)
Resumen: segunda revisión independiente, en la sesión en paralelo recursos-rev2, sin el usuario delante. Los cinco recursos, la conservación y las decisiones de la primera revisión se sostienen. Fallan la contabilidad de los traspasos entre sistemas frente a `partida/tiempo` y la madera en obra de una pasarela borrada, y en el MVP la madera y la leña de las plantas no llegan a sus consumidores. Las incoherencias de una sola lectura (sobre todo el desfase con las aprobadas, ya propagadas) se corrigieron aquí; lo que exige elegir queda como [PREGUNTA] en la especificación.

Hallazgos:
- [BLOQUEO, decisión] Regla 14 y F4: `partida/tiempo` (regla 12) aplica en la fase 1 del paso k + 1 todo comando del paso k; un traspaso E→T que toca el estado de dos sistemas se cuenta dos veces al final de una fase (systems). Opciones: (a, rec.) transición indivisible de recursos en la fase 1, con el dueño del estado decidido en un ADR; (b) término «en cola» y comprobar al final del paso; (c) traspaso en dos tiempos.
- [BLOQUEO, decisión] Estados y Casos límite: la madera en obra (O) de una pasarela borrada no ha tenido salida; si entra como recuperada, como dice caminos (regla 12), F4 la cuenta dos veces (systems, economy). Opciones: (a, rec.) pasa a suelta sin entrada, y solo lo consumido se recupera (propuesta de redacción a caminos); (b) salida consumida y después entrada recuperada.
- [BLOQUEO, decisión] Reglas 7 y 9: en el MVP la madera y la leña de plantas y pasarelas solo nacen como montón, que no se reserva, y el acopio no las admite: no llegan ni al calor ni a las pasarelas (economy, world; el creative-director lo señala como el más grave, porque rompe la Fantasía). Opciones: (a, rec.) `logistica/almacenamiento` guarda en el MVP madera, leña y residuo vegetal, como dependencia del circuito; (b) aceptar que en el MVP la leña no llega al calor.
- [BLOQUEO, corregido] Regla 4: terraformación (regla 5) cita «un montón no guarda su origen (recursos, regla 4)», y la regla 4 no lo decía (world). → Escrito: un lote no guarda su origen; la admisión por origen la decide el dueño del almacenamiento por la entrada que recibe.
- [BLOQUEO, corregido] F4: «si una cantidad cambia de variante, es salida de una y entrada de la otra», sin tipo en la regla 6 (systems). → En el MVP nada cambia de variante (terraformación, regla 6); quien lo necesite declarará cómo con los tipos de la regla 6.
- [BLOQUEO, corregido] Desfase con las aprobadas ya propagadas: notas «propuesta» en la regla 6d, Interacción, Casos límite y Dependencias (caminos, terraformación, generación, hidrología, herramientas, mapa); la fila de terraformación decía «el acopio admite madera de cualquier origen» (contra la decisión cerrada); el montón en una huella iba «primero a un almacenamiento con sitio» (contra terraformación, regla 13); la regla 9 no decía dónde nace la madera de una pasarela; faltaba el acopio sobre un montón (terraformación, regla 5). → Alineado con las aprobadas.
- [BLOQUEO, corregido] pruebas.md: CA-17d (E y R bajaban al consumir lo que ya estaba en O), CA-20 (traslado sin tránsito), CA-18c y CA-21b (celda más cercana sin métrica), CA-26d (depende de necesidades sin especificación) (qa). → Reescritos; la métrica es la del acopio automático (en línea recta desde el origen).
- [BLOQUEO → recomendado] Sin rebrote, la leña es un stock fijo y el calor, un temporizador (economy; amplía la R6 de la primera revisión). El creative-director lo baja aquí: lo deciden `ecologia/vegetacion` y el mapa de sistemas (pilar 3: «los recursos naturales se regeneran cuando corresponde»).
- [RECOMENDADO, pendiente] Retirar es estrictamente mejor que talar, y trazar y cancelar una obra da un desbroce barato (economy): un solo parámetro de trabajo por planta compartido con recolección, o aceptarlo y vigilarlo.
- [RECOMENDADO, pendiente] El arranque no garantiza leña para el primer invierno, porque V16 solo cuenta madera (economy): `lena_arranque_min_m3` en generación, o aceptarlo como tensión de D35.
- [RECOMENDADO, pendiente] Masa del residuo vegetal (500 kg/m³): no cuadra con el volumen real de biomasa verde, que ronda los 700-1000 (world, economy; cifra sin fuente). Opciones: volumen sólido y subir la masa, o residuo vegetal en kg.
- [RECOMENDADO, pendiente] Si un sustrato es roca se deduce de su nombre, y un mod con granito daría tierra (world; el creative-director lo sube por CLAUDE.md, «Datos y mods»). Opciones: propiedad tierra o roca por sustrato en generación, o que los mods solo añadan sustratos de tierra.
- [RECOMENDADO, pendiente] Sin ninguna celda libre (systems, world): radio sin límite y, si no hay ninguna, la celda de origen o una regla para la huella; o rechazar.
- [RECOMENDADO, pendiente] Deterioro: faltan las transiciones desde comprometida, en tránsito, suelta y en obra; si el destino hereda la reserva o el compromiso; y validar los valores discretos del destino y que no sea en piezas (systems).
- [RECOMENDADO, pendiente] El residuo vegetal y la ceniza no tienen sumidero: pedir a almacenamiento qué hace con ellos, seguir S en el soak y fijar la ceniza por leña en necesidades (economy).
- [RECOMENDADO, pendiente] Almacenamiento destruido con lo comprometido dentro, y cómo se reparte entre sus celdas (systems, qa; fuera del MVP).
- [RECOMENDADO, pendiente] Producto de una planta que solo cabe en parte en el almacenamiento de la obra (qa; depende de `logistica/almacenamiento`).
- [RECOMENDADO, pendiente] F3 con una variante fijada solo en parte, y cómo reparte una reserva sin valores fijados (systems).
- [RECOMENDADO, pendiente] `umbrales_monton_m3` solo vale para m³; y a qué escalón va un montón de 1 o 10 m³ exactos (systems, qa).
- [RECOMENDADO, pendiente] «Recuperada» es un acontecimiento, no un estado: sacarla de la tabla de Estados (systems).
- [RECOMENDADO, pendiente] `partida/tiempo` (aprobada) no lista a recursos aunque recursos dependa de ella: propuesta para la principal.
- [RECOMENDADO, pendiente] Masas en Parámetros: son físicas, y la palanca de balance es la carga de transporte (economy).

Correcciones aplicadas en esta sesión (una sola lectura posible, sin cambio de diseño):
- Especificación: regla 4 (un lote no guarda su origen); regla 6d (pasarela borrada o desmantelada, ya en caminos); regla 8 (cancelar una reserva que viaja se aplica al llegar); regla 9 (plantas: el acopio no las admite y van adonde decida almacenamiento o, mientras, a la celda libre; excepción de la pasarela; celda libre = criterio del acopio automático más las celdas con acopio, en línea recta desde el origen); Estados (Suelta → Libre al preparar un acopio encima; consumo en obra «a medida que avanza o al terminar»; desmantelar); F4 (cambio de variante); Interacción y Referencias cruzadas (caminos, reglas 11 y 12); Casos límite (montón en huella como terraformación, regla 13; acopio sobre un montón; montón bajo agua para siempre que hace esperar a los tramos de su celda; pasarela borrada o desmantelada); Dependencias (estado propagado de terraformación, caminos, generación, hidrología, herramientas y mapa); Preguntas abiertas (tres [PREGUNTA]).
- pruebas.md: reescritos CA-03c, 05, 06b, 07b, 11c, 12, 17b, 17d, 17e, 18, 18c, 20, 21, 21b, 22, 23, 24, 26, 26b, 26d y 30; nuevos CA-11d, 17f, 17g, 18d, 21c, 26e, 26f y 26g; nota sobre la numeración.

Huellas (git hash-object, de lo leído para la revisión, antes de corregir):
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: a36d5c48462e77b23db8ec980fa105787f7a54cc
- docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md: 02a0d386eca84d5feeec810bfdc9eeeddd416979
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 2a802b586d2b0844dfd3af0a257001011d979815
- docs/10-sistemas/logistica/caminos/especificacion.md: f709d188b495bccc22817ead13bc2af1bdf61068
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: a4b11fb64a5f82cac9de2ba4949aeb7719ab3ff4
- docs/10-sistemas/agua/hidrologia/especificacion.md: 6d2bfea51cd179422d5f857a02d6d0be64dc0665
- docs/10-sistemas/partida/tiempo/especificacion.md: e6010dc8060d3635a2945af981c94d0704425e78
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 9a1e18a5266f2b9c4c819bb069624e6fc337c6ae
- docs/10-sistemas/mapa-de-sistemas.md: 4f7baeb7b6e7659217eba218c867d81fcf25d577
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la segunda revisión)
Sesión aplicar-rev2, sin ventana. El usuario eligió la opción recomendada en las diez decisiones. El estado no cambia.
- **1(a) Traspasos indivisibles:** cada traspaso entre E, T, O y S es una sola operación, aplicada en la fase 1 del paso siguiente en el orden de tiempo; quién guarda el estado, ADR (regla 14, Pendiente de arquitectura). CA-31.
- **2(a) Madera en obra de una pasarela borrada:** pasa a montón sin contar como entrada; solo la consumida se recupera (regla 6d, regla 9, Estados, Casos límite). CA-26b deja de estar bloqueado.
- **3(a) Circuito del MVP:** `logistica/almacenamiento` guarda madera, leña y residuo vegetal en el MVP, como dependencia del circuito (Economía, Dependencias). CA-26h.
- **4(a) Rebrote** exigido en el MVP (Economía; requisito a `ecologia/vegetacion`). CA-26j.
- **5(a) Un solo parámetro de trabajo por planta** para talar y retirar (regla 10, Economía). CA-26i.
- **6(a) `lena_arranque_min_m3`** en generación (Economía, Dependencias). CA-26k.
- **7(a) Residuo vegetal:** volumen sólido y masa 800 kg/m³ (provisional) con rango 600–1100 (Parámetros).
- **8(a) Propiedad tierra o roca** por sustrato (reglas 2, 4 y 12). CA-03c, CA-10.
- **9(a) Celda libre sin límite de distancia;** si no hay ninguna, la celda de origen (regla 9). CA-32. La regla aparte para cuando esa celda está en la huella de una obra no está fijada: pregunta 4.
- **10(a) Deterioro:** el destino nace libre en el mismo sitio, la reserva o el compromiso del original bajan; la validación exige los valores discretos del destino y prohíbe las piezas (reglas 2, 8 y 11). CA-24, CA-36 (diferido).
- **Recomendaciones menores:** sin sumidero del residuo vegetal ni de la ceniza en el MVP, seguidos por el soak (CA-12b); almacén destruido con compromisos (CA-22b); producto que solo cabe en parte (CA-33); variante fijada en parte (CA-35); umbrales de montón por unidad y frontera de los escalones (CA-34); «Recuperada» deja de ser un estado.
- **Arreglos de pruebas.md:** columnas rotas de CA-17e, CA-17g, CA-18c y CA-18d.
- **Tras traer main (admin8):** la propiedad `tipo` (`tierra` | `roca`) de generación, la nueva regla 12 de caminos, `horas_retirar_planta` compartido y `lena_arranque_min_m3` ya están en las aprobadas; la especificación los cita así y deja de marcarlos como «falta propagar».
- **Pregunta nueva 4:** montón sin celda libre en la huella de una obra.

## Cierre de pendientes — 2026-11-26
Sesión principal, modo admin, sin ventana. El usuario eligió la opción recomendada. El estado no cambia.
- **Pregunta 4 cerrada:** si no queda ninguna celda libre y la celda de origen del montón está en la huella de una obra, el montón se queda ahí y los tramos de la obra que tocan esa celda esperan, como con un montón Bajo agua; el resto de la obra sigue (regla 9, Casos límite, Preguntas abiertas). Nuevo CA-32b (integración con terraformación).
- Preguntas abiertas en la especificación: 0.

## Revisión — 2026-11-26 — Verdict: NEEDS REVISION
Modo: full · Tamaño: M · Especialistas: economy-designer, systems-designer, world-builder, qa-tester; síntesis de creative-director
Bloqueos: 5 (2 corregidos en esta sesión, 3 a decidir por el usuario como preguntas 5-7) · Recomendaciones: 11 a decidir, más las correcciones de una sola lectura · Veredicto anterior resuelto: sí (las diez decisiones de la segunda y la pregunta 4 se sostienen; la regla 14 se completa aquí)
Resumen: tercera revisión independiente, en la sesión en paralelo recursos-rev3, sin el usuario delante. El modelo (catálogo, conservación, existencias, montones) y las decisiones anteriores se sostienen, y no se reabre ninguna. Fallaban dos cosas con una sola corrección: la primera frase de la regla 14 contradecía a `partida/tiempo` (aprobada) y CA-26b describía un estado que caminos (aprobada) no permite. Quedan tres ambigüedades de la regla 9 que exigen elegir (preguntas 5-7). Con ellas decididas y las correcciones de esta sesión, el creative-director no ve necesaria una cuarta revisión completa: basta comprobar las respuestas.

Hallazgos:
- [BLOQUEO, corregido] Regla 14: «las existencias cambian dentro del paso y la fase del sistema que causa el cambio» contradecía la regla 12 de tiempo (todo comando del paso k se aplica en la fase 1 de k + 1) y la decisión 1(a); y los traspasos indivisibles no cubrían entradas ni salidas, que también tocan dos cuentas (el acumulado de F4 y el sitio) (systems). → Toda entrada, salida o traspaso es una operación indivisible en la fase 1 de k + 1, en el orden total de tiempo (reglas 10 y 12); una operación que ya no es posible se rechaza sin cambios. CA-31 y CA-31b.
- [BLOQUEO, corregido] CA-26b, segundo caso: una pasarela en obra con 0,5 m³ consumidos es imposible, porque caminos la construye de una vez (su regla 9) (qa, systems). → Reescrito: O = 1 sin consumir, 0,5 reservados en un almacenamiento; no entra nada recuperado.
- [BLOQUEO, decisión] Regla 9, celda libre: «agua visible» tiene dos lecturas en las aprobadas (estado del día de hidrología o lámina ≥ `profundidad_visible_min_m` de cámara), y con la del día una celda con un montón con agua contaría como libre (world, systems H20). El creative-director cree que hay una sola lectura; la revisión encontró las dos. → Pregunta 5.
- [BLOQUEO, decisión] Regla 9: celdas bajo el tablero de una pasarela borrada, libres o no (world). → Pregunta 6.
- [BLOQUEO, decisión] Regla 9: el excedente y la tierra comprometida van al acopio con sitio más cercano (terraformación, regla 5), que puede estar lejos y no es ninguna de las tres maneras de nacer (systems H12). → Pregunta 7.
- [RECOMENDADO, decisión] Borrar una pasarela con una obra mínima (rebajar un pilar) recupera toda su madera sin el trabajo de desmantelar (economy). Toca caminos y terraformación.
- [RECOMENDADO, decisión] El residuo vegetal sin sumidero llena el almacenamiento y puede desplazar la leña del calor (economy). Requisito para `logistica/almacenamiento`.
- [RECOMENDADO, decisión] Lo que deja una planta retirada llega a la celda libre, quizá a 3 km, sin coste de transporte (economy). Matiza terraformación, regla 13.
- [RECOMENDADO, decisión] Al cancelar una pasarela, su madera vuelve a un acopio que solo admite la de los muros cancelados (economy; choque entre caminos y terraformación, aprobadas).
- [RECOMENDADO, decisión] CA-26j: qué comprueba el rebrote (economy R2).
- [RECOMENDADO, decisión] Factor de apilado de la leña y la madera, sin dueño desde la primera revisión (economy, world).
- [RECOMENDADO, decisión] Rangos seguros de las masas más anchos que los físicos del propio texto (economy M1).
- [RECOMENDADO, decisión, fuera del MVP] Destino de un deterioro en una carga en tránsito (systems H7).
- [RECOMENDADO, propagación] Terraformación, regla 11: «la madera de una pasarela borrada, en obra o terminada, vuelve como recuperada» contradice su propia frase de las obras bajo el tablero, caminos (regla 12) y la decisión 2(a) (systems H3).
- [RECOMENDADO, propagación] Terraformación, regla 13: no recoge que los tramos esperen si el montón no tiene celda libre (pregunta 4) (systems H17).
- [RECOMENDADO, propagación] Caminos, regla 12: «porque ya estaba en las existencias» debe decir «porque ya había entrado en el juego» (lo que está en obra no cuenta en las existencias) (systems H5).
- [RECOMENDADO, propagación] Mapa de sistemas: dependencias de vegetación, recolección, transporte, terraformación y caminos hacia recursos, y las débiles nuevas de recursos hacia generación y terraformación (economy R7, world).
- [DESCARTADO] Un parámetro de trabajo por especie (reabriría la decisión 5(a)); el sitio de la ceniza (lo resuelve la regla 9 y lo elige `colonos/necesidades`).

Correcciones aplicadas en esta sesión (una sola lectura posible, sin cambio de diseño):
- Especificación: regla 14 (operaciones indivisibles para entradas, salidas y traspasos; comando que ya no es posible; vida útil en días de juego); regla 2 (vida útil en días; «una especie que no da nada al talarla o retirarla»); regla 8 (cancelación o liberación durante cualquier viaje; vaciado del jugador frente a acopio pisado, terraformación, regla 5); regla 9 («y fuera de las celdas con acopio»; origen «la del montón que se traslada»; lo que no cabe nace en la celda donde se produce; preguntas 5-7); regla 10 («raíces» fuera, por el rebrote de cepa; `horas_retirar_planta` es uno para todas las especies, como en terraformación); regla 12 (sin «las xerófilas, sobre todo»); Estados (deterioro desde comprometida, reservada, en tránsito y suelta; reservada y comprometida → suelta al destruirse un almacén; vaciado solo del acopio pisado; cancelado durante el viaje; nacer en obra o consumida en validación); Interacción (generación: el `tipo` entra a recursos); Casos límite (vaciado del jugador frente a acopio pisado; sin celda libre y con montón con agua o en el cauce, se junta: decisión 9(a); caminos, regla 8); Economía (residuo y ceniza en una sola entrada; tabla de fuentes y sumideros del MVP; leña de las plantas de arranque, como generación); Dependencias (generación y terraformación, débiles de datos y criterios compartidos; terraformación con lo que falta propagar); Parámetros (sin «antes 500»; `profundidad_visible_min_m` es de hidrología); Requisitos visuales (una pila por sustrato); Referencias cruzadas al día; Pendiente de arquitectura (redondeo del deterioro, reparto de Σ q·a al partir un lote, cadencia del deterioro); Preguntas abiertas 5-7.
- pruebas.md: nota de cabecera (IDs de Integración; igualdad exacta según el ADR); orden de CA-11b, 11c y 11d y de CA-26k, 26l y 32b; reescritos CA-12b (E y S), 17e (almacenamiento del dueño), 17g (con cifras y reserva en el GIVEN), 18 (sin el paréntesis), 18c (agua visible espera a la pregunta 5), 25 (sustratos de un mod), 26b, 26f (piedra que no cabe), 26h (cifras y bloqueado por necesidades), 26j (espera a vegetación), 26k (plantas de arranque), 29 (pila por sustrato), 31 (entrada y salida), 32 (qué hace nacer el montón) y 33 (una sola respuesta); nuevos CA-17h (cancelar durante el viaje), 31b (orden y operación que ya no es posible), 37 (transiciones de Estados sin criterio) y 26l (un montón no cambia el agua).

Huellas (git hash-object, de lo leído para la revisión, antes de corregir):
- docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md: 61c0008256d447a68edf48e82b35f064adb41c1a
- docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md: 5aec41a0f12cab549bc5376a86edbed817f892cf
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 4e7e5bec3307a0323f6d979f057d00af74dab441
- docs/10-sistemas/logistica/caminos/especificacion.md: b65d178498137cf8bb7d6baad4ea02907d5f4074
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: 777090c27c0e03fde6acdcbb24688844594ead09
- docs/10-sistemas/agua/hidrologia/especificacion.md: 7ee1758ef66b1d11a3e8f835307364ec2a56d828
- docs/10-sistemas/partida/tiempo/especificacion.md: 8439c6ecb02b25e1537715617aa44e88e3e5d7b1
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f522ec4049c02f2b4608e7ae7ab6f0f281724301
- docs/10-sistemas/mapa-de-sistemas.md: 923fd622f8048aa63f444b862154d79c38f43efa
- docs/00-vision/pilares.md: 07b9a9188859903235e865e40375d21cd824601e
- docs/00-vision/descripcion-del-juego.md: 76aede20f09485fb2f83f4eb0cde8fee4aed3260
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisiones del usuario aplicadas — 2026-11-26 (tras la tercera revisión)
Sesión aplicar-rev3. El usuario eligió la opción recomendada en todas las decisiones. El documento sigue en borrador y no cambia de estado.
1. **P5, agua visible (a).** La lámina del paso ≥ `profundidad_visible_min_m`; una celda con un montón con agua nunca es libre. Regla 9; CA-18c. Propuesta a terraformación (regla 5).
2. **P6, pasarela borrada (a).** La celda libre se busca después de borrar la pasarela y las celdas bajo su tablero valen si no tienen agua. Regla 9; CA-32c.
3. **P7, acopio lejano (a).** Cuarta manera de nacer: «en tránsito hacia el almacenamiento que declare su dueño». Regla 9; CA-18e.
4. **Decisión 4 (a).** El tramo que borra una pasarela suma el trabajo de desmantelar (F5 de caminos). Regla 9; CA-26m. Propuesta a caminos y terraformación.
5. **Decisión 5 (a).** Prioridad o filtro por recurso como requisito para `logistica/almacenamiento` (el residuo vegetal no desplaza la leña). Regla 10.
6. **Decisión 6 (a).** Lo que deja una planta retirada nace en tránsito y la obra lo lleva con su tramo de traslado. Regla 9 (excepción); CA-18f. Propuesta a terraformación (regla 13).
7. **Decisión 7 (a).** Propuesta a terraformación: el acopio admite la madera de cualquier obra cancelada. Regla 9; CA-26n.
8. **Decisión 8 (a).** CA-26j comprueba que la colonia inicial sostiene un ritmo de tala.
9. **Decisión 9 (a).** El factor de apilado de la leña y la madera es de `logistica/almacenamiento`. Regla 10.
10. **Decisión 10 (a).** Rangos seguros de las masas ceñidos a los físicos del texto: tierra 1300–1900, piedra 2500–2700, madera y leña 450–800, residuo 700–1000. Parámetros; CA-38.
11. **Decisión 11 (a).** El destino de un deterioro en una carga en tránsito lo decide `logistica/transporte`. Regla 11.
Preguntas abiertas en la especificación: ninguna (5, 6 y 7 pasan a «Resuelta»).
Para la sesión admin (documentos aprobados, no se tocan aquí): terraformación (regla 5: lámina ≥ `profundidad_visible_min_m`; regla 11: madera de una pasarela borrada; regla 13: tramos que esperan sin celda libre, y que lo de una planta retirada viaja con el traslado; acopio que admita la madera de cualquier obra cancelada); caminos (regla 12: «ya había entrado en el juego»; que borrar una pasarela con una obra mínima suma el trabajo de desmantelar); mapa de sistemas con las dependencias de recursos. Para `logistica/almacenamiento`: prioridad o filtro por recurso y dueño del factor de apilado. Para `logistica/transporte`: destino de un deterioro en tránsito.

## Comprobación ligera — 2026-11-26 — Verdict: APPROVED
Modo: lean · Sesión recursos-rev4, sin ventana · Revisor: comprobación única (sin especialistas: no hacían falta) · Bloqueos: 0 · Veredicto anterior resuelto: sí
Resumen: los cinco bloqueos de la tercera revisión están resueltos y las diez decisiones aplicadas son coherentes entre sí y con las aprobadas. No se buscaron hallazgos nuevos. El `estado:` sigue en `borrador`: lo decide el usuario.

Comprobado:
- Regla 14: la redacción coincide con `partida/tiempo` (reglas 10 y 12) y con la decisión 1(a); entradas, salidas y traspasos son una operación. CA-31 y CA-31b.
- CA-26b: ya no describe una pasarela en obra con madera consumida (caminos, regla 9). Coherente con regla 6d, Estados y Casos límite.
- Preguntas 5, 6 y 7: resueltas y recogidas en regla 9, Casos límite y CA-18c, 18e y 32c. Terraformación ya incluye la aclaración de agua visible (su regla 5), el acopio con la madera de cualquier obra cancelada, la pregunta 4 y la regla 11 alineada con caminos; caminos ya dice «ya había entrado» y el trabajo de desmantelar al borrar.
- Cifras: F1 = 5; F2 = 5200 kg y 90 kg; F3 (E = 15, libre = 12 y 10, reservable = 7, 5 y 7); F4 (120 − 80 = 40 = 30 + 4 + 6 + 0). Masas iniciales dentro de los rangos de la decisión 10; CA-38 con las fronteras correctas.

Corregido (una sola lectura):
- Dependencias, fila de terraformación: «Falta propagar» estaba obsoleto; queda solo lo que sigue pendiente (regla 13: lo de una planta retirada nace en tránsito).
- Regla 9, excepción de la pasarela: el paréntesis «(las celdas bajo su tablero)» se leía como una exclusión también al borrar; ahora remite a la pregunta 6.

Recomendaciones menores (las aplica la historia o la sesión que corresponda):
- Terraformación, regla 13 (admin): «directamente como montón suelto» debe pasar a «en tránsito, con el tramo de traslado de la obra» (decisión 6).
- Mapa de sistemas (principal): dependencias de vegetación, recolección, transporte, terraformación y caminos hacia recursos (aún en la lista de la sesión admin).
- `logistica/almacenamiento`: prioridad o filtro por recurso y dueño del factor de apilado; `logistica/transporte`: destino de un deterioro en tránsito. Se recogen al especificarlos.
- `colonos/necesidades` y `ecologia/vegetacion` tendrán que listar a recursos como dependencia al especificarse.

Decisiones pendientes para el usuario: ninguna.

## Aprobación del usuario — 2026-11-26 (tras la comprobación ligera)
- La comprobación ligera dio APPROVED (sin bloqueos). El usuario aprueba la especificación (estado: aprobado). Su `pruebas.md` sigue en borrador, como en caminos y generación.
- Quedan para otros subsistemas: filtro por recurso y factor de apilado (`logistica/almacenamiento`), destino de un deterioro en tránsito (`logistica/transporte`), y listar a recursos como dependencia en `colonos/necesidades` y `ecologia/vegetacion`.
- Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin.

## Cambios en modo admin — 2026-11-27 (decisiones de suelo, vegetación y almacenamiento)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 (opción recomendada en todas las preguntas de `mundo/suelo`, `ecologia/vegetacion` y `logistica/almacenamiento`; suelo P5). Sin /design-review; el estado no cambia.
- Regla 4, catálogo, Interacción, Dependencias y F1: el «atributo `suelo`» de la tierra pasa a dos atributos continuos, `mo_pct` y `ph`, con mezcla por media ponderada (el pH, por la media aritmética como aproximación).
- Catálogo: la `ceniza` lleva la etiqueta `enmienda`.
- Regla 9: la celda libre excluye también las celdas de un almacenamiento; la excepción de las plantas retiradas cita la regla 13 de `logistica/almacenamiento` (al más cercano entre la celda libre y un almacenamiento con hueco; si empatan, el almacenamiento). Igual en el caso límite de los montones de una huella.
- Regla 10: las cantidades de una planta (madera, leña, residuo) dependen de su tamaño y estado, según F11 de vegetación; ya no es un contrato provisional.
- pruebas.md: CA-08c y CA-08d (atributos continuos y etiqueta), CA-18g y CA-18h (destino y cantidades de las plantas), CA-21d (celda libre sin almacenamientos).

## Cambios en modo admin — 2026-11-27 (decisiones de las primeras revisiones)
Sesión principal en modo admin (admin15), con las decisiones del usuario del 2026-11-27 sobre las primeras revisiones de suelo, vegetación y almacenamiento (opción recomendada en todas). Sin /design-review; el estado no cambia.
- Regla 8: el traslado de lo reservado o comprometido lo hace el acopio **o el almacenamiento** que pisa una obra (regla 14 de `logistica/almacenamiento`).
- Regla 9: no hay montón en una celda con acopio ni en una celda de un almacenamiento. El párrafo de las plantas retiradas dice «Aplicado en `mundo/terraformacion`, regla 13».
- Regla 9 (nuevo): el residuo de una tala que queda en un montón se pudre y devuelve su materia orgánica al suelo. La tasa es de `ecologia/vegetacion`. No es un deterioro (regla 11): sale como «devuelto al mundo» en una forma de la lista de `data/` que añade vegetación. Se actualizan la tabla de recursos y el caso límite del residuo sin sumidero.
- pruebas.md: CA-39 (pudrición del residuo en un montón) y CA-40 (almacenamiento pisado por una obra).
- Para la principal: la forma de devolución nueva (nombre e ID) y la tasa de pudrición las fija vegetación; el residuo guardado en un almacenamiento sigue sin sumidero en el MVP (no se ha decidido otra cosa).

## Cambio aprobado por el usuario (2026-11-27)
Sesión principal en modo admin, consecuencia de las decisiones del usuario («recomendadas en todas») sobre el borrador de `colonos/necesidades` (preguntas 4 y 5). Sin /design-review; el estado sigue siendo aprobado.
- Regla 12: se añaden `comida` (kg, etiqueta `alimento`) y `ceniza` (m³, etiqueta `enmienda`) como recursos mínimos del MVP que define necesidades. Quemar leña es un solo comando que consume leña y produce ceniza; la ceniza queda en montón suelto, sin almacenarse.
- Resumen, regla 11, tabla de fuentes y sumideros, inventario y dependencias: ajustados a los dos recursos nuevos.
- Por qué: necesidades los necesita para el hambre y el calor, y recursos pide que los defina quien los usa.
- Queda sin fijar: la masa de la ceniza y los umbrales de montón de `comida` y ceniza (ver el informe de propagación).

## Cambio aprobado por el usuario (2026-11-27), decisiones de la propagación de zonas, obras y necesidades
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-27 sobre los puntos que dejó el informe de propagación. Sin /design-review; el estado sigue siendo aprobado.
- Masa de la ceniza: 600 kg/m³, provisional hasta el soak (nueva fila en Parámetros; regla 12).
- **Sin umbral mínimo de montón** (decisión del usuario, distinta de la recomendación: «cualquier cosa, por mínima que sea, ya forma montón, para que el jugador siempre tenga feedback visual de lo que ocurre»): para todos los recursos, cualquier cantidad > 0 forma un montón visible. El parámetro `umbrales_monton_m3` pasa a llamarse `escalones_monton_m3`: solo gradúa el tamaño y nunca decide si hay montón. `comida` y ceniza usan el escalón pequeño hasta declarar los suyos. Ajustados Parámetros y Requisitos visuales; CA-29 y CA-34 usan el nombre nuevo.
- Las etiquetas `alimento` y `enmienda` se añaden a la lista de etiquetas de uso de `data/`.
- Ceniza sin almacenamiento ni reserva en el MVP, aceptado: su uso llegará con procesos o el compost.
- pruebas.md: CA-41 (comida y ceniza en el catálogo; masa de la ceniza) y CA-42 (montón con cualquier cantidad).

## Cambio aprobado por el usuario (2026-11-27), enlaces de dependencias
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»). Sin /design-review; el estado sigue siendo aprobado.
- Dependencias: `construccion/obras` pasa de «Sin especificación» a enlace (borrador); la fila de `logistica/almacenamiento` y `produccion/zonas` enlaza sus especificaciones (almacenamiento aprobada; zonas borrador).