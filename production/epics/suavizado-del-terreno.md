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
| S8 | Más vértices cerca de la cámara, o zanja pintada (`[PREGUNTA]`) |

La zanja de menos de 2 m no va aquí: es la acequia ([obras-hidraulicas](obras-hidraulicas.md)).

## Historias
Orden del [spike](../../prototypes/spike-suavizado-terrain3d/INFORME.md). Nada cambia en pantalla hasta la 007. Las fichas 003 a 010 se escriben al acercarse; 009 y 010 sin contar archivos.

| Id | Historia | Capa | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 001 | [El encargo guarda la forma](../stories/suavizado-del-terreno/historia-001-el-encargo-guarda-la-forma.md) | Core | Lógica | Lista | — |
| 002 | [El plano rellena la forma y se publica](../stories/suavizado-del-terreno/historia-002-el-plano-rellena-la-forma-y-se-publica.md) | Core | Lógica | Lista | 001 |
| 003 | Campo de lo excavado por teselas | Presentation | Lógica | Sin ficha | 002 |
| 004 | Suelo sin excavar: altura, color y hierba | Presentation | Lógica | Sin ficha | 003 |
| 005 | Datos de aspecto: talud, pie, muestra y margen | Presentation | Datos | Sin ficha | — |
| 006 | El terreno talla la zanja por píxel | Presentation | Visual | Sin ficha | 004, 005 |
| 007 | La lámina sigue la forma, montaje y medida de GPU | Presentation | Visual | Sin ficha | 006 |
| 008 | Cursor, marcas y muros a la altura dibujada | Presentation | Integración | Sin ficha | 007 |
| 009 | Publicar las casillas de cauce | Core | Lógica | Sin ficha | 007 |
| 010 | Orilla y franjas de arena suaves | Presentation | Visual | Sin ficha | 009 |
