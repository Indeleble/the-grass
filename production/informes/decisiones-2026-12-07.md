---
titulo: Decisiones del 2026-12-07 tras SP-6b y SP-8
estado: borrador
fecha: 2026-12-07
---
# Decisiones del usuario tras SP-6b y SP-8 (ronda 11)

Fuentes: `docs/30-investigacion/spike-rutas-b.md` y `spike-render.md`. Los ADR 0014, 0015, 0017, 0018, 0019 y 0028 siguen en borrador: estas decisiones se aplican en ellos al corregirlos, antes de aprobarlos.

| # | Decisión | Elegido | Efecto |
|---|---|---|---|
| R1 | Salidas al pico de rutas (ADR-0014 pregunta 9) | **Desfase por colono** en turno y ocio **+ paseo sobre un campo local de la casa** (segunda salida, elegida después) | Cambian colonos/trabajo y colonos/ocio (aprobadas): se tratan como propuesta con `/propagate-design-change`. D8 no cambia (sin búsquedas reanudables). Las peticiones de coste de logística no se tocan. |
| R9 | Cifras de frontera (SP-6b) | **Aprobadas como propuestas provisionales** | Cambio diario ≤ 25 ms; turno y franja: índices ≤ 5 ms; crecida general ≤ 200 ms a 4 km, como mucho una por lectura de la lámina; sin modelo exacto de aristas. |
| R2 | Pasillo mejorado (D6) | Tolerancia máxima **25 %** | Se fija como criterio; mediana ≤ 1,4 %. Sin HPA* por sentido. |
| R3 | Equipo de referencia | **El portátil, provisional** | Presupuestos con las cifras del portátil, marcadas provisionales, hasta tener otro equipo. ADR-0002 P9 sigue sin equipo definitivo. |
| R4 | Bloque de plantas (ADR-0018 D1) | **128 m** | `instance_block_size_m` = 128; CPU del motor 0,3 ms. |
| R5 | Escalón de degradación del terreno (ADR-0017 P15) | **Se conserva** | Ahorra ≤ 0,27 ms; se mantiene por si pesa más en una GPU modesta. (La recomendada era quitarlo.) |
| R6 | GPU mínima (ADR-0017 P13) | **Fijar y aceptar 30 fps** como mínimo | Opción (c): GPU mínima menor que la estimada (≥ 0,75× la 4070 Laptop) con 30 fps aceptables. Falta fijar el modelo concreto y los fps objetivo por escalón al corregir ADR-0017. |
| R7 | Tonemap (ADR-0019 D7) | **Marcas dibujadas después del procesado** | Se puede usar filmic o ACES en el mundo; las marcas van sin tonemap. |
| R8 | Hilos de fondo para campos (ADR-0014) | **2 hilos, `flow_field_delay_steps` = 270** | Medido sin esperas con 180 pasos; 270 deja margen. |

| R10 | Modelo de GPU mínima (ADR-0017 P13) | **Confirmada la propuesta** | Mínima del nivel de una GTX 1660 (≈ 0,45× la 4070 Laptop) con ≥ 30 fps en todo; recomendada RTX 3060 / RX 6600; 60 fps en la referencia. Estimación por proporción publicada, sin medir. |
| R11 | Reparto de los 4 ms (ADR-0002 P9) | **Fijado como provisional** | Rutas 3 + índices 0,5 + resto 0,5, a medir con la primera historia de rutas; si el criterio 4 falla con R1 aplicado, se reabre. |
| R12 | Mediana del exceso de ruta (D6) | **≤ 5 %** | Se conserva el criterio de ADR-0014; el 1,4 % era una medida con el modelo exacto descartado. El máximo sigue en 25 % (R2). |

| R13 | Aprobación de los seis ADR (0014, 0015, 0017, 0018, 0019 y 0028) | **Aprobados juntos** | Aprobados el 2026-12-07 por el usuario, con las preguntas menores asumidas y con disparador. |
| R14 | Pilas por celda de montón (ADR-0018 D4 frente a recursos) | **Se mantiene el tope de tres** | No cambia ninguna especificación; una celda con más de tres recursos distintos sigue la regla del ADR. |
| R15 | Carpetas nuevas de código | **Permiso concedido** | `src/Simulation/Indexing/`, `src/Simulation/Routing/`, `src/Presentation/Instances/` y `src/Game/Instances/`, cada una con su carpeta de tests. |

Revisión de arquitectura de los seis ADR (`docs/20-arquitectura/revision-arquitectura-2026-12-07.md`, CONCERNS; 9 importantes y 7 menores). Decisiones del usuario:

| # | Hallazgo | Elegido | Efecto |
|---|---|---|---|
| R16 | H1: el agua tiene presupuesto fijo en ms y en la GPU mínima cae su velocidad | **El agua escala con el fps objetivo** | Se acepta que el agua vaya más lenta en equipos débiles; hay que definir cuánto en ADR-0017 D11 (nota posterior). |
| R17 | H4: el campo local de la casa sostiene el reparto y no tiene TR | **Medir antes de la primera historia de rutas** | Spike corto SP-6c a escala de 1.000 colonos y alta de TR-ocio-009; si falla, se reabre el reparto de 4 ms. |
| R18 | H7: cómo conoce el juego su fps objetivo | **Opción del jugador con valor inicial detectado** | Fila nueva en `opciones-y-mods` (30 o 60 fps); el primer arranque propone uno según el equipo. |
| R19 | H8: «en el sitio» (ADR-0028 D1) y puestos de acarreo | **Se deja para la historia de asignación** | ADR-0028 D1 queda como está. |
| R20 | H9: CPU mínima y memoria de rutas a 8 km (326–350 MB frente a 256) | **CPU mínima provisional y memoria a medir** | Nivel provisional de 6 núcleos / 12 hilos de hace unos 4 años (Ryzen 5 3600 / i5-10400); la memoria de rutas a 8 km se limita a 4 km hasta medirla o se sube su tope con una nota. |

