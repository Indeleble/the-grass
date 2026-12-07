---
titulo: Revisión de arquitectura 2026-12-07
sistema: transversal
estado: borrador
fecha: 2026-12-07
relacionados:
  - docs/20-arquitectura/revision-arquitectura-2026-12-06.md
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/glosario-de-identificadores.md
  - docs/20-arquitectura/manifiesto-de-control.md
  - docs/30-investigacion/spike-rutas-b.md
  - docs/30-investigacion/spike-render.md
  - production/informes/decisiones-2026-12-07.md
  - docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md
  - docs/40-decisiones/adr-0015-indices-espaciales-reservas-y-asignacion.md
  - docs/40-decisiones/adr-0017-render-del-terreno.md
  - docs/40-decisiones/adr-0018-render-de-instancias.md
  - docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md
  - docs/40-decisiones/adr-0028-asignacion-con-rutas.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
---

# Revisión de arquitectura

Fecha: 2026-12-07 · Modo: `full`, acotado a los seis ADR aprobados el 2026-12-07 (ADR-0014, 0015, 0017, 0018, 0019 y 0028) · ADRs: 28, todos `aprobado` · TR: 300 filas (274 `resuelto`, 18 `parcial`, 5 `activo`, 1 `[PREGUNTA]`, 2 `sustituido`).

Sesión en paralelo `revision-adr-aprobados`, sin ventana y sin usuario delante. Esta sesión no escribió ninguno de los seis ADR ni sus correcciones. No se edita ningún ADR ni otro documento: cada hallazgo lleva su cambio propuesto, sin aplicar. Donde la skill pide preguntar, la pregunta queda como `[PREGUNTA]` con la opción recomendada.

## Verdict: CONCERNS

- No hay bloqueos: ninguna premisa violada y ningún conflicto entre ADR aprobados que impida implementar. Los hallazgos del 2026-12-06 (B1, B2, I2 a I5, G2) están resueltos en el texto de los ADR.
- Hay **9 hallazgos importantes**: dos conflictos de contrato o de presupuesto entre ADR, cuatro sitios donde un ADR da por medido o resuelto algo que el spike no midió así, y tres riesgos sin dueño ni disparador.
- Hay **7 hallazgos menores**, casi todos propagaciones a medias y texto residual de «borrador».
- **La primera historia de rutas** no debería empezar sin H3 (clave de la cola) y H4 (campo local). **La primera de terreno**, sin H2 (canales de pintura). El resto se resuelve con notas posteriores.

| ADR | Veredicto | Motivo principal |
|---|---|---|
| 0014 | CONCERNS | H3, H4, H5, H9; criterio 4 sin medir con R1 |
| 0015 | PASS con notas | H5 (criterio 8), M1 (filas en ADR-0002) |
| 0028 | CONCERNS | H3, H8 |
| 0017 | CONCERNS | H1, H2 |
| 0018 | PASS con notas | H2 (herbácea), H5 (criterio 1) |
| 0019 | CONCERNS | H2 (escarcha), H7 |

## Límites de lo revisado

**Denominador.** Los 6 ADR, 63 TR distintos que dicen cubrir, 2 fichas de spike, 12 decisiones (R1 a R12) y 9 notas posteriores del 2026-12-07 en otros ADR.

| Qué | Cuánto se leyó |
|---|---|
| ADR-0014 | Entero |
| ADR-0015, 0028, 0017, 0018, 0019 | Cabecera, requisitos, compatibilidad, dependencias, «Decisión» entera, riesgos, rendimiento, criterios, propagaciones y preguntas abiertas. **No leído:** «Alternativas» y «Preguntas resueltas» (y «Contexto» de 0017 a 0019) |
| `spike-rutas-b.md`, `spike-render.md`, `decisiones-2026-12-07.md`, revisión del 2026-12-06 | Enteros |
| Registro TR | Estado y ADR de las 63 filas; recuento por estado de las 300 |
| ADR-0002 | Notas posteriores y búsquedas (D6, P9, hilos) |
| ADR-0001 | Presupuesto, D14, «Negativas» y nota del 2026-12-07 |
| ADR-0003, 0004, 0008, 0010, 0011, 0016, 0022 | Solo su nota del 2026-12-07 |
| ADR-0021 | Solo la línea del presupuesto de operaciones |
| `rendimiento.md` | Líneas 195 a 250 |
| Manifiesto, glosario, `capas.md`, `vision-general.md` | Por búsqueda de los identificadores y cifras de los seis ADR |
| `colonos/ocio`, `colonos/trabajo`, `colonos/transporte` | Reglas tocadas por R1 y R2 y la definición de «en el sitio», por búsqueda |

