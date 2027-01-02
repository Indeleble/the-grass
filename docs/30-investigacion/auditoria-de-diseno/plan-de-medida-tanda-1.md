---
titulo: Plan de medida de la tanda 1 (suelo que se sella y suelo que guarda agua)
sistema: investigacion
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/30-investigacion/auditoria-de-diseno/cambios-pendientes-a-especificaciones.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-lavado-de-ladera.md
  - docs/30-investigacion/auditoria-de-diseno/paso-3-suelo-que-retiene-agua.md
  - docs/30-investigacion/spike-agua-fotogramas-optimizacion.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
---
# Plan de medida de la tanda 1

Qué se mide antes de aplicar las filas 2, 3 y 4 de `cambios-pendientes-a-especificaciones.md`. La fila 1 (zanja a nivel) no pide medida. Aún no se ha medido nada. [cálculo]: a mano, con las fórmulas escritas. [estimado]: sin comprobar.

## Lo que se ha visto al preparar el plan
1. **El juego no sirve todavía para medir esto.** En la partida no llueve (`AbsentRain`), nadie entrega al agua los datos del suelo y el agua en la tarjeta gráfica rechaza la humedad. SimCli solo da el tiempo medio por paso, sin lluvia. Hace falta un prototipo.
2. **«Corre el 30 %» y «25 %» no son lo mismo.** El 25 % del ADR-0001 es una tormenta de 20 mm que corre entera en la cuarta parte del mapa. Aquí correría una lámina fina en todo el suelo desnudo: 3 mm en una tormenta media, 7 en una de otoño, 16 en la mayor de un año normal y 26 en la mayor de uno húmedo [cálculo].
3. **Puede ser mucha agua para el río.** Con el valle entero desnudo, una tormenta media soltaría unos 53.000 m³ y una de otoño, 114.000. La crecida de primavera aporta 10.218. Es un máximo: no cuenta lo que se infiltra por el camino [cálculo].
4. **El sellado puede deshacerse solo.** La regla limita la lluvia que entra, pero no el agua que ya corre: en grava, esa puede volver a entrar a unos 127 mm por hora si hay hueco [cálculo]. Se miden dos variantes: **S**, se sella solo para la lluvia; **T**, también para el agua que corre ese día.
5. **No queda memoria para otra capa completa:** la rejilla usa 128 de 128 MB (ADR-0008, nota del 2026-12-24).

## Preguntas, métricas y umbrales
Los umbrales son propuestas y se fijan con el sí del usuario **antes** de medir; después no se mueven.

| | Pregunta | Métrica | Umbral |
|---|---|---|---|
| P1 | ¿Son buenas las cifras de 10 y 40 mm? | Parte de la lluvia de un año normal que sale de la ladera; desnuda y cubierta, en cada sustrato | Desnuda, 20–40 %. Cubierta, ≤ 5 %. Agua perdida o creada: 0 |
| P2 | ¿Cuánto frena el juego una tormenta? | Segundos reales de la tormenta de 3 h más 1 h de bajada, con 10 ms de agua por fotograma; duración de los fotogramas | Mayor de un año normal: ≤ 40 s (lo que hoy cuesta el caso del 25 %). Mayor de uno húmedo: ≤ 75 s. Nunca por debajo de 1x (2,4 pasos por segundo). Fotograma: mediana ≤ 16,9 ms, p95 ≤ 20 |
| P3 | ¿Inunda de más? | Celdas del rellano de inicio con agua visible que llega del río; parte de la vega inundada y horas que dura | Rellano: 0 celdas en un año normal (contrato F6). La vega es un dato, para que decida el usuario |
| P4 | ¿Se nota el suelo rico? | Días naturales de más que aguanta verde un bancal del 4 % frente a uno pobre; días con humedad sin riego | Ladera ≥ 5 y vega ≥ 4 (en papel, 7 y 6). Sin riego, ladera ≥ 5 (en papel, 9) |
| P5 | ¿Cuánto cuesta que la retención cambie con el suelo? | Tiempo de recalcularla en todo el mapa y de subirla a la tarjeta gráfica; trozos que cambian al día | ≤ 5 ms de los 50 del cierre del día; subida ≤ 1 ms por fotograma |
| P6 | ¿Protege bien la cubierta seca, con un 30 % menos de evaporación? | Agua en suelo y acuífero al acabar el año, cubierto y desnudo | Cubierto nunca guarda menos. Los días de más son un dato |
| P7 | ¿Cabe guardar ramas y restos solo donde los hay? | MB según la parte del mapa con restos: 1, 5, 17 y 100 % | ≤ 4 MB en una partida normal. Con unos 6 bytes por casilla, se supera hacia el 17 % del mapa [cálculo] |

**Qué se hace con el resultado**
- **P1:** se prueban 5, 10, 15 y 20 mm en desnudo; 30, 40 y 50 en cubierto; y 25 en desnudo y rico. Si varias parejas cumplen, gana la más cercana a 10 y 40. Si solo cumple T, se pregunta: cambia la segunda infiltración de F2.
- **P2 o P3 no cumplen:** se repiten con la lámina que P1 dice que corre de verdad. Si siguen fallando, se sube el tope en desnudo sin salir de la banda de P1. Si no hay valor que cumpla todo, no se aplica y decide el usuario.
- **P5 no cumple:** se prueba a recalcular una vez por estación.

