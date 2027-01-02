# Épica: Herramientas de trazado (bases de la interfaz y muros)
> **Capa**: Presentación · **Estado**: Lista · **Historias**: 40 ejecutables (10 hechas, 22 listas, 8 bloqueadas) y 10 partidas que no cuentan (013, 015, 015b, 017, 018, 018a, 018b, 021, 021b, 027), además de la 014, partida y hecha por sus dos partes; recontadas el 2026-12-17; 013b pasa a bloqueada el 2026-12-18 (espera a montaje 019a-2)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada) · **Pruebas**: `pruebas.md` del mismo subsistema · **Módulo**: `TheGrass.Presentation` (lógica), `TheGrass.Game` (pantalla) y, para las bases, unas piezas de `TheGrass.Simulation`
> **Manifiesto de control**: 2026-12-12b · Creada el 2026-12-14 sin usuario delante. `[PREGUNTA: aplicada la recomendada: épica propia y no un apartado de terraformación, porque es otra capa y otro ensamblado]`
> **Prioridad (D114, 2026-12-14)**: primero las bases de la interfaz (historias 007 a 025), para probar caminos y muros en el juego.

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
Las rutas van en `production/stories/herramientas-de-trazado/`. Permisos: **P-T** carpetas `src/Presentation/Tools/` y `tests/Presentation.Tests/Tools/`, **concedido** el 2026-12-14 (D113). **P-G** carpeta `src/Game/Tools/`, **concedido** el 2026-12-14 (D115). Las que tocan `ValleyView.cs` usan además P-S (`src/Game/Valley/`), **concedido** el 2026-12-17 (D128).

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
| 013a ★ | [La red publicada: tipo y publicador](../stories/herramientas-de-trazado/historia-013a-red-publicada-tipo-y-publicador.md) | Simulation | Integración | Hecha | — |
| 013b ★ | [El publicador de la red, en la raíz](../stories/herramientas-de-trazado/historia-013b-red-publicada-en-la-raiz.md) | Simulation | Integración | Hecha | 013a (Hecha), montaje 019a-2 |
| 014 ★ | [Columna de la región de la herramienta](../stories/herramientas-de-trazado/historia-014-columna-de-la-region-de-la-herramienta.md) | Simulation | Integración | Hecha | — |
| 014a | [La región llega a los publicadores, también en pausa](../stories/herramientas-de-trazado/historia-014a-la-region-llega-al-publicador.md) | Simulation | Integración | Hecha | — |
| 014b | [Columna por trozo de la región](../stories/herramientas-de-trazado/historia-014b-columna-por-trozo-de-la-region.md) | Simulation | Integración | Hecha | 014a (hecha) |
| 015 | [Captura del mundo para un plano de caminos](../stories/herramientas-de-trazado/historia-015-captura-del-mundo-para-un-plano-de-caminos.md) | Simulation + Presentation | Integración | Partida | en 015a y 015b |
| 022 ★ | [Ocupación y bloqueo por canal de la región, publicados](../stories/herramientas-de-trazado/historia-022-ocupacion-y-bloqueo-por-canal-publicados.md) | Simulation | Integración | Hecha | 014b |
| 023 ★ | [Órdenes, muros y acopios para la tasación: tipo y publicador](../stories/herramientas-de-trazado/historia-023-ordenes-muros-y-acopios-publicados.md) | Simulation | Integración | Hecha | — |
| 024 ★ | [El publicador de encargos, muros y acopios, en la raíz](../stories/herramientas-de-trazado/historia-024-publicador-de-encargos-en-la-raiz.md) | Simulation | Integración | Hecha | 023, montaje 020b |
| 015a ★ | [Lectores de la captura: red y terreno](../stories/herramientas-de-trazado/historia-015a-lectores-de-la-captura-red-y-terreno.md) | Simulation | Integración | Hecha | 013a, 014b, 022, 023 (todas Hechas) |
| 015b | [Montar la captura y poner precio al plano](../stories/herramientas-de-trazado/historia-015b-montar-la-captura-y-poner-precio.md) | Simulation + Presentation | Integración | Partida | en 015b-1, 015b-2 y 015b-3 |
| 015b-1 ★ | [La tasación lee encargos y acopios por un puerto](../stories/herramientas-de-trazado/historia-015b-1-la-tasacion-lee-encargos-y-acopios-por-puerto.md) | Simulation | Integración | Hecha | — |
| 015b-2 ★ | [El lector de tierras de la captura](../stories/herramientas-de-trazado/historia-015b-2-lector-de-tierras-de-la-captura.md) | Simulation | Integración | Hecha | 015a, 015b-1 (023 Hecha) |
| 015b-3 ★ | [Montar la captura desde la réplica](../stories/herramientas-de-trazado/historia-015b-3-montar-la-captura-desde-la-replica.md) | Presentation | Integración | Hecha | 015b-2, 022, render 029 |
| 016 ★ | [Confirmar un plano de caminos](../stories/herramientas-de-trazado/historia-016-confirmar-un-plano-de-caminos.md) | Presentation | Lógica | Hecha | 009, 011, 015b-3 |
| 025 ★ | [Montaje de reglas y evaluador de caminos](../stories/herramientas-de-trazado/historia-025-montaje-de-reglas-y-evaluador-de-caminos.md) | Presentation + Game | Integración | Hecha | 015b-3, 016, montaje 019a-2 |
| 017 | [Selector y panel de herramientas](../stories/herramientas-de-trazado/historia-017-selector-y-panel-de-herramientas.md) | Game | UI | Partida | en 017a y 017b |
| 017p ★ | [Los perfiles de entrada de las herramientas, en datos](../stories/herramientas-de-trazado/historia-017p-perfiles-de-herramienta-en-datos.md) | Content (datos) | Datos | Hecha | 019b-1 (Hecha) |
| 017a ★ | [Selector de herramientas](../stories/herramientas-de-trazado/historia-017a-selector-de-herramientas.md) | Game | UI | Hecha | 010; render 018 (Hecha), 019a (Implementada); en serie con render 019b |
| 017b ★ | [Panel de la herramienta, con sus textos](../stories/herramientas-de-trazado/historia-017b-panel-de-la-herramienta.md) | Game | UI | Hecha | 011, 012, 017a |
| 018 | [Trazar y confirmar un camino en el valle](../stories/herramientas-de-trazado/historia-018-trazar-y-confirmar-un-camino-en-el-valle.md) | Game | UI | Partida | en 018a y 018b |
| 018a | [Trazar y dibujar el plano de un camino](../stories/herramientas-de-trazado/historia-018a-dibujar-el-plano-de-un-camino.md) | Game | UI | Partida | en 018a-1 y 018a-2 |
| 018a-1 ★ | [Trazar el plano en el valle](../stories/herramientas-de-trazado/historia-018a-1-trazar-el-plano-en-el-valle.md) | Game | UI | Hecha | 017b, render 019b; arreglos 028–031 |
| 018a-2a | [Modelo de marcas del plano (clase y texto de cada parte, sin Godot)](../stories/herramientas-de-trazado/historia-018a-2a-modelo-de-marcas-del-plano.md) | Presentation | Lógica | Hecha | 018a-1 |
| 018a-2 ★ | [La validez del plano, a la vista](../stories/herramientas-de-trazado/historia-018a-2-validez-del-plano-a-la-vista.md) | Game | UI | Hecha | 018a-1, 018a-2a |
| 018b | [Confirmar en el valle y seguir la orden](../stories/herramientas-de-trazado/historia-018b-confirmar-y-seguir-la-orden.md) | Game | UI | Partida | en 018b-1 y 018b-2 |
| 018b-1 ★ | [La consulta del plano, en vivo en el valle](../stories/herramientas-de-trazado/historia-018b-1-consulta-en-vivo-en-el-valle.md) | Game | UI | Partida | en 018b-1a y 018b-1b |
| 018b-1a | [Conversión del resultado de la consulta y réplica sin copias dobles](../stories/herramientas-de-trazado/historia-018b-1a-conversion-y-replica.md) | Presentation | Lógica | Hecha | 017b, 031, 035 |
| 018b-1b | [La sesión de la herramienta en el valle (consulta en vivo)](../stories/herramientas-de-trazado/historia-018b-1b-sesion-de-la-herramienta-en-el-valle.md) | Game | UI | Hecha | 013b, 018a-2, 024, 025, render 029; 018b-1a |
| 037 | [Una parte con aviso y con ajuste muestra el aviso](../stories/herramientas-de-trazado/historia-037-clase-de-una-parte-con-aviso-y-ajuste.md) | Simulation + Presentation | Lógica | Bloqueada (contar archivos) | 018b-1a |
| 028 | [La región de la réplica no pierde trozos de versión vieja](../stories/herramientas-de-trazado/historia-028-region-de-la-replica-no-pierde-trozos-de-version-vieja.md) | Presentation | Lógica | Hecha | 015b-3, render 029 (hechas) |
| 029 | [La réplica olvida lo que el publicador ya olvidó](../stories/herramientas-de-trazado/historia-029-la-replica-olvida-lo-que-el-publicador-olvido.md) | Simulation + Presentation | Integración | Hecha | 028 |
| 030 | [Tope de rellenos de la columna y margen de la región, en datos](../stories/herramientas-de-trazado/historia-030-tope-de-la-columna-y-margen-de-la-region-en-datos.md) | Base | Datos | Hecha | — |
| 031 | [Topes de la captura y Build sin excepciones](../stories/herramientas-de-trazado/historia-031-topes-de-la-captura-y-build-sin-excepciones.md) | Simulation + Presentation | Integración | Hecha | 028, 029, 030 |
| 032 | [Reevaluar el plano solo si cambia la captura](../stories/herramientas-de-trazado/historia-032-reevaluar-el-plano-solo-si-cambia-la-captura.md) | Presentation | Lógica | Hecha | 031 |
| 033 | [Limpieza de los lectores de la captura](../stories/herramientas-de-trazado/historia-033-limpieza-de-los-lectores-de-la-captura.md) | Presentation + Simulation | Lógica | Hecha | 032 |
| 034 | [Las dos claves de la región, obligatorias en el registro](../stories/herramientas-de-trazado/historia-034-claves-de-la-region-obligatorias-en-el-registro.md) | Base | Lógica | Hecha | 030, 031 (hechas) |
| 035 | [Cruces de la réplica y la captura (tres correcciones y sus tests)](../stories/herramientas-de-trazado/historia-035-cruces-de-la-replica-y-la-captura.md) | Presentation | Lógica | Hecha | 028–033 (en main) |
| 036 | [Eje degenerado en la lectura de la captura](../stories/herramientas-de-trazado/historia-036-eje-degenerado-en-la-lectura-de-la-captura.md) | Simulation | Lógica | Hecha | 033 |
| 038 | [Las piezas de un plano de caminos (tramos, quiebros y uniones)](../stories/herramientas-de-trazado/historia-038-piezas-de-un-plano-de-caminos.md) | Simulation | Lógica | Hecha | — (en serie con 039 por `RoadPlanEvaluator.cs`) |
| 039 | [Los quiebros del modo recto se redondean con el radio mínimo](../stories/herramientas-de-trazado/historia-039-quiebros-redondeados-con-el-radio-minimo.md) | Simulation + Presentation | Lógica | Hecha | — |
| 040 | [El plano se dibuja con las piezas de la simulación](../stories/herramientas-de-trazado/historia-040-el-plano-se-dibuja-con-las-piezas.md) | Presentation + Game | UI | Hecha | 038, 039 |
| 041 | [La parte ajustada se ve con su forma original y su motivo](../stories/herramientas-de-trazado/historia-041-la-parte-ajustada-a-la-vista.md) | Presentation + Game | UI | Hecha | 039, 040 |
| 041b | [La silueta discontinua de la parte ajustada](../stories/herramientas-de-trazado/historia-041b-la-silueta-de-la-parte-ajustada.md) | Presentation | UI | Hecha | 041 |
| 041c | [El texto del radio mínimo](../stories/herramientas-de-trazado/historia-041c-texto-del-radio-minimo.md) | Presentation | Datos | Hecha | — |
| 048b | [El modo curva en el panel y junto al cursor](../stories/herramientas-de-trazado/historia-048b-el-modo-curva-en-el-panel-y-el-cursor.md) | Presentation | UI | Hecha | 048 |
| 048b2 | [Los botones de modo, aparte](../stories/herramientas-de-trazado/historia-048b2-los-botones-de-modo-aparte.md) | Presentation | UI | Hecha | 048b |
| 154 | [El plano de caminos sigue al suelo cuando cambia](../stories/herramientas-de-trazado/historia-154-el-plano-de-caminos-sigue-al-suelo.md) | Presentation | Lógica | Lista | 088d3b2 |
| 051b | [Los quiebros rectos de un trazo con arcos se redondean](../stories/herramientas-de-trazado/historia-051b-los-quiebros-de-un-trazo-con-arcos.md) | Presentation | Lógica | Hecha | 051 |
| 051c | [El fantasma dibuja el arco](../stories/herramientas-de-trazado/historia-051c-el-fantasma-dibuja-el-arco.md) | Presentation | Lógica | Hecha | 051 |
| 110 | [El plano de caminos admite trazos de pasarela](../stories/herramientas-de-trazado/historia-110-el-plano-admite-trazos-de-pasarela.md) | Presentation | Lógica | Hecha | caminos 029d-1 |
| 110b | [La altura por defecto y el suelo de la pasarela](../stories/herramientas-de-trazado/historia-110b-la-altura-por-defecto-y-el-suelo-de-la-pasarela.md) | Presentation | Lógica | Hecha | 110 |
| 111 | [Trazar una pasarela en el valle](../stories/herramientas-de-trazado/historia-111-trazar-una-pasarela-en-el-valle.md) | Presentation | UI | Hecha | 110 |
| 155 | [La pasarela se ve en 3D antes de confirmar](../stories/herramientas-de-trazado/historia-155-la-pasarela-en-3d-antes-de-confirmar.md) | Presentation | Visual | Lista | 111 |
| 156 | [Elegir la altura de cada extremo de la pasarela](../stories/herramientas-de-trazado/historia-156-la-altura-de-cada-extremo-de-la-pasarela.md) | Presentation | UI | Lista | 111 |
| 157 | [Demoler un muro al instante desde el valle](../stories/herramientas-de-trazado/historia-157-demoler-un-muro-al-instante.md) | Presentation | Integración | Hecha | 088d4b |
| 157-2 | [Demoler un muro: la tecla y el envío](../stories/herramientas-de-trazado/historia-157-2-demoler-un-muro-en-la-herramienta.md) | Presentation | UI | Hecha | 157 |
| 157-3 | [Demoler un muro: el diálogo](../stories/herramientas-de-trazado/historia-157-3-confirmar-la-demolicion-de-un-muro.md) | Presentation | UI | Hecha | 157-2 |
| 157-4 | [Demoler un muro: se ve marcado](../stories/herramientas-de-trazado/historia-157-4-ver-el-muro-marcado.md) | Presentation | Integración | Hecha | 157-3 |
| 158 | [Botones en el panel para las medidas](../stories/herramientas-de-trazado/historia-158-botones-de-medidas-en-el-panel.md) | Presentation | UI | Lista | — |
| 159 | [Elegir el ancho de caminos y pasarelas](../stories/herramientas-de-trazado/historia-159-elegir-el-ancho-de-caminos-y-pasarelas.md) | Presentation | UI | Bloqueada (158) | 158 |
| 160 | [Los muros enganchan (imán)](../stories/herramientas-de-trazado/historia-160-el-iman-de-los-muros.md) | Presentation | Integración | Lista | 088d4 |
| 161 | [Apuntar al muro y ver el rótulo](../stories/herramientas-de-trazado/historia-161-apuntar-al-muro-y-ver-el-rotulo.md) | Presentation | UI | Hecha | 157-4 |
| 162 | [El rótulo de la marca no queda bajo el panel](../stories/herramientas-de-trazado/historia-162-el-rotulo-de-la-marca-no-queda-bajo-el-panel.md) | Presentation | UI | Lista | 161 |
| 162-2 | [El rótulo en caminos y acequias](../stories/herramientas-de-trazado/historia-162-2-el-rotulo-en-caminos-y-acequias.md) | Presentation | UI | Lista | 162 |
| 163 | [Los botones del panel no se mueven](../stories/herramientas-de-trazado/historia-163-los-botones-del-panel-no-se-mueven.md) | Game | UI | Lista | — |
| 112 | [Las horas de preparar acopios no frenan la confirmación de un camino](../stories/herramientas-de-trazado/historia-112-las-horas-de-preparar-acopios-no-frenan-la-confirmacion-de-un-camino.md) | Simulation | Lógica | Hecha | 079b |
| 114 | [Cruzar un camino con la obra sin empezar lo parte y se construye](../stories/herramientas-de-trazado/historia-114-cruzar-un-camino-con-la-obra-sin-terminar.md) | Simulation | Lógica | Hecha | — |
| 115 | [La vista previa cuenta los caminos en cola](../stories/herramientas-de-trazado/historia-115-la-vista-previa-cuenta-los-caminos-en-cola.md) | Presentation | Lógica | Partida | en 115a y 115b |
| 115a | [Los lectores cuentan los caminos en cola](../stories/herramientas-de-trazado/historia-115a-los-lectores-cuentan-los-caminos-en-cola.md) | Simulation | Lógica | Lista | 114, 119 |
| 115b | [La herramienta cuenta los planos en cola](../stories/herramientas-de-trazado/historia-115b-la-herramienta-cuenta-los-caminos-en-cola.md) | Presentation | Lógica | Bloqueada (115a) | 115a |
| 116 | [El rechazo no culpa siempre al terreno](../stories/herramientas-de-trazado/historia-116-el-rechazo-no-culpa-siempre-al-terreno.md) | Presentation | Datos | Hecha | — |
| 117 | [La zanja en cola se ve en el mundo](../stories/herramientas-de-trazado/historia-117-la-zanja-en-cola-se-ve-en-el-mundo.md) | Presentation | Visual | Hecha | 018b-2b-3 |
| 118 | [Cruzar un camino con la obra empezada](../stories/herramientas-de-trazado/historia-118-cruzar-un-camino-con-la-obra-empezada.md) | Simulation | Integración | Bloqueada (114, terraformación 014b-4) | 114 |
| 119 | [Un ancla a un tramo partido vale para su parte](../stories/herramientas-de-trazado/historia-119-un-ancla-a-un-tramo-partido-vale-para-su-parte.md) | Simulation | Lógica | Hecha | — |
| 120 | [Un tramo no nace construido con la tierra de otro sin mover](../stories/herramientas-de-trazado/historia-120-un-tramo-no-nace-construido-con-la-tierra-de-otro-sin-mover.md) | Simulation | Lógica | Lista | 114 |
| 121 | [Unirse a un nodo con la obra sin terminar se construye en cualquier punto de la rejilla](../stories/herramientas-de-trazado/historia-121-unirse-a-un-nodo-con-la-obra-sin-terminar.md) | Simulation | Lógica | Hecha | 114 |
| 122 | [Mover un nodo con la obra sin empezar replanifica su encargo](../stories/herramientas-de-trazado/historia-122-mover-un-nodo-con-la-obra-sin-empezar.md) | Simulation | Lógica | Hecha | 114 |
| 123 | [Quitar un tramo no deja a su vecino sin taludes](../stories/herramientas-de-trazado/historia-123-quitar-un-tramo-no-deja-a-su-vecino-sin-taludes.md) | Simulation | Lógica | Hecha | 114 |
| 124 | [El nudo queda en el plano de su plataforma para todos sus tramos](../stories/herramientas-de-trazado/historia-124-el-nudo-queda-en-el-plano-de-su-plataforma.md) | Simulation | Lógica | Hecha | 121, 122 |
| 125 | [Quitar un ramal deja a los demás del nudo con sus propias cotas](../stories/herramientas-de-trazado/historia-125-quitar-un-ramal-deja-a-los-demas-con-sus-cotas.md) | Simulation | Lógica | Hecha | 124 |
| 126 | [Mover un ramal no choca con la plataforma que se va a rehacer](../stories/herramientas-de-trazado/historia-126-mover-un-ramal-no-choca-con-la-plataforma-que-se-va-a-rehacer.md) | Simulation | Lógica | Hecha | 128 |
| 127 | [Dos nudos cercanos son uno también para los encargos](../stories/herramientas-de-trazado/historia-127-dos-nudos-cercanos-son-uno-tambien-para-los-encargos.md) | Simulation | Lógica | Hecha | 125 |
| 128 | [Los taludes de la plataforma son del nudo](../stories/herramientas-de-trazado/historia-128-los-taludes-de-la-plataforma-son-del-nudo.md) | Simulation | Lógica | Hecha | 127 |
| 129 | [Los vecinos de un camino nuevo toman la rampa de su plataforma](../stories/herramientas-de-trazado/historia-129-los-vecinos-de-un-camino-nuevo-toman-su-rampa.md) | Simulation | Lógica | Hecha | 127, 128 |
| 130 | [Un ramal más corto que la plataforma sigue siendo un camino al rehacer su nudo](../stories/herramientas-de-trazado/historia-130-un-ramal-corto-sigue-siendo-un-camino.md) | Simulation | Lógica | Hecha | 126 |
| 042 | [Los parámetros del imán y de las guías, en datos](../stories/herramientas-de-trazado/historia-042-parametros-del-trazado-en-datos.md) | Content (datos) | Datos | Hecha | — |
| 043 | [El imán: punto resuelto y anclas a nodos y tramos](../stories/herramientas-de-trazado/historia-043-iman-punto-resuelto-y-anclas.md) | Presentation | Lógica | Hecha | 042, 050 |
| 044 | [El anuncio antes del clic](../stories/herramientas-de-trazado/historia-044-anuncio-antes-del-clic.md) | Presentation | Lógica | Hecha | 043 |
| 045 | [El imán en el valle: anillo del radio real, anuncio y Alt](../stories/herramientas-de-trazado/historia-045-iman-en-el-valle.md) | Game | UI | Hecha | 040, 043, 044 |
| 046 | [El camino fantasma hasta el cursor, con sus uniones con lo construido](../stories/herramientas-de-trazado/historia-046-fantasma-hasta-el-cursor-y-uniones-con-lo-construido.md) | Presentation + Game | UI | Hecha | 038, 040, 043, 045 |
| 046b | [El camino fantasma en el valle](../stories/herramientas-de-trazado/historia-046b-el-fantasma-en-el-valle.md) | Presentation + Game | UI | Hecha | 045, 046 |
| 076 | [El coste del camino fantasma cabe en el presupuesto](../stories/herramientas-de-trazado/historia-076-el-coste-del-camino-fantasma-cabe-en-el-presupuesto.md) | Presentation | Lógica | Bloqueada (056) | 046, 056, 079 |
| 077 | [Dónde van los nodos de un trazo con curvas](../stories/herramientas-de-trazado/historia-077-los-nodos-de-un-trazo-con-curvas.md) | Simulation | Lógica | Hecha | 039 |
| 078 | [La red admite nodos de curva](../stories/herramientas-de-trazado/historia-078-la-red-admite-nodos-de-curva.md) | Simulation | Integración | Hecha | 077 |
| 079b | [El contacto en el nodo de curva junto a un cruce no es solape](../stories/herramientas-de-trazado/historia-079b-el-contacto-en-el-nodo-de-curva-junto-a-un-cruce-no-es-solape.md) | Simulation | Lógica | Hecha | 078 |
| 079b-3 | [La rama de una unión sigue más allá de su primer arco](../stories/herramientas-de-trazado/historia-079b-3-la-rama-de-una-union-sigue-mas-alla-de-su-primer-arco.md) | Simulation | Lógica | Hecha | — |
| 079b-4 | [El cruce se dibuja hasta un cabo suelto más corto que su corte](../stories/herramientas-de-trazado/historia-079b-4-el-cruce-se-dibuja-hasta-un-cabo-suelto-corto.md) | Simulation | Lógica | Hecha | 079b |
| 079b-5 | [El trozo que sale de una unión no se reutiliza](../stories/herramientas-de-trazado/historia-079b-5-el-trozo-que-sale-de-una-union-no-se-reutiliza.md) | Simulation | Lógica | Hecha | 079b |
| 079b-6 | [La plataforma es el contorno de todos los cabos sueltos juntos](../stories/herramientas-de-trazado/historia-079b-6-la-plataforma-es-el-contorno-de-todos-los-cabos.md) | Simulation | Lógica | Hecha | 079b-4 |
| 079 | [El plano manda un tramo por cada par de nodos](../stories/herramientas-de-trazado/historia-079-el-plano-manda-un-tramo-por-cada-par-de-nodos.md) | Presentation | Lógica | Hecha | 041, 077, 078, 079b-5 |
| 079c | [Las filas de tramos no dependen del orden](../stories/herramientas-de-trazado/historia-079c-las-filas-de-tramos-no-dependen-del-orden.md) | Simulation | Lógica | Hecha | 079 |
| 080 | [Borrar una curva de nodo único](../stories/herramientas-de-trazado/historia-080-borrar-una-curva-de-nodo-unico.md) | Simulation | Lógica | Borrador (bloqueada) | 079 |
| 081 | [Confirmar con Intro o segundo clic, y deshacer con el derecho](../stories/herramientas-de-trazado/historia-081-confirmar-con-intro-y-segundo-clic-y-deshacer-con-el-derecho.md) | Presentation + Game | UI | Partida | en 081a y 081b |
| 081a | [Intro y el segundo clic confirman](../stories/herramientas-de-trazado/historia-081a-intro-y-segundo-clic-confirman.md) | Presentation + Game | UI | Hecha | 018b-2a |
| 081b | [Volver con Esc y clic derecho en el valle](../stories/herramientas-de-trazado/historia-081b-volver-con-esc-y-clic-derecho-en-el-valle.md) | Presentation + Game | UI | Hecha | 081a |
| 082 | [Los planos que se cierran o se cruzan se dibujan enteros](../stories/herramientas-de-trazado/historia-082-los-planos-que-se-cruzan-se-dibujan-enteros.md) | Presentation | Lógica | Hecha | 040 |
| 083 | [Unir de lado justo donde empieza una curva cerrada](../stories/herramientas-de-trazado/historia-083-unir-de-lado-donde-empieza-una-curva.md) | Simulation | Lógica | Lista | 078 y r863 (integradas); en serie con 056 |
| 084 | [El clic suave junto a un quiebro sin sitio](../stories/herramientas-de-trazado/historia-084-el-clic-suave-junto-a-un-quiebro-sin-sitio.md) | Simulation | Lógica | Hecha | caminos 079b |
| 085 | [La vista va al problema al confirmar en rojo](../stories/herramientas-de-trazado/historia-085-llevar-la-vista-al-problema.md) | Presentation | UI | Hecha | 081a |
| 086 | [Puerto del plano de terreno](../stories/herramientas-de-trazado/historia-086-puerto-del-plano-de-terreno.md) | Simulation | Integración | Hecha | — |
| 087a | [La banda de un trazo con ancho](../stories/herramientas-de-trazado/historia-087a-banda-de-un-trazo-con-ancho.md) | Simulation | Lógica | Hecha | — |
| 087 | [Evaluador del plano de la zanja](../stories/herramientas-de-trazado/historia-087-evaluador-del-plano-de-area.md) | Simulation | Lógica | Hecha | 086, 087a |
| 088a | [Datos de la herramienta de terreno](../stories/herramientas-de-trazado/historia-088a-datos-de-la-herramienta-de-terreno.md) | Content | Datos | Hecha | — |
| 088b0 | [Un ajuste de opción es un paso de deshacer](../stories/herramientas-de-trazado/historia-088b0-un-ajuste-de-opcion-es-un-paso-de-deshacer.md) | Presentation | Lógica | Hecha | — |
| 088b | [Controlador de la zanja](../stories/herramientas-de-trazado/historia-088b-controlador-de-la-herramienta-de-terreno.md) | Presentation | Lógica | Hecha | 086, 087, 088a, 088b0 |
| 088b3 | [Textos de los motivos y lo que se dibuja de la zanja](../stories/herramientas-de-trazado/historia-088b3-textos-de-los-motivos-del-terreno.md) | Presentation | Lógica | Hecha | 086, 087, 087a |
| 088b2 | [Quién manda en el panel](../stories/herramientas-de-trazado/historia-088b2-quien-manda-en-el-panel.md) | Presentation | Lógica | Hecha | — |
| 088c | [Trazar una zanja en el valle](../stories/herramientas-de-trazado/historia-088c-excavar-y-rellenar-en-el-valle.md) | Game | Visual | Hecha | 088b, 088b2, 088b3, render 020a |
| 088e | [Cancelar el último encargo de terreno, la lógica](../stories/herramientas-de-trazado/historia-088e-cancelar-la-ultima-zanja.md) | Presentation | Lógica | Hecha | 088b, 088c |
| 088e2 | [Botón de cancelar y costes legibles](../stories/herramientas-de-trazado/historia-088e2-boton-cancelar-y-costes-legibles.md) | Presentation | Lógica | Hecha | 088e |
| 094 | [Sin herramienta abierta no se ve el plano de caminos](../stories/herramientas-de-trazado/historia-094-sin-herramienta-no-se-ve-el-plano-de-caminos.md) | Presentation | Lógica | Hecha | — |
| 095 | [El plano de caminos pendiente se ve tenue](../stories/herramientas-de-trazado/historia-095-el-plano-de-caminos-pendiente-se-ve-tenue.md) | Presentation | Lógica | Hecha | 094 |
| 096 | [La zanja pendiente se ve tenue](../stories/herramientas-de-trazado/historia-096-la-zanja-pendiente-se-ve-tenue.md) | Presentation | Lógica | Hecha | 095 |
| 097 | [Partir el nodo de terreno y la vista del valle](../stories/herramientas-de-trazado/historia-097-partir-el-nodo-de-terreno-y-la-vista-del-valle.md) | Presentation | Visual | Hecha | 088c |
| 089a | [Evaluador del relleno por área](../stories/herramientas-de-trazado/historia-089a-evaluador-del-relleno-por-area.md) | Simulation | Lógica | Hecha | 087 |
| 089b0 | [Un área cruzada se parte en piezas simples](../stories/herramientas-de-trazado/historia-089b0-un-area-cruzada-se-parte-en-piezas-simples.md) | Simulation | Lógica | Hecha | — |
| 089b1 | [Cada trazo de terreno sabe con qué se dibujó, y la cota del relleno](../stories/herramientas-de-trazado/historia-089b1-cada-trazo-de-terreno-sabe-con-que-se-dibujo.md) | Presentation | Lógica | Hecha | 089b0 |
| 089b2 | [El relleno se evalúa y se confirma](../stories/herramientas-de-trazado/historia-089b2-el-relleno-se-evalua-y-se-confirma.md) | Presentation | Lógica | Hecha | 089a, 089b1 |
| 089b3 | [El área a rellenar se dibuja con la forma trazada](../stories/herramientas-de-trazado/historia-089b3-el-area-a-rellenar-se-dibuja.md) | Presentation | Lógica | Hecha | 089b0, 089b1, 089b2 |
| 089b | [Rellenar un área en el valle](../stories/herramientas-de-trazado/historia-089b-rellenar-un-area-en-el-valle.md) | Game | Visual | Hecha | 097, 089b3 |
| 088d0 | [Un muro sin altura no se construye](../stories/herramientas-de-trazado/historia-088d0-un-muro-sin-altura-no-se-construye.md) | Simulation | Lógica | Hecha | 087 |
| 088d | [Muro libre para embalsar](../stories/herramientas-de-trazado/historia-088d-muro-libre-para-embalsar.md) | Simulation + Presentation + Game | Lógica | Hecha | 088a, 087, 088c, 088d0, 097, 098, 100b |
| 088d2 | [La subherramienta Muro arma, evalúa y confirma la presa](../stories/herramientas-de-trazado/historia-088d2-muro-libre-en-la-herramienta.md) | Presentation | Lógica | Hecha | 088d, 100b |
| 088d2b | [La altura del muro viaja con su plano](../stories/herramientas-de-trazado/historia-088d2b-la-altura-del-muro-viaja-con-su-plano.md) | Presentation | Lógica | Hecha | 088d2 |
| 088d3 | [La presa se entiende antes de confirmarla](../stories/herramientas-de-trazado/historia-088d3-muro-libre-en-el-valle.md) | Game | UI | Partida | 088d2, 097 |
| 088d3a | [El perfil de la presa y sus teclas](../stories/herramientas-de-trazado/historia-088d3a-el-perfil-de-la-presa-y-sus-teclas.md) | Presentation | Lógica | Hecha | 088d2 |
| 088d3b | [La presa se entiende antes de confirmarla](../stories/herramientas-de-trazado/historia-088d3b-muro-libre-en-el-valle.md) | Game | UI | Partida | 088d3a |
| 088d3b1 | [El alzado de la presa, montado](../stories/herramientas-de-trazado/historia-088d3b1-el-alzado-de-la-presa-montado.md) | Game | Visual | Hecha | 088d3a |
| 088d3b2 | [El botón Muro se enciende](../stories/herramientas-de-trazado/historia-088d3b2-el-boton-muro-se-enciende.md) | Game + Presentation | UI | Hecha | 088d3b1 |
| 088d3b3 | [Ctrl+Mayús+Z cancela el encargo de terreno](../stories/herramientas-de-trazado/historia-088d3b3-ctrl-mayus-z-cancela-el-encargo-de-terreno.md) | Presentation | Integración | Hecha | 088d3b1 |
| 088d3b4 | [Las combinaciones con Ctrl van por letra](../stories/herramientas-de-trazado/historia-088d3b4-las-combinaciones-con-ctrl-van-por-letra.md) | Presentation | Lógica | Hecha | 088d3b3 |
| 088d4 | [Los muros levantados, leídos de la publicación](../stories/herramientas-de-trazado/historia-088d4-el-muro-levantado-se-ve.md) | Presentation | Lógica | Hecha | 050c |
| 088d4b | [El muro levantado se dibuja](../stories/herramientas-de-trazado/historia-088d4b-el-muro-levantado-se-dibuja.md) | Presentation | Visual | Hecha | 088d3b2, 088d4 |
| 098 | [La zanja sin confirmar se dibuja sobre la línea](../stories/herramientas-de-trazado/historia-098-la-zanja-sin-confirmar-se-dibuja-sobre-la-linea.md) | Presentation | Lógica | Hecha | 088c |
| 099 | [Cada trazo lleva su ancho y su profundidad](../stories/herramientas-de-trazado/historia-099-cada-trazo-del-plano-de-terreno-lleva-su-ancho-y-su-profundidad.md) | Simulation + Presentation | Lógica | Hecha | 098 |
| 100 | [El cambio de ancho solo afecta a lo nuevo](../stories/herramientas-de-trazado/historia-100-cambiar-el-ancho-o-la-profundidad-solo-afecta-a-lo-nuevo.md) | Presentation | Lógica | Hecha | 088c |
| 100b | [La zanja se evalúa con el valor de cada trazo](../stories/herramientas-de-trazado/historia-100b-la-zanja-se-evalua-y-se-dibuja-con-el-valor-de-cada-trazo.md) | Presentation | Lógica | Hecha | 099, 100 |
| 101 | [Las zanjas que se cruzan no se ven más oscuras](../stories/herramientas-de-trazado/historia-101-las-zanjas-que-se-cruzan-no-se-ven-mas-oscuras.md) | Game | Visual | Hecha | 098 |
| 101b | [El relleno del plano sigue el relieve por dentro](../stories/herramientas-de-trazado/historia-101b-el-relleno-del-plano-sigue-el-relieve-por-dentro.md) | Presentation + Game | Lógica | Hecha | 101 |
| 152 | [Los botones de herramientas sin hacer se apagan con motivo](../stories/herramientas-de-trazado/historia-152-los-botones-sin-efecto-se-apagan-con-motivo.md) | Presentation + Game | Lógica | Hecha | — |
| 104 | [Las horas de preparar acopios no frenan la confirmación](../stories/herramientas-de-trazado/historia-104-las-horas-de-preparar-acopios-no-frenan-la-confirmacion.md) | Presentación | Lógica | Hecha | 093b |
| 105 | [Confirmar solo lo que se vio, y región suficiente](../stories/herramientas-de-trazado/historia-105-confirmar-solo-lo-visto.md) | Presentation + Game | Lógica | Hecha | — |
| 106 | [El hilo de la vista previa tiene dueño obligatorio](../stories/herramientas-de-trazado/historia-106-hilo-de-vista-previa-con-dueno.md) | Presentation | Lógica | Hecha | r747, 105 |
| 108 | [Una sola lista de subherramientas](../stories/herramientas-de-trazado/historia-108-una-sola-lista-de-subherramientas.md) | Presentation | Lógica | Hecha | — |
| 109 | [El arnés visual mira la ladera y las clases](../stories/herramientas-de-trazado/historia-109-el-arnes-visual-mira-la-ladera-y-las-clases.md) | Game | Lógica | Lista | — |
| 107 | [El aspecto del plano sale de data](../stories/herramientas-de-trazado/historia-107-el-aspecto-del-plano-sale-de-data.md) | Presentation + Game | Datos | Hecha | — |
| 047 | [Modo curva: tangente y de tres puntos](../stories/herramientas-de-trazado/historia-047-modo-curva-tangente-y-de-tres-puntos.md) | Presentation | Lógica | Partida | en 050 y 051 |
| 048 | [El modo curva en el valle: teclas, panel y arco a la vista](../stories/herramientas-de-trazado/historia-048-modo-curva-en-el-valle.md) | Game | UI | Hecha | 040, 041, 051 |
| 049 | [Guías de alineación (lógica)](../stories/herramientas-de-trazado/historia-049-guias-de-alineacion-logica.md) | Presentation | Lógica | Lista; no prioritaria | 042, 043 |
| 050 | [El plano de la herramienta guarda arcos y anclas, y deshace por clic](../stories/herramientas-de-trazado/historia-050-el-plano-guarda-arcos-y-anclas.md) | Presentation | Lógica | Hecha | — (en serie con 039 por `RoadPlanAssembler.cs`) |
| 051 | [Modo curva: opciones, curva tangente y gesto de tres puntos](../stories/herramientas-de-trazado/historia-051-modo-curva-opciones-y-gesto.md) | Presentation | Lógica | Hecha | 050 |
| 052 | [La red de caminos publicada lleva las piezas de sus uniones](../stories/herramientas-de-trazado/historia-052-la-red-publicada-lleva-las-piezas.md) | Simulation | Lógica | Partida | 038 |
| 052a | [La red de caminos guarda las piezas de sus uniones](../stories/herramientas-de-trazado/historia-052a-la-red-guarda-sus-piezas.md) | Simulation | Lógica | Hecha | 038 |
| 052b | [Publicar las piezas por trozo](../stories/herramientas-de-trazado/historia-052b-publicar-las-piezas-por-trozo.md) | Simulation | Lógica | Lista | 052a |
| 053 | [Las guías en el valle: líneas cortas, icono, candado y teclas](../stories/herramientas-de-trazado/historia-053-guias-en-el-valle.md) | Game | UI | Bloqueada (049, 045); no prioritaria | 045, 049 |
| 054 | [El valor escrito de una guía (J y su campo de texto)](../stories/herramientas-de-trazado/historia-054-valor-escrito-de-una-guia.md) | Game | UI | Bloqueada (053); no prioritaria | 053 |
| 055 | [Enter termina el trazo aunque un botón tenga el foco (M1 de la retro de interfaz)](../stories/herramientas-de-trazado/historia-055-enter-con-un-boton-enfocado.md) | Game | UI | Hecha | — |
| 055b | [Comentarios de Intro con el diálogo abierto](../stories/herramientas-de-trazado/historia-055b-comentarios-de-intro-con-el-dialogo.md) | Game | Datos | Hecha | 055 |
| 056 | [Cálculo incremental de las piezas del plano (M4 de la previa de la 038: 4,5 ms con 18 uniones)](../stories/herramientas-de-trazado/historia-056-calculo-incremental-de-las-piezas.md) | Simulation | Lógica | Lista | 038 |
| 056b | [El coste de las piezas de un arco](../stories/herramientas-de-trazado/historia-056b-el-coste-de-las-piezas-de-un-arco.md) | Simulation | Lógica | Lista | — |
| 057 | [Un trazo que vuelve sobre sí mismo no pierde vértices al construirse (aviso de la 038)](../stories/herramientas-de-trazado/historia-057-trazo-que-vuelve-sobre-si-mismo-en-la-red.md) | Simulation | Lógica | Hecha | 038 |
| 058 | [Los límites del trazo recto se construyen en un solo sitio (TD-527, M2 de la previa de la 040)](../stories/herramientas-de-trazado/historia-058-limites-del-trazo-recto-en-un-solo-sitio.md) | Presentation + Simulation | Lógica | Hecha | 040 |
| 059 | [La triangulación del plano no produce tirones en trazos largos (m5 de la previa de la 040: 160 ms × 2 por clic en 600 m)](../stories/herramientas-de-trazado/historia-059-triangulacion-del-plano-sin-tirones.md) | Presentation + Game | Lógica | Hecha | 040 |
| 060 | [Partir un tramo conserva su encargo (TD-496, previa de la 057)](../stories/herramientas-de-trazado/historia-060-partir-un-tramo-conserva-su-encargo.md) | Simulation | Lógica | Descartada (TD-496 inalcanzable desde 010b-3, D78) | 057 |
| 061 | [Tres detalles del plano tras la 057: rampa, separación y rama en arco (m2, m3, TD-478)](../stories/herramientas-de-trazado/historia-061-detalles-del-plano-tras-la-057.md) | Simulation | Lógica | Hecha | 057, 066, 065a (en paralelo con la 065b) |
| 070 | [Una rama en arco sale de su nodo por la tangente (TD-478)](../stories/herramientas-de-trazado/historia-070-una-rama-en-arco-sale-por-la-tangente.md) | Simulation | Lógica | Hecha | 061 |
| 071 | [El coste del plano no cuenta dos veces el área de los cruces (TD-493)](../stories/herramientas-de-trazado/historia-071-el-coste-del-plano-no-cuenta-dos-veces.md) | Simulation | Lógica | Hecha | 061 |
| 072 | [La rampa de unión respeta la pendiente máxima del tipo (TD-494)](../stories/herramientas-de-trazado/historia-072-la-rampa-de-union-respeta-la-pendiente-maxima.md) | Simulation + Presentation | Lógica | Hecha | 061 |
| 073 | [La rampa de unión se mide también en los bordes del camino (m1 de la previa de la 072)](../stories/herramientas-de-trazado/historia-073-la-rampa-se-mide-tambien-en-los-bordes.md) | Simulation | Lógica | Hecha | 072 |
| 062 | [El corte y la triangulación del plano se calculan fuera del hilo principal (CA-3 de la 059, decisión del usuario)](../stories/herramientas-de-trazado/historia-062-plano-calculado-fuera-del-hilo-principal.md) | Presentation + Simulation | Lógica | Hecha | 059, 040 |
| 063 | [El hilo de trabajo del plano tiene dueño y se apaga con la partida (m3 de la previa de la 062)](../stories/herramientas-de-trazado/historia-063-el-hilo-de-trabajo-tiene-dueno.md) | Game + Presentation | Lógica | Hecha | 062, 065b (y la 065a: en serie por `PlanMarkModel.cs` y `PlanDrawing.cs`) |
| 064 | [Validación visual automática del trazado de caminos](../stories/herramientas-de-trazado/historia-064-validacion-visual-automatica-de-caminos.md) | Game + herramientas | Visual | Hecha | 018a-2, 040 |
| 065a | [Las tiras que pasan junto a sí mismas se parten](../stories/herramientas-de-trazado/historia-065a-las-tiras-que-pasan-junto-a-si-mismas-se-parten.md) (antes 065; partida tras la previa r509, M3) | Simulation + Presentation | Lógica | Hecha | 038, 040, 058, 066, 067 |
| 065b | [El corte incompleto del plano se avisa](../stories/herramientas-de-trazado/historia-065b-el-corte-incompleto-del-plano-se-avisa.md) (sale de la 065) | Presentation + Game | Lógica + Visual | Hecha | 065a (en serie con la 063 por `PlanDrawing.cs`) |
| 066 | [Un trazo que se cruza a sí mismo hace nodo](../stories/herramientas-de-trazado/historia-066-un-trazo-que-se-cruza-a-si-mismo-hace-nodo.md) | Simulation | Lógica | Hecha | 038, 058 |
| 067 | [Nada del plano desaparece del dibujo](../stories/herramientas-de-trazado/historia-067-nada-del-plano-desaparece-del-dibujo.md) | Simulation | Lógica | Hecha | 066 (la 065a va después) |
| 068 | [Dos quiebros muy cerrados en un tramo corto no dan una tira invertida](../stories/herramientas-de-trazado/historia-068-dos-quiebros-muy-cerrados-no-dan-tira-invertida.md) | Simulation | Lógica | Hecha | 066, 067 |
| 068b | [Las curvas de dos quiebros muy juntos bajan del radio mínimo](../stories/herramientas-de-trazado/historia-068b-las-curvas-de-dos-quiebros-juntos-bajan-del-radio-minimo.md) | Simulation | Lógica | Hecha | 068 |
| 068b-2 | [La etiqueta no dice radio mínimo en las curvas más cerradas](../stories/herramientas-de-trazado/historia-068b-2-la-etiqueta-no-dice-radio-minimo-en-las-curvas-mas-cerradas.md) | Presentation | Lógica | Hecha | 068b |
| 068d | [Una recta de milímetros entre dos curvas no da solape](../stories/herramientas-de-trazado/historia-068d-una-recta-de-milimetros-entre-dos-curvas-no-da-solape.md) | Simulation | Lógica | Hecha | 068b |
| 153 | [Partir el trazo recto y los nodos del trazo](../stories/herramientas-de-trazado/historia-153-partir-el-trazo-recto-y-los-nodos-del-trazo.md) | Simulation | Lógica | Borrador | 068c |
| 068c | [Un quiebro junto a un arco no se da por construible](../stories/herramientas-de-trazado/historia-068c-un-quiebro-junto-a-un-arco-no-es-construible-sin-mas.md) | Simulation | Lógica | Borrador | 068 |
| 069 | [Un extremo que toca otro camino se une a él](../stories/herramientas-de-trazado/historia-069-un-extremo-que-toca-otro-camino-se-une-a-el.md) | Simulation | Lógica | Hecha | 065a |
| 074 | [Los extremos del plano que se unen entre sí comparten una parada](../stories/herramientas-de-trazado/historia-074-los-extremos-que-se-unen-entre-si-comparten-una-parada.md) | Simulation | Lógica | Hecha | 069 |
| 075 | [Reutilizar solo la parte del trazo que va junto a un camino](../stories/herramientas-de-trazado/historia-075-reutilizar-la-parte-del-trazo-que-va-junto-a-un-camino.md) | Simulation | Lógica | Lista | 069, 079b, 079, 079b-5, 074 |
| 018b-2 ★ | [Confirmar en el valle y seguir la orden](../stories/herramientas-de-trazado/historia-018b-2-confirmar-en-el-valle.md) | Game | UI | Partida | en 018b-2a, 018b-2b y 018b-2c |
| 018b-2a ★ | [Cablear «Confirmar» en el valle](../stories/herramientas-de-trazado/historia-018b-2a-cablear-confirmar.md) | Game + Presentation | UI | Hecha | 018b-1b |
| 018b-2b | [Marca «en cola» y motivo del rechazo](../stories/herramientas-de-trazado/historia-018b-2b-marca-en-cola-y-rechazo.md) | Presentation + Game | UI | Partida | en 2b-1, 2b-2 y 2b-3 |
| 018b-2b-1 | [Planos en cola y motivo, en la herramienta](../stories/herramientas-de-trazado/historia-018b-2b-1-cola-y-motivo-en-la-herramienta.md) | Presentation | Lógica | Hecha | 018b-2a |
| 018b-2b-2 | [«En cola» y rechazo en el panel](../stories/herramientas-de-trazado/historia-018b-2b-2-en-cola-y-rechazo-en-el-panel.md) | Game | UI | Hecha | 018b-2b-1 |
| 018b-2b-3 | [Marca «en cola» en el mundo](../stories/herramientas-de-trazado/historia-018b-2b-3-marca-en-cola-en-el-mundo.md) | Game | UI | Hecha | 018b-2b-2 |
| 018b-2c | [El diálogo de descartar bloquea el teclado](../stories/herramientas-de-trazado/historia-018b-2c-teclado-bloqueado-con-el-dialogo-abierto.md) | Game | UI | Hecha | 081b |
| 090 | [Partir el evaluador y las uniones del plano (TD-497)](../stories/herramientas-de-trazado/historia-090-partir-el-evaluador-y-las-uniones-del-plano.md) | Simulation | Lógica | Lista (espera 079b y 079) | 079b, 079 |
| 091 | [El trazo de terreno tiene su propia separación de puntos](../stories/herramientas-de-trazado/historia-091-separacion-de-puntos-propia-del-terreno.md) | Presentation + Game | Lógica | Hecha | 088c, 089a |
| 092 | [El clic ignorado por mezclar excavar y rellenar dice por qué](../stories/herramientas-de-trazado/historia-092-mensaje-del-clic-ignorado-en-terreno.md) | Presentation + Game | Lógica | Lista (tras 089b y 088d) | 089b, 088d |
| 093 | [El dueño del terreno comprueba la huella de lo que el jugador vio](../stories/herramientas-de-trazado/historia-093-el-comando-de-terreno-lleva-la-huella-de-lo-visto.md) | Simulation | Lógica | Hecha | 087, 088d0 |
| 093b | [La consulta de terreno calcula la huella y el comando la lleva](../stories/herramientas-de-trazado/historia-093b-la-consulta-de-terreno-da-la-huella-del-comando.md) | Simulation + Presentation | Lógica | Hecha | 093, 088b |
| 019 | [Consultar un sitio: modelo de la ficha](../stories/herramientas-de-trazado/historia-019-consultar-un-sitio-modelo-de-la-ficha.md) | Presentation | Lógica | Hecha | 010 |
| 020 | [Ficha del sitio en pantalla](../stories/herramientas-de-trazado/historia-020-ficha-del-sitio-en-pantalla.md) | Game | UI | Lista | 017a, 019; render 018, 019 |
| 021 | [Secciones de la ficha que consultan la simulación](../stories/herramientas-de-trazado/historia-021-secciones-de-la-ficha-que-consultan-la-simulacion.md) | Simulation + Presentation | Integración | Partida | en 021a y 021b |
| 021a | [Uso y barro de la región, publicados](../stories/herramientas-de-trazado/historia-021a-uso-y-barro-publicados.md) | Simulation | Integración | Lista | 013b, 014a, montaje 019c-1a, render 029 |
| 021b | [Sección de caminos de la ficha](../stories/herramientas-de-trazado/historia-021b-seccion-de-caminos-de-la-ficha.md) | Simulation + Presentation | Integración | Partida | en 021b-1 y 021b-2 |
| 021b-1 | [La consulta de caminos de un sitio](../stories/herramientas-de-trazado/historia-021b-1-consulta-de-caminos-del-sitio.md) | Simulation | Integración | Lista | 015b-2, 021a |
| 021b-2 | [La sección de caminos en la ficha](../stories/herramientas-de-trazado/historia-021b-2-seccion-de-caminos-en-la-ficha.md) | Presentation | Integración | Lista | 015b-3, 017a, 019, 021b-1 |
| 026 ★ | [Pausa y velocidades con el teclado](../stories/herramientas-de-trazado/historia-026-pausa-y-velocidades-con-el-teclado.md) | Presentation + Game | Integración | Hecha | render 019b |
| 027 ★ | [Reloj y velocidad en pantalla](../stories/herramientas-de-trazado/historia-027-reloj-y-velocidad-en-pantalla.md) | Presentation + Game | UI | Partida | en 027a y 027b |
| 027a ★ | [Modelo del reloj y sus textos](../stories/herramientas-de-trazado/historia-027a-modelo-del-reloj-y-textos.md) | Presentation | Lógica | Hecha | 007 |
| 027b ★ | [Reloj y velocidad en el valle](../stories/herramientas-de-trazado/historia-027b-reloj-y-velocidad-en-el-valle.md) | Game | UI | Hecha | 027a, 026 |