Preguntas que dejó la aplicación de la revisión (todas con la recomendada, 2026-12-07):

| # | Tema | Elegido | Efecto |
|---|---|---|---|
| R21 | H2: vía de los canales de herbácea diaria, escarcha y reverberación | **Cuota y tope propios por canal** en ADR-0017 D3 | La herbácea diaria se reparte en varios fotogramas; se mide en la primera historia de terreno. |
| R22 | H7: señal de la escalera de degradación (ADR-0019 D6) | **Tiempo del fotograma entero medido por el juego**, con histéresis, frente al fps objetivo | No depende de la API del viewport. |
| R23 | H9: mods y pasos de frontera | **Mods 0,1 ms dentro del 0,5 «resto»**; la ventana entera de desfase (15 pasos) es de frontera con tope de 5 ms de índices | El reparto sigue en 4 ms. |
| R24 | Regla 28 de opciones-y-mods (objetivo de fps) | **Sección Gráficos, fase MVP**, medición corta al primer arranque, 60 fps si no se puede y Restablecer vuelve al valor detectado | Se escribe en la especificación y su pruebas.md. |

SP-6c (`docs/30-investigacion/spike-rutas-c.md`, **negativo**: el campo local de la casa no sostiene el reparto y no quita el pico del ocio, porque el primer tramo del ocio sale del puesto de trabajo y no de casa). Decisiones del usuario:

| # | Tema | Elegido | Efecto |
|---|---|---|---|
| R25 | Salida al pico del ocio (sustituye el campo local de R1) | **El colono elige su ocio entre los sitios a distancia aceptable de donde está (su puesto) y se quitan los campos de casa** | Cambia F3 de colonos/ocio (distancia medida desde su posición actual, no desde casa); ADR-0014 pierde el campo local de la casa; el desfase por colono de R1 se mantiene. R8 (2 hilos, retraso 270) sigue valiendo para los campos de destino compartido. |
| R26 | Medir R25 | **Spike corto SP-6d** antes de las historias de rutas | Pico del ocio con elección cercana y rutas acotadas; si falla, se estudia otra salida (frontera, búsquedas reanudables o campos por puesto). El reparto 3 + 0,5 + 0,5 queda reabierto hasta entonces. |
| R27 | Cambio diario (30,7–35,6 ms frente a 25) | **Búferes reutilizados y copia repartida en varios pasos** | Se mantiene el tope de 25 ms (R9). |

Preguntas 19 a 21 de colonos/ocio tras R25 (recomendadas, 2026-12-07; por reflejar en la especificación en la próxima sesión admin):

| # | Tema | Elegido |
|---|---|---|
| R28 | «Donde está» el colono al elegir su ocio | **Posición al empezar el paseo, fija durante él** |
| R29 | A quién afecta R25 | **Solo el ocio general de adultos**; el laboral sigue junto a la caseta y los niños cerca de casa |
| R30 | Radio (250 m) y número de candidatos (6) | Pendientes de SP-6d (R26) |

SP-6d (`docs/30-investigacion/spike-rutas-d.md`, **parcial**: R25 con los sitios más cercanos resuelve el pico del ocio, 5,7–7,7 ms en el peor paso con N ≤ 4; el p99 de la jornada sigue en 37–40 ms por búsquedas de ≈ 1 km que ningún campo sirve). Decisiones del usuario (todas las recomendadas):

| # | Tema | Elegido | Efecto |
|---|---|---|---|
| R31 | P99 restante de rutas (comedor de las 13:00 con crecida 139–197 ms, tráfico de la crecida 38–48 ms, camino terminado 60 ms, porteadores 11,4 ms) | **Pasos de frontera con presupuesto propio** | Esos pasos salen del criterio 4 (que se mide en pasos normales) y tienen tope propio por tipo; las cifras medidas superan los 25 ms de R9 en varios casos, así que los topes quedan como propuesta provisional y el reparto 3 + 0,5 + 0,5 sigue reabierto hasta fijarlos. |
| R32 | Candidatos del ocio (R25) | **N = 4** (los 4 sitios más cercanos con el índice por trozo; el radio es solo un tope) | Radio y N dejan de estar «pendientes de SP-6d». |
| R33 | `leisure_stagger_steps` | **Se quita para el ocio**; el desfase del turno (`shift_stagger_steps`) se mantiene | Sin desfase el pico del ocio es de 4,1 ms. |

Topes de frontera de R31 (decisión del usuario, 2026-12-07, «Apruebo» a la recomendada):

| # | Tema | Elegido | Efecto |
|---|---|---|---|
| R34 | Tope propio de cada tipo de paso de frontera (R31) | **Provisionales, en `data/` (no en código), por encima de lo medido en SP-6d**: comedor de las 13:00 con crecida **200 ms** (medido 139–197), tráfico de la crecida **60 ms** (38–48), camino terminado **80 ms** (60), porteadores **20 ms** (11,4) | R9 mantiene 25 y 200 ms como topes generales. Se fijan definitivos cuando haya hardware objetivo. El criterio 4 de ADR-0014 queda como **«tope propio provisional»**, no cumplido en sentido estricto. Identificador: `route_boundary_step_budget_ms`. |

Pendiente de decisión (ya sin R10 a R12): revisión visual de capturas T3, I7, I8, L3, L5 y L6; reparto definitivo de los 4 ms (la propuesta provisional del spike es rutas 3 + índices 0,5 + resto 0,5, que vale solo con las salidas de R1); modelo de GPU concreto de R6.
