---
titulo: Revisiones — Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-26
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md
---

# Revisiones — Herramientas de trazado

## Cambio admin (2026-12-14): muro libre, edición y apilado de muros
Decisiones del usuario D82 a D89, D92 y D93. Reglas 2, 3 (motivos), 6 (ya no se anuncian muros retirados) y 23, requisitos de interfaz y pregunta abierta 16. `pruebas.md`: CA-100 a CA-104. `estado` sin cambios.

## Cambio admin (2026-12-03): acequias con trazado libre
Decisión del usuario (2026-12-03): la herramienta de acequias tiene la misma libertad que la de caminos. En la base solo se amplía el alcance: guías de la regla 11, `tolerancia_trazo_libre_m` y el ajuste del trazo libre valen también para acequias (reglas y criterios en `extension.md` y `pruebas-extension.md`). `estado` sin cambios; sin criterios nuevos en `pruebas.md`.

## Cambio admin (2026-12-03): guardado y choques del manifiesto
- Restos de ADR-0023 (aprobado el 2026-12-03): en la consulta de clima de un sitio (regla 16 y dependencias), «por sitio» es la celda de microclima de 8 m (D1). Decisiones del usuario; `estado` sin cambios. Criterio nuevo CA-96.

## Cambio admin (2026-12-03): ADR-0022, ADR-0023 y confirmaciones
Decisión del usuario (2026-12-03): rango de `tolerancia_trazo_libre_m` 0,1–2 m con valor 0,5 m, y `tolerancia_geometrica_m` con mínimo de 1 mm. Las marcas pasan a «decisión del usuario» y se cierra la pregunta abierta 15. Prueba CA-95. `estado` sin cambios.

## Cambio admin (2026-12-02): ADR-0016 y revisión de arquitectura
Fuente: ADR-0016 (geometría compartida, aprobado el 2026-12-02), sección «Propagaciones». Modo admin; `estado` sin cambios; sin cambio de reglas ni de criterios.
- «Pendiente de arquitectura»: párrafo inicial que da por resueltos en ADR-0016 la consulta de la vista previa, la geometría del fantasma, la geometría de uniones, la precisión, el ajuste del trazo libre y el imán con la proyección; el dibujo sigue en ADR-0017.
- «Doble precisión» pasa a **enteros de milímetro con predicados exactos** en «Geometría de uniones robusta» y en «Precisión» (decisión del usuario, 2026-12-02); el comando lleva milímetros enteros, no metros.
- Parámetro nuevo `tolerancia_trazo_libre_m` (0,5 m, provisional). `[PREGUNTA: aplicada la recomendada]` su rango seguro, 0,1–2 m (pregunta abierta 15).
- `tolerancia_geometrica_m`: el rango seguro pasa de 0,0001–0,01 a 0,001–0,01, porque ADR-0016 D2 no admite menos de 1 mm. El valor inicial no cambia.
- `pruebas.md`: sin cambios (I7 ya cuantiza a `tolerancia_geometrica_m`).

## Cambio admin (2026-11-30): revisión cruzada
**D-A9** (recomendada del informe, sin pregunta nueva): «trazar sin cifras es el camino por defecto», en Visión general de `especificacion.md` y en la Fantasía de `extension.md`; criterio nuevo CA-78k. **Columna bajo una cara con acequia**: la `[PREGUNTA]` pasa a decisión del usuario (2026-11-30) y se cierra la pregunta abierta 14. **D-A5** (interfaz): sin cambio en este documento; la reasignación automática y el límite de `residuos_vegetales` son de trabajo y recolección. `estado` sin cambios.

## Cambio admin (2026-11-30): propuestas de panel, pantallas, extensión y opciones
Fuente: propuestas 1 y 3 de `extension.md`. Modo admin; `estado` sin cambios.
- Dependencias y sección «Extensión» (antes «Por diseñar») apuntan a `extension.md`; la regla 7 y los requisitos de interfaz hablan de «las herramientas de trazado» en vez de «las dos»; título de la sección A ampliado.
- Regla 4 (revalidación): el nivel del acuífero, la lámina de la toma del shaduf y la profundidad del agua en una celda de acequia entran entre las notas de hoy.
- Regla 3 (tabla): causa nueva `columna_bloqueada_acequia` (la herramienta de terreno dice que la columna de una celda de una cara con acequia está bloqueada por una obra hidráulica). `[PREGUNTA: aplicada la recomendada]`: clase No construible, como la huella bajo un edificio.
- Pruebas: CA-39k y CA-39l.

