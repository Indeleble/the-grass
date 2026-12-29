# Épica: Render del terreno y cámara
> **Capa**: Presentación · **Estado**: Lista · **Historias**: 39 ejecutables (043 añadida el 2026-12-26) y 3 partidas (019, 023 y 028b, que quedan como índice); 029 añadida y 028b partida el 2026-12-17; 030 añadida el 2026-12-18; 031 añadida el 2026-12-18 (abierta por la medida de la 019c)
> **Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` · **Módulo**: Presentación (`src/Presentation` sin Godot, `src/Game`)
> **Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: **borrador**)
> **Manifiesto de control**: 2026-12-12b (las fichas anteriores conservan la versión con la que se escribieron) · Creada el 2026-12-10 por orden del usuario, sin informe de puerta de fase propio. Historias creadas el 2026-12-11. 027 añadida, 019 y 023 partidas y 028a-028b añadidas el 2026-12-16.

## Visión general
Primer hito visible: el valle generado dibujado con Terrain3D detrás de `ITerrainView` (019a), con la cámara de órbita libre que lo recorre desde el valle entero hasta ras de suelo (019b), y las teclas validadas desde `data/`. Solo presentación: lee lo publicado por la simulación y no la modifica.

## ADRs que la gobiernan
| ADR | Resumen de la decisión | Estado |
|---|---|---|
| ADR-0017 | Terrain3D 1.1.0 tras `ITerrainView`, subida de ediciones por regiones con tope, LOD, picking y cámara contra la rejilla | aprobado |
| ADR-0010 | Publicación del estado y contrato con la vista; agua visible desde el solver de GPU (D9) | aprobado |
| ADR-0001 | Método del agua: la vista lee del solver sin modificarlo; 4 ms de GPU por fotograma | aprobado |
| ADR-0011 | `Presentation`: lógica de cámara sin Godot | aprobado |
| ADR-0019 | Luz y entorno (solo lo mínimo para ver el terreno; su épica es aparte) | aprobado |
| ADR-0007 | Datos y validación; los datos de presentación no entran en el hash (punto 11) | aprobado |
| ADR-0026 | Identificadores en inglés | aprobado |
| ADR-0029 | Raíz de composición: lista única del juego base y montaje de la partida (D1, D3, D4) | aprobado |

## Requisitos
| TR-ID | Requisito | ADR |
|---|---|---|
| TR-render-001 | Terreno por trozos con LOD, sin costuras, valle entero visible | ✅ ADR-0017 D1, D2, D6 (parcial: costuras sin revisar en capturas) |
| TR-render-002 | La presentación lee la simulación y nunca la modifica | ✅ ADR-0010 |
| TR-terra-001 | Coste de enviar cada edición al render, con tope por fotograma | ✅ ADR-0017 D3, D4 |
| TR-camara-001 | Picking contra la rejilla de alturas | ✅ ADR-0017 |
| TR-camara-002 | Entrada: gestos, contexto modal y captura | ✅ (ver registro TR) |
| TR-camara-003 | Asignación de acciones en `data/` | ✅ (ver registro TR) |
| TR-camara-006 | Cámara frente a terreno y agua que cambian | ✅ ADR-0017 D12 |
| TR-camara-007 | Foco de la interfaz | ✅ (ver registro TR) |
| TR-agua-006 | Contrato del agua con la vista | ✅ ADR-0010 D9 (024 a 026: solo la superficie; las capas, no) |

Fuera de la primera tanda: TR-camara-004 y 005 (seguir entidades), TR-cam-004 y TR-trazado-007 (caminos y fantasma), TR-render-003 (presupuesto, sin GPU mínima medida).

## Historias
Permisos: **P-C** `src/Presentation/Camera/` + `tests/Presentation.Tests/Camera/` · **P-K** `data/game/controls/` · **P-V** `data/game/camera/` + `data/game/terrain_view/` · **P-T** dependencia Terrain3D 1.1.0 (`src/Game/addons/terrain_3d/`) + `src/Game/Terrain/` · **P-I** `src/Game/Input/` · **P-S** `src/Game/Valley/` · **P-G** `src/WaterGpu/` + `src/Game/SessionHost.cs` · **P-D** `data/game/water_view/` · **P-W** `src/Game/Water/`. **P-S concedido por el usuario el 2026-12-17 (D128).** P-G, P-D y P-W constan aprobados en D123.

| # | Historia | Tipo | Estado | ADR | Permiso |
|---|---|---|---|---|---|
| 001 | Publicador del terreno | Lógica | Hecha | 0010, 0017 | — |
| 002 | Altura del terreno en la vista | Lógica | Hecha | 0017 | — |
| 003 | Catálogo de acciones y validación | Lógica | Hecha | 0011 | — |
| 004 | Resolutor de acciones | Lógica | Hecha | 0011 | — |
| 005 | Gestos de ratón | Lógica | Hecha | 0011 | — |
| 006a | Controles en datos | Datos | Hecha | 0011, 0007, 0029 | P-K |
| 006b | Distribuciones de teclado | Datos | Hecha | 0011, 0007, 0029 | P-K |
| 007 | Ajustes de cámara | Lógica | Hecha | 0011 | P-C |
| 008 | Estado y teclado | Lógica | Hecha | 0011, 0017 | P-C |
| 009 | Proyección y recorte | Lógica | Hecha | 0011, 0017 | P-C |
| 010 | Picking contra la rejilla | Lógica | Hecha | 0017 | P-C |
| 011 | Gestos de cámara | Lógica | Hecha | 0011 | P-C |
| 012 | Límites de suelo y agua | Lógica | Hecha | 0017 | P-C |
| 013 | Vista lejana y terreno interpuesto | Lógica | Hecha | 0017 | P-C |
| 014 | Inicio, carga y vuelo | Lógica | Hecha | 0011 | P-C |
| 015a | Datos de cámara | Datos | Hecha | 0017, 0007, 0029 | P-V |
| 015b | Datos del terreno dibujado | Datos | Hecha | 0017, 0007, 0029 | P-V |
| 016 | Adaptador de Terrain3D | Integración | Hecha | 0017 | P-T |
| 017 | Subida por fotograma | Integración | Hecha | 0017, 0010 | P-T |
| 018 | Entrada de Godot | Integración | Hecha | 0011 | P-I |
| 019 | Escena del valle (índice de 019a a 019c) | Visual | Partida | 0011, 0017, 0019 | P-S |
| 019a | El valle en pantalla (primer hito) | Visual | Hecha | 0017, 0010, 0019, 0029 | P-S (concedido, D128) |
| 019b | La cámara en el valle (índice de 019b-1 a 019b-4) | Visual | Partida | 0011, 0017, 0029 | P-T, P-S |
| 019b-1 | Umbrales de los gestos en datos | Datos | Hecha | 0011 | — |
| 019b-2 | Conversión de datos y controlador de la cámara | Lógica | Hecha | 0011, 0017, 0029 | P-S |
| 019b-3 | La cámara en pantalla | Visual | Hecha | 0011, 0017, 0029 | P-T, P-S |
| 019b-4 | Recorte vertical del relieve con la cámara real | Visual | Hecha | 0017 | P-T |
| 019c | Presupuesto de fotograma del valle | Integración | Hecha | 0017, 0007, 0029 | P-V, P-S (concedido, D128) |
| 031 | Subida del terreno con miles de trozos sucios (abierta por el CA-H019c-5) | Lógica | Hecha | 0017 | — |
| 032 | Foco de la subida con la cámara (antes que la 020) | Lógica | Hecha | 0017 | P-S |
| 033 | Reloj y cámara sin asignaciones por fotograma | Lógica | Hecha | 0002, 0017 | P-S |
| 034 | Teclas de la cámara con un campo de texto enfocado | Lógica | Hecha | 0011, 0017 | P-S |
| 035 | Sonda sin asignaciones propias | Integración | Hecha | 0017 | P-S |
| 036 | Refactor de `Terrain3DView`, `UploadLayout` compartido y pico vertical | Integración | Hecha | 0017 | P-T, P-S |
| 037 | Subida repartida entre fotogramas (índice de 037-1 y 037-2; cierra CA-H031-4 y CA-H028b-6) | Lógica | Partida | 0017 | P-V, P-S, P-T |
| 037-1 | Planificador sin recorrer todos los sucios y topes de mipmaps en datos | Lógica | Hecha | 0017, 0007 | P-V, P-S |
| 037-2 | Mipmaps de color repartidos entre fotogramas | Integración | Hecha | 0017, 0007 | P-T, P-S |
| 038 | [La cámara recibe la cota del agua (medio 1 de la revisión r363; CA-1 y CA-4)](../stories/render-del-terreno-y-camara/historia-038-la-camara-recibe-la-cota-del-agua.md) | Integración | Hecha | 0017 | P-C |
| 038b | [La cámara separa el techo del agua de la superficie bajo el cursor (medio 2 de r363; CA-2 y CA-3 de la 038)](../stories/render-del-terreno-y-camara/historia-038b-techo-y-superficie-separados.md) | Lógica | Hecha | 0017 | P-C |
| 039 | [Limpieza de la cámara: foco del ratón, línea de visión y «no_tool» (menores 3 y 8 de r363; el 4 pasa a la 039b)](../stories/render-del-terreno-y-camara/historia-039-limpieza-de-la-camara.md) | Lógica | Hecha | 0017 | P-C |
| 039b | [La línea de visión corta en el borde del mapa y deriva su paso de la celda (CA-H039-2 de la 039)](../stories/render-del-terreno-y-camara/historia-039b-linea-de-vision-en-el-borde-del-mapa.md) | Lógica | Hecha | 0017 | P-C |
| 040 | [El agua no sale del terreno dibujado en el borde del mapa](../stories/render-del-terreno-y-camara/historia-040-el-agua-no-sale-del-terreno-dibujado.md) | Visual | Hecha | 0010, 0017 | P-C |
| 041 | [El faldón sigue al terreno cuando cambian las celdas del borde](../stories/render-del-terreno-y-camara/historia-041-el-faldon-sigue-al-terreno-del-borde.md) | Lógica | Hecha | 0010, 0017 | P-C |
| 042 | [El cursor coge la superficie del agua](../stories/render-del-terreno-y-camara/historia-042-el-cursor-coge-la-superficie-del-agua.md) | Lógica | Lista | 0010 | — |
| 043 | [Reservas por fotograma del valle en reposo](../stories/render-del-terreno-y-camara/historia-043-reservas-por-fotograma-del-valle-en-reposo.md) | Integración | Hecha | 0017 | — |
| 044 | [Los controles se validan al arrancar](../stories/render-del-terreno-y-camara/historia-044-los-controles-se-validan-al-arrancar.md) | Lógica | Implementada | — | 003 |
| 045 | [El río no se ve cortado de lejos](../stories/render-del-terreno-y-camara/historia-045-el-rio-no-se-corta-de-lejos.md) | Visual | Lista | 0017 | — |
| 046 | [Sombras y suelo más baratos](../stories/render-del-terreno-y-camara/historia-046-sombras-y-suelo-mas-baratos.md) | Visual | Implementada | 0017 | — |
| 037-3 | [Cola de regiones obsoletas en Presentation, con sus tests](../stories/render-del-terreno-y-camara/historia-037-3-cola-de-regiones-obsoletas-con-tests.md) | Lógica | Hecha | 037-2 | P-T, P-S |
| 020 | Faldón, niebla y capturas (índice de 020a y 020b) | Visual | Partida | 0017 | P-T, P-S |
| 020a | [Faldón y borde del mapa](../stories/render-del-terreno-y-camara/historia-020a-faldon-y-borde-del-mapa.md) | Visual | Hecha | 0017 | P-T, P-S |
| 020b | [Niebla y GPU del terreno](../stories/render-del-terreno-y-camara/historia-020b-niebla-y-gpu-del-terreno.md) | Visual | Bloqueada | 0017 | P-T, P-S |
| 021 | Cota del agua para la cámara | Lógica | Hecha | 0017, 0010 | P-C, `src/Simulation/Water/` |
| 022 | Campo de distancias de los caminos | Lógica | Hecha | 0017, 0010 | P-V |
| 023 | Pintar los caminos en el valle (índice de 023a a 023c) | Visual | Partida | 0017 | P-T, P-S |
| 023a | Puerto y tope de teselas de camino | Lógica | Hecha | 0017, 0007, 0011 | P-V |
| 023b | Caminos en el sombreador del terreno (índice de 023b-0 a 023b-2) | Visual | Partida | 0017 | P-T, P-S (concedido, D128) |
| 023b-0 | [Datos de los caminos](../stories/render-del-terreno-y-camara/historia-023b-0-datos-del-camino-dibujado.md) | Visual | Hecha | 0017, 0007 | P-T |
| 023b-1 | [Almacén de teselas de camino](../stories/render-del-terreno-y-camara/historia-023b-1-almacen-de-teselas-de-camino.md) | Visual | Hecha | 0017 | P-T, P-S |
| 023b-2 | [Caminos en el sombreador](../stories/render-del-terreno-y-camara/historia-023b-2-caminos-en-el-sombreador.md) | Visual | Hecha | 0017 | P-T, P-S |
| 023d | [Campo con el contorno de las piezas](../stories/render-del-terreno-y-camara/historia-023d-campo-con-el-contorno-de-las-piezas.md) | Lógica | Bloqueada (052b) | 0017 | P-V |
| 023b-3 | [El color del camino según el sustrato](../stories/render-del-terreno-y-camara/historia-023b-3-color-del-camino-segun-el-sustrato.md) | Visual | Borrador | 0017 | — |
| 023c | [Los caminos de la partida en el valle](../stories/render-del-terreno-y-camara/historia-023c-caminos-de-la-partida-en-el-valle.md) | Visual | Hecha | 0017, 0010 | P-S (concedido, D128) |
| 023c-2 | [Medida de las teselas de camino](../stories/render-del-terreno-y-camara/historia-023c-2-medida-de-las-teselas-de-camino.md) | Integración | Hecha | 0017 | P-S (concedido, D128) |
| 024 | Puente de la lámina del solver de GPU al render | Integración | Hecha | 0010, 0001 | P-G |
| 025 | Datos del agua dibujada | Datos | Hecha | 0007, 0029, 0010 | P-D |
| 026 | Superficie del agua: malla y sombreador | Visual | Hecha | 0010, 0017, 0001 | P-W, P-S |
| 027 | Media celda del terreno dibujado, en el sombreador (antes que la 019a) | Visual | Hecha | 0017 | P-T |
| 028a | Colores por sustrato: paleta y puerto | Lógica | Hecha | 0017, 0010 | — |
| 028b | Colores por sustrato: pintar el terreno (índice de 028b-1 y 028b-2) | Visual | Partida | 0017 | P-T, P-S |
| 028b-1 | Colores por sustrato: puerto, rejilla y adaptador | Integración | Hecha | 0017 | P-T |
| 028b-2 | Colores por sustrato, en el valle (antes que la 020) | Visual | Hecha | 0017 | P-T, P-S |
| 029 | `ViewMirror` tolera capas que no replica | Lógica | Hecha | 0010, 0011 | — |
| 030 | Subida del terreno sin asignaciones (antes que la 019a) | Integración | Hecha | 0017 | P-T |

«Estado: Lista» no significa lanzable: cada historia dice sus dependencias.

**Archivos compartidos, en serie**: `CameraRig.cs`: 008 → 012 → 014 → 011 · `BaseGameContent.cs` (lo crea montaje 004): 006a, 006b, 015a, 015b, 025 · `ValleyView.cs`: 019a → 019b-3, y después 019c, 028b-2, 020, 023b, 023c y 026 en serie · `Terrain3DView.cs`: 027, 019b-4, 028b-1 y 023b en serie · `terrain_surface.gdshader`: 027 → 028b-2 → 023b · `terrain_view.jsonc`, su esquema y su código en `Content`: 019c, 022, 023a y 028a en serie.

**Con la raíz de composición** (ADR-0029, `production/stories/montaje/`): 006a, 006b, 015a y 015b dependen de montaje 004; el valle real de la 019a usa montaje 010a y 013; el registro del publicador de la 021, el agua montada en `GameSession` (sin historia todavía).

Fuera de esta tanda: selección y fichas (reglas 11–14), seguir entidades y modo adaptativo, ayuda de controles, avisos de mods, fantasma y capas. El dibujo de los caminos construidos entró el 2026-12-14 (D116: 022 y 023) y el de la superficie del agua, el 2026-12-15 (024 a 026). Sin historia: la pasada de arte del agua (olas, reflejo, flujo, turbidez y noche).

## Dependencias
- Rejilla del terreno y generación del mapa (para tener un valle real; antes puede dibujarse una rejilla de prueba), publicacion-a-la-vista (001 y 011). Terrain3D es una dependencia de terceros: la historia que la añada pide permiso antes.

## Definición de hecho de la épica
- Todas las historias cerradas con /story-done.
- Casos de `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` verificados (test o captura) y capturas revisadas por el usuario.
