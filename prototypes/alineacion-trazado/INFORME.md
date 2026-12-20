<!-- PROTOTIPO DESECHABLE — NO PARA PRODUCCIÓN -->
# Informe del prototipo: guías de alineación del trazado

Fecha 2026-11-28 · sesión `proto-alineacion` · base v1.1 · **Veredicto: PROCEED definitivo** (el usuario probó el prototipo el 2026-11-29: tiempo, comprensión y ruido visual OK; C1, C9 y C10 cerrados). Los ajustes listados siguen vigentes.

## Qué se construyó
Prototipo 2D cenital jugable (`README.md`: ejecución y teclas). Trazar con imán a nodos y tramos, recto y libre; cuatro guías: paralela a una distancia, perpendicular, ángulo por pasos, ángulo o distancia escritos (J) o bloqueados (K). Comprueba separación de nodos, solape de bandas y radio mínimo de curva. Alturas (reglas 1 a 4) no modeladas.

## Resultados medidos (entrada real inyectada, ±3 px de ratón)
Registros en `resultados/`, capturas en `capturas/`.

| Criterio | Con guías (`auto-guias.txt`) | Sin guías, 4 semillas (`auto-base*.txt`) |
|---|---|---|
| C2 distancia R1 ≤ 0,05 m | 0,000 m (a la primera, J escrito y bloqueado) | 0,06 / 0,39 / 0,23 / 0,28 m: 1 de 4 cumple, de milagro |
| C3 ángulo R1, R2, R3 ≤ 0,5° | 0,00° en los tres | R2: 0,55–3,12°; R3: 0,10–1,59°; R1: 0,18–0,58° |
| C4 inicio de R2 sobre el tramo | 0,000 m | 0,000 m (lo da el imán) |
| C5 sin rechazos | 0 | 0 |
| C6 la base falla ≥ 2 de 3 retos | — | Cumplido: 0/3, 1/3, 0/3, 1/3 retos superados |
| C7 libre + paralela | **Falla con la distancia sin bloquear** (desviación 1,00 m: el temblor cruza el medio paso de 1 m); **cumple con K** (0,000 m) | 0,3–0,7 m |
| C8 imán | Perpendicular acaba en otro camino: a 0,0000 m del tramo, en el cruce. Un nodo cercano gana a la guía (por diseño) | — |
| Otros | Bloqueo de ángulo y de distancia mantienen el valor con el cursor lejos; ángulo escrito exacto; paralela a 2 m rechazada por solape; herramienta cerrada sin guías | — |

Gestos mínimos por reto: R1 5 (R, Z, clic, clic, Intro), R2 3 con la perpendicular automática (clic, clic, Intro) o 4 con Y, R3 4 (clic, Mayús, clic, Intro). Es el mínimo posible, no el tiempo de un jugador.

## Lo que NO se pudo comprobar sin el usuario
- **C1** tiempo real de una persona (< 20 s) y **C9** comprensión sin texto: el prototipo está listo, no hay datos.
- **C10** ruido visual: hay un problema visible (abajo).
- `godot-mcp` `run_project` pidió confirmación al usuario y, sin usuario, se canceló: no se usó `simulate_input` del MCP. En su lugar, el ejecutor del propio prototipo inyecta eventos reales de ratón y teclado y hace las capturas; no es la prueba por MCP.

## Hallazgos de diseño
1. **Las guías funcionan donde el imán solo no llega:** distancia y ángulo exactos con 5 o menos gestos; la base sin guías falla con una imprecisión de ratón de 3 px.
2. **El paso de distancia sin bloquear no sirve para trazo libre** (±0,5 m de temblor salta de paso). En libre hay que bloquear (K) o escribir antes de trazar.
3. **Ángulo, de qué es relativo:** la spec no lo dice. Aquí es relativo al tramo donde empezó el trazo, o al eje X si empezó libre; con Mayús sobre una carretera inclinada sale «15°» respecto al eje, no al camino. Probable confusión: mostrar la referencia (el tramo se resalta si es relativo a él) y decidir si el 0° es el tramo o el norte.
4. **Una sola guía gana.** Prioridad probada: bloqueada o escrita > tecla mantenida (Mayús) > tecla alternada (Z, Y) > automática. Mayús mantenida le quita la exactitud a la paralela mientras se pulsa; la suprimida solo deja la referencia tenue. Alternativa no probada: intersección de dos guías (paralela ∩ ángulo).
5. **Imán con guías:** nodo > cruce de la guía con un tramo > pie en el tramo (pegado a la regla 11: un nodo gana a un tramo). El cruce guía–tramo da la unión en T exacta. Un nodo a menos de `distancia_iman_px` saca el punto de la guía (la línea se marca «torcida» en el código, sin indicarlo visualmente aún).
6. **Perpendicular automática** (desde un tramo con el primer punto enganchado, captura a 4°): funciona con el cursor desviado 1,8°; riesgo de ruido si se activa con otras guías. Parámetro `activacion_automatica_perpendicular`; F9 la apaga.
7. **Ruido visual:** las líneas de guía son infinitas y cruzan todo el mapa (capturas 01, 06, 09). Proponer limitarlas a unas decenas de metros desde el punto con desvanecimiento. Con un icono por guía (forma + color + patrón de trazo) cada una se distingue sin color.
8. Texto de rechazo («solape», «separacion_nodos») junto al punto: útil, pero es texto; la spec ya lo exige con icono.