## Cambio admin (2026-11-30): propagación de obras hidráulicas, riego y capas
Fuentes: `interfaz/capas-de-informacion`, propuesta 2, y `agua/riego`, propuesta 4. Dependencias (tabla y acoplamiento): «capa de pendiente o de agua» pasa a «las capas del catálogo, sin capa de pendiente»; la herramienta de acequias de campo muestra `alcance_humedad_lateral_m`. Sin cambio de reglas ni de pruebas. `estado` sin cambio.

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, world-builder, qa-tester; síntesis del creative-director
Bloqueos: 12 · Recomendaciones: 9 grupos · Veredicto anterior resuelto: primera
Resumen: Solo la base (orden 5); la extensión está en [Por diseñar] a propósito. La idea encaja con la descripción y los pilares; los bloqueos eran contradicciones internas (validez, deshacer, regla 7 frente a regla 1, modo de validación frente a los criterios), un aviso falso en F2, reglas sin definir (muro suelto, terraza, rampa con bordes no paralelos, imán) y una matriz de uniones sin resultados esperados. Se revisó en la misma sesión (opción A) con las opciones recomendadas, aceptadas por el usuario. La versión revisada necesita una nueva revisión independiente.
Hallazgos:
- [BLOQUEO] Validez: tres estados sin sitio para los avisos no bloqueantes; margen del río tratado como aviso (terraformación lo bloquea); faltaba "bajo un edificio". → Cuarto estado "construible con aviso" y tabla causa → clase con su fuente (regla 3).
- [BLOQUEO] Deshacer mezclaba pasos y cancelación de lo confirmado. → "Deshacer paso" y "cancelar último plano confirmado" separados; "empezado" = efecto irreversible, lo decide obras y la cancelación se puede rechazar (regla 6).
- [BLOQUEO] Modo de validación frente a CA-10/11/12/26/39 y a la pausa. → Se aplica en el tick siguiente (en pausa, al reanudar); criterios con estado de obra sobre un doble de test del puerto de obras.
- [BLOQUEO] Regla 7 frente a regla 1 y al solape entre planos. → Cada herramienta conserva su plano, con marca; solo se pregunta al guardar a mano o salir; el autoguardado no guarda planos.
- [BLOQUEO] Clic con varios significados. → Subherramientas Trazar, Editar y Sendero; botón sobre el cruce.
- [BLOQUEO] CA-02 imposible y sin selección de nodos del propio plano. → Varios trazos por plano; estado "Plano con nodo seleccionado".
- [BLOQUEO] F2: "bajo el agua" con el tablero por encima; holgura 0; luz excedida en cruces oblicuos. → Tres casos de aviso; holgura 0,1–1 y > `histeresis_agua_m`; luz excedida no construible; elección manual del cruce conservada.
- [BLOQUEO] Muro suelto sin altura y en conflicto con el solape. → Escalón lineal con dos cotas en un mismo encargo; borde "talud o muro" en las herramientas de área (terraformación, regla 1).
- [BLOQUEO] Imán en píxeles frente a `separacion_nodos_min_m`; CA-16 irreproducible; anuncio incompleto. → Radio limitado entre `separacion_nodos_min_m` y `distancia_iman_max_m`; el nodo gana; suspender imán; anuncio de nodo, prolongación y anillo.
- [BLOQUEO] Sin regla para el estado que cambia entre la vista y la confirmación, ni contrato de consulta. → Revalidar al confirmar; requisitos de la consulta en "Pendiente de arquitectura".
- [BLOQUEO] Matriz de uniones sin resultados, sin tolerancia y sin casos degenerados; CA-24 frente a nodos de 4 ramas. → Invariantes I1–I8, `tolerancia_geometrica_m`, resultado por variante, CU-13 a CU-19, variantes "pendiente de límites"; contornos calculados por la simulación (→ ADR).
- [BLOQUEO] Rampa y terraza sin reglas. → "Plano inclinado" con F1 por distancias a los bordes, añadido a terraformación (regla 1) y limitado por el talud; generación de escalones por curvas de nivel con balance equilibrado.
- [RECOMENDADO] Regla 2 incompleta. → Tabla de acciones con nombre, entrada de `interfaz/camara-y-controles`.
- [RECOMENDADO] Respetar caminos: caminos en obra sin fuente; pérdida sin confirmación. → Llevado a caminos (regla 12) y terraformación (regla 11); confirmación aparte; talud que no cabe, no construible.
- [RECOMENDADO] Zanja lineal en ladera. → Profundidad relativa con pendiente de fondo; `ancho_trazo_min_m`/`ancho_trazo_max_m`.
- [RECOMENDADO] Resumen incompleto (pilar 3). → Existencias, piedra, balance por sustrato y "no cambia nada".
- [RECOMENDADO] Cuentagotas sobre agua y acopios; aviso de cauce por geometría. → Modificador de superficie; aviso estacional en todo cruce.
- [RECOMENDADO] Rendimiento. → Un fotograma para la geometría del cursor y 100 ms para la validación; CA-83 con percentil y máquina de referencia.
- [RECOMENDADO] Doble transparencia en las uniones. → Contorno único.
- [RECOMENDADO] Foco del campo numérico y densidad de etiquetas. → Requisitos de interfaz y visuales.
- [RECOMENDADO] Criterios sin fronteras, con varios THEN o sin regla. → `pruebas.md` rehecho (83 criterios y 19 casos de uniones).
- Desacuerdos: gravedad desigual entre especialistas (el creative-director subió a bloqueo las contradicciones reales); el technical-artist propuso derivar los límites de uniones de un cálculo geométrico, lo que adelantaría la [PREGUNTA] aplazada: no se adoptó.
- [PREGUNTA] aplazada por el usuario (no bloquea): límites de las uniones, ampliada con la forma de la unión entre ramas de distinto ancho, en caminos y aquí.
- Añadido por el usuario tras la revisión: opción "imán a nodos y tramos", siempre activada al abrir la herramienta, que enlaza automáticamente al hacer clic; y camino fantasma desde el último nodo hasta el cursor que muestra exactamente el resultado del clic (regla 11; CA-39b a CA-39e). El fantasma de las partes ajustadas pasa a llamarse "silueta original".
- Dependencias actualizadas: caminos (regla 1, regla 12 con caminos en obra y nodos de unión partidos, regla 13 con desigualdad estricta) y terraformación (regla 1 con plano inclinado y muro como escalón lineal, regla 11, requisitos de interfaz). Petición a hidrología, sin bloquear: nivel de referencia de crecida por cauce.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 966e39a4cfeaca21e14b09657f967c566daf3abc
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 715fc5224cafbcbfdd1074ad814d793bf3ce7e8d
- docs/10-sistemas/logistica/caminos/especificacion.md: f5c4365f68a3f0193d60cdbeb70b2c401993f8cf
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 7c5a610dbee51b8f343e83a85d30fc0f2d7c6c0e
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, world-builder, qa-tester; síntesis del creative-director
Bloqueos: 15 · Recomendaciones: 10 grupos · Veredicto anterior resuelto: parcial (3 resueltos, 2 resueltos con choques nuevos, 7 parciales)
Resumen: Segunda revisión, la primera independiente de la versión revisada, con el imán y el camino fantasma y con la especificación de cámara y controles ya escrita. Encaja con los pilares; los bloqueos eran contradicciones nuevas en clics, estados, fantasma y uniones, filas de la regla 3 que chocaban con caminos, y huecos físicos en plano inclinado, taludes y terraza. Se revisó en la misma sesión (opción A) con las 12 decisiones recomendadas, aceptadas por el usuario, y se recogieron los cambios pendientes de cámara y controles. La versión revisada necesita otra revisión independiente.
Hallazgos:
- [BLOQUEO] Clic sobre un nodo del propio plano (seleccionar frente a enlazar; no se podía prolongar). → El clic enlaza o prolonga según el imán; Ctrl+clic selecciona (reglas 10–12; D1).
- [BLOQUEO] Terreno: clic sobre camino o encargo seleccionaba, contra cámara. → El clic siempre dibuja; Ctrl+clic selecciona el encargo (reglas 17 y 26; D2).
- [BLOQUEO] Tabla de estados incompleta. → Rehecha: confirmar desde Dibujando, vaciar el trazo, selección, rechazos, salir; plano compartido por Trazar, Editar y Sendero con ediciones acumuladas (D5).
- [BLOQUEO] Entrada del plano inclinado y del muro suelto sin secuencia. → Área, borde inicial, cota, borde final, cota; muro: línea, lado A, lado B o terreno natural (reglas 20 y 23; D8).
- [BLOQUEO] "Volver" contradecía la regla 7 y los niveles de cámara. → Regla 2b por niveles y condiciones; deshace puntos hasta vaciar; salir conserva el plano; descartar es una acción aparte con confirmación (D3).
- [BLOQUEO] Fantasma "exacto" frente a la consulta de 100 ms. → Punto resuelto y geometría en el mismo fotograma; validez y coste con "calculando"; clic sin esperar; confirmar espera un resultado fresco (D11).
- [BLOQUEO] Revalidación con existencias que cambian cada tick. → Se comparan clase, motivos y coste necesario; las existencias no bloquean (regla 4; D12).
- [BLOQUEO] Regla 3, fila de pendiente sobre el límite frente a caminos regla 3 y F3. → Partida en ajustada (rasante fija, nodo libre) y no construible (seguir el terreno, unión o altura escrita).
- [BLOQUEO] I8 falsa con alturas o anchos distintos. → Topología y planta canónicas; alturas y anchos según la prioridad de caminos.
- [BLOQUEO] CU-16 "limpia" con camino en obra. → Pide la confirmación aparte; "Cortado" pasa a CU-09.
- [BLOQUEO] Imán: el mínimo se medía al cursor y una T podía quedar a 1,9 m de un nodo. → Radio con la proyección (px y topes en metros); el pie a menos de la separación engancha al nodo; desempate; último nodo excluido (D6).
- [BLOQUEO] Tolerancia de 1 mm para "pasa por un nodo" y "coincide"; CU-15 frente a CU-07. → Ambos usan `separacion_nodos_min_m`; CU-15 limpia a 50 m y pendiente de límites a 10 m.
- [BLOQUEO] F1 sin definir fuera de la franja. → Distancias con signo a las rectas de los bordes y cota constante fuera; pendiente máxima real; modo lineal por longitud del eje (D8).
- [BLOQUEO] Huella del talud sin definir. → Fuera del polígono; todas las validaciones con la huella (regla 22b; D9).
- [BLOQUEO] Terraza: encargos que se solapan y laderas sin definir. → Lote atómico; escalón = salto con plataforma; parcial arriba con mínimo; no construible con cauce o con ancho llano menor que `ancho_llano_min_m`; equilibrio solo con tierra (D10).
- [RECOMENDADO] Cambios pendientes de cámara y controles. → Regla 2 con contexto y condición (cancelar seleccionado solo sin herramienta; último confirmado por herramienta); imán con la proyección; CA-31 y el caso límite diferidos; sin marcas de provisional.
- [RECOMENDADO] Filas que faltaban en la regla 3 (talud que no cabe, relleno en cauce, terreno sobre cauce, plano sin cambios) y precedencia de clases. → Añadidas.
- [RECOMENDADO] Respetar caminos con el camino dentro del área. → Obra a los dos lados con talud contra el camino (D7).
- [RECOMENDADO] Render: partición de polígonos, patrones en píxeles, legibilidad lejana, encargo superpuesto, pasarela bajo el agua. → Requisitos visuales y Pendiente de arquitectura.
- [RECOMENDADO] Pendiente de arquitectura incompleto. → Consulta (una en vuelo, descarte, hilo), confirmación atómica, precisión, dibujo incremental, lógica de presentación y sus tests (proyecto nuevo: lo decide el usuario).
- [RECOMENDADO] F2: validaciones de parámetros y frontera de 3,8 m. → Añadidas; "sin aviso de margen".
- [RECOMENDADO] Campo de texto, diálogos, mensajes de clics rechazados, controles en pantalla. → Requisitos de interfaz.
- [RECOMENDADO] Criterios: varios THEN, sin fronteras, por texto, entradas no reproducibles. → `pruebas.md` rehecho; matriz con escenario base, "limpia" definida, I9–I10 y CU-20.
- [RECOMENDADO] Decididas después por el usuario (todas las opciones recomendadas): F2 propone al menos la altura de la orilla más baja; la propuesta vado/pasarela queda fija al crearse el cruce; `longitud_vado_max_m` en caminos; cada lado del muro suelto ocupa medio ancho del trazo, con talud exterior en la huella; zanja referida al primer vértice, ancho de fondo y aviso "tramo sin excavar"; el plano pendiente se ve tenue sin su herramienta.
- Desacuerdos: gravedad de la terraza y de los contornos (world-builder y technical-artist: bloqueo; creative-director: terraza bloqueo acotado, contornos recomendado más invariantes). Respetar caminos: world-builder ambos lados, qa-tester lado del primer punto; se eligió ambos lados. Test del fantasma: se compara con la consulta tras el clic, no consigo mismo.
- [PREGUNTA] aplazada por el usuario (no bloquea): límites de las uniones. Dependen de ella, además de lo ya marcado, variantes de CU-04, CU-05, CU-06, CU-12, CU-13, CU-14 y CU-15, y el polígono de unión de las capturas.
- Dependencias actualizadas, con aprobación del usuario: caminos (regla 9: longitud del vado y uniones sobre cruces; regla 11: unión sobre tramo en obra; CA-20, CA-40b, CA-40c, CA-48b) y terraformación (regla 8: huella y talud no construible; regla 10: lote de terraza; F5 "ajustada"; casos límite de solape y encargo nulo; formas por herramienta; CA-24 a CA-26). Terraformación no tiene registro de revisiones.
- Pendiente para `interfaz/camara-y-controles` (en su segunda revisión): Ctrl+clic en Trazar y en Terreno; condición de Tab; O y U solo en terreno; cadena de "volver" de la regla 2b. Petición a hidrología (no bloquea): crecida por cauce.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 627c7dd9163d4c41baf99b6f551b30bae263f224
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: e3a57afa244c9ce75f8c4b379a5d413b47edc3df
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 36a512054b737445f9e12f7f9cf2bea3f42c6cae
- docs/10-sistemas/logistica/caminos/especificacion.md: ccc92f226a9f8203ff3801eadf852f20ea8d26b9
- docs/10-sistemas/mundo/terraformacion/especificacion.md: a7add47b1d9df7439fe43c31bb9e7e14120df5e3
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, world-builder, qa-tester; síntesis del creative-director
Bloqueos: 7 · Recomendaciones: 10 grupos · Veredicto anterior resuelto: sí (los 15 bloqueos de la segunda; salen 7 nuevos, sobre todo de la interacción en Editar y de cruces con cámara, caminos y terraformación)
Resumen: Primera revisión independiente de la versión revisada tras la segunda (commits 603ac64 y f8f9b03), en una sesión nueva, después de la tercera revisión de cámara (db34deb), que dejó aquí nueve hallazgos (los nueve se confirmaron). Sin choques con los pilares; F1 (ejemplo), F2 y casi todas las cifras correctas. Los bloqueos eran el modelo de interacción de Editar sin cerrar, reunir con un imán que Editar no tenía, "calculando" que podía no resolverse, la huella frente a "respetar caminos", contradicciones de números y de la matriz, F1 fuera de la franja y la terraza sin definición. Se revisó en la misma sesión (opción A) con cuatro decisiones del usuario (D1–D4, las recomendadas); el resto, arreglos de redacción. Según el creative-director basta una verificación acotada, no una cuarta revisión completa.
Hallazgos:
- [BLOQUEO] Regla 15 y tabla de estados: "clic en Editar" sin orden, segmento inalcanzable, mover con dos arrastres, M sin gesto, gestos armados sin acción, 2b soltaba la selección con el arrastre vivo (CA-32c imposible). → D1: el clic solo selecciona (nodo, segmento del camino seleccionado, otro camino, cruce, vacío) y Ctrl+clic añade nodo; D2: mover con un solo arrastre o M y clic; regla 2c (gestos armados) con su acción de nivel 4; 2b con el gesto en curso primero; tabla de estados rehecha (Seleccionando, Moviendo, Armado, Confirmando, Sendero); CA-32c/e/f, CA-52b/e, CA-53c.
- [BLOQUEO] Reunir: imán solo de Trazar (CA-53, CU-17), "nodo suelto" sin definir. → D2: imán de Trazar también al mover en Editar; nodo suelto definido en caminos regla 12; altura del que no se mueve; anuncio; `destino_no_suelto`; CA-53, CA-53b.
- [BLOQUEO] Regla 11 y 4: "calculando" podía no resolverse nunca; CA-39g contra el texto; CA-15c contra la regla 4; comparar por valores bloqueaba con lluvia. → D4: dos servicios (geometría síncrona, validación asíncrona con coalescencia); último resultado marcado con icono y texto; estado de error; comparación por clase y código de motivo contra la instantánea del momento de confirmar (estado Confirmando); `metros_por_pixel_max_trazado` (provisional 1) y "acércate para unir"; CA-15, CA-15c, CA-39g, CA-39i, CA-39j.
- [BLOQUEO] 22b frente a 22: el talud contra un camino caía fuera del polígono o sobre el camino; margen del río medido de dos formas. → Contra un camino el talud queda dentro y se descuenta; huella del lote; margen a los puntos de entrada y salida con la huella; "borra lo que pisa su huella". Terraformación reglas 8 y 11 y caminos regla 12 actualizadas. CA-70 a 4,2845 m.
- [BLOQUEO] Números y matriz: CA-48 contra CA-48b, CA-81 contra la regla 5, CU-11 contra CU-05/I6, CU-07 contra la regla 11, CU-02/04/12 afirmaban "Limpia" con límites aplazados, frontera de 2,00 m (≤ frente a <), I10 fuera del mapa, I7/I9 tolerancias, tabla de clases incompleta, E84 frente a E192. → Corregidos; nota de lo que dan por hecho los casos "Limpia" (3 ramas a 90° o más); tabla de la regla 3 ampliada (`separacion_nodos`, `anillo_minimo`, `ajuste_terreno`, `bordes_se_cortan`, planos sin terminar, clics rechazados).
- [BLOQUEO] F1: salto de h detrás de los dos bordes, pendiente sin cota cerca del corte de las rectas, modo lineal sin proyección única ni recorte. → Validación del área frente a las dos rectas, signo por semiplanos, clamp y punto más cercano del eje con desempate; CA-81b.
- [BLOQUEO] Terraza: huella del lote, "desnivel" y "ancho llano útil" sin definir; generación circular. → Desnivel, `c_k = c_0 + k·h` con `c_0` por equilibrio y desempate, piezas separadas, ancho llano útil mínimo, cálculo en la consulta; lote como unidad en la interfaz; CA-64e/f/g.
- [RECOMENDADO] D3: clic derecho tembloroso. → El clic derecho solo cancela el gesto armado y suelta lo seleccionado; deshacer puntos y salir, solo con Esc (cámara reglas 15 y 19 ajustadas).
- [RECOMENDADO] Aplicados: O/U (ciclo, condiciones; CA-59d), Ctrl+clic sin objetivo (CA-08c), doble clic en la segunda pulsación, cámara (CA-24b, CA-21b con diálogo; reglas 18 y 19; CA-33), CA-59b con Ctrl+rueda, CA-34c sin "1e400", capturas de la matriz medibles.
- [RECOMENDADO] Elegidos sin pregunta (revisables): cambiar de subherramienta con un trazo en curso lo termina; los casos "Limpia" dan por hecho 3 ramas a 90° o más; `metros_por_pixel_max_trazado` = 1, provisional.
- [RECOMENDADO] Sin aplicar: contrato de render (presupuesto, costuras de malla en float32, orden de capas, z-fighting, niebla sobre la herramienta); tabla de codificación visual ("tenue" con tres significados, rayados que se pisan); etiquetas agrupadas a distancia; zanja (cota por vértice, aviso de contrapendiente, borde en lineal); muro suelto (lados A/B, ancho por lado); extremo de un trazo dentro de un cauce; proponer el otro tipo de cruce por longitud; camino sobre la huella de un encargo sin empezar; sustrato del relleno para el talud; ráfagas de deshacer; parámetros de paso; reglas sin criterio (12, 13, 18, 19, 20, 24); fixtures de la matriz (CU-03, 09, 10, 15, 17, 18); clic con el punto del último fotograma presentado.
- Desacuerdos: F1 y terraza (bloqueo solo en lo que cambia el resultado); huella (world-builder y systems: contradicción real); Ctrl+clic sin objetivo (no hace nada, por identidad exacta); gesto para añadir nodo (Ctrl+clic, elegido); trazar desde lejos y dos servicios del technical-artist (dentro de B3/D4).
- [PREGUNTA] aplazada por el usuario (no bloquea): límites de las uniones. Dependen además CU-02, CU-04 (3 ramas o más), CU-12 (4 ramas), CU-14 (4 ramas) y la forma de la unión en I9.
- Dependencias actualizadas a la vez: `interfaz/camara-y-controles` (reglas 10, 15, 18 y 19; CA-33), `logistica/caminos` (regla 12) y `mundo/terraformacion` (reglas 8 y 11), sin revisión propia de esos cambios.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 04c79fe8cd4922f51d007250ecbcbae9c2e09ca8
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 39c7847bd1e7496df280313059f12b650c3b59ab
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 1cdf103ff23bb4a4d09a788d3797e7acccf0352d
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: 26434d7c8d83a4a8c186ccba3d81e169c18f5ae3
- docs/10-sistemas/logistica/caminos/especificacion.md: bcba6df3774920914eba6b069823f64c54f508c9
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ba89bc800e2b20c67f5e55612bcfc2c9c26d9b00
- docs/10-sistemas/agua/hidrologia/especificacion.md: 82b36bd1f48de5389ab18aa1b801b7aeb86c3867
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Verificación acotada — 2026-11-23 — Verdict: APPROVED (B1–B7 resueltos), con alineación aplicada
Modo: lean, sin especialistas, acotada a los bloqueos de la tercera revisión (decisión del usuario).
- B1 (modelo de Editar, gestos armados, 2b, estados): reglas 2b, 2c y 15, tabla de estados. Resuelto.
- B2 (reunir con imán en Editar; nodo suelto): regla 15 y `logistica/caminos` regla 12. Resuelto.
- B3 ("calculando", dos servicios, revalidación, trazar desde lejos): reglas 4 y 11. Resuelto.
- B4 (huella frente a "respetar caminos"; margen del río): reglas 22 y 22b; coincide con terraformación regla 8 revisada. Resuelto.
- B5 (números y matriz; tabla de clases): regla 3 y `pruebas.md`. Resuelto.
- B6 (F1 del plano inclinado): F1 y regla 20. Resuelto.
- B7 (terraza: desnivel, generación, ancho llano útil, lote): regla 21. Resuelto.
- Elecciones de la sesión anterior, confirmadas por el usuario (2026-11-23): cambiar de subherramienta con un trazo en curso lo termina; los casos "Limpia" de la matriz dan por hecho un nodo de 3 ramas a 90° o más (provisional hasta los límites de uniones); `metros_por_pixel_max_trazado` = 1, provisional.
- Encaje con las revisiones del 2026-11-23 de terraformación y caminos: cinco desajustes, cuatro alineados como cambios sin revisión (abajo) y uno anotado.
- [RECOMENDADO] Pendiente: la consulta de un sitio que pide `logistica/caminos` (requisitos de interfaz) no tiene acción en esta especificación.

