# Épica: Luz y entorno
> **Capa**: Presentación · **Estado**: Aplazada · **Historias**: 0 (sin escribir; la auditoría estima 5–8)
> **Especificación**: `docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md` (aprobada); clima a la vista de `docs/10-sistemas/mundo/clima/especificacion.md` · **Módulo**: `Presentation` (`LightCycleModel`, `DegradationPolicy`) y `Game` (luz, entorno, partículas)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-20 (sesión r437, permiso del usuario del 2026-12-20) por el hueco H6 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: `production/epics/indice.md:115` reconoce que lo que pide ADR-0019 no tiene historia porque su épica no existía.

## Visión general
La luz como reloj del día: el ciclo de luz resuelto en `Presentation`, sol, cielo, ambiente y reflejo del agua, sombras con sol móvil, día cubierto y noche, clima a la vista, marcas que conservan su color y la escalera única de degradación del render. El primer hito visible solo usa una luz provisional (render del terreno 019a: «la luz es provisional; la épica de luz y ciclo es aparte»); por eso se aplaza.

Sin historias todavía. Esta épica solo recoge lo que la alimenta para que `/create-stories` lo encuentre.

## Decisiones que la gobiernan
- **ADR-0019** (aprobado el 2026-12-07, «Aprobar los seis»), D1–D10, con U4 y U7 (novena ronda, `production/informes/decisiones-2026-12-05.md`) y R3, R5, R6 y R7 (ronda 11, `production/informes/decisiones-2026-12-07.md`); notas posteriores del 2026-12-07 (R18, H7, H2, H5, M4, M6, R21 y R22).
- **ADR-0017 D11** (tabla del fotograma; fila propia del clima, 1 ms) y **D3** (canales de escarcha y reverberación, R21).
- **ADR-0018 D10 y D12** (sombras y degradación de las instancias), con su épica [render de instancias](render-de-instancias.md).

## Lo que ya existe fuera de esta épica
| Qué | Dónde | Estado |
|---|---|---|
| Luz y ambiente provisionales (números en `Valley.tscn`) | render del terreno 019a | Hecha |
| Niebla del faldón con color del ciclo de luz por llegar | render del terreno 020 | Ver su ficha |
| Agua bajo las marcas, sin cielo de ADR-0019 («llegan con su épica») | render del terreno 026 | Ver su ficha |
| Escalera de degradación citada en el presupuesto del valle | render del terreno 019c | Ver su ficha |

