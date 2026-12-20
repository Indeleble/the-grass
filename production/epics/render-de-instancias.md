# Épica: Render de instancias
> **Capa**: Presentación · **Estado**: Aplazada · **Historias**: 0 propias (sin escribir; la auditoría estima 5–8); recursos 017 y 018 esperan a esta épica
> **Especificación**: transversal (ADR-0018); las reglas de aspecto salen de `docs/10-sistemas/ecologia/vegetacion/especificacion.md`, `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` y `docs/10-sistemas/logistica/almacenamiento/especificacion.md` (aprobadas) · **Módulo**: `Presentation` (lotes) y `Game` (`RenderingServer`)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-20 (sesión r437, permiso del usuario del 2026-12-20) por el hueco H6 de `production/informes/revisiones/auditoria-spikes-2026-12-19.md`: recursos 017 y 018 dicen «pasará a la épica de render de instancias cuando exista» y esa épica no existía.

## Visión general
Todo lo que se dibuja como muchas copias: vegetación, frutos, montones y pilas, edificios y obras, contornos, iconos y etiquetas, capas de información y colonos, en lotes por bloque de vista con su nivel de detalle y su degradación. No es necesaria para el primer hito visible (D129: agua y tiempo, sin colonos); por eso se aplaza.

Sin historias propias todavía. Esta épica solo recoge lo que la alimenta para que `/create-stories` lo encuentre.

## Decisiones que la gobiernan
- **ADR-0018** (aprobado el 2026-12-07, «Aprobar los seis»), D1–D12, con R3 y R4 de la ronda 11 (`production/informes/decisiones-2026-12-07.md`) y U7 y U8 de la novena ronda (`production/informes/decisiones-2026-12-05.md`); notas posteriores del 2026-12-07 (H2, H5, M3, M6 y R21).
- **ADR-0019 D6** (escalera de degradación; escalón 8 = instancias) y **D5** (quién proyecta sombra), con su épica [luz y entorno](luz-y-entorno.md).
- **ADR-0017 D3** (canal de la herbácea en la pintura del terreno, R21).

## Lo que ya existe fuera de esta épica
| Qué | Dónde | Estado |
|---|---|---|
| Instancias de los montones en `Presentation` (ADR-0018 D4) | [recursos 017](../stories/recursos-y-materiales/historia-017-instancias-de-los-montones.md) | Bloqueada (recursos 012, publicación 012 y el lote por bloque de esta épica) |
| Dibujo de los montones en `Game` (ADR-0018 D4, D9) | [recursos 018](../stories/recursos-y-materiales/historia-018-dibujo-de-los-montones.md) | Bloqueada (017; `InstanceBatcher` y catálogo de esta épica) |
| Bit de tablero en el marco del colono (ADR-0018 D11) | [publicación a la vista 017](../stories/publicacion-a-la-vista/historia-017-bit-de-tablero-en-el-marco-del-colono.md) | Bloqueada (007) |

`[PREGUNTA: aplicada la recomendada: recursos 017 y 018 se quedan en recursos-y-materiales hasta que existan las historias del lote por bloque; mover su enlace de épica lo decide la principal (production/epics/indice.md:114)]`

## Pendiente
Ninguna ficha de SP-8 tiene todavía `## Destino` (`.claude/rules/spikes.md`); cuando la tenga, sus filas de instancias apuntarán aquí con «epica aplazada: render-de-instancias».