## Cambios sin revisión — 2026-11-23
Por las revisiones del 2026-11-23 de `mundo/terraformacion` y `logistica/caminos`, con aprobación del usuario:
- F2 y regla 13: la altura de la pasarela se mide sobre la orilla más alta (caminos regla 9); la propuesta y los avisos de margen comparan la cota del tablero con la del agua; el cruce muestra las dos orillas y el coste de los accesos. Requisitos de interfaz (campo de altura) ajustados.
- Regla 15: reunir añade un tramo nuevo sobre el hueco; el nodo arrastrado vuelve a su sitio (caminos regla 12).
- Regla 26: "inundado" pasa a "bajo agua" (terraformación regla 14).
- Tabla de la regla 3: cauce según caminos regla 9 (meandros, charcas, zanjas); "talud que no aterriza" y "huella sobre un acopio" (no construibles); "el acceso puede hacer de dique" (con aviso).
- `pruebas.md`: CA-16, CA-46, CA-46b, CA-47, CA-49, CA-53 y CA-78b.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: f664e86014549c7b6e08b04f3ac76e5d84922594
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 6378620266dc6baa141d72c9d414451916eec5a5
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 1cdf103ff23bb4a4d09a788d3797e7acccf0352d
- docs/10-sistemas/logistica/caminos/especificacion.md: 39a52be5614fb993142c717a2232c922ef8fd74a
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 65fa46045ea3cff3a5020da3e136c2309702b655

## Cambios sin revisión — 2026-11-23 (segunda tanda)
Por la segunda revisión de `mundo/terraformacion` y la tercera de `logistica/caminos` (ver sus `revisiones.md`), con aprobación del usuario:
- Regla 10: subherramienta **Pasarela** para colocar una pasarela suelta (elección del usuario, 2026-11-23); opción de material de los muros en Trazar.
- Regla 13: el cruce se detecta por la forma y el origen (cauce del río, rambla, meandro, zanja del jugador) y lleva un botón camino / vado / pasarela; por defecto, camino, sin propuesta por el agua (elección del usuario, 2026-11-23). Vado sobre lecho empinado no construible. Vado y pasarela también fuera de cauces.
- Regla 3: "relleno en un cauce: no construible" y "el acceso puede hacer de dique" pasan a un solo aviso de dique; filas nuevas: muro añadido a un camino (ajustada), desvío a un nodo (ajustada), corte en el cauce del río (no construible), conexión con el agua (aviso), muro terminado o pared de roca en la huella (no construible), acopio rechazado (clic rechazado); talud que no aterriza con `ancho_talud_max_m`.
- Regla 4: el aviso "bajo el agua" no cuenta para la revalidación.
- Regla 6 y estados del plano confirmado: Cerrando; diálogo de cancelar con el cierre previsto y los escalones abiertos.
- Regla 15: "reunir con…" (acción y gesto armado); cambiar el tipo de un tramo; pérdidas desglosadas al editar. Regla 16: ficha de tramo en obra con sus estados; acción "consultar un sitio". Regla 22: pérdidas en cadena desglosadas. Regla 26: "esperando material", "cerrando" y escalón abierto.
- F2: la altura se mide sobre el más alto de los terrenos de los dos extremos; tablero horizontal.
- `pruebas.md`: CA-44, 44b, 45, 45b y 46b reescritos; CA-45c, 45d, 45e, 53d, 53e, 55b, 78c, 78d y 78e nuevos; I5 y CU-18 ajustados.
- Pendiente: las acciones nuevas ("consultar un sitio", "reunir con…", subherramienta Pasarela) necesitan su tecla en `interfaz/camara-y-controles`, que está aprobada: el cambio va por `/propagate-design-change` (propuesta redactada en `production/informes/cambios-de-diseno/impacto-2026-11-23-camara-y-controles.md`, con J y Mayús+clic).
- Tabla de acciones de la regla 2: "alternar imán" y "suspender imán" también en Pasarela; la condición de altura incluye la regla 13 y la pasarela (propagación a cámara, 2026-11-23).
- En `logistica/caminos` se actualizó la nota de interfaz sobre la consulta de un sitio.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: d2a0a98f17ceb331d41a4d6adc7a5063bbb11319
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 83b04bddd28ee50fc87bc66db5d938614ab77aef
- docs/10-sistemas/logistica/caminos/especificacion.md: a3cda0a9cd450ed031b6f1ed86988b6268f68806
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 6214625bccf290c4b1c37f4d35da4bcbd3ceb3b0

