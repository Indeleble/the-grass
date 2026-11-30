---
titulo: Revisiones — Panel del colono y lista de colonos
sistema: interfaz/capas-de-informacion
estado: borrador
fecha: 2026-11-30
relacionados:
  - docs/10-sistemas/interfaz/capas-de-informacion/panel-del-colono.md
  - docs/10-sistemas/interfaz/capas-de-informacion/pruebas-panel-del-colono.md
---

# Revisiones — Panel del colono y lista de colonos

## Aprobación (2026-11-30)
El usuario aprueba la especificación y sus pruebas (decisiones recomendadas aceptadas, pregunta 13 respondida «No»; aprobación tras la revisión lean APPROVED).

## Estado

Borrador escrito el 2026-11-30 por la sesión «panel-colonos» con las recomendadas aplicadas; el usuario las aceptó todas ese día. Revisado por «rev-panel» (ver Registro): APPROVED.

## Qué debe mirar la revisión

- Que el panel y la lista cubran todos los «Requisitos de interfaz» de atributos, necesidades, trabajo, ciclo de vida, ocio y transporte (tabla de «Referencias cruzadas»).
- Que no aparezca ninguna predicción, recomendación ni aviso (regla 2).
- Que las 12 decisiones aplicadas sean aceptables, sobre todo: ficha independiente de la selección (regla 3), «Fijar a…» con selector (regla 14), vista por oficio aplazada a Alpha, y el resumen de la colonia en la cabecera de la lista (regla 23).
- Las propuestas a especificaciones aprobadas (nueve) para la sesión principal.

## Registro

## Revisión — 2026-11-30 — Verdict: APPROVED

Sesión «rev-panel», `/design-review` lean sin especialistas. Decisiones: el usuario aceptó las 12 recomendadas y respondió «No» a la 13 (2026-11-30); «Preguntas abiertas» queda vacía. Contrastado con la coherencia interna, `capas-de-informacion/especificacion.md` y la petición de interfaz de `necesidades`; el resto de aprobadas se leyó solo por lo que cita el borrador. Sin hallazgos bloqueantes; quedan menores.

Hallazgos:
1. [CORREGIDO] Regla 1 decía «tres acciones opcionales» y la regla 14 lista más; y las referencias «regla 2/19/21/22» eran ambiguas con las de `especificacion.md`. Ahora «acciones opcionales» y se aclara qué reglas son de cada documento.
2. [CORREGIDO] Regla 3: `lista_colonos_alternar` «abre o cierra» y «mueve el foco» chocaban. Ahora: abre con foco, cierra si está abierta; CP-69.
3. [CORREGIDO] Regla 18 llevaba «~216 m/s», un número de diseño derivado de otro sistema. Retirado.
4. [CORREGIDO] Regla 23: «cada cifra enlaza a la lista filtrada» era imposible para existencias, consumo, vacantes y cifras de ayer. Solo enlazan las de colonos; CP-70.
5. [CORREGIDO] CP-45 («no bloquea un fotograma») no era comprobable. Ahora mide filas creadas y deja el umbral al ADR de rendimiento.
6. [CORREGIDO] Sin criterio para la regla 7 (hogar y mínima de hoy), regla 6 (calendario) ni «Cerrar» (regla 3): CP-66, CP-67, CP-68.
7. [PENDIENTE] «Mínima de hoy»: si clima la fija durante el día, mostrarla de día revelaría el frío de la noche (rozaría «sin previsiones»). Propuesta 10 a necesidades y clima.
8. [PENDIENTE] Las cadencias (`diaria` o `paso`) de cada dato las declaran los sistemas dueños (propuesta 11).
9. [PENDIENTE] `especificacion.md` (línea «Sin panel global») atribuye el resumen a necesidades; propuesta 2 (ya recogida).
10. Menor, sin acción: «tres primeras secciones desplegadas» (regla 5) es un valor de diseño; va con `orden_secciones_panel` en `data/`.

Sin violaciones de pilares: no hay predicciones, recomendaciones ni avisos propios; la regla de oro (regla 2) y CP-02 lo cubren.

Propuestas a aprobadas tras la revisión: 11 (cámara-y-controles, capas, trabajo, necesidades, atributos, ciclo de vida, avisos, opciones-y-mods, índices, necesidades/clima, sistemas dueños). `estado` no se cambia: lo hace la principal.