| Id | Pendiente | Decisión o fuente (ruta:ancla) | Spike (Destino) | Disparador |
|---|---|---|---|---|
| RI1 | Lotes por bloque de vista de **128 m** (`instance_block_size_m`, decisión del usuario R4, 2026-12-07), un `MultiMesh` por aspecto y nivel con `RenderingServer` directo; tope `instance_block_rebuilds_per_frame_max` (provisional 2; medir y bajar a 1 si no cabe) | `docs/40-decisiones/adr-0018-render-de-instancias.md` D1, «Preguntas resueltas» 2 y 3 | SP-8 `spike-render` (I1; sin `## Destino`) | Primera historia de la épica (la necesitan recursos 017 y 018) |
| RI2 | Criterio 1 con p99 y bloques de 128 m: SP-8 solo dio medianas con 128 m | ADR-0018 «Notas posteriores», H5 | SP-8 `spike-render` (sin `## Destino`) | Primera historia de vegetación |
| RI3 | Vegetación: todo en lotes, LOD de malla dentro del lote, variantes fijas por hash; herbácea como tinte del terreno con cuota y tope propios y subida repartida (R21) | ADR-0018 D2, «Preguntas resueltas» 4–6, notas H2 y R21; ADR-0017 D3 | SP-8 `spike-render` (sin `## Destino`) | Primera historia de vegetación; la cuantización de la herbácea, en la primera historia de terreno |
| RI4 | Frutos en el dato propio de la planta | ADR-0018 D3, «Preguntas resueltas» 7 | — | Historia de vegetación con frutos |
| RI5 | Montones, pilas y acopios (escalón por umbrales del aspecto, hasta tres recursos por celda, solo se ensucian los bloques con cambio de escalón) | ADR-0018 D4 | — | Desbloquea recursos 017 y 018 |
| RI6 | Edificios y obras en los lotes comunes | ADR-0018 D5, «Preguntas resueltas» 8 | — | Primera historia de edificios a la vista |
| RI7 | Contornos de zonas y de islas por textura de índice; islas vivas con su huella publicadas por caminos | ADR-0018 D6, «Preguntas resueltas» 9 y 13 | — | Primera historia de zonas a la vista |
| RI8 | Iconos, marcas y etiquetas (`Label3D` con tope) | ADR-0018 D7, «Preguntas resueltas» 10; marcas sin sombreado en ADR-0019 D7 | — | Primera historia de iconos o etiquetas |
| RI9 | Capas de información: F2 en `Presentation` y relleno sobre la malla de superposición | ADR-0018 D8, «Preguntas resueltas» 11 y 12 | — | Primera historia de capas |
| RI10 | Catálogo de aspectos en `data/`, ampliable por mods. `[PREGUNTA]` carpeta de `data/` del catálogo (carpeta nueva: se pregunta al usuario) | ADR-0018 D9 y nota M6 | — | Primera historia que cree el catálogo (la necesita recursos 018) |
| RI11 | Sombras de las instancias: proyectan edificios, vegetación cercana y colonos cercanos; no el nivel lejano, ni montones pequeños, ni marcas | ADR-0018 D10; ADR-0019 D5 | SP-8 `spike-render` (L1; sin `## Destino`) | Con la primera historia de sombras de [luz y entorno](luz-y-entorno.md) |
| RI12 | Colonos como una instancia más: textura de vértices, punto de tamaño fijo de lejos, animados también con «reducir movimiento» (TR-render-004). Fuera del MVP por D129 (sin colonos) | ADR-0018 D11, «Preguntas resueltas» 14–16 | SP-8 `spike-render` (I8; sin `## Destino`) | Primera historia de colonos a la vista (tras D129) |
| RI13 | Degradación de las instancias (escalón 8): un factor sobre los umbrales de nivel, con el objetivo en la CPU del motor | ADR-0018 D12, «Preguntas resueltas» 17; ADR-0019 D6 | SP-8 `spike-render` (I9; sin `## Destino`) | Con la historia de `DegradationPolicy` de [luz y entorno](luz-y-entorno.md) |
| RI14 | `[PREGUNTA]` Revisión visual de las capturas de SP-8: I7 (salto entre niveles), I8 (animación de los colonos), I9 (degradación). Hasta entonces TR-veg-007, TR-avisos-008 y TR-render-004 siguen `parcial` | ADR-0018 «Preguntas abiertas»; `docs/30-investigacion/spike-render.md:213-222` | SP-8 `spike-render` (sin `## Destino`) | I7: primera historia de vegetación; I8: de colonos; I9: de degradación |
| RI15 | `[PREGUNTA]` Equipo de referencia definitivo (P18; ADR-0002 P9); hoy, el portátil (R3, provisional) | ADR-0018 «Preguntas abiertas» | SP-8 `spike-render` (sin `## Destino`) | Cuando haya otro equipo en el que medir |

## Disparador que la reactiva
`[PREGUNTA: aplicada la recomendada: después del primer hito visible (D129), cuando se lance la primera historia que dibuje plantas o montones (recursos 017 y 018 la esperan); la principal decide con el usuario]`

## Preguntas abiertas
- `[PREGUNTA]` Carpeta de `data/` del catálogo de aspectos (RI10).
- `[PREGUNTA]` Revisión visual de I7, I8 e I9 (RI14).
- `[PREGUNTA]` Equipo de referencia definitivo (RI15).
- `[PREGUNTA: aplicada la recomendada]` Recursos 017 y 018 se quedan en su épica por ahora.
- `[PREGUNTA: aplicada la recomendada]` Disparador.
