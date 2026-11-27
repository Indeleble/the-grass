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

## Decisiones del usuario aplicadas — 2026-11-27
Sesión: aplicar-sve (rama `sesion/aplicar-sve`) · Estado de la especificación: borrador (sin cambio).
Resumen: el usuario eligió la opción recomendada en las 19 preguntas (y en 6b y 13b). Todas pasan a «Resuelta (usuario, 2026-11-27)», con su número, porque otros documentos las citan. Se confirman: fantasía de cuidar sitios y verde que sigue al agua (1); hay dispersión y germinación en el MVP y no llegan semillas de fuera del valle (5 y 9); caducifolias con cobertura reducida en invierno, y cómo se distingue en la vista una caducifolia en invierno de una planta muerta lo fija el art-director (7).
- **Contrato con suelo alineado** (S1 a S6; mismo texto que la regla 15 de suelo): la fertilidad es la salud del suelo 0–100; el aporte de materia orgánica se publica en **kg por celda y día natural** (`aporte_publicado` = `aporte_mo` / Δ, F10); las fijadoras actúan con el parámetro nuevo `factor_aporte_fijadora` (propuesta: 2), sin lectura de presencia; la herbácea de una celda terraformada entra como aporte (S4); orden de la fase 3 hidrología → suelo → vegetación → cultivos (S5); tolerancias de pH aplazadas (S6). `fertilidad_provisional` desaparece.
- `mejora_veg`, `sombra_veg` y `sombra_orilla` pasan a vegetación con los mismos valores (10); se acepta la definición de `cobertura_orilla` para hidrología (11).
- Montón suelto: no germina (12); banco de semillas en toda celda de tierra libre, también la excavada (15); retirada por obra sin rebrote (6); el consumo de cultivos lo suma vegetación (19).
- **Pruebas:** nuevos CA-43 a CA-52; condiciones comunes cambiadas (fertilidad = salud de suelo); CA-36 cita la pregunta 20.
- **Preguntas nuevas (no decididas):** 20 (fertilidad de las especies frente a la escala de suelo: se bajó como propuesta `fertilidad_min`/`fertilidad_opt` de chopo, sauce, junco y romero para que las plantas de arranque no mueran de entrada) y 21 (tolerancia por especie al pH y a la sal).
- **Aviso de calibración:** con la hojarasca y la biomasa propuestas, el aporte en kg convertido por suelo sale muy por debajo del objetivo de suelo (erial a fértil en unos 10 años); se calibra con el soak.
- **Sigue provisional:** viabilidad visible al plantar (13b) con ciclo de vida y reforestación; comandos talar, retirar y plantar con recolección, terraformación y ciclo de vida; cultivos (cobertura y consumo = 0 hasta que exista).
- Propagaciones para la principal: hidrología (los tres coeficientes, `cobertura_orilla` y `radio_orilla_m`, `humedad_campo_pct` por sustrato), `partida/tiempo` (orden de la fase 3 con suelo), clima (cobertura 0 en muro y roca), generación y recursos (F11). No cambia ningún `estado`.

## Decisiones del usuario aplicadas — 2026-11-27 (preguntas nuevas de suelo, vegetación y almacenamiento)
Estado de la especificación: borrador (sin cambio).
- **Pregunta 20 → Resuelta, opción (a):** se mantiene la bajada de `fertilidad_min`/`fertilidad_opt` de chopo (5–30), sauce (5–30), junco (5–25) y romero (0–20); CA-36 lo comprueba.
- **Pregunta 21 → Resuelta:** tolerancia por especie al pH y a la sal aplazada a `agricultura/cultivos` o `ecologia/estado-ecologico`; en el MVP las especies actúan solo por la salud del suelo.
- «Preguntas abiertas»: las preguntas 1 y 2 estaban duplicadas con su texto original; queda una sola vez cada una, resuelta. Total de preguntas abiertas: 0.
- Pruebas: la nota inicial y CA-36 citan 20 y 21 como resueltas.
- Sigue pendiente la calibración del aporte de materia orgánica con el soak (ver aviso anterior).

