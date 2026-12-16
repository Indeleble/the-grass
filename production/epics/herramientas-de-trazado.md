# Épica: Herramientas de trazado (bases de la interfaz y muros)
> **Capa**: Presentación · **Estado**: Lista · **Historias**: 28 (10 hechas, 13 listas, 5 bloqueadas; y 5 partidas que no cuentan; `contar-historias.ps1 -PorEpica`, 2026-12-16)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema · **Módulo**: `TheGrass.Presentation` (lógica), `TheGrass.Game` (pantalla) y, para las bases, unas piezas de `TheGrass.Simulation`
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-14 sin usuario delante. `[PREGUNTA: aplicada la recomendada: épica propia y no un apartado de terraformación, porque es otra capa y otro ensamblado]`
> **Prioridad (D114, 2026-12-14)**: primero las bases de la interfaz (historias 007 a 021), para probar caminos y muros en el juego.

## Visión general
Lo que el jugador toca para construir: la herramienta activa, el plano que confirma con su vista previa, el envío de órdenes desde `Game` (y el avance de la partida, que resuelve la TD-484) y la ficha de consulta. Encima van los muros (001 a 006): muro libre, pipeta de cota, vista previa de zonas no construibles y ficha del muro.

## Qué capa de interfaz existe hoy (comprobado en el código, main `171b5484`)
| Pieza | Estado |
|---|---|
| Catálogo de acciones, resolutor, gestos de ratón (`src/Presentation/Input/`) | Existe |
| Cámara y selección de un punto del terreno (`TerrainPicker`) | Existe |
| Reloj de pasos que no espera (`StepClock`), textos, réplica de la vista | Existe |
| Buzón del jugador (`IPlayerCommandInbox`) y evaluador puro de caminos (`RoadPlanEvaluator`) | Existe, pero `GameSession` no expone el buzón y los resultados no se publican (008) |
| `Game` hace avanzar la partida | **No**: la crea y la deja en pausa (007, TD-484) |
| Entrada de Godot, escena del valle, Terrain3D en `Game` | **No** (render 016, 018 y 019, listas) |
| Red de caminos publicada; columna de la región de la herramienta | **No** (013) |
| Herramienta, plano, consulta de vista previa, captura, confirmar | **No** (010, 011, 012, 015, 016) |
| Ficha de un sitio | **No** (019, 020, 021) |
| Dibujo de los caminos construidos (ADR-0017 D7) | **No** (render 022 y 023) |

## ADRs que la gobiernan
| ADR | Resumen | Estado |
|---|---|---|
| ADR-0016 | Geometría compartida; consulta de vista previa en un hilo de `Presentation` sobre una captura; evaluador del dueño; huella | aprobado |
| ADR-0003 | Comandos: buzón del jugador, huella, resultado publicado (D5) | aprobado |
| ADR-0002, ADR-0024 | El planificador de pasos de `Presentation` maneja el ejecutor; la partida nace en pausa | aprobados |
| ADR-0010, ADR-0011, ADR-0029 | La vista solo lee publicaciones; lógica sin Godot; raíz de composición | aprobados |
| ADR-0001 (salvedad M1) | El agua de la GPU corre en el hilo de render | aprobado |
| ADR-0017 | Dibujo sobre el terreno (vista previa y caminos) | aprobado |
| ADR-0027 | Textos en archivos de idioma | aprobado |
| ADR-0016, nota del 2026-12-14 (D117) | La ficha pide con funciones de consulta puras de cada dueño sobre la captura | aprobado |

## Historias
Las rutas van en `production/stories/herramientas-de-trazado/`. Permisos: **P-T** carpetas `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/`, **concedido** el 2026-12-14 (D113). **P-G** carpeta `src/Game/Tools/`, **concedido** el 2026-12-14 (D115).