### Borrar un camino construido (r417 H4; en el MVP por decisión del usuario, 2026-12-26)
Excepción al alcance congelado admitida por el usuario. Se borra por tramos: borrar un punto de dos tramos (138, 138b) queda aplazado. La 080 (curva de nodo único) completa el borrado de curvas: la regla 15 ya recoge lo que su ficha daba por falta.

| # | Historia | Ensamblado | Tipo | Estado | Depende de |
|---|---|---|---|---|---|
| 131 | [En Editar, el clic selecciona lo que hay bajo el cursor](../stories/herramientas-de-trazado/historia-131-editar-que-se-selecciona-bajo-el-cursor.md) | Presentation | Lógica | Hecha | — |
| 137 | [Borrar varios tramos en un solo comando](../stories/herramientas-de-trazado/historia-137-borrar-varios-tramos-en-un-solo-comando.md) | Simulation | Lógica | Hecha | — |
| 144 | [Publicar qué obra reemplaza a cada tramo](../stories/herramientas-de-trazado/historia-144-publicar-que-obra-reemplaza-a-cada-tramo.md) | Simulation | Integración | Hecha | — |
| 146 | [La huella de un camino construido sin encargo](../stories/herramientas-de-trazado/historia-146-la-huella-de-un-camino-construido-sin-encargo.md) | Simulation | Lógica | Hecha | — |
| 133 | [En Editar, borrar lo seleccionado](../stories/herramientas-de-trazado/historia-133-editar-borrar-lo-seleccionado.md) | Presentation | Lógica | Hecha | 131, 137, 144, 079 |
| 139 | [Datos de Editar: radio y Supr](../stories/herramientas-de-trazado/historia-139-datos-de-editar.md) | Content | Datos | Hecha | — |
| 140 | [El clic, Supr y lo que hay que dibujar](../stories/herramientas-de-trazado/historia-140-editar-cursor-supr-y-lo-que-se-dibuja.md) | Presentation | Lógica | Hecha | 133, 139 |
| 141 | [Editar en el valle](../stories/herramientas-de-trazado/historia-141-editar-en-el-valle.md) | Game | UI | Hecha | 140, 145, 148 |
| 141b | [Cuánto dura el motivo](../stories/herramientas-de-trazado/historia-141b-cuanto-dura-el-motivo.md) | Presentation | Lógica | Hecha | 141 |
| 145 | [El panel con las marcas de borrar](../stories/herramientas-de-trazado/historia-145-el-panel-con-las-marcas-de-borrar.md) | Presentation | Lógica | Hecha | 133, 147 |
| 142 | [Confirmar el borrado desde el panel](../stories/herramientas-de-trazado/historia-142-confirmar-el-borrado-desde-el-panel.md) | Game | UI | Hecha | 141, 143 |
| 142b | [El diálogo del panel, en su propia clase](../stories/herramientas-de-trazado/historia-142b-el-dialogo-del-panel-en-su-clase.md) | Game | UI | Hecha | 142 |
| 142c | [En Terreno, el diálogo de descartar se cierra si vuelve un plano](../stories/herramientas-de-trazado/historia-142c-terreno-cierra-el-dialogo-de-descartar.md) | Game | UI | Hecha | 117, 142 |
| 143 | [Unir los tramos que quedan tras borrar una rama](../stories/herramientas-de-trazado/historia-143-unir-los-tramos-que-quedan-tras-borrar-una-rama.md) | Simulation | Lógica | Hecha | — |
| 147 | [El motivo de un borrado rechazado](../stories/herramientas-de-trazado/historia-147-textos-del-rechazo-de-un-borrado.md) | Presentation | Lógica | Hecha | — |
| 148 | [Los motivos de Editar junto al cursor](../stories/herramientas-de-trazado/historia-148-textos-de-editar.md) | Presentation | Lógica | Hecha | 140 |
| 149 | [De lejos, la línea «en cola» se sigue leyendo](../stories/herramientas-de-trazado/historia-149-patrones-a-escala-de-pantalla.md) | Presentation + Game + Content | Visual | Hecha | 141, 117 |
| 149b | [De lejos, las tramas, los contornos y la silueta no encogen](../stories/herramientas-de-trazado/historia-149b-tramas-a-escala-de-pantalla.md) | Presentation + Game | Visual | Hecha | 149 |
| 149c | [De muy lejos, contorno grueso e icono](../stories/herramientas-de-trazado/historia-149c-contorno-grueso-e-icono-de-lejos.md) | Game | Visual | Borrador (bloqueada) | 149b |
| 150 | [Las teclas C y T abren las herramientas](../stories/herramientas-de-trazado/historia-150-las-teclas-abren-las-herramientas.md) | Presentation + Game | Lógica | Hecha | — |
| 151 | [Con un solo punto, el panel no se queda en «Calculando…»](../stories/herramientas-de-trazado/historia-151-un-solo-punto-no-dice-calculando.md) | Presentation | Lógica | Hecha | — |

