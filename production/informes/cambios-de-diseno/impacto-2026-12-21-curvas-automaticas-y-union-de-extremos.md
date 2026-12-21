# Impacto del cambio de diseño: curvas automáticas, curva mínima, nodo que parte el redondeo y unión de extremos

Origen: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada; regla 11 «Trazar») · Fecha: 2026-12-21 · Modo diario: **solo propuesta, no se ha editado ningún documento aprobado** · Entrada: `--propuesta`
Decisiones del usuario que lo motivan: memoria `project_curvas_automaticas_decision` (2026-12-21), la respuesta a la pregunta del nodo enganchado (CA-H043-5b, 2026-12-21) y el umbral de la historia 069 (superficies que se tocan, 1,5 m, 2026-12-21).

## Resumen del cambio
| # | Cambio | Dónde |
|---|---|---|
| C1 | Una curva generada automáticamente (el redondeo de un quiebro del modo recto, 039) crea **dos nodos**: uno donde empieza y otro donde acaba, para poder borrar o editar solo ese tramo | spec regla 11 (línea 248); ADR-0016 D3/D10; caminos regla 1 |
| C2 | La herramienta recta genera la **menor curva posible**; las curvas reales son otra opción (modo curva, 051). En un quiebro los vértices interiores se unen con rectas formando un único ángulo y el borde exterior es la curva | spec regla 11; pruebas I6, CU-11; `[PREGUNTA]` (ver abajo) |
| C3 | Un clic intermedio enganchado a un nodo existente **parte el redondeo**: el camino pasa exactamente por el nodo y cada lado se redondea por separado | spec regla 11 (imán y uniones especiales); 043 |
| C4 | Unión de extremos: un extremo de trazo cuya superficie toca la de otro camino (distancia al eje ≤ (w₁+w₂)/2, p. ej. 1,5 m) se une a él | spec regla 11, uniones especiales (líneas 251-252); ADR-0016 D10 (enganche del dominio, línea 147); caminos regla 1 |

Secciones sin cambios: imán (candidatos, distancias), guías de alineación, edición (regla 15), pasarelas, alzado.

## Revisados y afectados
Revisados: 1 especificación de interfaz, 1 de caminos, 1 ADR (0016) y su registro de TR, `pruebas.md`, el glosario y las fichas de la épica. Afectados: 3 documentos aprobados (spec de trazado, ADR-0016, `pruebas.md`) y la spec de caminos por revisar; 6 historias. No he revisado en este informe los ADR que citan la representación de la red (ADR-0015, 0017) ni los tests de `tests/`: **no verificado**, se mira al reescribir cada historia.

## Probablemente obsoleto 🔴
- **Spec regla 11, línea 248, «Cada clic añade un nodo.»** C1 la amplía: ya no es solo un clic un nodo.
- **Spec regla 11, líneas 251-252.** Hoy: un extremo a menos de `separacion_nodos_min_m` de un nodo ajeno sin enganche no es construible; si las bandas se tocan sin ir a lo largo, «es un solape (no construible)». C4 distingue: si es el **extremo** del trazo lo que toca la banda, se une; si es un tramo paralelo, sigue siendo solape.

## Revisar ⚠️
**Especificaciones**
- `logistica/caminos`, regla 1 (uniones; líneas 74 y 79): fija cuándo un trazo se une a un nodo y qué hace un extremo cerca de un tramo. C1 y C4 la tocan. Es aprobada: se propone en modo admin tras decidir.
- `pruebas.md` I6 (línea 293) «un quiebro se redondea con ese radio» y I10: C2 (curva mínima, ángulo único en el interior) los modifica; **CU-11** y la fila de la línea 316 («quiebro de 90° y de 45° → curva de radio mínimo») deben decir qué sale ahora.
**ADR**
- ADR-0016 D10 (línea 147), «enganche del dominio… unión cerca del extremo de un tramo»: ampliar con C4. D3 (red y muestreo): con C1 las curvas generadas pasan a ser tramos propios entre nodos, no solo muestreo dentro de un tramo; comprobar el efecto en el hash y el guardado (más nodos y tramos por trazo). No sustituye al ADR: es una ampliación.
**Historias** (marcar para `/story-readiness`)
| Historia | Estado | Qué reescribir |
|---|---|---|
| 039 (hecha) | Hecha | Su redondeo hoy no crea nodos: C1 es una historia nueva sobre ella, no un cambio de la 039 |
| 043 | Lista (esperaba la decisión) | CA-H043-5b ya recoge C3; falta citar la 069 en CA-H043-6 |
| 050 | Implementada | Un punto con ancla parte el redondeo: el ensamblador debe emitir dos curvas; ya anotado como nota de la previa r551 |
| 051 | Bloqueada (050) | CA-H051-7: el modo curva no deja quiebros sin redondear |
| 069 | Lista condicionada | Su condición era este cambio de ADR-0016 D10 y regla 11: queda desbloqueada cuando se aplique C4 |
| **nueva** | por escribir | «Los redondeos automáticos crean nodos de inicio y fin» (C1) y «curva mínima: ángulo único en el interior» (C2) cuando se resuelvan las `[PREGUNTA]` |