**NOT ASSESSED:**
- ADR-0005, 0006, 0007, 0009, 0012, 0013, 0020, 0023, 0024, 0025 y 0027: no leídos en esta revisión. Su interacción con los seis se toma de lo que los seis declaran.
- El manifiesto regla por regla: solo se comprobó que 7 reglas con cifras (`flow_field_delay_steps` 270, bloque de 128 m, 2 regiones y 32 trozos, rondas 4 y 3, procesos nuevos) coinciden con los ADR.
- La propagación a `logistica/transporte`: solo se vio la nota de la regla 7.
- Las API de Godot: no se contrastaron con Context7; se toma lo medido en SP-8.
- Si el glosario empareja cada identificador en español que citan los ADR (M5).
- Si `buildings.publish` (arista de ADR-0015 D2) existe en la lista dorada.
- Fase 2 de la skill (barrido de requisitos nuevos en las especificaciones) y `mapa-de-sistemas.md`.
- `trazabilidad.md` no se regenera: está fuera de la ruta reclamada.

## Trazabilidad de los 63 TR: ✅ 53 · 🟡 0 · ⚠️ 10 · ❌ 0 · ❓ 0

Los 63 aparecen en «Requisitos que cubre» de un ADR aprobado. El registro los da por 56 resueltos y 7 parciales; esta revisión propone 53 y 10.

| ADR | TR | En el registro | Propuesto |
|---|---|---|---|
| 0014 | cam-001, 002, 003, 005, 007, 008; ctrans-001, 002, 003; ocio-002, 003; nec-003; terra-006; trab-005; avisos-002 (15) | 15 resueltos | **ctrans-003 y ocio-002 → `parcial`** (H6) |
| 0015 | alm-003; ltrans-001; rec-002, 003, 004, 007; min-002, 003, 004; proc-006; cam-006; trab-001, 006; obras-002; ciclo-004, 008; zonas-001, 002, 004, 005; edif-004; riego-001; ocio-001, 008; veg-001 (25) | 25 resueltos | Sin cambio |
| 0028 | ltrans-002 (más nec-003 y trab-005, compartidos) (1) | Resuelto | Sin cambio; ver H8 para trab-005 |
| 0017 | render-001, 003; terra-001; cam-004; min-007; trazado-007; camara-006 (7) | 5 resueltos, 2 parciales | Sin cambio |
| 0018 | veg-007; rec-006; recur-007; alm-005; edif-006; zonas-009; avisos-008; capas-002; render-004 (9) | 6 resueltos, 3 parciales | Sin cambio de estado; texto de avisos-008 (H6) |
| 0019 | luz-001 a 005; clima-006 (6) | 4 resueltos, 2 parciales | **luz-005 → `parcial`** (H6) |

Con los tres cambios, el registro pasaría de 274 / 18 a **271 / 21**.

## Estado de los hallazgos del 2026-12-06

| Hallazgo | Estado | Dónde |
|---|---|---|
| B1, reservas por lote publicado | **Resuelto** | ADR-0015 D3: por comando (U1); pauta «no debe nunca» |
| B2, invalidación solo por transitabilidad | **Resuelto** | ADR-0014 D3, D7, D11 y proceso `settler_transport.invalidate`; SP-6b, 5 cortes. El control negativo no fue sensible (riesgo con disparador) |
| I1, reparto de los 4 ms | **Abierto, con disparador** | Provisional 3 + 0,5 + 0,5 (R11), sin medir con R1. Ver H4 y H9 |
| I2, tabla del fotograma | **Resuelto** | ADR-0017 D11 con lo medido; clima en fila propia; la tormenta cabe (11,0 ms) |
| I3.1 a I3.4, piezas entre 0014 y 0015 | **Resuelto**, con un defecto nuevo | ADR-0014 D10 y D11; ADR-0028 D3 y D4. Ver H3 |
| I4, luz, terreno, instancias y ADR-0011 | **Resuelto** | Una sola nota en ADR-0011; referencias cruzadas declaradas; contorno de islas con la huella |
| I5, procesos sin identificador | **Resuelto en los ADR; a medias en ADR-0002** | Ver M1 |
| G2, sombreador de Terrain3D y actualización visual | **Resuelto** | SP-8, T1 y T4 PASS, con las dos condiciones de ADR-0017 D1 |
| G7, memoria de los buscadores | **Abierto** | Ver H9 |
| G8, espera a un campo sin cota | **Resuelto** | 270 pasos con 2 hilos (R8); contador en SimCli |
| U8, render de los colonos | **Resuelto** | ADR-0018 D11 y TR-render-004 |

## Hallazgos importantes

