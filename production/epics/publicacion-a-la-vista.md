# Épica: Publicación de la simulación a la vista
> **Capa**: Base · **Estado**: Lista · **Historias**: 17 (10 hechas, 5 implementadas sin cerrar, 1 listas, 1 bloqueadas; contadas en las cabeceras el 2026-12-13) · **Manifiesto**: 2026-12-07 · **Orden**: 6
> **Especificación**: transversal; `partida/tiempo`, `partida/inicio-y-fin` (y `pantallas.md`), `interfaz/capas-de-informacion` (aprobadas) · **Módulo**: publicación (`TheGrass.Simulation.Publication`; réplica en `TheGrass.Presentation`)

## Visión general
Publicación inmutable por paso en la fase 7: conjunto de 8 búferes con fusión, `IStatePublisher` por dueño, formas copia, referencia inmutable, trozo con versión y GPU, cadencia desde `data/`, `ViewInterest`, canal del estado de la partida, `ISimulationView`, réplica y funciones puras de interpolación.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0010 | Publicación por paso y contrato con la vista | aprobado |
| ADR-0011 | La lógica de presentación sin Godot vive en `TheGrass.Presentation` | aprobado |
| ADR-0002 D7 | Hilo de simulación y publicación | aprobado |
| ADR-0016 D2 | Posiciones publicadas en enteros de milímetro | aprobado |
| ADR-0017 D3 | Tope de subidas de trozos al render por fotograma | aprobado |
| ADR-0018 D11, ADR-0014 D4 | Bit `OnDeck` en el marco del colono (nota de ADR-0010 del 2026-12-07) | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-render-002 | La presentación lee y nunca modifica | ✅ ADR-0010 D1 |
| TR-tiempo-016 | Interpolación de la vista entre pasos | ✅ ADR-0010 D7, D9 |
| TR-capas-001 | Lectura sin copiar la rejilla cada fotograma | ✅ ADR-0010 D3–D5 |
| TR-capas-005 | Coste de vistas diarias y de paso | ✅ ADR-0010 D5 |
| TR-panel-005 | Cadencia en `data/` y refresco limitado | ✅ ADR-0010 D6, D7 |
| TR-partida-001 | Estado de la partida publicado a `Game` | ✅ ADR-0010 D11 |
| TR-partida-004 | Resumen de la partida Terminada | ✅ ADR-0010 D11 |

TR-agua-005, agua-006, panel-001, panel-002, zonas-010, camara-004, ctrans-005 y terra-001 usan este contrato y se cierran en la épica de su sistema.