## Dónde caben en acciones y teclas existentes (contexto Trazar, nivel 4)
Libres en Trazar y sin choque (comprobado contra la tabla de la regla 19 de `camara-y-controles`): **Z** paralela, **Y** perpendicular, **K** bloquear o soltar, **J** escribir valor, **Mayús** (mantener) ángulo por pasos. Puntos de choque:
- **Cifras para escribir un valor chocan con 1 2 3 (velocidades globales)**: se necesita campo de texto exclusivo (regla 15; como `N` escribir altura). El prototipo captura las cifras al pulsar J.
- **Mayús+rueda y Mayús+AvPág/RePág ya son límite de pendiente**: Mayús mantenida solo para el ángulo está libre, pero Mayús+rueda con guía de ángulo activa es ambiguo (¿paso de ángulo?). Decidir.
- **Mayús+clic** en Selección (consultar) no actúa con herramienta activa (regla 14): sin choque.
- **K y J son de Editar** (dividir, reunir): distinto contexto de nivel 4, sin choque simultáneo, pero la misma tecla significa cosas distintas según la subherramienta: aceptable.
- **Y y Z cambian de sitio en QWERTZ:** por letra (regla 20), pero una distribución distinta las deja lejos; o asignarlas por posición.
- **Esc/clic derecho** = volver: el prototipo suelta primero la guía y el bloqueo, y después cancela el trazo; encaja con la cadena de «volver» (regla 2b) como un escalón más.
- Alt (suspender imán) no suspende las guías: tener una acción de suspender guías (o solo Esc) es una decisión abierta.
- Pasarela (subherramienta 4) usa el imán de Trazar: las guías también podrían servir ahí; no probado.

## Cambios propuestos a la especificación de herramientas de trazado (propuesta, no edición)
1. Regla 10/11: añadir «Guías de alineación» como parte de Trazar (y propuesta para Pasarela y mover nodo en Editar): paralela, perpendicular, ángulo por pasos, valor escrito y bloqueo. Solo de interfaz, solo con la herramienta abierta.
2. Regla 11: orden del punto resuelto = punto bajo el cursor → guía activa → imán (nodo > cruce guía–tramo > pie en tramo). Una sola guía gana, con la prioridad de arriba. Restricciones (radio mínimo, separación, alturas) se aplican al punto final como siempre.
3. Parámetros nuevos (`data/`): `paso_angulo_grados` (15), `paso_distancia_guia_m` (1), `captura_angulo_automatica_grados` (4), `longitud_visible_guia_m`.
4. Requisitos visuales: una forma, un color y un trazo de línea por guía; icono con el valor junto al punto; candado cuando está bloqueada; línea corta con desvanecimiento; la referencia resaltada; la guía suprimida solo tenue.
5. Regla 2c / accesibilidad: todo es por pulsación (Mayús mantenida tiene alternativa de alternar, como el imán).
6. Teclas (regla 19 de `camara-y-controles`): añadir a Trazar Z, Y, K, J y Mayús, con el choque de las cifras resuelto con campo de texto.
7. Decidir: referencia del ángulo (tramo o norte), si la perpendicular automática existe, si hay bloqueo de la distancia por defecto en el trazo libre.

## Fila propuesta para `prototypes/indice.md`
| `alineacion-trazado` | ¿Las guías de alineación hacen que trazar con precisión sea rápido y se entienda? | PROCEED definitivo (prueba del usuario 2026-11-29: tiempo, comprensión sin texto y ruido OK) | 2026-11-28 | Godot 2D, base v1.1 |

## Veredicto: PROCEED definitivo
Con guías, precisión exacta con 3–5 gestos; sin ellas falla. La prueba del usuario (2026-11-29) confirma la hipótesis de los 20 s y de la comprensión sin texto, y el ruido visual es aceptable. Para la especificación quedan por resolver 2 (libre sin bloquear), 3 (referencia del ángulo) y 7 (líneas infinitas).

## Destino
Escrita el 2026-12-19 (sesión r413, `.claude/rules/spikes.md`; hallazgo 8 de `production/informes/revisiones/previa-r413-historias-caminos.md` y H1 y H8 de `auditoria-spikes-2026-12-19.md`). Los hallazgos 2, 3 y 7 se cerraron el 2026-11-29 (A1 a A4) y están en `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md`, regla 11 «Guías de alineación» (líneas 232-237). Historias de `production/stories/herramientas-de-trazado/`.