## Cambios sin revisión — 2026-11-23 (tercera tanda)
Por la tercera revisión de `mundo/terraformacion` (ver su `revisiones.md`), con aprobación del usuario:
- Tabla de la regla 3: el muro terminado o la pared de roca en la huella no cuentan si son de su propio encargo, lote o camino; el solape tampoco cuenta entre encargos de un mismo camino; fila nueva "talud encima de un muro que no aterriza o no cabe en el área" (no construible).
- Estados del plano confirmado: "lo que decida obras" se muestra como bloqueado, con marca y aviso.
- Pendiente para la revisión de esta especificación: escalón abierto consultable (con su causa) mediante "consultar un sitio"; estado "bloqueado" en la regla 26; aviso de dique también en encargos de terreno sobre el cauce del río (ya cubierto por la fila de cauces y ramblas).
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 504adde2b94b91f4fc45038312f636fc1dfebe9a
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ff66580568f536a2533508961e73ca2f2abc99f3

## Revisión — 2026-11-23 (completa, tras las tres tandas) — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: M · Especialistas: ux-designer, systems-designer, technical-artist, qa-tester; síntesis: creative-director
Bloqueos: 5 · Recomendaciones: ~35 · Veredicto anterior resuelto: sí (B1–B7 de la verificación acotada siguen en pie)
Resumen: sin choque con los pilares ni con las teclas de cámara y controles. Las tres tandas dejaron la luz de la pasarela medida distinto que en caminos, una revalidación que rebotaba con el agua y las existencias, la excepción de nodo sin trasladar, el estado Bloqueado y el escalón abierto sin consulta, y dos criterios contradictorios. Se revisó en la misma sesión con las decisiones I1–I3 del usuario (todas las recomendadas). Aviso: la tercera tanda de cambios sin revisión se escribió en esta misma sesión. Basta una verificación acotada de lo tocado.
Hallazgos:
- [BLOQUEO] Regla 13 y CA-48: la luz se medía dentro del cauce y caminos la mide de extremo a extremo; sin regla de dónde caen los extremos. → I1: extremos a `separacion_nodos_min_m` del borde, en tierra firme; luz de extremo a extremo; filas "extremo fuera de tierra firme" y "tablero que toca el terreno"; F2 con `cota_terreno_max` (loma) y `cota_agua` como la más alta.
- [BLOQUEO] Regla 4: la revalidación comparaba avisos que cambian con el agua y las existencias (rebote al confirmar). → I2: esos avisos son notas y no cuentan; solo los motivos estructurales.
- [BLOQUEO] Regla 3: faltaba la excepción de las celdas de un nodo (muro ajeno y solape). → Añadida (caminos, regla 6).
- [BLOQUEO] Reglas 16 y 26 y estados: Bloqueado sin ficha ni salidas; escalón abierto sin consulta tras cancelar. → I3: el escalón se consulta con "consultar un sitio" (causa y borde); ficha de Bloqueado con motivo, obra que lo impide y cancelar; estados Bloqueado desde sin empezar y En obra, con sus salidas; la ficha de sitio da las dos superficies bajo un tablero.
- [BLOQUEO] pruebas.md: CA-17 imposible (toda pasarela lleva el aviso estacional); CU-09 contra la regla 10 (extremo de la pasarela). → Reescritos; CA-17b y CA-48b/c/d nuevos; CA-48 con la luz de extremo a extremo.
- [RECOMENDADO] Aplicado: diálogo de cancelar con los muros sin lados y rotulado "estimado"; el material del resumen cuenta la piedra de un corte propio; fila del talud sobre muro con su sangría arreglada.
- [RECOMENDADO] Sin aplicar: aviso estacional como nota fija sin contar ni recorrer; flujo de la pasarela suelta (queda seleccionada; campo "sobre orilla alta"); hondonada sin cauce: gesto de marcar vado o pasarela; motivo del cruce del río que nombre la salida; aviso de dique coherente con terraformación (l.134 y fila de cauces); cancelar camino entero o por tramo; Supr en Cerrando y Bloqueado; tabla única de marcas de estado (con el art-director); pérdidas con todo el ancho y el nodo suelto; talud sobre muro en relleno en 22b; terraza (fila de altura de escalón, n ≥ 1, tope); altura escrita absoluta frente a relativa; extremo enganchado a un nodo existente; acceso demasiado empinado a 4 m; F1 lineal en curvas cerradas; cruces múltiples y extremos dentro del cauce; "tres subherramientas" frente a cuatro (regla 1 y estados); Confirmando con ediciones; rayado de pérdidas igual al de no construible; imán sobre el tablero; marca del nodo suelto.
- [RECOMENDADO] A arquitectura (technical-artist): presupuesto de geometría del fantasma por fotograma; recalcular solo si cambia el punto resuelto; LOD de anotaciones con umbral en `data/`; prioridad de patrones en el shader; z-fighting; animación del fantasma con el tiempo del shader.
- [RECOMENDADO] Pruebas sin aplicar: CU-11, 15, 17 y 19 (nodos X) marcados "pendiente de límites"; criterios del cruce detectado (río, meandro, zanja, seca), aviso de dique completo, CA-78c partido con cifras, reunir con…, consultar un sitio con valores, CA-12 como tabla fila → código, fronteras de CA-45/55, CA-70 a ± 0,01 m, CA-13b y CA-22b por código.
Decisiones del usuario (2026-11-23): I1 extremos de la pasarela a la separación mínima del cauce; I2 la revalidación ignora los avisos de agua y existencias; I3 escalón abierto consultable con "consultar un sitio".
Depende de la [PREGUNTA] aplazada de uniones: CU-02, 04, 11, 12, 14, 15, 17 y 19; la forma de la unión en I9; el polígono de unión de las capturas.
Huellas (git hash-object):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (revisada por los especialistas): 504adde2b94b91f4fc45038312f636fc1dfebe9a
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (revisada por los especialistas): 83b04bddd28ee50fc87bc66db5d938614ab77aef
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (revisada): 8988eabf27f5ee980e83502c2dc49eecf4a7a4b6
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (revisada): 9b917f787962d76e08f9f900642627e0e7a08639
- docs/10-sistemas/mundo/terraformacion/especificacion.md: ae583059d87c144a23675447cafddc60eb8d19f2
- docs/10-sistemas/logistica/caminos/especificacion.md: 5200e610ee823e4a84af9936d705d46d9f219fcb
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Cambios sin revisión — 2026-11-23 (tras la cuarta revisión de terraformación)
Por la cuarta revisión de `mundo/terraformacion` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 3 (tabla): se quitan las filas "Tramo de camino con terraformación dentro de `margen_borde_rio_m`" y "Corte dentro del cauce del río"; la fila de la huella ya no nombra el margen del río (T-D3: el río es orografía).
- Reglas 22b y 25, notas y Referencias cruzadas: sin margen del río; se quita `margen_borde_rio_m` de los parámetros que se usan.
- Tabla "Plano confirmado": Bloqueado → Cancelado o Cerrando (sin empezar, no deja nada; empezado, pasa por Cerrando), alineado con los estados de terraformación.
- pruebas.md: CA-71c, CA-76 y CA-78d reescritos.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 9d7cefa5275a907aa2b9355d02f0905edff07c24
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: a60fc494cb58b9cc8ead893ba6df176a003e99d5
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f5d7ccd528b87aa4f75893b4f9a23d3416fdc7b4

## Cambios sin revisión — 2026-11-23 (tras la quinta revisión de caminos)
Por la quinta revisión de `logistica/caminos` (ver su `revisiones.md`), con aprobación del usuario:
- Regla 3 (tabla): fila de dique reescrita (solo relleno o superficie elevada en un cauce o una zanja; no un vado ni un tablero); filas nuevas: crecida ordinaria e "intransitable ahora" (construible con aviso); pasarela baja sobre obras y vado o pasarela fuera de cauce, zanja u hondonada (no construible); obra de terreno bajo una pasarela sin holgura (construible con aviso de pérdida).
- Regla 13: el tramo de cruce se marca también en una hondonada; vado y pasarela solo sobre cauce, zanja u hondonada.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: a4f7ca305494598db487b477872351dcf9047834
- docs/10-sistemas/logistica/caminos/especificacion.md: 9e23e4e7ac925d715ad383b8cfddd47ed804b9eb

## Verificación acotada — 2026-11-23 — Verdict: NEEDS REVISION menor (revisada en la misma sesión)
Modo: lean · Tamaño: S · Especialistas: ninguno (lentes aplicadas por la sesión principal)
Bloqueos: 5 (todos de alineación con lo revisado hoy) · Recomendaciones: 1 · Veredicto anterior resuelto: sí (los 5 bloqueos de I1–I3)
Resumen: los 5 bloqueos de la revisión anterior están resueltos (luz de extremo a extremo; revalidación con notas; excepción de nodo; Bloqueado y escalón abierto con "consultar un sitio"; CA-17, CU-09 y CA-48). La alineación de hoy con terraformación (cuarta) y caminos (quinta) dejaba cinco desajustes, todos de arreglo directo y sin decisiones de diseño, que se aplicaron en la misma sesión. Con cámara y controles (aprobada) no hay choque. Necesita una verificación independiente de estos cinco puntos.
Hallazgos:
- [BLOQUEO] Regla 13: extremos de la pasarela "a separacion_nodos_min_m del borde del cauce", sin borde en una hondonada. → En una hondonada, los extremos son los nodos del tramo marcado, en tierra firme; CA-48f.
- [BLOQUEO] Regla 3 y regla 4: los avisos nuevos "se inundará en crecidas ordinarias" e "intransitable ahora" dependen del agua y contaban en la revalidación. → Notas; CA-17d.
- [BLOQUEO] Estados del plano confirmado: Bloqueado solo por el resto partido y revalidación solo con "la obra que lo impedía". → Alineado con caminos (obra ajena que cambia celdas; revalidación con cualquier encargo con huella en sus celdas; aviso la primera vez).
- [BLOQUEO] Regla 24: terraformación (T-D2) añadió coste de preparación, vaciar y retirar acopios sin acción en la interfaz. → Acciones y coste en el plano; CA-87.
- [BLOQUEO] pruebas.md: CA-17b y CA-48b duplicados con contenido distinto. → CA-17c y CA-48e.
- [RECOMENDADO] Sin aplicar: "consultar un sitio" solo sin herramienta, así que con la herramienta de terreno activa no se llega a un escalón abierto (ux-designer, cuarta revisión de terraformación).
Huellas (git hash-object):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (verificada): a4f7ca305494598db487b477872351dcf9047834
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (verificada): a60fc494cb58b9cc8ead893ba6df176a003e99d5
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (tras arreglar): 9ddbcd0319c547e103515cd470a9517d53cb4031
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (tras arreglar): 67fde149861205f92dbeb250aa10a7f037147918
- docs/10-sistemas/mundo/terraformacion/especificacion.md: f9924ce119663cfa87d0d68c34e285dc0b46ee10
- docs/10-sistemas/logistica/caminos/especificacion.md: 9e23e4e7ac925d715ad383b8cfddd47ed804b9eb
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4e15a76fa99cd67f6c8429caf125e600218bed33
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445

