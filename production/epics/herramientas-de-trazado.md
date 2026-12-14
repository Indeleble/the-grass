# Épica: Herramientas de trazado (muros)
> **Capa**: Presentación · **Estado**: Lista · **Historias**: 6 (1 lista, 5 bloqueadas; contadas en la tabla el 2026-12-14)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema · **Módulo**: `TheGrass.Presentation` (lógica) y `TheGrass.Game` (pantalla)
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-14 sin usuario delante. `[PREGUNTA: aplicada la recomendada: épica propia y no un apartado de terraformación, porque es otra capa y otro ensamblado]`

## Visión general
Lo que el jugador toca de los muros: herramienta de muro libre, pipeta de cota, vista previa y ficha. **Esta épica cubre solo los muros**: el resto de las herramientas (plano, trazo, confirmar, deshacer, caminos, terreno) no tiene historias todavía y es la dependencia que bloquea casi todo lo de aquí.

## Qué capa de interfaz existe hoy (comprobado en el código, main `e89f6699`)
| Pieza | Estado |
|---|---|
| Catálogo de acciones, resolutor, gestos de ratón (`src/Presentation/Input/`) | Existe |
| Cámara y selección de un punto del terreno (`TerrainPicker`) | Existe |
| Textos, tiempo, espejo de la vista | Existe |
| Entrada de Godot, escena del valle, dibujo del terreno en `Game` (render 016, 018, 019) | **No existe** (historias listas, sin hacer) |
| Envío de comandos desde `Game` | **No existe** (`Game` solo crea la partida) |
| Plano de una herramienta: trazo, confirmar, descartar, deshacer; paneles y campos | **No existe**, sin historia |
| Evaluador del plano de terreno | **No existe** (terraformación 021, lista) y su hilo en `Presentation`, sin historia |
| Ficha de un elemento y selección de muros | **No existe**, sin historia |

## ADRs que la gobiernan
| ADR | Resumen | Estado |
|---|---|---|
| ADR-0016 | Evaluador puro del plano, fuera del hilo principal | aprobado |
| ADR-0003 | Comandos: la interfaz valida sin mutar y envía | aprobado |
| ADR-0010, ADR-0029 | La vista solo lee publicaciones; raíz de composición | aprobados |
| ADR-0027 | Textos en archivos de idioma | aprobado |

## Historias
Las rutas van en `production/stories/herramientas-de-trazado/`. Permiso **P-T**: carpetas nuevas `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/`.

| # | Historia | Tipo | Estado | Permiso |
|---|---|---|---|---|
| 001 | Altura y cota de coronación: el campo común de muro y rellenar | Lógica | Lista | P-T |
| 002 | Muro libre en la herramienta: sigue el terreno o plano | UI | **Bloqueada** (sin plano de herramienta ni `Game` con escena) | P-T |
| 003 | Pipeta de cota en muro y en rellenar | UI | **Bloqueada** (002 y rellenar) | P-T |
| 004 | Vista previa de las zonas no construibles | Visual | **Bloqueada** (002, terraformación 021 y 036) | P-T |
| 005 | Editar un muro desde su ficha | UI | **Bloqueada** (sin ficha) | P-T |
| 006 | Apilar desde la ficha, pilas y esquinas | UI | **Bloqueada** (005, terraformación 034 y 037) | P-T |

## Para desbloquear
Faltan, sin historia: (a) el plano común de las herramientas (trazo, confirmar, descartar, deshacer); (b) los paneles y campos de la herramienta en `Game`; (c) el envío de comandos desde `Game`; (d) el hilo de la vista previa; (e) la ficha y la selección de lo construido. Conviene escribirlas con `/create-stories` sobre esta épica antes que la 002.
