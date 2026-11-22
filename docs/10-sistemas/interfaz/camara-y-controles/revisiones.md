---
titulo: Revisiones — Cámara y controles
sistema: interfaz/camara-y-controles
estado: borrador
fecha: 2026-11-22
relacionados:
  - docs/10-sistemas/interfaz/camara-y-controles/especificacion.md
  - docs/10-sistemas/interfaz/camara-y-controles/pruebas.md
---

# Revisiones — Cámara y controles

## Revisión — 2026-11-22 — Verdict: NEEDS REVISION (revisada en la misma sesión)
Modo: full · Tamaño: L · Especialistas: ux-designer, ui-programmer, systems-designer, technical-artist, qa-tester; síntesis del creative-director
Bloqueos: 7 · Recomendaciones: 10 grupos · Veredicto anterior resuelto: primera
Resumen: Primera revisión. Sin choques con los pilares; cuatro puntos chocaban con la fantasía "del valle al colono, sin cortes" (salto por oclusión, seguir frente al pivote bajo el cursor, vuelo fijo, `distancia_max`). Los bloqueos nacían de dos raíces: la asignación de acciones sin modelo formal y los límites de la cámara sin valores deseados y efectivos. Se revisó en la misma sesión (opción A) con las opciones recomendadas D1–D13, aceptadas por el usuario. La versión revisada necesita una nueva revisión independiente.
Hallazgos:
- [BLOQUEO] Regla 15 (prioridad) frente a regla 16 (sin la misma tecla en contextos activos a la vez); sin tabla de contextos que coexisten; Supr y CA-27. → Niveles 1–4 y campo de texto exclusivo, perfiles en `data/`, una acción de nivel superior tapa a la inferior, acciones con condición; la regla 16 solo rechaza duplicados del mismo nivel en un perfil.
- [BLOQUEO] Sin regla de modificadores ni gestos (Ctrl+R frente a R, Ctrl/Mayús+rueda frente al zoom, Alt mantenido + clic, clic frente a arrastre derecho). → Identidad = entrada + modificadores exactos + gesto; mantener es un estado.
- [BLOQUEO] "Volver" y Tab ambiguos entre contextos. → "Volver" como una acción con cadena por niveles; Tab: siguiente problema del plano si lo hay, si no siguiente aviso.
- [BLOQUEO] Seguir frente a orbitar y zoom al cursor (reglas 3, 4 y 8; CA-18); transiciones que faltaban. → Mientras se sigue, órbita y zoom alrededor de lo seguido; tabla de estados completa (Orbitando lo seguido, vuelo frente a arrastre, pérdida de foco).
- [BLOQUEO] Altura mínima incumplible (5 m y 5° dan 0,44 m) y oclusión con saltos de miles de metros; CA-01. → Valores deseados y efectivos; primero sube la inclinación (F5), después la distancia sin bajar de `distancia_min_m`; corrección y vuelta suaves con histéresis.
- [BLOQUEO] `distancia_max_m` = 5000 no abarca el valle girado ni el mapa de 8 km; CA-46. → F4: derivada del mapa y del campo de visión (6369 m en 4 km; 12 738 m en 8 km); coste al spike R-06.
- [BLOQUEO] Un mod con tecla en conflicto impedía arrancar; cobertura incompleta de la regla 2 de herramientas (Sendero, F1–F6, Supr, V). → Fallo duro solo con la base; acciones del mod sin tecla y aviso; tabla de la regla 19 completada.
- [RECOMENDADO] F3 no sirve para el imán por el escorzo. → El imán mide en la pantalla con la proyección (regla 10); F3 para detalle y legibilidad, con profundidad z.
- [RECOMENDADO] Vuelo fijo de 0,5 s. → F6, de 0,3 a 1,0 s según el recorrido.
- [RECOMENDADO] Selección: recorrido sin fin definido, doble clic, arrastre izquierdo, objetos lejanos. → Cíclico, reinicio al mover, `radio_seleccion_min_px`, arrastre izquierdo sin efecto.
- [RECOMENDADO] Distribuciones de teclado. → Regla 20: movimiento por posición física, el resto por letra; la ayuda muestra la tecla local.
- [RECOMENDADO] Cursor en el cielo o rasante; pivote, terreno y agua cambiantes. → `angulo_rasante_min_grados`; pivote sobre el suelo visible; la cámara nunca se sumerge.
- [RECOMENDADO] Rotación inicial "con el río de lado" sin definir. → `rotacion_inicial_grados` = 0.
- [RECOMENDADO] Legibilidad a distancia y saltos de LOD. → Requisitos visuales y CA-46c.
- [RECOMENDADO] Horizonte, planos de recorte, foco de la interfaz, interpolación de lo seguido y dónde viven los tests de presentación. → Pendiente de arquitectura.
- [RECOMENDADO] `pruebas.md`: criterios con ausencias, sin fronteras o dependientes del guardado. → Rehecho; CA-15 diferido (`partida/guardado`).
- [RECOMENDADO] "Preguntas abiertas: Ninguna" ocultaba decisiones. → Resueltas con D1–D13; lo provisional, marcado.
- Desacuerdos: ninguno entre especialistas; el creative-director rebajó a recomendado la rotación inicial, el cursor rasante, el horizonte, los tests de presentación y el guardado.
- Pendiente para `interfaz/herramientas-de-trazado`: el "Siempre" de "cancelar encargo o camino seleccionado" (regla 2), el imán medido en la pantalla (regla 11, CA-36/37), su CA-31 y el caso límite de cambiar la asignación a mitad de un trazo, y declarar las condiciones de sus acciones. Para `mundo/generacion-del-mapa`: su línea 199 dice que cámara y controles no tiene especificación.
Huellas (git hash-object, tras la revisión):
- docs/10-sistemas/interfaz/camara-y-controles/especificacion.md: 36a512054b737445f9e12f7f9cf2bea3f42c6cae
- docs/10-sistemas/interfaz/camara-y-controles/pruebas.md: a8e9f8afbbbd3b5b1b0ec5b03793a62c9681c527
- docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md: 966e39a4cfeaca21e14b09657f967c566daf3abc
- docs/10-sistemas/interfaz/herramientas-de-trazado/pruebas.md: 715fc5224cafbcbfdd1074ad814d793bf3ce7e8d
- docs/10-sistemas/mundo/generacion-del-mapa/especificacion.md: d269227ad5a061363ea8db7b40bc1c0c9fe49eb8
- docs/00-vision/pilares.md: c4334aa77ccad10c50a2a4264fc95693438da6e9
- docs/00-vision/descripcion-del-juego.md: 924c127f86e63e4a8068623a9f51e1dbd149d815
- .claude/skills/design-review/SKILL.md: 75e27321a5b7b6673c290710648b7da59035a445