## Pendiente
Ninguna ficha de SP-8 tiene todavía `## Destino` (`.claude/rules/spikes.md`); cuando la tenga, sus filas de luz apuntarán aquí con «epica aplazada: luz-y-entorno».

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| LE1 | `LightCycleModel` en `Presentation` entrega valores resueltos (`LightState`); `Game` solo los reparte | `docs/40-decisiones/adr-0019-luz-sombras-y-entorno.md` D1, D2; «Preguntas resueltas» 2 | — | Primera historia de la épica |
| LE2 | Cielo por sombreador y ambiente de color, sin radiancia en tiempo real; reflejo del agua (TR-luz-005) | ADR-0019 D3, «Preguntas resueltas» 3 | SP-8 `spike-render` (L5; sin `## Destino`) | Tras LE1 |
| LE3 | Sombras: una luz direccional, 4 cascadas, sin PCSS, distancia ligada a la cámara, 2,5 ms de techo; apagadas con luz directa 0; sin escalonar la dirección del sol (TR-luz-003) | ADR-0019 D5, «Preguntas resueltas» 4 | SP-8 `spike-render` (L1, L2, L3; sin `## Destino`) | Primera historia de luz y sombras |
| LE4 | Día cubierto (regla 14) y noche solo con ambiente, sin luz de luna; la luz fija es solo lógica de `Presentation` | ADR-0019 D4, D10; «Preguntas resueltas» 8 y 9 | — | Tras LE1 |
| LE5 | Marcas: material sin sombreado y sin niebla, dibujadas **después del procesado** (decisión del usuario R7, 2026-12-07: el mundo puede usar filmic o ACES), dos pasadas para las críticas. Salida si no se puede: **tonemap lineal en el mundo** (alternativa 1b; L6 PASS en SP-8: la marca conserva su color exacto; filmic la desvía 15/255 y ACES 26/255) | ADR-0019 D7, «Preguntas resueltas» 5, «Riesgos» | SP-8 `spike-render` (L6; sin `## Destino`) | Primera historia de marcas |
| LE6 | `[PREGUNTA]` Mecanismo de R7 en Godot 4.7 (marcas tras el tonemap conservando la profundidad de la escena): sin verificar; hasta entonces TR-luz-004 sigue `parcial` | ADR-0019 «Preguntas abiertas» | SP-8 `spike-render` (sin `## Destino`) | Primera historia de marcas, con captura |
| LE7 | Destellos WCAG (F4) con pruebas y captura, sin limitador en ejecución | ADR-0019 D8, «Preguntas resueltas» 6 | — | Historia de destellos |
| LE8 | Clima a la vista: partículas ancladas a la cámara y parámetros globales; 1 ms en fila propia (U4); escarcha y reverberación con cuota y tope propios en ADR-0017 D3 (R21) | ADR-0019 D9, «Preguntas resueltas» 7, notas H2 y R21 | SP-8 `spike-render` (sin `## Destino`) | Primera historia de clima a la vista; la cuantización, en la primera historia de terreno |
| LE9 | Escalera única de degradación de nueve escalones (partículas, sombras, instancias, terreno; R5 conserva el del terreno) decidida por el tiempo del fotograma entero medido por el juego, con histéresis, frente al fps objetivo del jugador (R18: 30 o 60; R22) | ADR-0019 D6, «Preguntas resueltas» 10–12, notas R18, H7, H5 y R22 | SP-8 `spike-render` (L8, L9; sin `## Destino`) | Historia de `DegradationPolicy` |
| LE10 | `[PREGUNTA]` Con sincronía vertical o límite de fotogramas, qué tiempo mide el juego exactamente (sin la espera de presentación) y con qué umbrales. Además, la histéresis y el salto de 8 a 1 no se han medido (L9 fue FAIL con el criterio escrito) | ADR-0019 notas H5 y R22 | SP-8 `spike-render` (L9; sin `## Destino`) | Historia de `DegradationPolicy` |
| LE11 | `[PREGUNTA]` Revisión visual de las capturas de SP-8: L3 (titileo), L5 (reflejo de noche), L6 (marcas con filmic o ACES) | ADR-0019 «Preguntas abiertas»; `docs/30-investigacion/spike-render.md:213-222` | SP-8 `spike-render` (sin `## Destino`) | L3 y L5: primera historia de luz y sombras; L6: la de marcas |
| LE12 | `[PREGUNTA]` `delta_fotograma_max_s` con 30 fps (ciclo de luz, pregunta 18): 0,033 s cabe bajo el mínimo de 0,05, por confirmar en esa especificación | ADR-0019 nota M6 | — | Primera historia de luz |
| LE13 | `[PREGUNTA]` Cómo detecta el juego el fps objetivo que propone en el primer arranque (R18) | ADR-0019 nota R18; `partida/opciones-y-mods` | — | Historia de `DegradationPolicy` o de opciones |
| LE14 | `[PREGUNTA]` Equipo de referencia definitivo (P13; ADR-0002 P9); hoy, el portátil (R3, provisional) | ADR-0019 «Preguntas abiertas» | SP-8 `spike-render` (sin `## Destino`) | Cuando haya otro equipo en el que medir |

## Disparador que la reactiva
`[PREGUNTA: aplicada la recomendada: después del primer hito visible (D129); la primera historia es LE1, y las de marcas y degradación van antes que cualquier historia que dependa de ellas en render del terreno o de instancias. La principal decide con el usuario]`

## Preguntas abiertas
- `[PREGUNTA]` Mecanismo de R7 (LE6).
- `[PREGUNTA]` Medida de la escalera con sincronía vertical e histéresis sin medir (LE10).
- `[PREGUNTA]` Revisión visual de L3, L5 y L6 (LE11).
- `[PREGUNTA]` `delta_fotograma_max_s` con 30 fps (LE12).
- `[PREGUNTA]` Detección del fps objetivo (LE13).
- `[PREGUNTA]` Equipo de referencia definitivo (LE14).
- `[PREGUNTA: aplicada la recomendada]` Disparador.