### H1. La GPU mínima de ADR-0017 D11 no cuadra con ADR-0001
- **ADR-0017 D11 (R6, R10):** mínima del nivel de una GTX 1660 (≈ 0,45× la RTX 4070 Laptop), con ≥ 30 fps «en todo». La tabla divide los ms del portátil por 0,45: 50x con lluvia ≈ 22,4 ms; tormenta ≈ 32,2 ms.
- **ADR-0001:** el agua tiene un presupuesto **fijo en ms por fotograma**, en datos: 4 ms, y 10 ms en tormenta (D14). Un regulador reparte los pasos; lo que no cabe se pierde como tiempo real. «Negativas» llama GPU mínima a la RTX 3060 / RX 6600 y ya le da menos de 10x en las crecidas (≈ 8–12x y 5,5–8x).
- **Qué se rompe:**
  1. La tabla de D11 supone que los ms del agua crecen con la GPU lenta. Con el presupuesto fijo de ADR-0001 no crecen: lo que cae es la **velocidad del mundo**. Ningún documento dice qué velocidad alcanza la mínima.
  2. ADR-0017 pasa la RTX 3060 de «mínima» (ADR-0001) a «recomendada» sin nota que lo reconcilie.
  3. La nota del 2026-12-07 de ADR-0001, punto (3), dice que el modelo está «sin fijar (ADR-0017 P13, borrador)». R10 lo fijó.
  4. **Sin comprobar:** a 30 fps cada fotograma lleva el doble de pasos que a 60. Si el coste del agua va por paso, los 22,4 ms serían más. SP-7b da el coste «por fotograma» y no se pudo separar.
- **Cambio propuesto:** nota posterior en ADR-0001 y en ADR-0017 D11 con una columna «velocidad de mundo alcanzable» por escalón de equipo. `[PREGUNTA]` ¿El presupuesto del agua escala con el fps objetivo del equipo (recomendada: sí, 2× a 30 fps, y se anota la velocidad máxima de la mínima) o se queda fijo y la mínima va a menos velocidad? Disparador: primera historia del agua con el regulador.

### H2. Tres canales de pintura del terreno sin dueño ni presupuesto
- **Quién los pide:** ADR-0018 D2 sube la herbácea «como un canal más de la pintura del terreno (ADR-0017 D3)». ADR-0019 D9 hace lo mismo con la escarcha y la reverberación.
- **Qué dice ADR-0017 D3:** solo sube alturas y sustrato (`UploadChunk(heights, surfaceIds)`), con tope de 2 regiones y 32 trozos por fotograma. No nombra la herbácea ni la escarcha (0 menciones).
- **Qué se rompe:** la herbácea cambia a diario en todo el mapa y ADR-0018 no la cuantiza (sí cuantiza el tamaño de las plantas).
  - 4 km: 15.625 trozos ÷ 32 = 488 fotogramas ≈ 8 s. A 50x un día dura 12 s.
  - 8 km: 62.500 ÷ 32 ≈ 32 s. La cola no se vacía nunca a 50x.
  - Mientras dura: +0,5 ms de CPU y +0,6–0,8 ms de GPU por región y fotograma (SP-8, T2), sin fila en D11, y compitiendo con las ediciones de terraformación (criterio 2 de ADR-0017: cola vacía en 2 s).
- **Cambio propuesto:** nota posterior en ADR-0017 D3 que declare los canales (herbácea, escarcha, reverberación), su cuantización y su vía. Recomendada: textura propia por región, subida entera una vez al día fuera del tope de trozos, y no la imagen de color de Terrain3D. Añadir criterio y medida en la primera historia de terreno; ampliar `ITerrainView`.

### H3. La clave de la cola de rutas no es total
- **ADR-0014 D8:** orden (paso de entrada, ordinal del tipo de solicitante, id, etiqueta). «Los colonos tienen el ordinal 0» y «las rutas de los colonos van antes que las peticiones de coste».
- **ADR-0028 D4 y D5:** el solicitante de una petición de coste de necesidades es **el colono** que elige fuente.
- **Qué se rompe:** una petición de ruta y una de coste del mismo colono, entradas en el mismo paso, tienen la misma clave salvo la etiqueta, que la petición de ruta no lleva. Y las peticiones de coste de necesidades se mezclan con las rutas, contra la regla «las rutas van antes». El orden decide quién entra en el lote: afecta al hash.
- **Cambio propuesto:** nota posterior en ADR-0014 D8: la clave empieza por (paso de entrada, **clase de petición**: ruta = 0, coste = 1, …). No cambia ninguna decisión. Test de orden con un colono que tiene las dos.

### H4. El campo local de la casa sostiene el reparto y nadie ha medido lo que arrastra
El reparto 3 + 0,5 + 0,5 vale «solo con las salidas de R1» (ADR-0014 D8). El desfase está definido. El campo local queda como `[PREGUNTA]` «lo fija la historia». Tiene disparador para su forma, pero no para estas cuatro cifras, calibradas con **12 campos**:

