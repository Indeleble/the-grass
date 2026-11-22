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
