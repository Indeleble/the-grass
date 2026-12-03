# Épica: Publicación de la simulación a la vista
> **Capa**: Base · **Estado**: Lista · **Historias**: sin crear — `/create-stories publicacion-a-la-vista` · **Manifiesto**: 2026-12-03c · **Orden**: 6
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

## Bloqueos
- **Bloqueado (ADR-0014, sin escribir):** el contenido de las rutas publicadas de colonos (`PathVertex` tiene tipo; quién lo llena, no).
- **Bloqueado (ADR-0017, sin escribir):** tope de subidas al render por fotograma y su valor.
- **Bloqueado (ADR-0021, sin escribir):** tipos publicados ampliables por mods (TR-capas-004, TR-panel-003).
- **Permiso del usuario:** `src/Presentation` y `tests/Presentation.Tests` son nuevos.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done
- Criterios de validación de ADR-0010 verificados (mismo hash con y sin publicación; réplica = publicación completa)
- /soak-test sin regresiones
