# Historia 027: Reloj y velocidad en pantalla

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`)
> **Estado**: Partida (en 027a y 027b; no se ejecuta)
> **Última actualización**: 2026-12-17 (/story-readiness contra el código)

## Por qué se parte
La ficha contaba 5 archivos de producción. Contra el código salen **7**: `GameClock` no expone ni el estado del reloj ni el último paso publicado, y el estado vive en el `StepPlanner`, privado de `StepClock`, así que hay que abrir `GameClock.cs` y `StepClock.cs`. El tope de una historia `Lista` es 5.

## Partes
| Parte | Qué | Archivos | Estado |
|---|---|---|---|
| [027a](historia-027a-modelo-del-reloj-y-textos.md) | Modelo del reloj y sus textos, sin Godot | 5 | Lista |
| [027b](historia-027b-reloj-y-velocidad-en-el-valle.md) | La etiqueta en el valle | 2 | Bloqueada (027a y 026) |

Los criterios se reparten así: CA-H027-1 y CA-H027-2 a la 027a; CA-H027-3 y CA-H027-4 a la 027b.
