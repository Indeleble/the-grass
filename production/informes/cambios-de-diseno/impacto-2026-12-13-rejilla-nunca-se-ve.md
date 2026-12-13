---
titulo: Impacto de la D37, la rejilla nunca se ve
sistema: mundo/terraformacion
estado: borrador
fecha: 2026-12-13
relacionados:
  - production/informes/decisiones-2026-12-12.md
  - docs/10-sistemas/mundo/terraformacion/especificacion.md
  - docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md
---

# Impacto de la D37

**Cambio** (aprobado por el usuario): los bordes de lo construido o terraformado siguen la forma dibujada; el avance y las marcas de obra van sobre esa forma, no sobre casillas ni cuadros de tramo; rejilla y tramos siguen por debajo; se comprueba con capturas.

## Aplicado
| Documento | Cambio |
|---|---|
| `mundo/terraformacion` (especificación y pruebas) | Requisito visual, marcas sin cuadros, pendiente de arquitectura, preguntas 11 y 12, CA-98 |
| `interfaz/herramientas-de-trazado` (especificación y pruebas) | Requisito visual, pendiente de arquitectura, CA-97 |
| `construccion/obras` | El avance va sobre la forma dibujada |
| `logistica/caminos` | Avance a lo largo del camino, sin cuadros de tramo |
| `logistica/almacenamiento` | El suelo preparado sigue la forma dibujada |
| `interfaz/avisos` | La marca de Bloqueado no dibuja casillas |
| Historias `render-del-terreno-y-camara` 016 y `terraformacion` 012 | Notas (012, también D36) |

## Preguntas abiertas
- `[PREGUNTA]` Obra a medias (terraformación, 11).
- `[PREGUNTA]` Talud que no aterriza, D35 (terraformación, 12).
- `[PREGUNTA]` Zonas, celdas inválidas y celda ocupada por acequia (`herramientas-de-trazado/extension.md`, 2).
- `[PREGUNTA]` Borde de los campos (`agricultura/cultivos`).
- `[PREGUNTA]` Borde de las canteras (`produccion/mineria`).
- `[PREGUNTA]` Capas de información (`interfaz/capas-de-informacion`, 1).

## Sin cambiar
- `construccion/edificios` y `ecologia/vegetacion`: no se ha visto choque en sus requisitos visuales (la de vegetación solo se revisó por texto).
- ADR-0016 D5 (formas a celdas) y ADR-0008: siguen valiendo para la simulación; el dibujo de bordes queda pendiente de arquitectura.
- `docs/00-vision/pilares.md`: propuesta para el usuario, añadir en el principio transversal «La rejilla nunca se ve: el juego se percibe como de diseño y construcción libre.»
- El registro TR no tiene aún fila para la D37.