## Revisión — 2026-11-25 (completa, sesión herramientas-r2) — Verdict: NEEDS REVISION
Modo: full · Tamaño: L · Especialistas: ux-designer, systems-designer, qa-tester; síntesis: creative-director
Bloqueos: 11 (8 de redacción, corregidos en la sesión; 3 piden decisión del usuario) · Recomendaciones: ~15 · Veredicto anterior resuelto: sí (los 5 de la verificación acotada del 2026-11-23 siguen resueltos)
Resumen: revisión independiente de los cambios del 2026-11-25 (pilar y pasarela Bloqueada, regla 8 con cola, retirar y rechazo, tabla del plano confirmado con la opción A, «orilla seca», «durante el paso k»). Sin choque con los pilares. Los cambios no trasladaban del todo caminos y `partida/tiempo`, y `pruebas.md` no tenía criterios para lo nuevo; se corrigió la redacción en la sesión. Quedan tres decisiones de diseño, anotadas como preguntas 5, 6 y 7: hasta decidirlas no está lista para aprobar.
Hallazgos:
- [BLOQUEO] Regla 3: la fila "Pasa a Bloqueado" no era una clase de parte del plano y "sin apoyo" no estaba definido. → Fuera de la tabla (nota debajo); el criterio es el de caminos regla 9 ("rebaja el terreno bajo un extremo"); la fuente es la regla 9. Fila del pilar alineada con caminos (camino, vado, edificio o acopio existentes). Aviso de pérdida de la pasarela solo si está construida o en obra. Corregido.
- [BLOQUEO] Estados del plano confirmado: faltaban En cola, Empezado → Cortado y Construido ↔ Cortado; En reemplazo → Construido no recogía Cortado y chocaba con la regla 6 (solo sin empezar; si empezó, Cerrando); Partido desde Sustituido y Cerrando; editar como forma de cancelar. → Corregido.
- [BLOQUEO] Regla 2: faltaban "Retirar orden en cola" y la condición de Ctrl+Mayús+Z (en cola / aplicado sin empezar / empezado o modo de validación). → Filas añadidas; regla 6 y 8 alineadas. Corregido.
- [BLOQUEO] Regla 8: "en cola" no cubría la orden dada con el juego corriendo y pausada antes de su paso (`partida/tiempo`, regla 8); retirar en modo de validación. → Corregido.
- [BLOQUEO] Requisitos visuales: Bloqueado usaba el icono de prohibido del plano sin confirmar. → Marca propia (forma concreta, art-director). Corregido.
- [BLOQUEO] Regla 20: "todo el área queda del lado…" prohibía puntos detrás de un borde y chocaba con F1, su ejemplo y CA-60c. → Condición sobre los segmentos de borde. Corregido.
- [BLOQUEO] Dependencias: cámara y controles y `partida/tiempo` figuraban en borrador; la fila de avisos estaba incompleta. → Corregido.
- [BLOQUEO] pruebas.md: CA-48b con el código viejo y dos casos; sin criterios para pilar, pasarela Bloqueada, obra bajo pasarela, retirar, rechazo, reemplazo, partido, desmantelado y superposición; "tick" en CA-26/27. → CA-48b partido (CA-48g); CA-25b–i, CA-45f, CA-48h, CA-48j–p, CA-53f nuevos; CA-24b, CA-21b, CA-22, CA-25, CA-26, CA-27 ajustados; CA-46 y CA-47 marcados pendientes de la pregunta 7. Corregido.
- [BLOQUEO, decisión] Pregunta 5: plano retirado o rechazado con otro plano de la misma herramienta (un solo plano por herramienta). Opciones en la especificación; recomendada (a) fusionar como trazos nuevos.
- [BLOQUEO, decisión] Pregunta 6: Supr en Editar es "borrar nodo" y tapa la retirada sin diálogo. Opciones; recomendada (a) en Editar, Supr sobre un nodo de un plano en cola retira el plano entero.
- [BLOQUEO, decisión] Pregunta 7: F2 contra la orilla seca: el ejemplo, CA-46 y CA-47 ponen los extremos bajo agua; con orilla seca el término del agua y los avisos de margen no se dan al trazar. Opciones; recomendada (a) medir contra el nivel de crecida ordinaria.
- [RECOMENDADO] Sin aplicar: forma de las marcas "en cola", "confirmado, sin empezar", nodo suelto y Cortado, y lista de los cinco rayados (art-director); la sección de islas fija el aspecto de marcas de `interfaz/avisos` y su "contorno discontinuo" se parece a la silueta de Ajustada; fichas de plano en cola, en reemplazo y partido, lista del contador (¿la dibuja tiempo o trazado?) y diálogo de cancelar sin empezar; acción que produce Desmantelado; planos en cola tras cargar (sin historial); "un mod" como causa de Bloqueado de un tramo (no está en caminos) y su vuelta; rango de altura de pasarela min < max frente a ≤ en caminos; holgura frente a histéresis en 0,1; sentido de la tolerancia en F2; CA-12 sin valores; códigos en lugar de texto en CA-45/47; IDs desordenados (reordenar sin renumerar).
- Propuestas a otras especificaciones: `interfaz/camara-y-controles` (aprobada) necesita retirar con Supr y Ctrl+Mayús+Z (ya pendiente desde `partida/tiempo`) y lo que se decida en la pregunta 6.
Huellas (git hash-object):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (revisada): 7f5f7080e932445613176a83d9897405c66630af
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (revisada): e736900a27c611963729387c3c56a25faa8f3cf3
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (tras corregir): c75091cb2585f3dbba983ca163aa60803a2d4e2a
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (tras corregir): 6e382b7df70afee56b1a235db01159e52926bac5
- docs/10-sistemas/logistica/caminos/especificacion.md: 2a91e0be373753f2e4dc098eb451ffaafe1ec332
- docs/10-sistemas/mundo/terraformacion/especificacion.md: 641e6420f5ff665c7acfe00f6336c8bfcaa92ad5
- docs/10-sistemas/partida/tiempo/especificacion.md: bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Cambios sin revisión — 2026-11-25 (decisiones tras herramientas-r2)
Decisiones del usuario (2026-11-25) sobre las preguntas 5, 6 y 7 de la revisión herramientas-r2, todas con la opción (a), aplicadas en la sesión herramientas-dec:
- H1 (pregunta 5): regla 8, punto nuevo «Plano que vuelve»: un plano retirado o rechazado pasa a ser el plano de su herramienta o, si ya tiene uno, se le añade como trazos nuevos con sus problemas marcados, en un solo paso de deshacer y sin su historial previo; sin interrumpir el trazo en curso ni la selección; varios de la misma herramienta en un mismo paso, uno tras otro en orden de aplicación, cada uno en su paso. Regla 6 (el plano que vuelve es un paso), tabla de estados de la herramienta (dos filas nuevas) y tabla del plano confirmado (En cola → sin confirmar) alineadas.
- H2 (pregunta 6): reglas 2, 8 y 15: en Editar, Supr sobre un nodo de un plano en cola retira el plano entero sin diálogo y "borrar nodo" no actúa sobre planos en cola.
- H3 (pregunta 7): F2 se mide contra `cota_crecida` (el más alto de los niveles de crecida ordinaria de las celdas del tramo de cruce, hidrología regla 14 y F6; fuera del mapa estático, la celda más cercana, como el aviso de crecida de caminos), en lugar del agua actual. Ejemplo rehecho con el agua bajo las orillas; nota de la pregunta quitada. Ajustados: textos de "margen escaso" y "nacerá Cortada", `holgura_pasarela_m` (variable y parámetro), regla 3 (fila de margen), regla 13 (el cruce muestra la altura sobre la crecida), requisitos visuales (nivel de crecida dibujado bajo el tablero y en lo que necesita la vista), interacción y referencias cruzadas con hidrología, petición a hidrología (cubierta por F6).
- Preguntas abiertas 5, 6 y 7 cerradas con la decisión y la fecha.
- pruebas.md: CA-25i escrito; CA-25j, CA-25k, CA-25l y CA-47c nuevos; CA-46, CA-47, CA-46b y CA-17b reescritos con el nivel de crecida ordinaria.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 3e19378a8c5fc5d3d561453ce6636b4d6e6826c9
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 67b37cf9898f56ac36fb59038d99143c2f2e6954
- docs/10-sistemas/agua/hidrologia/especificacion.md: a225bf76c528d73496f25a253988e58d57cb1399

## Cambios sin revisión — 2026-11-25 (criterio sin marcas ni avisos predictivos)
Criterio de diseño del usuario (2026-11-25), aplicado en la sesión herramientas-cri: se avisa del estado, no de la predicción; las marcas son de la obra, no del mundo; no hay «zanja del jugador» como concepto propio.
- Regla 3: la clase «construible con aviso» dice lo que ya pasa, nunca lo que podría pasar. Quitadas las filas de dique («el relleno puede hacer de dique»), crecida («se inundará en crecidas ordinarias»), margen de la pasarela («margen escaso», «nacerá Cortada»), vado que «nacerá Cortado», nivel según las estaciones, «el agua entrará al terminar el último corte» y «el agua del cauce se redistribuirá». Se mantiene «intransitable ahora» (agua de hoy). Nota nueva bajo la tabla: sin avisos predictivos.
- Regla 4: la lista de notas que no cuentan en la revalidación queda en «bajo el agua», «tierra que falta», material insuficiente e «intransitable ahora»; ejemplo de número dentro de un motivo cambiado.
- Regla 13: el cruce es un cauce o una hondonada por su forma; una excavación del jugador cuenta solo si su forma la hace hondonada. El cruce muestra el agua de hoy y la altura del tablero sobre ella como datos, sin avisos. Quitada «zanja» de la fila de vado o pasarela fuera de cauce (regla 3) y del último punto de la regla 13. Regla 25: «cauces» sustituido por «terraza que toca un cauce», con la nota de que cortar o rellenar un cauce no lleva aviso.
- F2: la propuesta sale del terreno que el jugador ve hoy (`altura_pasarela_min_m` sobre la orilla alta y sobre la loma más alta bajo el tablero). Sin `cota_crecida`, sin `margen` y sin avisos; el ejemplo se rehace. Quitado el parámetro `holgura_pasarela_m`. La medida contra la crecida ordinaria de H3 (pregunta 7) queda sin efecto; la pregunta 7 lo dice.
- Interacción con hidrología, referencias cruzadas, requisitos visuales (cruces y lo que necesita la vista) y petición a hidrología: sin nivel de crecida.
- Fantasía: «sin sorpresas» acotado a la obra; el mundo puede sorprender.
- Marcas: «Cómo se ven reemplazo, partido e islas» y la tabla del plano confirmado: las marcas de reemplazo, hueco de un Partido y nodo suelto se ven solo con una herramienta de trazado abierta o mientras la obra que las causa está en ejecución; sin herramienta ni obra, sin marcas persistentes; la ficha y «consultar un sitio» siguen dando el estado. Requisito visual nuevo «Marcas de obra, no del mundo». Las marcas de isla, «atrapado», «nadie llega» y Cortado se quedan (avisos de estado de `interfaz/avisos` y caminos). Pregunta 4 cerrada.
- pruebas.md: CA-15, CA-17, CA-17b, CA-17d, CA-44, CA-44b, CA-45, CA-48, CA-48e, CA-48p, CA-77b y CA-78d ajustados; CA-45d, CA-46, CA-47, CA-47c y CA-48m reescritos; CA-46b sin crecida.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 71b82cca5ac5196bbcf0f036ca92ee3388bd6d43
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 7e23493955cfd86c3316a379b4289c000ff16316