### Movidas a la épica aplazada `edicion-de-caminos` (2026-12-26)
| # | Historia | Estado | Épica |
|---|---|---|---|
| 132 | [Mover un nodo](../stories/herramientas-de-trazado/historia-132-editar-mover-un-nodo.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 134 | [Alzado en el plano](../stories/herramientas-de-trazado/historia-134-el-modo-en-alzado-entra-en-el-plano.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 134b | [Alzado en el montaje](../stories/herramientas-de-trazado/historia-134b-el-alzado-llega-al-montaje-y-al-fantasma.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 135 | [Botones de alzado](../stories/herramientas-de-trazado/historia-135-elegir-el-alzado-en-el-panel.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 135b | [Alzado en el valle](../stories/herramientas-de-trazado/historia-135b-cablear-el-alzado-en-el-valle.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 136 | [Sendero](../stories/herramientas-de-trazado/historia-136-trazar-un-sendero.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 138 | [Borrar un nodo de dos ramas](../stories/herramientas-de-trazado/historia-138-borrar-un-nodo-de-dos-ramas.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |
| 138b | [Marcar un nodo de dos ramas](../stories/herramientas-de-trazado/historia-138b-marcar-un-nodo-de-dos-ramas.md) | Aplazada | [edicion-de-caminos](edicion-de-caminos.md) |

### Muros
| # | Historia | Tipo | Estado | Permiso |
|---|---|---|---|---|
| 001 | Altura y cota de coronación: el campo común de muro y rellenar | Lógica | Hecha | P-T (concedido) |
| 002 | Muro libre en la herramienta: sigue el terreno o plano | UI | **Bloqueada** (la 088d2 cubre el muro libre y «plana»; falta «sigue el terreno», sin historia) | P-T, P-G |
| 003 | Pipeta de cota en muro y en rellenar | UI | **Bloqueada** (002 y rellenar) | P-T |
| 004 | Vista previa de las zonas no construibles | Visual | **Bloqueada** (002, 012, terraformación 021 y 036) | P-T |
| 005 | Editar un muro desde su ficha | UI | **Bloqueada** (019 y 020, y la selección de un muro) | P-T |
| 006 | Apilar desde la ficha, pilas y esquinas | UI | **Bloqueada** (005, terraformación 034 y 037) | P-T |

## ★ Camino más corto: «el jugador traza un camino, lo confirma y ve construirse»
Las marcadas con ★ y, fuera de esta épica:

1. **Simulación** (aceptar y aplicar `roads.build` en la partida real): caminos 010c (obra en modo de validación: la obra es instantánea) → montaje 020b (terraformación en la raíz) → montaje 019a-1, 019a-2 y 019b (caminos en la raíz).
2. **Ver el valle y tocarlo**: render 016 (Terrain3D), 018 (entrada de Godot), 019a y 019b (escena del valle y cámara), 029 (`ViewMirror`). Bucle-y-hash 015 (velocidades en `data/`).
3. **Bases, en paralelo donde se puede**:
   - Hechas: 007 a 012 y 014, 014a, 014b.
   - Sin Godot: {013a, 022, 023, 015b-1} → 015a → 015b-2 → 015b-3 → 016 → 025. En paralelo, 013b (tras montaje 019a-2) y 024 (tras montaje 020b).
   - En `Game`: 017a → 017b → 018a-1 → 018a-2 → 018b-1 (tras 013b, 024 y 025) → 018b-2.
4. ★ **Ver el camino construido** (épica de render, D116): [022](../stories/render-del-terreno-y-camara/historia-022-campo-de-distancias-de-los-caminos.md) ★, campo de distancias de los caminos (tras 013a; en partida real, 013b) → [023](../stories/render-del-terreno-y-camara/historia-023-pintar-los-caminos-en-el-valle.md) ★, pintarlos en el valle (023a → 023b → 023c).

Fuera del camino más corto: la ficha (019, 020, 021a, 021b-1, 021b-2) y los muros. La pasarela está aplazada (épica `pasarelas`) y no es dependencia de ninguna de estas historias.

**Archivos compartidos, en serie**: `SessionProcesses.cs` (021a y 024); `SessionRoads.cs` y `GameSession.cs` (013b, 021a y 025, y toda la ruta de montaje 019a-2 a 019c-2: 013b va en serie con ella, después de la 019a-2); `WorkOrders.Roads.cs` (023 y 015b-1); `CaptureReaders.cs` (015a, 015b-2 y 021b-1); `CaptureBuilder.cs` y `RegionMirror.cs` (015b-3 y 021b-2); `ToolSelectorBar.cs` (017a, 017b, 018a-1, 018b-1); `data/locale/*/tools.po` (017a, 017b, 018a-2, 018b-2, 020, 021b-2); `ValleyView.cs` (render 019, 017a, 018a-1, 018b-1, 020, 026, 027b y render 023b y 023c); `GameClock.cs` (026 y 027a).

## Para desbloquear
- **Cota en las piezas** (fila pendiente; prototipo `geometria-uniones`, fila G6; repaso r427, C1): la 038 y la 052 entregan y publican las piezas solo en planta. Falta adjuntar a cada vértice su altura (ADR-0016 D4 «Cota»): `JunctionElevation.VertexHeights` (geometría 012, Hecha) para las uniones y `RoadPlanElevation` para el plano, con un caso real de `ladera10`. Se escribe cuando la 052 esté hecha. Sin épica aparte.
- **Editar (salvo borrar por tramos), alzado y guías al mover un nodo**: épica aplazada [`edicion-de-caminos`](edicion-de-caminos.md), con la [132](../stories/herramientas-de-trazado/historia-132-editar-mover-un-nodo.md) y su bloque «Para desbloquear».
- **Modo libre en la herramienta de caminos** (fila pendiente, auditoría de spikes y prototipo `alineacion-trazado`, fila L8): el trazo a mano alzada con las guías (paralela sin bloquear no sirve en libre: se bloquea o se escribe antes, A2) no tiene historia; la 049 aplaza CA-H049-5 hasta que exista. Se escribe cuando el modo recto y el modo curva estén en el valle (038 a 051). Sin épica aparte. Criterio obligatorio (previa r965-084): lo que devuelve `StrokeFitting.Fit` nunca da `min_radius` en el evaluador. Hoy puede dejar dos rectas que rechaza la regla de la 039: `(97465,93209) → (97535,93180) → (99500,92369)`, 1,5° con un lado de 75 mm donde hacen falta 77. Test con los trazos de `FreehandStrokes_AreTangentWholeAndSplit`, sin su excepción `IsBetweenTwoLines`.
- **Llevar la vista, lo que falta** (fila pendiente, previa r986-085): el pulso de llegada del vuelo (`camara-y-controles/especificacion.md:499`), el botón «Siguiente problema» (regla 4; `NextProblem` existe sin nadie que lo llame) y la marca de la primera diferencia (regla 4; nadie lee `PartIndex`). Se escribe tras integrar la 085. Sin épica aparte.
- Muros 002 y 003: además, la herramienta de terreno (086-088d; hito H3 del MVP). Al hacer la 088d se decide cómo queda la 002 (se solapa en el muro libre).
- **Deshacer con el teclado en la herramienta de terreno** (fila pendiente, previa r930-088e2): Ctrl+Mayús+Z (regla 8, CA-25e) no entra en la 088e ni en la 088e2 y ninguna historia lo recoge. La parte de terreno es la [088d3b3](../stories/herramientas-de-trazado/historia-088d3b3-ctrl-mayus-z-cancela-el-encargo-de-terreno.md). **La parte de caminos de CA-25e sigue sin ficha** (2026-12-27): la principal la escribe al integrar la 051, que toca la misma herramienta. Esa ficha recoge también (previa r1047-088d3b3, 2026-12-28): la regla 8 pide que Ctrl+Mayús+Z retire la orden de terreno en cola durante la pausa, y hoy ni la tecla ni el botón lo hacen (`CanCancel` es falso con una confirmación en cola).
