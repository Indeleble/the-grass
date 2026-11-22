---
titulo: Revisiones — Herramientas de trazado
sistema: interfaz/herramientas-de-trazado
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md
---

# Revisiones — Herramientas de trazado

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