### Bases de la interfaz (D114)
| # | Historia | Ensamblado | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 007 ★ | [Avanzar la partida sin bloquear el hilo principal (TD-484)](../stories/herramientas-de-trazado/historia-007-avanzar-la-partida-sin-bloquear-el-hilo-principal.md) | Game | Integración | Hecha | bucle-y-hash 015; render 006a y 018 (tecla) |
| 008 ★ | [Órdenes del jugador y sus resultados a la vista](../stories/herramientas-de-trazado/historia-008-ordenes-del-jugador-y-sus-resultados-a-la-vista.md) | Simulation | Integración | Hecha | — |
| 009 ★ | [Seguimiento de las órdenes en cola](../stories/herramientas-de-trazado/historia-009-seguimiento-de-las-ordenes-en-cola.md) | Presentation | Lógica | Hecha | 008 |
| 010 ★ | [Herramienta activa](../stories/herramientas-de-trazado/historia-010-herramienta-activa.md) | Presentation | Lógica | Hecha | — |
| 011 ★ | [Plano de una herramienta](../stories/herramientas-de-trazado/historia-011-plano-de-una-herramienta.md) | Presentation | Lógica | Hecha | 010 |
| 012 ★ | [Consulta de la vista previa en un hilo](../stories/herramientas-de-trazado/historia-012-consulta-de-la-vista-previa-en-un-hilo.md) | Presentation | Lógica | Hecha | — |
| 013 | [Red de caminos publicada](../stories/herramientas-de-trazado/historia-013-red-de-caminos-publicada.md) | Simulation | Integración | Partida | en 013a y 013b |
| 013a ★ | [La red publicada: tipo y publicador](../stories/herramientas-de-trazado/historia-013a-red-publicada-tipo-y-publicador.md) | Simulation | Integración | Lista | — |
| 013b ★ | [El publicador de la red, en la raíz](../stories/herramientas-de-trazado/historia-013b-red-publicada-en-la-raiz.md) | Simulation | Integración | Lista | 013a, montaje 019 |
| 014 ★ | [Columna de la región de la herramienta](../stories/herramientas-de-trazado/historia-014-columna-de-la-region-de-la-herramienta.md) | Simulation | Integración | Hecha | — |
| 014a | [La región llega a los publicadores, también en pausa](../stories/herramientas-de-trazado/historia-014a-la-region-llega-al-publicador.md) | Simulation | Integración | Hecha | — |
| 014b | [Columna por trozo de la región](../stories/herramientas-de-trazado/historia-014b-columna-por-trozo-de-la-region.md) | Simulation | Integración | Hecha | 014a (hecha) |
| 015 | [Captura del mundo para un plano de caminos](../stories/herramientas-de-trazado/historia-015-captura-del-mundo-para-un-plano-de-caminos.md) | Simulation + Presentation | Integración | Partida | en 015a y 015b |
| 015a ★ | [Lectores de la captura: red y terreno](../stories/herramientas-de-trazado/historia-015a-lectores-de-la-captura-red-y-terreno.md) | Simulation | Integración | Lista | 013a, 014b |
| 015b ★ | [Montar la captura y poner precio al plano](../stories/herramientas-de-trazado/historia-015b-montar-la-captura-y-poner-precio.md) | Simulation + Presentation | Integración | Lista | 012, 014b, 015a |
| 016 ★ | [Confirmar un plano de caminos](../stories/herramientas-de-trazado/historia-016-confirmar-un-plano-de-caminos.md) | Presentation | Lógica | Lista | 009, 011, 015b |
| 017 | [Selector y panel de herramientas](../stories/herramientas-de-trazado/historia-017-selector-y-panel-de-herramientas.md) | Game | UI | Partida | en 017a y 017b |
| 017a ★ | [Selector de herramientas](../stories/herramientas-de-trazado/historia-017a-selector-de-herramientas.md) | Game | UI | Lista | 010; render 018, 019 |
| 017b ★ | [Panel de la herramienta, con sus textos](../stories/herramientas-de-trazado/historia-017b-panel-de-la-herramienta.md) | Game | UI | Lista | 011, 012, 017a |
| 018 | [Trazar y confirmar un camino en el valle](../stories/herramientas-de-trazado/historia-018-trazar-y-confirmar-un-camino-en-el-valle.md) | Game | UI | Partida | en 018a y 018b |
| 018a ★ | [Trazar y dibujar el plano de un camino](../stories/herramientas-de-trazado/historia-018a-dibujar-el-plano-de-un-camino.md) | Game | UI | Lista | 017b; render 010, 016, 018, 019 |
| 018b ★ | [Confirmar en el valle y seguir la orden](../stories/herramientas-de-trazado/historia-018b-confirmar-y-seguir-la-orden.md) | Game | UI | Lista | 007, 013b, 016, 018a |
| 019 | [Consultar un sitio: modelo de la ficha](../stories/herramientas-de-trazado/historia-019-consultar-un-sitio-modelo-de-la-ficha.md) | Presentation | Lógica | Lista | 010 |
| 020 | [Ficha del sitio en pantalla](../stories/herramientas-de-trazado/historia-020-ficha-del-sitio-en-pantalla.md) | Game | UI | Lista | 017a, 019; render 018, 019 |
| 021 | [Secciones de la ficha que consultan la simulación](../stories/herramientas-de-trazado/historia-021-secciones-de-la-ficha-que-consultan-la-simulacion.md) | Simulation + Presentation | Integración | Partida | en 021a y 021b |
| 021a | [Uso y barro de la región, publicados](../stories/herramientas-de-trazado/historia-021a-uso-y-barro-publicados.md) | Simulation | Integración | Lista | 013b, 014a |
| 021b | [Sección de caminos de la ficha](../stories/herramientas-de-trazado/historia-021b-seccion-de-caminos-de-la-ficha.md) | Simulation + Presentation | Integración | Lista | 015b, 017a, 019, 021a |