## Escenarios y semillas
- **Lluvia:** la de `mundo/clima` (298 mm en 21 tormentas, variación 0,6, de 1 a 3 h), 15 días por estación. Semillas 1 a 20, diez años cada una; años normales, secos y húmedos por separado.
- **Ladera** (P1, P4, P6): 100 m de ladera y 20 m de vega. Pendientes de 3°, 12° y 20°; grava, arena, limo y arcilla, y grava sobre roca; cubierta 0, 50 y 100 %; materia orgánica inicial y 4 %. Siempre frente a la regla de hoy, con la misma lluvia.
- **Valle del juego** (P2, P3): semilla 1 a 4 km, con su agua asentada y el río en primavera. Láminas de 3, 7, 16 y 26 mm, en 1 y en 3 h. P3 se repite con las semillas 2 y 3. Es el peor caso: todo desnudo y sin infiltrar.
- **Control:** se repite la tormenta de 20 mm al 100 % del spike anterior (semilla 42). Debe dar el mismo hash (`…784609`) y 127 ms por paso ± 10 %. Si no, la máquina no está en condiciones y no se mide.

## Con qué se mide
**Sin código nuevo** (se compila el banco y se cambia un dato en una copia):
- **Primer vistazo a P2:** `prototypes/spike-agua-fotogramas-optimizacion` ya reparte tormentas entre fotogramas. Basta cambiar `lamina_tormenta_mm` en `agua.params.json`. Usa un valle inventado y el agua de entonces, así que orienta, pero no decide. Se lanza con `run-render.ps1`; `medir.ps1` no, porque hace commits solo.
- **P7:** es una cuenta, sin máquina.

**Con prototipo desechable**, en `prototypes/spike-sellado-del-suelo/` (carpeta nueva, sin tocar `src/`):
- `sim/` (P1, P4, P5 y P6): parte de `Ladera.cs` y `Nucleo.cs` de `spike-humedad-acuifero-b`. Se añaden el tope por tormenta, las variantes S y T, la materia orgánica, la cubierta seca y el año de lluvias.
- `godot/` (P2, P3 y la subida de P5): sigue el modelo de `tests/WaterGpu.Harness/ValleyCostCases.cs`, que ya crea el valle de la semilla 1. Usa el agua actual del juego, que admite lluvia uniforme, y añade el reparto entre fotogramas y el recuento de celdas inundadas.

Además, `scripts/`, `resultados/` y un `README.md` con su sección `## Destino`. El informe iría en `docs/30-investigacion/spike-sellado-del-suelo.md`. En total, unos 8 archivos de código. La fila de `prototypes/indice.md` la escribe la principal.

## Orden y tiempo de máquina [estimado]
| Paso | Tiempo | Máquina |
|---|---|---|
| 1. Control y primer vistazo a P2: 6 casos, 2 pasadas | 45 min | En reposo, con ventana |
| 2. P1, P4 y P6: ladera, 200 años por caso | 30–60 min | Procesador; puede ir con otras tareas ligeras |
| 3. P5: recalcular y subir | 15 min | En reposo |
| 4. P2 y P3: valle del juego, 8 casos, 3 pasadas, y semillas 2 y 3 | 1,5–2 h | En reposo, con ventana |
| 5. Repetir el 4 con la lámina real, si hace falta | 1 h | En reposo |

Total: de 3 a 5 horas, 2,5 a 4 de ellas sin compilar ni jugar a la vez. Se dan la mediana y el p95, con el reloj y la temperatura de la tarjeta gráfica. Cada caso de P1 se ejecuta dos veces y debe dar lo mismo.

## Lo que este plan no cubre
- El coste final dentro del juego: se repite cuando haya lluvia, humedad en la tarjeta gráfica (hidrología 039a a 039e) y reparto entre fotogramas (046b).
- Verter el exceso de lluvia casilla a casilla (ADR-0013, criterio 10): se estima en un 3–5 % más y sigue pendiente.
- El lavado de la tierra fértil (fila 5), otras tarjetas gráficas y mapas de 8 km.

## Preguntas abiertas
1. **Decidido (2027-01-01):** valen los umbrales de la tabla.
2. **Decidido (2027-01-01):** se crea `prototypes/spike-sellado-del-suelo/`, con P1 a P7.
3. **Decidido (2027-01-01):** la lluvia puede sacar el río a la vega en un año normal, sin llegar nunca al rellano de inicio.

## Decisiones tras la primera pasada (2027-01-01)
- El agua que ya corre puede infiltrarse (variante S): el sellado solo frena la lluvia que cae.
- Se acepta que la arcilla cubierta en pendiente escurra un 5,5 %.
- La cubierta seca solo protege del sellado; no hace que el suelo trague como con planta viva.
- El suelo rico tiene que notarse en todos los sustratos. Antes, investigar con datos reales cuánta materia orgánica puede tener un suelo y cómo cambia lo que retiene (la grava es difícil de mejorar).
- **2027-01-02:** el sellado no entra en el juego hasta acelerar el agua y volver a medir.
- **2027-01-02:** el repaso del suelo es un barrido continuo, un trozo en cada paso de simulación (orden y tamaño fijos, sin tirones), y se optimiza al máximo.
- **2027-01-02:** la inundación medida es demasiada. El juego es un reto de gestión del agua: tormentas pequeñas al principio; con la regeneración vegetal, el suelo guarda más, fuentes y río llevan más y más tiempo, y llueve algo más. Hay que volver a fijar las tormentas y repetir P2, P3 y el sellado con ellas.
- **2027-01-02:** el agua que añade la materia orgánica depende del suelo (grava 2, arena 8, limo 7, arcilla 3 mm por punto y metro) y el compost se ajusta a lo real (`materia-organica-y-agua-del-suelo.md`, preguntas 1, 2 y 4: A).
- **2027-01-02:** la materia orgánica que puede alcanzar el jugador tiene un tope del 6 % (media de un metro), con el óptimo en el 4 %. No afecta a la generación del mapa.
