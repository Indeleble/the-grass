# Épica: Suavizado del terreno (la rejilla no se ve)

> **Capa**: Presentación · **Estado**: Reactivada para el MVP (usuario, 2026-12-28: ya, por delante de lo que queda de la pasarela). Antes de escribir historias: spike, nota o ADR sobre ADR-0017 y cambio de especificación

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