## Cambios sin revisión — 2026-11-25 (respuestas 1-3 y validación por la física)
Respuestas del usuario (2026-11-25) a las preguntas 1-3 de la entrada anterior, todas con la opción (a), y su principio «el juego valida la física, no el estado del agua» (propuesta-pilares-2026-11-25), aplicados en la sesión herramientas-c2:
- Pregunta 1: regla 7: un plano sin confirmar solo se ve con alguna herramienta de trazado abierta; el de la otra herramienta, tenue y "pendiente". Requisitos visuales: punto nuevo «Plano sin confirmar»; en «Marcas de obra», el fantasma y el plano sin confirmar solo con herramienta.
- Pregunta 2: regla 8 y requisito visual «Plano confirmado»: «en cola» y «confirmado, sin empezar» se ven mientras la obra existe, con o sin herramienta.
- Pregunta 3: reglas 3 y 13: un vado con el agua de hoy por encima de su umbral no lleva aviso (tampoco «intransitable ahora», que queda para caminos que no son vado ni pasarela); el cruce solo muestra la profundidad actual como dato.
- Validación por la física: regla 3, párrafo nuevo «Se valida la física, no el agua del momento»: ninguna clase depende del agua de hoy; se puede trazar y confirmar con el río crecido y la obra espera por la simulación (caminos y terraformación). Quitado «con agua visible» de la fila «extremo de pasarela fuera de orilla seca» y «agua visible» de la fila del acopio. Regla 13: la orilla seca se valida solo por la orografía (fuera de los cauces del mapa estático). F2: el agua de hoy no mueve la propuesta, tampoco con el río por encima de las orillas. Casos límite: el agua no cambia la clase de una parte. Interacción con hidrología: agua por celda, sin tratar ninguna masa de agua como entidad.
- Preguntas abiertas 8, 9 y 10 añadidas y cerradas con la decisión y la fecha.
- pruebas.md: CA-03e, CA-25m y CA-45g nuevos; CA-07b, CA-15, CA-48b y CA-48g reescritos o ampliados para que el agua no cambie la clase; CA-44 y CA-78d sin «charca» (el agua no es entidad), CA-78d con el acopio sobre agua aceptado.
- Pendiente fuera de estas rutas (propuesto en el informe): caminos define la orilla seca con «sin agua visible al trazar»; terraformación, regla 5, rechaza el acopio sobre agua visible.
Huellas (git hash-object, tras los cambios):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: b16f1bcde7b79a419f6fe2109e1357c2b51794dd
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: d7cf8f4e8f5f9c64fa2b17ec6cd4cf417a00f715

## Revisión — 2026-11-25 (independiente, sesión herramientas-v) — Verdict: APPROVED (tras corregir en la sesión los bloqueos de coherencia)
Modo: lean (la sesión se lanzó sin ventana; lentes aplicadas por la revisión, sin especialistas) · Tamaño: L · Especialistas: ninguno
Bloqueos: 4 (todos de coherencia o de alineación mecánica, corregidos en la sesión; ninguno pide decisión) · Recomendaciones: 4 · Veredicto anterior resuelto: sí (preguntas 5, 6 y 7 de herramientas-r2 cerradas por el usuario; 8, 9 y 10 también)
Resumen: revisión independiente de lo cambiado desde herramientas-r2 (H1, H2, H3 sin efecto, criterio sin marcas ni avisos predictivos, respuestas 1-3 y validación por la física). Sin choque con los principios del usuario del 2026-11-25 ni con `partida/tiempo` y `interfaz/camara-y-controles` (aprobadas, sin cambios desde herramientas-r2). La retirada de avisos predictivos se había llevado también el aviso de conexión que el usuario mantuvo, y quedaba la transición Empezado → Cortado que caminos ya retiró; corregidos. Lista para aprobar.
Hallazgos:
- [BLOQUEO] Regla 3: faltaba el aviso de conexión ("el agua entrará al terminar el último corte"), que el usuario mantuvo (terraformación, regla 3, punto 4): solo con agua visible hoy junto al tramo de conexión; es el efecto seguro del plan, no una predicción. → Fila nueva (construible con aviso, `conexion_agua`, nota que no cuenta en la revalidación); nota bajo la tabla, «Se valida la física», regla 4 (lista de notas) y regla 25 alineadas. pruebas.md: CA-78d con la hondonada seca hoy (sin aviso) y CA-78f nuevo (con agua, con 0,04 m, en un camino y en la revalidación). Corregido.
- [BLOQUEO] Estados del plano confirmado y nota de la regla 3: "Empezado → Cortado" y "si se termina con el agua por encima, nace Cortado" chocaban con caminos (estados: un vado o una pasarela no terminan con el agua por encima; su obra espera bajo agua; sustituye "En obra → Cortado"). → Fila quitada; nota de la regla 3 reescrita. Corregido.
- [BLOQUEO] Marcas de obra: no recogían la espera «bajo agua» de una obra de camino o de terreno (caminos, regla 6; terraformación, reglas 14 y 15). → Nota bajo la tabla del plano confirmado (obra parada, no estado del plano; sin aviso previo; aviso solo si se alarga) y punto en «Marcas de obra, no del mundo»; «Se valida la física» enlaza a ella. pruebas.md: CA-78g nuevo. Corregido.
- [BLOQUEO] Casos límite: "si un plano confirmado deja de ser construible antes de empezar, lo resuelve obras" no coincidía con Bloqueado de la tabla del plano confirmado. → Pasa a Bloqueado; el agua del momento nunca lo deja Bloqueado. Corregido.
- Comprobado sin cambios: la fila del extremo de pasarela fuera de orilla seca depende solo de la orografía ("dentro de un cauce del mapa estático"), sin agua visible; regla 13 y CA-48b coinciden. Caminos ya no exige "sin agua visible al trazar" (deja sin efecto C-D3 b) y terraformación, regla 5, acepta el acopio sobre agua: lo pendiente de la entrada anterior quedó resuelto fuera de estas rutas.
- [RECOMENDADO] `interfaz/camara-y-controles` (aprobada): siguen sin recoger Supr sobre un plano en cola (retirar, también en Editar: pregunta 6) y Ctrl+Mayús+Z. Propuesta para /propagate-design-change desde la principal.
- [RECOMENDADO] Siguen sin aplicar las recomendaciones de herramientas-r2 para el art-director (forma de las marcas "en cola", "confirmado, sin empezar", nodo suelto, Bloqueado y Cortado; lista de rayados), fichas de plano en cola, en reemplazo y partido, acción que produce Desmantelado y planos en cola tras cargar. No bloquean.
- [RECOMENDADO] Caminos, regla 6, deja "a confirmar por el usuario" que el agua bajo el tablero no para una pasarela (solo sus extremos). Esta especificación remite a caminos; si el usuario lo confirma o lo cambia, no hay que tocarla.
- [RECOMENDADO] `agua/hidrologia` sigue sin nombrar esta especificación entre quienes leen el agua por celda (petición ya anotada en Dependencias).
Huellas (git hash-object):
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (revisada): b16f1bcde7b79a419f6fe2109e1357c2b51794dd
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (revisada): d7cf8f4e8f5f9c64fa2b17ec6cd4cf417a00f715
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md (tras corregir): b127b1700e428f3c4f798b3f879eba62b3e3194b
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md (tras corregir): 68bbabb030b22c6f55b6deec3696b7281db99c91
- docs/10-sistemas/logistica/caminos/especificacion.md: 121e79c9ca626707e72a11a70d0308621df307c6
- docs/10-sistemas/mundo/terraformacion/especificacion.md: d7eb585e1d49aa406ec6edc36ff2b2b5d4bed325
- docs/10-sistemas/agua/hidrologia/especificacion.md: f6366f16b8d4a0cc75fbabcf6ef8c4ec8b5fc3f6
- docs/10-sistemas/partida/tiempo/especificacion.md: bde5633c452f12fc73c5f3441a1c16987a1375b7
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 4698148073fd28fa9349fe9a066d64f3ab48dcbf
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- production/informes/cambios-de-diseno/propuesta-pilares-2026-11-25.md: 67beacd7d2eec85a2838f080abbf6ab072eb265a
- .claude/skills/design-review/SKILL.md: 382fbdd32c3ec748ff1610eff3ab71d7ba528b29

## Decisión del usuario — 2026-11-25 (tras la revisión herramientas-v)
- **Aviso de obra parada bajo agua cuando la espera se alarga** (añadido por la revisión herramientas-v en «espera bajo agua»): el usuario lo confirma. Es un aviso del estado actual (la obra lleva tiempo parada), no una predicción. Sin cambios en la especificación.

## Aprobación del usuario — 2026-11-25
Con la revisión herramientas-v en «lista para aprobar» y sin cambios desde entonces, el usuario aprueba la especificación (estado: aprobado). Aprobada la base (caminos y terreno); la extensión (canales, zonas y edificios) sigue por diseñar. Desde aquí, cualquier cambio pasa por `/propagate-design-change` y se aplica en modo admin. Pendiente fuera de este documento: alinear `interfaz/camara-y-controles` (Supr y Ctrl+Mayús+Z para retirar un plano en cola), también en modo admin.