| Id | Decisión | ADR o especificación (ruta:ancla) | Épica | Historia(s) | Estado |
|---|---|---|---|---|---|
| L1 | Guías de alineación como parte de Trazar: paralela, perpendicular, ángulo por pasos, valor escrito y bloqueo (cambio propuesto 1) | `herramientas-de-trazado` regla 11 «Guías de alineación»; ADR-0016 D10 | herramientas-de-trazado | 049 (lógica), 053 (en el valle), 054 (J) | A |
| L2 | Orden del punto resuelto: cursor → guía activa → imán (nodo > cruce guía–tramo > pie en el tramo) (cambio 2, hallazgo 5, C8) | regla 11 «Punto resuelto» e «Imán» | herramientas-de-trazado | 043, 049 (CA-H049-3) | A |
| L3 | Una sola guía gana: bloqueada o escrita > Mayús mantenida > Z, Y alternadas > automática; la suprimida, tenue (hallazgo 4). La intersección de dos guías no se adopta `[PREGUNTA: aplicada la recomendada: la regla 11 aprobada dice «una sola guía gana»; pendiente de preguntar al usuario, auditoría 3.4]` | regla 11 «Guías de alineación» | herramientas-de-trazado | 049 (CA-H049-2), 053 (CA-H053-2) | A |
| L4 | Parámetros (cambio 3): `paso_angulo_grados` 15, `paso_distancia_guia_m` 1, `captura_angulo_automatica_grados` 4, `longitud_visible_guia_m` 40, `activacion_automatica_perpendicular`; y los del imán | `herramientas-de-trazado` Parámetros; glosario (`angle_step_deg`, `guide_distance_step_m`, `auto_angle_snap_deg`, `guide_visible_length_m`, `auto_perpendicular_enabled`, `snap_distance_px`, `max_snap_distance_m`, `max_layout_m_per_px`) | herramientas-de-trazado | 042 | A |
| L5 | Líneas cortas con desvanecimiento, una forma, un color y un trazo por guía, icono con el valor y candado (A3; cambio 4, hallazgo 7) | regla 11, A3 (línea 236) | herramientas-de-trazado | 053 | A |
| L6 | Referencia del ángulo: el tramo donde empieza el trazo; libre, el norte; la referencia se resalta (A1; hallazgo 3) | regla 11, A1 (línea 234) | herramientas-de-trazado | 049 (CA-H049-1), 053 (CA-H053-2) | A |
| L7 | Distancia de la paralela por pasos y bloqueo con K (A2) | regla 11, A2 (línea 235) | herramientas-de-trazado | 049 (CA-H049-1 y CA-H049-5), 053 (K) | A |
| L8 | En trazo libre, la paralela sin bloquear no sirve: se bloquea o se escribe antes (A2; hallazgo 2, C7) | regla 11, A2 (línea 235) | herramientas-de-trazado | 049 (CA-H049-5 aplazado: el modo libre no tiene historia todavía) | B (epica aplazada: herramientas-de-trazado, fila pendiente «Modo libre en la herramienta de caminos» de «Para desbloquear») |
| L9 | Perpendicular automática desde un tramo con el primer punto enganchado, captura de 4°, desactivable (hallazgo 6) | regla 11, A2 | herramientas-de-trazado | 049 (CA-H049-4) | A |
| L10 | Valor escrito con J en un campo de texto propio y exclusivo (las cifras no cambian la velocidad); Intro aplica, Esc revierte (A4) | regla 11, A4 (línea 237); `camara-y-controles` regla 15 | herramientas-de-trazado | 049 (aplica el valor), 054 (el campo) | A |
| L11 | «Volver» suelta primero la guía y el bloqueo; Alt no suspende las guías | regla 11; `camara-y-controles` regla 19, Trazar (4) | herramientas-de-trazado | 049 (CA-H049-6), 053 (CA-H053-1) | A |
| L12 | Teclas en Trazar: Z, Y, K, J y Mayús mantenida, con alternativa de alternar (cambios 5 y 6); Mayús+rueda sigue siendo el límite de pendiente | `camara-y-controles` regla 19, fila Trazar (4) (línea 178); regla 2c | herramientas-de-trazado | 053 (Z, Y, K, Mayús), 054 (J) | A |
| L13 | Y y Z por letra o por posición en QWERTZ `[PREGUNTA: aplicada la recomendada: por letra]` | `camara-y-controles` reglas 19 y 20 (línea 199) | herramientas-de-trazado | 053 (CA-H053-1) | A |
| L14 | Nodo a menos de `distancia_iman_px` saca el punto de la guía; la línea se marca «torcida» (hallazgo 5) | regla 11 (línea 232) | herramientas-de-trazado | 049 (CA-H049-3), 053 (CA-H053-2) | A |
| L15a | Guías en Pasarela («propuesta sin probar»; H8 de la auditoría) | regla 11 (línea 239) | pasarelas | ninguna todavía | B (epica aplazada: pasarelas) |
| L15b | Guías al mover un nodo (Editar; «propuesta sin probar»; H8 de la auditoría) | regla 11 (línea 239) | herramientas-de-trazado | ninguna todavía | B (epica aplazada: herramientas-de-trazado, fila pendiente «Guías al mover un nodo», en la sección “Para desbloquear” de la épica herramientas-de-trazado) |
| L16 | C1, C9 y C10: tiempo, comprensión sin texto y ruido visual (prueba del usuario, 2026-11-29) | Datos de medida, ya aplicados en la regla 11 | — | — | N/A |
