---
titulo: Impacto — la hierba en la tabla de memoria de ADR-0008
sistema: transversal
estado: borrador
fecha: 2026-12-24
relacionados: [docs/40-decisiones/adr-0008-rejilla-del-terreno.md, production/epics/vegetacion.md]
---

# La hierba en la tabla de memoria de ADR-0008

## Decisión
Usuario, 2026-12-24: «Añade la hierba. En algún momento habrá que valorar si podemos aumentar el limite y que implica».

## Cambios
| Documento | Cambio |
|---|---|
| ADR-0008 (aprobado), D9 | Fila de la hierba: tres capas densas `uint16`, 24 / 96 MB (4 / 8 km). Total de la tabla: 30 B, ~120 / ~480 MB; con la foto de H, 128 / 512 MB |
| ADR-0008, preguntas abiertas y notas | Pregunta 11: estudiar si se puede subir el límite y qué implica (memoria, guardado, coste por tick), antes de la siguiente capa nueva |
| `epics/vegetacion.md` | Quitado el bloqueo y resuelta la pregunta 5 |
| Historia 027 | Pasa de «fila en ADR-0008» a `Bloqueada (007)` |
| Historia 033 (aplazada) | Su capa del coeficiente ya no cabe bajo el tope |

## Sin cambios
El presupuesto (128 / 512 MB), `data/`, el código y las historias 002, 004 y 026 (las tiene r765).

## Aviso
No queda sitio para otra capa densa, ni a 4 km ni a 8 km.
