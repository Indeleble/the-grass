# Decisiones sobre la herramienta de terreno (2026-12-23)

| # | Decisión del usuario | Efecto |
|---|---|---|
| 1 | La zanja se traza **como un camino**, con **ancho y profundidad ajustables**. Todavía **sin inclinación**: el punto final queda a la misma altura de referencia que el inicial, para que el agua fluya. Más adelante, la versión con alturas distintas para mover agua entre dos cotas | Excavar usa el modo lineal de la regla 18 con pendiente 0. Sustituye a la recomendada de r680 (área por clics) en las fichas 086-088d |
| 2 | Excavar dentro del río **espera**; la zanja empieza en la orilla | Sin terraformación 018 en H3 |
| 3 | Muro de **piedra** por defecto | 088a |
| 4 | Ajuste **a saltos** (0,25 m en altura) | 088a, 088b |
| 5 | Nivelar, plano inclinado y terraza **fuera** de H3 | — |

| 6 | **Confirmado**: la zanja de terraformación tiene 2 m de ancho mínimo y paso. Los canales de 0,5 y 1 m los da la **acequia** (obras hidráulicas), que se hace **justo después** de la zanja; se preparan ya sus historias y un prototipo del aspecto visual (petición del usuario: sin dientes de sierra) | `/propagate-design-change` de `ancho_trazo_min_m`; épica `obras-hidraulicas` deja de estar sin historias |

Pendiente de confirmar: la ficha 088e (cancelar la última zanja).

Interpretación aplicada (dicha al usuario): cota de fondo única = terreno del primer punto − profundidad; donde el terreno ya está por debajo no se excava («tramo sin excavar», regla 18).