## Cambios en modo admin — 2026-11-26 (reglas que no son física; vados y pasarelas sin detección)
Sesión principal en modo admin. Aplica `production/informes/cambios-de-diseno/propuesta-admin-2026-11-25.md` (apartados A y B) con sus correcciones obligatorias y las preguntas [P-xx] resueltas con su opción (a), contrastado con el texto vigente de `logistica/caminos` (aprobada, 2026-11-26). Sin /design-review; el estado no cambia.
- **Contra caminos:** el rango `altura_pasarela_min_m`–`altura_pasarela_max_m` pasa a `altura_pilar_max_m` (altura de 0 a 8 m por extremo; ningún pilar más alto: `altura_pilar`); CA-45f sigue la regla 9 de caminos (un pilar fijo a cada lado de la franja del camino de debajo, nunca sobre él; vano ≤ `separacion_pilares_m`); el acopio corta el paso en cualquier sitio y sus celdas se pueden recorrer en cuanto se vacía; una pasarela sin empezar pasa a Bloqueado si el terreno queda por encima del tablero o un pilar pasa de `altura_pilar_max_m`. La hondonada desaparece, como en caminos.
- **Regla 3:** filas de pasarela (altura de los pilares, `pendiente_tablero`, `tablero_corta_terreno`, `pasarela_sobre_ocupado`, `pilares_recolocados` como ajuste), muros (`muro_sin_apoyo`), acopio (rechazo bajo un tablero; `acopio_corta_camino`; fila «huella sobre un acopio» retirada), terraza (`ancho_llano` pasa a aviso; sin `cauce_en_terraza`), tierra y material sin los acopios con agua, `conexion_agua` «con la apertura». Retirados `luz_maxima`, `longitud_vado`, `extremo_fuera_de_orilla_seca`.
- **Reglas 4, 5, 15, 16, 21–25, estados, interacción, casos límite, parámetros, requisitos y referencias** según la propuesta (demoler muro desde la ficha del muro; acopios que vacía la obra en el resumen).
- **Decisiones del usuario del 2026-11-26 (nuevas):**
  - **Sin detección de cruces** (regla 13, reescrita como «Vados y pasarelas»): Trazar siempre traza caminos; no marca cauces ni ofrece botón. El vado y la pasarela son subherramientas (se añade **Vado**) o un cambio de tipo en Editar; se encadenan con el imán en cualquier orden (camino hasta la orilla y después pasarela enganchada a su último nodo, o pasarela primero y caminos desde sus extremos), y los accesos llevan la rampa, los taludes y los muros que pida la física. La acción «cambiar tipo de cruce» pasa a «cambiar tipo de tramo», solo en Editar.
  - **F2 con margen propio:** `margen_propuesta_pasarela_m` = 0,5 (rango 0–2), nuevo en Parámetros. La propuesta es la misma altura en los dos extremos, el margen más lo que sube el terreno bajo el tablero sobre la recta de los extremos. No es condición.
- `pruebas.md`: reescritos CA-07b, CA-16, CA-17, CA-44, CA-44b, CA-45, CA-45c, CA-45f, CA-45g, CA-46, CA-46b, CA-47, CA-47b, CA-47c, CA-48, CA-48b, CA-48c, CA-48e, CA-48f, CA-48g, CA-48h, CA-53f, CA-64f, CA-67c, CA-67d, CA-78d y CA-78f; CU-09 renombrado; nuevos CA-45h, CA-88, CA-89, CA-90, CA-91 y CA-92.
- Preguntas abiertas: entradas 11 (reglas que no son física) y 12 (detección de cruces y F2), cerradas.
Pendiente fuera de este documento: `interfaz/camara-y-controles` (subherramienta Vado con su tecla; «cambiar tipo de tramo» solo en Editar); `data/` y el registro TR, si existen: quitar `altura_pasarela_*`, `luz_pasarela_max_m` y `longitud_vado_max_m`, y añadir `margen_propuesta_pasarela_m`.

## Cambios en modo admin — 2026-11-26 (sin vados)
Decisión del usuario (2026-11-26, tomada en la revisión de diseño de `interfaz/avisos` y confirmada en esta sesión): el vado deja de existir. Se quita la subherramienta Vado que la entrada anterior había añadido por error. La regla 13 pasa a llamarse «Pasarelas»: un camino que cruza un cauce sin pasarela es un camino normal, que se cruza a pie mientras el agua es poca (`logistica/caminos`, reglas 8 y 9). Se quitan las demás menciones del vado (reglas 2, 2c, 3, 10, 11, 15, 16, 22, estados, casos límite, dependencias, requisitos visuales). `pruebas.md`: CA-07b, CA-44, CA-44b, CA-45, CA-45g, CA-45h, CA-47, CA-47c, CA-45f, CA-48, CA-48k, CA-55, CA-78g, CA-89 y CU-09 ajustados; CA-45b y CA-48e retirados.

## Cambios en modo admin — 2026-11-26 (propagación de recursos-y-materiales)
Sesión principal en modo admin, con las decisiones de `produccion/recursos-y-materiales` (borrador, 2026-11-26; su sección Dependencias). Sin /design-review; el estado no cambia.
- Referencia rápida, Dependencias y Referencias cruzadas: añade `produccion/recursos-y-materiales` (débil): existencias por recurso y variante y lo reservable (su regla 7 y F3) para el resumen del plano. Regla 5 lo cita: «lo que hay» es lo reservable. El resumen y su aviso de «falta» no cambian. `relacionados` lo añade. Sin cambios en pruebas.md.

## Cambios en modo admin — 2026-11-26 (propagación de ciclo-de-luz)
Sesión principal en modo admin, con lo que deja `interfaz/ciclo-de-luz` (borrador completo, 2026-11-26, sesión luz-ds; su regla 10 y su sección Dependencias). Sin /design-review; el estado no cambia.
- Requisitos visuales: nuevo punto «Sin sombreado»: las marcas de obra y de plano de esta herramienta se dibujan sin sombreado y no les afectan la luz ni el tono (ciclo de luz, regla 10).
- Referencia rápida, Dependencias y Referencias cruzadas: añade `interfaz/ciclo-de-luz` (débil). `relacionados` lo añade.
- `pruebas.md`: nuevo CA-78h (captura: las marcas iguales a mediodía, de noche y con la luz fija); `relacionados` añade las pruebas de ciclo de luz.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre las preguntas de admin5)
Sesión principal en modo admin, con las opciones recomendadas que el usuario aceptó el 2026-11-26 para `logistica/caminos` (madera de una pasarela borrada o desmantelada). Sin /design-review; el estado no cambia.
- Regla 3 (tabla del plano, obra bajo una pasarela): el aviso dice que se perderá la pasarela, ya no «y su madera»; la madera se recupera entera, como montón suelto en la celda libre más cercana al centro de la pasarela fuera de la huella de la obra.
- Regla 22: el diálogo de confirmar de una edición que destruye una pasarela desglosa la madera que se recupera, no la que se pierde; la confirmación aparte al desactivar «respetar caminos» dice «se recuperan M m³ de madera de las pasarelas» en lugar de «no se recuperan».
- pruebas.md: CA-53e (la madera aparece como recuperada) y CA-53f (el aviso dice que la madera se recupera).
- Sin aplicar (en el informe a la principal): la tabla de estados de la obra (Construido → Desmantelado, «el jugador lo elimina») no refleja que desmantelar una pasarela terminada es ahora una obra que cuesta trabajo; falta decidir su estado y su marca mientras dura.

## Cambios en modo admin — 2026-11-26 (decisiones del usuario sobre el desmantelamiento)
Sesión principal en modo admin, con las opciones recomendadas que el usuario aceptó el 2026-11-26 para `logistica/caminos`. Cierra lo que la entrada anterior dejó sin aplicar. Sin /design-review; el estado no cambia.
- Estados del plano confirmado: estado nuevo **Desmantelando**. Filas nuevas Construido, Cortado o En reemplazo → Desmantelando (eliminar una pasarela terminada encarga su desmantelamiento) y Desmantelando → Desmantelado; la fila → Desmantelado queda para los tramos que no son pasarela. Nota: la pasarela se sigue recorriendo hasta que termina, se corta con el agua sin salir del estado y una obra ajena la puede partir; si el desmantelamiento se puede cancelar depende de una pregunta abierta de caminos.
- Requisitos visuales: punto nuevo «Desmantelando» (marca de obra con icono y texto, sin color, solo mientras dura la obra, con la pasarela dibujada debajo como construida); «desmantelando» añadido a las listas de «Marcas de obra, no del mundo» y «Sin sombreado».
- pruebas.md: CA-48o acotado a un tramo que no es pasarela; nuevos CA-48q (pasarela Construida o En reemplazo eliminada → Desmantelando → Desmantelado) y CA-78i (captura de la marca, sin herramienta y con ella, sin color e igual en las tres luces).

## Cambios en modo admin — 2026-11-26 (propagación de luz-rev y clima-rev)
Sesión principal en modo admin, con la regla 10 ampliada de `interfaz/ciclo-de-luz` (luz-rev, decisiones del usuario del 2026-11-26: D2 y D3). De clima-rev no hay nada que propagar aquí. Sin /design-review; el estado no cambia.
- Requisitos visuales, «Sin sombreado»: ampliado a sin niebla ni procesado de pantalla. Las marcas de esta herramienta no son críticas y quedan con oclusión; las críticas que van siempre encima (Cortado, islas, «atrapado», «nadie llega») son de `logistica/caminos` y de `interfaz/avisos`.
- Dependencias y Referencias cruzadas: la fila de `interfaz/ciclo-de-luz` recoge la ampliación. Ya estaba en la Referencia rápida y en `relacionados`.
- pruebas.md: CA-78h comprueba también que no hay niebla ni procesado y que un edificio tapa una marca no crítica.

## Cambios en modo admin — 2026-11-26 (decisiones de las segundas revisiones)
Sesión principal en modo admin, con las decisiones del usuario del 2026-11-26 sobre la segunda revisión de `mundo/clima` (12a, 13 y la consulta de clima como sección de «consultar un sitio»). Sin /design-review; el estado no cambia.
- Regla 16: la ficha de un sitio añade una **sección de clima** con el clima de hoy en ese sitio: mínima y máxima local, humedad del aire local y viento local con su dirección. Helada y Calor son **condiciones**, no marcas; sin ninguna, «sin helada ni calor». La mínima y la Helada se ven desde el amanecer, y la máxima y el Calor desde las horas centrales; antes, «—» (clima 12a). Solo hoy, sin aviso ni marca.
- Nueva [PREGUNTA] 13: a qué hora exacta empiezan «el amanecer» y «las horas centrales», que ninguna especificación fija. Recomendada: dos horas fijas en `data/` de clima.
- Dependencias y Referencias cruzadas: añaden `mundo/clima` (borrador, débil); `relacionados` lo añade.
- pruebas.md: nuevos CA-55c (qué se ve de la sección de clima antes y después de cada hora, con un doble de clima) y CA-55d («sin helada ni calor» y las dos condiciones a la vez).

## Cambios en modo admin — 2026-11-26 (horas de la consulta de clima)
Sesión principal en modo admin, con la decisión del usuario del 2026-11-26 sobre la [PREGUNTA] 13 (opción a). Sin /design-review; el estado no cambia.
- Regla 16, «Cuándo se ve cada dato»: la mínima y la Helada se ven desde `hora_muestra_minima`, y la máxima y el Calor desde `hora_muestra_maxima`, dos parámetros de `mundo/clima` en `data/` (06:00 y 14:00, provisionales), horas fijas del reloj, independientes de la luz y de las franjas. Se quita la [PREGUNTA].
- Parámetros: la lista de parámetros que se usan sin duplicar añade los dos de `mundo/clima`; son de clima, no de esta herramienta.
- Preguntas abiertas: la 13 queda cerrada.
- pruebas.md: CA-55c define H_a y H_c como esos dos parámetros leídos de `data/`; CA-55d cita `hora_muestra_maxima`.
- Para fuera de esta carpeta: `mundo/clima` debe recoger los dos parámetros en su tabla y en `data/`.