| Cifra | Calibrada con | Con un campo por casa |
|---|---|---|
| `flow_field_delay_steps` = 270 (R8) | rehacer 12 campos a la vez con 2 hilos | cientos de campos tras cada cierre del día |
| Cambio diario ≤ 25 ms (R9) | copiar 12 ventanas (14–20 ms) | una copia por casa |
| Memoria ≤ 256 MB a 8 km (criterio 8) | 12 campos de 5 MB | sin estimar |
| Pico del ocio | — | `colonos/ocio`, regla 10.5: sin campo disponible, el tramo «se pide como una ruta más» |

- **Consecuencia de la última fila:** cualquier cambio de coste en la ventana de una casa deja su campo pendiente 270 pasos (4,5 h de mundo). Una obra terminada después de las 13:30 devuelve el pico del ocio de las 18:00 a la cola. Con crecida, las casas junto al río no tienen campo en todo el día.
- **Sin TR:** el campo local no tiene requisito en el registro.
- **Cambio propuesto:** alta de `TR-ocio-009` (campo local: forma, disponibilidad, invalidación, memoria). Ampliar la pregunta abierta 9c de ADR-0014 con las cuatro cifras. `[PREGUNTA]` ¿Medida corta sobre el prototipo de SP-6b antes de la primera historia de rutas (recomendada), o medir dentro de ella?

### H5. Criterios dados por cumplidos con una configuración distinta de la adoptada

| ADR y criterio | Dice | Lo que midió el spike |
|---|---|---|
| 0014, criterios 3 y 6 | «Cumplido en SP-6b» | La jornada se midió con el modelo de arista **exacto**, dilatación 2 (`-Modo exact -Dilate 2`). El ADR adopta el **estimado**, dilatación 2. El hash y los 5 cortes no se repitieron con él |
| 0014, «Rendimiento» | p99 35–55 ms | 55 es del exacto con dilatación 2; 35, con dilatación 1; 52, del modelo SP-6. La cifra del modelo adoptado no está en la ficha |
| 0014, criterio 5 | «clases de 100 m a 5 km»: máximo 23,2 % | La clase de 5 km no se midió con dilatación 2 |
| 0015, criterio 8 | «SP-6b: 0,25 ms y 3,2–4,8 ms; cumple» | La carga sintética no incluía la búsqueda por anillos (D1), las tablas de reservas (D3) ni F1 real. «Paso sin cambios < 50 µs», sin medir |
| 0017, criterio 3b | 2 regiones ≤ 2 ms p99 «(SP-8: 1,37)» | 1,37 es con **2 trozos**, uno por región. El tope es 32 trozos: sin medir (≈ 1,7 ms por extrapolación) |
| 0018, criterio 1 | p99 ≤ 1,5 ms; «0,22–0,36 ms; cumple» | Con bloques de 128 m la ficha da medianas, no p99 |
| 0019 D6 | «SP-8 (L9) confirmó que no oscilan» | L9 es FAIL con el criterio escrito, y la política solo actuó con la GPU multiplicada por 6. El ADR cambia después el criterio a «cambios de sentido» |

- **Cambio propuesto:** nota posterior en cada ADR que sustituya «cumplido» por «medido con …; se repite con la configuración adoptada en la primera historia». Para ADR-0014, repetir el hash y los 5 cortes con el modelo estimado es condición de la primera historia de rutas.

### H6. Tres TR `resuelto` que por la regla del propio registro son `parcial`
El registro deja `parcial` los TR de render con algo sin medir o sin revisar (render-001, veg-007, luz-004). Con la misma regla:
- **TR-ctrans-003** (rutas a la escala decidida): el registro dice «el criterio 4 es criterio sin medir». Medido sin R1: 35–55 ms frente a 3. → `parcial`.
- **TR-ocio-002** (pico de entrada en ocio): lo cubre R1, sin medir. → `parcial`.
- **TR-luz-005** (incluye el reflejo del agua): la captura L5 está sin revisar. → `parcial`.
- **TR-avisos-008:** cita «capturas sin revisar (I7)». I7 es el salto entre niveles de las plantas. Los iconos y el contorno se midieron en I5 (PASS). Lo que falta es implementar el contorno. Corregir el texto.
- **TR-avisos-002:** «se implementan tras ADR-0014» es texto residual.

### H7. La escalera de degradación decide con la GPU, pero lo único que ahorra es CPU
- **ADR-0019 D6:** la política baja escalones cuando `lastFrameGpuMs` supera el umbral. El mismo D6 dice que su papel es «seguridad y CPU, no GPU»: 0,24 ms de GPU frente a 0,6 ms de CPU del motor.
- **Qué se rompe:**
  1. Un fotograma limitado por la CPU no dispara la escalera: la GPU sigue baja.
  2. Un fotograma limitado por el agua la dispara entera sin efecto.
  3. Con bloques de 128 m (R4), la CPU del motor baja de 1,10 a 0,29 ms. El ahorro del escalón 8 (−0,35 ms, medido con 64 m) ya casi no existe (ADR-0018 D12 lo admite).
  4. `degradation_down_ms` sale del «fps objetivo del equipo» (16,6 o 33,3 ms). Ningún ADR dice cómo sabe el juego en qué escalón de equipo está.