### Muros
| # | Historia | Tipo | Estado | Permiso |
|---|---|---|---|---|
| 001 | Altura y cota de coronación: el campo común de muro y rellenar | Lógica | Hecha | P-T (concedido) |
| 002 | Muro libre en la herramienta: sigue el terreno o plano | UI | **Bloqueada** (espera a 011, 017 y la herramienta de terreno) | P-T, P-G |
| 003 | Pipeta de cota en muro y en rellenar | UI | **Bloqueada** (002 y rellenar) | P-T |
| 004 | Vista previa de las zonas no construibles | Visual | **Bloqueada** (002, 012, terraformación 021 y 036) | P-T |
| 005 | Editar un muro desde su ficha | UI | **Bloqueada** (019 y 020, y la selección de un muro) | P-T |
| 006 | Apilar desde la ficha, pilas y esquinas | UI | **Bloqueada** (005, terraformación 034 y 037) | P-T |

## ★ Camino más corto: «el jugador traza un camino, lo confirma y ve construirse»
Las marcadas con ★ y, fuera de esta épica:

1. **Simulación** (aceptar y aplicar `roads.build` en la partida real): caminos 010c (obra en modo de validación: la obra es instantánea) → montaje 020 (terraformación en la raíz) → montaje 019 (caminos en la raíz).
2. **Ver el valle y tocarlo**: render 016 (Terrain3D), 018 (entrada de Godot) y 019 (escena del valle). Bucle-y-hash 015 (velocidades en `data/`).
3. **Bases, en paralelo donde se puede**:
   - Hechas: 007 a 012 y 014, 014a, 014b.
   - Sin Godot: 013a → 015a → 015b → 016. En paralelo, 013b (tras 013a y montaje 019).
   - En `Game`: 017a (tras render 018, 019) → 017b → 018a → 018b (tras 013b, 016 y 018a).
4. ★ **Ver el camino construido** (épica de render, D116): [022](../stories/render-del-terreno-y-camara/historia-022-campo-de-distancias-de-los-caminos.md) ★, campo de distancias de los caminos (tras 013a y render 015b; en partida real, 013b) → [023](../stories/render-del-terreno-y-camara/historia-023-pintar-los-caminos-en-el-valle.md) ★, pintarlos en el valle (tras 022 y render 016, 017 y 019).

Fuera del camino más corto: la ficha (019, 020, 021a, 021b) y los muros. La pasarela está aplazada (épica `pasarelas`) y no es dependencia de ninguna de estas historias.

**Archivos compartidos, en serie**: `SessionProcesses.cs` y `SessionRoads.cs` (013b y 021a); `CaptureBuilder.cs` (015b y 021b); `ToolSelectorBar.cs` (017a, 017b, 018a); `data/locale/*/tools.po` (017a, 017b, 018a, 018b, 020, 021b); `ValleyView.cs` (render 019, 017a, 018b, 020 y render 023).

## Para desbloquear
- Muros 002 y 003: además, la herramienta de terreno (plano de terreno y su evaluador, ADR-0016 D9), sin historias todavía.
