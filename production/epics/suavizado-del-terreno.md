# Épica: Suavizado del terreno (la rejilla no se ve)

> **Capa**: Presentación · **Estado**: Reactivada para el MVP (usuario, 2026-12-28: ya, por delante de lo que queda de la pasarela). Spike, notas de ADR y especificación hechos el 2026-12-28

Origen: D37 (la rejilla nunca se ve) y el prototipo [suavizado-del-terreno](../../prototypes/suavizado-del-terreno/INFORME.md): PROCEED con las dos técnicas, decidido por el usuario el 2026-12-24.

## Antes de escribir historias
- Spike corto: el sombreador de la segunda vuelta sobre Terrain3D (no se ha probado).
- `/propagate-design-change` de «Bordes que siguen la forma dibujada» (`mundo/terraformacion`) y nota o ADR sobre ADR-0017.

## Pendiente
| Fila del prototipo | Qué |
|---|---|
| S1 | Lo dibujado se enseña a partir de la línea dibujada (campo de distancias) |
| S2 | La simulación guarda y publica la línea de cada excavación |
| S3 | Lo generado (orillas y arena) se suaviza desde las casillas |
| S4 | El agua comparte borde con el terreno dibujado |
| S5 | Parámetros de presentación a `data/` (`[PREGUNTA]`, valores orientativos) |
| S6 | Casillas de esquina: ensanchar en diagonal o aceptar agua que no se ve (`[PREGUNTA]`) |
| S8 | Más vértices cerca de la cámara, o zanja pintada (`[PREGUNTA]`). Incluye la lámina: con un vértice cada 4 m, entre dos zanjas pegadas en roca con 2 m de diferencia de nivel pueden faltar hasta 3 m² de agua en la esquina del extremo (historia 007b) |

La zanja de menos de 2 m no va aquí: es la acequia ([obras-hidraulicas](obras-hidraulicas.md)).

## Historias
Orden del [spike](../../prototypes/spike-suavizado-terrain3d/INFORME.md). Nada cambia en pantalla hasta la 007. Las fichas 003 a 010 se escriben al acercarse; 009 y 010 sin contar archivos.

| Id | Historia | Capa | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 001 | [El encargo guarda la forma](../stories/suavizado-del-terreno/historia-001-el-encargo-guarda-la-forma.md) | Core | Lógica | Implementada | — |
| 002 | [El plano rellena la forma y se publica](../stories/suavizado-del-terreno/historia-002-el-plano-rellena-la-forma-y-se-publica.md) | Core | Lógica | Implementada | 001 |
| 003 | [Campo de lo excavado](../stories/suavizado-del-terreno/historia-003-campo-de-lo-excavado.md) | Presentation | Lógica | Implementada | 002 |
| 004 | [El suelo sin excavar](../stories/suavizado-del-terreno/historia-004-suelo-sin-excavar.md) | Presentation | Lógica | Implementada | 003 |
| 005 | [Datos de aspecto](../stories/suavizado-del-terreno/historia-005-datos-de-aspecto.md) | Presentation | Datos | Implementada | 004 |
| 006 | [El terreno talla la zanja](../stories/suavizado-del-terreno/historia-006-el-terreno-talla-la-zanja.md) | Presentation | Visual | Implementada | 005 |
| 007 | [Las zanjas rectas en el valle](../stories/suavizado-del-terreno/historia-007-las-zanjas-rectas-en-el-valle.md) | Presentation | Visual | Implementada | 006, 011, 012 |
| 007b | [La lámina sigue la forma](../stories/suavizado-del-terreno/historia-007b-la-lamina-sigue-la-forma.md) | Presentation | Visual | Implementada | 007 |
| 011 | [El cruce con fondos distintos](../stories/suavizado-del-terreno/historia-011-el-cruce-con-fondos-distintos.md) | Core | Lógica | Implementada | 003 |
| 012 | [En el cruce manda el suelo más bajo](../stories/suavizado-del-terreno/historia-012-en-el-cruce-manda-el-suelo-mas-bajo.md) | Presentation | Lógica | Implementada | 006, 011 |
| 013 | [El talud no cierra la otra zanja](../stories/suavizado-del-terreno/historia-013-el-cruce-con-talud-no-se-cierra.md) | Presentation | Lógica | Implementada | 007 |

Sin ficha todavía:

- 008 · Cursor, marcas y muros a la altura dibujada (depende de: 007)
- 009 · Publicar las casillas de cauce (depende de: 007)
- 010 · Orilla y franjas de arena suaves (depende de: 009)