- **Cambio propuesto:** nota en ADR-0019 D6: la señal es el mayor de la marca de GPU y la duración real del fotograma (la alternativa D6-2 pasa a complemento). `[PREGUNTA]` El fps objetivo: opción del jugador en `partida/opciones-y-mods` (recomendada) o detección automática.

### H8. «En el sitio» de ADR-0028 D1 no cubre dos casos de la especificación de trabajo
- **ADR-0028 D1:** el colono está en el sitio si su llegada nombra la entidad de su puesto. ADR-0014 D10 borra la llegada cuando el colono da el primer paso de otra ruta.
- **`colonos/trabajo`:** en un puesto de acarreo, «en el sitio» es «tener un viaje en curso», que publica `logistica/transporte`. ADR-0028 no lo recoge.
- **Sin comprobar regla por regla:** un recolector, un minero o un obrero que se mueve entre plantas, celdas o tramos de su zona pide otra ruta. Su llegada se borra y la siguiente nombra la planta o la pila, no la zona. Con D1 al pie de la letra dejaría de estar «en el sitio» en cada desplazamiento interno.
- **Cambio propuesto:** nota posterior en ADR-0028 D1 con las dos excepciones: acarreo por viaje en curso; desplazamientos dentro del puesto con la entidad del puesto como destino de la intención. `[PREGUNTA]` Confirmar con `colonos/trabajo` y `produccion/recoleccion` antes de la historia de presencia en el puesto. TR-trab-005 sigue `resuelto` solo si la nota se acepta.

### H9. Presupuesto del paso: cuatro partidas sin dueño y sin disparador

| Partida | Cifra | Dónde está | Qué falta |
|---|---|---|---|
| Copias de ventana en un paso **normal** | 1,4–2,3 ms por campo; 23–28 ms al terminar un camino | ADR-0014 D11, «Riesgos» | No es clase de frontera y pasa de los 3 ms de rutas con dos campos tocados. «Búferes reutilizados y tope de copias», sin medir y sin disparador (la pregunta 24 figura como resuelta) |
| Mods (fase 4) | hasta ≈ 3,5 ms por llamada en el peor caso (ADR-0021, 10.000 operaciones) | Reparto: «resto y mods 0,5 ms» | El resto midió 0,4 ms (SP-2): quedan 0,1 ms para los mods |
| Tiempo real perdido a 50x | crecida general: hasta 20 × 200 ms = 4 s de los 12 s de un día (medido 29–180 ms: ≈ 2 s) | ADR-0014 D5 y «Negativas» | No se traduce a velocidad efectiva del mundo. Es coherente con «se pierde tiempo real», pero nadie lo ha cuantificado |
| Memoria de rutas a 8 km | rejilla 112 + sectores 30 + campos 60 + copias en vuelo hasta 96 + buscadores 7–13 por hilo | ADR-0014, «Rendimiento» | Con 4 hilos suma ≈ 326–350 MB, por encima del criterio 8 (≤ 256 MB), antes de contar los campos locales |

Además:
- **CPU mínima sin definir.** R6 y R10 fijan la GPU mínima. El p99 del paso se juzgó con 4 hilos de trabajo y 2 de fondo en un equipo de 24 hilos lógicos. No hay equipo mínimo de CPU ni disparador para fijarlo.
- **`routes_max_per_step` sin valor.** Es el único tope de la cola; el spike usó 200 (`colonos/transporte`, pregunta 9, «el valor sigue sin fijar»).
- **Pasos de frontera tras R1.** Con el desfase (`shift_stagger_steps` = 15), el cambio de turno ya no es un paso sino una ventana. Ni ADR-0014 D8, ni ADR-0015 D9, ni la nota de ADR-0002 dicen si los 15 pasos son de frontera. Si lo son, el p99 «normal» excluye 2 × 15 pasos de turno y los del ocio.
- **Cambio propuesto:** nota posterior en ADR-0002 (dueño de la suma) con: copias de ventana como partida propia con tope; parte de los mods dentro de los 4 ms; definición de paso de frontera con ventana; y `[PREGUNTA]` equipo mínimo de CPU. Disparador común: la medida del criterio 4 de ADR-0014. Corregir el criterio 8 de ADR-0014 o su cifra.

## Hallazgos menores

