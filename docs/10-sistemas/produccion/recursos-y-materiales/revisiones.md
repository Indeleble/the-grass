---
titulo: Revisiones — Recursos y materiales
sistema: produccion/recursos-y-materiales
estado: borrador
fecha: 2026-11-26
relacionados: [./especificacion.md, ./pruebas.md]
---

# Revisiones — Recursos y materiales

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