## Choques que tienes que decidir (`[PREGUNTA]`)
1. **C1 contra `separacion_nodos_min_m` (2 m, I5).** Un redondeo con el radio mínimo puede tener un arco más corto que 2 m: sus dos nodos de inicio y fin estarían a menos de 2 m y la regla los rechazaría. Opciones: exceptuar los nodos de curva generada de I5; o que el redondeo solo cree los dos nodos cuando el arco mida ≥ 2 m, y si no, nodo único en el vértice. **Resuelta por el usuario el 2026-12-21: un solo nodo en el vértice si el arco mide menos de `separacion_nodos_min_m`; dos nodos si mide esa distancia o más. Sin excepción en I5 y sin cambiar el radio mínimo.**
2. **C2: qué es «borde interior recto y borde exterior curvo».** El camino tiene un eje; «interior» y «exterior» son los bordes de la banda. Si el interior es una recta con un solo ángulo, el eje deja de ser un arco y pasa a ser una poligonal con esquina viva: eso contradice el radio mínimo de la banda (I6) y el motor de piezas actual (`StripRing`), que parte del eje redondeado. **Resuelta por el usuario el 2026-12-21: solo cambia el dibujo del borde.** El eje sigue siendo el arco de radio mínimo (nada cambia en la red, el guardado ni el hash, y I6 no cambia); el borde interior de la banda se dibuja como una esquina recta con un único ángulo y el exterior mantiene la curva. Es un cambio de forma de la superficie (`StripRing`, `PlanPieceMesh`; presentación y piezas de la simulación), no de la geometría del camino: se redacta como historia nueva y un párrafo en «Requisitos visuales» de la spec, no en I6 ni I10. Pendiente de redactar el texto exacto.
3. **C1 y el guardado/hash.** Más nodos y tramos por trazo cambian el contenido guardado y el hash. Es de simulación: necesita el ADR-0016 D3 y una historia con soak, no solo texto de interfaz.

## Cambios propuestos en documentos aprobados (listos para modo admin; C2 queda fuera hasta resolver la pregunta 2)
**Spec `especificacion.md`, regla 11, línea 248**
- Antiguo: «Cada clic añade un nodo.»
- Nuevo: «Cada clic añade un nodo. Cuando la herramienta genera una curva por sí misma (el redondeo de un quiebro en modo recto), añade además un nodo donde la curva empieza y otro donde acaba, para que el jugador pueda borrar o editar solo ese tramo generado (decisión del usuario, 2026-12-21). `[PREGUNTA: aplicada la recomendada: si el arco mide menos de separacion_nodos_min_m se crea un solo nodo en el vértice]`»
**Spec regla 11, imán o «Clic sobre lo propio» (tras la línea 232)**
- Añadir: «Un clic intermedio de un trazo recto enganchado a un nodo (o a un tramo) existente parte el redondeo del quiebro: el camino pasa exactamente por ese nodo y cada lado se redondea por separado con el radio mínimo (decisión del usuario, 2026-12-21).»
**Spec regla 11, uniones especiales, línea 251**
- Antiguo: «Un punto colocado o un extremo de trazo a menos de `separacion_nodos_min_m` de un nodo que no es el suyo, sin que el imán lo haya enganchado (…), no es construible (`separacion_nodos`).»
- Nuevo: se mantiene y se añade debajo: «Un extremo de trazo cuya superficie toca la de otro camino (su eje a una distancia ≤ la mitad de la suma de los dos anchos) se une a él, aunque el imán esté suspendido, siempre que no haya un nodo a menos de `separacion_nodos_min_m` (entonces se aplica la regla anterior). Un tramo que va junto a un camino sin que su extremo lo toque sigue la regla del solape (decisión del usuario, 2026-12-21).»
**ADR-0016 D10, línea 147 (enganche del dominio)**
- Antiguo: «…unión cerca del extremo de un tramo, reutilizar un camino paralelo…»
- Nuevo: «…unión cerca del extremo de un tramo, **o de un extremo de trazo cuya superficie toca la de otro camino (umbral: distancia al eje ≤ (w₁+w₂)/2, que sale del ancho de cada tipo en `data/`, no un valor fijo)**, reutilizar un camino paralelo…» Entrada en el historial del ADR (modo admin).
**`pruebas.md`**: añadir un caso al CU-11 y a la fila de la línea 316: «un quiebro enganchado a un nodo no se redondea por encima de él: el camino pasa por el nodo»; I6 e I10 sin cambio hasta resolver la pregunta 2.

## Resolución propuesta de cada caso (para tu respuesta)
- Spec de trazado, ADR-0016, `pruebas.md`: **[A] dejar redactado para aplicar en modo admin** (C1, C3, C4 ahora; C2 cuando contestes la pregunta 2).
- `logistica/caminos` regla 1: **[D] después**, junto a C1 una vez resuelta la pregunta 3.
- Historias 043, 050, 051, 069: marcar para `/story-readiness` tras aplicar. Historias nuevas de C1 y C2: no se escriben hasta resolver las preguntas.
- Revisión técnica del `technical-director`: **NOT ASSESSED** (no se ha lanzado; ADR-0016 afectado). Conviene antes de aplicar.

Verdict: **COMPLETE** (informe guardado; sin cambios en documentos aprobados).