**M1. Propagaciones a ADR-0002 a medias.**
- Faltan las filas de `storage.indexes` y `resources.indexes` (ADR-0015 D2 y «Migración»). La lista dorada pasa de 31 a **35**, no a 33. Tampoco están en la tabla de procesos de ADR-0026 ni en el glosario; sí en el manifiesto.
- La nota de los dos procesos de ADR-0014 dice «en borrador: entran cuando se apruebe».
- La nota no recoge la espera a un campo (tiempo real perdido, fuera del p99) ni los hilos de fondo que trabajan entre pasos: es un patrón de hilos nuevo que ADR-0002 no describe.
- El riesgo del barro dice «hasta 65 ms»; con los 2–4 ms de aristas son hasta 69.

**M2. `flow_field_worker_threads` en `data/`.** ADR-0014 D11 lo pone en `data/` y dice que no cambia ningún resultado. ADR-0002 D6: «el número de hilos de trabajo es configuración del anfitrión». Un parámetro de máquina en `data/` entra en el contenido que registran los guardados y lo puede tocar un mod. Propuesta: configuración del anfitrión, como D6; nota en ADR-0014 y en el manifiesto.

**M3. Agregados sin poner al día tras la aprobación.**
| Documento | Qué dice |
|---|---|
| `vision-general.md` (líneas 124, 139, 149, 188) | Los seis «siguen en borrador» |
| `rendimiento.md` (54, 196, 220, 229) | «ADR-0014 (borrador)»; GPU mínima «sin fijar» (R10 la fijó); no recoge el bloque de 128 m ni las cifras de instancias |
| Glosario (109 a 118) | «(borrador)»; tiene 8 identificadores de los seis ADR. Faltan `routes_max_per_step`, `flow_field_radius`, `flow_field_delay_steps`, `shared_destination`, `path_cost_*`, `instance_block_size_m`, los de la escalera, los 4 procesos nuevos y el comando |
| `capas.md` | Sin cambios desde el 2026-12-06 (misma huella). Faltan las columnas de colonos/transporte (llegada, respuestas de coste), `RouteGridStep` y `DailyChangeStep` de caminos, y los espacios de nombres `Routing`, `Indexing` y `Assignment` |
| ADR-0003, nota del 2026-12-07 | «Existe cuando se apruebe ADR-0014» |
| ADR-0018, «Nota de orden» | «no se implementan antes de aprobarse ADR-0014» |
| `decisiones-2026-12-07.md`, último párrafo | Lista como pendiente el «modelo de GPU concreto de R6», que R10 cierra en la misma tabla |

**M4. Cifras copiadas con desvío** (ninguna cambia una decisión).
- ADR-0014 D11: «pendientes ≈ 760 de 1.440 pasos» y «búsquedas +11 %» son las cifras del retraso **180**, atribuidas a 270. Con 270 serán más.
- ADR-0014, riesgos y pregunta 25: «hasta 65 ms»; son 2–4 + 14–65.
- ADR-0019 D5: «0,38 ms en el peor caso (1.000 m, atlas 4096)»; la ficha da 0,37 para esa configuración y 0,38 como peor caso general.
- Comprobadas y correctas: la tabla de D11 de ADR-0017 (sumas, márgenes, 83 % y 91 %), la tabla de GPU mínima (divisiones por 0,9, 0,75 y 0,45), la escalera de ADR-0019 D6, los pasos de frontera, las cifras de bloque de ADR-0018 D1, el hash y los recuentos de SP-6b.

**M5. Identificadores (ADR-0026).** Los identificadores nuevos están en inglés. Los ADR citan en español los de las especificaciones: `rutas_max_por_paso`, `radio_max_m`, `factor_barro`, `distancia_max_m`, `distancia_vision_m`, `cobertura_invierno_frac`, `texto_min_px`, `celdas_min_px_capa`, `capa_agua_refresco_hz`, `luz_minima_noche`, `hora_luz_fija`, `desnudo_polvo`, `viento_polvo_ms`, `lado_celda_paseo_m`, `altura_min_sobre_suelo_m`. ADR-0017 lo declara. No se comprobó que el glosario los empareje todos.

**M6. Decisiones abiertas que no están en «Preguntas abiertas» de su ADR.**
- ADR-0018 D9: carpeta del catálogo de aspectos en `data/`.
- ADR-0017 D12: si `WaterChunkSummary` lleva la cota máxima de superficie (la nota de ADR-0010 también lo deja «falta comprobar»).
- ADR-0019, «Propagaciones»: `delta_fotograma_max_s` con 30 fps (ciclo de luz, pregunta 18).
- ADR-0028 D5: los valores de ronda de necesidades no tienen identificador; `path_cost_requests_per_step_max`, sin valor.

**M7. Subidas del terreno durante una obra.** Cada región tocada añade 0,6–0,8 ms de GPU. Con el tope de 2 regiones son hasta +1,6 ms por fotograma mientras dura una terraformación grande, fuera de la «Suma» de D11. Cabe en el margen; conviene una línea en la tabla.