## Cierre de pendientes — 2026-11-26
Sesión principal en modo admin, sin ventana, con la aprobación explícita del usuario. Sin /design-review; el estado no cambia.
- Regla 16, sección de clima: «viento local» pasa a «viento a ras de suelo», como dice `mundo/clima` (regla 13 y Requisitos de interfaz). El viento a la altura de un rotor no se enseña en el MVP; si se enseña con molinos lo decide `energia/mecanica` (Alpha).
- Sin tocar: la fila de `mundo/clima` en Dependencias sigue diciendo «viento local»; queda como propuesta de redacción para otra tanda de admin.

## Cambios en modo admin — 2026-11-26 (decisiones de las terceras revisiones)
Sesión principal en modo admin, con las decisiones del usuario sobre las terceras revisiones (luz-rev3 9a y avisos-rev3). Sin /design-review; el estado no cambia.
- Requisitos visuales, «Sin sombreado»: «nadie llega» deja de figurar entre las marcas críticas (no lo es, `interfaz/avisos`). Punto nuevo: el agua, la lluvia y las nubes de clima no tapan ninguna marca; las críticas van encima de las demás y la parte tapada de una crítica se dibuja con trazo distinto (ciclo de luz, regla 10, 9a).
- Dependencias, fila de `mundo/clima`: «viento local» pasa a «viento a ras de suelo» (cierra la propuesta pendiente de la tanda anterior).
- pruebas.md: CA-78j nuevo (marcas no tapadas por agua, lluvia ni nubes; crítica encima con trazo distinto).

## Cambio aprobado por el usuario (2026-11-27), enlace a obras
Sesión principal en modo admin, decisión del usuario («recomendadas en todas»). Sin /design-review; el estado sigue siendo aprobado.
- Referencias cruzadas: `construccion/obras` pasa de «sin especificación» a enlace (borrador).

## Cambio aprobado por el usuario (2026-11-29): guías de alineación del trazado (A1 a A4)
Sesión auxiliar de la principal en modo admin, según `prototypes/alineacion-trazado/INFORME.md` (cambios propuestos 1 a 7). El estado sigue siendo aprobado.
- **Reglas 10 y 11:** guías de alineación en Trazar (paralela, perpendicular, ángulo por pasos, valor escrito o bloqueado); punto resuelto = cursor → guía → imán; una sola guía gana. A1: el ángulo se mide contra el tramo donde empieza el trazo o, si empieza libre, contra el norte. A2: la distancia de la paralela se bloquea con K. A3: líneas de unas decenas de metros con desvanecimiento. A4: escribir un valor abre un campo de texto propio. **Parámetros:** `paso_angulo_grados`, `paso_distancia_guia_m`, `captura_angulo_automatica_grados`, `longitud_visible_guia_m`, `activacion_automatica_perpendicular`.
- pruebas.md: CA-93 y CA-94. Las guías en Pasarela y en mover nodo siguen sin probar.

## Cambio admin (2026-11-29): guías de alineación y uniones confirmadas por el usuario
Sesión principal en modo admin. El usuario probó `prototypes/alineacion-trazado` (PROCEED definitivo: tiempo, comprensión sin texto y ruido visual OK) y `prototypes/geometria-uniones` (aspecto aprobado, K8). El estado sigue siendo aprobado.
- **Regla 11 (guías):** sin cambios de texto; las guías de A1 a A4 quedan confirmadas.
- **Preguntas abiertas 1 y nota de la regla 11:** cerrada la [PREGUNTA] de los límites de las uniones, fijados en `logistica/caminos`, regla 1. Los casos «pendiente de límites» de `pruebas.md` (CU-xx) quedan para la principal: los valores son los iniciales de `data/`.

## Cambio admin (2026-11-29): casos CU-xx resueltos con los límites de las uniones
Sesión admin de la principal, decisión del usuario. El estado sigue siendo aprobado.
- **pruebas.md:** las variantes «pendiente de límites» de CU-01 a CU-15 (y I9) se resuelven con `union_angulo_min_grados`, `union_ramas_max`, `union_distancia_min_m`, `union_tangente_max_m` y la regla de anchos de `logistica/caminos`, regla 1, citando el parámetro. Cabecera de la sección con la nota de que los límites son provisionales y pueden cambiar (usuario, 2026-11-29). Motivos nuevos: `union_angulo`, `union_ramas`.

## Cambio admin (2026-12-21): curvas automáticas, quiebro enganchado, unión de extremos y esquina interior
Sesión admin «admin-curvas», aprobación explícita del usuario (2026-12-21: «revisión técnica y luego aplicar»), según `production/informes/cambios-de-diseno/impacto-2026-12-21-curvas-automaticas-y-union-de-extremos.md` (revisión técnica CONCERNS atendida; mandan sus textos corregidos). Sin /design-review; el estado sigue siendo aprobado.
- **Regla 11, «Cada clic añade un nodo» (C1):** una curva generada (redondeo del modo recto) o ajustada (modos curva y libre) añade un nodo donde empieza y otro donde acaba; con la cuerda menor que `separacion_nodos_min_m` (en enteros), un solo nodo en el punto medio del arco; el recto corto entre un clic y una curva, o entre dos curvas, se funde en la curva. Los nodos van en el trazo enviado (ADR-0016, nota del 2026-12-21). Acequia: pregunta 20.
- **Regla 11, «Quiebro enganchado» (C3):** un clic intermedio enganchado a un nodo o tramo parte el redondeo; el camino pasa por el nodo.
- **Regla 11, uniones especiales, «Unión de extremos» (C4):** umbral `4·d² ≤ (w₁+w₂)²` con el ancho guardado del tramo existente y el del tipo nuevo, igualdad incluida; nodo cercano → `separacion_nodos`; ángulo rasante → `union_angulo`; el tramo paralelo sigue siendo solape.
- **Requisitos visuales (C2):** esquina interior recta de un único ángulo en un quiebro redondeado; el eje sigue siendo el arco. Pregunta 19 abierta.
- **pruebas.md:** filas nuevas en CU-05 y CU-11; CU-21 nuevo. I6 e I10 sin cambio.
- **Fuera de esta carpeta:** ADR-0016, nota del 2026-12-21. `logistica/caminos`, regla 1, queda para después (pregunta 3 del informe de impacto).
- **2026-12-21, segundo cambio admin (aprobación explícita del usuario):** «Unión de extremos» con el pie a menos de `separacion_nodos_min_m` de un nodo del camino tocado: el extremo se une a ese nodo en vez de `separacion_nodos` (CU-21, fila 4), para que no haya salto entre un extremo sobre el eje y otro a 1 mm; «Quiebro enganchado» también con un clic sobre un punto de otro trazo del plano; nota de ADR-0016 aclarada («el extremo se une a ese nodo»).
- **2026-12-22, cambio admin (aprobación explícita del usuario del 2026-12-22):** regla 11, nodo único entre dos curvas seguidas separadas por menos de `separacion_nodos_min_m` (cada curva entera a su lado, para borrarla sola), nodos generados demasiado juntos que se dejan en uno (construible) y nodo generado junto a un nodo construido ajeno → `separacion_nodos`; la unión de extremos cuenta como enganche (regla 11 y tabla de motivos); regla 15, borrar una curva entera o solo un recto, sin rechazo por distancia, y mover un nodo de curva no la rehace (rechazo bajo el radio mínimo). Motivo: las fichas 076-080 de curvas necesitaban estos casos definidos. pruebas.md: seis filas en CU-05. Fuera de esta carpeta: ADR-0016, nota del 2026-12-22; glosario, `roads.delete_curve` provisional.
- **2026-12-22, segundo cambio admin (aprobación explícita del usuario del 2026-12-22):** regla 11, excepción al nodo único entre dos curvas seguidas: con un nodo de clic a menos de `separacion_nodos_min_m` de cada extremo del recto, mandan los clics y las dos curvas se borran juntas; la fila de la tabla de acciones «Borrar segmento» pasa a «Borrar curva o recto» (regla 15). pruebas.md: una fila más en CU-05.
- **2026-12-22, tercer cambio admin (aprobación explícita del usuario del 2026-12-22):** regla 11, excepción «sin nodo en giros muy suaves»: un arco de cuerda menor que `separacion_nodos_min_m` cuyas dos mitades quedarían en flecha 0 no se parte y no lleva nodo (con radio mínimo de 3 m, giros de unos 3° a 5°); queda en el tramo de sus vecinos. pruebas.md: una fila más en CU-05.
- **2026-12-22, cuarto cambio admin (aprobación explícita del usuario del 2026-12-22, tras la prueba de juego):** regla 2b, con un trazo en curso el clic derecho también deshace su último punto (paso 3, se puede rehacer); sin trazo en curso sigue en los pasos 1 y 2 y nunca sale de la herramienta (sustituye la elección del 2026-11-22, tercera revisión, D3 arriba). Regla 4, atajos de confirmar: Intro (antes «terminar trazo», que queda en el doble clic; Ctrl+Intro se conserva) y un segundo clic, no doble, sobre el último punto colocado (regla 11: ese clic ya no se rechaza) terminan el trazo y confirman; con el plano en rojo no envían nada; Intro sigue siendo del campo de texto o del panel con foco. Tras enviar, la herramienta sigue activa. pruebas.md: CA-32e y CA-38c rehechas; CA-32g a CA-32l nuevas. Fuera de esta carpeta: `interfaz/camara-y-controles`, reglas 15 («Volver») y 19 (filas Herramientas, Trazar y Acequia).
- **2026-12-22, quinto cambio admin (aprobación explícita del usuario del 2026-12-22, opción «la simple»):** regla 11, excepción para un nodo generado junto a un cruce del trazo con otro camino (o consigo mismo) sin otro nodo entre ambos: se pone igual y el contacto en ese nodo entre su banda y la de la rama cruzada no cuenta como solape (cualquier otro contacto sí); a menos de `separacion_nodos_min_m` del cruce, `separacion_nodos`. pruebas.md: una fila más en CU-05.
- **2026-12-24, cambio admin (aprobación explícita del usuario del 2026-12-24):** regla 11, «que la unión siga la curva»: la rama de la unión continúa más allá del nodo de curva junto a un cruce y el plano se acepta; sustituye la exención de contacto del 2026-12-22. Regla 23: el muro libre empieza en «plana por arriba», con la coronación contada sobre el suelo del primer punto, apoyado en el suelo en todo su recorrido. pruebas.md: fila de CU-05 y CA-101.
