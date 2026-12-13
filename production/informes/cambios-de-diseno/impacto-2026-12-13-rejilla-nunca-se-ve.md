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

## Segunda pasada: D43-D46 (aprobadas el 2026-12-13)
| Decisión | Aplicado en |
|---|---|
| D43, obra a medias: el terreno avanza con la forma dibujada | `terraformacion` (requisitos, pendiente de arquitectura, pregunta 11 cerrada, CA-98); nota en `render-del-terreno-y-camara` 016 |
| D44, talud que no aterriza: trozo del borde | `terraformacion` (requisitos, pregunta 12 cerrada, CA-99); `herramientas-de-trazado`; nota en `terraformacion` 005 |
| D45, zonas, sitios no válidos, acequias, campos y canteras | `herramientas-de-trazado` (`especificacion.md`, `extension.md`, CE-101), `agricultura/cultivos` (CA-34), `produccion/mineria` (CA-67) |
| D46, capas de información fundidas (contra la recomendada) | `interfaz/capas-de-informacion` (regla 3, requisitos visuales, pendiente de arquitectura, CA-66) |

Sin preguntas abiertas de la D37. Lo técnico (cómo se dibuja y dónde se conserva la forma) queda en «Pendiente de arquitectura» de cada especificación. No se toca ninguna historia reclamada.

## Sin cambiar
- `construccion/edificios` y `ecologia/vegetacion`: no se ha visto choque en sus requisitos visuales (la de vegetación solo se revisó por texto).
- ADR-0016 D5 (formas a celdas) y ADR-0008: siguen valiendo para la simulación; el dibujo de bordes queda pendiente de arquitectura.
- `docs/00-vision/pilares.md`: propuesta para el usuario, añadir en el principio transversal «La rejilla nunca se ve: el juego se percibe como de diseño y construcción libre.»
- El registro TR no tiene aún fila para la D37.