## Conflictos entre ADRs

| # | Entre | Tipo | Hallazgo |
|---|---|---|---|
| 1 | ADR-0017 D11 y ADR-0001 D14 | Presupuestos y supuesto de equipo mínimo | H1 |
| 2 | ADR-0018 D2 y ADR-0019 D9 frente a ADR-0017 D3 | Contrato de una interfaz (`ITerrainView`) y presupuesto | H2 |
| 3 | ADR-0014 D8 y ADR-0028 D4 | Orden contradictorio | H3 |
| 4 | ADR-0014 D11 y ADR-0002 D6 | Patrón distinto para lo mismo (hilos) | M2 |
| 5 | ADR-0014 y ADR-0021 frente a ADR-0002 P9 | Presupuesto del paso | H9 |

**Sin conflicto (comprobado):**
- **Reparto de los 4 ms:** ADR-0002 (nota), ADR-0014, ADR-0015 y ADR-0028 dan las mismas cifras: 3 + 0,5 + 0,5, provisional (R11); frontera 25 ms, 5 ms y 200 ms (R9).
- **Reparto del fotograma:** ADR-0018 y ADR-0019 remiten a la tabla de ADR-0017 D11 y usan sus cifras; la escalera de nueve escalones coincide en los tres.
- **`IPresentationView`:** una sola nota en ADR-0011 con lo que piden los tres ADR, más el ms de GPU en `IPresentationInput`.
- **Dueños del estado:** la cola, la llegada y las respuestas de coste solo las escribe colonos/transporte; las reservas, su dueño; entre sistemas, solo comandos (ADR-0003 D6).
- **Determinismo:** lo derivado fuera del hash con test «reconstruido = incremental»; campos usables en paso fijo; desempate por celda semilla; sin azar; ningún `float` de la vista vuelve a la simulación.
- **Notas en ADR-0003, 0004, 0008, 0010, 0016 y 0022:** dicen lo que piden los seis ADR.

## Orden de dependencias
- 0014 → 0002, 0003, 0004, 0006, 0007, 0008, 0010, 0012, 0016, 0026
- 0015 → 0002, 0003, 0004, 0006, 0008, 0012, 0016
- 0028 → 0014, 0015, 0002, 0003, 0004, 0006, 0012
- 0017 → 0001, 0008, 0010, 0011, 0013, 0016, 0020
- 0018 → 0010, 0011, 0021, 0022
- 0019 → 0010, 0011, 0022, 0023

Sin dependencias desconocidas, sin ciclos jerárquicos y sin dependencias no aprobadas. Las referencias cruzadas entre 0017, 0018 y 0019 están declaradas en los tres. Orden de implementación: 0015 (D1 a D4) → 0014 → 0028 y 0015 D5 → 0017 → 0018 → 0019.

## Premisas
Ninguna violada.
- **Godot en `Simulation` o `ModApi`:** no. ADR-0014, 0015 y 0028 son solo `Simulation`.
- **Valores fuera de `data/`:** no. Los topes y umbrales van a `data/` o a datos de presentación. Una observación (M2).
- **Escritura de estado sin comandos:** no. Las peticiones de coste y las reservas entre sistemas van por comando.
- **Mods:** ninguno de los seis expone `ModApi`; los mods entran por datos (`shared_destination`, aspectos).
- **Carpetas y dependencias nuevas, aprobadas con los ADR:** Terrain3D 1.1.0; `Simulation.Routing`, `Simulation.Indexing`, `Simulation.Assignment`. Pendiente de pregunta: la carpeta del catálogo de aspectos.

## Motor y C#
Sin contraste nuevo con Context7. De SP-8, lo que queda **sin verificar** y tiene disparador:
- La pasada de marcas después del tonemap con la profundidad de la escena (ADR-0019 D7): primera historia de marcas; salida, tonemap lineal.
- Las costuras del LOD, el salto entre niveles, la animación de los colonos, el titileo y el reflejo de noche: capturas pendientes del usuario.
- El reloj de la GPU no quedó registrado en SP-8: las cifras pueden estar infladas, no rebajadas.

Sin disparador: regiones de Terrain3D de 256 o 512 (alternativa de ADR-0017 D3) y la tormenta con humedad (los 10 ms de ADR-0001 D14).

## Avisos hacia las especificaciones
| Especificación | Supone | Realidad (ADR) | Acción |
|---|---|---|---|
| `colonos/trabajo` | Acarreo: «en el sitio» = viaje en curso | ADR-0028 D1 no lo recoge | H8 |
| `colonos/ocio`, regla 10.5 | Sin campo local, se pide ruta | El campo está pendiente 270 pasos tras cualquier cambio | H4 |
| `ecologia/vegetacion` | Escenas reales cerca | ADR-0018 D2: todo en lotes | `/propagate-design-change` (ya anotado en ADR-0018) |
| `partida/opciones-y-mods` | — | Hace falta saber el fps objetivo del equipo | H7 |