## Historias
| # | Historia | Tipo | Estado | ADR |
|---|---|---|---|---|
| 001 | [Contrato de publicación](../stories/publicacion-a-la-vista/historia-001-contrato-de-publicacion.md) | Lógica | Hecha | 0010 |
| 002 | [Conjunto de búferes y fusión](../stories/publicacion-a-la-vista/historia-002-conjunto-de-buferes-y-fusion.md) | Lógica | Hecha | 0010, 0002 |
| 003 | [Formas referencia y trozo](../stories/publicacion-a-la-vista/historia-003-formas-referencia-y-trozo.md) | Lógica | Hecha | 0010 |
| 004 | [Interés de la vista y capas diarias](../stories/publicacion-a-la-vista/historia-004-interes-de-la-vista-y-capas-diarias.md) | Lógica | Hecha | 0010 |
| 005 | [Publicación completa](../stories/publicacion-a-la-vista/historia-005-publicacion-completa.md) | Lógica | Hecha | 0010 |
| 006 | [Canal del estado de la partida](../stories/publicacion-a-la-vista/historia-006-canal-del-estado-de-la-partida.md) | Lógica | Hecha | 0010 |
| 007 | [Marcos de colonos y recorrido](../stories/publicacion-a-la-vista/historia-007-marcos-de-colonos-y-recorrido.md) | Lógica | Hecha | 0010, 0016 |
| 008 | [Cadencia declarada en datos](../stories/publicacion-a-la-vista/historia-008-cadencia-declarada-en-datos.md) | Lógica | Hecha | 0010, 0007 |
| 009 | [Mismo hash con y sin publicación](../stories/publicacion-a-la-vista/historia-009-mismo-hash-con-y-sin-publicacion.md) | Integración | Hecha | 0010, 0002 |
| 010 | [Coste de la publicación](../stories/publicacion-a-la-vista/historia-010-coste-de-la-publicacion.md) | Integración | Lista | 0010 |
| 011 | [Ensamblado Presentation](../stories/publicacion-a-la-vista/historia-011-ensamblado-presentation.md) | Integración | Hecha | 0011 |
| 012 | [Réplica de la vista](../stories/publicacion-a-la-vista/historia-012-replica-de-la-vista.md) | Integración | Hecha | 0010, 0011 |
| 013 | [Interpolación del colono](../stories/publicacion-a-la-vista/historia-013-interpolacion-del-colono.md) | Lógica | Hecha | 0010 |
| 014 | [Interpolación de hora y estación](../stories/publicacion-a-la-vista/historia-014-interpolacion-de-hora-y-estacion.md) | Lógica | Hecha | 0010 |
| 015 | [Refresco limitado](../stories/publicacion-a-la-vista/historia-015-refresco-limitado.md) | Lógica | Hecha | 0010 |
| 016 | [Tope de subidas al render](../stories/publicacion-a-la-vista/historia-016-tope-de-subidas-al-render.md) | Lógica | Hecha | 0017, 0010 |
| 017 | [Bit de tablero en el marco del colono](../stories/publicacion-a-la-vista/historia-017-bit-de-tablero-en-el-marco-del-colono.md) | Lógica | Bloqueada (007) | 0010, 0014, 0018 |
| 018 | [Volver a publicar entre pasos al cambiar el interés de la vista (en pausa)](../stories/publicacion-a-la-vista/historia-018-publicar-entre-pasos-al-cambiar-el-interes.md) | Lógica | Hecha | 018b-1b (herramientas), TD-359 |
| 019 | [Un publicador defectuoso da error en vez de publicar mal](../stories/publicacion-a-la-vista/historia-019-un-publicador-defectuoso-da-error.md) | Lógica | Implementada | 0010 |
| 020 | [Un día que cambia todo el mapa cabe en la publicación](../stories/publicacion-a-la-vista/historia-020-un-dia-entero-cabe-en-la-publicacion.md) | Integración | Implementada | 0010 |
| 021 | [Una publicación devuelta no se vuelve a leer](../stories/publicacion-a-la-vista/historia-021-una-publicacion-devuelta-no-se-vuelve-a-leer.md) | Lógica | Implementada | 0010 |
| 022 | [Lo fusionado llega a la vista sin esperar otro paso](../stories/publicacion-a-la-vista/historia-022-lo-fusionado-llega-sin-otro-paso.md) | Lógica | Implementada | 0010 |

Sin historia (esperan a otra épica): contenido de las rutas de colonos (ADR-0014; colonos/transporte); islas vivas con su huella (caminos), cota máxima del agua por trozo (agua) y estado visual de las plantas (vegetación), de la nota de ADR-0010 del 2026-12-07; publicador de capas por código (aplazado por ADR-0021 D7); criterio 3 de ADR-0010 (vegetación) y criterio 10 (agua).

## Bloqueos
- **Sin historia (ADR-0014, aprobado el 2026-12-07; [ADR-0014](../../docs/40-decisiones/adr-0014-rutas-conectividad-y-desplazamiento.md); espera a la épica de `colonos/transporte`):** el contenido de las rutas publicadas de colonos (`PathVertex` tiene tipo; quién lo llena, no).
- **Con historia (ADR-0017, aprobado el 2026-12-07; [ADR-0017](../../docs/40-decisiones/adr-0017-render-del-terreno.md)):** tope de subidas al render por fotograma (016, espera a la 012). El archivo de datos con sus valores llega con la épica de render del terreno.
- ADR-0021 (aprobado) no bloquea: las capas y columnas de un mod son datos sobre campos ya publicados y llegan con el cargador (vertical slice, épicas de capas y panel); el publicador por código queda aplazado (TR-capas-004, TR-panel-003).
- **Permiso del usuario:** `src/Presentation` y `tests/Presentation.Tests` son nuevos.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0010 verificados (mismo hash con y sin publicación; réplica = publicación completa)
- /soak-test sin regresiones
