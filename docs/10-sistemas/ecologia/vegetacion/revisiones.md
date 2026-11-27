---
titulo: Registro de revisiones — Vegetación
sistema: ecologia/vegetacion
estado: borrador
fecha: 2026-11-27
relacionados:
  - ./especificacion.md
  - ./pruebas.md
---

# Registro de revisiones — Vegetación

Sin revisiones independientes todavía. Para revisarla, abrir una sesión nueva y ejecutar `/design-review docs/10-sistemas/ecologia/vegetacion/especificacion.md`.

## Redacción inicial — 2026-11-27 — sin veredicto de revisión
Modo: `/design-system` sin usuario interactivo (sesión en paralelo `vegetacion`), lentes de world-builder, systems-designer, economy-designer, technical-artist, qa-tester y creative-director aplicadas por el autor.
Estado: borrador completo, con 19 preguntas abiertas (más 6b y 13b) que decide el usuario.
Autorrevisión del autor (no sustituye a `/design-review`):
- Todas las secciones tienen contenido; cada fórmula tiene tabla de variables, rango de salida y ejemplo; cada caso límite tiene resolución o una [PREGUNTA]; cada dependencia tiene interfaz; cada [PREGUNTA] del texto está en «Preguntas abiertas».
- Veredicto de pilares del autor: CONCERNS (ver el informe de la sesión). En el MVP, sin reforestación ni semillas de fuera, las especies húmedas (D24) no pueden aparecer; los valores de las especies son análisis propio sin fuente.
- Propagaciones que pide a documentos aprobados (las aplica la sesión principal): hidrología (los coeficientes `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan a vegetación; definición de `cobertura_orilla`), generación (la regla 8 cita la condición de colocación de vegetación y el rango de edades de colocación adulto de las especies de arranque), recursos y terraformación (las cantidades de una planta dependen de su tamaño y de su estado, F11).