## Cambios propuestos en el registro TR
| TR | Cambio |
|---|---|
| ctrans-003, ocio-002 | `resuelto` → `parcial`: criterio 4 de ADR-0014 sin medir con R1 |
| luz-005 | `resuelto` → `parcial`: reflejo de noche (L5) sin revisar |
| avisos-008 | Texto: quitar «(I7)»; lo pendiente es implementar el contorno de islas |
| avisos-002 | Quitar «se implementan tras ADR-0014» |
| **Nuevo: TR-ocio-009** `[PREGUNTA: aplicada la recomendada — alta]` | Campo local de la casa (R1): forma, disponibilidad en paso fijo, invalidación y memoria. ADR-0014 D8, `parcial` |
| Cabecera | 274 / 18 → 271 / 21 (más el alta) |

## Notas posteriores propuestas (no aplicadas)
| Documento | Nota |
|---|---|
| ADR-0001 | H1: GPU mínima y velocidad de mundo; corregir el punto (3) de la nota del 2026-12-07 |
| ADR-0002 | M1 (4 filas, 35 procesos, espera a campos, hilos de fondo); H9 (dueño de la suma, frontera con ventana, mods) |
| ADR-0014 | H3 (clase de petición en la clave); H4 (pregunta 9c ampliada); H5 (criterios 3, 5 y 6); H9 (criterio 8, copias); M2; M4 |
| ADR-0015 | H5 (criterio 8) |
| ADR-0028 | H8 (excepciones de «en el sitio»); M6 (identificadores de ronda de necesidades) |
| ADR-0017 | H1 (columna de velocidad); H2 (canales de pintura); H5 (criterio 3b); M6; M7 |
| ADR-0018 | H2 (herbácea cuantizada y su vía); H5 (criterio 1); M6 |
| ADR-0019 | H2 (escarcha y reverberación); H5 (L9); H7 (señal y fps objetivo); M6 |
| ADR-0003, ADR-0026 | M3 (texto residual); M1 (procesos `storage.indexes` y `resources.indexes`) |

## Para la sesión principal
1. Poner al día los agregados (M3) y las filas de ADR-0002 (M1): no necesitan decisión.
2. Registro TR: los cinco cambios de la tabla y el alta de TR-ocio-009.
3. Llevar al usuario cuatro decisiones: H1 (presupuesto del agua y GPU mínima), H4 (medir el campo local antes o dentro de la primera historia), H7 (fps objetivo) y H8 (confirmar «en el sitio»).
4. Aplicar en modo admin las notas posteriores de H2, H3 y H5 antes de crear las historias de rutas y de terreno.
5. Regenerar el manifiesto después de las notas.

## Huellas
`git hash-object`, primeros 10 caracteres, tomadas al escribir. `HEAD` = 554b7de.

| Archivo | Huella |
|---|---|
| adr-0014 | ad67506503 |
| adr-0015 | 989b6708c7 |
| adr-0017 | a30efee4d9 |
| adr-0018 | 6e7d8c7e9d |
| adr-0019 | 2d34222652 |
| adr-0028 | 8a6485bcac |
| adr-0001 | c6d8115a94 |
| adr-0002 | a192a1d2e7 |
| spike-rutas-b.md | f1219d8027 |
| spike-render.md | 2c827c4182 |
| decisiones-2026-12-07.md | 9ff1f3d050 |
| requisitos-tecnicos.md | c01ab90b28 |
| rendimiento.md | b2371cce46 |
| manifiesto-de-control.md | 4e765c03c3 |
| glosario-de-identificadores.md | ab63258d1c |
| capas.md | 0cdb43eab4 |
| vision-general.md | 848a515018 |
| skill `SKILL.md` | 3d303add07 |

Los demás documentos se leyeron por líneas o por búsqueda y no llevan huella.

## Preguntas abiertas
1. `[PREGUNTA]` H1: ¿el presupuesto del agua escala con el fps objetivo del equipo, o se queda fijo y la GPU mínima va a menos velocidad de mundo? Recomendada: escala, y se anota la velocidad máxima de la mínima.
2. `[PREGUNTA]` H4: ¿medida corta del campo local sobre el prototipo de SP-6b antes de la primera historia de rutas (recomendada), o dentro de ella?
3. `[PREGUNTA]` H7: ¿el fps objetivo es una opción del jugador (recomendada) o se detecta?
4. `[PREGUNTA]` H8: confirmar las dos excepciones de «en el sitio» con `colonos/trabajo` y `produccion/recoleccion`.
5. `[PREGUNTA]` H9: equipo mínimo de CPU.
6. `[PREGUNTA: aplicada la recomendada — alta]` TR-ocio-009.
